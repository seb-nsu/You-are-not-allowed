using Godot;

namespace KommstHierNichtRein.World;

/// <summary>Materialien der Straße: PS1-Shader mit einer Farbe (Texturen in <see cref="StreetTextures"/>) und leuchtende Röhren.</summary>
public static class Greybox
{
    private static Shader? _ps1;

    public static Material Material(Color color)
    {
        _ps1 ??= GD.Load<Shader>("res://shaders/ps1_lit.gdshader");
        var m = new ShaderMaterial { Shader = _ps1 };
        m.SetShaderParameter("albedo", color);
        return m;
    }

    public static StandardMaterial3D Neon(Color color, float energy = 3f) => new()
    {
        // Unbeleuchtet zählt nur die Grundfarbe; über 1 überstrahlt sie und der Glow der Umgebung greift.
        AlbedoColor = energy <= 1f ? color : new Color(color.R * energy * 0.6f, color.G * energy * 0.6f, color.B * energy * 0.6f),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };
}
