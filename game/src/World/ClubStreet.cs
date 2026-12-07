using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Audio;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.World;

/// <summary>
/// Die Clubstraße als Greybox (Umsetzungsplan 1.5), komplett aus Code, bis Blockouts aus Blockbench kommen:
/// Fassade mit Stahltür, Spotlight auf die Tür, Neonschild, Türsteher davor, Schlange an der Wand entlang und der
/// gedämpfte Club-Bass. Maße in Metern; die Tür liegt bei x = 0, die Schlange läuft nach +x.
/// </summary>
public partial class ClubStreet : Node3D
{
    private const float QueueSpacing = 1.4f;
    private static readonly Color Pink = new(1f, 0.2f, 0.6f);
    private static readonly Color Cyan = new(0.1f, 0.9f, 1f);

    private readonly List<Marker3D> _queue = new();

    public Door.Door Door { get; private set; } = null!;
    public ClubBass Bass { get; private set; } = null!;
    public Label3D Sign { get; private set; } = null!;
    public Camera3D Camera { get; private set; } = null!;
    public Marker3D Spotlight { get; private set; } = null!;
    public Marker3D BouncerSpot { get; private set; } = null!;
    /// <summary>Platz in der Schlange; 0 steht im Spotlight vor der Tür.</summary>
    public IReadOnlyList<Marker3D> QueueSpots => _queue;

    public override void _Ready()
    {
        Environment();
        Street();
        Facade();

        Door = new Door.Door { Name = "Door", Position = new Vector3(-KommstHierNichtRein.Door.Door.Width / 2, 0, 0.02f) };
        AddChild(Door);
        Bass = new ClubBass { Name = "ClubBass" };
        AddChild(Bass);
        Door.Opened += Bass.SetDoorOpen;

        Spotlight = Marker("Spotlight", new Vector3(0, 0, 1.6f));
        BouncerSpot = Marker("BouncerSpot", new Vector3(-1.5f, 0, 1.0f));
        for (int i = 0; i < NightPlan.MaxPlayers - 1; i++)
        {
            var spot = Marker($"Queue{i}", i == 0 ? Spotlight.Position : new Vector3(1.4f + i * QueueSpacing, 0, 1.3f));
            _queue.Add(spot);
        }

        var light = new SpotLight3D
        {
            Name = "DoorSpot",
            Position = new Vector3(0, 3.6f, 1.8f),
            RotationDegrees = new Vector3(-80, 0, 0),
            SpotAngle = 28,
            SpotRange = 6,
            LightEnergy = 6,
            LightColor = new Color(1f, 0.92f, 0.8f),
            ShadowEnabled = true,
        };
        AddChild(light);

        Placeholders();

        Camera = new Camera3D { Name = "Camera", Fov = 55, Current = true };
        AddChild(Camera);
        Camera.LookAtFromPosition(new Vector3(4.2f, 2.3f, 7.2f), new Vector3(0.8f, 1.2f, 0.5f));
    }

    /// <summary>Gäste und Türsteher als Kapseln, bis die Avatare kommen (1.6). Der Türsteher ist doppelt so groß.</summary>
    private void Placeholders()
    {
        var bouncer = Capsule("Bouncer", new Color(0.3f, 0.3f, 0.36f), 2f);
        bouncer.Position = BouncerSpot.Position;
        _placeholders.Add("Bouncer");
        for (int i = 0; i < 4; i++)
        {
            var guest = Capsule($"Guest{i}", Color.FromHsv(i * 0.21f, 0.6f, 0.9f), 1f);
            guest.Position = _queue[i].Position;
            _placeholders.Add(guest.Name);
        }
    }

    /// <summary>Entfernt die Platzhalter, sobald eine Partie die Straße füllt.</summary>
    public void ClearPlaceholders()
    {
        foreach (var name in _placeholders) GetNodeOrNull(name)?.QueueFree();
        _placeholders.Clear();
    }

    /// <summary>Platzhalter-Avatar (Säule), Fußpunkt im Ursprung.</summary>
    public Node3D CreateAvatar(string name, Color color, float scale) => Capsule(name, color, scale);

    private readonly List<string> _placeholders = new();

