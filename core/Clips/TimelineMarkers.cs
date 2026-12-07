using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Core.Clips;

/// <summary>Arten von Markierungen auf der Steam-Timeline (Umsetzungsplan 1.17, Konzept E-08 a).</summary>
public enum MarkerKind
{
    /// <summary>Der Stempel fällt; der Clip umfasst die letzten Plädoyers.</summary>
    Verdict,
    /// <summary>Der geheime Auftrag wird enthüllt.</summary>
    Reveal,
    /// <summary>Ein Joker oder eine Chaos-Karte wird gezündet.</summary>
    CardPlayed,
    /// <summary>Jemand wird gepetzt.</summary>
    Snitch,
    /// <summary>VIP-Siegerehrung am Ende der Nacht.</summary>
    Vip,
}

/// <summary>Eine Markierung. <see cref="SubjectId"/> ist der Spieler, um den es geht (oder <c>null</c>).</summary>
/// <param name="StartOffsetSeconds">Beginn relativ zu jetzt (negativ: Clip beginnt in der Vergangenheit).</param>
/// <param name="DurationSeconds">Länge des Clip-Vorschlags.</param>
/// <param name="Featured">Als besonders sehenswert vorschlagen (Steam „Featured“).</param>
public sealed record TimelineMarker(
    MarkerKind Kind,
    string? SubjectId,
    uint Priority,
    float StartOffsetSeconds,
    float DurationSeconds,
    bool Featured);

/// <summary>
/// Leitet aus zwei aufeinanderfolgenden Zuständen der Partie die Steam-Timeline-Markierungen ab, enginefrei und
/// testbar. Jeder Spieler markiert in seiner eigenen Aufnahme; die Ansicht (redigierter Snapshot) reicht dafür.
/// </summary>
public static class TimelineMarkers
{
    /// <summary>Steam erlaubt höchstens 60 s pro Markierung.</summary>
    public const float MaxDurationSeconds = 60f;

    public static IReadOnlyList<TimelineMarker> Diff(MatchState? before, MatchState after)
    {
        var list = new List<TimelineMarker>();
        var r = after.Round;
        var b = before?.Round;
        bool sameRound = b is not null && b.Index == r.Index;
        bool entered(RoundPhase phase) => r.Phase == phase && (!sameRound || b!.Phase != phase);

        if (entered(RoundPhase.Stamp))
            list.Add(new TimelineMarker(MarkerKind.Verdict, r.BouncerId, 100, -20f, 26f, true));
        if (entered(RoundPhase.Review))
            list.Add(new TimelineMarker(MarkerKind.Reveal, r.BouncerId, 60, -2f, 14f, false));

        int playedBefore = sameRound ? b!.PlayedCards.Count : 0;
        foreach (var card in r.PlayedCards.Skip(playedBefore))
            list.Add(new TimelineMarker(MarkerKind.CardPlayed, card.PlayerId, 40, -3f, 10f, false));

        int reportsBefore = sameRound ? b!.Reports.Count : 0;
        foreach (var report in r.Reports.Skip(reportsBefore))
            list.Add(new TimelineMarker(MarkerKind.Snitch, report.TargetId, 30, -6f, 9f, false));

        if (after.Finished && !(before?.Finished ?? false))
            list.Add(new TimelineMarker(MarkerKind.Vip, after.Vips.FirstOrDefault(), 100, -2f, 15f, true));
        return list;
    }
}
