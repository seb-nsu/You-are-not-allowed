using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>Auftrag des Türstehers: eine Bann- und eine Pflicht-Regel, die sich nicht ausschließen (Konzept 6.2).</summary>
public sealed record BouncerOrder(CardDefinition Ban, CardDefinition Must);

public static class Bouncer
{
    /// <summary>Passen die beiden Regeln zusammen und zum Club?</summary>
    public static bool Compatible(CardDefinition ban, CardDefinition must, string? clubId = null) =>
        ban.Kind == RuleKind.Ban && must.Kind == RuleKind.Must
        && !ban.Excludes.Contains(must.Id) && !must.Excludes.Contains(ban.Id)
        && (clubId is null || (!ban.Excludes.Contains(clubId) && !must.Excludes.Contains(clubId)));

    /// <summary>Alle erlaubten Paare aus einem Regel-Deck, z. B. zum Ziehen oder für den Linter.</summary>
    public static IEnumerable<BouncerOrder> AllOrders(IEnumerable<CardDefinition> rules, string? clubId = null)
    {
        var list = rules.ToList();
        return from b in list.Where(r => r.Kind == RuleKind.Ban)
               from m in list.Where(r => r.Kind == RuleKind.Must)
               where Compatible(b, m, clubId)
               select new BouncerOrder(b, m);
    }

    /// <summary>
    /// Verstößt das Urteil gegen eine automatisch prüfbare Regel? Nur Tag-Regeln; Gruppen-Regeln prüfen die Spieler.
    /// Eine Pflicht-Regel ohne passenden Gast in der Schlange gilt als erfüllt (Konzept 6.2).
    /// </summary>
    /// <param name="queue">Rollen aller Gäste der Runde.</param>
    /// <param name="admitted">Rollen der eingelassenen Gäste.</param>
    public static bool BreaksTagRule(BouncerOrder order, IReadOnlyCollection<CardDefinition> queue,
        IReadOnlyCollection<CardDefinition> admitted)
    {
        static bool Hits(CardDefinition rule, CardDefinition role) => role.Tags.Intersect(rule.MatchTags).Any();

        if (order.Ban.Check == RuleCheck.Tags && admitted.Any(r => Hits(order.Ban, r))) return true;
        if (order.Must.Check == RuleCheck.Tags && queue.Any(r => Hits(order.Must, r)) && !admitted.Any(r => Hits(order.Must, r)))
            return true;
        return false;
    }
}
