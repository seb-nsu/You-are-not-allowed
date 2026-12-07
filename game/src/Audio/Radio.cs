using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Funkfilter der Raumstation-Lounge (Konzept 7 und 13): Telefonband 300 bis 3400 Hz, etwas Bitcrush-Verzerrung.
/// Alle Stimmen laufen in diesem Club über den Bus; am Ende jeder Sprechphase rauscht es kurz (<see cref="Sfx.Squelch"/>).
/// </summary>
public static class Radio
{
    public const string BusName = "Radio";

    public static int EnsureBus()
    {
        int bus = AudioServer.GetBusIndex(BusName);
        if (bus >= 0) return bus;
        AudioServer.AddBus();
        bus = AudioServer.BusCount - 1;
        AudioServer.SetBusName(bus, BusName);
        AudioServer.SetBusSend(bus, "Master");
        AudioServer.AddBusEffect(bus, new AudioEffectHighPassFilter { CutoffHz = 300, Resonance = 0.6f });
        AudioServer.AddBusEffect(bus, new AudioEffectLowPassFilter { CutoffHz = 3400, Resonance = 0.6f });
        AudioServer.AddBusEffect(bus, new AudioEffectDistortion { Mode = AudioEffectDistortion.ModeEnum.Lofi, Drive = 0.25f, PostGain = -2 });
        return bus;
    }
}
