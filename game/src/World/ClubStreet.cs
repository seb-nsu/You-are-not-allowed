using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Audio;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.World;

/// <summary>
/// Die Clubstraße als Greybox (Umsetzungsplan 1.5), komplett aus Code; Figuren und Stahltür kommen aus Blockbench (1.6):
/// Fassade mit Stahltür, Spotlight auf die Tür, Neonschild, Türsteher davor, Schlange an der Wand entlang und der
/// gedämpfte Club-Bass. Maße in Metern; die Tür liegt bei x = 0, die Schlange läuft nach +x.
/// Licht und Neonschild kommen aus dem Lighting-Preset des Clubs (<see cref="ApplyClub"/>, Art-Bible 6 und 7).
/// </summary>
public partial class ClubStreet : Node3D
{
    private const float QueueSpacing = 1.4f;
    private static readonly Color Admitted = Hex("3dff8a");
    private static readonly Color Rejected = Hex("c8203a");

    private readonly List<Marker3D> _queue = new();

    public Door.Door Door { get; private set; } = null!;
    public ClubBass Bass { get; private set; } = null!;
    public NeonSign Sign { get; private set; } = null!;
    /// <summary>Preset des Clubs, der gerade auf der Straße zu sehen ist.</summary>
    public ClubLook Look { get; private set; } = null!;
    public string ClubId => Look.ClubId;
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

        _doorSpot = new SpotLight3D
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
        AddChild(_doorSpot);
        _looks = Cards.CardData.LoadLooks();
        ApplyClub(ClubIds.TechnoBunker, null);

        Placeholders();

