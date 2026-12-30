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
/// in der Schlange keinen passenden Gast, gilt sie als erfüllt. Der Bann geht vor (Konzept 6.2): Für die Pflicht zählen
/// nur Gäste, die nicht unter den Bann fallen (außer per Codewort Eingelassene), und passt der Bann auf so viele Gäste, dass die Plätze nicht voll
/// werden, bleiben Plätze leer (<see cref="MayLeaveEmpty"/>).
/// </summary>
public static class OrderCheck
{
    public static RuleOutcome Ban(OrderRule rule, IEnumerable<RoleCard> admitted)
    {
        if (rule.Check == RuleCheck.Group) return RuleOutcome.GroupDecides;
        return admitted.Any(r => r.HasTag(rule.Tag!)) ? RuleOutcome.Broken : RuleOutcome.Kept;
    }

    /// <param name="ban">Bann-Regel desselben Auftrags: Gäste, auf die ein Tag-Bann passt, zählen nicht für die Pflicht.</param>
    /// <param name="exemptFromBan">Per Codewort Eingelassene: Der Türsteher hat sie nicht ausgesucht, sie zählen deshalb
    /// für die Pflicht, auch wenn sie das Bannmerkmal tragen (Konzept 5.1, Geheimbund-Keller).</param>
    /// <remarks>
    /// Ist der Bann ein Gruppen-Bann („Wer dir eine Frage stellt, fliegt“), kann der Code nicht wissen, ob die passenden
    /// Gäste draußen geblieben sind, weil sie gebannt waren. Eine sonst gebrochene Pflicht geht dann an die Gruppe.
    /// </remarks>
    public static RuleOutcome Duty(OrderRule rule, IEnumerable<RoleCard> queue, IEnumerable<RoleCard> admitted, OrderRule? ban = null,
        IEnumerable<RoleCard>? exemptFromBan = null)
    {
        if (rule.Check == RuleCheck.Group) return RuleOutcome.GroupDecides;
        var exempt = exemptFromBan?.ToHashSet() ?? new HashSet<RoleCard>();
        bool Allowed(RoleCard r) => !Banned(ban, r);
        if (!queue.Any(r => r.HasTag(rule.Tag!) && Allowed(r))) return RuleOutcome.Kept;
        if (admitted.Any(r => r.HasTag(rule.Tag!) && (Allowed(r) || exempt.Contains(r)))) return RuleOutcome.Kept;
        return ban is { Check: RuleCheck.Group } ? RuleOutcome.GroupDecides : RuleOutcome.Broken;
    }

    /// <summary>Fällt die Rolle unter einen Tag-Bann? Gruppen-Banns entscheidet die Gruppe, nicht der Code.</summary>
    public static bool Banned(OrderRule? ban, RoleCard role) => ban is { Check: RuleCheck.Tag } && role.HasTag(ban.Tag!);

    /// <summary>
    /// Darf der Türsteher weniger Gäste reinlassen, als Plätze frei sind? Ja, wenn jeder übrige Gast unter den Bann fällt
    /// (Tag-Bann) oder der Bann ein Gruppen-Bann ist, den nur die Runde beurteilen kann.
    /// </summary>
    public static bool MayLeaveEmpty(OrderRule ban, IEnumerable<RoleCard> notChosen) =>
        ban.Check == RuleCheck.Group || notChosen.All(r => Banned(ban, r));

    /// <summary>
    /// Greift der Auftrag an diesem Tisch (E-20, entschieden 30.12.2026)? Nennt er Merkmale, muss mindestens eines davon
    /// auf einer Rolle in der Schlange liegen. Aufträge, die nur Gesagtes regeln, greifen immer. In kleinen Runden
    /// trifft sonst jeder zweite Auftrag mit zwei Merkmal-Regeln niemanden (docs/review/PAPIERSPIEL-2026-12-30.md).
    /// </summary>
    public static bool Applies(BouncerOrderCard order, IReadOnlyCollection<RoleCard> queue)
    {
        var tags = new[] { order.Ban, order.Duty }.Where(r => r.Check == RuleCheck.Tag).Select(r => r.Tag!).ToList();
        return tags.Count == 0 || tags.Any(tag => queue.Any(role => role.HasTag(tag)));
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
        var duty = Duty(order.Duty, queue, admitted, order.Ban, exemptFromBan);
        if (ban == RuleOutcome.Broken || duty == RuleOutcome.Broken) return RuleOutcome.Broken;
        if (ban == RuleOutcome.GroupDecides || duty == RuleOutcome.GroupDecides) return RuleOutcome.GroupDecides;
        return RuleOutcome.Kept;
    }
}
