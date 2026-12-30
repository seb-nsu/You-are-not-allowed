using System;
using System.IO;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Rules;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Das Startdeck in game/data/ lädt vollständig und hält die Regeln aus Konzept 4 ein.</summary>
public class StartDeckTests
{
    internal static string DataDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, ".godot-version"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Repo-Wurzel nicht gefunden"), "game", "data");
    }

    internal static DeckSet LoadStartDeck() => DeckSet.Load(p => File.ReadAllText(Path.Combine(DataDir(), p)));

    [Fact]
    public void StartDeck_LaedtAlleStapel()
    {
        var set = LoadStartDeck();

        Assert.True(set.Roles.Count >= 40);
        Assert.True(set.Excuses.Count >= 40);
        Assert.True(set.SecretGoals.Count >= 20);
        Assert.True(set.BouncerOrders.Count >= 15);
        Assert.Equal(Enum.GetValues<JokerEffect>().Length, set.Jokers.Select(j => j.Effect).Distinct().Count());
        Assert.Contains(set.Clubs, c => c.Id == "club.techno_bunker" && c.Prototype);
    }

    [Fact]
    public void StartDeck_JederTextHatBeideSprachen()
    {
        var set = LoadStartDeck();
        foreach (var excuse in set.Excuses)
        {
            Assert.Equal(ExcuseCard.EmergencyCount, excuse.Emergency.Count);
            foreach (var lang in Enum.GetValues<Language>())
            {
                Assert.False(string.IsNullOrWhiteSpace(excuse.Text.Get(lang)));
                Assert.All(excuse.Emergency, e => Assert.False(string.IsNullOrWhiteSpace(e.Get(lang))));
            }
        }
    }

    [Fact]
    public void StartDeck_JederClubHatAuftraege_UndSchliesstPassendeAus()
    {
        var set = LoadStartDeck();
        foreach (var club in set.Clubs) Assert.NotEmpty(set.OrdersFor(club.Id));

        Assert.DoesNotContain(set.OrdersFor("club.senior_tea_dance"), o => o.Tags.Contains("address_du"));
        Assert.DoesNotContain(set.OrdersFor("club.zoo_after_hours"), o => o.Tags.Contains("bans_animals"));
        // ChatGPT-Prüfung F096/F174: Tierpflicht und Übernatürliches greifen im Zoo nie.
        Assert.DoesNotContain(set.OrdersFor("club.zoo_after_hours"), o => o.Duty.Tag == "animal" || o.Ban.Tag == "supernatural" || o.Duty.Tag == "supernatural");
        Assert.Throws<ArgumentException>(() => set.OrdersFor("club.gibt_es_nicht"));
    }

    [Fact]
    public void StreamSafeOnly_LaesstNurMarkierteKarten()
    {
        var set = LoadStartDeck();
        var safe = set.StreamSafeOnly();

        Assert.All(safe.AllCards(), c => Assert.True(c.StreamSafe));
        Assert.True(safe.Excuses.Count < set.Excuses.Count);
    }
}

public class CardJsonTests
{
    private const string Role = """{ "deck": "roles", "cards": [ { "id": "role.a", "text": { "de": "A", "en": "A" }, "tags": ["animal"], "props": { "hat": "crown" }, "stream_safe": true } ] }""";

    [Fact]
    public void ReadRoles_LiestFelder()
    {
        var role = Assert.Single(CardJson.ReadRoles(Role));
        Assert.Equal("role.a", role.Id);
        Assert.Equal(CardKind.Role, role.Kind);
        Assert.True(role.HasTag("animal"));
        Assert.Equal("crown", role.Props["hat"]);
        Assert.Equal("A", role.Text.Get(Language.En));
    }

