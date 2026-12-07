using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Stimmfilter im „Zoo nach Feierabend“ (Konzept 7 und 13.4, Umsetzungsplan 5.1): leichter Pitch-Shift nach oben auf
/// allen Gast-Stimmen, damit Tiergeräusche drolliger klingen. Der Türsteher bleibt unverändert (Megafon geht vor).
/// </summary>
public static class Zoo
{
    public const string BusName = "Zoo";
    /// <summary>Etwa drei Halbtöne höher; mehr klingt nach Comic-Hörnchen und wird schwer verständlich.</summary>
    public const float PitchScale = 1.19f;

    public static int EnsureBus()
    {
        int bus = AudioServer.GetBusIndex(BusName);
        if (bus >= 0) return bus;
        AudioServer.AddBus();
        bus = AudioServer.BusCount - 1;
        AudioServer.SetBusName(bus, BusName);
        AudioServer.SetBusSend(bus, "Master");
        AudioServer.AddBusEffect(bus, new AudioEffectPitchShift { PitchScale = PitchScale, Oversampling = 4, FftSize = AudioEffectPitchShift.FftSizeEnum.Size1024 });
        return bus;
    }
}
