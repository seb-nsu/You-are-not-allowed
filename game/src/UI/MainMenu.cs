using System;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Settings;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Hauptmenü über der laufenden Clubstraße: Spieltitel als Stempel, darunter die Wege ins Spiel. Erscheint beim Start
/// ohne Schalter und nach „Zum Hauptmenü“. Knöpfe tragen in den Metadaten <c>action</c> einen Namen.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    public enum Choice { Bots, Host, Browse, Editor }

    private readonly Action<Choice, int> _choose;
    private int _players = 5;
    private Label _count = null!;

    public MainMenu(Action<Choice, int> choose) => _choose = choose;

    public MainMenu() : this((_, _) => { }) { }

    public override void _Ready() => Build();

    private void Build()
    {
        Ui.Clear(this);
        var root = new Control { Theme = Ui.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        // Links abdunkeln, rechts bleibt die Straße frei.
        var shade = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Width = 256, Height = 4, FillTo = new Vector2(1, 0),
                Gradient = new Gradient { Offsets = new[] { 0f, 0.55f, 1f }, Colors = new[] { new Color(Ui.Night, 0.96f), new Color(Ui.Night, 0.8f), new Color(Ui.Night, 0f) } },
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = CanvasItem.TextureFilterEnum.Linear, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        root.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        shade.OffsetRight = 760;

        var column = Ui.Column(10);
        root.AddChild(column);
        column.Position = new Vector2(64, 40);
        column.CustomMinimumSize = new Vector2(400, 0);
        column.AddChild(Logo());
        var claim = Ui.Text(Tr("MENU_CLAIM"), 20, Ui.Paper, Ui.Bold);
        column.AddChild(claim);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });

        var bots = Entry("menu_bots", "MENU_PLAY_BOTS", "bot", Choice.Bots, Ui.Look.Primary, 24);
        bots.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.AddChild(bots);
        column.AddChild(PlayerCount());
        column.AddChild(Entry("menu_host", "MENU_HOST", "player", Choice.Host));
        column.AddChild(Entry("menu_browse", "MENU_BROWSE", "kind_club", Choice.Browse));
        column.AddChild(Entry("menu_editor", "MENU_EDITOR", "kind_role", Choice.Editor));

        var small = Ui.Row(8,
            Ui.Button("menu_language", Tr("MENU_LANGUAGE"), () => { DisplaySettings.SetLanguage(DisplaySettings.German ? "en" : "de"); Callable.From(Build).CallDeferred(); }, Ui.Look.Quiet),
            Ui.Button("menu_fullscreen", Tr("MENU_FULLSCREEN"), () => DisplaySettings.SetFullscreen(!DisplaySettings.Fullscreen), Ui.Look.Quiet),
            GraphicsButton("menu_graphics", Ui.Look.Quiet),
            Ui.Button("menu_quit", Tr("MENU_QUIT"), () => GetTree().Quit(), Ui.Look.Quiet));
        column.AddChild(small);
        bots.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Schaltet zwischen voller und sparsamer Grafik um und zeigt die gewählte Stufe.</summary>
    internal static Button GraphicsButton(string action, Ui.Look look = Ui.Look.Normal)
    {
        static string Label() => TranslationServer.Translate(DisplaySettings.LowGraphics ? "MENU_GRAPHICS_LOW" : "MENU_GRAPHICS_FULL");
        Button button = null!;
        button = Ui.Button(action, Label(), () =>
        {
            DisplaySettings.SetLowGraphics(!DisplaySettings.LowGraphics);
            button.Text = Label();
        }, look);
        return button;
    }

    /// <summary>Titel als schräger Stempel, wie das Urteil im Spiel. Das letzte Wort steht im Stempelrahmen.</summary>
    private Control Logo()
    {
        string title = Tr("GAME_TITLE").ToUpper();
        int cut = title.LastIndexOf(' ', title.LastIndexOf(' ') - 1);
        var top = Ui.Heading(title[..cut], 68, wrap: false);
        var frame = Ui.Box(Colors.Transparent, 6, 0, Ui.Pink, 7);
        frame.DrawCenter = false;
        frame.ContentMarginLeft = frame.ContentMarginRight = 16;
        var stamp = Ui.Panel(frame, Ui.Heading(title[(cut + 1)..], 68, Ui.Pink, wrap: false));
        var logo = new Control { CustomMinimumSize = new Vector2(420, 212) };
        logo.AddChild(top);
        logo.AddChild(stamp);
        top.Position = new Vector2(0, 0);
        stamp.Position = new Vector2(-4, 98);
        stamp.RotationDegrees = -3;
        return logo;
    }

    private Button Entry(string action, string key, string icon, Choice choice, Ui.Look look = Ui.Look.Normal, int size = 19)
    {
        var button = Ui.Button(action, Tr(key), () => _choose(choice, _players), look, icon, size);
        button.Alignment = HorizontalAlignment.Left;
        return button;
    }

    private HBoxContainer PlayerCount()
    {
        _count = Ui.Text("", 17, Ui.Paper, Ui.Bold, wrap: false);
        _count.HorizontalAlignment = HorizontalAlignment.Center;
        _count.CustomMinimumSize = new Vector2(110, 0);
        void Change(int by)
        {
            _players = Mathf.Clamp(_players + by, NightPlan.MinPlayers, NightPlan.MaxPlayers);
            _count.Text = string.Format(Tr("MENU_PLAYERS"), _players);
        }
        Change(0);
        return Ui.Row(8, Ui.Button("menu_fewer", "–", () => Change(-1), Ui.Look.Quiet), _count, Ui.Button("menu_more", "+", () => Change(1), Ui.Look.Quiet));
    }
}

/// <summary>Pause mit Esc: Die Partie läuft im Netz weiter, deshalb nur Weiterspielen, Vollbild, Grafikstufe, Hauptmenü und Beenden.</summary>
public partial class PauseMenu : CanvasLayer
{
    private readonly Action _toMenu;

    public PauseMenu(Action toMenu)
    {
        _toMenu = toMenu;
        Layer = 10;
        Visible = false;
    }

    public PauseMenu() : this(() => { }) { }

    public override void _Ready()
    {
        var shade = new ColorRect { Color = new Color(Ui.Night, 0.7f), Theme = Ui.Theme };
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        shade.AddChild(center);
        var column = Ui.Column(10, Ui.Heading(Tr("MENU_PAUSE"), 32, wrap: false), Ui.Text(Tr("MENU_PAUSE_NOTE"), 16, Ui.Muted),
            Ui.Button("pause_resume", Tr("MENU_RESUME"), () => Visible = false, Ui.Look.Primary, size: 20),
            Ui.Button("pause_fullscreen", Tr("MENU_FULLSCREEN"), () => DisplaySettings.SetFullscreen(!DisplaySettings.Fullscreen)),
            MainMenu.GraphicsButton("pause_graphics"),
            Ui.Button("pause_menu", Tr("MENU_BACK"), _toMenu),
            Ui.Button("pause_quit", Tr("MENU_QUIT"), () => GetTree().Quit(), Ui.Look.Quiet));
        column.CustomMinimumSize = new Vector2(320, 0);
        center.AddChild(Ui.Panel(Ui.PanelBox(Ui.Pink, 24), column));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        Visible = !Visible;
        GetViewport().SetInputAsHandled();
    }
}