    [Theory]
    [InlineData("""{ "deck": "excuses", "cards": [] }""", "deck")]
    [InlineData("""{ "deck": "roles", "cards": [] }""", "keine Karten")]
    [InlineData("""{ "deck": "roles", "cards": [ { "id": "excuse.a" } ] }""", "role.")]
    [InlineData("""{ "deck": "roles", "cards": [ { "id": "role.a", "text": { "de": "A" }, "tags": [], "stream_safe": true } ] }""", "en")]
    [InlineData("""{ "deck": "roles", "cards": [ { "id": "role.a", "text": { "de": "A", "en": "A" }, "tags": [], "props": { "shoe": "x" }, "stream_safe": true } ] }""", "shoe")]
    [InlineData("""{ "deck": "roles", "cards": [ { "id": "role.a", "text": { "de": "A", "en": "A" }, "tags": [] } ] }""", "stream_safe")]
    [InlineData("""{ "deck": "roles", "cards": [ { "id": "role.a", "text": { "de": "A", "en": "A" }, "tags": [""], "stream_safe": true } ] }""", "tags")]
    [InlineData("""{ "deck": "roles", "cards": [ ] """, "JSON")]
    public void ReadRoles_FehlerNenntStelle(string json, string expected)
    {
        var e = Assert.Throws<CardDataException>(() => CardJson.ReadRoles(json));
        Assert.Contains(expected, e.Message);
    }

    [Fact]
    public void ReadRoles_DoppelteIdIstFehler()
    {
        var card = """{ "id": "role.a", "text": { "de": "A", "en": "A" }, "tags": [], "stream_safe": true }""";
        var e = Assert.Throws<CardDataException>(() => CardJson.ReadRoles($$"""{ "deck": "roles", "cards": [ {{card}}, {{card}} ] }"""));
        Assert.Contains("doppelte", e.Message);
    }

    [Fact]
    public void ReadExcuses_BrauchtDreiStichworte()
    {
        var json = """{ "deck": "excuses", "cards": [ { "id": "excuse.a", "text": { "de": "A", "en": "A" }, "emergency": { "de": ["1", "2"], "en": ["1", "2", "3"] }, "stream_safe": true } ] }""";
        Assert.Throws<CardDataException>(() => CardJson.ReadExcuses(json));
    }

    [Fact]
    public void ReadBouncerOrders_PrueftCheck()
    {
        var json = """{ "deck": "bouncer_orders", "cards": [ { "id": "order.a", "ban": { "text": { "de": "A", "en": "A" }, "check": "vibes" }, "duty": { "text": { "de": "B", "en": "B" }, "check": "group" }, "stream_safe": true } ] }""";
        var e = Assert.Throws<CardDataException>(() => CardJson.ReadBouncerOrders(json));
        Assert.Contains("vibes", e.Message);
    }

    [Fact]
    public void ReadJokers_UnbekannteWirkungIstFehler()
    {
        var json = """{ "deck": "jokers", "cards": [ { "id": "joker.a", "effect": "teleport", "title": { "de": "A", "en": "A" }, "text": { "de": "A", "en": "A" }, "stream_safe": true } ] }""";
        Assert.Throws<CardDataException>(() => CardJson.ReadJokers(json));
    }

    [Fact]
    public void ReadClubs_UndTags_FehlerFaelle()
    {
        Assert.Throws<CardDataException>(() => CardJson.ReadClubs("""{ "clubs": [ { "id": "bunker", "name": { "de": "A", "en": "A" }, "rule": { "de": "A", "en": "A" } } ] }"""));
        Assert.Throws<CardDataException>(() => CardJson.ReadTags("""{ "role_tags": {} }"""));
    }

    [Fact]
    public void LocalizedText_UnbekannteSpracheWirftFehler()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LocalizedText("a", "b").Get((Language)9));
    }
}

public class DeckSetTests
{
    private static readonly TagCatalog Tags = new(new System.Collections.Generic.HashSet<string> { "animal", "hat" }, new System.Collections.Generic.HashSet<string> { "address_du" });
    private static readonly LocalizedText T = new("x", "x");

