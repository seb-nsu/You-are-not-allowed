using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Core.Scoring;
using KommstHierNichtRein.Core.Voice;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Safety;
using KommstHierNichtRein.Settings;
using KommstHierNichtRein.World;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Oberfläche der Partie (Umsetzungsplan 1.11, 1.12, Art-Bible 10). Oben Uhrzeit der Nacht, Club mit Hausregel und Uhr,
/// unten links deine Karten auf der Hand, unten rechts das, was die Phase gerade von dir will, rechts die Gäste mit
/// Punkten. Entscheidungen (Ausrede, Urteil, Auftrag raten, Abrechnung) liegen groß auf der Bühne in der Mitte.
/// Baut sich bei jeder Änderung neu auf. Jeder Knopf trägt in den Metadaten <c>action</c> einen Namen, damit
/// Spieltests ihn finden.
/// </summary>
public partial class MatchHud : CanvasLayer
{
    private const int Edge = 16, BarHeight = 60, ScoreWidth = 232, PromptWidth = 380, HandHeight = 228;
    private static readonly Vector2 RoleSize = new(168, HandHeight), ExcuseSize = new(206, HandHeight), SmallSize = new(142, HandHeight);

    private readonly LocalMatch _match;
    private CardTexts _texts => _match.Texts;
    private IReadOnlyDictionary<string, ClubLook> _looks = new Dictionary<string, ClubLook>();
    private Label _act = null!, _club = null!, _rule = null!, _phase = null!, _mic = null!, _error = null!;
    private HBoxContainer _pips = null!, _hand = null!;
    private PanelContainer _bar = null!, _prompt = null!, _errorPanel = null!;
    private VBoxContainer _promptBox = null!, _scores = null!, _stage = null!;
    private MarginContainer _stageArea = null!;
    private PanelContainer _stagePanel = null!;
    private TimerRing _timer = null!;
    private readonly HashSet<string> _verdict = new();
    private readonly HashSet<string> _dealt = new();
    private string? _cutTarget;
    private DraftWheel _wheel = null!;
    private StampOverlay _stamp = null!;
    private string _effectKey = "", _timerKey = "", _stageKey = "";

    public MatchHud(LocalMatch match) => _match = match;

    public MatchHud() : this(null!) { }

    public override void _Ready()
    {
        _looks = CardData.LoadLooks();
        var root = new Control { Name = "Root", Theme = Ui.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        _hand = Ui.Row(8);
        _hand.Name = "Hand";
        _hand.Alignment = BoxContainer.AlignmentMode.Begin;
        root.AddChild(_hand);
        _hand.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _hand.OffsetLeft = Edge;
        _hand.OffsetTop = -HandHeight - Edge;
        _hand.OffsetBottom = -Edge;

        _promptBox = Ui.Column(8);
        _prompt = Ui.Panel(Ui.PanelBox(Ui.Pink), _promptBox);
        _prompt.Name = "Prompt";
        root.AddChild(_prompt);
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        _prompt.OffsetLeft = -PromptWidth - Edge;
        _prompt.OffsetRight = -Edge;
        _prompt.OffsetTop = _prompt.OffsetBottom = -Edge;
        _prompt.GrowVertical = Control.GrowDirection.Begin;

        _scores = Ui.Column(5);
        var scorePanel = Ui.Panel(Ui.PanelBox(margin: 10), _scores);
        scorePanel.Name = "Scores";
        scorePanel.AddToGroup(NamePlates.CoverGroup);
        root.AddChild(scorePanel);
        scorePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        scorePanel.OffsetLeft = -ScoreWidth - Edge;
        scorePanel.OffsetRight = -Edge;
        scorePanel.OffsetTop = scorePanel.OffsetBottom = BarHeight + 12;

        _stageArea = new MarginContainer { Name = "Stage", MouseFilter = Control.MouseFilterEnum.Ignore };
        _stageArea.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_stageArea);
        _stage = Ui.Column(10);
        _stagePanel = Ui.Panel(Ui.PanelBox(Ui.Pink, 16), _stage);
        _stagePanel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _stagePanel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _stageArea.AddChild(_stagePanel);
        _stagePanel.AddToGroup(NamePlates.CoverGroup);
        _stageArea.SortChildren += FitStage;

        TopBar(root);

        _error = Ui.Text("", 15, Ui.Paper, Ui.Bold);
        _errorPanel = Ui.Panel(Ui.Box(Ui.Red, 8, 10), _error);
        root.AddChild(_errorPanel);
        _errorPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _errorPanel.CustomMinimumSize = new Vector2(520, 0);
        _errorPanel.OffsetLeft = -260;
        _errorPanel.OffsetTop = BarHeight + 12;

        _wheel = new DraftWheel { Name = "DraftWheel" };
        root.AddChild(_wheel);
        _wheel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _wheel.CustomMinimumSize = new Vector2(560, 0);
        _wheel.OffsetLeft = -280 - ScoreWidth / 2;
        _wheel.OffsetTop = BarHeight + 18;
        _stamp = new StampOverlay { Name = "Stamp" };
        AddChild(_stamp);

        _match.ViewChanged += Rebuild;
        Rebuild();
    }

