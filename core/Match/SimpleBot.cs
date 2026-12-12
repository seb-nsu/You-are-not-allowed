using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Core.Match;

/// <summary>
/// Einfacher Mitspieler für Tests und den Chaos-Bot (Umsetzungsplan 1.18). Er kennt nur seine eigene, geschwärzte
/// Sicht und gibt die Befehle zurück, die er jetzt schicken würde. Doppelte Befehle lehnt der Host ab; das ist gewollt.
/// </summary>
public static class SimpleBot
{
    public static IEnumerable<GameCommand> Act(string me, MatchState view)
    {
        if (view.Finished) yield break;
        var r = view.Round;
        var self = r.Guests.FirstOrDefault(g => g.PlayerId == me);
        bool bouncer = r.BouncerId == me;
        switch (r.Phase)
        {
            case RoundPhase.Draft when self is { ExcuseId: null }:
                yield return new ChooseExcuse(view.Version % 2);
                break;
            case RoundPhase.Plea when r.Queue[r.Current] == me:
                yield return new EndPlea();
                break;
            // Geheimbund-Keller: Der Eingeweihte sagt das Codewort (im Test angenommen), der Türsteher-Bot lässt ihn rein.
            case RoundPhase.Plea when bouncer && r.Codeword is not null && r.InitiateId == r.Queue[r.Current]
                && r.Guests.Any(g => g.PlayerId == r.InitiateId && !g.ByCodeword):
                yield return new ConfirmCodeword();
                break;
            case RoundPhase.Plea when self is not null && r.Bets.All(b => b.TargetId != r.Queue[r.Current])
                && r.Bets.Count(b => b.BettorId == me) < PleaTiming.Admitted(view.Players.Count):
                yield return new PlaceBet(true);
                break;
            case RoundPhase.Verdict when bouncer:
            {
                var open = r.Queue.Where(id => r.Guests.Any(g => g.PlayerId == id && !g.ByCodeword)).ToList();
                int n = System.Math.Min(view.Players.Count <= 4 ? 1 : 2, open.Count);
                yield return new Admit(open.Skip(open.Count > n ? 1 : 0).Take(n).ToList());
                break;
            }
            case RoundPhase.Guess when self is { Admitted: false, Guess: null }:
                yield return new GuessOrder(me.Length % 3);
                break;
            case RoundPhase.Review:
                foreach (var g in r.Guests.Where(g => g.PlayerId != me && r.GoalVotes.All(v => v.GuestId != g.PlayerId)))
                    yield return new VoteGoal(g.PlayerId, g.PlayerId.Length % 2 == 0);
                if (!bouncer && !r.ChatVotes && !r.FavoriteVotes.ContainsKey(me))
                    yield return new VoteFavorite(r.Guests.First(g => g.PlayerId != me).PlayerId);
                if (self is { Admitted: false } && !r.Complaints.ContainsKey(me))
                    yield return new VoteComplaint(false);
                break;
        }
    }
}