    private static RoleCard Role(string id, params string[] tags) => new(id, T, tags, new System.Collections.Generic.Dictionary<string, string>(), true);

    private static BouncerOrderCard Order(string id, string? banTag, params string[] tags) =>
        new(id, new OrderRule(T, banTag is null ? RuleCheck.Group : RuleCheck.Tag, banTag), new OrderRule(T, RuleCheck.Group, null), tags, true);

    private static DeckSet Set(RoleCard[]? roles = null, BouncerOrderCard[]? orders = null, Club[]? clubs = null) => new(
        roles ?? new[] { Role("role.a") },
        new[] { new ExcuseCard("excuse.a", T, new[] { T, T, T }, true) },
        new[] { new SecretGoalCard("goal.a", T, true) },
        orders ?? new[] { Order("order.a", "animal") },
        new[] { new JokerCard("joker.a", T, T, JokerEffect.Raid, true) },
        clubs ?? new[] { new Club("club.a", T, T, Array.Empty<string>(), true) },
        Tags);

    [Fact]
    public void Konstruktor_GueltigeDatenLaufen() => Assert.Equal(5, Set().AllCards().Count());

    [Fact]
    public void UnbekanntesRollenTag_IstFehler() =>
        Assert.Throws<CardDataException>(() => Set(roles: new[] { Role("role.a", "glitter") }));

    [Fact]
    public void RegelMitUnbekanntemTag_IstFehler() =>
        Assert.Throws<CardDataException>(() => Set(orders: new[] { Order("order.a", "glitter") }));

    [Fact]
    public void UnbekanntesAuftragsTag_IstFehler() =>
        Assert.Throws<CardDataException>(() => Set(orders: new[] { Order("order.a", null, "loud") }));

    [Fact]
    public void ClubOhneErlaubtenAuftrag_IstFehler() =>
        Assert.Throws<CardDataException>(() => Set(
            orders: new[] { Order("order.a", null, "address_du") },
            clubs: new[] { new Club("club.a", T, T, new[] { "address_du" }, true) }));

    [Fact]
    public void ClubMitUnbekanntemAusschluss_IstFehler() =>
        Assert.Throws<CardDataException>(() => Set(clubs: new[] { new Club("club.a", T, T, new[] { "loud" }, true) }));

    [Fact]
    public void DoppelteIdsUeberStapel_UndClubs_SindFehler()
    {
        Assert.Throws<CardDataException>(() => Set(roles: new[] { Role("role.a"), Role("role.a") }));
        var club = new Club("club.a", T, T, Array.Empty<string>(), true);
        Assert.Throws<CardDataException>(() => Set(clubs: new[] { club, club }));
    }
}

public class DeckTests
{
    private static readonly LocalizedText T = new("x", "x");

    private static SecretGoalCard[] Goals(int n) => Enumerable.Range(0, n).Select(i => new SecretGoalCard($"goal.{i}", T, true)).ToArray();

    [Fact]
    public void Draw_GibtJedeKarteEinmalProDurchlauf_DannNeuGemischt()
    {
        var deck = new Deck<SecretGoalCard>(Goals(5), new Random(1));
        var first = Enumerable.Range(0, 5).Select(_ => deck.Draw().Id).ToList();
        Assert.Equal(5, first.Distinct().Count());
        Assert.Equal(0, deck.Remaining);

        var next = Enumerable.Range(0, 5).Select(_ => deck.Draw().Id).ToList();
        Assert.Equal(first.OrderBy(x => x), next.OrderBy(x => x));
    }

    [Fact]
    public void GleicherSeed_GleicheReihenfolge()
    {
        var a = new Deck<SecretGoalCard>(Goals(10), new Random(42));
        var b = new Deck<SecretGoalCard>(Goals(10), new Random(42));
        Assert.Equal(Enumerable.Range(0, 10).Select(_ => a.Draw().Id), Enumerable.Range(0, 10).Select(_ => b.Draw().Id));
    }

