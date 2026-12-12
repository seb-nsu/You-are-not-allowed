using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Clips;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Round;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Steam-Timeline-Markierungen (Umsetzungsplan 1.17) aus einer ganzen Partie mit Host-Vorspulen.</summary>
public class TimelineMarkersTests
{
    private static readonly Cards.DeckSet Decks = StartDeckTests.LoadStartDeck();

    private static List<TimelineMarker> PlayNight(int players, out MatchEngine engine)
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(players), new MatchSettings { Seed = 7 });
        var markers = new List<TimelineMarker>();
        MatchState? before = null;
        void Step()
        {
            var now = StateJson.Clone(e.State);
            markers.AddRange(TimelineMarkers.Diff(before, now));
            before = now;
        }
        Step();
        for (int i = 0; i < 500 && !e.State.Finished; i++)
        {
            if (e.Round.Phase == RoundPhase.LineUp && e.Round.Reports.Count == 0 && !e.Round.WarmUp)
            {
                var target = e.Round.Queue[0];
                var reporter = e.State.Players.First(p => p.Id != target).Id;
                Assert.True(e.Apply(new ReportClubRule(target) { PlayerId = reporter }).Ok);
                Step();
            }
            Assert.True(e.Apply(new Advance { PlayerId = e.HostId }).Ok);
            Step();
        }
        engine = e;
        return markers;
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    public void One_verdict_and_reveal_per_round_and_one_vip(int players)
    {
        var markers = PlayNight(players, out var e);
        int rounds = e.State.Bouncers.Count;
        Assert.Equal(rounds, markers.Count(m => m.Kind == MarkerKind.Verdict));
        Assert.Equal(rounds, markers.Count(m => m.Kind == MarkerKind.Reveal));
        Assert.Equal(rounds - 1, markers.Count(m => m.Kind == MarkerKind.Snitch)); // Runde 1 ohne Hausregel, kein Petzen
        var vip = Assert.Single(markers, m => m.Kind == MarkerKind.Vip);
        Assert.Contains(vip.SubjectId, e.State.Vips);
    }

    [Fact]
    public void Markers_respect_steam_limits()
    {
        foreach (var m in PlayNight(4, out _))
        {
            Assert.InRange(m.DurationSeconds, 1f, TimelineMarkers.MaxDurationSeconds);
            Assert.InRange(m.Priority, 0u, 1000u);
        }
    }

    [Fact]
    public void Same_state_gives_no_markers()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(3), new MatchSettings { Seed = 1 });
        var s = StateJson.Clone(e.State);
        Assert.Empty(TimelineMarkers.Diff(s, StateJson.Clone(s)));
    }

    [Fact]
    public void Played_card_gives_a_marker()
    {
        var e = new MatchEngine(Decks, MatchEngineTests.Players(3), new MatchSettings { Seed = 1 });
        var before = StateJson.Clone(e.State);
        var after = StateJson.Clone(e.State);
        after.Round.PlayedCards.Add(new PlayedCard("p2", "joker.x", Cards.JokerEffect.Raid, null));
        var m = Assert.Single(TimelineMarkers.Diff(before, after));
        Assert.Equal(MarkerKind.CardPlayed, m.Kind);
        Assert.Equal("p2", m.SubjectId);
    }
}
