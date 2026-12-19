using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Scoring;
using KommstHierNichtRein.Core.Voice;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Safety;
using KommstHierNichtRein.Settings;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Oberfläche der Partie (Umsetzungsplan 1.11, 1.12), Greybox: oben Runde, Akt, Club und Timer, links deine Karten,
/// in der Mitte das, was die Phase gerade von dir will, rechts die Punkte. Baut sich bei jeder Änderung neu auf.
/// Jeder Knopf trägt in den Metadaten <c>action</c> einen Namen, damit Spieltests ihn finden.
/// </summary>
public partial class MatchHud : CanvasLayer
{
    private readonly LocalMatch _match;
    private CardTexts _texts => _match.Texts;
    private Label _top = null!;
    private Label _timer = null!;
    private Label _mic = null!;
    private VBoxContainer _mine = null!;
    private VBoxContainer _center = null!;
    private VBoxContainer _scores = null!;
    private Label _error = null!;
    private readonly HashSet<string> _verdict = new();
    private string? _cutTarget;
    private DraftWheel _wheel = null!;
    private StampOverlay _stamp = null!;
    private string _effectKey = "";

    public MatchHud(LocalMatch match) => _match = match;

    public MatchHud() : this(null!) { }

    public override void _Ready()
    {
        var root = new MarginContainer { Name = "Root" };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" }) root.AddThemeConstantOverride("margin_" + side, 16);
        AddChild(root);

        var column = new VBoxContainer();
        root.AddChild(column);
        var bar = new HBoxContainer();
        column.AddChild(bar);
        _top = Text("", 18);
        _top.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        bar.AddChild(_top);
        _mic = Text("", 16);
        _mic.AutowrapMode = TextServer.AutowrapMode.Off;
        bar.AddChild(_mic);
        _timer = Text("", 22);
        _timer.AutowrapMode = TextServer.AutowrapMode.Off;
        _timer.CustomMinimumSize = new Vector2(70, 0);
        _timer.HorizontalAlignment = HorizontalAlignment.Right;
        bar.AddChild(_timer);

        var row = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 16);
        column.AddChild(row);
        _mine = Panel(row, 300);
        var middle = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(middle);
        _center = Panel(middle, 0);
        var spacer = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        middle.AddChild(spacer);
        middle.MoveChild(spacer, 0);
        _scores = Panel(row, 220);

        _error = Text("", 14);
        _error.Modulate = new Color(1, 0.5f, 0.5f);
        column.AddChild(_error);

        _wheel = new DraftWheel { Name = "DraftWheel" };
        _wheel.CustomMinimumSize = new Vector2(520, 0);
        AddChild(_wheel);
        _wheel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _wheel.Position = new Vector2(_wheel.Position.X - 260, 90);
        _stamp = new StampOverlay { Name = "Stamp" };
        AddChild(_stamp);

