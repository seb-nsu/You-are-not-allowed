using Godot;
using GdUnit4;
using static GdUnit4.Assertions;

namespace KommstHierNichtRein.Tests;

/// <summary>Godot-Test mit echter Engine (gdUnit4Net): die Hauptszene lädt und hat das Game-Skript.</summary>
[TestSuite]
[RequireGodotRuntime]
public class GameSceneTest
{
    [TestCase]
    public void GameScene_LaedtMitSkript()
    {
        var scene = GD.Load<PackedScene>("res://scenes/Game.tscn");
        AssertThat(scene).IsNotNull();
        var node = AutoFree(scene.Instantiate())!;
        AssertThat(node).IsInstanceOf<Boot.Game>();
    }
}