    private Node3D Capsule(string name, Color color, float scale)
    {
        var body = new CsgCylinder3D
        {
            Name = name,
            Radius = 0.3f * scale,
            Height = 1.7f * scale,
            Sides = 10,
            Material = Greybox.Material(color),
        };
        var root = new Node3D { Name = name };
        body.Position = new Vector3(0, body.Height / 2, 0);
        root.AddChild(body);
        AddChild(root);
        return root;
    }

    private void Environment()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.02f, 0.02f, 0.05f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.25f, 0.22f, 0.35f),
            AmbientLightEnergy = 1.1f,
            FogEnabled = true,
            FogLightColor = new Color(0.1f, 0.05f, 0.15f),
            FogDensity = 0.015f,
            GlowEnabled = true,
        };
        AddChild(new WorldEnvironment { Name = "Environment", Environment = env });
    }

    private void Street()
    {
        Box("Sidewalk", new Vector3(24, 0.15f, 4), new Vector3(4, -0.075f, 2), new Color(0.35f, 0.34f, 0.36f));
        Box("Road", new Vector3(24, 0.1f, 8), new Vector3(4, -0.2f, 8), new Color(0.12f, 0.12f, 0.13f));
        Box("Curb", new Vector3(24, 0.2f, 0.25f), new Vector3(4, -0.05f, 4.1f), new Color(0.5f, 0.5f, 0.5f));
    }

    private void Facade()
    {
        var wall = new Color(0.2f, 0.17f, 0.2f);
        float w = KommstHierNichtRein.Door.Door.Width, h = KommstHierNichtRein.Door.Door.Height;
        Box("WallLeft", new Vector3(10, 6, 0.5f), new Vector3(-5 - w / 2, 3, -0.25f), wall);
        Box("WallRight", new Vector3(14, 6, 0.5f), new Vector3(7 + w / 2, 3, -0.25f), wall);
        Box("WallTop", new Vector3(w, 6 - h, 0.5f), new Vector3(0, h + (6 - h) / 2, -0.25f), wall);
        Box("DoorFrame", new Vector3(w + 0.3f, 0.15f, 0.6f), new Vector3(0, h + 0.075f, -0.2f), new Color(0.1f, 0.1f, 0.1f));

        // Dahinter ein Spalt Licht, wenn die Tür aufgeht
        var inside = new OmniLight3D { Name = "InsideGlow", Position = new Vector3(0, 1.5f, -1.5f), LightColor = Pink, LightEnergy = 4, OmniRange = 4 };
        AddChild(inside);

        Sign = new Label3D
        {
            Name = "Sign",
            Text = "CLUB",
            FontSize = 96,
            Modulate = Pink,
            OutlineModulate = new Color(0.3f, 0, 0.2f),
            Position = new Vector3(0, h + 0.9f, 0.05f),
            Shaded = false,
        };
        AddChild(Sign);
        var tube = new CsgBox3D { Name = "SignTube", Size = new Vector3(3.2f, 0.06f, 0.06f), Position = new Vector3(0, h + 0.35f, 0.08f), Material = Greybox.Neon(Cyan) };
        AddChild(tube);

        // VIP-Kordel entlang der Schlange
        for (int i = 0; i < 6; i++)
            Box($"Post{i}", new Vector3(0.1f, 1f, 0.1f), new Vector3(1.0f + i * 1.6f, 0.5f, 2.1f), new Color(0.8f, 0.7f, 0.2f));
        var rope = new CsgBox3D { Name = "Rope", Size = new Vector3(8f, 0.05f, 0.05f), Position = new Vector3(5f, 0.85f, 2.1f), Material = Greybox.Neon(new Color(0.8f, 0.05f, 0.1f)) };
        AddChild(rope);
    }

    private void Box(string name, Vector3 size, Vector3 position, Color color) =>
        AddChild(new CsgBox3D { Name = name, Size = size, Position = position, Material = Greybox.Material(color), UseCollision = false });

    private Marker3D Marker(string name, Vector3 position)
    {
        var m = new Marker3D { Name = name, Position = position };
        AddChild(m);
        return m;
    }
}
