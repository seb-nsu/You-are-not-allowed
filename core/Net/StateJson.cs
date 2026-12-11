using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Zustand als JSON (Umsetzungsplan 1.10, Konzept 13.3: Snapshot nach jedem Schritt, Ziel unter 8 KB) und die
/// geschwärzte Sicht je Spieler: Niemand bekommt Daten, die er laut Konzept nicht sehen darf.
/// </summary>
public static class StateJson
{
    public const int MaxSnapshotBytes = 8 * 1024;

    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    public static byte[] Serialize(MatchState state) => JsonSerializer.SerializeToUtf8Bytes(state, Options);

    public static MatchState Deserialize(byte[] json) => JsonSerializer.Deserialize<MatchState>(json, Options)!;

    public static MatchState Clone(MatchState state) => Deserialize(Serialize(state));

    /// <summary>
    /// Kopie des Zustands, wie <paramref name="viewerId"/> ihn sehen darf: Auftrag nur für den Türsteher (bis zur
    /// Review), Geheimziele nur für den Gast selbst (bis zur Review), Ausreden-Auswahl, Joker und Chaos-Karten nur für
    /// den Besitzer (bis zur Zündung), fremde Wetten bis zum Stempel, Tipps und Stimmen bis zum Ende der Runde.
    /// </summary>
    public static MatchState ViewFor(MatchState state, string viewerId)
    {
        var view = Clone(state);
        view.UsedOrders.Clear();
        var r = view.Round;
        bool bouncer = r.BouncerId == viewerId;
        bool revealed = r.Phase >= RoundPhase.Review;

        if (!bouncer && !revealed) r.OrderId = null;
        if (!bouncer && r.Phase < RoundPhase.Guess) r.GuessOptions.Clear();
        if (!bouncer && !revealed && r.InitiateId != viewerId)
        {
            r.Codeword = null;
            r.InitiateId = null;
        }
        // Stummes Codewort: Wer per Codewort drin ist, sieht nur der Türsteher, bis das Urteil fällt.
        if (!bouncer && r.Phase < RoundPhase.Stamp) foreach (var g in r.Guests) g.ByCodeword = false;

        foreach (var p in view.Players.Where(p => p.Id != viewerId && !p.JokerUsed)) p.JokerId = null;
        // Ergebniskarte (5.6): fremde beste Auftritte erst am Ende, das hält die Snapshots klein.
        if (!view.Finished) foreach (var p in view.Players.Where(p => p.Id != viewerId)) p.Best = null;
        foreach (var g in r.Guests.Where(g => g.PlayerId != viewerId))
        {
            g.ExcuseOptions.Clear();
            if (!revealed) g.GoalId = null;
            if (!g.ChaosUsed) g.ChaosId = null;
            if (!revealed) g.Guess = null;
        }
        if (r.Phase < RoundPhase.Stamp) r.Bets.RemoveAll(b => b.BettorId != viewerId);
        if (r.Phase < RoundPhase.Done)
        {
            r.GoalVotes.RemoveAll(v => v.VoterId != viewerId);
            foreach (var key in r.Complaints.Keys.Where(k => k != viewerId).ToList()) r.Complaints.Remove(key);
            foreach (var key in r.FavoriteVotes.Keys.Where(k => k != viewerId).ToList()) r.FavoriteVotes.Remove(key);
        }
        return view;
    }
}