    [Fact]
    public void DrawDistinct_LiefertVerschiedeneKarten_AuchUeberDenStapelrand()
    {
        var deck = new Deck<SecretGoalCard>(Goals(3), new Random(3));
        deck.Draw();
        deck.Draw();
        var two = deck.DrawDistinct(2);
        Assert.NotEqual(two[0].Id, two[1].Id);
        Assert.Throws<InvalidOperationException>(() => new Deck<SecretGoalCard>(Goals(1), new Random(1)).DrawDistinct(2));
    }

    [Fact]
    public void LeererStapel_IstFehler() =>
        Assert.Throws<ArgumentException>(() => new Deck<SecretGoalCard>(Array.Empty<SecretGoalCard>(), new Random(1)));
}

public class OrderCheckTests
{
    private static readonly LocalizedText T = new("x", "x");

    private static RoleCard Role(string id, params string[] tags) => new(id, T, tags, new System.Collections.Generic.Dictionary<string, string>(), true);

    private static BouncerOrderCard Order(string? banTag, string? dutyTag) => new(
        "order.t",
        new OrderRule(T, banTag is null ? RuleCheck.Group : RuleCheck.Tag, banTag),
        new OrderRule(T, dutyTag is null ? RuleCheck.Group : RuleCheck.Tag, dutyTag),
        Array.Empty<string>(),
        true);

    private static readonly RoleCard Penguin = Role("role.penguin", "animal");
    private static readonly RoleCard King = Role("role.king", "hat", "royal");
    private static readonly RoleCard Robot = Role("role.robot");

    [Fact]
    public void Greift_WennEinGenanntesMerkmalAmTischLiegt()
    {
        var queue = new[] { Penguin, Robot };
        Assert.True(OrderCheck.Applies(Order("animal", "hat"), queue));     // Bann trifft den Pinguin
        Assert.True(OrderCheck.Applies(Order("hat", "animal"), queue));     // Pflicht hat einen Kandidaten
        Assert.True(OrderCheck.Applies(Order(null, "animal"), queue));
        Assert.True(OrderCheck.Applies(Order(null, null), queue));          // nur Gesagtes greift immer
    }

    [Fact]
    public void GreiftNicht_WennKeinGenanntesMerkmalAmTischLiegt()
    {
        var queue = new[] { Penguin, Robot };
        Assert.False(OrderCheck.Applies(Order("hat", "royal"), queue));
        Assert.False(OrderCheck.Applies(Order(null, "hat"), queue));        // die Merkmal-Hälfte wäre tot
        Assert.False(OrderCheck.Applies(Order("royal", null), queue));
    }

    [Fact]
    public void Bann_GebrochenWennTierDrin() =>
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", "hat"), new[] { Penguin, King, Robot }, new[] { Penguin, King }));

