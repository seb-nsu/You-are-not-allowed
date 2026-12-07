using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Voice;
using KommstHierNichtRein.Net;
using KommstHierNichtRein.Settings;
using Steamworks;

namespace KommstHierNichtRein.Voice;

/// <summary>
/// Voice-Spike (Umsetzungsplan 1.3, 1.4): Steam nimmt das Mikro auf und komprimiert (Opus), die Pakete gehen über den
/// unzuverlässigen Kanal eines eigenen Transports an alle Peers. Jeder Sprecher bekommt einen
/// <see cref="AudioStreamGenerator"/> auf einem eigenen Bus mit Hard-Limiter (Schreischutz) und einen Pegel aus dem
/// RMS des PCM-Puffers für den Lip-Sync. Der Türsteher klingt in der Peak-Time über den Bus „Megaphone“
/// (<see cref="MegaphoneFor"/>). Im Echo-Modus (<see cref="Echo"/>) hört man die eigene Stimme, ohne Netz.
/// </summary>
public partial class VoiceChat : Node
{
    /// <summary>Peer-ID der eigenen Stimme im Echo-Modus.</summary>
    public const string EchoId = "echo";
    private const float LimiterCeilingDb = -3f;
    /// <summary>Steam liefert Sprache leise (Echo-Test 07.12.: Sprechen um −39 dBFS); Anhebung vor dem Limiter.</summary>
    public const float GainDb = 12f;
    private static readonly float GainLinear = Mathf.DbToLinear(GainDb);
    private const float BufferSeconds = 0.4f;
    /// <summary>Höchstens so viel Sprache darf in der Warteschlange stehen; mehr baut nur Verzögerung auf (Echo-Test 07.12.).</summary>
    private const float MaxQueueSeconds = 0.15f;

    private readonly INetTransport? _transport;
    private readonly Dictionary<string, Speaker> _speakers = new();
    private readonly byte[] _compressed = new byte[8 * 1024];
    private readonly byte[] _pcm = new byte[64 * 1024];
    private uint _sampleRate;
    private bool _recording;
    private bool _draining;

    /// <param name="transport">Sprach-Transport (eigener Steam-Kanal); <c>null</c> nur im Echo-Modus.</param>
    public VoiceChat(INetTransport? transport, bool echo)
    {
        _transport = transport;
        Echo = echo;
    }

    public VoiceChat() : this(null, true) { }

    /// <summary>Eigene Stimme direkt zurückspielen (Test auf einem Rechner).</summary>
    public bool Echo { get; }
    /// <summary>Mikro an (Steam erkennt Sprechpausen selbst und schickt dann nichts). Bei Push-to-Talk zusätzlich nur mit
    /// gehaltener Taste (<see cref="VoiceSettings"/>).</summary>
    public bool MicOn { get; set; } = true;
    /// <summary>Ob gerade gesendet wird (Mikro an und, bei Push-to-Talk, Taste gehalten).</summary>
    public bool Transmitting => _recording;
    /// <summary>Sprecher, dessen Stimme gerade über das Megafon läuft (Türsteher in der Peak-Time).</summary>
    public Func<string, bool>? MegaphoneFor { get; set; }
    /// <summary>Ob alle Stimmen über den Funkfilter laufen (Raumstation-Lounge, 1.15).</summary>
    public Func<bool>? RadioOn { get; set; }
    /// <summary>Stimme dieses Sprechers läuft über den Pitch-Shift des Zoos (Gäste im „Zoo nach Feierabend“).</summary>
    public Func<string, bool>? ZooFor { get; set; }

    /// <summary>Sprechstöße eines Sprechers (Wortzähler im Techno-Bunker); <c>null</c>, solange er nichts gesagt hat.</summary>
    /// <summary>Wessen Stimme abgespielt wird (3.8): Stummgeschaltete und Rausgeworfene bleiben still.</summary>
    public Func<string, bool>? MayPlay { get; set; }
    /// <summary>Schreischutz: dieser Sprecher ist gerade auf 25 % gedrosselt (Heiser-Pflaster).</summary>
    public bool Hoarse(string peerId) => _speakers.TryGetValue(peerId, out var s) && s.Guard.Hoarse;
    public SpeechBursts? Bursts(string peerId) => _speakers.TryGetValue(peerId, out var s) ? s.Bursts : null;

    /// <summary>
    /// Noise-Gate auf der Sendeseite: Schwelle <see cref="VoiceGate{T}.DefaultThresholdDb"/> nach der Anhebung,
    /// 60 ms Anlauf, 200 ms Haltezeit. Schwelle per <c>--voice-gate=&lt;dB&gt;</c> änderbar.
    /// </summary>
    public VoiceGate<byte[]> Gate { get; } = new(GateThreshold());

