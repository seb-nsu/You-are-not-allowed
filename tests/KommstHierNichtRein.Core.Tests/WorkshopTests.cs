using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Workshop;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Eigene Kartenpakete aus dem Deck-Editor und ihr Weg in die Lobby (Umsetzungsplan 5.3).</summary>
public class WorkshopTests
{
    private static readonly DeckSet Decks = StartDeckTests.LoadStartDeck();

    private static PackDraft Sample()
    {
        var pack = PackDraft.Create("Büro-Weihnachtsfeier!", "Sebastian", 4711);
        pack.AddRole("Praktikant mit Glühwein", "Intern with mulled wine", new[] { "uniform" }, true);
        pack.AddRole("Chefin im Rentierpulli", "Boss in a reindeer sweater", new[] { "fancy" }, false);
        pack.AddExcuse("Ich hab den Schlüssel zum Kopierer.", "I have the key to the copier.",
            new[] { "Ohne mich kein Toner", "Der Kopierer vermisst mich", "Ich bin IT" },
            new[] { "No toner without me", "The copier misses me", "I am IT" }, true);
        pack.AddGoal("Erwähne dreimal das Wort Quartalszahlen.", "Say quarterly numbers three times.", true);
        return pack;
    }

    [Fact]
    public void Create_IdAusTitel()
    {
        var pack = Sample();
        Assert.Equal("buero_weihnachtsfeie_04711", pack.Id);
        Assert.Equal("role.intern_with_mulled_wine", pack.Roles[0].Id);
        Assert.Equal(4, pack.CardCount);
    }

    [Fact]
    public void Slug_Grenzfaelle()
    {
        Assert.Equal("karte", PackDraft.Slug("!!!", 10));
        Assert.Equal("aeoeuess", PackDraft.Slug("ÄÖÜß", 10));
        Assert.Equal("abc", PackDraft.Slug("abc def", 4));
    }

    [Fact]
    public void AddRole_GleicherText_EindeutigeId()
    {
        var pack = Sample();
        var again = pack.AddRole("Praktikant", "Intern with mulled wine", new[] { "uniform" }, true);
        Assert.Equal("role.intern_with_mulled_wine_2", again.Id);
        Assert.True(pack.Remove(again.Id));
        Assert.False(pack.Remove("role.gibt_es_nicht"));
    }

    [Fact]
    public void Json_HinUndZurueck_ImDeckFormat()
    {
        var json = Sample().ToJson();
        Assert.Contains("\"stream_safe\": false", json);
        Assert.Contains("\"secret_goals\"", json);
        Assert.Contains("Büro", json);
        var back = PackDraft.FromJson(json);
        Assert.Equal(Sample().ToJson(), back.ToJson());
        Assert.Throws<CardDataException>(() => PackDraft.FromJson("{kaputt"));
    }

    [Fact]
    public void Check_GutesPaket_KeineFehler() => Assert.Empty(Sample().Check(Decks.Tags.RoleTags));

    [Fact]
    public void Check_FindetFehler()
    {
        var pack = new PackDraft { Id = "X", Title = "", Workshop = 9 };
        var errors = pack.Check(Decks.Tags.RoleTags);
        Assert.Contains(errors, e => e.StartsWith("Paketformat"));
        Assert.Contains(errors, e => e.StartsWith("Paket-ID"));
        Assert.Contains(errors, e => e.StartsWith("Titel"));
        Assert.Contains(errors, e => e.Contains("keine Karten"));

        pack = Sample();
        pack.Roles[0].Text.En = new string('x', PackDraft.MaxRole + 1);
        pack.Roles[1].Tags.Add("gibt_es_nicht");
        pack.Roles[1].Id = "Role.Bad";
        pack.Excuses[0].Emergency.De.RemoveAt(0);
        pack.SecretGoals[0].Text.De = " ";
        pack.SecretGoals.Add(new DraftGoal { Id = pack.SecretGoals[0].Id, Text = new DraftText { De = "a", En = "b" } });
        errors = pack.Check(Decks.Tags.RoleTags);
        Assert.Contains(errors, e => e.Contains("länger als"));
        Assert.Contains(errors, e => e.Contains("gibt_es_nicht"));
        Assert.Contains(errors, e => e.Contains("Role.Bad"));
        Assert.Contains(errors, e => e.Contains("Notfall-Stichworte"));
        Assert.Contains(errors, e => e.Contains("Text de fehlt"));
        Assert.Contains(errors, e => e.Contains("doppelte ID"));
    }

