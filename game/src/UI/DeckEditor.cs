using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Workshop;
using KommstHierNichtRein.Settings;

namespace KommstHierNichtRein.UI;

/// <summary>
/// In-Game-Deck-Editor (Umsetzungsplan 5.3): eigene Pakete mit Rollen, Ausreden (samt drei Notfall-Stichworten
/// je Sprache) und Geheimzielen anlegen, prüfen, speichern und für die Lobby aktivieren. Der Upload in den Steam Workshop
/// ist da, bleibt aber aus, bis das Spiel eine eigene App-ID hat. Start mit <c>--deck-editor</c>.
/// Knöpfe und Felder tragen in den Metadaten <c>action</c> einen Namen (wie im <see cref="MatchHud"/>).
/// </summary>
public partial class DeckEditor : CanvasLayer
{
    public enum Kind { Role, Excuse, Goal }

    private readonly IReadOnlyCollection<string> _roleTags;
    private PackDraft? _pack;
    private Kind _kind = Kind.Role;

    private OptionButton _packs = null!;
    private LineEdit _title = null!, _author = null!;
    private CheckButton _active = null!;
    private Button _upload = null!;
    private OptionButton _kindPicker = null!;
    private LineEdit _de = null!, _en = null!;
    private readonly List<LineEdit> _cuesDe = new(), _cuesEn = new();
    private VBoxContainer _cueBox = null!;
    private HFlowContainer _tagBox = null!;
    private CheckBox _streamSafe = null!;
    private VBoxContainer _cards = null!;
    private Label _status = null!;

    public DeckEditor(IReadOnlyCollection<string> roleTags) => _roleTags = roleTags;

    public DeckEditor() : this(Array.Empty<string>()) { }

    /// <summary>Das gerade bearbeitete Paket.</summary>
    public PackDraft? Pack => _pack;
    /// <summary>Letzte Meldung (Prüfung, Speichern, Upload).</summary>
    public string Status => _status.Text;

    public override void _Ready()
    {
        var panel = new PanelContainer { Theme = Ui.Theme };
        panel.AddThemeStyleboxOverride("panel", Ui.PanelBox(Ui.Pink, 20));
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        panel.OffsetLeft = panel.OffsetTop = 28;
        panel.OffsetRight = panel.OffsetBottom = -28;
        AddChild(panel);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        panel.AddChild(scroll);
        var box = Ui.Column(10);
        box.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(box);
        box.AddChild(Ui.Row(8, Ui.Heading(Tr("EDITOR_TITLE").ToUpper(), 36, Ui.Pink, wrap: false), Ui.Spacer(),
            Button("to_menu", Tr("MENU_BACK"), () => Boot.Game.Current?.ToMenu(), Ui.Look.Quiet)));

        var top = Ui.Row(8);
        box.AddChild(top);
        _packs = new OptionButton { CustomMinimumSize = new Vector2(260, 0) };
        _packs.SetMeta("action", "pack_select");
        _packs.ItemSelected += i => Open(WorkshopStore.All().ElementAtOrDefault((int)i));
        top.AddChild(_packs);
        top.AddChild(Button("pack_new", Tr("EDITOR_NEW"), New));
        top.AddChild(Button("pack_save", Tr("EDITOR_SAVE"), () => Save(), Ui.Look.Primary));
        top.AddChild(Button("pack_delete", Tr("EDITOR_DELETE"), Delete, Ui.Look.Danger));

        var meta = Ui.Row(8);
        box.AddChild(meta);
        _title = Field("pack_title", Tr("EDITOR_PACK_TITLE"), PackDraft.MaxTitle);
        _author = Field("pack_author", Tr("EDITOR_PACK_AUTHOR"), PackDraft.MaxAuthor);
        _title.TextChanged += t => { if (_pack is not null) _pack.Title = t; };
        _author.TextChanged += t => { if (_pack is not null) _pack.Author = t; };
        meta.AddChild(_title);
        meta.AddChild(_author);
        _active = new CheckButton { Text = Tr("EDITOR_ACTIVE") };
        _active.SetMeta("action", "pack_active");
        _active.Toggled += on => { if (_pack is not null) WorkshopStore.SetActive(_pack.Id, on); };
        meta.AddChild(_active);
        _upload = Button("pack_upload", Tr("EDITOR_UPLOAD"), Upload);
        _upload.Disabled = !Net.SteamWorkshop.Available;
        _upload.TooltipText = Net.SteamWorkshop.Available ? "" : Tr(Net.SteamWorkshop.Reason);
        meta.AddChild(_upload);

        box.AddChild(new HSeparator());
        _kindPicker = new OptionButton();
        foreach (var key in new[] { "EDITOR_ROLES", "EDITOR_EXCUSES", "EDITOR_GOALS" }) _kindPicker.AddItem(Tr(key));
        _kindPicker.SetMeta("action", "card_kind");
        _kindPicker.ItemSelected += i => { _kind = (Kind)(int)i; ShowForm(); };
        box.AddChild(_kindPicker);
        _de = Field("card_de", Tr("EDITOR_TEXT_DE"), PackDraft.MaxGoal);
        _en = Field("card_en", Tr("EDITOR_TEXT_EN"), PackDraft.MaxGoal);
        box.AddChild(_de);
        box.AddChild(_en);
        _cueBox = Ui.Column(6);
        box.AddChild(_cueBox);
        _cueBox.AddChild(Text(Tr("EDITOR_CUES"), 14));
        for (int i = 0; i < ExcuseCard.EmergencyCount; i++)
        {
            var row = Ui.Row(8);
            var de = Field($"cue_de_{i}", $"{i + 1}. DE", PackDraft.MaxEmergency);
            var en = Field($"cue_en_{i}", $"{i + 1}. EN", PackDraft.MaxEmergency);
            _cuesDe.Add(de);
            _cuesEn.Add(en);
            row.AddChild(de);
            row.AddChild(en);
            _cueBox.AddChild(row);
        }
        _tagBox = new HFlowContainer();
        foreach (var tag in _roleTags.OrderBy(t => t))
        {
            var check = new CheckBox { Text = Tr("TAG_" + tag.ToUpperInvariant()), Icon = Ui.IconTexture("tag_" + tag), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps };
            check.AddThemeConstantOverride("icon_max_width", 18);
            check.SetMeta("tag", tag);
            check.SetMeta("action", "tag_" + tag);
            _tagBox.AddChild(check);
        }
        box.AddChild(_tagBox);
        var add = Ui.Row(12);
        _streamSafe = new CheckBox { Text = Tr("EDITOR_STREAM_SAFE"), ButtonPressed = true };
        _streamSafe.SetMeta("action", "card_stream_safe");
        add.AddChild(_streamSafe);
        add.AddChild(Button("card_add", Tr("EDITOR_ADD"), Add, Ui.Look.Primary));
        box.AddChild(add);

        _status = Text("", 14);
        _status.Modulate = Ui.Gold;
        box.AddChild(_status);
        box.AddChild(new HSeparator());
        _cards = Ui.Column(6);
        box.AddChild(_cards);

        RefreshPacks();
        Open(WorkshopStore.All().FirstOrDefault());
        ShowForm();
    }

