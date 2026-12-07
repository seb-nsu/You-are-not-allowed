using Godot;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Bild der Clubstraße für Sichtprüfungen: <c>--screenshot=pfad.png</c> wartet einige Bilder, öffnet bei
/// <c>--door-open</c> die Tür und speichert den Viewport. Braucht einen echten Renderer (nicht <c>--headless</c>),
/// in der Cloud z. B. <c>xvfb-run godot --path game --rendering-driver opengl3 -- --screenshot=/tmp/strasse.png</c>.
/// </summary>
public partial class ScreenshotTest : Node
{
    private const int Frames = 45;
    private readonly string _path;
    private readonly bool _doorOpen;
    private int _frame;

    public ScreenshotTest(string path, bool doorOpen)
    {
        _path = path;
        _doorOpen = doorOpen;
    }

    public ScreenshotTest() : this("user://strasse.png", false) { }

    public override void _Process(double delta)
    {
        _frame++;
        if (_frame == 5 && _doorOpen) Boot.Game.Current?.Street.Door.SetOpen(true);
        if (_frame < Frames) return;
        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_path);
        GD.Print(error == Error.Ok ? $"SCREENSHOT OK ({_path}, {image.GetWidth()}x{image.GetHeight()})" : $"SCREENSHOT FEHLER ({error})");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