    [Fact]
    public void Check_ZuGross()
    {
        var pack = Sample();
        for (int i = 0; i < 140; i++) pack.AddGoal(new string('ä', 70) + i, new string('b', 70) + i, true);
        for (int i = 0; i < 140; i++) pack.AddRole(new string('ü', 40) + i, new string('c', 40) + i, new[] { "food" }, true);
        Assert.Contains(pack.Check(Decks.Tags.RoleTags), e => e.Contains("KB"));
        for (int i = 0; i < 20; i++) pack.AddGoal("x" + i, "y" + i, true);
        Assert.Contains(pack.Check(Decks.Tags.RoleTags), e => e.StartsWith("Geheimziele"));
    }

    [Fact]
    public void Build_PraefixIdsUndMischtInsDeck()
    {
        var built = Sample().Build(Decks.Tags.RoleTags);
        Assert.Equal("role.ws_buero_weihnachtsfeie_04711_intern_with_mulled_wine", built.Roles[0].Id);
        Assert.Equal(3, built.Excuses[0].Emergency.Count);
        Assert.Equal("I am IT", built.Excuses[0].Emergency[2].En);

        var merged = Decks.WithPacks(new[] { built, built });
        Assert.Equal(Decks.Roles.Count + 2, merged.Roles.Count);
        Assert.Equal(Decks.Excuses.Count + 1, merged.Excuses.Count);
        Assert.Equal(Decks.SecretGoals.Count + 1, merged.SecretGoals.Count);
        Assert.Same(Decks.BouncerOrders, merged.BouncerOrders);
        Assert.Same(Decks, Decks.WithPacks(System.Array.Empty<DeckPack>()));
        Assert.Equal(Decks.StreamSafeOnly().Roles.Count + 1, merged.StreamSafeOnly().Roles.Count);

        var broken = Sample();
        broken.Title = "";
        Assert.Throws<CardDataException>(() => broken.Build(Decks.Tags.RoleTags));
    }

    [Fact]
    public void Read_UeberspringtKaputte()
    {
        var (packs, errors) = DeckPacks.Read(new[] { Sample().ToJson(false), "{kaputt", new string(' ', PackDraft.MaxBytes + 1) }, Decks.Tags.RoleTags);
        Assert.Single(packs);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Lobby_HostSchicktPakete_ClientsKennenDieKarten()
    {
        var net = new LoopbackNetwork();
        var host = new HostSession(net.Join("host"), Decks, "Host");
        var c1 = new ClientSession(net.Join("c1"), "host", "Eins");
        for (int i = 0; i < 5; i++) net.PollAll();

        var errors = host.SetPacks(new[] { Sample().ToJson(false), "{kaputt" });
        Assert.Single(errors);
        Assert.Single(host.Packs);
        var late = new ClientSession(net.Join("c2"), "host", "Zwei");
        for (int i = 0; i < 5; i++) net.PollAll();

        Assert.Single(c1.Packs);
        Assert.Single(late.Packs);
        var (packs, _) = DeckPacks.Read(late.Packs, Decks.Tags.RoleTags);
        var clientDecks = Decks.WithPacks(packs);
        Assert.Equal(host.Decks.Roles.Count, clientDecks.Roles.Count);

        host.Start(new MatchSettings { Seed = 1 });
        for (int i = 0; i < 5; i++) net.PollAll();
        Assert.NotNull(late.State);
        Assert.Throws<System.InvalidOperationException>(() => host.SetPacks(System.Array.Empty<string>()));
        Assert.All(late.State!.Round.Guests, g => Assert.Contains(clientDecks.Roles, r => r.Id == g.RoleId));
    }
}
