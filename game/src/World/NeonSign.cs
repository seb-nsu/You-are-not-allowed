using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.World;

/// <summary>
/// Neonschild über der Clubtür (Art-Bible 7): dunkle Trägerplatte, Schrift als leuchtende Röhre, Röhrenrahmen und
/// ein Symbol aus geraden Röhrenstücken in der Nebenfarbe, dazu ein Licht, das die Wand in der Clubfarbe färbt.
/// <see cref="Apply"/> baut das Schild für einen Club neu; <see cref="ClubLook.Flicker"/> lässt es flackern.
/// </summary>
public partial class NeonSign : Node3D
{
    private const float Tube = 0.05f;
    private const float IconSize = 0.7f;
    private const float Padding = 0.25f;
    private const float Glow = 2.2f;

    private readonly RandomNumberGenerator _rng = new();
    private readonly List<GeometryInstance3D> _glowing = new();
    private Node3D _parts = null!;
    private float _flicker;
    private double _nextFlicker;
    private bool _off;

    public Label3D Text { get; private set; } = null!;
    public OmniLight3D Light { get; private set; } = null!;

    /// <summary>Breite des Schilds nach dem letzten <see cref="Apply"/>, in Metern.</summary>
    public float Width { get; private set; }

    public override void _Ready()
    {
        _parts = new Node3D { Name = "Parts" };
        AddChild(_parts);
        Text = new Label3D
        {
            Name = "Text", Font = UI.Ui.Title, FontSize = 104, OutlineSize = 18, Shaded = false, Position = new Vector3(0, 0, 0.09f),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        AddChild(Text);
        Light = new OmniLight3D { Name = "SignLight", Position = new Vector3(0, -0.2f, 0.9f), OmniRange = 4.5f, LightEnergy = 2.5f };
        AddChild(Light);
    }

    public void Apply(ClubLook look, string text)
    {
        var primary = ClubStreet.Hex(look.Primary);
        var secondary = ClubStreet.Hex(look.Secondary);
        foreach (var child in _parts.GetChildren()) child.QueueFree();
        _glowing.Clear();

        Text.Text = text;
        Text.Modulate = new Color(primary.R * Glow, primary.G * Glow, primary.B * Glow);
        Text.OutlineModulate = primary.Darkened(0.85f);
        var font = Text.Font ?? ThemeDB.FallbackFont;
        float textWidth = font.GetStringSize(text, HorizontalAlignment.Left, -1, Text.FontSize).X * Text.PixelSize;
        bool icon = look.Icon.Count > 0;
        float iconWidth = icon ? IconSize + Padding : 0;
        Width = textWidth + iconWidth + 2 * Padding;
        float height = IconSize + 2 * Padding * 0.6f;
        float left = -Width / 2;

        // Trägerplatte, Rahmen, Symbol
        _parts.AddChild(new CsgBox3D
        {
            Name = "Board", Size = new Vector3(Width, height, 0.08f), Position = new Vector3(0, 0, 0.02f),
            Material = Greybox.Material(new Color(0.07f, 0.07f, 0.09f)),
        });
        var frame = Greybox.Neon(secondary);
        float hw = Width / 2 - Tube, hh = height / 2 - Tube;
        AddTube(new Vector2(-hw, -hh), new Vector2(hw, -hh), frame);
        AddTube(new Vector2(hw, -hh), new Vector2(hw, hh), frame);
        AddTube(new Vector2(hw, hh), new Vector2(-hw, hh), frame);
        AddTube(new Vector2(-hw, hh), new Vector2(-hw, -hh), frame);
        if (icon)
        {
            var origin = new Vector2(left + Padding, -IconSize / 2);
            float scale = IconSize / ClubLooks.IconGrid;
            foreach (var stroke in look.Icon)
                for (int i = 1; i < stroke.Count; i++)
                    AddTube(origin + new Vector2(stroke[i - 1].X, stroke[i - 1].Y) * scale, origin + new Vector2(stroke[i].X, stroke[i].Y) * scale, frame);
        }
        Text.Position = new Vector3(left + Padding + iconWidth, 0, 0.09f);

        Light.LightColor = primary;
        _flicker = look.Flicker;
        _nextFlicker = 0;
        SetLit(true);
    }

    /// <summary>Röhrenstück von <paramref name="a"/> nach <paramref name="b"/> auf der Schildfläche.</summary>
    private void AddTube(Vector2 a, Vector2 b, Material material)
    {
        var d = b - a;
        var tube = new CsgBox3D
        {
            Size = new Vector3(d.Length() + Tube, Tube, Tube),
            Position = new Vector3((a.X + b.X) / 2, (a.Y + b.Y) / 2, 0.1f),
            Rotation = new Vector3(0, 0, Mathf.Atan2(d.Y, d.X)),
            Material = material,
        };
        _parts.AddChild(tube);
        _glowing.Add(tube);
    }

    /// <summary>Flackern: in zufälligen Abständen kurz aus. Bei <c>Flicker</c> = 0 bleibt das Schild ruhig.</summary>
    public override void _Process(double delta)
    {
        if (_flicker <= 0) return;
        _nextFlicker -= delta;
        if (_nextFlicker > 0) return;
        if (_off)
        {
            SetLit(true);
            _nextFlicker = _rng.RandfRange(0.3f, 4f) * (1.2f - _flicker);
        }
        else
        {
            SetLit(false);
            _nextFlicker = _rng.RandfRange(0.04f, 0.15f);
        }
    }

    private void SetLit(bool lit)
    {
        _off = !lit;
        Text.Visible = lit;
        Light.Visible = lit;
        foreach (var g in _glowing) g.Visible = lit;
    }
}
