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

    public override void _Ready()
    {
        GD.Print($"Kommst hier nicht rein startet. Godot {Engine.GetVersionInfo()["string"]}");
        Street = new World.ClubStreet { Name = "ClubStreet" };
        AddChild(Street);
#if TESTSKRIPTE
        Testing.TestScripts.Start(this, OS.GetCmdlineUserArgs());
#endif
    }
}
