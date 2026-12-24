using System;
using Godot;
using KommstHierNichtRein.Core.Voice;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Safety;
using KommstHierNichtRein.Settings;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Lobby vor der Partie (Umsetzungsplan 1.2): Status, Lobby-ID zum Kopieren, wer da ist, und für den Host
/// „Freunde einladen“ (Steam-Overlay), „Bot dazu“ und „Starten“. Verschwindet, sobald die Partie läuft.
/// Knöpfe tragen wie im <see cref="MatchHud"/> in den Metadaten <c>action</c> einen Namen.
/// </summary>
public partial class LobbyPanel : CanvasLayer
{
    private readonly Func<string> _status;
    private readonly Func<ulong> _lobbyId;
    private readonly Action? _invite;
    private LocalMatch? _match;
    private Label _statusLabel = null!;
    private VBoxContainer _members = null!;
    private VBoxContainer _buttons = null!;
    private Label _error = null!;

    public LobbyPanel(Func<string> status, Func<ulong> lobbyId, Action? invite)
    {
        _status = status;
        _lobbyId = lobbyId;
        _invite = invite;
    }

    public LobbyPanel() : this(() => "", () => 0, null) { }

    public override void _Ready()
    {
        _members = Ui.Column(3);
        _buttons = Ui.Column(8);
        _statusLabel = Text("", 15);
        _error = Ui.Text("", 15, Ui.Alarm, Ui.Bold);
        var box = Ui.Column(12, Ui.Heading(Tr("LOBBY_TITLE").ToUpper(), 40, Ui.Pink), _statusLabel, _members, _buttons, _error);
        box.CustomMinimumSize = new Vector2(440, 0);
        var panel = Ui.Panel(Ui.PanelBox(Ui.Pink, 22), box);
        panel.Theme = Ui.Theme;
        panel.Position = new Vector2(40, 24);
        AddChild(panel);
        Rebuild();
    }

    /// <summary>Partie anhängen, sobald die Lobby betreten ist.</summary>
    public void Attach(LocalMatch match)
    {
        _match = match;
        match.LobbyChanged += Rebuild;
        match.ViewChanged += () => Visible = !match.Started;
        Rebuild();
    }

    public override void _Process(double delta)
    {
        ulong id = _lobbyId();
        _statusLabel.Text = id == 0 ? _status() : $"{_status()}\n{Tr("LOBBY_ID")}: {id}";
    }

    private void Rebuild()
    {
        Ui.Clear(_members);
        Ui.Clear(_buttons);
        var back = Button("to_menu", Tr("MENU_BACK"), () => Boot.Game.Current?.ToMenu(), Ui.Look.Quiet);
        if (_match is null)
        {
            _buttons.AddChild(back);
            return;
        }
        foreach (var p in _match.Lobby)
        {
            var name = Ui.Text(p.Name, 20, p.Id == _match.MyId ? Ui.Gold : Ui.Paper, Ui.Bold, wrap: false);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var color = World.PlayerColors.Of(_members.GetChildCount());
            var row = Ui.Row(8, new ColorRect { Color = color, CustomMinimumSize = new Vector2(6, 28) }, Ui.Icon(_match.IsBot(p.Id) ? "bot" : "player", 22, color.Lightened(0.35f)), name);
            if (p.Id != _match.MyId) AddSafetyButtons(row, p.Id, p.Name);
            _members.AddChild(row);
        }
        if (_match.Lobby.Count == 0) _members.AddChild(Text(Tr("LOBBY_WAITING_HOST"), 16));

        if (_match.IsHost)
        {
            var start = Button("start", Tr("LOBBY_START"), () => _match.StartMatch(), Ui.Look.Primary, "door", 24);
            var fill = Ui.Row(8);
            if (_invite is not null) fill.AddChild(Button("invite", Tr("LOBBY_INVITE"), _invite, icon: "player"));
            fill.AddChild(Button("add_bot", Tr("LOBBY_ADD_BOT"), () => _match.AddBot(), icon: "bot"));
            _buttons.AddChild(fill);
            _buttons.AddChild(start);
        }
        else _members.AddChild(Text(Tr("LOBBY_HOST_STARTS"), 15));
        _buttons.AddChild(MicToggle());
        _buttons.AddChild(Ui.Row(8, Button("copy_id", Tr("LOBBY_COPY_ID"), () => DisplayServer.ClipboardSet(_lobbyId().ToString()), Ui.Look.Quiet),
            Button("export_netlog", Tr("NETLOG_EXPORT"), ExportLog, Ui.Look.Quiet)));
        _buttons.AddChild(back);
        _error.Text = _match.LastError ?? "";
        if (_match.WasKicked)
        {
            Ui.Clear(_members);
            Ui.Clear(_buttons);
            _buttons.AddChild(Button("to_menu", Tr("MENU_BACK"), () => Boot.Game.Current?.ToMenu(), Ui.Look.Primary));
        }
    }

    private void ExportLog()
    {
        string path = Diagnostics.NetLog.Export(openFolder: true);
        _error.Text = string.Format(Tr("NETLOG_SAVED"), path);
    }

    /// <summary>Lobby-Schutz (3.8): Stummschalten und Melden für alle, Rauswerfen nur für den Host.</summary>
    private void AddSafetyButtons(HBoxContainer row, string id, string name)
    {
        if (_match!.IsBot(id))
        {
            if (_match.IsHost) row.AddChild(Ui.IconButton("kick_" + id, "kick", Tr("SAFETY_KICK"), () => _match.Kick(id)));
            return;
        }
        bool muted = PlayerSafety.IsMuted(id);
        row.AddChild(Ui.IconButton("mute_" + id, muted ? "mic_off" : "mic", Tr(muted ? "SAFETY_UNMUTE" : "SAFETY_MUTE"), () => { PlayerSafety.ToggleMute(id); Rebuild(); }));
        row.AddChild(Ui.IconButton("report_player_" + id, "flag", Tr("SAFETY_REPORT"), () => PlayerSafety.Report(id, name, "Lobby")));
        if (_match!.IsHost) row.AddChild(Ui.IconButton("kick_" + id, "kick", Tr("SAFETY_KICK"), () => _match.Kick(id)));
    }

    /// <summary>Mikro offen oder Push-to-Talk (Entscheidung 07.12.2026); gespeichert in <see cref="VoiceSettings"/>.</summary>
    private CheckButton MicToggle()
    {
        var toggle = new CheckButton
        {
            Text = string.Format(Tr("VOICE_PTT_TOGGLE"), VoiceSettings.KeyName),
            ButtonPressed = VoiceSettings.Mode == MicMode.PushToTalk,
            TooltipText = Tr("VOICE_PTT_TOOLTIP"),
        };
        toggle.SetMeta("action", "push_to_talk");
        toggle.Toggled += on => VoiceSettings.Mode = on ? MicMode.PushToTalk : MicMode.Open;
        return toggle;
    }

    private static Label Text(string text, int size) => Ui.Text(text, size, Ui.Muted);

    private static Button Button(string action, string text, Action pressed, Ui.Look look = Ui.Look.Normal, string? icon = null, int size = 16) =>
        Ui.Button(action, text, pressed, look, icon, size);
}
