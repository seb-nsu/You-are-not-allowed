using System.Collections.Generic;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>
/// Kartentypen (Konzept 4) und Clubs (Konzept 7). Jede Art liegt in einer eigenen JSON-Datei. In JSON stehen die
/// Werte in snake_case (<c>roles</c>, <c>secret_goals</c>, <c>bouncer_rules</c> …), siehe <see cref="DeckLoader.Options"/>.
/// </summary>
public enum DeckKind
{
    /// <summary>Offene Rollenkarte mit Tags für Bann-Regeln (<c>role.*</c>).</summary>
    Roles,
    /// <summary>Offene Ausrede mit drei Notfall-Stichworten (<c>excuse.*</c>).</summary>
    Excuses,
    /// <summary>Verdecktes Geheimziel des Gasts, die Gruppe bestätigt (<c>goal.*</c>).</summary>
    SecretGoals,
    /// <summary>Bann- und Pflicht-Regeln, der Auftrag des Türstehers ist je eine davon (<c>ban.*</c>, <c>must.*</c>).</summary>
    BouncerRules,
    /// <summary>Joker (einmal pro Partie) und Chaos-Karten (Afterhour) in einem Deck (<c>joker.*</c>).</summary>
    Jokers,
    /// <summary>Clubs mit genau einer Sonderregel (<c>club.*</c>).</summary>
    Clubs,
}

/// <summary>Wie eine Türsteher-Regel geprüft wird (Konzept 6.2).</summary>
public enum RuleCheck
{
    /// <summary>Das Spiel prüft über die Tags der Rollenkarte.</summary>
    Tags,
    /// <summary>Die Gruppe prüft nach der Enthüllung (Gesagtes, Verhalten).</summary>
    Group,
    /// <summary>Das Spiel prüft über die Position in der Schlange.</summary>
    Queue,
}

public enum RuleKind
{
    Ban,
    Must,
}

/// <summary>
/// Eine Karte, wie sie in <c>game/data/decks/*.json</c> steht. Texte je Sprache („de“, „en“). Welche Felder Pflicht
/// sind, hängt von der Deck-Art ab und prüft <see cref="DeckValidator"/>.
/// </summary>
public sealed class CardDefinition
{
    public string Id { get; set; } = "";

    /// <summary>Kartentext je Sprache. Bei Jokern und Clubs der Regeltext, der Name steht in <see cref="Name"/>.</summary>
    public Dictionary<string, string> Text { get; set; } = new();

    /// <summary>Kurzer Name (Joker, Clubs).</summary>
    public Dictionary<string, string>? Name { get; set; }

    /// <summary>Drei Notfall-Stichworte je Sprache (nur Ausreden).</summary>
    public Dictionary<string, string[]>? Cues { get; set; }

    /// <summary>Merkmale der Rolle: tier, hut, brille, uniform (siehe <see cref="DeckValidator.KnownTags"/>).</summary>
    public string[] Tags { get; set; } = [];

    /// <summary>Nur Türsteher-Regeln.</summary>
    public RuleKind? Kind { get; set; }

    /// <summary>Nur Türsteher-Regeln.</summary>
    public RuleCheck? Check { get; set; }

    /// <summary>Bei <see cref="RuleCheck.Tags"/>: welche Rollen-Tags die Regel trifft.</summary>
    public string[] MatchTags { get; set; } = [];

    /// <summary>Karten- oder Club-IDs, mit denen diese Karte nicht zusammen gezogen werden darf.</summary>
    public string[] Excludes { get; set; } = [];

    /// <summary>Nur Joker-Deck: true = Chaos-Karte für die Afterhour, false = Joker für die ganze Partie.</summary>
    public bool Chaos { get; set; }

    /// <summary>Darf im Stream-Safe-/Familien-Deck vorkommen (Konzept 9).</summary>
    public bool StreamSafe { get; set; } = true;
}

/// <summary>Inhalt einer Deck-Datei.</summary>
public sealed class DeckFile
{
    public DeckKind Deck { get; set; }
    public int Version { get; set; } = 1;
    public List<CardDefinition> Cards { get; set; } = new();
}
