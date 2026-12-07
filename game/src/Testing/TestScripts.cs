using System.Linq;
using Godot;
using KommstHierNichtRein.Boot;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Wählt das Testskript nach der Kommandozeile (Muster aus Two behind the wheel). Höchstens eins läuft pro Start.
/// Nur im Build mit <c>TESTSKRIPTE</c> (Standard an, siehe <c>KommstHierNichtRein.csproj</c>).
/// <list type="bullet">
/// <item><c>--smoke-test</c>: Kern, Shader und Texte laden, einige Bilder laufen lassen (CI und Export-Test)</item>
/// <item><c>--screenshot=pfad.png [--door-open]</c>: Bild der Clubstraße speichern (braucht Renderer)</item>
/// <item><c>--ui-test [--shots=ordner]</c>: ganze Partie gegen Bots nur über die Knöpfe der Oberfläche</item>
/// <item><c>--net-test[=N]</c>: Host und N−1 Bot-Clients über ENet spielen eine ganze Partie (Standard 3)</item>
/// <item><c>--steam-test</c>: Steam starten, Lobby anlegen und verlassen (braucht den Steam-Client)</item>
/// </list>
/// Neue Tests: Klasse hier anlegen, unten eintragen und in <c>tools/spieltests.sh</c> und <c>.ps1</c> ergänzen.
/// </summary>
public static class TestScripts
{
    public static void Start(Game game, string[] args)
    {
        if (args.Contains("--smoke-test")) game.AddChild(new SmokeTest { Name = "SmokeTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--screenshot=")) is { } shot)
            game.AddChild(new ScreenshotTest(shot["--screenshot=".Length..], args.Contains("--door-open")) { Name = "ScreenshotTest" });
        else if (args.Contains("--ui-test"))
            game.AddChild(new UiTest(args.FirstOrDefault(a => a.StartsWith("--shots="))?["--shots=".Length..]) { Name = "UiTest" });
        else if (args.FirstOrDefault(a => a.StartsWith("--net-test")) is { } net)
            game.AddChild(new NetTest(net.Contains('=') && int.TryParse(net[(net.IndexOf('=') + 1)..], out var n) ? n : 3) { Name = "NetTest" });
        else if (args.Contains("--steam-test")) game.AddChild(new SteamTest { Name = "SteamTest" });
    }
}
