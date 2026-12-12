using System;
using System.Collections.Generic;

namespace KommstHierNichtRein.Core.Match;

/// <summary>Lobby-Optionen einer Partie. Die Standardwerte folgen den Empfehlungen aus Konzept 17.</summary>
public sealed record MatchSettings
{
    /// <summary>Höchstzahl Runden bei „Kurze Nacht“ (E-01).</summary>
    public const int ShortNightRounds = 5;

    /// <summary>Startwert des Zufalls. Gleicher Seed und gleiche Befehle ergeben die gleiche Partie.</summary>
    public int Seed { get; init; }

    /// <summary>„Kurze Nacht“ (E-01, Empfehlung b): ab 6 Spielern höchstens 5 Runden. Aus = jeder einmal Türsteher.</summary>
    public bool ShortNight { get; init; } = true;

    /// <summary>Clubs, durch die die Partie wechselt (E-05: jede Runde ein anderer). Leer = alle Prototyp-Clubs.</summary>
    public IReadOnlyList<string> ClubIds { get; init; } = Array.Empty<string>();

    /// <summary>Startclub, den der VIP der letzten Partie gewählt hat.</summary>
    public string? StartClubId { get; init; }

    /// <summary>Runde 1 ohne Hausregel (Konzept 3.1): Neue lernen erst die Grundregeln. Aus = Hausregel ab Runde 1.</summary>
    public bool WarmUpRound { get; init; } = true;

    /// <summary>VIP-Kordel des Hosts an der Tür (5.6).</summary>
    public string? Rope { get; init; }

    /// <summary>Streamer-Modus (5.4, Konzept 13.6): Der Twitch-Chat wählt den Publikumsliebling.</summary>
    public bool StreamerMode { get; init; }

    /// <summary>Nur Karten aus dem Stream-Safe-Deck (Konzept 9).</summary>
    public bool StreamSafe { get; init; }

    /// <summary>So lange wartet das Urteil auf den Türsteher, danach entscheidet der Zufall (kein Softlock).</summary>
    public double VerdictTimeoutSeconds { get; init; } = 30;

    /// <summary>Zeit zum Raten des Auftrags. Konzept 3.3 gibt der ganzen Abrechnung 15 s; für den Prototyp großzügiger.</summary>
    public double GuessSeconds { get; init; } = 15;

    /// <summary>Zeit für Ziel-Bestätigung, Beschwerde und Publikumsliebling.</summary>
    public double ReviewSeconds { get; init; } = 30;

    /// <summary>Rundenzahl: jeder einmal Türsteher, bei „Kurze Nacht“ ab 6 Spielern höchstens 5.</summary>
    public static int RoundsFor(int players, bool shortNight) =>
        shortNight && players >= 6 ? Math.Min(players, ShortNightRounds) : players;
}
