using Godot;

namespace KommstHierNichtRein.Boot;

/// <summary>
/// Hauptszene (<c>scenes/Game.tscn</c>), bleibt über die ganze Sitzung bestehen. Später hängt sie Lobby und Partie
/// darunter (Aufbau wie Two behind the wheel). Mit <c>--smoke-test</c> läuft der Smoke-Test aus <c>src/Testing/</c>.
/// </summary>
public partial class Game : Node
{
    public static Game? Current { get; private set; }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        Diagnostics.NetLog.SaveLast();
        GetTree().Root.SizeChanged -= Fit3D;
        Settings.DisplaySettings.GraphicsChanged -= Fit3D;
        if (Current == this) Current = null;
    }

    /// <summary>Die Clubstraße (Greybox, Umsetzungsplan 1.5).</summary>
    public World.ClubStreet Street { get; private set; } = null!;

    /// <summary>Laufende Partie: gegen Bots oder über Steam (<see cref="Net.SteamMatchSetup"/>).</summary>
    public Match.LocalMatch? LocalMatch { get; private set; }
    public UI.MatchHud? Hud { get; private set; }
    /// <summary>Aufnahme-Hilfen (2.2), nur mit <c>--aufnahme</c> oder <c>--hochformat</c>.</summary>
    public Clips.RecordingAids? Recording { get; private set; }
    /// <summary>Steam-Partie mit Lobby und Stimme, falls mit Steam-Schalter gestartet.</summary>
    public Net.SteamMatchSetup? Steam { get; private set; }
    /// <summary>Stimmen der Mitspieler (Lip-Sync-Pegel für die Straße), nur über Steam.</summary>
    public Voice.VoiceChat? Voice => Steam?.Voice;

    /// <summary>Zurück ins Hauptmenü: Szene neu laden, die Startschalter gelten danach nicht mehr.</summary>
    public void ToMenu()
    {
        _menuNext = true;
        GetTree().ReloadCurrentScene();
    }

    private static bool _menuNext;

    /// <summary>Hauptmenü nur ohne Schalter (außer <c>--lang</c>), damit Tests, Aufnahmen und Steam-Einladungen direkt starten.</summary>
    private static bool WantsMenu(string[] args) =>
        _menuNext || System.Array.IndexOf(args, "--menu") >= 0
        || Net.SteamService.LobbyFromCommandLine() is null && System.Array.TrueForAll(args, a => a.StartsWith("--lang=") || a.StartsWith("--grafik="));

    private void ShowMenu()
    {
        UI.MainMenu menu = null!;
        menu = new UI.MainMenu((choice, players) =>
        {
            menu.QueueFree();
            switch (choice)
            {
                case UI.MainMenu.Choice.Host: StartSteam(new[] { "--steam-host" }); break;
                case UI.MainMenu.Choice.Browse: StartSteam(new[] { "--steam-browse" }); break;
                case UI.MainMenu.Choice.Editor: OpenEditor(); break;
                default: StartLocalMatch(new[] { $"--players={players}" }); break;
            }
        }) { Name = "MainMenu" };
        AddChild(menu);
    }

    private void OpenEditor() => AddChild(new UI.DeckEditor(Cards.CardData.Load().Tags.RoleTags) { Name = "DeckEditor" });

    /// <summary>
    /// Die Oberfläche zeichnet in Fensterauflösung, die 3D-Szene mit höchstens 1080 Zeilen: So bleiben Texte auf
    /// großen Monitoren scharf und die Straße behält ihren groben Look. Die sparsame Grafik nimmt höchstens 720 Zeilen.
    /// </summary>
    private void Fit3D()
    {
        var root = GetTree().Root;
        root.Scaling3DScale = Mathf.Clamp((Settings.DisplaySettings.LowGraphics ? 720f : 1080f) / Mathf.Max(1, root.Size.Y), 0.25f, 1f);
    }

    private static int Arg(string[] args, string name, int fallback)
    {
        var a = System.Array.Find(args, x => x.StartsWith(name + "="));
        return a is not null && int.TryParse(a[(name.Length + 1)..], out var n) ? n : fallback;
    }

    private static int RandomSeed => (int)(Time.GetUnixTimeFromSystem() % 100000);

    /// <summary>Startet eine Partie gegen Bots: <c>--players=N</c> (3 bis 8, Standard 5), <c>--seed=N</c>.</summary>
    private void StartLocalMatch(string[] args) =>
        AttachMatch(new Match.LocalMatch(Arg(args, "--players", 5), Arg(args, "--seed", RandomSeed)) { Name = "LocalMatch" });

    /// <summary>Hängt eine Partie ein; Straße und Oberfläche kommen, sobald sie läuft (über Steam erst nach der Lobby).</summary>
    private void AttachMatch(Match.LocalMatch match)
    {
        LocalMatch = match;
        // Karrierelevel (5.6): eigener Stempel, als Host auch Kordel und freigeschaltete Clubs
        var career = Settings.CareerStore.Profile;
        match.Stamp = career.Stamp;
        match.Rope = career.Rope;
        match.ExtraClubs = Settings.CareerStore.UnlockedClubs();
        // Workshop (5.3): aktive eigene und abonnierte Kartenpakete; wirken nur, wenn dieser Rechner Host ist
        match.Packs = Settings.WorkshopStore.ActiveJsons();
        var twitch = TwitchChannel(OS.GetCmdlineUserArgs());
        if (twitch is not null && match.IsHost)
        {
            // Streamer-Modus (5.4): Chat wählt den Publikumsliebling, gespielt wird mit dem Stream-Safe-Deck (Konzept 9).
            match.StreamerMode = true;
            match.StreamSafe = true;
        }
        AddChild(match);
        if (twitch is not null && match.IsHost)
            AddChild(new Streaming.StreamerMode(match, new Streaming.TwitchChatClient(twitch) { Name = "TwitchChat" }) { Name = "StreamerMode" });
        if (match.Started) ShowMatch(match);
        else
        {
            void OnView()
            {
                if (!match.Started || Hud is not null) return;
                ShowMatch(match);
            }
            match.ViewChanged += OnView;
        }
    }

    private void ShowMatch(Match.LocalMatch match)
    {
        AddChild(new World.StreetPresenter(Street, match) { Name = "StreetPresenter" });
        Hud = new UI.MatchHud(match) { Name = "Hud", VoiceSource = () => Voice };
        AddChild(Hud);
        AddChild(new UI.PauseMenu(ToMenu) { Name = "PauseMenu" });
        // Aufnahme-Hilfen für den Clip-Test (2.2): --aufnahme, für Shorts dazu --hochformat.
        var args = OS.GetCmdlineUserArgs();
        bool portrait = System.Array.IndexOf(args, "--hochformat") >= 0;
        if (portrait || System.Array.IndexOf(args, "--aufnahme") >= 0)
        {
            Recording = new Clips.RecordingAids(Street, match, portrait) { Name = "RecordingAids" };
            AddChild(Recording);
        }
    }

    /// <summary>Steam-Schalter auswerten; true, wenn eine Steam-Partie (oder der Echo-Test) startet.</summary>
    private bool StartSteam(string[] args)
    {
        if (System.Array.Find(args, a => a.StartsWith("--voice-echo-test")) is { } echo)
        {
            AddChild(new Voice.VoiceEchoTest(echo.EndsWith("=megafon"), echo.EndsWith("=funk"), echo.EndsWith("=zoo")) { Name = "VoiceEchoTest" });
            return true;
        }
        Net.SteamMatchSetup.Mode mode;
        ulong join = Net.SteamService.LobbyFromCommandLine() ?? 0;
        if (join != 0) mode = Net.SteamMatchSetup.Mode.Join;
        else if (System.Array.IndexOf(args, "--steam-host") >= 0) mode = Net.SteamMatchSetup.Mode.Host;
        else if (System.Array.IndexOf(args, "--steam-browse") >= 0) mode = Net.SteamMatchSetup.Mode.Browse;
        else if (System.Array.IndexOf(args, "--steam") >= 0) mode = Net.SteamMatchSetup.Mode.WaitForInvite;
        else return false;
        Steam = new Net.SteamMatchSetup(mode, join, Arg(args, "--bots", 0), Arg(args, "--seed", RandomSeed),
            System.Array.IndexOf(args, "--no-voice") < 0, AttachMatch, PublicTags(args)) { Name = "Steam" };
        AddChild(Steam);
        return true;
    }

    /// <summary><c>--twitch=KANAL</c> schaltet den Streamer-Modus ein (5.4); null ohne oder mit ungültigem Kanal.</summary>
    private static string? TwitchChannel(string[] args)
    {
        var arg = System.Array.Find(args, a => a.StartsWith("--twitch="));
        if (arg is null) return null;
        var channel = Core.Streaming.TwitchIrc.NormalizeChannel(arg["--twitch=".Length..]);
        if (channel is null) GD.PushWarning("--twitch: kein gültiger Twitch-Kanal, Streamer-Modus bleibt aus");
        return channel;
    }

    /// <summary>
    /// <c>--public</c> macht die Host-Lobby öffentlich (5.5), Sprache aus <c>--lobby-lang</c> oder dem Spiel,
    /// Alter aus <c>--lobby-age=16|safe</c> (Standard ab 16, E-16).
    /// </summary>
    private static Core.Net.LobbyTags? PublicTags(string[] args)
    {
        if (System.Array.IndexOf(args, "--public") < 0) return null;
        string lang = System.Array.Find(args, a => a.StartsWith("--lobby-lang="))?["--lobby-lang=".Length..] ?? TranslationServer.GetLocale();
        string? age = System.Array.Find(args, a => a.StartsWith("--lobby-age="))?["--lobby-age=".Length..];
        return new Core.Net.LobbyTags(Core.Net.LobbyTags.NormalizeLanguage(lang), Core.Net.LobbyTags.ParseAge(age) ?? Core.Net.LobbyAge.Ab16);
    }

    public override void _Ready()
    {
        GD.Print($"Kommst hier nicht rein startet. Godot {Engine.GetVersionInfo()["string"]}");
        Audio.Megaphone.EnsureBus();
        Street = new World.ClubStreet { Name = "ClubStreet" };
        AddChild(Street);
        var args = OS.GetCmdlineUserArgs();
        bool menu = WantsMenu(args);
        _menuNext = false;
        // Gespeicherte Wahl nur im normalen Start: Tests und Bilder sollen nicht von user://settings.cfg abhängen.
        if (menu || args.Length == 0) Settings.DisplaySettings.Apply();
        if (System.Array.Find(args, a => a.StartsWith("--lang=")) is { } lang) TranslationServer.SetLocale(lang["--lang=".Length..]);
        if (System.Array.IndexOf(args, "--grafik=sparsam") >= 0) Settings.DisplaySettings.UseLowGraphics(true);
        bool test = System.Array.Exists(args, a => a.StartsWith("--net-test") || a == "--steam-test" || a == "--no-match");
        Fit3D();
        GetTree().Root.SizeChanged += Fit3D;
        Settings.DisplaySettings.GraphicsChanged += Fit3D;
        if (menu) ShowMenu();
        else if (System.Array.IndexOf(args, "--deck-editor") >= 0) OpenEditor();
        else if (!test && !StartSteam(args)) StartLocalMatch(args);
#if TESTSKRIPTE
        Testing.TestScripts.Start(this, OS.GetCmdlineUserArgs());
#endif
    }
}
