using Godot;

namespace KommstHierNichtRein.World;

/// <summary>
/// Lädt ein Blockbench-Modell (.glb aus <c>res://assets/models/</c>, Ablauf in docs/WERKZEUGE.md) und ersetzt dessen
/// Materialien durch das PS1-Material aus <see cref="Greybox.Material"/>, damit Modelle und Greybox gleich aussehen.
/// Die Textur des glTF-Materials wird übernommen (der Shader filtert „Nearest“). Muster aus Two behind the wheel.
/// </summary>
public static class Ps1Model
{
    public const string Folder = "res://assets/models/";

    /// <summary>Gibt <c>null</c> zurück, wenn die Datei fehlt; dann bleibt der Greybox-Platzhalter stehen.</summary>
    public static Node3D? Load(string name)
    {
        string path = Folder + name + ".glb";
        if (!ResourceLoader.Exists(path)) return null;
        if (GD.Load<PackedScene>(path)?.Instantiate() is not Node3D root) return null;
        root.Name = name;
        Convert(root);
        return root;
    }

    /// <summary>Färbt alle Meshes unter <paramref name="node"/>, deren Name mit <paramref name="prefix"/> beginnt (Textur × Farbe).</summary>
    public static void Tint(Node node, string prefix, Color color)
    {
        if (node is MeshInstance3D mi && mi.Name.ToString().StartsWith(prefix) && mi.Mesh is not null)
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                (mi.GetSurfaceOverrideMaterial(i) as ShaderMaterial)?.SetShaderParameter("albedo", color);
        foreach (Node child in node.GetChildren()) Tint(child, prefix, color);
    }

    /// <summary>Malt das Mesh namens <paramref name="name"/> einfarbig an, ohne seine Textur (Hauttöne, Hosen).</summary>
    public static void Paint(Node node, string name, Color color)
    {
        if (node is MeshInstance3D mi && mi.Name == name && mi.Mesh is not null)
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                if (mi.GetSurfaceOverrideMaterial(i) is ShaderMaterial material)
                {
                    material.SetShaderParameter("albedo", color);
                    material.SetShaderParameter("albedo_texture", default);
                }
        foreach (Node child in node.GetChildren()) Paint(child, name, color);
    }

    private static void Convert(Node node)
    {
        if (node is MeshInstance3D mi && mi.Mesh is not null)
        {
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var src = mi.GetActiveMaterial(i) as BaseMaterial3D;
                var mat = (ShaderMaterial)Greybox.Material(src?.AlbedoColor ?? Colors.White);
                if (src?.AlbedoTexture is not null) mat.SetShaderParameter("albedo_texture", src.AlbedoTexture);
                mi.SetSurfaceOverrideMaterial(i, mat);
            }
        }
        foreach (Node child in node.GetChildren()) Convert(child);
    }
}
