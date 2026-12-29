using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Audio;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Core.Clubs;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.World;

/// <summary>
/// Die Clubstraße (Umsetzungsplan 1.5, 3.4), komplett aus Code; Figuren und Stahltür kommen aus Blockbench (1.6):
/// Backsteinfassade mit Stahltür, Spotlight auf die Tür, Neonschild, Türsteher davor, Schlange an der Wand entlang und der
/// gedämpfte Club-Bass. Maße in Metern; die Tür liegt bei x = 0, die Schlange läuft nach +x.
/// Licht und Neonschild kommen aus dem Lighting-Preset des Clubs (<see cref="ApplyClub"/>, Art-Bible 6 und 7).
/// </summary>
public partial class ClubStreet : Node3D
{
    private const float QueueStart = 1.95f;
    private const float QueueSpacing = 1.12f;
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

    /// <summary>
    /// Sparsame Grafik: Der Schatten der Straßenlaterne zeichnet jede Figur und die Straße noch einmal und fällt weg.
    /// Der Türstrahler behält seinen Schatten, das Neon sein Leuchten.
    /// </summary>
    private void ApplyGraphics() => _streetLamp.ShadowEnabled = !Settings.DisplaySettings.LowGraphics;

    public override void _ExitTree() => Settings.DisplaySettings.GraphicsChanged -= ApplyGraphics;

