using System;
using System.IO;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using Xunit;
using Xunit.Abstractions;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Karten-Linter über die mitgelieferten Decks in <c>game/data/</c>: Fehler brechen die CI, Hinweise stehen im Log.</summary>
public class ShippedDecksTests(ITestOutputHelper output)
{
    private static DeckFile[] LoadAll() =>
        new[] { "decks", "clubs" }
            .SelectMany(d => Directory.GetFiles(RepoFiles.Path("game", "data", d), "*.json"))
            .OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => DeckLoader.Parse(File.ReadAllText(f)))
            .ToArray();

    [Fact]
    public void ShippedDecks_HabenKeineFehler()
    {
        var blocklist = File.ReadAllLines(RepoFiles.Path("game", "data", "blocklist.txt"));
        var issues = DeckValidator.Validate(LoadAll(), blocklist);
        var warnings = issues.Count(i => i.Level == IssueLevel.Warning);
        if (warnings > 0) output.WriteLine($"{warnings} Hinweise, z. B. fehlende englische Texte");

        Assert.Empty(issues.Where(i => i.Level == IssueLevel.Error).Select(i => i.ToString()));
    }

    [Fact]
    public void ShippedDecks_JedeArtGenauEinmal()
    {
        var kinds = LoadAll().Select(d => d.Deck).ToList();

        Assert.Equal(Enum.GetValues<DeckKind>().OrderBy(k => k), kinds.OrderBy(k => k));
    }

    [Fact]
    public void ShippedRules_JedeBannRegelHatMindestensZweiPartner()
    {
        var rules = LoadAll().Single(d => d.Deck == DeckKind.BouncerRules).Cards;
        var orders = Bouncer.AllOrders(rules).ToList();

        foreach (var ban in rules.Where(r => r.Kind == RuleKind.Ban))
            Assert.True(orders.Count(o => o.Ban == ban) >= 2, ban.Id);
    }

    [Fact]
    public void ShippedRoles_JedeTagRegelTrifftMindestensDreiRollen()
    {
        var decks = LoadAll();
        var roles = decks.Single(d => d.Deck == DeckKind.Roles).Cards;
        var rules = decks.Single(d => d.Deck == DeckKind.BouncerRules).Cards.Where(r => r.Check == RuleCheck.Tags);

        foreach (var rule in rules)
            Assert.True(roles.Count(r => r.Tags.Intersect(rule.MatchTags).Any()) >= 3, rule.Id);
    }
}