    /// <summary>Kopfzeile: Uhrzeit der Nacht und Runden links, Club und Hausregel in der Mitte, Phase und Uhr rechts.</summary>
    private void TopBar(Control root)
    {
        var box = Ui.Box(new Color(Ui.Night, 0.92f), 0, 0, Ui.Pink);
        box.BorderWidthBottom = 3;
        box.ContentMarginLeft = box.ContentMarginRight = Edge;
        _act = Ui.Heading("", 20, wrap: false);
        _pips = Ui.Row(4);
        var left = Ui.Column(3, _act, _pips);
        left.Alignment = BoxContainer.AlignmentMode.Center;
        left.CustomMinimumSize = new Vector2(236, 0);

        _club = Ui.Heading("", 20, wrap: false);
        _rule = Ui.Text("", 16, Ui.Paper, Ui.Bold, wrap: false);
        _rule.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _rule.MouseFilter = Control.MouseFilterEnum.Pass;
        foreach (var l in new[] { _club, _rule }) l.HorizontalAlignment = HorizontalAlignment.Center;
        var middle = Ui.Column(-2, _club, _rule);
        middle.Alignment = BoxContainer.AlignmentMode.Center;
        middle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        _mic = Ui.Text("", 13, Ui.Paper, Ui.Bold, wrap: false);
        _phase = Ui.Heading("", 18, wrap: false);
        foreach (var l in new[] { _mic, _phase }) l.HorizontalAlignment = HorizontalAlignment.Right;
        var phases = Ui.Column(0, _phase, _mic);
        phases.Alignment = BoxContainer.AlignmentMode.Center;
        phases.CustomMinimumSize = new Vector2(176, 0);
        _timer = new TimerRing();
        _bar = Ui.Panel(box, Ui.Row(8, left, middle, phases, _timer));
        _bar.Name = "TopBar";
        root.AddChild(_bar);
        _bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        _bar.CustomMinimumSize = new Vector2(0, BarHeight);
    }

    public override void _Process(double delta)
    {
        if (_match.View is null) return;
        _timer.Show(_match.Remaining, !_match.View.Finished);
        UpdateMic();
    }

    /// <summary>Stimme über Steam: liefert den Voice-Chat, sonst <c>null</c> (Partie gegen Bots).</summary>
    public Func<Voice.VoiceChat?>? VoiceSource { get; set; }

    /// <summary>Bei Push-to-Talk oben ein Hinweis auf die Taste, solange gesendet wird „Mikro an“.</summary>
    private void UpdateMic()
    {
        var voice = VoiceSource?.Invoke();
        bool hint = voice is not null && VoiceSettings.Mode == MicMode.PushToTalk;
        _mic.Visible = hint;
        if (!hint) return;
        _mic.Text = voice!.Transmitting ? Tr("VOICE_PTT_LIVE") : string.Format(Tr("VOICE_PTT_HINT"), VoiceSettings.KeyName);
        _mic.Modulate = voice.Transmitting ? Ui.Green : Ui.Muted;
    }

    // ---------- Aufbau ----------

    private void Rebuild()
    {
        var v = _match.View;
        var r = v.Round;
        Header(v);
        ShowError(_match.LastError ?? "");
        Ui.Clear(_hand);
        Ui.Clear(_promptBox);
        Ui.Clear(_stage);
        Ui.Clear(_scores);

        // Bei Abrechnung und Siegerehrung braucht die Bühne den ganzen Platz; die Hand ist dann ausgespielt.
        bool wide = v.Finished || r.Phase == RoundPhase.Review;
        _hand.Visible = !wide;
        if (!wide) Hand(v);
        Center(v);
        Scores(v);
        _prompt.Visible = _promptBox.GetChildCount() > 0;
        _prompt.OffsetTop = _prompt.OffsetBottom = -Edge;
        _stagePanel.Visible = _stage.GetChildCount() > 0;
        _stageArea.AddThemeConstantOverride("margin_left", Edge);
        _stageArea.AddThemeConstantOverride("margin_right", ScoreWidth + 2 * Edge);
        _stageArea.AddThemeConstantOverride("margin_top", BarHeight + 12);
        _stageArea.AddThemeConstantOverride("margin_bottom", wide ? Edge : HandHeight + 2 * Edge);
        StageIn($"{r.Index}/{r.Phase}/{v.Finished}");
        Effects(v);
    }

    /// <summary>
    /// Umbrechende Texte haben direkt nach einem Neuaufbau noch keine Breite und verlangen einen Moment lang mehrere
    /// tausend Pixel Höhe. Die Bühne wächst mit, schrumpft aber nicht von selbst zurück, und die mittig gesetzte Tafel
    /// läge unter dem Bildrand. Deshalb hier wieder auf den Bildschirm setzen, sobald der Inhalt passt.
    /// </summary>
    private void FitStage()
    {
        float screen = _stageArea.GetParentAreaSize().Y;
        if (_stageArea.Size.Y <= screen + 1 || _stageArea.GetCombinedMinimumSize().Y > screen) return;
        _stageArea.Size = new Vector2(_stageArea.Size.X, screen);
        // Während des Sortierens verwirft Godot eine neue Anforderung, deshalb erst danach.
        _stageArea.CallDeferred(Container.MethodName.QueueSort);
    }

