using System;
using System.Collections.Generic;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Rules;
using KommstHierNichtRein.Core.Scoring;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Punkte nach Konzept 5 mit den Arbeitsannahmen E-03 a und E-04 a.</summary>
public class RoundScoringTests
{
    private static readonly LocalizedText T = new("x", "x");
    private static readonly BouncerOrderCard TagOrder = new("order.tag", new OrderRule(T, RuleCheck.Tag, "animal"), new OrderRule(T, RuleCheck.Tag, "hat"), Array.Empty<string>(), true);
    private static readonly BouncerOrderCard GroupOrder = new("order.group", new OrderRule(T, RuleCheck.Group, null), new OrderRule(T, RuleCheck.Tag, "hat"), Array.Empty<string>(), true);
    private static readonly string[] Players = { "b", "g1", "g2", "g3", "g4" };

    private static RoundState Round(BouncerOrderCard order, Act act = Act.WarmUp) => new()
    {
        Act = act,
        BouncerId = "b",
        OrderId = order.Id,
        OrderOutcome = RuleOutcome.Kept,
        GuessOptions = new List<string> { "order.a", order.Id, "order.b" },
        Guests = new List<GuestState>
        {
            new() { PlayerId = "g1", Admitted = true },
            new() { PlayerId = "g2", Admitted = true },
            new() { PlayerId = "g3", Guess = 0 },
            new() { PlayerId = "g4", Guess = 2 },
        },
    };

    [Fact]
    public void Score_EingelassenUndTuersteherUnentdeckt()
    {
        var r = RoundScoring.Score(Round(TagOrder), TagOrder, Players);

        Assert.Equal(ScoreTable.Admitted, r.Points["g1"]);
        Assert.Equal(ScoreTable.Admitted, r.Points["g2"]);
        Assert.Equal(0, r.Points["g3"]);
        Assert.Equal(ScoreTable.BouncerUndetected, r.Points["b"]);
        Assert.False(r.Fired);
    }

    [Fact]
    public void Score_RichtigGeratenKostetDenTuersteherSeinePunkte()
    {
        var round = Round(TagOrder);
        round.Guests[2].Guess = 1;
        var r = RoundScoring.Score(round, TagOrder, Players);

        Assert.Equal(ScoreTable.GuessedOrder, r.Points["g3"]);
        Assert.Equal(0, r.Points["b"]);
        Assert.Equal(new[] { "g3" }, r.GuessedOrder);
    }

    [Fact]
    public void Score_ZielWetteLieblingPetzen()
    {
        var round = Round(TagOrder);
        round.GoalVotes.AddRange(new[] { new GoalVote("g2", "g3", true), new GoalVote("b", "g3", true), new GoalVote("g4", "g3", false), new GoalVote("g3", "g3", true) });
        round.GoalVotes.AddRange(new[] { new GoalVote("g2", "g4", true), new GoalVote("b", "g4", false) });
        round.Bets.AddRange(new[] { new Bet("g3", "g1", true), new Bet("g4", "g1", false), new Bet("g1", "g3", false), new Bet("g1", "zz", false) });
        round.FavoriteVotes["g1"] = "g4";
        round.FavoriteVotes["g2"] = "g4";
        round.FavoriteVotes["g3"] = "g1";
        round.Reports.Add(new ClubReport("g1", "g2"));
        var r = RoundScoring.Score(round, TagOrder, Players);

        Assert.Equal(new[] { "g3" }, r.GoalsFulfilled);
        Assert.Equal(ScoreTable.SecretGoal + ScoreTable.CorrectBet, r.Points["g3"]);
        Assert.Equal(ScoreTable.Favorite, r.Points["g4"]);
        Assert.Equal(ScoreTable.Admitted + ScoreTable.CorrectBet, r.Points["g1"]);
        Assert.Equal(ScoreTable.Admitted + ScoreTable.ClubReport, r.Points["g2"]);
    }