    public override void _Ready()
    {
        Environment();
        ApplyGraphics();
        Settings.DisplaySettings.GraphicsChanged += ApplyGraphics;
        Street();
        Facade();

        Door = new Door.Door { Name = "Door", Position = new Vector3(-KommstHierNichtRein.Door.Door.Width / 2, 0, 0.02f) };
        AddChild(Door);
        Bass = new ClubBass { Name = "ClubBass" };
        AddChild(Bass);
        Door.Opened += Bass.SetDoorOpen;
        Door.Opened += _dance.SetOpen;

        Spotlight = Marker("Spotlight", new Vector3(0, 0, 1.6f));
        BouncerSpot = Marker("BouncerSpot", new Vector3(-1.5f, 0, 1.0f));
        for (int i = 0; i < NightPlan.MaxPlayers - 1; i++)
        {
            var spot = Marker($"Queue{i}", i == 0 ? Spotlight.Position : new Vector3(QueueStart + (i - 1) * QueueSpacing, 0, 1.25f + (i % 2) * 0.22f));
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
        _beam = new MeshInstance3D
        {
            Name = "SpotBeam", Position = new Vector3(0, 1.8f, 1.7f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 1.25f, Height = 3.6f, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false, Material = StreetTextures.BeamMaterial() },
        };
        AddChild(_beam);
        _looks = Cards.CardData.LoadLooks();
        ApplyClub(ClubIds.TechnoBunker, null);

        Placeholders();

        Camera = new Camera3D { Name = "Camera", Fov = 55, Current = true };
        AddChild(Camera);
        FrameQueue(0);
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
            var guest = CreateAvatar($"Guest{i}", PlayerColors.Of(i), 1f);
            guest.Position = _queue[i].Position;
            guest.SetRole(null, i);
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

    /// <summary>Rückt die Kamera nach Lobbygröße: Ab sechs Spielern geht sie zurück, damit die ganze Schlange ins Bild passt.</summary>
    public void FrameQueue(int players)
    {
        float wide = Mathf.Clamp((players - 5) / 3f, 0, 1);
        Camera.LookAtFromPosition(CameraFrom.Lerp(CameraFromWide, wide), CameraAt.Lerp(CameraAtWide, wide));
    }

    private static readonly Vector3 CameraFrom = new(4.4f, 2.5f, 7.6f), CameraAt = new(1.55f, 1.0f, 0.5f);
    private static readonly Vector3 CameraFromWide = new(5.6f, 3.0f, 8.9f), CameraAtWide = new(2.7f, 0.9f, 0.5f);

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
        var spot = Hex(Look.Spot);
        _streetLamp.LightColor = spot.Lerp(secondary, 0.25f);
        foreach (var strip in _strips) strip.Material = Greybox.Neon(primary);
        foreach (var window in _windows) window.Material = Greybox.Neon(secondary.Darkened(0.72f), 1f);
        foreach (var bulb in _lampBulbs) bulb.Material = Greybox.Neon(spot);
        foreach (var lamp in _lamps) lamp.LightColor = spot.Lerp(secondary, 0.35f);
        foreach (var ring in _rainRings) ((ShaderMaterial)ring.MaterialOverride).SetShaderParameter("farbe", primary);
        foreach (var glow in _reflections) StreetTextures.Tint(glow, glow.Name.ToString().StartsWith("Lamp") ? spot : primary);
        StreetTextures.Tint(_beam, spot);
        _decor.Apply(clubId);
        _dance.SetClub(primary, secondary);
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
            foreach (var confetti in _confetti) confetti.Fire();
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

    /// <summary>Plätze der Siegerehrung vor der Tür: Rang 1 in der Mitte, 2 und 3 daneben, alle anderen dahinter in einer Reihe.</summary>
    public static Vector3 PodiumSpot(int place) => place switch
    {
        0 => new Vector3(0, 0.75f, 2.1f),
        1 => new Vector3(-1.15f, 0.5f, 2.1f),
        2 => new Vector3(1.15f, 0.3f, 2.1f),
        _ => new Vector3((place % 2 == 0 ? 1 : -1) * (2.35f + (place - 3) / 2 * 0.85f), 0, 1.5f),
    };

    /// <summary>
    /// Siegerehrung am Partie-Ende: Treppchen auf dem Teppich, Tür auf, Kamera davor und Konfetti in drei Stößen.
    /// Die Kordel macht Platz.
    /// </summary>
    public async void Ceremony()
    {
        if (_podium is not null) return;
        _podium = new Node3D { Name = "Podium" };
        AddChild(_podium);
        string[] colors = { "e0b030", "b0b0bc", "a8724e" };
        for (int i = 0; i < 3; i++)
        {
            var spot = PodiumSpot(i);
            _podium.AddChild(new CsgBox3D { Name = "Step" + i, Size = new Vector3(1.1f, spot.Y, 1f), Position = new Vector3(spot.X, spot.Y / 2, spot.Z), Material = Greybox.Material(Hex(colors[i])) });
            _podium.AddChild(new CsgBox3D { Name = "Edge" + i, Size = new Vector3(1.14f, 0.05f, 1.04f), Position = new Vector3(spot.X, spot.Y - 0.03f, spot.Z), Material = Greybox.Material(Hex("f6f2ea")) });
            _podium.AddChild(new Label3D
            {
                Name = "Place" + i, Text = (i + 1).ToString(), Font = UI.Ui.Title, FontSize = 64, PixelSize = 0.0045f, OutlineSize = 0, Modulate = Hex("1c1b24"),
                Position = new Vector3(spot.X, spot.Y / 2 - 0.02f, spot.Z + 0.51f), Shaded = false,
            });
        }
        foreach (var node in GetChildren())
            if (node is CsgBox3D box && (box.Name.ToString().StartsWith("Post") && !box.Name.ToString().StartsWith("Poster") || box.Name.ToString().StartsWith("Rope"))) box.Visible = false;
        Door.SetOpen(true);
        var target = Transform3D.Identity.Translated(new Vector3(0.5f, 2.1f, 7.6f)).LookingAt(new Vector3(0, 1.45f, 1.5f), Vector3.Up);
        CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut).TweenProperty(Camera, "transform", target, 1.2f);
        for (int i = 0; i < 3; i++)
        {
            await ToSignal(GetTree().CreateTimer(1.3), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this)) return;
            foreach (var confetti in _confetti) confetti.Fire();
        }
    }

    private void Environment()
    {
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Hex("0a0a0e"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.25f, 0.22f, 0.35f),
            AmbientLightEnergy = 1.1f,
            FogEnabled = true,
            FogLightColor = new Color(0.1f, 0.05f, 0.15f),
            FogDensity = 0.015f,
            GlowEnabled = true,
            GlowIntensity = 0.7f,
            GlowBloom = 0.04f,
            GlowHdrThreshold = 1.1f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapWhite = 4f,
        };
        AddChild(new WorldEnvironment { Name = "Environment", Environment = _env });

