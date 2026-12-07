namespace KommstHierNichtRein.Core.Scoring;

/// <summary>Punkte-Tabelle aus Konzept 5.</summary>
public static class ScoreTable
{
    public const int Admitted = 3;
    public const int SecretGoal = 2;
    public const int GuessedOrder = 1;
    public const int CorrectBet = 1;
    public const int Favorite = 1;
    public const int BouncerUndetected = 2;
    /// <summary>Joker „Goldene VIP-Kreditkarte“: Sofortpunkt für den Türsteher, wenn er den Gast reinlässt.</summary>
    public const int Bribe = 1;
    /// <summary>Gemeldeter Club-Regelverstoß (Petz-Button).</summary>
    public const int ClubReport = -1;
    /// <summary>Peak-Time: alle Punkte der Runde doppelt, auch die des Türstehers (E-03, Empfehlung a).</summary>
    public const int PeakMultiplier = 2;
}