    [Fact]
    public void Score_StreamerModus_ChatWaehltStattSpieler()
    {
        var round = Round(TagOrder);
        round.ChatVotes = true;
        round.FavoriteVotes["g1"] = "g4";
        round.ChatTally["g2"] = 12;
        round.ChatTally["g3"] = 5;
        round.ChatTally["zz"] = 99;
        var r = RoundScoring.Score(round, TagOrder, Players);
        Assert.Equal(new[] { "g2" }, r.Favorites);
    }

    [Fact]
    public void Score_StreamerModus_OhneChatStimmenKeinLiebling()
    {
        var round = Round(TagOrder);
        round.ChatVotes = true;
        round.FavoriteVotes["g1"] = "g4";
        Assert.Empty(RoundScoring.Score(round, TagOrder, Players).Favorites);
    }

    [Fact]
    public void Score_GleichstandBeimLieblingBelohntAlle()
    {
        var round = Round(TagOrder);
        round.FavoriteVotes["g1"] = "g3";
        round.FavoriteVotes["g3"] = "g4";
        var r = RoundScoring.Score(round, TagOrder, Players);
        Assert.Equal(new[] { "g3", "g4" }, r.Favorites);
    }

    [Fact]
    public void Score_GebrocheneRegelHeisstGefeuert()
    {
        var round = Round(TagOrder);
        round.OrderOutcome = RuleOutcome.Broken;
        round.PlayedCards.Add(new PlayedCard("g1", "joker.gold_card", JokerEffect.Bribe, null));
        var r = RoundScoring.Score(round, TagOrder, Players);

        Assert.True(r.Fired);
        Assert.Equal(0, r.Points["b"]);
    }

    [Fact]
    public void Score_BestechungZaehltNurBeiEinlass()
    {
        var round = Round(TagOrder);
        round.PlayedCards.Add(new PlayedCard("g1", "joker.gold_card", JokerEffect.Bribe, null));
        round.PlayedCards.Add(new PlayedCard("g3", "joker.gold_card", JokerEffect.Bribe, null));
        var r = RoundScoring.Score(round, TagOrder, Players);
        Assert.Equal(ScoreTable.BouncerUndetected + ScoreTable.Bribe, r.Points["b"]);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void Score_BeschwerdeNurMitMehrheitUndGruppenRegel(bool g3, bool g4, bool upheld)
    {
        var round = Round(GroupOrder);
        round.Complaints["g3"] = g3;
        round.Complaints["g4"] = g4;
        round.Complaints["g1"] = true; // eingelassen, zählt nicht
        var r = RoundScoring.Score(round, GroupOrder, Players);

        Assert.Equal(upheld, r.ComplaintUpheld);
        Assert.Equal(upheld, r.Fired);
    }

    [Fact]
    public void Score_VerbrauchteBeschwerdeEnthaeltSich()
    {
        var round = Round(GroupOrder);
        round.Complaints["g3"] = true;
        Assert.False(RoundScoring.Score(round, GroupOrder, Players).ComplaintUpheld); // 1 von 2
        Assert.True(RoundScoring.Score(round, GroupOrder, Players, spentComplaints: new[] { "g4" }).ComplaintUpheld); // 1 von 1
        Assert.False(RoundScoring.Score(round, GroupOrder, Players, spentComplaints: new[] { "g3", "g4" }).ComplaintUpheld);
    }

    [Fact]
    public void Score_BeschwerdeOhneGruppenRegelGreiftNicht()
    {
        var round = Round(TagOrder);
        round.Complaints["g3"] = true;
        round.Complaints["g4"] = true;
        Assert.False(RoundScoring.Score(round, TagOrder, Players).Fired);
    }

    [Fact]
    public void Score_PeakTimeVerdoppeltAlles()
    {
        var round = Round(TagOrder, Act.PeakTime);
        round.Reports.Add(new ClubReport("g1", "g3"));
        var r = RoundScoring.Score(round, TagOrder, Players);

        Assert.Equal(2 * ScoreTable.Admitted, r.Points["g1"]);
        Assert.Equal(2 * ScoreTable.BouncerUndetected, r.Points["b"]);
        Assert.Equal(2 * ScoreTable.ClubReport, r.Points["g3"]);
    }
}
