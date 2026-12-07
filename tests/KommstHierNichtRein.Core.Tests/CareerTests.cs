using System.IO;
using System.Linq;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Progress;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Karrierelevel, Freischaltungen und Ergebniskarte (Umsetzungsplan 5.6).</summary>
public class CareerTests
{
    private static string DataDir() => StartDeckTests.DataDir();

    private static System.Collections.Generic.IReadOnlyList<Unlock> Unlocks() =>
        Career.ReadUnlocks(File.ReadAllText(Path.Combine(DataDir(), "progress", Career.File)));

    private static MatchState Finished()
    {
        var s = new MatchState { Finished = true };
        s.Players.Add(new PlayerState { Id = "a", Name = "Anna", Score = 10 });
        s.Players.Add(new PlayerState { Id = "b", Name = "Ben!", Score = 4 });
        s.Players.Add(new PlayerState { Id = "c", Name = "Cem", Score = 4 });
        s.Vips.Add("a");
        s.Players.First(p => p.Id == "a").Record(new Appearance("role.vampire", "excuse.dj", true, 3));
        s.Players.First(p => p.Id == "a").Record(new Appearance("role.penguin", "excuse.mom", true, 5));
        s.Players.First(p => p.Id == "b").Record(new Appearance("role.banana", "excuse.bus", false, 1));
        s.Players.First(p => p.Id == "b").Record(new Appearance("role.yeti", "excuse.cold", false, 1));
        s.Players.First(p => p.Id == "c").Record(new Appearance("role.robot", "excuse.update", true, 3));
        s.Players.First(p => p.Id == "c").Record(new Appearance("role.sheep", "excuse.wool", false, 0));
        return s;
    }

    [Fact]
    public void Unlocks_DatenSindGueltig()
    {
        var clubs = StartDeckTests.LoadStartDeck().Clubs;
        var palette = File.ReadAllLines(Path.Combine(DataDir(), "..", "..", "docs", "art", "palette-32.hex"));
        var unlocks = Unlocks();

        Assert.Empty(Career.Check(unlocks, clubs.Select(c => c.Id), palette));
        // Jeder Club ohne Prototyp-Markierung ist irgendwann freischaltbar, die Startclubs brauchen keine Freischaltung
        Assert.All(clubs.Where(c => !c.Prototype), c => Assert.Contains(unlocks, u => u.Id == c.Id));
        Assert.DoesNotContain(unlocks, u => clubs.Any(c => c.Prototype && c.Id == u.Id));
        Assert.Contains(unlocks, u => u.Id == "stamp.laser");
        Assert.Contains(unlocks, u => u.Id == "stamp.slime");
        Assert.Contains(unlocks, u => u.Id == "stamp.flames");
    }

    [Fact]
    public void Check_FindetFehler()
    {
        var bad = new[]
        {
            new Unlock(0, UnlockKind.Stamp, "stamp.x", "123456"),
            new Unlock(2, UnlockKind.Club, "club.gibt_es_nicht", ""),
            new Unlock(2, UnlockKind.Rope, "rope.red", "8a1428"),
            new Unlock(3, UnlockKind.Rope, "rope.red", "8a1428"),
        };
        var errors = Career.Check(bad, new[] { "club.a" }, new[] { "8a1428" });
        Assert.Contains(errors, e => e.Contains("stamp.x") && e.Contains("< 1"));
        Assert.Contains(errors, e => e.Contains("stamp.x") && e.Contains("Palette"));
        Assert.Contains(errors, e => e.Contains("club.gibt_es_nicht"));
        Assert.Contains(errors, e => e.Contains("rope.red: doppelt"));
        Assert.Contains(errors, e => e.Contains(Career.DefaultStamp));
        Assert.Contains(errors, e => e.Contains(Career.DefaultRope));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(224, 2)]
    [InlineData(225, 3)]
    [InlineData(375, 4)]
    public void Level_KostenSteigenUm25(int xp, int level) => Assert.Equal(level, Career.Level(xp));

    [Fact]
    public void Progress_ZeigtErfahrungInDerStufe() => Assert.Equal((25, 125), Career.Progress(125));

    [Fact]
    public void MatchXp_MitspielenPunkteUndVip()
    {
        var s = Finished();
        Assert.Equal(Career.XpPerMatch + 10 * Career.XpPerPoint + Career.XpVip, Career.MatchXp(s, "a"));
        Assert.Equal(Career.XpPerMatch + 4 * Career.XpPerPoint, Career.MatchXp(s, "b"));
        Assert.Equal(0, Career.MatchXp(s, "zz"));
        s.Finished = false;
        Assert.Equal(0, Career.MatchXp(s, "a"));
    }

    [Fact]
    public void Profil_PartieVerbuchenUndFreischalten()
    {
        var p = new CareerProfile { Xp = 90 };
        var (before, after) = p.AddMatch(Finished(), "a");
        Assert.Equal((1, 2), (before, after));
        Assert.Equal(1, p.Matches);
        Assert.Equal(1, p.Vips);

        var unlocks = Unlocks();
        Assert.Equal(new[] { "stamp.laser" }, Career.NewUnlocks(unlocks, before, after).Select(u => u.Id));
        Assert.True(p.Choose(unlocks, "stamp.laser"));
        Assert.Equal("stamp.laser", p.Stamp);
        Assert.False(p.Choose(unlocks, "rope.gold"));
        Assert.False(p.Choose(unlocks, "club.wedding"));
        Assert.Equal(Career.DefaultRope, p.Rope);

        Assert.Equal((2, 2), p.AddMatch(new MatchState(), "a"));
    }

