namespace KommstHierNichtRein.Core.Round;

/// <summary>
/// Phasen einer Runde (Konzept 3.3). Die fünf Phasen des Konzepts sind hier feiner geschnitten, damit jede Phase genau
/// eine Sache abwartet: Urteil = <see cref="Verdict"/> (Türsteher entscheidet) + <see cref="Stamp"/> (Zeitlupe),
/// Enthüllung &amp; Abrechnung = <see cref="Guess"/> (Auftrag raten) + <see cref="Review"/> (Auftrag offen, Abstimmungen).
/// Die Reihenfolge ist fest; Vergleiche wie <c>phase &gt;= RoundPhase.Review</c> sind gewollt.
/// </summary>
public enum RoundPhase : byte
{
    /// <summary>Karten-Draft: Gäste wählen 1 aus 2 Ausreden.</summary>
    Draft,
    /// <summary>Aufstellung und Club-Check.</summary>
    LineUp,
    /// <summary>Plädoyer und Kreuzverhör, ein Gast nach dem anderen; Live-Wetten der Wartenden.</summary>
    Plea,
    /// <summary>Der Türsteher wählt, wen er reinlässt.</summary>
    Verdict,
    /// <summary>Stempel in Zeitlupe.</summary>
    Stamp,
    /// <summary>Abgewiesene Gäste tippen auf einen von drei Aufträgen.</summary>
    Guess,
    /// <summary>Auftrag und Geheimziele sind offen; Gruppe bestätigt Ziele, Beschwerde, Publikumsliebling.</summary>
    Review,
    /// <summary>Runde abgerechnet. Nur die letzte Runde bleibt hier stehen (Siegerehrung).</summary>
    Done,
}
