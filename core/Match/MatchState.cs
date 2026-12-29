using System.Collections.Generic;
using System.Text.Json.Serialization;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Rules;

namespace KommstHierNichtRein.Core.Match;

// Der komplette Zustand einer Partie als einfache, JSON-taugliche Klassen (Umsetzungsplan 1.10). Der Host hält ihn,
// Clients bekommen nach jedem Schritt eine für sie geschwärzte Kopie (Net/StateView). Karten stehen nur als ID drin;
// Texte holt jeder aus seinem eigenen DeckSet.

public sealed class MatchState
{
    /// <summary>Zählt jede Änderung hoch; Clients verwerfen ältere Snapshots.</summary>
    public int Version { get; set; }
    /// <summary>Nummer der Nacht in dieser Lobby (Revanche zählt hoch); Clients nehmen eine neue Nacht immer an.</summary>
    public int Night { get; set; }
    /// <summary>Kennung dieser Partie, vom Host beim Start vergeben. Damit verbucht jeder die Erfahrung nur einmal,
    /// auch wenn er nach dem Ende neu beitritt. Fehlt bei älteren Hosts.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MatchId { get; set; }
    public List<PlayerState> Players { get; set; } = new();
    /// <summary>Nachfolge-Liste für den Host: aktueller Host zuerst, dann in Beitrittsreihenfolge.</summary>
    public List<string> Successors { get; set; } = new();
    /// <summary>Türsteher je Runde (zu Beginn zufällig festgelegt, Konzept 3.1).</summary>
    public List<string> Bouncers { get; set; } = new();
    /// <summary>Club je Runde.</summary>
    public List<string> Clubs { get; set; } = new();
    public int RoundIndex { get; set; }
    public RoundState Round { get; set; } = new();
    /// <summary>Punkte je Spieler und Runde, nach der Abrechnung.</summary>
    public List<Dictionary<string, int>> Results { get; set; } = new();
    public bool Finished { get; set; }
    /// <summary>VIP-Titel nach der Partie; bei Gleichstand mehrere.</summary>
    public List<string> Vips { get; set; } = new();
    /// <summary>Schon gezogene Aufträge (nur Host und Spiegel; Clients sehen die Liste leer).</summary>
    public List<string> UsedOrders { get; set; } = new();
    /// <summary>Türsteher, deren Runde wegen Verbindungsabbruch nachgeholt wird (E-14 a, je Spieler höchstens einmal).</summary>
    public List<string> Postponed { get; set; } = new();
    /// <summary>Wie oft ein neuer Host übernommen hat (Host-Migration, 3.6).</summary>
    public int Migrations { get; set; }
    /// <summary>Vom Host Rausgeworfene (3.8). Sie kommen in dieser Lobby nicht wieder rein, auch nach einem Host-Wechsel.</summary>
    public List<string> Banned { get; set; } = new();
    /// <summary>VIP-Kordel an der Tür, die der Host freigeschaltet hat (5.6); null = rote Kordel.</summary>
    public string? Rope { get; set; }
}

public sealed class PlayerState
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Score { get; set; }
    /// <summary>Joker der Partie, einmal zündbar.</summary>
    public string? JokerId { get; set; }
    public bool JokerUsed { get; set; }
    /// <summary>Geheimziel getauscht (einmal pro Partie, <see cref="SwapGoal"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool GoalSwapUsed { get; set; }
    /// <summary>Gästelisten-Beschwerde verbraucht (E-04: eine pro Spieler und Partie, eine Ja-Stimme verbraucht sie).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ComplaintUsed { get; set; }
    /// <summary>Runde, in der der Spieler die Praktikanten-Weste trägt (nach „Gefeuert!“).</summary>
    public int? VestRound { get; set; }
    /// <summary>Verbindung weg: steht als „Auf Toilette“-Pappaufsteller in der Schlange, sein Plädoyer wird übersprungen.</summary>
    public bool Away { get; set; }
    /// <summary>Türsteher-Stempel des Spielers (5.6); null = klassisch.</summary>
    public string? Stamp { get; set; }
    /// <summary>Bester Auftritt als Gast für die Ergebniskarte (5.6): meiste Punkte, dann reingekommen, dann der spätere.</summary>
    public Appearance? Best { get; set; }
    /// <summary>Auftritte als Gast in abgerechneten Runden.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Appearances { get; set; }
    /// <summary>Davon reingekommen.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Admitted { get; set; }

    /// <summary>Auftritt verbuchen (Host, nach der Abrechnung).</summary>
    public void Record(Appearance a)
    {
        Appearances++;
        if (a.Admitted) Admitted++;
        if (Best is null || a.Points > Best.Points || (a.Points == Best.Points && a.Admitted && !Best.Admitted)
            || (a.Points == Best.Points && a.Admitted == Best.Admitted)) Best = a;
    }
}