    [Fact]
    public void Eingehalten_WennBannUndPflichtPassen() =>
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(Order("animal", "hat"), new[] { Penguin, King, Robot }, new[] { King, Robot }));

    [Fact]
    public void Pflicht_GebrochenWennPassenderGastDraussenBleibt() =>
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", "hat"), new[] { Penguin, King, Robot }, new[] { Robot }));

    [Fact]
    public void Codewort_BrichtKeinenBann_ZaehltAberFuerDiePflicht()
    {
        var queue = new[] { Penguin, King, Robot };
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(Order("animal", "hat"), queue, new[] { Penguin, King }, exemptFromBan: new[] { Penguin }));
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(Order("animal", "royal"), queue, new[] { King, Robot }, exemptFromBan: new[] { King }));
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", "hat"), queue, new[] { Penguin, King }, exemptFromBan: new[] { King }));
    }

    [Fact]
    public void Pflicht_UnerfuellbarGiltAlsErfuellt() =>
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(Order("animal", "hat"), new[] { Penguin, Robot }, new[] { Robot }));

    [Fact]
    public void Gruppenregel_GruppeEntscheidet_AusserTagRegelIstGebrochen()
    {
        Assert.Equal(RuleOutcome.GroupDecides, OrderCheck.Evaluate(Order(null, "hat"), new[] { King, Robot }, new[] { King }));
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", null), new[] { Penguin, Robot }, new[] { Penguin }));
    }

    [Fact]
    public void BannGehtVor_PflichtZaehltNurFuerNichtGebannte()
    {
        var royalPenguin = Role("role.emperor_penguin", "animal", "royal");
        // Der einzige Royal ist ein Tier: Die Pflicht entfällt, statt den Türsteher in den Bann zu zwingen.
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(Order("animal", "royal"), new[] { royalPenguin, Robot }, new[] { Robot }));
        // Ein gebannter Royal, den der Türsteher selbst reinlässt, bricht den Bann.
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", "royal"), new[] { royalPenguin, King, Robot }, new[] { royalPenguin, Robot }));
    }

    [Fact]
    public void Codewort_ZaehltFuerDiePflicht_AuchMitBannmerkmal()
    {
        // ChatGPT-Prüfung F094: Pilotin (Brille, Uniform) per Codewort drin, Pizzabotin (Uniform) bleibt draußen.
        var pilot = Role("role.pilot_layover", "glasses", "uniform");
        var courier = Role("role.pizza_courier", "uniform");
        var vampire = Role("role.tired_vampire", "supernatural");
        var order = Order("glasses", "uniform");
        var queue = new[] { pilot, courier, vampire };
        Assert.Equal(RuleOutcome.Kept, OrderCheck.Evaluate(order, queue, new[] { pilot, vampire }, exemptFromBan: new[] { pilot }));
        // Ohne Codewort bricht die Pilotin den Bann.
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(order, queue, new[] { pilot, vampire }));
        // Ohne Pilotin bleibt die Pflicht gebrochen, wenn die Pizzabotin draußen bleibt.
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(order, queue, new[] { vampire }));
    }

    [Fact]
    public void GruppenBann_MitTagPflicht_GehtAnDieGruppe()
    {
        // ChatGPT-Prüfung F093: order.no_questions. Die einzige Seniorin hat gefragt und ist damit gebannt.
        // Der Code kennt die Frage nicht, darf die Tür also nicht selbst feuern.
        var grandma = Role("role.grandma_walker", "senior");
        var vampire = Role("role.tired_vampire", "supernatural");
        var order = Order(null, "senior");
        Assert.Equal(RuleOutcome.GroupDecides, OrderCheck.Evaluate(order, new[] { grandma, vampire }, new[] { vampire }));
        Assert.Equal(RuleOutcome.GroupDecides, OrderCheck.Evaluate(order, new[] { grandma, vampire }, new[] { grandma }));
        // Mit Tag-Bann bleibt es automatisch.
        Assert.Equal(RuleOutcome.Broken, OrderCheck.Evaluate(Order("animal", "senior"), new[] { grandma, vampire }, new[] { vampire }));
    }

    [Fact]
    public void PlaetzeLeer_NurWennDerRestGebanntIst()
    {
        Assert.True(OrderCheck.MayLeaveEmpty(Order("animal", "hat").Ban, new[] { Penguin }));
        Assert.False(OrderCheck.MayLeaveEmpty(Order("animal", "hat").Ban, new[] { Penguin, Robot }));
        Assert.True(OrderCheck.MayLeaveEmpty(Order(null, "hat").Ban, new[] { Robot }));
        Assert.True(OrderCheck.MayLeaveEmpty(Order("animal", "hat").Ban, Array.Empty<RoleCard>()));
    }

    [Fact]
    public void Eingelassen_OhneSchlange_IstFehler() =>
        Assert.Throws<ArgumentException>(() => OrderCheck.Evaluate(Order("animal", "hat"), new[] { Robot }, new[] { King }));
}
