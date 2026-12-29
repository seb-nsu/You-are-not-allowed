using System.Linq;
using Godot;
using KommstHierNichtRein.Boot;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Wählt das Testskript nach der Kommandozeile (Muster aus Two behind the wheel). Höchstens eins läuft pro Start.
/// Nur im Build mit <c>TESTSKRIPTE</c> (Standard an, siehe <c>KommstHierNichtRein.csproj</c>).
/// <list type="bullet">
/// <item><c>--smoke-test</c>: Kern, Shader und Texte laden, einige Bilder laufen lassen (CI und Export-Test)</item>
/// <item><c>--screenshot=pfad.png [--door-open] [--club=club.id]</c>: Bild der Clubstraße speichern (braucht Renderer)</item>
/// <item><c>--portraits=ordner</c>: Rollenporträts für die gedruckten Karten (<c>tools/portraits.sh</c>)</item>
/// <item><c>--ui-test [--shots=ordner]</c>: ganze Partie gegen Bots nur über die Knöpfe der Oberfläche</item>
/// <item><c>--net-test[=N]</c>: Host und N−1 Bot-Clients über ENet spielen eine ganze Partie (Standard 3)</item>
/// <item><c>--test-lobby[=N]</c>: Chaos-Bot-Test, Host und N−1 Clients über ENet, mindestens 10 Runden mit Revanche (Standard 6); <c>--delay=ms --jitter=ms</c> für eine schlechte Leitung</item>
/// <item><c>--steam-test</c>: Steam starten, Lobby anlegen und verlassen (braucht den Steam-Client)</item>
/// <item><c>--spieltest=leistung --fall=plaedoyer|urteil|ehrung</c>: Leistungsmessung (<see cref="SceneMeasurement"/>, <c>tools/leistung.py</c>)</item>
/// <item><c>--spieltest=bild --fall=… --bild=pfad.png</c>: Bild derselben Szenen (<see cref="SceneShot"/>)</item>
/// <item><c>--spieltest=bewegung</c>: sucht Rutschen, Starre, Schweben und Zittern der Figuren (<see cref="MotionTest"/>)</item>
/// </list>
/// Neue Tests: Klasse hier anlegen, unten eintragen und in <c>tools/spieltests.sh</c> und <c>.ps1</c> ergänzen.
/// </summary>
public static class TestScripts
{
    public static void Start(Game game, string[] args)
    {
        Spieltest.Register("leistung", () => new SceneMeasurement());
        Spieltest.Register("bild", () => new SceneShot());
        Spieltest.Register("bewegung", () => new MotionTest());
        if (Spieltest.Start(game)) return;
        if (args.Contains("--smoke-test")) game.AddChild(new SmokeTest { Name = "SmokeTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--screenshot=")) is { } shot)
            game.AddChild(new ScreenshotTest(shot["--screenshot=".Length..], args.Contains("--door-open"),
                args.FirstOrDefault(a => a.StartsWith("--club="))?["--club=".Length..],
                args.FirstOrDefault(a => a.StartsWith("--view="))?["--view=".Length..]) { Name = "ScreenshotTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--portraits=")) is { } portraits)
            game.AddChild(new PortraitExport(portraits["--portraits=".Length..],
                args.FirstOrDefault(a => a.StartsWith("--portrait-limit=")) is { } limit && int.TryParse(limit["--portrait-limit=".Length..], out var l) ? l : 0) { Name = "PortraitExport" });
        else if (args.Contains("--ui-test"))
            game.AddChild(new UiTest(args.FirstOrDefault(a => a.StartsWith("--shots="))?["--shots=".Length..]) { Name = "UiTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--net-test")) is { } net)
            game.AddChild(new NetTest(net.Contains('=') && int.TryParse(net[(net.IndexOf('=') + 1)..], out var n) ? n : 3) { Name = "NetTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--test-lobby")) is { } chaos)
            game.AddChild(new ChaosTest(chaos.Contains('=') && int.TryParse(chaos[(chaos.IndexOf('=') + 1)..], out var c) ? c : 6,
                Number(args, "--delay="), Number(args, "--jitter=")) { Name = "ChaosTest" });
        else if (args.Contains("--steam-test")) game.AddChild(new SteamTest { Name = "SteamTest" });
    }

    private static double Number(string[] args, string name) =>
        double.TryParse(args.FirstOrDefault(a => a.StartsWith(name))?[name.Length..], System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
}