    [Fact]
    public void Profil_JsonHinUndZurueck_KaputtIstFrisch()
    {
        var p = new CareerProfile { Xp = 250, Matches = 3, Vips = 1, Stamp = "stamp.laser" };
        var back = CareerProfile.FromJson(p.ToJson());
        Assert.Equal((250, 3, 1, "stamp.laser", Career.DefaultRope), (back.Xp, back.Matches, back.Vips, back.Stamp, back.Rope));
        Assert.Equal(0, CareerProfile.FromJson("{kaputt").Xp);
        Assert.Equal(0, CareerProfile.FromJson(null).Xp);
        Assert.Equal(0, CareerProfile.FromJson("{\"xp\": -5}").Xp);
    }

    [Fact]
    public void Ergebniskarte_BesterAuftrittUndSpitzname()
    {
        var s = Finished();
        var anna = ResultCard.For(s, "a")!;
        Assert.Equal(("role.penguin", "excuse.mom", Nickname.Vip, 1), (anna.RoleId, anna.ExcuseId, anna.Nickname, anna.Rank));

        var ben = ResultCard.For(s, "b")!;
        Assert.Equal(("role.yeti", Nickname.Doorstop, 2), (ben.RoleId, ben.Nickname, ben.Rank));
        Assert.Equal("NICK_DOORSTOP", ben.NicknameKey);
        Assert.Equal("ergebniskarte_ben_20261207.png", ben.FileName("20261207"));

        var cem = ResultCard.For(s, "c")!;
        Assert.Equal(("role.robot", Nickname.Regular, 2), (cem.RoleId, cem.Nickname, cem.Rank));
        Assert.Null(ResultCard.For(s, "zz"));
        Assert.Equal(new[] { "Anna", "Ben!", "Cem" }, ResultCards.All(s).Select(c => c.PlayerName));
    }

    [Theory]
    [InlineData(false, 2, 2, Nickname.Charmer)]
    [InlineData(false, 1, 1, Nickname.Regular)]
    [InlineData(false, 1, 3, Nickname.NightOwl)]
    [InlineData(false, 0, 0, Nickname.NightOwl)]
    [InlineData(true, 0, 3, Nickname.Vip)]
    public void Spitzname_Regeln(bool vip, int admitted, int appearances, Nickname expected) =>
        Assert.Equal(expected, ResultCard.NicknameFor(vip, admitted, appearances));

    [Fact]
    public void Ergebniskarte_DateinameOhneSonderzeichen() =>
        Assert.Equal("ergebniskarte_spieler_x.png", new ResultCard("!!!", Nickname.NightOwl, null, null, 0, 1, 0, 0).FileName("x"));

    [Fact]
    public void Partie_SchreibtAuftritte()
    {
        var e = new MatchEngine(StartDeckTests.LoadStartDeck(), MatchEngineTests.Players(3), new MatchSettings { Seed = 3 });
        for (int i = 0; i < 400 && !e.State.Finished; i++) e.Apply(new Advance { PlayerId = e.HostId });
        Assert.True(e.State.Finished);
        Assert.Equal(3 * 2, e.State.Players.Sum(p => p.Appearances));
        Assert.All(ResultCards.All(e.State), c => Assert.NotNull(c.RoleId));
    }
}

/// <summary>Stempel und Kordel kommen über das Netz bei allen an (5.6).</summary>
public class CosmeticsNetTests
{
    [Fact]
    public void StempelAusHelloUndKordelDesHosts_StehenImZustand()
    {
        var net = new KommstHierNichtRein.Core.Net.LoopbackNetwork();
        var host = new KommstHierNichtRein.Core.Net.HostSession(net.Join("host"), StartDeckTests.LoadStartDeck(), "Host", "stamp.laser");
        var c1 = new KommstHierNichtRein.Core.Net.ClientSession(net.Join("c1"), "host", "Eins", "stamp.flames");
        var c2 = new KommstHierNichtRein.Core.Net.ClientSession(net.Join("c2"), "host", "Zwei");
        for (int i = 0; i < 5; i++) net.PollAll();

        host.Start(new MatchSettings { Seed = 1, Rope = "rope.gold" });
        for (int i = 0; i < 5; i++) net.PollAll();

        var seen = c2.State!;
        Assert.Equal("stamp.laser", seen.Players.Single(p => p.Id == "host").Stamp);
        Assert.Equal("stamp.flames", seen.Players.Single(p => p.Id == "c1").Stamp);
        Assert.Null(seen.Players.Single(p => p.Id == "c2").Stamp);
        Assert.Equal("rope.gold", seen.Rope);
        Assert.NotNull(c1.State);
    }

    [Fact]
    public void FremderBesterAuftritt_ErstAmEndeSichtbar()
    {
        var s = new MatchState();
        s.Players.Add(new PlayerState { Id = "a", Best = new Appearance("role.x", "excuse.y", true, 3) });
        s.Players.Add(new PlayerState { Id = "b", Best = new Appearance("role.z", null, false, 0) });
        var view = KommstHierNichtRein.Core.Net.StateJson.ViewFor(s, "a");
        Assert.NotNull(view.Players[0].Best);
        Assert.Null(view.Players[1].Best);
        s.Finished = true;
        Assert.NotNull(KommstHierNichtRein.Core.Net.StateJson.ViewFor(s, "a").Players[1].Best);
    }
}
