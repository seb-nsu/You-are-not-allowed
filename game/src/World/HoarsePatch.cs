using Godot;

namespace KommstHierNichtRein.World;

/// <summary>
/// „Heiser“-Pflaster (Konzept 9): zwei gekreuzte Pflasterstreifen vor dem Mund, solange der Schreischutz den Spieler
/// drosselt. Sitzt als eigenes Kind am Avatar, damit Hüte und Brillen davon unberührt bleiben.
/// </summary>
public partial class HoarsePatch : Node3D
{
    public const string NodeName = "HoarsePatch";

    public static void Show(Node3D avatar, bool hoarse)
    {
        var patch = avatar.GetNodeOrNull<HoarsePatch>(NodeName);
        if (patch is null)
        {
            if (!hoarse) return;
            patch = new HoarsePatch { Name = NodeName, Position = new Vector3(0, 1.45f, 0.31f) };
            avatar.AddChild(patch);
        }
        patch.Visible = hoarse;
    }

    public override void _Ready()
    {
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.78f, 0.62f), Roughness = 1f };
        foreach (float angle in new[] { 25f, -25f })
        {
            AddChild(new MeshInstance3D
            {
                Name = angle > 0 ? "Strip1" : "Strip2",
                Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.06f, 0.015f), Material = material },
                RotationDegrees = new Vector3(0, 0, angle),
            });
        }
    }
}
