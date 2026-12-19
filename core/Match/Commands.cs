using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace KommstHierNichtRein.Core.Match;

/// <summary>
/// Befehl eines Spielers an den Host. <see cref="PlayerId"/> kommt nie aus dem Netz: Der Host setzt ihn aus dem
/// Absender, damit niemand für andere handeln kann.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ChooseExcuse), "choose_excuse")]
[JsonDerivedType(typeof(SwapGoal), "swap_goal")]
[JsonDerivedType(typeof(EndPlea), "end_plea")]
[JsonDerivedType(typeof(PlaceBet), "place_bet")]
[JsonDerivedType(typeof(PlayCard), "play_card")]
[JsonDerivedType(typeof(Admit), "admit")]
[JsonDerivedType(typeof(ConfirmCodeword), "confirm_codeword")]
[JsonDerivedType(typeof(GuessOrder), "guess_order")]
[JsonDerivedType(typeof(VoteGoal), "vote_goal")]
[JsonDerivedType(typeof(VoteComplaint), "vote_complaint")]
[JsonDerivedType(typeof(VoteFavorite), "vote_favorite")]
[JsonDerivedType(typeof(ChatFavoriteTally), "chat_favorite_tally")]
[JsonDerivedType(typeof(ReportClubRule), "report_club_rule")]
[JsonDerivedType(typeof(Advance), "advance")]
public abstract record GameCommand
{
    [JsonIgnore]
    public string PlayerId { get; init; } = "";
}

/// <summary>Draft: Ausrede 0 oder 1 wählen.</summary>
public sealed record ChooseExcuse(int Option) : GameCommand;

/// <summary>
/// Draft: Geheimziel einmal pro Partie ohne Punktverlust gegen ein neues tauschen, etwa wenn es dem Gast vor
/// Fremden unangenehm ist (ChatGPT-Prüfung 18.12.2026, F087/F195).
/// </summary>
public sealed record SwapGoal : GameCommand;

/// <summary>Plädoyer beenden (Türsteher oder der vorsprechende Gast).</summary>
public sealed record EndPlea : GameCommand;

/// <summary>Live-Wette auf den vorsprechenden Gast: kommt rein (<c>true</c>) oder fliegt raus.</summary>
public sealed record PlaceBet(bool In) : GameCommand;

/// <summary>Joker der Partie oder (<paramref name="Chaos"/>) Chaos-Karte der Afterhour zünden.</summary>
public sealed record PlayCard(bool Chaos, string? TargetId = null) : GameCommand;

/// <summary>Geheimbund-Keller (5.1): Der Türsteher bestätigt, dass der vorsprechende Gast das Codewort gesagt hat.</summary>
public sealed record ConfirmCodeword : GameCommand;

/// <summary>Urteil des Türstehers.</summary>
public sealed record Admit(IReadOnlyList<string> GuestIds) : GameCommand;

/// <summary>Abgewiesener Gast tippt auf einen der drei Aufträge.</summary>
public sealed record GuessOrder(int Option) : GameCommand;

/// <summary>Hat <paramref name="GuestId"/> sein Geheimziel erfüllt?</summary>
public sealed record VoteGoal(string GuestId, bool Fulfilled) : GameCommand;

/// <summary>Gästelisten-Beschwerde (nur abgewiesene Gäste).</summary>
public sealed record VoteComplaint(bool Complain) : GameCommand;

/// <summary>Publikumsliebling wählen (alle außer Türsteher, nicht sich selbst).</summary>
public sealed record VoteFavorite(string GuestId) : GameCommand;

/// <summary>Streamer-Modus (5.4): Zwischenstand der Chat-Abstimmung, nur vom Host. Gast → Stimmen.</summary>
public sealed record ChatFavoriteTally(IReadOnlyDictionary<string, int> Votes) : GameCommand;

/// <summary>Petz-Button: <paramref name="TargetId"/> hat die Club-Regel gebrochen.</summary>
public sealed record ReportClubRule(string TargetId) : GameCommand;

/// <summary>Host beendet die laufende Phase sofort (Papier-Test, Tests).</summary>
public sealed record Advance : GameCommand;

/// <summary>Antwort des Hosts auf einen Befehl.</summary>
public readonly record struct CommandResult(bool Ok, string? Error)
{
    public static CommandResult Success => new(true, null);
    public static CommandResult Fail(string error) => new(false, error);
}
