using System;
using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Gedämpfter Club-Bass hinter der Tür (Konzept 11, Umsetzungsplan 1.5). Platzhalter-Synth (Kick und Bass, 124 BPM)
/// über einen <see cref="AudioStreamGenerator"/>, bis echte Musik da ist. Läuft auf dem Bus <see cref="BusName"/> mit
/// Tiefpass: zu 240 Hz, offen 20 kHz, Übergang in 0,2 s.
/// </summary>
public partial class ClubBass : AudioStreamPlayer
{
    public const string BusName = "ClubBass";
    public const float ClosedHz = 240f;
    public const float OpenHz = 20000f;
    public const double FadeSeconds = 0.2;
    private const float MixRate = 22050f;
    private const double Bpm = 124;

    private AudioEffectLowPassFilter _filter = null!;
    private AudioStreamGeneratorPlayback? _playback;
    private double _t;
    private Tween? _tween;

    public float CutoffHz => _filter.CutoffHz;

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
        VolumeDb = -8;
        Stream = new AudioStreamGenerator { MixRate = MixRate, BufferLength = 0.25f };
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