    /// <summary>Neue Entscheidung auf der Bühne kurz einblenden; bei bloßen Änderungen nicht noch einmal.</summary>
    private void StageIn(string key)
    {
        if (!_stagePanel.Visible || key == _stageKey) return;
        _stageKey = key;
        if (_match.View.Finished) { Ceremony(); return; }
        _stagePanel.Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(_stagePanel, "modulate:a", 1f, 0.2f);
    }

    /// <summary>Erst die Siegerehrung auf der Straße, dann die Ergebniskarte. Bis dahin ist die Bühne unsichtbar und nicht klickbar.</summary>
    private async void Ceremony()
    {
        _stagePanel.Modulate = new Color(1, 1, 1, 0);
        _stagePanel.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
        await ToSignal(GetTree().CreateTimer(CeremonySeconds), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this)) return;
        _awarded = true;
        _prompt.Visible = false;
        _stagePanel.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Inherited;
        CreateTween().TweenProperty(_stagePanel, "modulate:a", 1f, 0.35f);
    }

    private const double CeremonySeconds = 5;
    private bool _awarded;

    private void ShowError(string text)
    {
        _error.Text = text;
        _errorPanel.Visible = text.Length > 0;
    }

    private void Header(MatchState v)
    {
        var r = v.Round;
        _act.Text = Tr("ACT_" + r.Act.ToString().ToUpperInvariant());
        _act.AddThemeColorOverride("font_color", r.Act switch { Act.PeakTime => Ui.Gold, Act.Afterhour => Ui.Pink, _ => Ui.Paper });
        Ui.Clear(_pips);
        for (int i = 0; i < v.Bouncers.Count; i++)
            _pips.AddChild(new ColorRect
            {
                Color = i < r.Index ? Ui.Muted : i == r.Index ? Ui.Pink : Ui.Steel, CustomMinimumSize = new Vector2(i == r.Index ? 26 : 14, 6),
            });
        _pips.TooltipText = string.Format(Tr("HUD_ROUND"), r.Index + 1, v.Bouncers.Count);
        _club.Text = _texts.ClubName(r.ClubId).ToUpper();
        var color = _looks.TryGetValue(r.ClubId, out var look) ? ClubStreet.Hex(look.Primary) : Ui.Pink;
        _club.AddThemeColorOverride("font_color", color.Luminance < 0.45f ? color.Lightened(0.35f) : color);
        _rule.Text = _rule.TooltipText = r.WarmUp ? Tr("HUD_WARMUP_RULE") : _texts.ClubRule(r.ClubId);
        // Lange Hausregeln kleiner setzen statt abschneiden.
        int size = 16;
        while (size > 11 && Ui.Bold.GetStringSize(_rule.Text, HorizontalAlignment.Left, -1, size).X > 720) size--;
        _rule.AddThemeFontSizeOverride("font_size", size);
        _phase.Text = Tr("PHASE_" + r.Phase.ToString().ToUpperInvariant());
        string key = $"{r.Index}/{r.Phase}/{r.Current}";
        if (key == _timerKey) return;
        _timerKey = key;
        _timer.Restart();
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

    /// <summary>Karte auf die Hand; neu gezogene fliegen von unten ein.</summary>
    private void ToHand(string id, CardView card)
    {
        if (_dealt.Add($"{_match.View.Round.Index}/{id}")) card.Deal(_hand.GetChildCount() * 0.08f);
        _hand.AddChild(card);
    }

    private void Hand(MatchState v)
    {
        var r = v.Round;
        var me = Me(v);
        if (r.BouncerId == _match.MyId)
        {
            if (r.OrderId is { } order) ToHand(order, CardView.Order(_texts, order, new Vector2(250, HandHeight)));
            if (r.Codeword is { } word) _hand.AddChild(Note(string.Format(Tr("HUD_CODEWORD_BOUNCER"), _texts.Codeword(r.ClubId, word))));
        }
        else if (me is not null)
        {
            ToHand(me.RoleId, CardView.Role(_texts, me.RoleId, RoleSize));
            if (me.ExcuseId is { } ex) ToHand(ex, CardView.Excuse(_texts, ex, ExcuseSize));
            if (me.GoalId is { } goal) ToHand(goal, CardView.Goal(_texts, goal, SmallSize));
            if (me.ChaosId is { } chaos && !me.ChaosUsed) ToHand("chaos", PlayableCard(v, chaos, chaos: true));
        }
        var player = v.Players.Single(p => p.Id == _match.MyId);
        if (player.JokerId is { } joker && !player.JokerUsed && me is not null) ToHand("joker", PlayableCard(v, joker, chaos: false));
    }

    private static Control Note(string text)
    {
        var note = Ui.Panel(Ui.Box(Ui.Gold, 8, 10), Ui.Text(text, 17, Ui.Night, Ui.Bold));
        note.CustomMinimumSize = new Vector2(170, 0);
        note.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        return note;
    }

    /// <summary>Joker und Chaos-Karte mit Knopf zum Zünden, beim Vordrängeln dazu die Wahl des Gastes.</summary>
    private CardView PlayableCard(MatchState v, string cardId, bool chaos)
    {
        var r = v.Round;
        var effect = _texts.JokerEffect(cardId);
        int mine = r.Queue.IndexOf(_match.MyId);
        bool usable = effect switch
        {
            JokerEffect.SecondChance => r.Phase == RoundPhase.Stamp && r.SecondChanceId is null
                && r.Guests.Any(g => g.PlayerId == _match.MyId && !g.Admitted),
            JokerEffect.IdentityTheft => r.Phase == RoundPhase.Plea && mine > 0 && r.Current == mine - 1,
            _ => r.Phase is RoundPhase.LineUp or RoundPhase.Plea,
        };
        var footer = Ui.Column(4);
        string? target = null;
        if (effect == JokerEffect.CutInLine)
        {
            var waiting = r.Queue.Where((id, i) => id != _match.MyId && !(r.Phase == RoundPhase.Plea && i <= r.Current)).ToList();
            if (waiting.Count == 0) usable = false;
            else
            {
                _cutTarget = waiting.Contains(_cutTarget ?? "") ? _cutTarget : waiting[^1];
                var pick = new OptionButton { ClipText = true };
                pick.AddThemeFontSizeOverride("font_size", 13);
                foreach (var id in waiting) pick.AddItem(NameOf(v, id));
                pick.Selected = waiting.IndexOf(_cutTarget!);
                pick.ItemSelected += i => _cutTarget = waiting[(int)i];
                footer.AddChild(pick);
                target = _cutTarget;
            }
        }
        var button = Ui.Button(chaos ? "play_chaos" : "play_joker", Tr("HUD_PLAY_CARD"), () => _match.Send(new PlayCard(chaos, target ?? _cutTarget)), Ui.Look.Primary, size: 15);
        button.Disabled = !usable;
        // Auf hellem Papier braucht der gesperrte Knopf eine eigene Farbe.
        button.AddThemeStyleboxOverride("disabled", Ui.Box(new Color(Ui.Ink, 0.12f), 7, 6));
        button.AddThemeColorOverride("font_disabled_color", new Color(Ui.Ink, 0.55f));
        footer.AddChild(button);
        return CardView.Joker(_texts, cardId, chaos, SmallSize, footer, footer.GetChildCount() * 36);
    }

    // ---------- Was die Phase will ----------

    private void Say(string text, int size = 20) => _promptBox.AddChild(Ui.Heading(text, size));

    private void Center(MatchState v)
    {
        var r = v.Round;
        var me = Me(v);
        bool bouncer = r.BouncerId == _match.MyId;
        if (v.Finished)
        {
            End(v);
            return;
        }
        if (r.RevealedRule is { } raid && r.Phase != RoundPhase.Review)
            _promptBox.AddChild(Ui.Row(8, Ui.Icon("joker_raid", 24, Ui.Gold), Grow(Ui.Text(Tr("HUD_RAID") + " " + CardTexts.Of(raid), 15, Ui.Gold, Ui.Bold))));
        if (r.InitiateId == _match.MyId && r.Codeword is { } secret && r.Phase < RoundPhase.Review)
            _promptBox.AddChild(Ui.Text(string.Format(Tr("HUD_CODEWORD_INITIATE"), _texts.Codeword(r.ClubId, secret)), 18, Ui.Gold, Ui.Bold));

        switch (r.Phase)
        {
            case RoundPhase.Draft when me is { ExcuseId: null }:
                _stage.AddChild(Centered(Ui.Heading(Tr("HUD_PICK_EXCUSE"), 26, wrap: false)));
                var choices = Ui.Row(18);
                choices.Alignment = BoxContainer.AlignmentMode.Center;
                for (int i = 0; i < me.ExcuseOptions.Count; i++)
                {
                    int option = i;
                    choices.AddChild(CardView.Excuse(_texts, me.ExcuseOptions[i], new Vector2(250, 262))
                        .AsButton($"excuse_{i}", _ => _match.Send(new ChooseExcuse(option))));
                }
                _stage.AddChild(choices);
                SwapGoalButton(v);
                break;
            case RoundPhase.Draft:
            case RoundPhase.LineUp:
                Say(bouncer ? Tr("HUD_YOU_ARE_BOUNCER") : Tr("HUD_QUEUE").TrimEnd(':'));
                QueueOrder(v);
                if (r.Phase == RoundPhase.Draft && me is not null) SwapGoalButton(v);
                break;
            case RoundPhase.Plea:
                Plea(v, me, bouncer);
                break;
            case RoundPhase.Verdict when bouncer:
                Verdict(v);
                break;
            case RoundPhase.Verdict:
                Say(Tr("HUD_WAIT_VERDICT"));
                if (r.SecondChanceId is { } other) _promptBox.AddChild(Ui.Text(string.Format(Tr("HUD_SECOND_CHANCE"), NameOf(v, other)), 16));
                break;
            case RoundPhase.Stamp:
                if (me is null)
                {
                    var admitted = r.Guests.Where(g => g.Admitted).Select(g => NameOf(v, g.PlayerId)).ToList();
                    Say(admitted.Count == 0 ? Tr("HUD_NOBODY_IN")
                        : string.Join(", ", admitted) + " " + Tr(admitted.Count == 1 ? "HUD_GOT_IN_ONE" : "HUD_GOT_IN"), 24);
                }
                break;
            case RoundPhase.Guess when me is { Admitted: false, Guess: null }:
                _stage.AddChild(Centered(Ui.Heading(Tr("HUD_GUESS"), 26, wrap: false)));
                var orders = Ui.Row(16);
                orders.Alignment = BoxContainer.AlignmentMode.Center;
                for (int i = 0; i < r.GuessOptions.Count; i++)
                {
                    int option = i;
                    orders.AddChild(CardView.Order(_texts, r.GuessOptions[i], new Vector2(250, 262)).AsButton($"guess_{i}", _ => _match.Send(new GuessOrder(option))));
                }
                _stage.AddChild(orders);
                break;
            case RoundPhase.Guess:
                Say(Tr("HUD_WAIT_GUESS"));
                break;
            case RoundPhase.Review:
                Review(v, me, bouncer);
                break;
        }
    }

    /// <summary>Geheimziel einmal pro Partie ohne Punktverlust tauschen (ChatGPT-Prüfung F087/F195).</summary>
    private void SwapGoalButton(MatchState v)
    {
        if (v.Players.FirstOrDefault(p => p.Id == _match.MyId) is { GoalSwapUsed: false })
            _promptBox.AddChild(Ui.Button("swap_goal", Tr("HUD_SWAP_GOAL"), () => _match.Send(new SwapGoal()), icon: "joker_second_chance", size: 16));
    }

    /// <summary>Reihenfolge der Schlange als nummerierte Marken in Spielerfarbe.</summary>
    private void QueueOrder(MatchState v)
    {
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 6);
        flow.AddThemeConstantOverride("v_separation", 6);
        foreach (var (id, i) in v.Round.Queue.Select((id, i) => (id, i)))
        {
            var box = Ui.Box(new Color(Ui.Paper, 0.1f), 6, 5, ColorOf(v, id));
            box.BorderWidthLeft = 5;
            box.ContentMarginLeft = 11;
            flow.AddChild(Ui.Panel(box, Ui.Text($"{i + 1}  {NameOf(v, id)}", 16, Ui.Paper, Ui.Bold, wrap: false)));
        }
        _promptBox.AddChild(flow);
    }

    private void Plea(MatchState v, GuestState? me, bool bouncer)
    {
        var r = v.Round;
        string at = r.Queue[r.Current];
        var g = r.Guests.Single(x => x.PlayerId == at);
        // Im eigenen Zug „Du bist dran.“ statt „Du steht an der Tür.“ (ChatGPT-Prüfung F156).
        bool myTurn = at == _match.MyId;
        Say(myTurn ? Tr("HUD_YOUR_TURN") : string.Format(Tr("HUD_AT_DOOR"), NameOf(v, at)), 24);
        if (!myTurn)
        {
            _promptBox.AddChild(Ui.Text(_texts.Role(g.RoleId), 16, Ui.Muted, Ui.Bold));
            if (_texts.Card<RoleCard>(g.RoleId).Tags is { Count: > 0 } tags) _promptBox.AddChild(Ui.Traits(tags, CardView.RoleColor, Ui.Night, 13));
            if (g.ExcuseId is { } excuse) _promptBox.AddChild(Ui.Panel(Ui.Box(Ui.Paper, 8, 10), Ui.Text($"„{_texts.Excuse(excuse)}“", 16, Ui.Night, Ui.Bold)));
        }
        if (myTurn || bouncer)
        {
            // Geheimbund-Keller (5.1): Der Türsteher bestätigt das Codewort stumm; sichtbar wird es erst mit dem Urteil.
            if (bouncer && r.Codeword is not null)
                _promptBox.AddChild(g.ByCodeword
                    ? Ui.Text(Tr("HUD_CODEWORD_CONFIRMED"), 15, Ui.Green)
                    : Ui.Button("codeword", Tr("HUD_CODEWORD_HEARD"), () => _match.Send(new ConfirmCodeword()), size: 16));
            _promptBox.AddChild(Ui.Button("end_plea", Tr("HUD_END_PLEA"), () => _match.Send(new EndPlea()), Ui.Look.Primary, "check", 20));
        }
        else if (me is not null)
        {
            // Live-Wette: nur „kommt rein“, so viele Tipps, wie es Plätze gibt.
            int left = PleaTiming.Admitted(v.Players.Count) - r.Bets.Count(b => b.BettorId == _match.MyId);
            if (r.Bets.Any(b => b.BettorId == _match.MyId && b.TargetId == at))
                _promptBox.AddChild(Ui.Row(8, Ui.Icon("check", 20, Ui.Green), Grow(Ui.Text(Tr("HUD_BET_PLACED"), 16, Ui.Green, Ui.Bold))));
            else if (left > 0) _promptBox.AddChild(Ui.Button("bet_in", string.Format(Tr("HUD_BET_IN"), left), () => _match.Send(new PlaceBet(true)), Ui.Look.Primary, "door", 18));
            else _promptBox.AddChild(Ui.Text(Tr("HUD_BET_NONE"), 15, Ui.Muted));
        }
    }

    /// <summary>Urteil des Türstehers: Rollenkarten der Schlange anklicken, dann stempeln.</summary>
    private void Verdict(MatchState v)
    {
        var r = v.Round;
        var open = r.Queue.Where(id => !r.Guests.Single(x => x.PlayerId == id).ByCodeword).ToList();
        int count = Math.Min(v.Players.Count <= 4 ? 1 : 2, open.Count);
        Say(string.Format(Tr("HUD_ADMIT"), count), 24);
        _promptBox.AddChild(Ui.Text(Tr("HUD_BAN_FIRST"), 15, Ui.Muted));
        if (r.SecondChanceId is { } again) _promptBox.AddChild(Ui.Text(string.Format(Tr("HUD_SECOND_CHANCE"), NameOf(v, again)), 15, Ui.Gold, Ui.Bold));
        _verdict.RemoveWhere(id => !open.Contains(id));
        const int gap = 10;
        float space = 1280 - ScoreWidth - 3 * Edge - 32;
        float width = Math.Min(176, (space - gap * (open.Count - 1)) / Math.Max(1, open.Count));
        var row = Ui.Row(gap);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (var id in open)
        {
            var g = r.Guests.Single(x => x.PlayerId == id);
            var box = Ui.Box(ColorOf(v, id), 6, 3);
            var name = Ui.Heading(NameOf(v, id), 17, Colors.White, wrap: false);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            row.AddChild(Ui.Column(8, Ui.Panel(box, name), CardView.Role(_texts, g.RoleId, new Vector2(width, 252)).AsButton("admit_" + id,
                on => { if (on) _verdict.Add(id); else _verdict.Remove(id); }, toggle: true, selected: _verdict.Contains(id))));
        }
        _stage.AddChild(row);
        _promptBox.AddChild(Ui.Button("verdict", Tr("HUD_VERDICT"), () => { if (_match.Send(new Admit(_verdict.ToList()))) _verdict.Clear(); }, Ui.Look.Primary, "door", 22));
    }

    private void Review(MatchState v, GuestState? me, bool bouncer)
    {
        var r = v.Round;
        _stage.CustomMinimumSize = new Vector2(900, 0);
        if (r.OrderId is { } order)
        {
            _stage.AddChild(Ui.Heading(Tr("HUD_ORDER_WAS").TrimEnd(':'), 24, wrap: false));
            _stage.AddChild(Ui.Row(12, Rule("ban", "CARD_BAN", Ui.Red, _texts.Ban(order)), Rule("check", "CARD_DUTY", Color.FromHtml("1f8a5a"), _texts.Duty(order))));
        }
        if (r.Codeword is { } word) _stage.AddChild(Ui.Text(string.Format(Tr("HUD_CODEWORD_WAS"), _texts.Codeword(r.ClubId, word)), 16, Ui.Gold, Ui.Bold));
        _stage.AddChild(Ui.Heading(Tr("HUD_GOAL_MET"), 20, wrap: false));
        foreach (var g in r.Guests.Where(g => g.PlayerId != _match.MyId))
        {
            var name = Ui.Heading(NameOf(v, g.PlayerId), 17, wrap: false);
            name.CustomMinimumSize = new Vector2(92, 0);
            name.ClipText = true;
            var goal = Grow(Ui.Text(g.GoalId is null ? "" : _texts.Goal(g.GoalId), 15));
            var mine = r.GoalVotes.FirstOrDefault(x => x.GuestId == g.PlayerId);
            var yes = Ui.Button("goal_yes_" + g.PlayerId, Tr("HUD_YES"), () => _match.Send(new VoteGoal(g.PlayerId, true)), icon: "check", size: 15);
            var no = Ui.Button("goal_no_" + g.PlayerId, Tr("HUD_NO"), () => _match.Send(new VoteGoal(g.PlayerId, false)), icon: "cross", size: 15);
            Chosen(yes, mine is { Fulfilled: true }, Ui.Green);
            Chosen(no, mine is { Fulfilled: false }, Ui.Alarm);
            var row = Ui.Row(8, new ColorRect { Color = ColorOf(v, g.PlayerId), CustomMinimumSize = new Vector2(6, 0) },
                Ui.Icon(g.Admitted ? "door" : "ban", 20, g.Admitted ? Ui.Green : Ui.Muted), name, goal, yes, no);
            if (!bouncer && !r.ChatVotes)
            {
                var fav = Ui.Button("favorite_" + g.PlayerId, Tr("HUD_FAVORITE"), () => _match.Send(new VoteFavorite(g.PlayerId)), icon: "heart", size: 15);
                Chosen(fav, r.FavoriteVotes.GetValueOrDefault(_match.MyId) == g.PlayerId, Ui.Pink);
                row.AddChild(fav);
            }
            _stage.AddChild(row);
        }
        if (r.ChatVotes) _stage.AddChild(Ui.Text(ChatTally(v), 16, Ui.Gold, Ui.Bold));
        var bottom = Ui.Row(12);
        if (me is { Admitted: false })
        {
            bool filed = r.Complaints.GetValueOrDefault(_match.MyId);
            bottom.AddChild(Ui.Button("complaint", Tr(filed ? "HUD_COMPLAINED" : "HUD_COMPLAIN"), () => _match.Send(new VoteComplaint(!filed)), icon: "flag"));
        }
        bottom.AddChild(Ui.Spacer());
        var next = Ui.Button("next", Tr("HUD_NEXT"), () => _match.Send(new Advance()), Ui.Look.Primary, size: 20);
        next.CustomMinimumSize = new Vector2(200, 0);
        bottom.AddChild(next);
        _stage.AddChild(bottom);
    }

    /// <summary>Eigene Stimme: Der gewählte Knopf ist gesperrt und trägt die Farbe der Wahl.</summary>
    private static void Chosen(Button button, bool chosen, Color color)
    {
        button.Disabled = chosen;
        if (!chosen) return;
        button.AddThemeStyleboxOverride("disabled", Ui.Box(color, 7, 8));
        button.AddThemeColorOverride("font_disabled_color", Ui.Night);
        button.AddThemeColorOverride("icon_disabled_color", Ui.Night);
    }

    private static Control Rule(string icon, string title, Color color, string text)
    {
        var box = Ui.Panel(Ui.Box(Ui.Paper, 8, 12), Ui.Column(2,
            Ui.Row(6, Ui.Icon(icon, 16, color), Ui.Text(TranslationServer.Translate(title).ToString().ToUpper(), 14, color, Ui.Title, wrap: false)),
            Ui.Text(text, 17, Ui.Night, Ui.Bold)));
        return Grow(box);
    }

    /// <summary>Streamer-Modus (5.4): „Chat wählt: !1 Anna 4 · !2 Ben 1 …“ in Schlangenreihenfolge.</summary>
    private string ChatTally(MatchState v)
    {
        var r = v.Round;
        var parts = r.Queue.Select((id, i) => $"!{i + 1} {NameOf(v, id)} {r.ChatTally.GetValueOrDefault(id)}");
        return Tr("HUD_CHAT_VOTES") + " " + string.Join(" · ", parts);
    }

    /// <summary>
    /// Gästeliste rechts: Farbe, Name, wer an der Tür steht, Punkte. Während Plädoyers und Urteil statt der Punkte der
    /// Petz-Knopf. Menschliche Mitspieler haben dazu Stummschalten, Melden und (nur Host) Rauswerfen.
    /// </summary>
    private void Scores(MatchState v)
    {
        var r = v.Round;
        bool acting = !v.Finished && r.Phase is RoundPhase.Plea or RoundPhase.Verdict;
        _scores.AddChild(Ui.Heading(Tr("HUD_SCORES"), 18, wrap: false));
        var last = v.Results.Count > 0 && !acting ? v.Results[^1] : null;
        bool reporting = false;
        foreach (var p in v.Players.OrderByDescending(p => p.Score))
        {
            string note = p.VestRound == r.Index ? Tr("HUD_TAG_VEST") : "";
            if (v.Banned.Contains(p.Id)) note = Tr("HUD_TAG_KICKED");
            else if (p.Away) note = Tr("HUD_TAG_AWAY");
            var name = Ui.Text(p.Name, 16, p.Id == _match.MyId ? Ui.Gold : Ui.Paper, Ui.Bold, wrap: false);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            var who = Grow(Ui.Column(-3, name));
            who.Alignment = BoxContainer.AlignmentMode.Center;
            if (note.Length > 0) who.AddChild(Ui.Text(note.Trim('(', ')'), 12, Ui.Muted, wrap: false));
            var row = Ui.Row(6, new ColorRect { Color = ColorOf(v, p.Id), CustomMinimumSize = new Vector2(6, 28) }, who);
            if (p.Id == r.BouncerId) row.AddChild(Ui.Icon("door", 18, Ui.Gold, Tr("HUD_TAG_BOUNCER").Trim('(', ')')));

            if (p.Id != _match.MyId && !_match.IsBot(p.Id)) SafetyButtons(v, p, row);
            bool canReport = !v.Finished && !r.WarmUp && p.Id != _match.MyId && r.Phase is RoundPhase.LineUp or RoundPhase.Plea or RoundPhase.Verdict
                && r.Reports.All(x => x.ReporterId != _match.MyId || x.TargetId != p.Id);
            if (canReport)
            {
                reporting = true;
                row.AddChild(Ui.IconButton("report_" + p.Id, "snitch", string.Format(Tr("HUD_REPORT"), RoundScoring.ReportsNeeded(v.Players.Count)),
                    () => _match.Send(new ReportClubRule(p.Id))));
            }
            // Während Plädoyers und Urteil nur Namen, damit die Liste nicht vom Gast ablenkt (ChatGPT-Prüfung, Layout).
            if (!acting)
            {
                if (last is not null) row.AddChild(Ui.Text($"{last.GetValueOrDefault(p.Id):+0;-0;0}", 14, last.GetValueOrDefault(p.Id) > 0 ? Ui.Green : Ui.Muted, Ui.Bold, wrap: false));
                var score = Ui.Heading($"{p.Score}", 21, wrap: false);
                score.CustomMinimumSize = new Vector2(30, 0);
                score.HorizontalAlignment = HorizontalAlignment.Right;
                row.AddChild(score);
            }
            _scores.AddChild(row);
        }
        if (reporting)
            _scores.AddChild(Ui.Row(5, Ui.Icon("snitch", 14, Ui.Muted), Grow(Ui.Text(string.Format(Tr("HUD_REPORT"), RoundScoring.ReportsNeeded(v.Players.Count)), 12, Ui.Muted))));
        var pending = v.Postponed.Where(id => !v.Finished && v.Bouncers.LastIndexOf(id) > v.RoundIndex).ToList();
        if (pending.Count > 0)
            _scores.AddChild(Ui.Text(string.Format(Tr("HUD_POSTPONED"), string.Join(", ", pending.Select(id => NameOf(v, id)))), 13, Ui.Muted));
    }

    /// <summary>Lobby-Schutz (3.8) während der Nacht: stumm, melden, und für den Host rauswerfen.</summary>
    private void SafetyButtons(MatchState v, PlayerState p, HBoxContainer row)
    {
        bool muted = PlayerSafety.IsMuted(p.Id);
        row.AddThemeConstantOverride("separation", 3);
        row.AddChild(Ui.IconButton("mute_" + p.Id, muted ? "mic_off" : "mic", Tr(muted ? "SAFETY_UNMUTE" : "SAFETY_MUTE"), () => { PlayerSafety.ToggleMute(p.Id); Rebuild(); }));
        row.AddChild(Ui.IconButton("report_player_" + p.Id, "flag", Tr("SAFETY_REPORT"),
            () => PlayerSafety.Report(p.Id, p.Name, $"Nacht {v.Night}, Runde {v.Round.Index + 1}, {v.Round.Phase}")));
        if (_match.IsHost && !v.Banned.Contains(p.Id))
            row.AddChild(Ui.IconButton("kick_" + p.Id, "kick", Tr("SAFETY_KICK"), () => _match.Kick(p.Id)));
    }

    // ---------- Hilfen ----------

    private static T Grow<T>(T control) where T : Control
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return control;
    }

    private static Control Centered(Control control)
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return control;
    }

    private static Color ColorOf(MatchState v, string id) => PlayerColors.Of(Math.Max(0, v.Players.FindIndex(p => p.Id == id)));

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
        var vips = string.Join(", ", v.Vips.Select(id => NameOf(v, id)));
        if (!_awarded) _promptBox.AddChild(Centered(Ui.Heading(string.Format(Tr("HUD_VIP"), vips), 40, Ui.Gold, wrap: false)));
        _stage.CustomMinimumSize = Vector2.Zero;
        _stage.AddChild(Centered(Ui.Row(12, Ui.Icon("tag_royal", 34, Ui.Gold), Ui.Heading(string.Format(Tr("HUD_VIP"), vips), 32, Ui.Gold, wrap: false))));
        var side = Ui.Column(10);
        side.CustomMinimumSize = new Vector2(300, 0);
        side.AddChild(Ui.Text(_careerLine, 18, Ui.Paper, Ui.Bold));
        side.AddChild(Ui.Text(Tr("CAREER_STAMP"), 14, Ui.Muted));
        side.AddChild(Choice("choose_stamp", Core.Progress.UnlockKind.Stamp, Settings.CareerStore.Profile.Stamp));
        side.AddChild(Ui.Text(Tr("CAREER_ROPE"), 14, Ui.Muted));
        side.AddChild(Choice("choose_rope", Core.Progress.UnlockKind.Rope, Settings.CareerStore.Profile.Rope));
        side.AddChild(Ui.Spacer());
        var row = Ui.Row(20);
        if (Core.Progress.ResultCard.For(v, _match.MyId) is { } card)
        {
            row.AddChild(new ResultCardView(card, _texts) { Name = "ResultCard" });
            side.AddChild(Ui.Button("save_result_card", Tr("RESULT_SAVE"), () => SaveCard(card)));
        }
        // Verbindungs-Log (4.2) nur, wenn es eine Netzpartie war; gegen Bots gibt es keine Verbindungen.
        if (_match.Networked)
            side.AddChild(Ui.Button("export_netlog", Tr("NETLOG_EXPORT"), () => ShowError(string.Format(Tr("NETLOG_SAVED"), Diagnostics.NetLog.Export(openFolder: true))), Ui.Look.Quiet));
        side.AddChild(Ui.Button("to_menu", Tr("MENU_BACK"), () => Boot.Game.Current?.ToMenu(), Ui.Look.Primary, size: 20));
        row.AddChild(side);
        _stage.AddChild(row);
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
        ShowError(ok ? string.Format(Tr("RESULT_SAVED"), full) : Tr("RESULT_SAVE_FAILED"));
        if (ok && DisplayServer.GetName() != "headless") OS.ShellShowInFileManager(full);
    }

    private static string NameOf(MatchState v, string id) => v.Players.FirstOrDefault(p => p.Id == id)?.Name ?? id;
}
