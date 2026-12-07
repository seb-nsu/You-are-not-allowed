using System;
using Godot;

namespace KommstHierNichtRein.Audio;

/// <summary>
/// Kurze Geräusche aus Code (Greybox, bis echte Sounds kommen): Tröte für den Petz-Knopf (Konzept 7, Seniorentanztee)
/// und Rausch-Squelch für die Raumstation-Lounge. Beide als 16-Bit-Mono-WAV im Speicher.
/// </summary>
public static class Sfx
{
    private const int Rate = 22050;
    private static AudioStreamWav? _horn;
    private static AudioStreamWav? _squelch;

    /// <summary>Quäkige Fahrradhupe: zwei Stöße, Sägezahn mit leichtem Absacken der Tonhöhe.</summary>
    public static AudioStreamWav Horn => _horn ??= Build(0.55, t =>
    {
        double local = t < 0.22 ? t : t - 0.28;
        if (t is >= 0.22 and < 0.28 || local < 0) return 0;
        double f = 440 - local * 140 + Math.Sin(t * 2 * Math.PI * 28) * 6;
        double saw = 2 * (local * f % 1) - 1;
        double env = Math.Min(1, local / 0.01) * Math.Min(1, (0.22 - local) / 0.04);
        return saw * env * 0.5;
    });

    /// <summary>Funkgerät nach dem Loslassen: kurzes weißes Rauschen mit Klick am Anfang.</summary>
    public static AudioStreamWav Squelch => _squelch ??= Build(0.22, t =>
    {
        var rng = Random.Shared;
        double noise = rng.NextDouble() * 2 - 1;
        double env = t < 0.004 ? 1 : 0.55 * Math.Min(1, (0.22 - t) / 0.08);
        return noise * env;
    });

    /// <summary>Spielt einen Klang einmal auf einem Bus und räumt den Player danach weg.</summary>
    public static void Play(Node parent, AudioStream stream, string bus = "Master", float volumeDb = 0)
    {
        var player = new AudioStreamPlayer { Stream = stream, Bus = bus, VolumeDb = volumeDb };
        parent.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }

    private static AudioStreamWav Build(double seconds, Func<double, double> sample)
    {
        int n = (int)(seconds * Rate);
        var data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            short v = (short)(Math.Clamp(sample((double)i / Rate), -1, 1) * short.MaxValue);
            data[2 * i] = (byte)(v & 0xff);
            data[2 * i + 1] = (byte)((v >> 8) & 0xff);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false, Data = data };
    }
}
