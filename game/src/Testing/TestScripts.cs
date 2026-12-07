using System.Linq;
using Godot;
using KommstHierNichtRein.Boot;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Wählt das Testskript nach der Kommandozeile (Muster aus Two behind the wheel). Höchstens eins läuft pro Start.
/// Nur im Build mit <c>TESTSKRIPTE</c> (Standard an, siehe <c>KommstHierNichtRein.csproj</c>).
/// <list type="bullet">
/// <item><c>--smoke-test</c>: Kern, Shader und Texte laden, einige Bilder laufen lassen (CI und Export-Test)</item>
/// </list>
/// Neue Tests: Klasse hier anlegen, unten eintragen und in <c>tools/spieltests.sh</c> und <c>.ps1</c> ergänzen.
/// </summary>
public static class TestScripts
{
    public static void Start(Game game, string[] args)
    {
        if (args.Contains("--smoke-test")) game.AddChild(new SmokeTest { Name = "SmokeTest" });
    }
}
