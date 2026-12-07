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
        if (Current == this) Current = null;
    }

    /// <summary>Die Clubstraße (Greybox, Umsetzungsplan 1.5).</summary>
    public World.ClubStreet Street { get; private set; } = null!;

    /// <summary>Laufende Partie gegen Bots (bis Lobby und Steam da sind).</summary>
    public Match.LocalMatch? LocalMatch { get; private set; }
    public UI.MatchHud? Hud { get; private set; }

    /// <summary>Startet eine Partie gegen Bots: <c>--players=N</c> (3 bis 8, Standard 5), <c>--seed=N</c>.</summary>
    private void StartLocalMatch(string[] args)
    {
        int Arg(string name, int fallback)
        {
            var a = System.Array.Find(args, x => x.StartsWith(name + "="));
            return a is not null && int.TryParse(a[(name.Length + 1)..], out var n) ? n : fallback;
        }
        LocalMatch = new Match.LocalMatch(Arg("--players", 5), Arg("--seed", (int)(Time.GetUnixTimeFromSystem() % 100000))) { Name = "LocalMatch" };
        AddChild(LocalMatch);
        AddChild(new World.StreetPresenter(Street, LocalMatch) { Name = "StreetPresenter" });
        Hud = new UI.MatchHud(LocalMatch) { Name = "Hud" };
        AddChild(Hud);
    }

    public override void _Ready()
    {
        GD.Print($"Kommst hier nicht rein startet. Godot {Engine.GetVersionInfo()["string"]}");
        Audio.Megaphone.EnsureBus();
        Street = new World.ClubStreet { Name = "ClubStreet" };
        AddChild(Street);
        var args = OS.GetCmdlineUserArgs();
        if (System.Array.Find(args, a => a.StartsWith("--lang=")) is { } lang) TranslationServer.SetLocale(lang["--lang=".Length..]);
        if (!System.Array.Exists(args, a => a.StartsWith("--net-test") || a == "--no-match")) StartLocalMatch(args);
#if TESTSKRIPTE
        Testing.TestScripts.Start(this, OS.GetCmdlineUserArgs());
#endif
    }
}
