using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>
/// Alle Kartenstapel einer Partie samt Clubs. <see cref="Load"/> liest die Dateien und prüft die Verweise zwischen
/// ihnen (Tags, Club-Ausschlüsse, IDs über alle Stapel eindeutig).
/// </summary>
public sealed class DeckSet
{
    public IReadOnlyList<RoleCard> Roles { get; }
    public IReadOnlyList<ExcuseCard> Excuses { get; }
    public IReadOnlyList<SecretGoalCard> SecretGoals { get; }
    public IReadOnlyList<BouncerOrderCard> BouncerOrders { get; }
    public IReadOnlyList<JokerCard> Jokers { get; }
    public IReadOnlyList<Club> Clubs { get; }
    public TagCatalog Tags { get; }

    public DeckSet(
        IReadOnlyList<RoleCard> roles,
        IReadOnlyList<ExcuseCard> excuses,
        IReadOnlyList<SecretGoalCard> secretGoals,
        IReadOnlyList<BouncerOrderCard> bouncerOrders,
        IReadOnlyList<JokerCard> jokers,
        IReadOnlyList<Club> clubs,
        TagCatalog tags)
    {
        Roles = roles;
        Excuses = excuses;
        SecretGoals = secretGoals;
        BouncerOrders = bouncerOrders;
        Jokers = jokers;
        Clubs = clubs;
        Tags = tags;
        Validate();
    }

    /// <summary>
    /// Lädt alle Stapel. <paramref name="readFile"/> bekommt einen Pfad relativ zu <c>data/</c>
    /// (z. B. <c>decks/roles.json</c>, <c>clubs/clubs.json</c>) und liefert den Inhalt.
    /// </summary>
    public static DeckSet Load(Func<string, string> readFile)
    {
        string Deck(CardKind kind) => readFile("decks/" + CardJson.DeckFiles[kind]);
        return new DeckSet(
            CardJson.ReadRoles(Deck(CardKind.Role)),
            CardJson.ReadExcuses(Deck(CardKind.Excuse)),
            CardJson.ReadSecretGoals(Deck(CardKind.SecretGoal)),
            CardJson.ReadBouncerOrders(Deck(CardKind.BouncerOrder)),
            CardJson.ReadJokers(Deck(CardKind.Joker)),
            CardJson.ReadClubs(readFile("clubs/" + CardJson.ClubsFile)),
            CardJson.ReadTags(readFile("decks/" + CardJson.TagsFile)));
    }

    public IEnumerable<Card> AllCards() =>
        Roles.Cast<Card>().Concat(Excuses).Concat(SecretGoals).Concat(BouncerOrders).Concat(Jokers);

    /// <summary>Gleiche Stapel, nur Karten mit <c>stream_safe</c> (Stream-Safe-Deck, Konzept 9).</summary>
    public DeckSet StreamSafeOnly() => new(
        Roles.Where(c => c.StreamSafe).ToList(),
        Excuses.Where(c => c.StreamSafe).ToList(),
        SecretGoals.Where(c => c.StreamSafe).ToList(),
        BouncerOrders.Where(c => c.StreamSafe).ToList(),
        Jokers.Where(c => c.StreamSafe).ToList(),
        Clubs,
        Tags);

    /// <summary>Aufträge, die im Club <paramref name="clubId"/> erlaubt sind.</summary>
    public IReadOnlyList<BouncerOrderCard> OrdersFor(string clubId)
    {
        var club = Clubs.FirstOrDefault(c => c.Id == clubId) ?? throw new ArgumentException($"Club {clubId} unbekannt", nameof(clubId));
        return BouncerOrders.Where(club.Allows).ToList();
    }

    private void Validate()
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var card in AllCards())
        {
            if (!ids.Add(card.Id)) throw new CardDataException($"{card.Id}: ID kommt in mehreren Stapeln vor");
        }
        foreach (var role in Roles)
        {
            foreach (var tag in role.Tags.Where(t => !Tags.RoleTags.Contains(t)))
                throw new CardDataException($"{role.Id}: Rollen-Tag „{tag}“ steht nicht in tags.json");
        }
        foreach (var order in BouncerOrders)
        {
            foreach (var rule in new[] { order.Ban, order.Duty })
            {
                if (rule.Check == RuleCheck.Tag && !Tags.RoleTags.Contains(rule.Tag!))
                    throw new CardDataException($"{order.Id}: Regel prüft Tag „{rule.Tag}“, das nicht in tags.json steht");
            }
            foreach (var tag in order.Tags.Where(t => !Tags.OrderTags.Contains(t)))
                throw new CardDataException($"{order.Id}: Auftrags-Tag „{tag}“ steht nicht in tags.json");
        }
        var clubIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var club in Clubs)
        {
            if (!clubIds.Add(club.Id)) throw new CardDataException($"{club.Id}: doppelte Club-ID");
            foreach (var tag in club.ExcludedOrderTags.Where(t => !Tags.OrderTags.Contains(t)))
                throw new CardDataException($"{club.Id}: Ausschluss-Tag „{tag}“ steht nicht in tags.json");
            if (!BouncerOrders.Any(club.Allows)) throw new CardDataException($"{club.Id}: kein Auftrag ist in diesem Club erlaubt");
        }
    }
}

/// <summary>
/// Ein gemischter Stapel. Ist er leer, wird der Ablagestapel neu gemischt; so gehen bei kleinen Decks keine Karten
/// aus. Der Zufall kommt von außen (Host würfelt, Clients bekommen das Ergebnis im State).
/// </summary>
public sealed class Deck<T> where T : Card
{
    private readonly Random _random;
    private readonly List<T> _draw;
    private readonly List<T> _discard = new();

    public Deck(IEnumerable<T> cards, Random random)
    {
        _random = random;
        _draw = cards.ToList();
        if (_draw.Count == 0) throw new ArgumentException("Stapel ist leer", nameof(cards));
        Shuffle(_draw);
    }

    public int Remaining => _draw.Count;

    public T Draw()
    {
        if (_draw.Count == 0)
        {
            _draw.AddRange(_discard);
            _discard.Clear();
            Shuffle(_draw);
        }
        var card = _draw[^1];
        _draw.RemoveAt(_draw.Count - 1);
        _discard.Add(card);
        return card;
    }

    /// <summary>Zieht <paramref name="count"/> verschiedene Karten (z. B. 2 Ausreden zur Wahl, Konzept 3.3).</summary>
    public IReadOnlyList<T> DrawDistinct(int count)
    {
        var result = new List<T>(count);
        int guard = 0;
        while (result.Count < count)
        {
            var card = Draw();
            if (result.All(c => c.Id != card.Id)) result.Add(card);
            else if (++guard > 1000) throw new InvalidOperationException($"Stapel hat weniger als {count} verschiedene Karten");
        }
        return result;
    }

    private void Shuffle(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