        _match.ViewChanged += Rebuild;
        Rebuild();
    }

    public override void _Process(double delta)
    {
        if (_match.View is null) return;
        _timer.Text = _match.View.Finished ? "" : $"{Math.Max(0, Math.Ceiling(_match.Remaining)):0} s";
        UpdateMic();
    }

    /// <summary>Stimme über Steam: liefert den Voice-Chat, sonst <c>null</c> (Partie gegen Bots).</summary>
    public Func<Voice.VoiceChat?>? VoiceSource { get; set; }

    /// <summary>Bei Push-to-Talk oben ein Hinweis auf die Taste, solange gesendet wird „Mikro an“.</summary>
    private void UpdateMic()
    {
        var voice = VoiceSource?.Invoke();
        if (voice is null || VoiceSettings.Mode != MicMode.PushToTalk)
        {
            _mic.Text = "";
            return;
        }
        _mic.Text = voice.Transmitting ? "● " + Tr("VOICE_PTT_LIVE") : string.Format(Tr("VOICE_PTT_HINT"), VoiceSettings.KeyName);
        _mic.Modulate = voice.Transmitting ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 1f, 1f, 0.6f);
    }

    // ---------- Aufbau ----------

    private void Rebuild()
    {
        var v = _match.View;
        var r = v.Round;
        _top.Text = string.Format(Tr("HUD_TOP"), r.Index + 1, v.Bouncers.Count, Tr("ACT_" + r.Act.ToString().ToUpperInvariant()),
            _texts.ClubName(r.ClubId), r.WarmUp ? Tr("HUD_WARMUP_RULE") : _texts.ClubRule(r.ClubId), Tr("PHASE_" + r.Phase.ToString().ToUpperInvariant()));
        _error.Text = _match.LastError ?? "";
        Clear(_mine);
        Clear(_center);
        Clear(_scores);
        Mine(v);
        Center(v);
        Scores(v);
        Effects(v);
    }

    /// <summary>Glücksrad zu Beginn jeder Runde, Stempel beim Urteil.</summary>
    private void Effects(MatchState v)
    {
        var r = v.Round;
        string key = $"{r.Index}/{r.Phase}";
        if (key == _effectKey) return;
        _effectKey = key;
        var me = Me(v);
        if (r.Phase == RoundPhase.Draft && me is not null)
            _wheel.Spin(_match.Decks.Roles.Select(x => CardTexts.Of(x.Text)), _texts.Role(me.RoleId));
        if (r.Phase == RoundPhase.Stamp && me is not null) _stamp.Slam(Tr(me.Admitted ? "VERDICT_IN" : "VERDICT_OUT"), me.Admitted, BouncerStamp(v),
            Settings.CareerStore.ColorOf(BouncerStamp(v), Core.Progress.Career.DefaultStamp));
        else _stamp.Fade();
    }

    private void Mine(MatchState v)
    {
        var r = v.Round;
        var me = Me(v);
        _mine.AddChild(Text(Tr("HUD_YOUR_CARDS"), 16, bold: true));
        if (r.BouncerId == _match.MyId)
        {
            _mine.AddChild(Text(Tr("HUD_YOU_ARE_BOUNCER"), 18, bold: true));
            if (r.OrderId is { } order)
            {
                _mine.AddChild(Text(Tr("HUD_BAN") + " " + _texts.Ban(order), 15));
                _mine.AddChild(Text(Tr("HUD_DUTY") + " " + _texts.Duty(order), 15));
            }
            if (r.Codeword is { } word) _mine.AddChild(Text(string.Format(Tr("HUD_CODEWORD_BOUNCER"), _texts.Codeword(r.ClubId, word)), 15));
        }
        else if (me is not null)
        {
            _mine.AddChild(Text(Tr("HUD_ROLE") + " " + _texts.RoleWithTraits(me.RoleId), 15));
            if (me.ExcuseId is { } ex)
            {
                _mine.AddChild(Text(Tr("HUD_EXCUSE") + " " + _texts.Excuse(ex), 15));
                foreach (var (cue, i) in _texts.Cues(ex).Select((c, i) => (c, i))) _mine.AddChild(Text($"  {i + 1}. {cue}", 13));
            }
            if (me.GoalId is { } goal) _mine.AddChild(Text(Tr("HUD_GOAL") + " " + _texts.Goal(goal), 15));
            if (r.InitiateId == _match.MyId && r.Codeword is { } word && r.Phase < RoundPhase.Review)
                _mine.AddChild(Text(string.Format(Tr("HUD_CODEWORD_INITIATE"), _texts.Codeword(r.ClubId, word)), 15, bold: true));
            if (me.ChaosId is { } chaos && !me.ChaosUsed) CardButton(v, chaos, chaos: true);
        }
        var player = v.Players.Single(p => p.Id == _match.MyId);
        if (player.JokerId is { } joker && !player.JokerUsed && me is not null) CardButton(v, joker, chaos: false);
        if (r.RevealedRule is { } raid) _mine.AddChild(Text(Tr("HUD_RAID") + " " + CardTexts.Of(raid), 14));
    }

    private void CardButton(MatchState v, string cardId, bool chaos)
    {
        var r = v.Round;
        _mine.AddChild(Text((chaos ? Tr("HUD_CHAOS") : Tr("HUD_JOKER")) + " " + _texts.JokerTitle(cardId), 15, bold: true));
        _mine.AddChild(Text(_texts.JokerText(cardId), 13));
        var effect = _texts.JokerEffect(cardId);
        int mine = r.Queue.IndexOf(_match.MyId);
        bool usable = effect switch
        {
            JokerEffect.SecondChance => r.Phase == RoundPhase.Stamp && r.SecondChanceId is null
                && r.Guests.Any(g => g.PlayerId == _match.MyId && !g.Admitted),
            JokerEffect.IdentityTheft => r.Phase == RoundPhase.Plea && mine > 0 && r.Current == mine - 1,
            _ => r.Phase is RoundPhase.LineUp or RoundPhase.Plea,
        };
        string? target = null;
        if (effect == JokerEffect.CutInLine)
        {
            var waiting = r.Queue.Where((id, i) => id != _match.MyId && !(r.Phase == RoundPhase.Plea && i <= r.Current)).ToList();
            if (waiting.Count == 0) usable = false;
            else
            {
                _cutTarget = waiting.Contains(_cutTarget ?? "") ? _cutTarget : waiting[^1];
                var pick = new OptionButton();
                foreach (var id in waiting) pick.AddItem(NameOf(v, id));
                pick.Selected = waiting.IndexOf(_cutTarget!);
                pick.ItemSelected += i => _cutTarget = waiting[(int)i];
                _mine.AddChild(pick);
                target = _cutTarget;
            }
        }
        var button = Action(chaos ? "play_chaos" : "play_joker", Tr("HUD_PLAY_CARD"), () => _match.Send(new PlayCard(chaos, target ?? _cutTarget)));
        button.Disabled = !usable;
        _mine.AddChild(button);
    }

    private void Center(MatchState v)
    {
        var r = v.Round;
        var me = Me(v);
        bool bouncer = r.BouncerId == _match.MyId;
        if (v.Finished)
        {
            var vips = string.Join(", ", v.Vips.Select(id => NameOf(v, id)));
            _center.AddChild(Text(string.Format(Tr("HUD_VIP"), vips), 26, bold: true));
            End(v);
            // Verbindungs-Log (4.2) nur, wenn es eine Netzpartie war; gegen Bots gibt es keine Verbindungen.
            if (_match.Networked)
                _center.AddChild(Action("export_netlog", Tr("NETLOG_EXPORT"),
                    () => _error.Text = string.Format(Tr("NETLOG_SAVED"), Diagnostics.NetLog.Export(openFolder: true))));
            return;
        }

        // Geheimziel einmal pro Partie ohne Punktverlust tauschen (ChatGPT-Prüfung F087/F195).
        if (r.Phase == RoundPhase.Draft && me is not null && v.Players.FirstOrDefault(p => p.Id == _match.MyId) is { GoalSwapUsed: false })
            _center.AddChild(Action("swap_goal", Tr("HUD_SWAP_GOAL"), () => _match.Send(new SwapGoal())));

        switch (r.Phase)
        {
            case RoundPhase.Draft when me is { ExcuseId: null }:
                _center.AddChild(Text(Tr("HUD_PICK_EXCUSE"), 18, bold: true));
                for (int i = 0; i < me.ExcuseOptions.Count; i++)
                {
                    int option = i;
                    _center.AddChild(Action($"excuse_{i}", _texts.Excuse(me.ExcuseOptions[i]), () => _match.Send(new ChooseExcuse(option))));
                }
                break;
            case RoundPhase.Draft:
            case RoundPhase.LineUp:
                _center.AddChild(Text(Tr("HUD_QUEUE") + " " + string.Join(" · ", r.Queue.Select(id => NameOf(v, id))), 16));
                break;
            case RoundPhase.Plea:
            {
                string at = r.Queue[r.Current];
                var g = r.Guests.Single(x => x.PlayerId == at);
                // Im eigenen Zug „Du bist dran.“ statt „Du steht an der Tür.“ (ChatGPT-Prüfung F156).
                string atDoor = at == _match.MyId ? Tr("HUD_YOUR_TURN") : string.Format(Tr("HUD_AT_DOOR"), NameOf(v, at));
                _center.AddChild(Text(atDoor, 20, bold: true));
                _center.AddChild(Text(_texts.RoleWithTraits(g.RoleId) + " · " + (g.ExcuseId is null ? "" : _texts.Excuse(g.ExcuseId)), 16));
                if (at == _match.MyId || bouncer)
                {
                    _center.AddChild(Action("end_plea", Tr("HUD_END_PLEA"), () => _match.Send(new EndPlea())));
                    // Geheimbund-Keller (5.1): Der Türsteher bestätigt das Codewort stumm; sichtbar wird es erst mit dem Urteil.
                    if (bouncer && r.Codeword is not null)
                        _center.AddChild(g.ByCodeword
                            ? Text(Tr("HUD_CODEWORD_CONFIRMED"), 15)
                            : Action("codeword", Tr("HUD_CODEWORD_HEARD"), () => _match.Send(new ConfirmCodeword())));
                }
                else if (me is not null)
                {
                    // Live-Wette: nur „kommt rein“, so viele Tipps, wie es Plätze gibt.
                    int left = PleaTiming.Admitted(v.Players.Count) - r.Bets.Count(b => b.BettorId == _match.MyId);
                    if (r.Bets.Any(b => b.BettorId == _match.MyId && b.TargetId == at)) _center.AddChild(Text(Tr("HUD_BET_PLACED"), 15));
                    else if (left > 0) _center.AddChild(Action("bet_in", string.Format(Tr("HUD_BET_IN"), left), () => _match.Send(new PlaceBet(true))));
                    else _center.AddChild(Text(Tr("HUD_BET_NONE"), 15));
                }
                break;
            }
            case RoundPhase.Verdict when bouncer:
            {
                if (r.SecondChanceId is { } again) _center.AddChild(Text(string.Format(Tr("HUD_SECOND_CHANCE"), NameOf(v, again)), 16));
                var open = r.Queue.Where(id => !r.Guests.Single(x => x.PlayerId == id).ByCodeword).ToList();
                int count = Math.Min(v.Players.Count <= 4 ? 1 : 2, open.Count);
                _center.AddChild(Text(string.Format(Tr("HUD_ADMIT"), count), 18, bold: true));
                _center.AddChild(Text(Tr("HUD_BAN_FIRST"), 13));
                _verdict.RemoveWhere(id => !open.Contains(id));
                foreach (var id in open)
                {
                    var g = r.Guests.Single(x => x.PlayerId == id);
                    var box = new CheckBox { Text = $"{NameOf(v, id)}: {_texts.RoleWithTraits(g.RoleId)}", ButtonPressed = _verdict.Contains(id) };
                    box.SetMeta("action", "admit_" + id);
                    box.Toggled += on => { if (on) _verdict.Add(id); else _verdict.Remove(id); };
                    _center.AddChild(box);
                }
                _center.AddChild(Action("verdict", Tr("HUD_VERDICT"), () => { if (_match.Send(new Admit(_verdict.ToList()))) _verdict.Clear(); }));
                break;
            }
            case RoundPhase.Verdict:
                if (r.SecondChanceId is { } other) _center.AddChild(Text(string.Format(Tr("HUD_SECOND_CHANCE"), NameOf(v, other)), 16));
                _center.AddChild(Text(Tr("HUD_WAIT_VERDICT"), 18));
                break;
            case RoundPhase.Stamp:
                if (me is null)
                {
                    var admitted = r.Guests.Where(g => g.Admitted).Select(g => NameOf(v, g.PlayerId)).ToList();
                    _center.AddChild(Text(admitted.Count == 0 ? Tr("HUD_NOBODY_IN")
                        : string.Join(", ", admitted) + " " + Tr(admitted.Count == 1 ? "HUD_GOT_IN_ONE" : "HUD_GOT_IN"), 22));
                }
                break;
            case RoundPhase.Guess when me is { Admitted: false, Guess: null }:
                _center.AddChild(Text(Tr("HUD_GUESS"), 18, bold: true));
                for (int i = 0; i < r.GuessOptions.Count; i++)
                {
                    int option = i;
                    var id = r.GuessOptions[i];
                    _center.AddChild(Action($"guess_{i}", $"{_texts.Ban(id)} + {_texts.Duty(id)}", () => _match.Send(new GuessOrder(option))));
                }
                break;
            case RoundPhase.Guess:
                _center.AddChild(Text(Tr("HUD_WAIT_GUESS"), 18));
                break;
            case RoundPhase.Review:
                Review(v, me, bouncer);
                break;
        }
    }

    private void Review(MatchState v, GuestState? me, bool bouncer)
    {
        var r = v.Round;
        if (r.OrderId is { } order)
            _center.AddChild(Text(Tr("HUD_ORDER_WAS") + " " + _texts.Ban(order) + " + " + _texts.Duty(order), 16, bold: true));
        if (r.Codeword is { } word)
            _center.AddChild(Text(string.Format(Tr("HUD_CODEWORD_WAS"), _texts.Codeword(r.ClubId, word)), 15));
        _center.AddChild(Text(Tr("HUD_GOAL_MET"), 14, bold: true));
        foreach (var g in r.Guests.Where(g => g.PlayerId != _match.MyId))
        {
            var row = new HBoxContainer();
            var label = Text($"{NameOf(v, g.PlayerId)}: {(g.GoalId is null ? "" : _texts.Goal(g.GoalId))}", 14);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.CustomMinimumSize = new Vector2(380, 0);
            row.AddChild(label);
            var mine = r.GoalVotes.FirstOrDefault(x => x.GuestId == g.PlayerId);
            var yes = Action("goal_yes_" + g.PlayerId, Tr("HUD_YES"), () => _match.Send(new VoteGoal(g.PlayerId, true)));
            var no = Action("goal_no_" + g.PlayerId, Tr("HUD_NO"), () => _match.Send(new VoteGoal(g.PlayerId, false)));
            yes.Disabled = mine is { Fulfilled: true };
            no.Disabled = mine is { Fulfilled: false };
            row.AddChild(yes);
            row.AddChild(no);
            if (!bouncer && !r.ChatVotes)
            {
                var fav = Action("favorite_" + g.PlayerId, Tr("HUD_FAVORITE"), () => _match.Send(new VoteFavorite(g.PlayerId)));
                fav.Disabled = r.FavoriteVotes.GetValueOrDefault(_match.MyId) == g.PlayerId;
                row.AddChild(fav);
            }
            _center.AddChild(row);
        }
        if (r.ChatVotes) _center.AddChild(Text(ChatTally(v), 15, bold: true));
        if (me is { Admitted: false })
        {
            var complain = Action("complaint", Tr("HUD_COMPLAIN"), () => _match.Send(new VoteComplaint(!r.Complaints.GetValueOrDefault(_match.MyId))));
            if (r.Complaints.GetValueOrDefault(_match.MyId)) complain.Text = Tr("HUD_COMPLAINED");
            _center.AddChild(complain);
        }
        _center.AddChild(Action("next", Tr("HUD_NEXT"), () => _match.Send(new Advance())));
    }

    /// <summary>Streamer-Modus (5.4): „Chat wählt: !1 Anna 4 · !2 Ben 1 …“ in Schlangenreihenfolge.</summary>
    private string ChatTally(MatchState v)
    {
        var r = v.Round;
        var parts = r.Queue.Select((id, i) => $"!{i + 1} {NameOf(v, id)} {r.ChatTally.GetValueOrDefault(id)}");
        return Tr("HUD_CHAT_VOTES") + " " + string.Join(" · ", parts);
    }

    private void Scores(MatchState v)
    {
        _scores.AddChild(Text(Tr("HUD_SCORES"), 16, bold: true));
        var r = v.Round;
        foreach (var p in v.Players.OrderByDescending(p => p.Score))
        {
            string tag = p.Id == r.BouncerId ? " " + Tr("HUD_TAG_BOUNCER") : p.VestRound == r.Index ? " " + Tr("HUD_TAG_VEST") : "";
            if (v.Banned.Contains(p.Id)) tag += " " + Tr("HUD_TAG_KICKED");
            else if (p.Away) tag += " " + Tr("HUD_TAG_AWAY");
            // Während Plädoyers und Urteil nur Namen: Die Punkte verdeckten sonst die Rolle (ChatGPT-Prüfung, Layout).
            bool collapsed = r.Phase is RoundPhase.Plea or RoundPhase.Verdict;
            _scores.AddChild(Text(collapsed ? $"{p.Name}{tag}" : $"{p.Name}{tag}: {p.Score}", 15));
            bool canReport = !v.Finished && !r.WarmUp && p.Id != _match.MyId && r.Phase is RoundPhase.LineUp or RoundPhase.Plea or RoundPhase.Verdict
                && r.Reports.All(x => x.ReporterId != _match.MyId || x.TargetId != p.Id);
            if (canReport)
                _scores.AddChild(Action("report_" + p.Id, string.Format(Tr("HUD_REPORT"), RoundScoring.ReportsNeeded(v.Players.Count)),
                    () => _match.Send(new ReportClubRule(p.Id))));
            if (p.Id != _match.MyId && !_match.IsBot(p.Id)) _scores.AddChild(SafetyRow(v, p));
        }
        var pending = v.Postponed.Where(id => !v.Finished && v.Bouncers.LastIndexOf(id) > v.RoundIndex).ToList();
        if (pending.Count > 0)
            _scores.AddChild(Text(string.Format(Tr("HUD_POSTPONED"), string.Join(", ", pending.Select(id => NameOf(v, id)))), 13));
        if (v.Results.Count > 0 && r.Phase is not (RoundPhase.Plea or RoundPhase.Verdict))
        {
            var last = v.Results[^1];
            _scores.AddChild(Text(Tr("HUD_LAST_ROUND"), 14, bold: true));
            foreach (var p in v.Players) _scores.AddChild(Text($"{p.Name}: {last.GetValueOrDefault(p.Id):+0;-0;0}", 13));
        }
    }

    /// <summary>Lobby-Schutz (3.8) während der Nacht: stumm, melden, und für den Host rauswerfen.</summary>
    private HBoxContainer SafetyRow(MatchState v, PlayerState p)
    {
        var row = new HBoxContainer();
        bool muted = PlayerSafety.IsMuted(p.Id);
        row.AddChild(Action("mute_" + p.Id, Tr(muted ? "SAFETY_UNMUTE" : "SAFETY_MUTE"), () => { PlayerSafety.ToggleMute(p.Id); Rebuild(); }));
        row.AddChild(Action("report_player_" + p.Id, Tr("SAFETY_REPORT"),
            () => PlayerSafety.Report(p.Id, p.Name, $"Nacht {v.Night}, Runde {v.Round.Index + 1}, {v.Round.Phase}")));
        if (_match.IsHost && !v.Banned.Contains(p.Id))
            row.AddChild(Action("kick_" + p.Id, Tr("SAFETY_KICK"), () => _match.Kick(p.Id)));
        return row;
    }

    // ---------- Hilfen ----------

    private GuestState? Me(MatchState v) => v.Round.Guests.FirstOrDefault(g => g.PlayerId == _match.MyId);

    private static string? BouncerStamp(MatchState v) => v.Players.FirstOrDefault(p => p.Id == v.Round.BouncerId)?.Stamp;

    private int _careerNight = -1;
    private string _careerLine = "";

    /// <summary>
    /// Partie-Ende (5.6): Karrierelevel einmal pro Nacht verbuchen, eigene Ergebniskarte zeigen und als Bild speichern,
    /// Stempel und Kordel aus den Freischaltungen wählen.
    /// </summary>
    private void End(MatchState v)
    {
        if (_careerNight != v.Night)
        {
            _careerNight = v.Night;
            int xp = Core.Progress.Career.MatchXp(v, _match.MyId);
            var (_, after, unlocked) = Settings.CareerStore.AddMatch(v, _match.MyId);
            _careerLine = string.Format(Tr("CAREER_LINE"), after, xp);
            if (unlocked.Count > 0)
                _careerLine += "\n" + string.Format(Tr("CAREER_UNLOCKED"), string.Join(", ", unlocked.Select(u => Tr(UnlockKey(u.Id)))));
        }
        if (Core.Progress.ResultCard.For(v, _match.MyId) is { } card)
        {
            _center.AddChild(new ResultCardView(card, _texts) { Name = "ResultCard" });
            _center.AddChild(Action("save_result_card", Tr("RESULT_SAVE"), () => SaveCard(card)));
        }
        _center.AddChild(Text(_careerLine, 15, bold: true));
        var row = new HBoxContainer();
        row.AddChild(Choice("choose_stamp", Core.Progress.UnlockKind.Stamp, Settings.CareerStore.Profile.Stamp));
        row.AddChild(Choice("choose_rope", Core.Progress.UnlockKind.Rope, Settings.CareerStore.Profile.Rope));
        _center.AddChild(row);
    }

    /// <summary>Textschlüssel einer Freischaltung: <c>stamp.laser</c> → <c>UNLOCK_STAMP_LASER</c>, Clubs über ihren Namen.</summary>
    private string UnlockKey(string id) => "UNLOCK_" + id.Replace('.', '_').ToUpperInvariant();

    private OptionButton Choice(string action, Core.Progress.UnlockKind kind, string current)
    {
        var options = Core.Progress.Career.UnlockedAt(Settings.CareerStore.Unlocks, Settings.CareerStore.Profile.Level)
            .Where(u => u.Kind == kind).ToList();
        var button = new OptionButton { TooltipText = Tr(kind == Core.Progress.UnlockKind.Stamp ? "CAREER_STAMP" : "CAREER_ROPE") };
        foreach (var u in options) button.AddItem(Tr(UnlockKey(u.Id)));
        button.Selected = Math.Max(0, options.FindIndex(u => u.Id == current));
        button.SetMeta("action", action);
        button.ItemSelected += i => Settings.CareerStore.Choose(options[(int)i].Id);
        return button;
    }

    private async void SaveCard(Core.Progress.ResultCard card)
    {
        string stamp = Time.GetDatetimeStringFromSystem().Replace(":", "").Replace("-", "").Replace("T", "_");
        string path = "user://ergebniskarten/" + card.FileName(stamp);
        bool ok = await ResultCardView.SaveAsync(this, card, _texts, path);
        string full = ProjectSettings.GlobalizePath(path);
        _error.Text = ok ? string.Format(Tr("RESULT_SAVED"), full) : Tr("RESULT_SAVE_FAILED");
        if (ok && DisplayServer.GetName() != "headless") OS.ShellShowInFileManager(full);
    }

    private static string NameOf(MatchState v, string id) => v.Players.FirstOrDefault(p => p.Id == id)?.Name ?? id;

    private static VBoxContainer Panel(Container parent, int width)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, 0) };
        var style = new StyleBoxFlat { BgColor = new Color(0.05f, 0.03f, 0.08f, 0.82f), CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6 };
        style.SetContentMarginAll(10);
        panel.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        panel.AddChild(box);
        return box;
    }

    private static Label Text(string text, int size, bool bold = false)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        if (bold) label.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.95f));
        return label;
    }

    private static Button Action(string action, string text, Action onPressed)
    {
        // Lange Texte (Ausreden, Aufträge) umbrechen, kurze Knöpfe nicht, sonst werden sie in Zeilen schmal gequetscht.
        var button = new Button { Text = text, AutowrapMode = text.Length > 24 ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.SetMeta("action", action);
        button.Pressed += () => onPressed();
        return button;
    }

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
