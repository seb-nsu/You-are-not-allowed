using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.Core.Rules;

/// <summary>Ergebnis einer Auftragsregel nach dem Urteil.</summary>
public enum RuleOutcome : byte
{
    /// <summary>Eingehalten (oder Pflicht-Regel unerfüllbar, Konzept 6.2).</summary>
    Kept,
    /// <summary>Gebrochen: „Gefeuert!“.</summary>
    Broken,
    /// <summary>Nicht automatisch prüfbar, die Gruppe entscheidet nach der Enthüllung.</summary>
    GroupDecides,
}

/// <summary>
/// Prüft Bann- und Pflicht-Regel eines Türsteher-Auftrags über die Tags der Rollenkarten (Konzept 6.2, [Festgelegt]).
/// Bann: Kein eingelassener Gast darf das Tag haben. Pflicht: Mindestens ein eingelassener Gast hat das Tag; gab es
/// in der Schlange keinen passenden Gast, gilt sie als erfüllt.
/// </summary>
public static class OrderCheck
{
    public static RuleOutcome Ban(OrderRule rule, IEnumerable<RoleCard> admitted)
    {
        if (rule.Check == RuleCheck.Group) return RuleOutcome.GroupDecides;
        return admitted.Any(r => r.HasTag(rule.Tag!)) ? RuleOutcome.Broken : RuleOutcome.Kept;
    }

    public static RuleOutcome Duty(OrderRule rule, IEnumerable<RoleCard> queue, IEnumerable<RoleCard> admitted)
    {
        if (rule.Check == RuleCheck.Group) return RuleOutcome.GroupDecides;
        if (!queue.Any(r => r.HasTag(rule.Tag!))) return RuleOutcome.Kept;
        return admitted.Any(r => r.HasTag(rule.Tag!)) ? RuleOutcome.Kept : RuleOutcome.Broken;
    }

    /// <summary>
    /// Gesamtergebnis: gebrochen, sobald eine automatisch prüfbare Regel gebrochen ist; sonst Gruppe, wenn eine Regel
    /// offen ist; sonst eingehalten.
    /// </summary>
    /// <param name="exemptFromBan">Eingelassene, die der Türsteher nicht ausgesucht hat (Codewort): Sie zählen für die
    /// Pflicht, brechen aber keinen Bann.</param>
    public static RuleOutcome Evaluate(BouncerOrderCard order, IReadOnlyCollection<RoleCard> queue, IReadOnlyCollection<RoleCard> admitted,
        IReadOnlyCollection<RoleCard>? exemptFromBan = null)
    {
        foreach (var role in admitted)
        {
            if (!queue.Contains(role)) throw new ArgumentException($"{role.Id} wurde eingelassen, stand aber nicht in der Schlange", nameof(admitted));
        }
        var ban = Ban(order.Ban, exemptFromBan is null ? admitted : admitted.Where(r => !exemptFromBan.Contains(r)));
        var duty = Duty(order.Duty, queue, admitted);
        if (ban == RuleOutcome.Broken || duty == RuleOutcome.Broken) return RuleOutcome.Broken;
        if (ban == RuleOutcome.GroupDecides || duty == RuleOutcome.GroupDecides) return RuleOutcome.GroupDecides;
        return RuleOutcome.Kept;
    }
}
