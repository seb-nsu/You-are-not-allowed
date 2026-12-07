using System;
using Godot;
using KommstHierNichtRein.Core.Voice;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Safety;
using KommstHierNichtRein.Settings;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Lobby vor der Partie (Umsetzungsplan 1.2), Greybox: Status, Lobby-ID zum Kopieren, wer da ist, und für den Host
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
    private HBoxContainer _buttons = null!;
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
        var panel = new PanelContainer { Position = new Vector2(24, 24), CustomMinimumSize = new Vector2(460, 0) };
        AddChild(panel);
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(Text(Tr("LOBBY_TITLE"), 24));
        _statusLabel = Text("", 16);
        box.AddChild(_statusLabel);
        _members = new VBoxContainer();
        box.AddChild(_members);
        _buttons = new HBoxContainer();
        box.AddChild(_buttons);
        _error = Text("", 14);
        _error.Modulate = new Color(1f, 0.5f, 0.4f);
        box.AddChild(_error);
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
        if (_match is null) return;
        foreach (var c in _members.GetChildren()) c.QueueFree();
        foreach (var c in _buttons.GetChildren()) c.QueueFree();
        foreach (var p in _match.Lobby)
        {
            var row = new HBoxContainer();
            row.AddChild(Text((p.Id == _match.MyId ? "▶ " : "• ") + p.Name, 18));
            if (p.Id != _match.MyId) AddSafetyButtons(row, p.Id, p.Name);
            _members.AddChild(row);
        }
        if (_match.Lobby.Count == 0) _members.AddChild(Text(Tr("LOBBY_WAITING_HOST"), 16));

        _buttons.AddChild(Button("copy_id", Tr("LOBBY_COPY_ID"), () => DisplayServer.ClipboardSet(_lobbyId().ToString())));
        _buttons.AddChild(MicToggle());
        _buttons.AddChild(Button("export_netlog", Tr("NETLOG_EXPORT"), ExportLog));
        if (_match.IsHost)
        {
            if (_invite is not null) _buttons.AddChild(Button("invite", Tr("LOBBY_INVITE"), _invite));
            _buttons.AddChild(Button("add_bot", Tr("LOBBY_ADD_BOT"), () => _match.AddBot()));
            _buttons.AddChild(Button("start", Tr("LOBBY_START"), () => _match.StartMatch()));
        }
        else _members.AddChild(Text(Tr("LOBBY_HOST_STARTS"), 14));
        _error.Text = _match.LastError ?? "";
        if (_match.WasKicked)
        {
            foreach (var c in _members.GetChildren()) c.QueueFree();
            foreach (var c in _buttons.GetChildren()) c.QueueFree();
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
            if (_match.IsHost) row.AddChild(Button("kick_" + id, Tr("SAFETY_KICK"), () => _match.Kick(id)));
            return;
        }
        bool muted = PlayerSafety.IsMuted(id);
        row.AddChild(Button("mute_" + id, Tr(muted ? "SAFETY_UNMUTE" : "SAFETY_MUTE"), () => { PlayerSafety.ToggleMute(id); Rebuild(); }));
        row.AddChild(Button("report_player_" + id, Tr("SAFETY_REPORT"), () => PlayerSafety.Report(id, name, "Lobby")));
        if (_match!.IsHost) row.AddChild(Button("kick_" + id, Tr("SAFETY_KICK"), () => _match.Kick(id)));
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

    private static Label Text(string text, int size)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static Button Button(string action, string text, Action pressed)
    {
        var b = new Button { Text = text };
        b.SetMeta("action", action);
        b.Pressed += pressed;
        return b;
    }
}