    /// <summary>Formular an die Kartenart anpassen.</summary>
    private void ShowForm()
    {
        _cueBox.Visible = _kind == Kind.Excuse;
        _tagBox.Visible = _kind == Kind.Role;
        int max = _kind switch { Kind.Role => PackDraft.MaxRole, Kind.Excuse => PackDraft.MaxExcuse, _ => PackDraft.MaxGoal };
        _de.MaxLength = max;
        _en.MaxLength = max;
    }

    public void New()
    {
        _pack = PackDraft.Create(Tr("EDITOR_DEFAULT_TITLE"), "", (int)(Time.GetTicksUsec() % int.MaxValue));
        Render();
        _status.Text = Tr("EDITOR_NEW_HINT");
    }

    private void Open(PackDraft? pack)
    {
        _pack = pack;
        Render();
    }

    /// <summary>Karte aus dem Formular ins Paket.</summary>
    public void Add()
    {
        if (_pack is null) New();
        string de = _de.Text.Trim(), en = _en.Text.Trim();
        if (de.Length == 0 || en.Length == 0) { _status.Text = Tr("EDITOR_NEED_BOTH"); return; }
        switch (_kind)
        {
            case Kind.Role:
                var tags = _tagBox.GetChildren().OfType<CheckBox>().Where(c => c.ButtonPressed).Select(c => c.GetMeta("tag").AsString()).ToList();
                _pack!.AddRole(de, en, tags, _streamSafe.ButtonPressed);
                break;
            case Kind.Excuse:
                var cuesDe = _cuesDe.Select(c => c.Text.Trim()).ToList();
                var cuesEn = _cuesEn.Select(c => c.Text.Trim()).ToList();
                if (cuesDe.Concat(cuesEn).Any(c => c.Length == 0)) { _status.Text = Tr("EDITOR_NEED_CUES"); return; }
                _pack!.AddExcuse(de, en, cuesDe, cuesEn, _streamSafe.ButtonPressed);
                foreach (var c in _cuesDe.Concat(_cuesEn)) c.Text = "";
                break;
            default:
                _pack!.AddGoal(de, en, _streamSafe.ButtonPressed);
                break;
        }
        _de.Text = _en.Text = "";
        Render();
    }

