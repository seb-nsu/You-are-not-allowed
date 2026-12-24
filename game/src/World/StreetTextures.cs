using System;
using System.Collections.Generic;
using Godot;

namespace KommstHierNichtRein.World;

/// <summary>
/// Texturen der Clubstraße, beim Start aus Palettenfarben gerechnet (64 × 64, „Nearest“, Art-Bible 5): Backstein,
/// Gehwegplatten, Asphalt, Rollladen und Plakate. Dazu die additiven Materialien für Lichtkegel und Nachglanz.
/// Fester Seed, damit die Straße auf jedem Rechner gleich aussieht.
/// </summary>
public static class StreetTextures
{
    private const int Size = 64;
    private static readonly Dictionary<string, Texture2D> Cache = new();

    public static Texture2D Brick => Get("brick", () => Paint((x, y, rng) =>
    {
        int row = y / 8, shift = row % 2 * 8;
        bool joint = y % 8 == 7 || (x + shift) % 16 == 15;
        if (joint) return C("1c1b24");
        int brick = (row * 7 + (x + shift) / 16 * 13) % 11;
        var c = C(brick switch { 0 => "4a4858", 3 => "3a3444", _ => "443c4c" });
        return y % 8 == 0 ? c.Lightened(0.08f) : rng.NextDouble() < 0.06 ? c.Darkened(0.2f) : c;
    }));

    public static Texture2D Paving => Get("paving", () => Paint((x, y, rng) =>
    {
        if (x % 32 == 31 || y % 32 == 31) return C("2e2c3a");
        var c = ((x / 32 + y / 32) % 2 == 0 ? C("5c5a6a") : C("545262"));
        double r = rng.NextDouble();
        return r < 0.04 ? c.Darkened(0.18f) : r > 0.97 ? c.Lightened(0.1f) : c;
    }));

    public static Texture2D Asphalt => Get("asphalt", () => Paint((_, _, rng) =>
    {
        double r = rng.NextDouble();
        return r < 0.12 ? C("1c1b24") : r > 0.93 ? C("4a4858") : C("2a2834");
    }));

    public static Texture2D Shutter => Get("shutter", () => Paint((x, y, rng) =>
    {
        if (x < 2 || x > 61) return C("1c1b24");
        var c = (y % 8) switch { 0 => C("7a7888"), 6 => C("3a3846"), 7 => C("1c1b24"), _ => C("5a5868") };
        return rng.NextDouble() < 0.03 ? c.Darkened(0.2f) : c;
    }));

    /// <summary>Clubplakat ohne Text: Streifen, Kreis oder Blitz in Kostümfarben, damit keine fremde Marke anklingt.</summary>
    public static Texture2D Poster(int kind) => Get("poster" + kind, () => Paint((x, y, _) =>
    {
        if (x < 3 || x > 60 || y < 3 || y > 60) return C("e2e0e6");
        if (y > 46) return y is 50 or 51 && x is > 10 and < 54 || y is 55 or 56 && x is > 10 and < 40 ? C("e2e0e6") : C("1c1b24");
        int dx = x - 32, dy = y - 25;
        return kind switch
        {
            0 => dx * dx + dy * dy < 200 ? C("f4d21c") : (x + y) % 12 < 6 ? C("8a1428") : C("c8203a"),
            1 => Math.Abs(dx + (y < 25 ? (25 - y) / 2 - 4 : (25 - y) / 2 + 4)) < 6 ? C("f6f2ea") : C("7a4ab0"),
            _ => (int)Math.Sqrt(dx * dx + dy * dy) % 10 < 5 ? C("2f6fd0") : C("f0a0b8"),
        };
    }));

    /// <summary>PS1-Material mit Textur und Kachelung, ohne affine Verzerrung (große Flächen).</summary>
    public static ShaderMaterial Material(Texture2D texture, Vector2 tiles)
    {
        var m = (ShaderMaterial)Greybox.Material(Colors.White);
        m.SetShaderParameter("albedo_texture", texture);
        m.SetShaderParameter("uv_scale", tiles);
        m.SetShaderParameter("affine", false);
        return m;
    }

    public static StandardMaterial3D GlowMaterial(float strength) => Additive(new GradientTexture2D
    {
        Width = Size, Height = Size, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        Gradient = Fade(),
    }, strength);

    /// <summary>Lichtkegel: oben hell, nach unten auslaufend.</summary>
    public static StandardMaterial3D BeamMaterial()
    {
        var m = Additive(new GradientTexture2D
        {
            Width = 4, Height = Size, FillFrom = Vector2.Zero, FillTo = new Vector2(0, 0.5f), Gradient = Fade(),
        }, 0.06f);
        m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        return m;
    }

    /// <summary>Färbt Lichtfleck oder Kegel um; die Stärke steckt im Alpha.</summary>
    public static void Tint(MeshInstance3D node, Color color)
    {
        if (node.Mesh.SurfaceGetMaterial(0) is StandardMaterial3D m) m.AlbedoColor = new Color(color, m.AlbedoColor.A);
    }

    private static StandardMaterial3D Additive(Texture2D texture, float strength) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoTexture = texture, AlbedoColor = new Color(1, 1, 1, strength), DisableFog = true,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
    };

    private static Gradient Fade() => new() { Offsets = new[] { 0f, 1f }, Colors = new[] { Colors.White, new Color(1, 1, 1, 0) } };

    private static Color C(string hex) => Color.FromHtml(hex);

    private static Texture2D Get(string key, Func<Texture2D> make) =>
        Cache.TryGetValue(key, out var t) && GodotObject.IsInstanceValid(t) ? t : Cache[key] = make();

    private static ImageTexture Paint(Func<int, int, Random, Color> pixel)
    {
        var rng = new Random(7);
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgb8);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) image.SetPixel(x, y, pixel(x, y, rng));
        return ImageTexture.CreateFromImage(image);
    }
}
