using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Rules;

namespace KommstHierNichtRein.Core.Scoring;

/// <summary>Abrechnung einer Runde.</summary>
public sealed record RoundResult(
    IReadOnlyDictionary<string, int> Points,
    bool Fired,
    bool ComplaintUpheld,
    IReadOnlyList<string> GoalsFulfilled,
    IReadOnlyList<string> Favorites,
    IReadOnlyList<string> GuessedOrder);

/// <summary>
/// Rechnet eine Runde nach Konzept 5 ab. Entschieden: E-03 a (Peak-Time verdoppelt alle Punkte), E-04 a
/// (erfolgreiche Beschwerde löst „Gefeuert!“ aus, keine zusätzliche −1; eine Beschwerde pro Spieler und Partie).
/// </summary>
public static class RoundScoring
{
    /// <param name="spentComplaints">Spieler, die ihre eine Beschwerde der Partie schon verbraucht haben (E-04). Sie
    /// enthalten sich; die Mehrheit zählt unter den Abgewiesenen, die noch eine haben.</param>
    public static RoundResult Score(RoundState round, BouncerOrderCard order, IEnumerable<string> players,
        IReadOnlyCollection<string>? spentComplaints = null)
    {
        var points = players.ToDictionary(p => p, _ => 0);
        void Add(string player, int value) => points[player] = points.GetValueOrDefault(player) + value;

        var guests = round.Guests;
        var rejected = guests.Where(g => !g.Admitted).ToList();
        int correct = round.GuessOptions.IndexOf(order.Id);

        foreach (var g in guests.Where(g => g.Admitted)) Add(g.PlayerId, ScoreTable.Admitted);

        var goals = new List<string>();
        foreach (var g in guests)
        {
            var votes = round.GoalVotes.Where(v => v.GuestId == g.PlayerId && v.VoterId != g.PlayerId).ToList();
            if (votes.Count(v => v.Fulfilled) > votes.Count(v => !v.Fulfilled))
            {
                goals.Add(g.PlayerId);
                Add(g.PlayerId, ScoreTable.SecretGoal);
            }
        }

        var guessed = rejected.Where(g => correct >= 0 && g.Guess == correct).Select(g => g.PlayerId).ToList();
        foreach (var id in guessed) Add(id, ScoreTable.GuessedOrder);

        foreach (var bet in round.Bets)
        {
            var target = guests.FirstOrDefault(g => g.PlayerId == bet.TargetId);
            if (target is not null && target.Admitted == bet.SaysIn) Add(bet.BettorId, ScoreTable.CorrectBet);
        }

        var tally = round.ChatVotes
            ? round.ChatTally.Where(t => t.Value > 0 && guests.Any(g => g.PlayerId == t.Key)).ToDictionary(t => t.Key, t => t.Value)
            : round.FavoriteVotes.Values.GroupBy(v => v).ToDictionary(x => x.Key, x => x.Count());
        var favorites = tally.Count == 0 ? new List<string>() : tally.Where(t => t.Value == tally.Values.Max()).Select(t => t.Key).OrderBy(t => t).ToList();
        foreach (var id in favorites) Add(id, ScoreTable.Favorite);

        bool hasGroupRule = order.Ban.Check == RuleCheck.Group || order.Duty.Check == RuleCheck.Group;
        var eligible = rejected.Where(g => spentComplaints is null || !spentComplaints.Contains(g.PlayerId)).ToList();
        bool complaint = hasGroupRule && eligible.Count > 0
            && round.Complaints.Count(c => c.Value && eligible.Any(r => r.PlayerId == c.Key)) * 2 > eligible.Count;
        bool fired = round.OrderOutcome == RuleOutcome.Broken || complaint;

        if (!fired)
        {
            if (guessed.Count == 0) Add(round.BouncerId, ScoreTable.BouncerUndetected);
            foreach (var card in round.PlayedCards.Where(c => c.Effect == JokerEffect.Bribe))
            {
                if (guests.Any(g => g.PlayerId == card.PlayerId && g.Admitted)) Add(round.BouncerId, ScoreTable.Bribe);
            }
        }

        foreach (var report in round.Reports) Add(report.TargetId, ScoreTable.ClubReport);

        if (round.Act == Act.PeakTime)
        {
            foreach (var id in points.Keys.ToList()) points[id] *= ScoreTable.PeakMultiplier;
        }

        return new RoundResult(points, fired, complaint, goals, favorites, guessed);
    }
}
