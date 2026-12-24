using Godot;
using KommstHierNichtRein.Core.Net;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Bild der Clubstraße für Sichtprüfungen: <c>--screenshot=pfad.png</c> wartet einige Bilder, öffnet bei
/// <c>--door-open</c> die Tür, stellt bei <c>--club=&lt;id&gt;</c> das Lighting-Preset des Clubs ein (3.4) und speichert den Viewport.
/// <c>--view=lobby</c> und <c>--view=browser</c> (mit <c>--no-match</c>) zeigen Lobby und Lobbysuche mit Beispieldaten, ohne Steam.
/// <c>--view=motion</c> stellt vier Figuren in jeder Bewegung nebeneinander: ruhig, gehend, redend, jubelnd, enttäuscht. Braucht einen echten Renderer (nicht <c>--headless</c>),
/// in der Cloud z. B. <c>xvfb-run godot --path game --rendering-driver opengl3 -- --screenshot=/tmp/strasse.png</c>.
/// </summary>
public partial class ScreenshotTest : Node
{
    private const int Frames = 45;
    private readonly string _path;
    private readonly bool _doorOpen;
    private readonly string? _club;
    private readonly string? _view;
    private int _frame;

    public ScreenshotTest(string path, bool doorOpen, string? club = null, string? view = null)
    {
        _path = path;
        _doorOpen = doorOpen;
        _club = club;
        _view = view;
    }

    public ScreenshotTest() : this("user://strasse.png", false) { }

    public override void _Ready()
    {
        if (_view == "browser")
        {
            var browser = new UI.LobbyBrowserPanel(_ => { }, _ => { }, _ => { }) { DefaultLanguage = "de" };
            AddChild(browser);
            browser.Show(new[]
            {
                new LobbyListing(1, "Mia", "de", LobbyAge.Ab16, 1, 4, 8),
                new LobbyListing(2, "Kemal", "de", LobbyAge.StreamSafe, 1, 6, 8),
                new LobbyListing(3, "Ole", "en", LobbyAge.Ab16, 1, 2, 8),
            });
        }
        if (_view == "motion") Motion();
        if (_view == "lobby")
        {
            var lobby = new UI.LobbyPanel(() => Tr("LOBBY_TITLE"), () => 109775241234567890, () => { });
            AddChild(lobby);
            var match = Match.LocalMatch.NetHost(new LoopbackNetwork().Join("host"), 7, 1);
            AddChild(match);
            lobby.Attach(match);
        }
    }

    private readonly System.Collections.Generic.List<Avatars.Avatar> _walkers = new(), _talkers = new();

    private void Motion()
    {
        if (Boot.Game.Current?.Street is not { } street) return;
        street.ClearPlaceholders();
        var roles = Cards.CardData.Load().Roles;
        string[] ids = { "role.live_influencer", "role.wizard_wifi", "role.duck_detective", "role.updating_robot" };
        for (int row = 0; row < ids.Length; row++)
            for (int i = 0; i < 5; i++)
            {
                var avatar = street.CreateAvatar($"Motion{row}_{i}", World.PlayerColors.Of(row), 1f);
                avatar.Position = new Vector3(-2.2f + i * 1.5f + row * 0.1f, 0, 8.5f - row * 1.7f);
                avatar.SetRole(System.Linq.Enumerable.First(roles, r => r.Id == ids[row]));
                avatar.Mood = i switch { 3 => Avatars.Mood.Cheer, 4 => Avatars.Mood.Sad, _ => Avatars.Mood.None };
                if (i == 1) _walkers.Add(avatar);
                if (i == 2) _talkers.Add(avatar);
            }
        street.Camera.LookAtFromPosition(new Vector3(1f, 5.2f, 14.5f), new Vector3(0.9f, 0.6f, 6.4f));
    }

    public override void _Process(double delta)
    {
        _frame++;
        // Kleine Schritte hin und her reichen, damit die Figuren auf der Stelle gehen.
        foreach (var walker in _walkers) walker.Position += new Vector3(0, 0, (_frame % 2 == 0 ? 1 : -1) * 1.4f * (float)delta);
        foreach (var talker in _talkers) talker.SetVoiceLevel(0.5f + 0.4f * Mathf.Sin(_frame * 0.9f));
        if (_frame == 5 && _doorOpen) Boot.Game.Current?.Street.Door.SetOpen(true);
        if (_frame == Frames - 4 && _club is not null) Boot.Game.Current?.Street.ApplyClub(_club, null);
        if (_frame < Frames) return;
        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_path);
        GD.Print(error == Error.Ok ? $"SCREENSHOT OK ({_path}, {image.GetWidth()}x{image.GetHeight()})" : $"SCREENSHOT FEHLER ({error})");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
