using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Avatars;

namespace KommstHierNichtRein.World;

/// <summary>
/// Was man durch die offene Tür sieht: Tanzfläche mit Leuchtfeldern, Discokugel, DJ-Pult und tanzende Gäste in der
/// Clubfarbe. Läuft nur, solange die Tür offen steht.
/// </summary>
public partial class DanceFloor : Node3D
{
    private const float Beat = 0.46f;
    private readonly List<StandardMaterial3D> _tiles = new();
    private readonly List<Avatar> _dancers = new();
    private readonly List<SpotLight3D> _spots = new();
    private Node3D _ball = null!;
    private Color _primary = Colors.White, _secondary = Colors.White;
    private float _time;
    private bool _open;

    public override void _Ready()
    {
        Box(new Vector3(5.2f, 3.4f, 0.1f), new Vector3(0, 1.6f, -4.6f), "2e2c3a");
        Box(new Vector3(0.1f, 3.4f, 4.2f), new Vector3(-2.6f, 1.6f, -2.6f), "2e2c3a");
        Box(new Vector3(0.1f, 3.4f, 4.2f), new Vector3(2.6f, 1.6f, -2.6f), "2e2c3a");
        Box(new Vector3(5.2f, 0.1f, 4.2f), new Vector3(0, 3.2f, -2.6f), "1c1b24");
        for (int x = 0; x < 6; x++)
            for (int z = 0; z < 4; z++)
            {
                var material = Greybox.Neon(Colors.White, 0.5f);
                _tiles.Add(material);
                AddChild(new MeshInstance3D
                {
                    Name = $"Tile{x}_{z}", Mesh = new BoxMesh { Size = new Vector3(0.82f, 0.08f, 0.98f) },
                    Position = new Vector3(-2.15f + x * 0.86f, -0.05f, -4f + z * 1.02f), MaterialOverride = material,
                });
            }
        // DJ-Pult
        Box(new Vector3(1.8f, 1.0f, 0.5f), new Vector3(0, 0.5f, -4.1f), "1c1b24");
        foreach (float x in new[] { -0.5f, 0.5f }) Box(new Vector3(0.5f, 0.06f, 0.4f), new Vector3(x, 1.03f, -4.1f), "b0b0bc");
        foreach (float x in new[] { -1.7f, 1.7f }) Box(new Vector3(0.8f, 1.9f, 0.6f), new Vector3(x, 0.95f, -4.2f), "0a0a0e");

        _ball = new Node3D { Name = "DiscoBall", Position = new Vector3(0, 2.35f, -2.2f) };
        AddChild(_ball);
        foreach (var size in new[] { new Vector3(0.44f, 0.28f, 0.28f), new Vector3(0.28f, 0.44f, 0.28f), new Vector3(0.28f, 0.28f, 0.44f), new Vector3(0.37f, 0.37f, 0.37f) })
            _ball.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = Greybox.Neon(ClubStreet.Hex("e2e0e6"), 1f) });
        Box(new Vector3(0.03f, 0.6f, 0.03f), new Vector3(0, 2.85f, -2.2f), "7a7888");

        for (int i = 0; i < 3; i++)
        {
            var spot = new SpotLight3D { Name = $"Beam{i}", Position = new Vector3(-1.4f + i * 1.4f, 3f, -3f), SpotAngle = 24, SpotRange = 6, LightEnergy = 5 };
            AddChild(spot);
            _spots.Add(spot);
        }
        var places = new[] { new Vector3(0, 0, -4.35f), new Vector3(-0.75f, 0, -3.0f), new Vector3(0.7f, 0, -2.8f), new Vector3(-1.5f, 0, -2.3f), new Vector3(1.55f, 0, -3.3f) };
        for (int i = 0; i < places.Length; i++)
        {
            var dancer = new Avatar(PlayerColors.Of(i + 3)) { Name = $"Dancer{i}", Position = places[i], Mood = Mood.Cheer };
            AddChild(dancer);
            dancer.SetRole(null, i * 3 + 2);
            if (i == 0) dancer.SetHat("headphones");
            _dancers.Add(dancer);
        }
        SetOpen(false);
        _open = false;
    }

    public void SetClub(Color primary, Color secondary)
    {
        _primary = primary;
        _secondary = secondary;
        for (int i = 0; i < _spots.Count; i++) _spots[i].LightColor = i % 2 == 0 ? primary : secondary;
        Paint(0);
    }

    /// <summary>Zeigt den Raum; beim Schließen bleibt er stehen, bis das Türblatt zu ist.</summary>
    public async void SetOpen(bool open)
    {
        _open = open;
        if (!open && IsInsideTree()) await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this) || _open != open) return;
        Visible = open;
        SetProcess(open);
        foreach (var dancer in _dancers) dancer.SetProcess(open);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _ball.RotationDegrees = new Vector3(0, _time * 60f, 0);
        for (int i = 0; i < _spots.Count; i++)
            _spots[i].RotationDegrees = new Vector3(-75 + Mathf.Sin(_time * 1.7f + i * 2) * 28, Mathf.Sin(_time * 1.3f + i) * 60, 0);
        for (int i = 0; i < _dancers.Count; i++)
            _dancers[i].RotationDegrees = new Vector3(0, Mathf.Sin(_time * Mathf.Pi / Beat / 2 + i * 1.3f) * 35, 0);
        Paint((int)(_time / Beat));
    }

    private void Paint(int beat)
    {
        for (int i = 0; i < _tiles.Count; i++)
        {
            int x = i / 4, z = i % 4;
            var color = ((x + z + beat) % 3) switch { 0 => _primary, 1 => _secondary, _ => ClubStreet.Hex("2e2c3a") };
            _tiles[i].AlbedoColor = color * 0.9f;
        }
    }

    private void Box(Vector3 size, Vector3 position, string color) =>
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = position, MaterialOverride = Greybox.Material(ClubStreet.Hex(color)) });
}
