using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Rules;
using KommstHierNichtRein.Core.Scoring;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Runden-State-Machine und Partie (Umsetzungsplan 1.9) mit dem echten Startdeck.</summary>
public class MatchEngineTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    internal static List<(string Id, string Name)> Players(int n) =>
        Enumerable.Range(1, n).Select(i => ($"p{i}", $"Spieler {i}")).ToList();

    private static MatchEngine Engine(int players, MatchSettings? settings = null) =>
        new(Decks, Players(players), settings ?? new MatchSettings { Seed = 42 });

    private static T Cmd<T>(T command, string player) where T : GameCommand => command with { PlayerId = player };

    /// <summary>Spielt die Phase bis zum Ziel durch, indem der Host sie beendet.</summary>
    private static void AdvanceTo(MatchEngine e, RoundPhase phase)
    {
        for (int i = 0; i < 50 && e.Round.Phase != phase; i++) Assert.True(e.Apply(Cmd(new Advance(), e.HostId)).Ok);
        Assert.Equal(phase, e.Round.Phase);
    }

    [Theory]
    [InlineData(3, true, 3)]
    [InlineData(5, true, 5)]
    [InlineData(6, true, 5)]
    [InlineData(8, true, 5)]
    [InlineData(6, false, 6)]
    [InlineData(8, false, 8)]
    public void Partie_HatRundenUndTuersteherNachE01(int players, bool shortNight, int rounds)
    {
        var e = Engine(players, new MatchSettings { Seed = 1, ShortNight = shortNight });

        Assert.Equal(rounds, e.Rounds);
        Assert.Equal(rounds, e.State.Bouncers.Distinct().Count());
        Assert.Equal(rounds, e.State.Clubs.Count);
        Assert.Equal(players - 1, e.Round.Guests.Count);
        Assert.DoesNotContain(e.Round.BouncerId, e.Round.Queue);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Partie_LaeuftNurMitTimernBisZurSiegerehrung(int players)
    {
        var e = Engine(players, new MatchSettings { Seed = players, ShortNight = false });
        var acts = new List<Act>();
        int lastRound = -1;
        for (int i = 0; i < 100_000 && !e.State.Finished; i++)
        {
            if (e.Round.Index != lastRound) { acts.Add(e.Round.Act); lastRound = e.Round.Index; }
            e.Tick(1);
        }

        Assert.True(e.State.Finished);
        Assert.Equal(RoundPhase.Done, e.Round.Phase);
        Assert.Equal(NightPlan.Acts(players), acts);
        Assert.Equal(players, e.State.Results.Count);
        Assert.NotEmpty(e.State.Vips);
        Assert.All(e.State.Vips, id => Assert.Equal(e.State.Players.Max(p => p.Score), e.State.Players.Single(p => p.Id == id).Score));
        Assert.False(e.Apply(Cmd(new Advance(), e.HostId)).Ok);
    }

    [Fact]
    public void Partie_GleicherSeedGleicherAblauf()
    {
        var a = Engine(5);
        var b = Engine(5);

        Assert.Equal(a.State.Bouncers, b.State.Bouncers);
        Assert.Equal(a.Round.Guests.Select(g => g.RoleId), b.Round.Guests.Select(g => g.RoleId));
        Assert.Equal(a.Round.OrderId, b.Round.OrderId);
    }

    [Fact]
    public void Partie_PrueftSpielerzahlUndIds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchEngine(Decks, Players(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MatchEngine(Decks, Players(9)));
        Assert.Throws<ArgumentException>(() => new MatchEngine(Decks, new List<(string, string)> { ("a", "A"), ("a", "B"), ("c", "C") }));
        Assert.Throws<ArgumentException>(() => new MatchEngine(Decks, Players(3), new MatchSettings { ClubIds = new[] { "club.gibts_nicht" } }));
    }

    [Fact]
    public void Clubs_WechselnJedeRundeUndStartclubZuerst()
    {
        var e = Engine(5, new MatchSettings { Seed = 3, ClubIds = new[] { "club.techno_bunker", "club.space_lounge", "club.wedding" }, StartClubId = "club.wedding" });

        Assert.Equal("club.wedding", e.State.Clubs[0]);
        Assert.All(e.State.Clubs.Zip(e.State.Clubs.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Equal(3, e.State.Clubs.Take(3).Distinct().Count());
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    public void Auftrag_GreiftAmTisch_UndDieAttrappenAuch(int players)
    {
        // E-20 (30.12.2026): Zu dritt traf vorher jeder zweite Auftrag mit zwei Merkmal-Regeln keinen Gast.
        var roleById = Decks.Roles.ToDictionary(r => r.Id);
        var orderById = Decks.BouncerOrders.ToDictionary(o => o.Id);
        for (int seed = 0; seed < 40; seed++)
        {
            var e = Engine(players, new MatchSettings { Seed = seed });
            var queue = e.Round.Guests.Select(g => roleById[g.RoleId]).ToList();
            Assert.True(OrderCheck.Applies(e.Order, queue), $"Seed {seed}: {e.Order.Id}");
            Assert.All(e.Round.GuessOptions, id => Assert.True(OrderCheck.Applies(orderById[id], queue), $"Seed {seed}: {id}"));
            Assert.Equal(3, e.Round.GuessOptions.Distinct().Count());
        }
    }

    [Fact]
    public void Auftrag_OhneGreifendeAuswahl_NimmtIrgendeinen()
    {
        // Eigene Decks (Workshop) können nur Merkmal-Aufträge enthalten, deren Merkmal niemand trägt.
        var text = new LocalizedText("x", "x");
        var roles = Decks.Roles.Where(r => !r.HasTag("royal")).ToList();
        var orders = Enumerable.Range(1, 3).Select(i => new BouncerOrderCard($"order.nur_adel_{i}",
            new OrderRule(text, RuleCheck.Tag, "royal"), new OrderRule(text, RuleCheck.Tag, "royal"), Array.Empty<string>(), true)).ToList();
        var decks = new DeckSet(roles, Decks.Excuses, Decks.SecretGoals, orders, Decks.Jokers, Decks.Clubs, Decks.Tags);
        var e = new MatchEngine(decks, Players(4), new MatchSettings { Seed = 1 });
        Assert.Contains(e.Order, orders);
    }

    [Fact]
    public void Clubs_AuftragPasstZumClub()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var e = Engine(4, new MatchSettings { Seed = seed, ClubIds = new[] { "club.senior_tea_dance" }, WarmUpRound = false });
            Assert.True(Decks.Clubs.Single(c => c.Id == "club.senior_tea_dance").Allows(e.Order));
            Assert.Contains(e.Round.OrderId, e.Round.GuessOptions);
            Assert.Equal(3, e.Round.GuessOptions.Distinct().Count());
        }
    }

    [Fact]
    public void Zoo_TeiltNurTiereAus()
    {
        var e = Engine(5, new MatchSettings { Seed = 9, ClubIds = new[] { MatchEngine.ZooClubId }, WarmUpRound = false });
        Assert.All(e.Round.Guests, g => Assert.True(e.RoleOf(g.PlayerId).HasTag("animal")));
    }

    [Fact]
    public void Geheimziel_EinmalProPartieTauschbar()
    {
        var e = Engine(5);
        var g = e.Round.Guests[0];
        string before = g.GoalId!;
        Assert.True(e.Apply(Cmd(new SwapGoal(), g.PlayerId)).Ok);
        Assert.NotEqual(before, g.GoalId);
        Assert.DoesNotContain(e.Round.Guests.Skip(1), x => x.GoalId == g.GoalId);
        Assert.True(e.State.Players.Single(p => p.Id == g.PlayerId).GoalSwapUsed);
        Assert.False(e.Apply(Cmd(new SwapGoal(), g.PlayerId)).Ok);
        Assert.False(e.Apply(Cmd(new SwapGoal(), e.Round.BouncerId)).Ok);
        e.Tick(PleaTiming.DraftSeconds);
        Assert.False(e.Apply(Cmd(new SwapGoal(), e.Round.Guests[1].PlayerId)).Ok);
    }

    [Fact]
    public void Draft_JederBekommtKartenUndTimeoutNimmtErsteAusrede()
    {
        var e = Engine(5);
        var g = e.Round.Guests;
        Assert.All(g, x => Assert.Equal(2, x.ExcuseOptions.Distinct().Count()));
        Assert.Equal(g.Count, g.Select(x => x.RoleId).Distinct().Count());
        Assert.All(g, x => Assert.NotNull(x.GoalId));
        Assert.All(e.State.Players, p => Assert.NotNull(p.JokerId));

        Assert.True(e.Apply(Cmd(new ChooseExcuse(1), g[0].PlayerId)).Ok);
        Assert.False(e.Apply(Cmd(new ChooseExcuse(2), g[1].PlayerId)).Ok);
        Assert.False(e.Apply(Cmd(new ChooseExcuse(0), e.Round.BouncerId)).Ok);
        e.Tick(PleaTiming.DraftSeconds);

        Assert.Equal(RoundPhase.LineUp, e.Round.Phase);
        Assert.Equal(g[0].ExcuseOptions[1], g[0].ExcuseId);
        Assert.Equal(g[1].ExcuseOptions[0], g[1].ExcuseId);
        Assert.False(e.Apply(Cmd(new ChooseExcuse(0), g[1].PlayerId)).Ok);
    }

    [Fact]
    public void Draft_EndetSobaldAlleGewaehltHaben()
    {
        var e = Engine(3);
        foreach (var g in e.Round.Guests) e.Apply(Cmd(new ChooseExcuse(0), g.PlayerId));
        Assert.Equal(RoundPhase.LineUp, e.Round.Phase);
    }

    [Fact]
    public void Plaedoyer_ReihumMitWettenUndUrteil()
    {
        var e = Engine(5);
        AdvanceTo(e, RoundPhase.Plea);
        var queue = e.Round.Queue.ToList();
        string first = queue[0], second = queue[1];

        Assert.True(e.Apply(Cmd(new PlaceBet(true), second)).Ok);
        Assert.False(e.Apply(Cmd(new PlaceBet(true), second)).Ok);
        Assert.False(e.Apply(Cmd(new PlaceBet(true), first)).Ok);
        Assert.False(e.Apply(Cmd(new PlaceBet(true), e.Round.BouncerId)).Ok);
        Assert.False(e.Apply(Cmd(new EndPlea(), second)).Ok);
        Assert.True(e.Apply(Cmd(new EndPlea(), first)).Ok);
        Assert.Equal(1, e.Round.Current);
        e.Tick(PleaTiming.PleaSeconds(5));
        Assert.Equal(2, e.Round.Current);
        Assert.True(e.Apply(Cmd(new EndPlea(), e.Round.BouncerId)).Ok);
        Assert.True(e.Apply(Cmd(new EndPlea(), e.Round.BouncerId)).Ok);
        Assert.Equal(RoundPhase.Verdict, e.Round.Phase);
        Assert.False(e.Apply(Cmd(new EndPlea(), e.Round.BouncerId)).Ok);

        Assert.False(e.Apply(Cmd(new Admit(new[] { first, second }), first)).Ok);
        Assert.False(e.Apply(Cmd(new Admit(new[] { first, second, queue[2] }), e.Round.BouncerId)).Ok);
        Assert.False(e.Apply(Cmd(new Admit(new[] { first, e.Round.BouncerId }), e.Round.BouncerId)).Ok);
        Assert.True(e.Apply(Cmd(new Admit(new[] { first, second }), e.Round.BouncerId)).Ok);

        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);
        Assert.NotNull(e.Round.OrderOutcome);
        Assert.Equal(new[] { first, second }.OrderBy(x => x), e.Round.Guests.Where(g => g.Admitted).Select(g => g.PlayerId).OrderBy(x => x));
    }

    [Fact]
    public void Urteil_OhneEntscheidungLostDerZufall()
    {
        var e = Engine(4);
        AdvanceTo(e, RoundPhase.Verdict);
        e.Tick(new MatchSettings().VerdictTimeoutSeconds + 1);
        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);
        Assert.Single(e.Round.Guests, g => g.Admitted);
    }

    [Fact]
    public void Abrechnung_RatenAbstimmenPunkte()
    {
        var e = Engine(5);
        AdvanceTo(e, RoundPhase.Verdict);
        var queue = e.Round.Queue.ToList();
        e.Apply(Cmd(new Admit(new[] { queue[0], queue[1] }), e.Round.BouncerId));
        Assert.False(e.Apply(Cmd(new GuessOrder(0), queue[2])).Ok);
        AdvanceTo(e, RoundPhase.Guess);

        int correct = e.Round.GuessOptions.IndexOf(e.Round.OrderId!);
        Assert.False(e.Apply(Cmd(new GuessOrder(0), queue[0])).Ok);
        Assert.False(e.Apply(Cmd(new GuessOrder(5), queue[2])).Ok);
        Assert.True(e.Apply(Cmd(new GuessOrder(correct), queue[2])).Ok);
        Assert.False(e.Apply(Cmd(new GuessOrder(correct), queue[2])).Ok);
        Assert.True(e.Apply(Cmd(new GuessOrder((correct + 1) % 3), queue[3])).Ok);
        Assert.Equal(RoundPhase.Review, e.Round.Phase);

        Assert.True(e.Apply(Cmd(new VoteGoal(queue[0], true), queue[1])).Ok);
        Assert.True(e.Apply(Cmd(new VoteGoal(queue[0], true), e.Round.BouncerId)).Ok);
        Assert.False(e.Apply(Cmd(new VoteGoal(queue[0], true), queue[0])).Ok);
        Assert.True(e.Apply(Cmd(new VoteFavorite(queue[3]), queue[2])).Ok);
        Assert.False(e.Apply(Cmd(new VoteFavorite(queue[3]), queue[3])).Ok);
        Assert.False(e.Apply(Cmd(new VoteFavorite(queue[3]), e.Round.BouncerId)).Ok);
        Assert.True(e.Apply(Cmd(new VoteComplaint(false), queue[2])).Ok);
        Assert.False(e.Apply(Cmd(new VoteComplaint(true), queue[0])).Ok);

        var act = e.Round.Act;
        string bouncer = e.Round.BouncerId;
        bool broken = e.Round.OrderOutcome == RuleOutcome.Broken;
        AdvanceTo(e, RoundPhase.Draft);

        int m = act == Act.PeakTime ? 2 : 1;
        var pts = e.State.Results[0];
        Assert.Equal((3 + 2) * m, pts[queue[0]]);
        Assert.Equal(3 * m, pts[queue[1]]);
        Assert.Equal(1 * m, pts[queue[2]]);
        Assert.Equal(1 * m, pts[queue[3]]);
        // Einer von zwei Abgewiesenen rät richtig: höchstens die Hälfte, also +2 fürs Einhalten und +1 obendrauf.
        Assert.Equal(broken ? 0 : (ScoreTable.BouncerKept + ScoreTable.BouncerUndetected) * m, pts[bouncer]);
        Assert.Equal(1, e.Round.Index);
        Assert.Equal(broken ? 1 : (int?)null, e.State.Players.Single(p => p.Id == bouncer).VestRound);
    }

    [Fact]
    public void Abstimmungen_NurInDerReview()
    {
        var e = Engine(4);
        var g = e.Round.Queue[0];
        Assert.False(e.Apply(Cmd(new VoteGoal(e.Round.Queue[1], true), g)).Ok);
        Assert.False(e.Apply(Cmd(new VoteComplaint(true), g)).Ok);
        Assert.False(e.Apply(Cmd(new VoteFavorite(e.Round.Queue[1]), g)).Ok);
        Assert.False(e.Apply(Cmd(new PlaceBet(true), g)).Ok);
        Assert.False(e.Apply(Cmd(new Advance(), "p9")).Ok);
        Assert.False(e.Apply(Cmd(new Advance(), e.State.Players.First(p => p.Id != e.HostId).Id)).Ok);
    }

    [Fact]
    public void Petzen_EinmalJeZielUndMinusPunkt()
    {
        var e = Engine(4, new MatchSettings { Seed = 42, WarmUpRound = false });
        var q = e.Round.Queue;
        Assert.False(e.Apply(Cmd(new ReportClubRule(e.Round.BouncerId), q[0])).Ok);
        AdvanceTo(e, RoundPhase.LineUp);
        Assert.True(e.Apply(Cmd(new ReportClubRule(e.Round.BouncerId), q[0])).Ok);
        Assert.False(e.Apply(Cmd(new ReportClubRule(e.Round.BouncerId), q[0])).Ok);
        Assert.False(e.Apply(Cmd(new ReportClubRule(q[0]), q[0])).Ok);
        Assert.False(e.Apply(Cmd(new ReportClubRule("p9"), q[0])).Ok);
        Assert.True(e.Apply(Cmd(new ReportClubRule(q[1]), e.Round.BouncerId)).Ok);
        Assert.Equal(2, e.Round.Reports.Count);
    }

    [Fact]
    public void Wetten_NurKommtRein_SoVieleWiePlaetze()
    {
        var e = Engine(5);
        AdvanceTo(e, RoundPhase.Plea);
        var q = e.Round.Queue.ToList();
        string bettor = q[3];
        Assert.False(e.Apply(Cmd(new PlaceBet(false), bettor)).Ok);
        Assert.True(e.Apply(Cmd(new PlaceBet(true), bettor)).Ok);
        Assert.True(e.Apply(Cmd(new EndPlea(), q[0])).Ok);
        Assert.True(e.Apply(Cmd(new PlaceBet(true), bettor)).Ok);
        Assert.True(e.Apply(Cmd(new EndPlea(), q[1])).Ok);
        Assert.False(e.Apply(Cmd(new PlaceBet(true), bettor)).Ok); // 5 Spieler: 2 Plätze, 2 Tipps
        Assert.Equal(2, e.Round.Bets.Count(b => b.BettorId == bettor));
    }

    [Fact]
    public void Urteil_BannGehtVor_PlaetzeDuerfenNurBeiBannLeerBleiben()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            var e = Engine(5, new MatchSettings { Seed = seed });
            AdvanceTo(e, RoundPhase.Verdict);
            var q = e.Round.Queue.ToList();
            var banned = q.Where(id => OrderCheck.Banned(e.Order.Ban, e.RoleOf(id))).ToList();
            if (e.Order.Ban.Check == RuleCheck.Group)
            {
                Assert.True(e.Apply(Cmd(new Admit(new[] { q[0] }), e.Round.BouncerId)).Ok);
                continue;
            }
            var free = q.Except(banned).ToList();
            if (free.Count >= 2)
            {
                Assert.False(e.Apply(Cmd(new Admit(new[] { free[0] }), e.Round.BouncerId)).Ok);
                continue;
            }
            Assert.True(e.Apply(Cmd(new Admit(free), e.Round.BouncerId)).Ok);
            Assert.NotEqual(RuleOutcome.Broken, e.Round.OrderOutcome);
            return;
        }
    }

    [Fact]
    public void ErsteRunde_OhneHausregel()
    {
        var e = Engine(4, new MatchSettings { Seed = 3, ClubIds = new[] { MatchEngine.ZooClubId } });
        Assert.True(e.Round.WarmUp);
        AdvanceTo(e, RoundPhase.LineUp);
        Assert.False(e.Apply(Cmd(new ReportClubRule(e.Round.BouncerId), e.Round.Queue[0])).Ok);
        AdvanceTo(e, RoundPhase.Draft);
        Assert.Equal(1, e.Round.Index);
        Assert.False(e.Round.WarmUp);
        Assert.All(e.Round.Guests, g => Assert.True(e.RoleOf(g.PlayerId).HasTag("animal")));
    }

    // ---------- Joker ----------

    [Fact]
    public void ChatFavoriteTally_StreamerModus_NurHostInDerReview()
    {
        var e = Engine(4, new MatchSettings { Seed = 42, StreamerMode = true });
        Assert.True(e.Round.ChatVotes);
        var queue = e.Round.Queue.ToList();
        var votes = new Dictionary<string, int> { [queue[0]] = 3, [queue[1]] = 0 };
        Assert.False(e.Apply(Cmd(new ChatFavoriteTally(votes), e.HostId)).Ok);
        AdvanceTo(e, RoundPhase.Review);

        string notHost = e.State.Players.First(p => p.Id != e.HostId).Id;
        Assert.False(e.Apply(Cmd(new ChatFavoriteTally(votes), notHost)).Ok);
        Assert.False(e.Apply(Cmd(new ChatFavoriteTally(new Dictionary<string, int> { ["zz"] = 1 }), e.HostId)).Ok);
        Assert.False(e.Apply(Cmd(new VoteFavorite(queue[0]), queue[1])).Ok);
        Assert.True(e.Apply(Cmd(new ChatFavoriteTally(votes), e.HostId)).Ok);
        Assert.Equal(new Dictionary<string, int> { [queue[0]] = 3 }, e.Round.ChatTally);
    }

    [Fact]
    public void ChatFavoriteTally_OhneStreamerModus_Abgelehnt()
    {
        var e = Engine(4);
        AdvanceTo(e, RoundPhase.Review);
        Assert.False(e.Apply(Cmd(new ChatFavoriteTally(new Dictionary<string, int>()), e.HostId)).Ok);
    }

    private static MatchEngine WithJoker(JokerEffect effect, int players = 5)
    {
        var e = Engine(players);
        var id = Decks.Jokers.First(j => j.Effect == effect).Id;
        foreach (var p in e.State.Players) p.JokerId = id;
        return e;
    }

    [Fact]
    public void Joker_VordraengelnTauschtPlaetze()
    {
        var e = WithJoker(JokerEffect.CutInLine);
        Assert.False(e.Apply(Cmd(new PlayCard(false, e.Round.Queue[1]), e.Round.Queue[0])).Ok); // Draft
        AdvanceTo(e, RoundPhase.LineUp);
        var before = e.Round.Queue.ToList();

        Assert.False(e.Apply(Cmd(new PlayCard(false), before[3])).Ok);
        Assert.False(e.Apply(Cmd(new PlayCard(false, before[3]), before[3])).Ok);
        Assert.False(e.Apply(Cmd(new PlayCard(false, before[0]), e.Round.BouncerId)).Ok);
        Assert.True(e.Apply(Cmd(new PlayCard(false, before[0]), before[3])).Ok);
        Assert.Equal(before[3], e.Round.Queue[0]);
        Assert.Equal(before[0], e.Round.Queue[3]);
        Assert.False(e.Apply(Cmd(new PlayCard(false, before[1]), before[3])).Ok);
        Assert.False(e.Apply(Cmd(new PlayCard(true, before[1]), before[3])).Ok);
    }

    [Fact]
    public void Joker_VordraengelnNurMitWartenden()
    {
        var e = WithJoker(JokerEffect.CutInLine);
        AdvanceTo(e, RoundPhase.Plea);
        var q = e.Round.Queue.ToList();
        Assert.False(e.Apply(Cmd(new PlayCard(false, q[0]), q[3])).Ok);
        Assert.True(e.Apply(Cmd(new PlayCard(false, q[2]), q[3])).Ok);
    }

    [Fact]
    public void Joker_IdentitaetsdiebstahlTauschtRolleUndAusrede()
    {
        var e = WithJoker(JokerEffect.IdentityTheft);
        AdvanceTo(e, RoundPhase.LineUp);
        var q = e.Round.Queue;
        var front = e.Round.Guests.Single(g => g.PlayerId == q[0]);
        var me = e.Round.Guests.Single(g => g.PlayerId == q[1]);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[1])).Ok); // Vordermann spricht noch nicht

        AdvanceTo(e, RoundPhase.Plea);
        var (role, excuse) = (front.RoleId, front.ExcuseId);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[0])).Ok);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[2])).Ok); // Vordermann von q[2] spricht nicht
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[1])).Ok);
        Assert.Equal(role, me.RoleId);
        Assert.Equal(excuse, me.ExcuseId);
        Assert.Equal(q[0], e.Round.PlayedCards.Single().TargetId);
    }

    [Fact]
    public void Joker_IdentitaetsdiebstahlNichtMehrNachDemPlaedoyer()
    {
        var e = WithJoker(JokerEffect.IdentityTheft);
        AdvanceTo(e, RoundPhase.Plea);
        var q = e.Round.Queue.ToList();
        Assert.True(e.Apply(Cmd(new Advance(), e.HostId)).Ok); // q[0] fertig, q[1] spricht
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[1])).Ok);
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[2])).Ok);
    }

    [Fact]
    public void Joker_ZeitlupeGibtFuenfzehnSekunden()
    {
        var e = WithJoker(JokerEffect.SlowMotion);
        int plea = PleaTiming.PleaSeconds(5);
        AdvanceTo(e, RoundPhase.LineUp);
        var q = e.Round.Queue.ToList();
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[1])).Ok); // vorab gezündet
        AdvanceTo(e, RoundPhase.Plea);
        Assert.Equal(plea, e.Round.Remaining);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[1])).Ok); // Joker verbraucht

        Assert.True(e.Apply(Cmd(new Advance(), e.HostId)).Ok);
        Assert.Equal(q[1], e.Round.Queue[e.Round.Current]);
        Assert.Equal(plea + MatchEngine.SlowMotionSeconds, e.Round.Remaining);

        Assert.True(e.Apply(Cmd(new Advance(), e.HostId)).Ok);
        Assert.Equal(plea, e.Round.Remaining); // Bonus gilt nur einmal
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[0])).Ok); // q[0] ist schon fertig
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[2])).Ok); // mitten im eigenen Plädoyer
        Assert.Equal(plea + MatchEngine.SlowMotionSeconds, e.Round.Remaining);
    }

    [Fact]
    public void Joker_ZweiteChanceUrteiltNeu()
    {
        var e = WithJoker(JokerEffect.SecondChance);
        AdvanceTo(e, RoundPhase.LineUp);
        var q = e.Round.Queue.ToList();
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[2])).Ok); // erst nach dem Urteil
        AdvanceTo(e, RoundPhase.Verdict);
        string bouncer = e.Round.BouncerId;
        Assert.True(e.Apply(Cmd(new Admit(new[] { q[0], q[1] }), bouncer)).Ok);
        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);

        Assert.False(e.Apply(Cmd(new PlayCard(false), q[0])).Ok); // ist schon drin
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[2])).Ok);
        Assert.Equal(RoundPhase.Verdict, e.Round.Phase);
        Assert.Equal(q[2], e.Round.SecondChanceId);
        Assert.Equal(MatchEngine.SecondChanceSeconds, e.Round.Remaining);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[3])).Ok); // gerade legt schon jemand nach

        Assert.True(e.Apply(Cmd(new Admit(new[] { q[0], q[2] }), bouncer)).Ok);
        Assert.Null(e.Round.SecondChanceId);
        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);
        Assert.True(e.Round.Guests.Single(g => g.PlayerId == q[2]).Admitted);
        Assert.False(e.Round.Guests.Single(g => g.PlayerId == q[1]).Admitted);
        Assert.False(e.Apply(Cmd(new PlayCard(false), q[3])).Ok); // einmal pro Runde
    }

    [Fact]
    public void Joker_ZweiteChanceOhneNeuesUrteilBleibtEsDabei()
    {
        var e = WithJoker(JokerEffect.SecondChance);
        AdvanceTo(e, RoundPhase.Verdict);
        var q = e.Round.Queue.ToList();
        Assert.True(e.Apply(Cmd(new Admit(new[] { q[0], q[1] }), e.Round.BouncerId)).Ok);
        Assert.True(e.Apply(Cmd(new PlayCard(false), q[3])).Ok);
        e.Tick(MatchEngine.SecondChanceSeconds + 0.5);
        Assert.Equal(RoundPhase.Stamp, e.Round.Phase);
        Assert.Equal(new[] { q[0], q[1] }, e.Round.Guests.Where(g => g.Admitted).Select(g => g.PlayerId).OrderBy(id => q.IndexOf(id)));
    }

    [Fact]
    public void Joker_RazziaLiestEineRegelVor()
    {
        var e = WithJoker(JokerEffect.Raid);
        AdvanceTo(e, RoundPhase.Plea);
        Assert.True(e.Apply(Cmd(new PlayCard(false), e.Round.Queue[1])).Ok);
        Assert.Contains(e.Round.RevealedRule, new[] { e.Order.Ban.Text, e.Order.Duty.Text });
    }

    [Fact]
    public void Joker_BestechungGibtDemTuersteherEinenPunkt()
    {
        var e = WithJoker(JokerEffect.Bribe, players: 3);
        AdvanceTo(e, RoundPhase.LineUp);
        var briber = e.Round.Queue[0];
        Assert.True(e.Apply(Cmd(new PlayCard(false), briber)).Ok);
        AdvanceTo(e, RoundPhase.Verdict);
        string bouncer = e.Round.BouncerId;
        e.Apply(Cmd(new Admit(new[] { briber }), bouncer));
        bool broken = e.Round.OrderOutcome == RuleOutcome.Broken;
        var other = e.Round.Queue.Single(q => q != briber);
        AdvanceTo(e, RoundPhase.Guess);
        e.Apply(Cmd(new GuessOrder((e.Round.GuessOptions.IndexOf(e.Round.OrderId!) + 1) % 3), other));
        AdvanceTo(e, RoundPhase.Draft);

        Assert.Equal(broken ? 0 : ScoringBribeAndUndetected(), e.State.Results[0][bouncer]);
    }

    private static int ScoringBribeAndUndetected() => ScoreTable.Bribe + ScoreTable.BouncerKept + ScoreTable.BouncerUndetected;

    [Fact]
    public void Afterhour_JederGastHatEineChaosKarte()
    {
        var e = Engine(3);
        while (e.Round.Act != Act.Afterhour) AdvanceTo(e, e.Round.Phase == RoundPhase.Review ? RoundPhase.Draft : e.Round.Phase + 1);
        Assert.All(e.Round.Guests, g => Assert.NotNull(g.ChaosId));
        AdvanceTo(e, RoundPhase.LineUp);
        var g0 = e.Round.Queue[0];
        var effect = Decks.Jokers.Single(j => j.Id == e.Round.Guests.Single(g => g.PlayerId == g0).ChaosId).Effect;
        var target = effect == JokerEffect.CutInLine ? e.Round.Queue[1] : null;
        bool ok = e.Apply(Cmd(new PlayCard(true, target), g0)).Ok;
        Assert.Equal(effect is not (JokerEffect.IdentityTheft or JokerEffect.SecondChance), ok);
    }

    [Fact]
    public void Beschwerde_NurEinmalProPartie()
    {
        var e = Engine(4);
        AdvanceTo(e, RoundPhase.Review);
        var first = e.Round.Guests.Where(g => !g.Admitted).Select(g => g.PlayerId).ToList();
        Assert.True(e.Apply(Cmd(new VoteComplaint(true), first[0])).Ok);
        Assert.True(e.Apply(Cmd(new VoteComplaint(false), first[1])).Ok);
        Assert.False(e.State.Players.Single(p => p.Id == first[0]).ComplaintUsed); // erst mit der Abrechnung verbraucht
        AdvanceTo(e, RoundPhase.Draft);
        Assert.True(e.State.Players.Single(p => p.Id == first[0]).ComplaintUsed);
        Assert.False(e.State.Players.Single(p => p.Id == first[1]).ComplaintUsed);

        for (int round = 1; round < e.Rounds; round++)
        {
            AdvanceTo(e, RoundPhase.Review);
            foreach (var g in e.Round.Guests.Where(g => !g.Admitted))
            {
                bool used = e.State.Players.Single(p => p.Id == g.PlayerId).ComplaintUsed;
                Assert.Equal(!used, e.Apply(Cmd(new VoteComplaint(true), g.PlayerId)).Ok);
                Assert.True(e.Apply(Cmd(new VoteComplaint(false), g.PlayerId)).Ok); // Nein geht immer
            }
            if (round + 1 < e.Rounds) AdvanceTo(e, RoundPhase.Draft);
        }
    }

    [Fact]
    public void StreamSafe_NurFreigegebeneKarten()
    {
        var e = Engine(5, new MatchSettings { Seed = 5, StreamSafe = true });
        Assert.All(e.Round.Guests, g => Assert.True(Decks.Roles.Single(r => r.Id == g.RoleId).StreamSafe));
        Assert.True(e.Order.StreamSafe);
    }

    [Fact]
    public void Aenderungen_ErhoehenDieVersion()
    {
        var e = Engine(3);
        int changes = 0;
        e.Changed += _ => changes++;
        int v = e.State.Version;
        e.Tick(1);
        Assert.Equal(v, e.State.Version);
        e.Tick(PleaTiming.DraftSeconds);
        Assert.Equal(v + 1, e.State.Version);
        Assert.False(e.Apply(Cmd(new ChooseExcuse(0), e.Round.Queue[0])).Ok);
        Assert.Equal(1, changes);
        e.Tick(0);
        Assert.Equal(1, changes);
    }
}

