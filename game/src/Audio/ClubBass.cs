using System;
using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Gedämpfte Club-Musik hinter der Tür (Konzept 11, Umsetzungsplan 1.5). Jeder Club hat einen eigenen Loop unter
/// <c>res://assets/music/club_&lt;name&gt;.ogg</c> (ACE-Step, siehe docs/ASSETS.md); fehlt er, spielt der alte
/// Platzhalter-Synth (Kick und Bass, 124 BPM) über einen <see cref="AudioStreamGenerator"/>. Läuft auf dem Bus
/// <see cref="BusName"/> mit Tiefpass: zu 240 Hz, offen 20 kHz, Übergang in 0,2 s.
/// </summary>
public partial class ClubBass : AudioStreamPlayer
{
    public const string BusName = "ClubBass";
    public const float ClosedHz = 240f;
    public const float OpenHz = 20000f;
    public const double FadeSeconds = 0.2;
    private const float MixRate = 22050f;
    private const double Bpm = 124;

    public const string MusicDir = "res://assets/music/";
    /// <summary>Fade beim Clubwechsel, damit der neue Loop nicht hart einsetzt.</summary>
    public const double SwitchSeconds = 0.6;
    private const float MusicDb = -6;
    private const float SynthDb = -8;

    private AudioEffectLowPassFilter _filter = null!;
    private AudioStreamGeneratorPlayback? _playback;
    private double _t;
    private Tween? _tween;

    public float CutoffHz => _filter.CutoffHz;
    /// <summary>Club, dessen Musik gerade läuft; leer, solange noch kein Club gesetzt ist.</summary>
    public string ClubId { get; private set; } = "";
    /// <summary>true, solange der Platzhalter-Synth statt eines Musik-Loops läuft.</summary>
    public bool IsSynth => Stream is AudioStreamGenerator;

    /// <summary>Pfad des Loops für einen Club, z. B. <c>club.techno_bunker</c> → <c>club_techno_bunker.ogg</c>.</summary>
    public static string MusicPath(string clubId) => MusicDir + clubId.Replace('.', '_') + ".ogg";

    public override void _Ready()
    {
        int bus = AudioServer.GetBusIndex(BusName);
        if (bus < 0)
        {
            AudioServer.AddBus();
            bus = AudioServer.BusCount - 1;
            AudioServer.SetBusName(bus, BusName);
            AudioServer.SetBusSend(bus, "Master");
            AudioServer.AddBusEffect(bus, new AudioEffectLowPassFilter { CutoffHz = ClosedHz });
        }
        _filter = (AudioEffectLowPassFilter)AudioServer.GetBusEffect(bus, 0);
        _filter.CutoffHz = ClosedHz;
        Bus = BusName;
        if (ClubId == "") StartSynth();
    }

    /// <summary>Wechselt auf den Loop des Clubs (kurzer Fade); ohne Loop läuft der Synth weiter.</summary>
    public void SetClub(string clubId)
    {
        if (clubId == ClubId) return;
        ClubId = clubId;
        string path = MusicPath(clubId);
        var music = ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStreamOggVorbis>(path) : null;
        if (music is null)
        {
            if (!IsSynth) StartSynth();
            return;
        }
        music.Loop = true;
        if (!IsInsideTree())
        {
            StartMusic(music);
            return;
        }
        _switch?.Kill();
        _switch = CreateTween();
        _switch.TweenProperty(this, "volume_db", -40f, SwitchSeconds / 2);
        _switch.TweenCallback(Callable.From(() => StartMusic(music)));
        _switch.TweenProperty(this, "volume_db", MusicDb, SwitchSeconds / 2).From(-40f);
    }

    private Tween? _switch;

    private void StartMusic(AudioStreamOggVorbis music)
    {
        _playback = null;
        Stream = music;
        VolumeDb = MusicDb;
        if (IsInsideTree()) Play();
        else Autoplay = true;
    }

    private void StartSynth()
    {
        VolumeDb = SynthDb;
        Stream = new AudioStreamGenerator { MixRate = MixRate, BufferLength = 0.25f };
        if (!IsInsideTree()) return;
        Play();
        _playback = GetStreamPlayback() as AudioStreamGeneratorPlayback;
    }

    /// <summary>Tür auf: Filter öffnen, Tür zu: wieder dumpf.</summary>
    public void SetDoorOpen(bool open)
    {
        _tween?.Kill();
        _tween = CreateTween();
        _tween.TweenMethod(Callable.From<float>(hz => _filter.CutoffHz = hz), _filter.CutoffHz, open ? OpenHz : ClosedHz, FadeSeconds);
    }

    public override void _Process(double delta)
    {
        if (_playback is null) return;
        int frames = _playback.GetFramesAvailable();
        double beat = 60.0 / Bpm;
        for (int i = 0; i < frames; i++)
        {
            double inBeat = _t % beat;
            double kick = Math.Sin(2 * Math.PI * (50 + 120 * Math.Exp(-inBeat * 30)) * inBeat) * Math.Exp(-inBeat * 9);
            double offBeat = (_t + beat / 2) % beat;
            double bass = Math.Sin(2 * Math.PI * 55 * _t) * Math.Exp(-offBeat * 6) * 0.5;
            float s = (float)Math.Clamp(kick * 0.8 + bass, -1, 1);
            _playback.PushFrame(new Vector2(s, s));
            _t += 1 / MixRate;
        }
    }
}