        Camera = new Camera3D { Name = "Camera", Fov = 55, Current = true };
        AddChild(Camera);
        Camera.LookAtFromPosition(new Vector3(4.2f, 2.3f, 7.2f), new Vector3(0.8f, 1.2f, 0.5f));
    }

    /// <summary>
    /// Türsteher und vier Gäste stehen schon vor der Partie da (Blockbench-Figuren aus 1.6, sonst Säulen). Die ersten
    /// drei Gäste tragen die drei Hüte. Der Türsteher ist doppelt so groß.
    /// </summary>
    private void Placeholders()
    {
        var bouncer = CreateAvatar("Bouncer", new Color(0.3f, 0.3f, 0.36f), 2f);
        bouncer.Bouncer = true;
        bouncer.Position = BouncerSpot.Position;
        _placeholders.Add("Bouncer");
        for (int i = 0; i < 4; i++)
        {
            var guest = CreateAvatar($"Guest{i}", Color.FromHsv(i * 0.21f, 0.6f, 0.9f), 1f);
            guest.Position = _queue[i].Position;
            if (i < Avatar.Hats.Length) guest.SetHat(Avatar.Hats[i]);
            _placeholders.Add(guest.Name);
        }
    }

    /// <summary>Entfernt die Platzhalter, sobald eine Partie die Straße füllt.</summary>
    public void ClearPlaceholders()
    {
        foreach (var name in _placeholders) GetNodeOrNull(name)?.QueueFree();
        _placeholders.Clear();
    }

    /// <summary>Figur (Blockbench-Modell oder Greybox-Säule), Fußpunkt im Ursprung; die Farbe färbt die Kleidung.</summary>
    public Avatar CreateAvatar(string name, Color color, float scale)
    {
        var avatar = new Avatar(color) { Name = name, Scale = Vector3.One * scale };
        AddChild(avatar);
        return avatar;
    }

    private readonly List<string> _placeholders = new();
    private IReadOnlyDictionary<string, ClubLook> _looks = new Dictionary<string, ClubLook>();
    private Godot.Environment _env = null!;
    private SpotLight3D _doorSpot = null!;
    private OmniLight3D _insideGlow = null!;
    private Tween? _verdictTween;

    /// <summary>Farbe aus der Palette, z. B. <c>"ff2e88"</c>.</summary>
    public static Color Hex(string hex) => Color.FromHtml("#" + hex);

    /// <summary>
    /// Stellt Licht und Schild auf das Preset des Clubs um (Art-Bible 6). <paramref name="name"/> ist der Clubname für
    /// den Fall, dass <c>looks.json</c> den Club nicht kennt; sonst steht die Kurzform aus dem Preset auf dem Schild.
    /// </summary>
    public void ApplyClub(string clubId, string? name)
    {
        if (Look is not null && Look.ClubId == clubId) return;
        Look = _looks.TryGetValue(clubId, out var look) ? look : ClubLooks.Fallback(clubId, new(name ?? "CLUB", name ?? "CLUB"));
        var primary = Hex(Look.Primary);
        var secondary = Hex(Look.Secondary);
        _env.AmbientLightColor = secondary.Darkened(0.55f);
        _env.AmbientLightEnergy = Look.AmbientEnergy;
        _env.FogLightColor = secondary.Darkened(0.8f);
        _env.FogDensity = Look.FogDensity;
        _doorSpot.LightColor = Hex(Look.Spot);
        _doorSpot.LightEnergy = Look.SpotEnergy;
        _insideGlow.LightColor = primary;
        bool english = TranslationServer.GetLocale().StartsWith("en");
        Sign.Apply(Look, english ? Look.Sign.En : Look.Sign.De);
        Bass.SetClub(clubId);
    }

    /// <summary>
    /// Urteils-Akzent (Art-Bible 6), für alle Clubs gleich: grüner Blitz im Türspalt, wenn jemand reinkommt; sonst
    /// glüht der Türspot kurz rot nach.
    /// </summary>
    public void Verdict(bool anyAdmitted)
    {
        _verdictTween?.Kill();
        _verdictTween = CreateTween();
        if (anyAdmitted)
        {
            _insideGlow.LightColor = Admitted;
            _insideGlow.LightEnergy = 9;
            _verdictTween.TweenProperty(_insideGlow, "light_energy", 4f, 0.8f);
            _verdictTween.TweenProperty(_insideGlow, "light_color", Hex(Look.Primary), 0.6f);
        }
        else
        {
            _doorSpot.LightColor = Rejected;
            _verdictTween.TweenProperty(_doorSpot, "light_color", Hex(Look.Spot), 1.4f).SetTrans(Tween.TransitionType.Expo);
        }
    }

    private void Environment()
    {
        _env = new Godot.Environment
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
        AddChild(new WorldEnvironment { Name = "Environment", Environment = _env });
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
        _insideGlow = new OmniLight3D { Name = "InsideGlow", Position = new Vector3(0, 1.5f, -1.5f), LightEnergy = 4, OmniRange = 4 };
        AddChild(_insideGlow);

        Sign = new NeonSign { Name = "Sign", Position = new Vector3(0.6f, h + 1.15f, 0) };
        AddChild(Sign);

        // VIP-Kordel entlang der Schlange
        for (int i = 0; i < 6; i++)
            Box($"Post{i}", new Vector3(0.1f, 1f, 0.1f), new Vector3(1.0f + i * 1.6f, 0.5f, 2.1f), new Color(0.8f, 0.7f, 0.2f));
        _rope = new CsgBox3D { Name = "Rope", Size = new Vector3(8f, 0.05f, 0.05f), Position = new Vector3(5f, 0.85f, 2.1f), Material = Greybox.Neon(new Color(0.8f, 0.05f, 0.1f)) };
        AddChild(_rope);
    }

    private CsgBox3D _rope = null!;

    /// <summary>Farbe der VIP-Kordel, die der Host über sein Karrierelevel gewählt hat (5.6).</summary>
    public Color RopeColor => ((StandardMaterial3D)_rope.Material).AlbedoColor;

    public void SetRope(Color color)
    {
        if (RopeColor.IsEqualApprox(color)) return;
        _rope.Material = Greybox.Neon(color);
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
