using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using Xunit;

namespace KommstHierNichtRein.Core.Tests;

public class DeckValidatorTests
{
    private static DeckFile Deck(DeckKind kind, params CardDefinition[] cards) => new() { Deck = kind, Cards = cards.ToList() };

    private static CardDefinition Role(string id, string de, params string[] tags) =>
        new() { Id = id, Text = new() { ["de"] = de, ["en"] = de }, Tags = tags };

    private static List<DeckIssue> Errors(params DeckFile[] decks) =>
        DeckValidator.Validate(decks).Where(i => i.Level == IssueLevel.Error).ToList();

    [Fact]
    public void Validate_GueltigeRolle_KeinFehler()
    {
        Assert.Empty(Errors(Deck(DeckKind.Roles, Role("role.penguin", "Pinguin im Smoking", "tier"))));
    }

    [Fact]
    public void Validate_DoppelteIdUndText_ZweiFehler()
    {
        var errors = Errors(Deck(DeckKind.Roles, Role("role.a", "Pinguin"), Role("role.a", "pinguin!")));

        Assert.Contains(errors, e => e.Message == "ID doppelt");
        Assert.Contains(errors, e => e.Message.StartsWith("gleicher Text"));
    }

    [Theory]
    [InlineData("role.x", "Pinguin – im Smoking", "Gedankenstrich")]
    [InlineData("role.x", "Er sagt \"Hallo\"", "gerade Anführungszeichen")]
    [InlineData("roles.x", "Pinguin", "ID muss mit")]
    [InlineData("role.X", "Pinguin", "ID nur klein")]
    [InlineData("role.x", "Ein Pinguin, der wirklich sehr, sehr, sehr lange Sätze sagt", "zu lang")]
    public void Validate_RegelVerletzt_Fehler(string id, string de, string expected)
    {
        Assert.Contains(Errors(Deck(DeckKind.Roles, Role(id, de))), e => e.Message.Contains(expected));
    }

    [Fact]
    public void Validate_UnbekannterTag_Fehler()
    {
        Assert.Contains(Errors(Deck(DeckKind.Roles, Role("role.x", "Pinguin", "flügel"))), e => e.Message.Contains("unbekannter Tag"));
    }

    [Fact]
    public void Validate_AusredeOhneDreiStichworte_Fehler()
    {
        var card = new CardDefinition
        {
            Id = "excuse.dj", Text = new() { ["de"] = "Ich bin der DJ." },
            Cues = new() { ["de"] = ["Eins", "Zwei"] },
        };

        Assert.Contains(Errors(Deck(DeckKind.Excuses, card)), e => e.Message.Contains("genau 3"));
    }

    [Fact]
    public void Validate_FehlendesEnglisch_NurHinweis()
    {
        var card = new CardDefinition { Id = "role.x", Text = new() { ["de"] = "Pinguin" } };
        var issues = DeckValidator.Validate([Deck(DeckKind.Roles, card)]);

        Assert.Single(issues);
        Assert.Equal(IssueLevel.Warning, issues[0].Level);
    }

    [Fact]
    public void Validate_GesperrtesWort_NurGanzeWoerter()
    {
        var decks = new[] { Deck(DeckKind.Roles, Role("role.a", "DJ Pingu"), Role("role.b", "Pinguin")) };
        var errors = DeckValidator.Validate(decks, ["Pingu"]).Where(i => i.Level == IssueLevel.Error).ToList();

        Assert.Single(errors);
        Assert.Equal("role.a", errors[0].CardId);
    }

    [Fact]
    public void Validate_RegelOhneMatchTagsOderMitFalschemAusschluss_Fehler()
    {
        var rule = new CardDefinition
        {
            Id = "ban.animals", Kind = RuleKind.Ban, Check = RuleCheck.Tags,
            Text = new() { ["de"] = "Keine Tiere." }, Excludes = ["must.gibtsnicht"],
        };
        var errors = Errors(Deck(DeckKind.BouncerRules, rule));

        Assert.Contains(errors, e => e.Message.Contains("ohne matchTags"));
        Assert.Contains(errors, e => e.Message.Contains("gibt es nicht"));
    }

    [Fact]
    public void Validate_JokerOhneName_Fehler()
    {
        var joker = new CardDefinition { Id = "joker.x", Text = new() { ["de"] = "Tausch den Platz." } };

        Assert.Contains(Errors(Deck(DeckKind.Jokers, joker)), e => e.Message == "Name fehlt");
    }
}
