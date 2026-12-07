using System.Linq;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Geheimbund-Keller (Umsetzungsplan 5.1, E-06 a als Arbeitsannahme).</summary>
public class SecretCellarTests
{
    private static readonly Core.Cards.DeckSet Decks = StartDeckTests.LoadStartDeck();

    private static MatchEngine Cellar(int players) =>
        new(Decks, MatchEngineTests.Players(players), new MatchSettings { Seed = 4, StartClubId = ClubIds.SecretCellar });

    private static void AdvanceTo(MatchEngine e, RoundPhase phase)
    {
        for (int i = 0; i < 50 && e.Round.Phase != phase; i++) Assert.True(e.Apply(new Advance { PlayerId = e.HostId }).Ok);
        Assert.Equal(phase, e.Round.Phase);
    }

    [Fact]
    public void Codewort_SehenNurTuersteherUndEingeweihter()
    {
        var e = Cellar(5);
        var r = e.Round;
        Assert.Equal(ClubIds.SecretCellar, r.ClubId);
        Assert.NotNull(r.Codeword);
        Assert.Contains(r.InitiateId, r.Queue);
        Assert.True(Decks.Clubs.Single(c => c.Id == ClubIds.SecretCellar).Codewords.Count >= 5);

        Assert.Equal(r.Codeword, StateJson.ViewFor(e.State, r.BouncerId).Round.Codeword);
        Assert.Equal(r.Codeword, StateJson.ViewFor(e.State, r.InitiateId!).Round.Codeword);
        string other = r.Queue.First(id => id != r.InitiateId);
        var view = StateJson.ViewFor(e.State, other).Round;
        Assert.Null(view.Codeword);
        Assert.Null(view.InitiateId);

        AdvanceTo(e, RoundPhase.Review);
        Assert.NotNull(StateJson.ViewFor(e.State, other).Round.Codeword);
    }

    [Fact]
    public void Codewort_LaesstSofortRein_ZusaetzlichZuDenPlaetzen()
    {
        var e = Cellar(6);
        AdvanceTo(e, RoundPhase.Plea);
        string first = e.Round.Queue[e.Round.Current];
        Assert.False(e.Apply(new ConfirmCodeword { PlayerId = first }).Ok);
        Assert.True(e.Apply(new ConfirmCodeword { PlayerId = e.Round.BouncerId }).Ok);
        Assert.True(e.Round.Guests.Single(g => g.PlayerId == first).Admitted);
        Assert.Equal(1, e.Round.Current);

        AdvanceTo(e, RoundPhase.Verdict);
        var others = e.Round.Queue.Where(id => id != first).ToList();
        Assert.False(e.Apply(new Admit(new[] { first, others[0] }) { PlayerId = e.Round.BouncerId }).Ok);
        Assert.True(e.Apply(new Admit(others.Take(2).ToList()) { PlayerId = e.Round.BouncerId }).Ok);
        Assert.Equal(3, e.Round.Guests.Count(g => g.Admitted));
    }

    [Fact]
    public void AlleMitCodewort_UrteilEntfaellt()
    {
        var e = Cellar(3);
        AdvanceTo(e, RoundPhase.Plea);
        Assert.True(e.Apply(new ConfirmCodeword { PlayerId = e.Round.BouncerId }).Ok);
        Assert.True(e.Apply(new ConfirmCodeword { PlayerId = e.Round.BouncerId }).Ok);
        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);
        Assert.All(e.Round.Guests, g => Assert.True(g.Admitted));
    }

    [Fact]
    public void AndereClubs_HabenKeinCodewort()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(4), new MatchSettings { Seed = 4, StartClubId = ClubIds.TechnoBunker });
        Assert.Null(e.Round.Codeword);
        AdvanceTo(e, RoundPhase.Plea);
        Assert.False(e.Apply(new ConfirmCodeword { PlayerId = e.Round.BouncerId }).Ok);
    }

    [Fact]
    public void StandardRotation_HatFuenfClubs()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(8), new MatchSettings { Seed = 1, ShortNight = false });
        Assert.Equal(5, e.State.Clubs.Distinct().Count());
    }
}