/// <summary>Dauertest: viele Nächte mit zufälligen, oft unsinnigen Befehlen. Keine Ausnahme, kein Softlock.</summary>
public class MatchSoakTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Naechte_MitZufallsBefehlenEndenImmer(int players)
    {
        for (int night = 0; night < 25; night++)
        {
            var rng = new Random(night * 10 + players);
            var e = new MatchEngine(Decks, MatchEngineTests.Players(players), new MatchSettings { Seed = night, ShortNight = night % 2 == 0 });
            var ids = e.State.Players.Select(p => p.Id).ToList();
            for (int step = 0; step < 50_000 && !e.State.Finished; step++)
            {
                string who = ids[rng.Next(ids.Count)];
                string other = ids[rng.Next(ids.Count)];
                GameCommand cmd = rng.Next(12) switch
                {
                    0 => new ChooseExcuse(rng.Next(3)),
                    1 => new EndPlea(),
                    2 => new PlaceBet(rng.Next(2) == 0),
                    3 => new PlayCard(rng.Next(2) == 0, other),
                    4 => new Admit(ids.OrderBy(_ => rng.Next()).Take(rng.Next(1, 3)).ToList()),
                    5 => new GuessOrder(rng.Next(4)),
                    6 => new VoteGoal(other, rng.Next(2) == 0),
                    7 => new VoteComplaint(rng.Next(2) == 0),
                    8 => new VoteFavorite(other),
                    9 => new ReportClubRule(other),
                    10 => new Advance(),
                    _ => new EndPlea(),
                };
                e.Apply(cmd with { PlayerId = who });
                e.Tick(rng.NextDouble() * 3);
            }
            Assert.True(e.State.Finished, $"{players} Spieler, Nacht {night}: Runde {e.Round.Index}, Phase {e.Round.Phase}");
            Assert.Equal(e.Rounds, e.State.Results.Count);
            Assert.Equal(e.State.Results.Sum(r => r.Values.Sum()), e.State.Players.Sum(p => p.Score));
        }
    }
}
