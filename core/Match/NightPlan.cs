using System;

namespace KommstHierNichtRein.Core.Match;

/// <summary>Die drei Akte einer Partie (Konzept 3.2).</summary>
public enum Act : byte
{
    /// <summary>22:00 Uhr, normale Regeln.</summary>
    WarmUp,
    /// <summary>01:00 Uhr, Türsteher mit Megafon, doppelte Punkte (E-03).</summary>
    PeakTime,
    /// <summary>04:00 Uhr, letzte Runde, jeder Gast zieht zusätzlich eine Chaos-Karte.</summary>
    Afterhour,
}

/// <summary>
/// Verteilt die Runden einer Partie auf die drei Akte (Konzept 3.2, [Festgelegt]): letzte Runde Afterhour, die
/// ⌊(N−1)/2⌋ Runden davor Peak-Time, der Rest Warm-up. Beispiele: 3 Runden W·P·A, 5 Runden W W P P A,
/// 8 Runden W W W W P P P A.
/// </summary>
public static class NightPlan
{
    public const int MinPlayers = 3;
    public const int MaxPlayers = 8;

    /// <summary>Akt der Runde <paramref name="round"/> (0-basiert) bei <paramref name="rounds"/> Runden.</summary>
    public static Act ActOf(int round, int rounds)
    {
        if (rounds < 1) throw new ArgumentOutOfRangeException(nameof(rounds), rounds, "mindestens eine Runde");
        if (round < 0 || round >= rounds) throw new ArgumentOutOfRangeException(nameof(round), round, $"0 bis {rounds - 1}");
        if (round == rounds - 1) return Act.Afterhour;
        int peak = (rounds - 1) / 2;
        return round >= rounds - 1 - peak ? Act.PeakTime : Act.WarmUp;
    }

    /// <summary>Alle Akte einer Partie in Reihenfolge.</summary>
    public static Act[] Acts(int rounds)
    {
        var acts = new Act[rounds];
        for (int i = 0; i < rounds; i++) acts[i] = ActOf(i, rounds);
        return acts;
    }
}
