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

    [TestCase]
    public void Grafikstufe_SchaltetLaternenschattenUndZurueck()
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var street = AutoFree(new World.ClubStreet())!;
        tree.Root.AddChild(street);
        var lamp = street.GetNode<DirectionalLight3D>("StreetLamp");
        var door = street.GetNode<SpotLight3D>("DoorSpot");
        try
        {
            AssertBool(Settings.DisplaySettings.LowGraphics).IsFalse();
            AssertBool(lamp.ShadowEnabled).IsTrue();
            Settings.DisplaySettings.UseLowGraphics(true);
            AssertBool(lamp.ShadowEnabled).IsFalse();
            AssertBool(door.ShadowEnabled).IsTrue();
        }
        finally { Settings.DisplaySettings.UseLowGraphics(false); }
        AssertBool(lamp.ShadowEnabled).IsTrue();
    }
}
