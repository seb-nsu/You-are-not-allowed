using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Megafon des Türstehers in der Peak-Time (Konzept 3.2, Umsetzungsplan 1.16): eigener Bus mit Bandpass (Trichter),
/// Verzerrung und Slapback-Echo. Die Stimme des Türstehers läuft über diesen Bus, sobald Voice da ist (1.3).
/// </summary>
public static class Megaphone
{
    public const string BusName = "Megaphone";

    /// <summary>Wie <see cref="EnsureBus"/>, gibt aber den Namen zurück.</summary>
    public static string EnsureBusName()
    {
        EnsureBus();
        return BusName;
    }

    /// <summary>Legt den Bus an, falls er fehlt, und gibt seinen Index zurück.</summary>
    public static int EnsureBus()
    {
        int bus = AudioServer.GetBusIndex(BusName);
        if (bus >= 0) return bus;
        AudioServer.AddBus();
        bus = AudioServer.BusCount - 1;
        AudioServer.SetBusName(bus, BusName);
        AudioServer.SetBusSend(bus, "Master");
        AudioServer.AddBusEffect(bus, new AudioEffectBandPassFilter { CutoffHz = 1800, Resonance = 0.7f });
        AudioServer.AddBusEffect(bus, new AudioEffectDistortion { Mode = AudioEffectDistortion.ModeEnum.Overdrive, Drive = 0.45f, PostGain = -4 });
        AudioServer.AddBusEffect(bus, new AudioEffectDelay
        {
            Dry = 1f,
            Tap1Active = true, Tap1DelayMs = 85, Tap1LevelDb = -9,
            Tap2Active = false,
            FeedbackActive = false,
        });
        return bus;
    }
}