        // Straßenlaterne von gegenüber (Art-Bible 6): schwaches Licht von vorn, damit Gesichter und Kostüme lesbar sind.
        AddChild(_streetLamp = new DirectionalLight3D
        {
            Name = "StreetLamp", RotationDegrees = new Vector3(-38, 28, 0), LightEnergy = 0.5f, ShadowEnabled = true,
        });
    }

    private void Street()
    {
        Textured("Sidewalk", new Vector3(34, 0.15f, 4), new Vector3(0, -0.075f, 2), StreetTextures.Paving, new Vector2(2, 17));
        Textured("Road", new Vector3(34, 0.1f, 8), new Vector3(0, -0.2f, 8), StreetTextures.Asphalt, new Vector2(4, 17));
        Box("Curb", new Vector3(34, 0.2f, 0.25f), new Vector3(0, -0.05f, 4.1f), Hex("7a7888"));

        // Teppich und Nachglanz des Neonschilds auf dem nassen Gehweg
        Box("Carpet", new Vector3(1.7f, 0.02f, 3.3f), new Vector3(0, 0.012f, 1.75f), Hex("8a1428"));
        Box("CarpetEdgeL", new Vector3(0.08f, 0.026f, 3.3f), new Vector3(-0.81f, 0.014f, 1.75f), Hex("e0b030"));
        Box("CarpetEdgeR", new Vector3(0.08f, 0.026f, 3.3f), new Vector3(0.81f, 0.014f, 1.75f), Hex("e0b030"));
        _reflections.Add(Glow("PuddleSign", new Vector2(5.2f, 3.2f), new Vector3(1.2f, 0.03f, 3f), 0.16f, flat: true));
        _reflections.Add(Glow("PuddleRoad", new Vector2(8f, 2.4f), new Vector3(2.4f, -0.13f, 5.4f), 0.12f, flat: true));
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--regenringe") >= 0) RainRings();
    }

    /// <summary>
    /// Versuch: Regenringe über den zwei gemalten Pfützen, nur mit <c>--regenringe</c>. Eigene additive Flächen knapp über
    /// den Leuchtflächen; die bleiben, wie sie sind.
    /// </summary>
    private void RainRings()
    {
        var shader = GD.Load<Shader>("res://shaders/regenringe.gdshader");
        foreach (var puddle in _reflections.ToArray())
        {
            var size = ((QuadMesh)puddle.Mesh).Size;
            var ring = new MeshInstance3D
            {
                Name = puddle.Name + "Rings", Position = puddle.Position + new Vector3(0, 0.004f, 0), RotationDegrees = puddle.RotationDegrees,
                Mesh = new QuadMesh { Size = size }, MaterialOverride = new ShaderMaterial { Shader = shader },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(ring);
            _rainRings.Add(ring);
        }
    }

    /// <summary>Flächen mit Regenringen; leer, solange der Schalter fehlt (Leistungsmessung schaltet sie einzeln ab).</summary>
    public IReadOnlyList<MeshInstance3D> RainRingSurfaces => _rainRings;

    private void Facade()
    {
        float w = KommstHierNichtRein.Door.Door.Width, h = KommstHierNichtRein.Door.Door.Height;
        Textured("WallLeft", new Vector3(20, 6, 0.5f), new Vector3(-10 - w / 2, 3, -0.25f), StreetTextures.Brick, new Vector2(10, 3));
        Textured("WallRight", new Vector3(14, 6, 0.5f), new Vector3(7 + w / 2, 3, -0.25f), StreetTextures.Brick, new Vector2(7, 3));
        Textured("WallTop", new Vector3(w, 6 - h, 0.5f), new Vector3(0, h + (6 - h) / 2, -0.25f), StreetTextures.Brick, new Vector2(w / 2, (6 - h) / 2));

        // Sockel, Gesims und Pfeiler gliedern die Wand
        var stone = Hex("2e2c3a");
        Box("PlinthLeft", new Vector3(20 - 0.2f, 0.7f, 0.14f), new Vector3(-10 - w / 2 - 0.1f, 0.35f, 0.05f), stone);
        Box("PlinthRight", new Vector3(14 - 0.2f, 0.7f, 0.14f), new Vector3(7 + w / 2 + 0.1f, 0.35f, 0.05f), stone);
        Box("Cornice", new Vector3(34, 0.22f, 0.4f), new Vector3(0, 4.75f, 0.1f), stone);
        Box("CorniceLip", new Vector3(34, 0.08f, 0.5f), new Vector3(0, 4.9f, 0.12f), Hex("4a4858"));
        foreach (float x in new[] { -3.4f, 3.05f, 6.6f, 10.1f })
            Box($"Pillar{x}", new Vector3(0.45f, 4.7f, 0.2f), new Vector3(x, 2.35f, 0.06f), stone);

        // Türrahmen aus Stahl, Vordach mit Leuchtband in der Clubfarbe
        var steel = Hex("4a4858");
        Box("DoorPostL", new Vector3(0.16f, h + 0.1f, 0.3f), new Vector3(-w / 2 - 0.08f, h / 2, 0.02f), steel);
        Box("DoorPostR", new Vector3(0.16f, h + 0.1f, 0.3f), new Vector3(w / 2 + 0.08f, h / 2, 0.02f), steel);
        Box("DoorFrame", new Vector3(w + 0.32f, 0.16f, 0.3f), new Vector3(0, h + 0.08f, 0.02f), steel);
        Box("Canopy", new Vector3(w + 1.1f, 0.12f, 0.95f), new Vector3(0, h + 0.3f, 0.45f), Hex("1c1b24"));
        _strips.Add(Tube("CanopyStrip", new Vector3(w + 1.1f, 0.05f, 0.05f), new Vector3(0, h + 0.3f, 0.94f)));
        _strips.Add(Tube("DoorStripL", new Vector3(0.05f, h - 0.1f, 0.05f), new Vector3(-w / 2 - 0.08f, h / 2, 0.19f)));
        _strips.Add(Tube("DoorStripR", new Vector3(0.05f, h - 0.1f, 0.05f), new Vector3(w / 2 + 0.08f, h / 2, 0.19f)));

        // Wand hinter der Schlange: Rollladen, Plakate, Rohr, Lüfter, Fenster im Obergeschoss
        Textured("Shutter", new Vector3(2.5f, 2.3f, 0.08f), new Vector3(4.85f, 1.25f, 0.04f), StreetTextures.Shutter, new Vector2(1, 1));
        Textured("PosterA", new Vector3(0.72f, 1.02f, 0.03f), new Vector3(1.55f, 1.65f, 0.03f), StreetTextures.Poster(0), Vector2.One, 2);
        Textured("PosterB", new Vector3(0.72f, 1.02f, 0.03f), new Vector3(2.35f, 1.6f, 0.03f), StreetTextures.Poster(1), Vector2.One, -3);
        Textured("PosterC", new Vector3(0.72f, 1.02f, 0.03f), new Vector3(7.55f, 1.7f, 0.03f), StreetTextures.Poster(2), Vector2.One, 3);
        Textured("PosterD", new Vector3(0.72f, 1.02f, 0.03f), new Vector3(8.4f, 1.6f, 0.03f), StreetTextures.Poster(0), Vector2.One, -2);
        Textured("PosterE", new Vector3(0.72f, 1.02f, 0.03f), new Vector3(-2.5f, 1.7f, 0.03f), StreetTextures.Poster(2), Vector2.One, -2);
        Box("Pipe", new Vector3(0.11f, 4.7f, 0.11f), new Vector3(3.5f, 2.35f, 0.18f), Hex("7a7888"));
        Box("PipeClampA", new Vector3(0.18f, 0.06f, 0.16f), new Vector3(3.5f, 1.2f, 0.17f), steel);
        Box("PipeClampB", new Vector3(0.18f, 0.06f, 0.16f), new Vector3(3.5f, 3.4f, 0.17f), steel);
        Textured("Vent", new Vector3(0.9f, 0.6f, 0.35f), new Vector3(9.4f, 3.3f, 0.15f), StreetTextures.Shutter, new Vector2(1, 0.5f));
        for (int i = 0; i < 3; i++)
        {
            float x = 4.3f + i * 3.4f;
            Box($"WindowFrame{i}", new Vector3(1.3f, 1f, 0.06f), new Vector3(x + 0.6f, 4.05f, 0.02f), Hex("1c1b24"));
            _windows.Add(Tube($"Window{i}", new Vector3(1.14f, 0.84f, 0.04f), new Vector3(x + 0.6f, 4.05f, 0.04f)));
            Box($"WindowBar{i}", new Vector3(0.06f, 0.84f, 0.06f), new Vector3(x + 0.6f, 4.05f, 0.05f), Hex("1c1b24"));
        }

        // Was links steht und an der Wand hängt, bringt jeder Club selbst mit.
        _decor = new ClubDecor { Name = "Decor" };
        AddChild(_decor);
        AddChild(new OmniLight3D { Name = "DecorLight", Position = new Vector3(-3.8f, 2.6f, 3f), OmniRange = 4.5f, LightEnergy = 1.5f, LightColor = Hex("f0c8a0") });

        // Wandlampen über der Schlange
        for (int i = 0; i < 3; i++)
        {
            float x = 2.0f + i * 2.9f;
            Box($"LampArm{i}", new Vector3(0.06f, 0.06f, 0.4f), new Vector3(x, 2.95f, 0.2f), steel);
            Box($"LampHood{i}", new Vector3(0.34f, 0.1f, 0.34f), new Vector3(x, 2.92f, 0.42f), Hex("1c1b24"));
            _lampBulbs.Add(Tube($"LampBulb{i}", new Vector3(0.2f, 0.06f, 0.2f), new Vector3(x, 2.85f, 0.42f)));
            var light = new OmniLight3D { Name = $"LampLight{i}", Position = new Vector3(x, 2.6f, 0.8f), OmniRange = 3.6f, LightEnergy = 1.6f, OmniAttenuation = 1.1f };
            AddChild(light);
            _lamps.Add(light);
            _reflections.Add(Glow($"LampPool{i}", new Vector2(2.6f, 1.8f), new Vector3(x, 0.028f, 1.2f), 0.07f, flat: true));
        }

        // Dahinter ein Spalt Licht, wenn die Tür aufgeht
        _insideGlow = new OmniLight3D { Name = "InsideGlow", Position = new Vector3(0, 1.5f, -1.5f), LightEnergy = 4, OmniRange = 4 };
        AddChild(_insideGlow);
        _dance = new DanceFloor { Name = "DanceFloor" };
        AddChild(_dance);
        foreach (float x in new[] { -1.15f, 1.15f })
        {
            var confetti = new Confetti(70) { Name = "Confetti" + (x < 0 ? "L" : "R"), Position = new Vector3(x, 0.4f, 0.9f), Direction = new Vector3(-x * 0.25f, 1, 0.15f) };
            AddChild(confetti);
            _confetti.Add(confetti);
        }

        Sign = new NeonSign { Name = "Sign", Position = new Vector3(0.6f, h + 1.15f, 0.06f) };
        AddChild(Sign);
        Barrier();
    }

    /// <summary>VIP-Kordel entlang der Schlange: Messingpfosten mit Fuß und Kugel, dazwischen durchhängende Kordel.</summary>
    private void Barrier()
    {
        const float first = 1.15f, spacing = 1.7f, z = 2.15f, top = 0.92f, sag = 0.2f;
        const int posts = 6, pieces = 7;
        var brass = Hex("e0b030");
        for (int i = 0; i < posts; i++)
        {
            float x = first + i * spacing;
            Box($"PostFoot{i}", new Vector3(0.34f, 0.05f, 0.34f), new Vector3(x, 0.025f, z), Hex("9a7a52"));
            Box($"Post{i}", new Vector3(0.07f, 0.95f, 0.07f), new Vector3(x, 0.5f, z), brass);
            Box($"PostKnob{i}", new Vector3(0.14f, 0.12f, 0.14f), new Vector3(x, 1.0f, z), Hex("f4d21c"));
            if (i == posts - 1) break;
            for (int k = 0; k < pieces; k++)
            {
                Vector3 At(int n) => new(x + spacing * n / pieces, top - sag * 4f * n / pieces * (1f - (float)n / pieces), z);
                Vector3 a = At(k), b = At(k + 1), d = b - a;
                var piece = new CsgBox3D
                {
                    Name = $"Rope{i}_{k}", Size = new Vector3(d.Length() + 0.03f, 0.075f, 0.075f), Position = (a + b) / 2,
                    Rotation = new Vector3(0, 0, Mathf.Atan2(d.Y, d.X)),
                };
                AddChild(piece);
                _rope.Add(piece);
            }
        }
        _ropeColor = Colors.Transparent;
        SetRope(Hex("8a1428"));
    }

    private readonly List<CsgBox3D> _rope = new();
    private readonly List<CsgBox3D> _strips = new();
    private readonly List<CsgBox3D> _windows = new();
    private readonly List<CsgBox3D> _lampBulbs = new();
    private readonly List<OmniLight3D> _lamps = new();
    private readonly List<MeshInstance3D> _reflections = new();
    private readonly List<MeshInstance3D> _rainRings = new();
    private readonly List<Confetti> _confetti = new();
    private Node3D? _podium;
    private ClubDecor _decor = null!;
    private DanceFloor _dance = null!;
    private DirectionalLight3D _streetLamp = null!;
    private MeshInstance3D _beam = null!;
    private Color _ropeColor;

    /// <summary>Farbe der VIP-Kordel, die der Host über sein Karrierelevel gewählt hat (5.6).</summary>
    public Color RopeColor => _ropeColor;

    public void SetRope(Color color)
    {
        if (_ropeColor.IsEqualApprox(color)) return;
        _ropeColor = color;
        // Nur die Neon-Kordel leuchtet, Samt nicht (Art-Bible 5: Neon nur für Leuchtendes).
        Material material = color.IsEqualApprox(Hex("ff2e88")) ? Greybox.Neon(color) : Greybox.Material(color.Lightened(0.12f));
        foreach (var piece in _rope) piece.Material = material;
    }

    /// <summary>Leuchtendes Stück; die Farbe setzt <see cref="ApplyClub"/>.</summary>
    private CsgBox3D Tube(string name, Vector3 size, Vector3 position)
    {
        var tube = new CsgBox3D { Name = name, Size = size, Position = position };
        AddChild(tube);
        return tube;
    }

    /// <summary>Weicher Lichtfleck, additiv gemischt: liegt flach auf dem Boden (Nachglanz, Lampenkegel).</summary>
    private MeshInstance3D Glow(string name, Vector2 size, Vector3 position, float strength, bool flat)
    {
        var glow = new MeshInstance3D
        {
            Name = name, Position = position, Mesh = new QuadMesh { Size = size, Material = StreetTextures.GlowMaterial(strength) },
            RotationDegrees = flat ? new Vector3(-90, 0, 0) : Vector3.Zero, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(glow);
        return glow;
    }

    private void Textured(string name, Vector3 size, Vector3 position, Texture2D texture, Vector2 tiles, float tilt = 0) =>
        AddChild(new CsgBox3D { Name = name, Size = size, Position = position, RotationDegrees = new Vector3(0, 0, tilt), Material = StreetTextures.Material(texture, tiles) });

    private void Box(string name, Vector3 size, Vector3 position, Color color) =>
        AddChild(new CsgBox3D { Name = name, Size = size, Position = position, Material = Greybox.Material(color), UseCollision = false });

    private Marker3D Marker(string name, Vector3 position)
    {
        var m = new Marker3D { Name = name, Position = position };
        AddChild(m);
        return m;
    }
}
