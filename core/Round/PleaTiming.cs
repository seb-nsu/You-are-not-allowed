using System;

namespace KommstHierNichtRein.Core.Round;

/// <summary>
/// Zeiten und Plätze einer Runde nach Spielerzahl (Konzept 3.3 und 3.4, [Festgelegt]).
/// </summary>
public static class PleaTiming
{
    /// <summary>Feste Phasen einer Runde in Sekunden: Draft, Aufstellung, Urteil, Abrechnung.</summary>
    public const int DraftSeconds = 20;
    public const int LineUpSeconds = 10;
    public const int VerdictSeconds = 5;
    public const int ReckoningSeconds = 15;
    public const int FixedSeconds = DraftSeconds + LineUpSeconds + VerdictSeconds + ReckoningSeconds;

    /// <summary>Plädoyerzeit pro Gast: 60 s bei 3–4, 45 s bei 5–6, 35 s bei 7–8 Spielern.</summary>
    public static int PleaSeconds(int players) => Check(players) switch
    {
        <= 4 => 60,
        <= 6 => 45,
        _ => 35,
    };

    /// <summary>Wie viele Gäste der Türsteher reinlässt: 1 bei 3–4 Spielern, sonst 2.</summary>
    public static int Admitted(int players) => Check(players) <= 4 ? 1 : 2;

    /// <summary>Gäste pro Runde: alle außer dem Türsteher.</summary>
    public static int Guests(int players) => Check(players) - 1;

    /// <summary>Geschätzte Dauer einer Runde ohne Übergänge.</summary>
    public static int RoundSeconds(int players) => FixedSeconds + Guests(players) * PleaSeconds(players);

    private static int Check(int players)
    {
        if (players < Match.NightPlan.MinPlayers || players > Match.NightPlan.MaxPlayers)
            throw new ArgumentOutOfRangeException(nameof(players), players, "3 bis 8 Spieler");
        return players;
    }
}