    /// <summary>Schwelle aus <c>--voice-gate=-40</c> (Kommandozeile), sonst der Standardwert.</summary>
    public static float GateThreshold()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg.StartsWith("--voice-gate=") && float.TryParse(arg["--voice-gate=".Length..],
                    System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var db))
                return db;
        return VoiceGate<byte[]>.DefaultThresholdDb;
    }

    public long BytesRecorded { get; private set; }
    public long PacketsReceived { get; private set; }
    public uint SampleRate => _sampleRate;
    /// <summary>Letzte Antwort von Steam auf die Aufnahme-Abfrage (Diagnose, wenn nichts ankommt).</summary>
    public EVoiceResult LastCapture { get; private set; } = EVoiceResult.k_EVoiceResultNotRecording;

    /// <summary>Lip-Sync-Wert 0 bis 1 (Kieferöffnung) für einen Sprecher; die eigene Stimme unter der eigenen Peer-ID.</summary>
    public float Level(string peerId) => _speakers.TryGetValue(peerId, out var s) ? s.Level : 0f;

    public IEnumerable<string> Speakers => _speakers.Keys;

    public override void _Ready()
    {
        _sampleRate = SteamUser.GetVoiceOptimalSampleRate();
        if (_sampleRate == 0) _sampleRate = 24000;
        if (_transport is not null) _transport.Received += OnVoice;
        GD.Print($"Voice bereit: {_sampleRate} Hz, Echo {(Echo ? "an" : "aus")}");
    }

    public override void _ExitTree()
    {
        if (_recording && SteamService.Available) SteamUser.StopVoiceRecording();
        _recording = false;
        if (_transport is not null) _transport.Received -= OnVoice;
        _transport?.Dispose();
    }

    public override void _Process(double delta)
    {
        var mode = VoiceSettings.Mode;
        bool transmit = MicControl.Transmit(mode, MicOn, mode == MicMode.PushToTalk && VoiceSettings.KeyHeld);
        if (transmit != _recording)
        {
            if (transmit) SteamUser.StartVoiceRecording();
            else SteamUser.StopVoiceRecording();
            SteamFriends.SetInGameVoiceSpeaking(SteamService.Me, transmit);
            _recording = transmit;
            if (transmit) _draining = true;
        }
        // Nach dem Loslassen liefert Steam noch den Rest des Satzes; abholen, bis es „nicht am Aufnehmen“ meldet.
        if (_recording || _draining) Capture();
        if (!_recording && LastCapture == EVoiceResult.k_EVoiceResultNotRecording) _draining = false;
        _transport?.Poll();

        bool radio = RadioOn?.Invoke() ?? false;
        foreach (var (id, s) in _speakers)
        {
            // Für Wörter zählt der Pegel des letzten Pakets, nicht der träge Kieferwert; ohne Paket ist es still.
            s.RawAge += delta;
            if (s.RawAge > 0.06) s.Guard.Idle(delta);
            float volume = s.Guard.GainDb;
            if (!Mathf.IsEqualApprox(s.Player.VolumeDb, volume)) s.Player.VolumeDb = volume;
            var burst = s.Bursts.Push(s.RawAge > 0.06 ? 0f : s.Raw, delta * 1000);
            s.Level = Mathf.Max(0f, s.Level - (float)delta * 3f);
            bool mega = MegaphoneFor?.Invoke(id) ?? false;
            // Megafon geht vor Funk: Der Türsteher in der Peak-Time bleibt laut.
            bool zoo = !mega && (ZooFor?.Invoke(id) ?? false);
            string send = mega ? Audio.Megaphone.EnsureBusName() : radio ? Audio.Radio.BusName : zoo ? Audio.Zoo.BusName : "Master";
            if (send != s.Send)
            {
                if (send == Audio.Radio.BusName) Audio.Radio.EnsureBus();
                if (send == Audio.Zoo.BusName) Audio.Zoo.EnsureBus();
                s.Send = send;
                AudioServer.SetBusSend(s.Bus, send);
            }
            if (radio && !mega && burst.HasFlag(BurstEvent.TalkEnded)) Audio.Sfx.Play(this, Audio.Sfx.Squelch, Audio.Radio.BusName, -8);
        }
    }

    private void Capture()
    {
        var available = SteamUser.GetAvailableVoice(out uint size);
        LastCapture = available;
        if (available != EVoiceResult.k_EVoiceResultOK || size == 0) return;
        var result = SteamUser.GetVoice(true, _compressed, (uint)_compressed.Length, out uint written);
        if (result != EVoiceResult.k_EVoiceResultOK || written == 0) return;
        BytesRecorded += written;
        var packet = new byte[written];
        Buffer.BlockCopy(_compressed, 0, packet, 0, (int)written);
        // Noise-Gate: Pegel des Pakets nach der Anhebung; Tippen und Rauschen bleiben stumm.
        var decoded = SteamUser.DecompressVoice(packet, written, _pcm, (uint)_pcm.Length, out uint pcmBytes, _sampleRate);
        if (decoded != EVoiceResult.k_EVoiceResultOK || pcmBytes < 2) return;
        float db = VoiceGate<byte[]>.LevelDb(_pcm.AsSpan(0, (int)pcmBytes), GainDb);
        double ms = pcmBytes / 2 * 1000.0 / _sampleRate;
        var passed = MicControl.UseGate(VoiceSettings.Mode) ? Gate.Push(packet, db, ms) : new[] { packet };
        foreach (var open in passed)
        {
            // Eigener Pegel für den eigenen Mund (Lip-Sync), abgespielt wird die eigene Stimme nur im Echo-Modus.
            Play(Echo ? EchoId : _transport?.LocalPeerId ?? EchoId, open, playback: Echo);
            if (_transport is not null)
                foreach (var peer in _transport.Peers) _transport.Send(peer, open, Channel.Unreliable);
        }
    }

    private void OnVoice(string peer, byte[] packet)
    {
        PacketsReceived++;
        Play(peer, packet, playback: true);
    }

    private void Play(string speakerId, byte[] packet, bool playback)
    {
        var result = SteamUser.DecompressVoice(packet, (uint)packet.Length, _pcm, (uint)_pcm.Length, out uint written, _sampleRate);
        if (result != EVoiceResult.k_EVoiceResultOK || written < 2) return;
        var s = SpeakerFor(speakerId);
        int samples = (int)written / 2;
        var frames = new Vector2[samples];
        double sum = 0;
        for (int i = 0; i < samples; i++)
        {
            float v = (short)(_pcm[2 * i] | (_pcm[2 * i + 1] << 8)) / 32768f;
            frames[i] = new Vector2(v, v);
            sum += v * v;
        }
        float level = LipSync.FromRms((float)Math.Sqrt(sum / samples) * GainLinear);
        s.Level = Mathf.Max(s.Level, level);
        s.Raw = level;
        s.RawAge = 0;
        if (!playback) return;
        s.Guard.Feed(VoiceGate<byte[]>.LevelDb(_pcm.AsSpan(0, (int)written), GainDb), samples / (double)_sampleRate);
        if (MayPlay is { } may && !may(speakerId)) return;
        if (!s.Player.Playing)
        {
            s.Player.Play();
            s.Playback = (AudioStreamGeneratorPlayback)s.Player.GetStreamPlayback();
        }
        // Rückstau (Netz-Jitter, Fenster im Hintergrund) verwerfen statt Verzögerung aufzubauen.
        int capacity = (int)(_sampleRate * BufferSeconds);
        int queued = capacity - s.Playback!.GetFramesAvailable();
        // ClearBuffer geht in Godot 4.7 nur bei gestopptem Player („Condition active is true“); Neustart leert den Puffer.
        if (queued + frames.Length > _sampleRate * MaxQueueSeconds || s.Playback.GetFramesAvailable() < frames.Length)
        {
            s.Player.Stop();
            s.Player.Play();
            s.Playback = (AudioStreamGeneratorPlayback)s.Player.GetStreamPlayback();
        }
        s.Playback.PushBuffer(frames);
    }

    private Speaker SpeakerFor(string id)
    {
        if (_speakers.TryGetValue(id, out var s)) return s;
        int bus = EnsureBus("Voice_" + _speakers.Count);
        var player = new AudioStreamPlayer
        {
            Name = "Voice_" + id,
            Stream = new AudioStreamGenerator { MixRate = _sampleRate, BufferLength = BufferSeconds },
            Bus = AudioServer.GetBusName(bus),
        };
        AddChild(player);
        s = new Speaker(player, bus);
        _speakers[id] = s;
        return s;
    }

    /// <summary>Bus je Sprecher: Anhebung um <see cref="GainDb"/>, dann Hard-Limiter als Schreischutz (1.4); geht normal auf Master.</summary>
    public static int EnsureBus(string name)
    {
        int bus = AudioServer.GetBusIndex(name);
        if (bus >= 0) return bus;
        AudioServer.AddBus();
        bus = AudioServer.BusCount - 1;
        AudioServer.SetBusName(bus, name);
        AudioServer.SetBusSend(bus, "Master");
        AudioServer.AddBusEffect(bus, new AudioEffectAmplify { VolumeDb = GainDb });
        AudioServer.AddBusEffect(bus, new AudioEffectHardLimiter { CeilingDb = LimiterCeilingDb, PreGainDb = 0f, Release = 0.1f });
        return bus;
    }

    private sealed class Speaker
    {
        public Speaker(AudioStreamPlayer player, int bus)
        {
            Player = player;
            Bus = bus;
        }

        public AudioStreamPlayer Player { get; }
        public AudioStreamGeneratorPlayback? Playback { get; set; }
        public int Bus { get; }
        public float Level { get; set; }
        public string Send { get; set; } = "Master";
        public float Raw { get; set; }
        public double RawAge { get; set; } = double.PositiveInfinity;
        public SpeechBursts Bursts { get; } = new();
        public ScreamGuard Guard { get; } = new();
    }
}

/// <summary>Kieferöffnung aus dem Pegel (1.4): unter −45 dBFS zu, ab −15 dBFS ganz offen.</summary>
public static class LipSync
{
    public const float SilenceDb = -45f;
    public const float OpenDb = -15f;

    public static float FromRms(float rms)
    {
        if (rms <= 0f) return 0f;
        float db = 20f * MathF.Log10(rms);
        return Math.Clamp((db - SilenceDb) / (OpenDb - SilenceDb), 0f, 1f);
    }
}
