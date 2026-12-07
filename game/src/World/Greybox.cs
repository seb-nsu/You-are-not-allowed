using Godot;

namespace KommstHierNichtRein.World;

/// <summary>Materialien für die Greybox: PS1-Shader mit einer Farbe (später Texturen aus der Art-Bible).</summary>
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

    public static StandardMaterial3D Neon(Color color) => new()
    {
        AlbedoColor = color,
        EmissionEnabled = true,
        Emission = color,
        EmissionEnergyMultiplier = 3f,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };
}
