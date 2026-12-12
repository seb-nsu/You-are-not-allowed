using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>Sprachen der Kartentexte (Konzept 12: Deutsch und Englisch zum Start).</summary>
public enum Language : byte
{
    De,
    En,
}

/// <summary>Ein Text in allen Spielsprachen. Kartendaten müssen jede Sprache füllen (Karten-Linter prüft das).</summary>
public sealed record LocalizedText(string De, string En)
{
    public string Get(Language language) => language switch
    {
        Language.De => De,
        Language.En => En,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, null),
    };
}

/// <summary>Die fünf Kartentypen aus Konzept 4.</summary>
public enum CardKind : byte
{
    Role,
    Excuse,
    SecretGoal,
    BouncerOrder,
    Joker,
}

/// <summary>Gemeinsame Felder aller Karten. <see cref="StreamSafe"/> markiert Karten für das Stream-Safe-Deck (Konzept 9).</summary>
public abstract record Card(string Id, bool StreamSafe)
{
    public abstract CardKind Kind { get; }
}

/// <summary>
/// Rollenkarte (offen): Identität des Gastes. <see cref="Tags"/> beschreiben Merkmale, die Bann- und Pflicht-Regeln
/// automatisch prüfen (z. B. <c>animal</c>, <c>hat</c>), <see cref="Props"/> verweisen auf Kostüm-Props an den
/// Avatar-Sockets (Schlüssel <c>body</c>, <c>hat</c>, <c>glasses</c>, <c>accessory</c>).
/// </summary>
public sealed record RoleCard(
    string Id,
    LocalizedText Text,
    IReadOnlyList<string> Tags,
    IReadOnlyDictionary<string, string> Props,
    bool StreamSafe) : Card(Id, StreamSafe)
{
    public override CardKind Kind => CardKind.Role;

    public bool HasTag(string tag) => Tags.Contains(tag);
}

/// <summary>Ausredekarte (offen): Grund für den Clubbesuch plus genau drei Notfall-Stichworte (Konzept 4).</summary>
public sealed record ExcuseCard(
    string Id,
    LocalizedText Text,
    IReadOnlyList<LocalizedText> Emergency,
    bool StreamSafe) : Card(Id, StreamSafe)
{
    public const int EmergencyCount = 3;

    public override CardKind Kind => CardKind.Excuse;
}

/// <summary>Geheimziel (nur der Gast sieht es): +2 bei Erfüllung, die Gruppe bestätigt.</summary>
public sealed record SecretGoalCard(string Id, LocalizedText Text, bool StreamSafe) : Card(Id, StreamSafe)
{
    public override CardKind Kind => CardKind.SecretGoal;
}

/// <summary>Wie eine Regel des Türsteher-Auftrags geprüft wird (Konzept 6.2).</summary>
public enum RuleCheck : byte
{
    /// <summary>Das Spiel prüft über ein Tag der Rollenkarte (Tier, Hut, Brille ...).</summary>
    Tag,
    /// <summary>Die Gruppe prüft nach der Enthüllung (alles, was gesagt wurde).</summary>
    Group,
}

/// <summary>Eine Regel des Türsteher-Auftrags. Bei <see cref="RuleCheck.Tag"/> nennt <see cref="Tag"/> das Rollen-Tag.</summary>
public sealed record OrderRule(LocalizedText Text, RuleCheck Check, string? Tag);

/// <summary>
/// Türsteher-Auftrag (nur der Türsteher sieht ihn): eine Bann- und eine Pflicht-Regel. <see cref="Tags"/> sind
/// Auftrags-Tags (z. B. <c>address_du</c>), die Clubs ausschließen können (Konzept 4, Regel-Kompatibilität).
/// </summary>
public sealed record BouncerOrderCard(
    string Id,
    OrderRule Ban,
    OrderRule Duty,
    IReadOnlyList<string> Tags,
    bool StreamSafe) : Card(Id, StreamSafe)
{
    public override CardKind Kind => CardKind.BouncerOrder;
}

/// <summary>Wirkung einer Joker- bzw. Chaos-Karte (Startdeck aus Konzept 4).</summary>
public enum JokerEffect : byte
{
    /// <summary>Goldene VIP-Kreditkarte: +1 Sofortpunkt für den Türsteher, wenn er dich reinlässt.</summary>
    Bribe,
    /// <summary>Ich kenne den Chef: Der Türsteher muss dir eine Frage stellen.</summary>
    KnowTheBoss,
    /// <summary>Vordrängeln: Platz in der Schlange tauschen.</summary>
    CutInLine,
    /// <summary>Identitätsdiebstahl: Rollen- und Ausredekarte des Vordermanns klauen.</summary>
    IdentityTheft,
    /// <summary>Ordnungsamt-Razzia: Türsteher liest eine seiner Regeln laut vor.</summary>
    Raid,
    /// <summary>Stummfilm-Fluch: Türsteher darf bei dir nur „Mhm“ oder „Mh-mh“ sagen.</summary>
    SilentFilm,
    /// <summary>Zeitlupe: 15 Sekunden mehr für dein Plädoyer, der Türsteher fragt in Zeitlupe (Umsetzungsplan 1.26).</summary>
    SlowMotion,
    /// <summary>Zweite Chance: Nach einem „Raus“ legst du einen Satz nach, dann urteilt der Türsteher neu (Umsetzungsplan 1.26).</summary>
    SecondChance,
}

/// <summary>Joker- und Chaos-Karte (verdeckt bis zur Zündung): Titel, Regeltext und Wirkung.</summary>
public sealed record JokerCard(
    string Id,
    LocalizedText Title,
    LocalizedText Text,
    JokerEffect Effect,
    bool StreamSafe) : Card(Id, StreamSafe)
{
    public override CardKind Kind => CardKind.Joker;
}