    /// <summary>Prüfen und speichern; mit Fehlern bleibt die Datei unverändert.</summary>
    public bool Save()
    {
        if (_pack is null) return false;
        var errors = _pack.Check(_roleTags);
        if (errors.Count > 0)
        {
            _status.Text = string.Format(Tr("EDITOR_ERRORS"), errors.Count) + "\n" + string.Join("\n", errors.Take(6));
            return false;
        }
        WorkshopStore.Save(_pack);
        RefreshPacks();
        _status.Text = string.Format(Tr(_pack.CardCount == 1 ? "EDITOR_SAVED_ONE" : "EDITOR_SAVED"), _pack.CardCount);
        return true;
    }

    private void Delete()
    {
        if (_pack is null) return;
        WorkshopStore.Delete(_pack.Id);
        RefreshPacks();
        Open(WorkshopStore.All().FirstOrDefault());
    }

    private void Upload()
    {
        if (_pack is null || !Save()) return;
        _status.Text = Tr("EDITOR_UPLOADING");
        Net.SteamWorkshop.Upload(_pack, (ok, message) =>
            _status.Text = ok ? Tr("EDITOR_UPLOADED") : string.Format(Tr("EDITOR_UPLOAD_FAILED"), Tr(message)));
    }

    private void RefreshPacks()
    {
        _packs.Clear();
        var all = WorkshopStore.All();
        foreach (var p in all) _packs.AddItem($"{p.Title} ({p.CardCount})");
        if (_pack is not null) _packs.Selected = all.ToList().FindIndex(p => p.Id == _pack.Id);
    }

    private void Render()
    {
        Ui.Clear(_cards);
        _title.Text = _pack?.Title ?? "";
        _author.Text = _pack?.Author ?? "";
        _active.SetPressedNoSignal(_pack is not null && WorkshopStore.Active().Contains(_pack.Id));
        if (_pack is null) { _cards.AddChild(Text(Tr("EDITOR_EMPTY"), 15)); return; }
        Section(Tr("EDITOR_ROLES"), _pack.Roles.Select(r => (r.Id, r.Text, r.StreamSafe, string.Join(", ", r.Tags.Select(t => Tr("TAG_" + t.ToUpperInvariant()))))), "kind_role", CardView.RoleColor);
        Section(Tr("EDITOR_EXCUSES"), _pack.Excuses.Select(e => (e.Id, e.Text, e.StreamSafe, string.Join(" / ", e.Emergency.De))), "kind_excuse", CardView.ExcuseColor);
        Section(Tr("EDITOR_GOALS"), _pack.SecretGoals.Select(g => (g.Id, g.Text, g.StreamSafe, "")), "kind_goal", CardView.GoalColor);
    }

    private void Section(string title, IEnumerable<(string Id, DraftText Text, bool Safe, string Extra)> cards, string icon, Color color)
    {
        var list = cards.ToList();
        _cards.AddChild(Ui.Row(8, Ui.Icon(icon, 22, color), Ui.Heading($"{title} ({list.Count})", 20, wrap: false)));
        foreach (var (id, text, safe, extra) in list)
        {
            var words = Ui.Column(0, Ui.Text($"{text.De} · {text.En}", 16, Ui.Paper, Ui.Bold));
            string note = string.Join(" · ", new[] { extra, safe ? "" : "16+" }.Where(x => x.Length > 0));
            if (note.Length > 0) words.AddChild(Ui.Text(note, 14, Ui.Muted));
            words.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var line = Ui.Box(new Color(Ui.Paper, 0.07f), 6, 8, color);
            line.BorderWidthLeft = 5;
            line.ContentMarginLeft = 14;
            _cards.AddChild(Ui.Panel(line, Ui.Row(10, words, Button("remove_" + id, Tr("EDITOR_REMOVE"), () => { _pack!.Remove(id); Render(); }, Ui.Look.Quiet))));
        }
    }

    private static LineEdit Field(string action, string placeholder, int max)
    {
        var field = new LineEdit { PlaceholderText = placeholder, MaxLength = max, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        field.SetMeta("action", action);
        return field;
    }

    private static Label Text(string text, int size) => Ui.Text(text, size, Ui.Muted);

    private static Button Button(string action, string text, Action pressed, Ui.Look look = Ui.Look.Normal, string? icon = null, int size = 16) =>
        Ui.Button(action, text, pressed, look, icon, size);
}