public sealed class RoundState
{
    public int Index { get; set; }
    public Act Act { get; set; }
    public string ClubId { get; set; } = "";
    /// <summary>Erste Runde der Nacht: Die Hausregel des Clubs gilt noch nicht (Konzept 3.1).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool WarmUp { get; set; }
    public string BouncerId { get; set; } = "";
    /// <summary>Auftrag des Türstehers; für andere bis zur Review geschwärzt.</summary>
    public string? OrderId { get; set; }
    public RoundPhase Phase { get; set; }
    /// <summary>Restzeit der Phase in Sekunden. Clients zählen selbst herunter.</summary>
    public double Remaining { get; set; }
    /// <summary>Reihenfolge der Schlange (Spieler-IDs).</summary>
    public List<string> Queue { get; set; } = new();
    /// <summary>Index in <see cref="Queue"/> des Gastes, der gerade vorspricht.</summary>
    public int Current { get; set; }
    public List<GuestState> Guests { get; set; } = new();
    public List<Bet> Bets { get; set; } = new();
    /// <summary>Drei Aufträge zur Auswahl beim Raten, einer davon stimmt.</summary>
    public List<string> GuessOptions { get; set; } = new();
    public RuleOutcome? OrderOutcome { get; set; }
    /// <summary>Gästelisten-Beschwerde: Stimme je abgewiesenem Gast.</summary>
    public Dictionary<string, bool> Complaints { get; set; } = new();
    public List<GoalVote> GoalVotes { get; set; } = new();
    /// <summary>Publikumsliebling: Wähler → Gast.</summary>
    public Dictionary<string, string> FavoriteVotes { get; set; } = new();
    /// <summary>Streamer-Modus (5.4): Der Twitch-Chat wählt den Publikumsliebling, nicht die Spieler.</summary>
    public bool ChatVotes { get; set; }
    /// <summary>Stimmen aus dem Chat je Gast, vom Host gezählt (<see cref="ChatFavoriteTally"/>).</summary>
    public Dictionary<string, int> ChatTally { get; set; } = new();
    public List<ClubReport> Reports { get; set; } = new();
    public List<PlayedCard> PlayedCards { get; set; } = new();
    /// <summary>Von der Razzia laut vorgelesene Regel.</summary>
    public LocalizedText? RevealedRule { get; set; }
    public bool Fired { get; set; }
    /// <summary>Runde ohne Punkte abgebrochen, weil der Türsteher weg war (E-14 a).</summary>
    public bool Aborted { get; set; }
    /// <summary>Geheimbund-Keller (5.1): Codewort (Index in den Codewörtern des Clubs); nur Türsteher und Eingeweihter sehen es bis zur Review.</summary>
    public int? Codeword { get; set; }
    /// <summary>Gast, auf dessen Rollenkarte das Codewort steht; geschwärzt wie <see cref="Codeword"/>.</summary>
    public string? InitiateId { get; set; }
    /// <summary>Zweite Chance (Joker): Dieser abgewiesene Gast legt einen Satz nach, der Türsteher urteilt neu.</summary>
    public string? SecondChanceId { get; set; }
}

public sealed class GuestState
{
    public string PlayerId { get; set; } = "";
    public string RoleId { get; set; } = "";
    /// <summary>Zwei Ausreden zur Wahl; nur der Gast selbst sieht sie.</summary>
    public List<string> ExcuseOptions { get; set; } = new();
    public string? ExcuseId { get; set; }
    public string? GoalId { get; set; }
    /// <summary>Chaos-Karte der Afterhour.</summary>
    public string? ChaosId { get; set; }
    public bool ChaosUsed { get; set; }
    public bool PleaDone { get; set; }
    public bool Admitted { get; set; }
    /// <summary>Per Codewort eingelassen (Geheimbund-Keller); zählt nicht zu den Plätzen beim Urteil (E-06 a). Bis zum
    /// Urteil sieht das nur der Türsteher.</summary>
    public bool ByCodeword { get; set; }
    /// <summary>Getippter Auftrag (Index in <see cref="RoundState.GuessOptions"/>).</summary>
    public int? Guess { get; set; }
    /// <summary>Zeitlupe (Joker) gezündet, bevor der Gast dran war: Sein Plädoyer bekommt die Extrazeit beim Start.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SlowMotion { get; set; }
}

/// <summary>Ein Auftritt als Gast in einer abgerechneten Runde.</summary>
/// <remarks>Kurze JSON-Namen, weil jeder Spieler einen im Snapshot trägt (Grenze 8 KB).</remarks>
public sealed record Appearance(
    [property: JsonPropertyName("r")] string RoleId,
    [property: JsonPropertyName("e")] string? ExcuseId,
    [property: JsonPropertyName("in")] bool Admitted,
    [property: JsonPropertyName("p")] int Points);

public sealed record Bet(string BettorId, string TargetId, bool SaysIn);

public sealed record GoalVote(string VoterId, string GuestId, bool Fulfilled);

public sealed record ClubReport(string ReporterId, string TargetId);

public sealed record PlayedCard(string PlayerId, string CardId, JokerEffect Effect, string? TargetId);
