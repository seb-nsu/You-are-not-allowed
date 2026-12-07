using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Clips;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Match;
using Steamworks;

namespace KommstHierNichtRein.Clips;

/// <summary>
/// Setzt Markierungen in die Steam-Timeline (Umsetzungsplan 1.17, Konzept E-08 a): Urteil, Enthüllung, Joker,
/// Petzen und VIP-Siegerehrung. Wer mit Steam-Aufnahme spielt, findet die lustigen Momente so ohne Suchen; das Urteil
/// und die Siegerehrung schlägt Steam als Clip vor. Dazu Spielmodus (Lobby oder Partie), eine Spielphase je Nacht und
/// ein Tooltip „Runde n/m · Club“. API von Steamworks SDK 1.65 (Steamworks.NET.AnyCPU): Markierungen mit Dauer sind
/// Bereiche, die mit <c>StartRangeTimelineEvent</c> in der Vergangenheit beginnen und nach Ablauf enden.
/// Welche Momente markiert werden, entscheidet <see cref="TimelineMarkers"/> in <c>core/</c>.
/// </summary>
public partial class SteamTimelineRecorder : Node
{
    private readonly LocalMatch _match;
    private CardTexts? _textsCache;
    private CardTexts _texts => _textsCache ??= new CardTexts(_match.Decks);
    private MatchState? _last;
    private string _description = "";
    private int _finishedNight;

    public SteamTimelineRecorder(LocalMatch match) => _match = match;

    public SteamTimelineRecorder() : this(null!) { }

    /// <summary>Gesetzte Markierungen (für Log und Tests).</summary>
    public int Count { get; private set; }

    public override void _Ready()
    {
        SteamTimeline.SetTimelineGameMode(ETimelineGameMode.k_ETimelineGameMode_Staging);
        _match.ViewChanged += OnView;
    }

    public override void _ExitTree()
    {
        SteamTimeline.ClearTimelineTooltip(0f);
        SteamTimeline.SetTimelineGameMode(ETimelineGameMode.k_ETimelineGameMode_Menus);
    }

    private void OnView()
    {
        if (!_match.Started) return;
        var now = StateJson.Clone(_match.View);
        if (_last is null || _last.Night != now.Night)
        {
            SteamTimeline.SetTimelineGameMode(ETimelineGameMode.k_ETimelineGameMode_Playing);
            SteamTimeline.StartGamePhase();
            SteamTimeline.SetGamePhaseID($"night-{now.Night}");
            SteamTimeline.SetGamePhaseAttribute(Tr("TIMELINE_PLAYERS"), now.Players.Count.ToString(), 10);
        }
        foreach (var m in TimelineMarkers.Diff(_last, now)) Add(m, now);
        _last = now;

        var r = now.Round;
        string description = string.Format(Tr("TIMELINE_STATE"), r.Index + 1, now.Bouncers.Count, _texts.ClubName(r.ClubId));
        if (description != _description)
        {
            _description = description;
            SteamTimeline.SetTimelineTooltip(description, 0f);
        }
        if (now.Finished && !(_finishedNight == now.Night))
        {
            _finishedNight = now.Night;
            foreach (var vip in now.Vips)
                SteamTimeline.AddGamePhaseTag(string.Format(Tr("TIMELINE_VIP"), now.Players.FirstOrDefault(p => p.Id == vip)?.Name ?? vip), "steam_crown", "VIP", 100);
            SteamTimeline.EndGamePhase();
            SteamTimeline.SetTimelineGameMode(ETimelineGameMode.k_ETimelineGameMode_Menus);
        }
    }

    private void Add(TimelineMarker m, MatchState state)
    {
        string who = state.Players.FirstOrDefault(p => p.Id == m.SubjectId)?.Name ?? "";
        var (icon, key) = m.Kind switch
        {
            MarkerKind.Verdict => ("steam_marker", "TIMELINE_VERDICT"),
            MarkerKind.Reveal => ("steam_effect", "TIMELINE_REVEAL"),
            MarkerKind.CardPlayed => ("steam_bolt", "TIMELINE_CARD"),
            MarkerKind.Snitch => ("steam_caution", "TIMELINE_SNITCH"),
            _ => ("steam_crown", "TIMELINE_VIP"),
        };
        var clip = m.Featured ? ETimelineEventClipPriority.k_ETimelineEventClipPriority_Featured
            : ETimelineEventClipPriority.k_ETimelineEventClipPriority_Standard;
        string title = string.Format(Tr(key), who), description = _texts.ClubName(state.Round.ClubId);
        // Bereich ab dem Startversatz; ragt er in die Zukunft, endet er per Timer, sonst sofort mit negativem Versatz.
        var handle = SteamTimeline.StartRangeTimelineEvent(title, description, icon, m.Priority, m.StartOffsetSeconds, clip);
        float end = m.StartOffsetSeconds + m.DurationSeconds;
        if (end <= 0) SteamTimeline.EndRangeTimelineEvent(handle, end);
        else GetTree().CreateTimer(end).Timeout += () => SteamTimeline.EndRangeTimelineEvent(handle, 0f);
        Count++;
        GD.Print($"TIMELINE {m.Kind} {who} ({m.StartOffsetSeconds:0} s, {m.DurationSeconds:0} s{(m.Featured ? ", Clip" : "")})");
    }
}
