using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.World;

/// <summary>
/// Eigene Dekoration je Club auf der Clubstraße: Was links vom Türsteher steht, an der Wand über der Schlange hängt und
/// auf dem Gesims sitzt. Alles aus wenigen großen Blöcken in Palettenfarben (Art-Bible 4), der Platz von Tür,
/// Türsteher und Schlange bleibt frei. <see cref="Apply"/> räumt ab und baut für den nächsten Club neu auf.
/// </summary>
public partial class ClubDecor : Node3D
{
    /// <summary>Teile, die sich drehen, schweben oder flackern.</summary>
    private readonly List<(Node3D Node, Vector3 Home, Func<float, (Vector3 Offset, Vector3 Degrees)> Move)> _moving = new();
    private readonly List<(OmniLight3D Light, float Energy)> _candles = new();
    private Node3D _root = null!;
    private Node3D _into = null!;
    private float _time;
    private int _count;

    public string ClubId { get; private set; } = "";

    public override void _Ready() => Reset();

    private void Reset()
    {
        if (_root is not null)
        {
            RemoveChild(_root);
            _root.QueueFree();
        }
        _moving.Clear();
        _candles.Clear();
        _count = 0;
        _root = new Node3D { Name = "Parts" };
        AddChild(_root);
        _into = _root;
    }

    public void Apply(string clubId)
    {
        if (clubId == ClubId) return;
        ClubId = clubId;
        Reset();
        switch (clubId)
        {
            case ClubIds.TechnoBunker: Bunker(); break;
            case "club.senior_tea_dance": TeaDance(); break;
            case "club.space_lounge": Space(); break;
            case "club.zoo_after_hours": Zoo(); break;
            case "club.secret_cellar": Cellar(); break;
            case "club.wedding": Wedding(); break;
            case "club.kids_party": KidsParty(); break;
            case "club.superhero_bar": Heroes(); break;
            default: Backyard(); break;
        }
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        foreach (var (node, home, move) in _moving)
        {
            var (offset, degrees) = move(_time);
            node.Position = home + offset;
            node.RotationDegrees = degrees;
        }
        for (int i = 0; i < _candles.Count; i++)
            _candles[i].Light.LightEnergy = _candles[i].Energy * (0.85f + 0.15f * Mathf.Sin(_time * 11f + i * 2.3f) * Mathf.Sin(_time * 7f + i));
    }

    // ---------- Clubs ----------

    private void Backyard()
    {
        Dumpster(-3.9f);
        Box(0.5f, 0.4f, 0.4f, -2.75f, 0.2f, 0.5f, "9a7a52");
    }

    private void Bunker()
    {
        // Beton über dem Backstein, Warnstreifen am Rahmen, Boxentürme, Stacheldraht
        for (int i = 0; i < 3; i++) Box(1.5f, 1.3f, 0.12f, -2.35f - i * 1.6f, 3.6f, 0.06f, i % 2 == 0 ? "4a4858" : "7a7888");
        for (int i = 0; i < 8; i++)
        {
            string color = i % 2 == 0 ? "f4d21c" : "0a0a0e";
            Box(0.14f, 0.31f, 0.1f, -0.98f, 0.16f + i * 0.31f, 0.1f, color);
            Box(0.14f, 0.31f, 0.1f, 0.98f, 0.16f + i * 0.31f, 0.1f, color);
        }
        Speakers(-3.0f, 0.55f, 3);
        Speakers(-4.2f, 0.65f, 2);
        for (int i = 0; i < 3; i++)
        {
            Box(1.0f, 0.42f, 0.5f, -3.4f - i * 0.25f + (i % 2) * 0.2f, 0.21f, 2.3f + i * 0.55f, "9a7a52");
        }
        Barrel(-5.0f, 0.9f, "f4d21c");
        for (int i = 0; i < 44; i++)
            Box(0.05f, 0.5f, 0.05f, -8f + i * 0.45f, 5.15f, 0.12f, "b0b0bc", i % 2 == 0 ? 40 : -40);
        Box(20f, 0.03f, 0.03f, 2f, 5.15f, 0.12f, "b0b0bc");
        for (int i = 0; i < 2; i++) Neon(0.08f, 1.9f, 0.05f, 6.15f + i * 0.9f, 3.1f, 0.12f, i == 0 ? "1ee6ff" : "b44cff");
        Box(0.5f, 0.34f, 0.35f, 3.9f, 4.45f, 0.3f, "2e2c3a");
        Neon(0.1f, 0.1f, 0.05f, 3.9f, 4.45f, 0.5f, "c8203a");
    }

    private void TeaDance()
    {
        // Markise und Blumenkästen, ein gedeckter Tisch, Topfpflanzen
        Awning(4.85f, 2.75f, 2.9f, "f0a0b8", "f6f2ea");
        for (int i = 0; i < 3; i++) FlowerBox(4.9f + i * 3.4f, 3.42f, new[] { "ff5ad2", "f4d21c", "c8203a" });
        FlowerBox(-2.6f, 2.75f, new[] { "f0a0b8", "f6f2ea", "f4d21c" });
        Table(-3.5f, 1.0f, "f6f2ea");
        Teapot(-3.5f, 0.98f, 1.0f);
        Chair(-4.5f, 1.0f, 1);
        Chair(-2.65f, 0.75f, -1);
        PottedPlant(-5.2f, 0.8f);
        PottedPlant(1.25f, 0.45f, 0.7f);
        Garland(1.2f, 10.5f, 3.25f, 0.35f, new[] { "f0a0b8", "f6f2ea", "e0b030" });
        // Grammofon
        Box(0.5f, 0.3f, 0.5f, -5.9f, 0.9f, 0.9f, "5a3a22");
        Box(0.6f, 0.75f, 0.6f, -5.9f, 0.37f, 0.9f, "9a7a52");
        Box(0.1f, 0.5f, 0.1f, -5.9f, 1.25f, 0.8f, "e0b030");
        Box(0.65f, 0.65f, 0.2f, -5.75f, 1.6f, 1.0f, "e0b030", 10);
        Box(0.4f, 0.4f, 0.1f, -5.74f, 1.6f, 1.12f, "5a3a22", 10);
    }

    private void Space()
    {
        // Rakete, Bullaugen, Satellitenschüssel und ein Ringplanet über der Schlange
        var rocket = Group(new Vector3(-3.7f, 0, 1.0f));
        Box(0.9f, 2.0f, 0.9f, 0, 1.6f, 0, "e2e0e6");
        Box(0.7f, 0.5f, 0.7f, 0, 2.85f, 0, "c8203a");
        Box(0.4f, 0.4f, 0.4f, 0, 3.3f, 0, "c8203a");
        Neon(0.36f, 0.36f, 0.05f, 0, 2.05f, 0.46f, "1ee6ff", 1.6f);
        Box(0.94f, 0.18f, 0.94f, 0, 1.2f, 0, "c8203a");
        foreach (float x in new[] { -0.6f, 0.6f }) Box(0.35f, 0.9f, 0.16f, x, 0.75f, 0, "c8203a", x < 0 ? -15 : 15);
        Box(0.5f, 0.3f, 0.5f, 0, 0.5f, 0, "4a4858");
        Neon(0.36f, 0.3f, 0.36f, 0, 0.2f, 0, "ff7a1e");
        Done();
        _moving.Add((rocket, rocket.Position, t => (new Vector3(0, 0.12f + Mathf.Sin(t * 1.5f) * 0.08f, 0), new Vector3(0, t * 12f, 0))));
        var planet = Group(new Vector3(7.9f, 3.55f, 0.75f));
        Box(0.62f, 0.62f, 0.62f, 0, 0, 0, "b44cff");
        Box(0.74f, 0.36f, 0.5f, 0, 0, 0, "7a4ab0");
        Box(1.35f, 0.06f, 1.35f, 0, 0, 0, "f4d21c");
        Done();
        _moving.Add((planet, planet.Position, t => (new Vector3(0, Mathf.Sin(t) * 0.06f, 0), new Vector3(16, t * 25f, 12))));
        for (int i = 0; i < 4; i++)
        {
            float x = i == 0 ? -2.5f : 0.6f + i * 1.75f;
            Box(0.62f, 0.62f, 0.1f, x, 2.65f, 0.05f, "7a7888");
            Neon(0.42f, 0.42f, 0.05f, x, 2.65f, 0.1f, "4a5cff", 1.2f);
        }
        Box(0.12f, 0.8f, 0.12f, 2.4f, 5.3f, 0.1f, "7a7888");
        Box(1.2f, 0.8f, 0.14f, 2.3f, 5.8f, 0.2f, "e2e0e6", 25);
        Neon(0.12f, 0.12f, 0.3f, 2.3f, 5.8f, 0.4f, "c8203a");
        Stars();
        Box(1.0f, 0.5f, 0.6f, -5.3f, 0.25f, 1.0f, "4a4858");
        Neon(0.7f, 0.08f, 0.05f, -5.3f, 0.32f, 1.32f, "3dff8a");
    }

    private void Zoo()
    {
        // Palmen, Bambus, Blätter über dem Gesims, eine Giraffe schaut über die Mauer
        Palm(-3.2f, 0.7f, 2.9f);
        Palm(-5.2f, 1.3f, 3.6f);
        Palm(10.8f, 0.6f, 3.4f);
        for (int i = 0; i < 16; i++)
        {
            float x = -7f + i * 1.15f;
            if (Mathf.Abs(x - 0.6f) < 1.5f) continue;
            Box(0.9f, 0.5f + (i % 3) * 0.25f, 0.5f, x, 4.75f - (i % 2) * 0.1f, 0.35f, i % 2 == 0 ? "1f8a5a" : "6ab04a", (i % 3 - 1) * 12);
        }
        foreach (float x in new[] { -1.12f, 1.12f }) Box(0.16f, 2.9f, 0.16f, x, 1.45f, 0.3f, "9a7a52");
        var giraffe = Group(new Vector3(8.6f, 4.7f, -0.3f));
        Box(0.5f, 1.6f, 0.45f, 0, 0.5f, 0, "e0b030");
        Box(0.62f, 0.5f, 0.95f, 0, 1.45f, 0.25f, "e0b030");
        Box(0.5f, 0.3f, 0.3f, 0, 1.35f, 0.75f, "f0c8a0");
        foreach (float x in new[] { -0.17f, 0.17f })
        {
            Box(0.08f, 0.35f, 0.08f, x, 1.85f, 0.0f, "5a3a22");
            Box(0.1f, 0.12f, 0.06f, x * 1.3f, 1.55f, 0.74f, "0a0a0e");
        }
        Box(0.2f, 0.25f, 0.05f, -0.1f, 0.9f, 0.23f, "9a7a52");
        Box(0.22f, 0.2f, 0.05f, 0.1f, 0.4f, 0.23f, "9a7a52");
        Done();
        _moving.Add((giraffe, giraffe.Position, t => (new Vector3(0, Mathf.Sin(t * 0.7f) * 0.12f, 0), new Vector3(0, Mathf.Sin(t * 0.5f) * 28f, Mathf.Sin(t * 0.9f) * 3f))));
        // Käfigfenster mit leuchtenden Augen
        Box(1.5f, 1.1f, 0.1f, 5.65f, 3.2f, 0.02f, "0a0a0e");
        foreach (float x in new[] { 5.4f, 5.7f }) Neon(0.12f, 0.1f, 0.05f, x, 3.25f, 0.08f, "f6ff3a");
        for (int i = 0; i < 6; i++) Box(0.06f, 1.1f, 0.06f, 5.0f + i * 0.26f, 3.2f, 0.14f, "7a7888");
        for (int i = 0; i < 4; i++) Paw(-0.35f + (i % 2) * 0.6f, 3.6f - i * 0.75f);
        Box(1.3f, 0.7f, 0.9f, -4.2f, 0.35f, 1.1f, "7a7888");
        Box(0.8f, 0.4f, 0.7f, -4.3f, 0.85f, 1.0f, "b0b0bc");
    }

    private void Cellar()
    {
        // Samtvorhänge, Kerzen, Fässer, ein Auge über der Mauer
        foreach (float side in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++) Box(0.17f, 2.75f, 0.16f + (i % 2) * 0.08f, side * (0.93f + i * 0.16f), 1.4f, 0.22f, i % 2 == 0 ? "8a1428" : "c8203a");
            Box(0.55f, 0.1f, 0.3f, side * 1.08f, 1.2f, 0.24f, "e0b030");
        }
        foreach (float x in new[] { -2.4f, 2.0f, 4.9f, 7.8f }) Candle(x, 2.45f);
        for (int i = 0; i < 3; i++) Barrel(-3.1f - i * 0.85f, 0.7f, "5a3a22");
        Barrel(-3.5f, 0.7f, "5a3a22", 0.95f);
        // Pyramide mit Auge
        for (int i = 0; i < 5; i++) Box(1.7f - i * 0.34f, 0.25f, 0.18f, 5.6f, 3.1f + i * 0.25f, 0.12f, i % 2 == 0 ? "e0b030" : "9a7a52");
        Box(0.62f, 0.3f, 0.08f, 5.6f, 3.55f, 0.24f, "f6f2ea");
        Neon(0.2f, 0.24f, 0.05f, 5.6f, 3.55f, 0.3f, "c8203a");
        // Wasserspeier
        foreach (float x in new[] { -4.4f, 3.3f })
        {
            Box(0.5f, 0.55f, 0.7f, x, 5.15f, 0.3f, "7a7888");
            Box(0.4f, 0.4f, 0.4f, x, 5.55f, 0.55f, "7a7888");
            foreach (float s in new[] { -1f, 1f })
            {
                Box(0.1f, 0.3f, 0.1f, x + s * 0.14f, 5.85f, 0.5f, "4a4858", -s * 15);
                Neon(0.08f, 0.06f, 0.04f, x + s * 0.1f, 5.6f, 0.76f, "c8203a");
                Box(0.5f, 0.6f, 0.08f, x + s * 0.4f, 5.4f, 0.1f, "4a4858", s * 25);
            }
        }
        for (int i = 0; i < 6; i++) Box(0.18f, 0.35f + (i % 3) * 0.12f, 0.06f, -2.0f + i * 0.06f - (i % 2) * 0.4f, 0.01f, 0.5f, "2e2c3a");
    }

    private void Wedding()
    {
        // Blumenbogen um die Tür, Hochzeitstorte, Herzballons, Blütenblätter auf dem Teppich
        string[] flowers = { "f6f2ea", "f0a0b8", "ff5ad2", "f6f2ea", "6ab04a" };
        for (int i = 0; i <= 20; i++)
        {
            float a = Mathf.Pi * i / 20;
            Box(0.34f, 0.34f, 0.3f, -Mathf.Cos(a) * 1.25f, Mathf.Max(0.2f, 1.7f + Mathf.Sin(a) * 1.05f), 0.55f, flowers[i % flowers.Length], i * 23);
        }
        foreach (float x in new[] { -1.25f, 1.25f })
            for (int i = 0; i < 5; i++) Box(0.3f, 0.34f, 0.28f, x, 0.2f + i * 0.33f, 0.55f, flowers[(i + 2) % flowers.Length], i * 31);
        Table(-3.6f, 1.0f, "f6f2ea", 1.3f);
        for (int i = 0; i < 4; i++)
        {
            float b = 1.0f - i * 0.24f;
            Box(b, 0.32f, b, -3.6f, 1.02f + i * 0.34f, 1.0f, "f6f2ea");
            Box(b + 0.05f, 0.07f, b + 0.05f, -3.6f, 0.9f + i * 0.34f, 1.0f, "f0a0b8");
        }
        Box(0.1f, 0.24f, 0.1f, -3.68f, 2.3f, 1.0f, "0a0a0e");
        Box(0.14f, 0.24f, 0.12f, -3.54f, 2.3f, 1.0f, "f6f2ea");
        Garland(1.4f, 10.5f, 3.3f, 0.4f, new[] { "f6f2ea", "ff5ad2", "f0a0b8" });
        foreach (var (x, y, c) in new[] { (-2.5f, 2.9f, "c8203a"), (-5.0f, 2.6f, "ff2e88"), (3.4f, 4.1f, "c8203a"), (8.0f, 4.0f, "ff5ad2") }) HeartBalloon(x, y, c);
        for (int i = 0; i < 26; i++)
            Box(0.09f, 0.02f, 0.07f, Mathf.Sin(i * 2.4f) * 1.1f, 0.035f, 0.5f + (i * 0.37f) % 2.9f, i % 3 == 0 ? "ff5ad2" : i % 3 == 1 ? "f0a0b8" : "f6f2ea", 0, i * 37);
        for (int i = 0; i < 3; i++) FlowerBox(4.9f + i * 3.4f, 3.42f, new[] { "f6f2ea", "f0a0b8", "f6f2ea" });
    }

    private void KidsParty()
    {
        // Wimpel, Ballontrauben, Geschenkestapel, Hüpfburg-Türme
        string[] bright = { "c8203a", "f4d21c", "2f6fd0", "3dff8a", "ff7a1e", "ff5ad2" };
        Garland(1.2f, 10.8f, 3.25f, 0.45f, bright);
        Garland(-7f, -1.2f, 3.3f, 0.4f, bright);
        Balloons(-1.35f, 2.6f, 0.4f, bright);
        Balloons(1.4f, 2.6f, 0.4f, bright);
        Balloons(6.9f, 3.9f, 0.4f, bright);
        Gift(-2.8f, 0.35f, 0.8f, 0.7f, "ff5ad2", "f6f2ea");
        Gift(-3.6f, 0.45f, 0.9f, 0.9f, "2f6fd0", "f4d21c");
        Gift(-3.45f, 1.15f, 0.9f, 0.5f, "f4d21c", "c8203a");
        Gift(-2.8f, 0.9f, 0.75f, 0.4f, "6ab04a", "f6f2ea");
        foreach (float x in new[] { -4.9f, -6.6f })
        {
            for (int i = 0; i < 4; i++) Box(0.8f, 0.55f, 0.8f, x, 0.28f + i * 0.55f, 1.0f, i % 2 == 0 ? "c8203a" : "f4d21c");
            foreach (float s in new[] { -0.27f, 0.27f }) Box(0.24f, 0.25f, 0.8f, x + s, 2.3f, 1.0f, "2f6fd0");
        }
        Box(1.1f, 1.0f, 0.6f, -5.75f, 0.5f, 1.0f, "2f6fd0");
        // Riesen-Geburtstagstorte an der Wand
        Box(1.7f, 0.5f, 0.3f, 5.6f, 3.35f, 0.2f, "f0a0b8");
        Box(1.76f, 0.16f, 0.34f, 5.6f, 3.62f, 0.2f, "f6f2ea");
        for (int i = 0; i < 5; i++)
        {
            Box(0.09f, 0.34f, 0.09f, 5.0f + i * 0.3f, 3.85f, 0.2f, bright[i]);
            Neon(0.08f, 0.13f, 0.08f, 5.0f + i * 0.3f, 4.08f, 0.2f, "f6ff3a");
        }
    }

    private void Heroes()
    {
        // Comic-Zacken, Suchscheinwerfer, Heldenstatue, Skyline auf dem Gesims
        Burst(-2.75f, 2.7f, 0.62f, "c8203a", "f4d21c", Tr("DECOR_BURST_1"), -10);
        Burst(2.85f, 2.65f, 0.5f, "2f6fd0", "f6f2ea", Tr("DECOR_BURST_2"), 8);
        Burst(5.7f, 3.2f, 0.62f, "ff7a1e", "f4d21c", Tr("DECOR_BURST_3"), -6);
        var statue = Group(new Vector3(-4.0f, 0, 1.0f));
        Box(1.2f, 0.7f, 1.0f, 0, 0.35f, 0, "4a4858");
        Box(0.7f, 0.14f, 0.05f, 0, 0.4f, 0.52f, "e0b030");
        foreach (float x in new[] { -0.17f, 0.17f }) Box(0.26f, 0.7f, 0.3f, x, 1.05f, 0, "e0b030");
        Box(0.75f, 0.75f, 0.4f, 0, 1.75f, 0, "e0b030");
        Box(0.4f, 0.42f, 0.4f, 0, 2.35f, 0, "e0b030");
        Box(0.2f, 0.8f, 0.24f, 0.45f, 2.45f, 0, "e0b030", -12);
        Box(0.2f, 0.6f, 0.24f, -0.5f, 1.75f, 0.05f, "e0b030", -25);
        Box(0.95f, 1.35f, 0.08f, 0, 1.45f, -0.3f, "9a7a52");
        Done();
        _moving.Add((statue, statue.Position, _ => (Vector3.Zero, new Vector3(0, 14, 0))));
        float[] heights = { 0.8f, 1.5f, 1.0f, 1.9f, 1.2f, 0.7f, 1.6f, 1.0f, 1.4f, 0.9f };
        for (int i = 0; i < heights.Length; i++)
        {
            float x = -6.5f + i * 1.8f;
            Box(1.3f, heights[i], 0.4f, x, 4.95f + heights[i] / 2, -0.35f, i % 2 == 0 ? "2c3a5c" : "2e2c3a");
            for (int k = 0; k < 3; k++) if ((i + k) % 2 == 0) Neon(0.14f, 0.14f, 0.04f, x - 0.35f + k * 0.35f, 5.2f + (k % 2) * 0.3f, -0.13f, "f4d21c", 0.9f);
        }
        Searchlight(9.6f);
        Searchlight(-6.4f);
    }

    // ---------- Bausteine ----------

    private Node3D Group(Vector3 position)
    {
        var group = new Node3D { Name = "Group" + _count++, Position = position };
        _root.AddChild(group);
        _into = group;
        return group;
    }

    private void Done() => _into = _root;

    private MeshInstance3D Mesh(float w, float h, float d, float x, float y, float z, Material material, float roll = 0, float yaw = 0)
    {
        var mesh = new MeshInstance3D
        {
            Name = "Part" + _count++, Mesh = new BoxMesh { Size = new Vector3(w, h, d) }, Position = new Vector3(x, y, z),
            RotationDegrees = new Vector3(0, yaw, roll), MaterialOverride = material,
        };
        _into.AddChild(mesh);
        return mesh;
    }

    private void Box(float w, float h, float d, float x, float y, float z, string color, float roll = 0, float yaw = 0) =>
        Mesh(w, h, d, x, y, z, Greybox.Material(ClubStreet.Hex(color)), roll, yaw);

    private void Neon(float w, float h, float d, float x, float y, float z, string color, float energy = 2.4f) =>
        Mesh(w, h, d, x, y, z, Greybox.Neon(ClubStreet.Hex(color), energy)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

    private void Dumpster(float x)
    {
        Box(1.5f, 1.0f, 0.8f, x, 0.5f, 0.75f, "1f8a5a");
        Box(1.6f, 0.1f, 0.9f, x, 1.05f, 0.75f, "1c1b24");
    }

    private void Barrel(float x, float z, string color, float y = 0)
    {
        Box(0.7f, 0.95f, 0.5f, x, y + 0.48f, z, color);
        Box(0.5f, 0.95f, 0.7f, x, y + 0.48f, z, color);
        foreach (float h in new[] { 0.2f, 0.75f }) Box(0.74f, 0.08f, 0.62f, x, y + h, z, "4a4858");
    }

    private void Speakers(float x, float z, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float y = 0.42f + i * 0.84f;
            Box(1.0f, 0.82f, 0.7f, x, y, z, "1c1b24");
            Box(0.6f, 0.6f, 0.06f, x, y, z + 0.35f, "4a4858");
            var cone = Mesh(0.36f, 0.36f, 0.08f, x, y, z + 0.38f, Greybox.Material(ClubStreet.Hex("7a7888")));
            _moving.Add((cone, cone.Position, t => (new Vector3(0, 0, 0.05f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 6.8f)), 8)), Vector3.Zero)));
        }
    }

    private void Awning(float x, float y, float width, string a, string b)
    {
        const int stripes = 8;
        float w = width / stripes;
        for (int i = 0; i < stripes; i++)
        {
            string color = i % 2 == 0 ? a : b;
            var slope = Mesh(w, 0.06f, 0.95f, x - width / 2 + w * (i + 0.5f), y, 0.5f, Greybox.Material(ClubStreet.Hex(color)));
            slope.RotationDegrees = new Vector3(22, 0, 0);
            Box(w, 0.2f, 0.05f, x - width / 2 + w * (i + 0.5f), y - 0.25f, 0.94f, color);
        }
    }

    private void FlowerBox(float x, float y, string[] colors)
    {
        Box(1.2f, 0.22f, 0.3f, x, y, 0.2f, "5a3a22");
        Box(1.15f, 0.12f, 0.26f, x, y + 0.15f, 0.2f, "1f8a5a");
        for (int i = 0; i < 5; i++) Box(0.17f, 0.17f, 0.17f, x - 0.46f + i * 0.23f, y + 0.27f + (i % 2) * 0.07f, 0.24f, colors[i % colors.Length], i * 20);
    }

    private void PottedPlant(float x, float z, float scale = 1)
    {
        Box(0.5f * scale, 0.45f * scale, 0.5f * scale, x, 0.23f * scale, z, "a8724e");
        for (int i = 0; i < 4; i++) Box(0.42f * scale, 0.7f * scale, 0.3f * scale, x + (i - 1.5f) * 0.14f * scale, (0.8f + (i % 2) * 0.2f) * scale, z, i % 2 == 0 ? "1f8a5a" : "6ab04a", (1.5f - i) * 16);
    }

    private void Table(float x, float z, string cloth, float size = 1f)
    {
        Box(size, 0.08f, size, x, 0.82f, z, cloth);
        Box(size + 0.04f, 0.3f, size + 0.04f, x, 0.68f, z, cloth);
        Box(0.14f, 0.7f, 0.14f, x, 0.35f, z, "5a3a22");
        Box(0.6f, 0.06f, 0.6f, x, 0.03f, z, "5a3a22");
    }

    private void Teapot(float x, float y, float z)
    {
        Box(0.34f, 0.26f, 0.3f, x, y, z, "f0a0b8");
        Box(0.2f, 0.07f, 0.2f, x, y + 0.16f, z, "e0b030");
        Box(0.2f, 0.07f, 0.07f, x + 0.24f, y + 0.05f, z, "f0a0b8", 35);
        foreach (float s in new[] { -0.32f, 0.36f }) Box(0.14f, 0.12f, 0.14f, x + s, y - 0.06f, z + 0.24f, "2f6fd0");
    }

    private void Chair(float x, float z, int back)
    {
        Box(0.48f, 0.08f, 0.48f, x, 0.48f, z, "9a7a52");
        Box(0.08f, 0.7f, 0.48f, x - back * 0.22f, 0.85f, z, "9a7a52");
        foreach (float sx in new[] { -0.19f, 0.19f })
            foreach (float sz in new[] { -0.19f, 0.19f }) Box(0.07f, 0.46f, 0.07f, x + sx, 0.23f, z + sz, "5a3a22");
    }

    /// <summary>Wimpelkette an der Wand, durchhängend zwischen Haken alle zweieinhalb Meter.</summary>
    private void Garland(float from, float to, float y, float z, string[] colors)
    {
        int spans = Mathf.Max(1, Mathf.RoundToInt((to - from) / 2.5f));
        float span = (to - from) / spans;
        const int flags = 7;
        for (int s = 0; s < spans; s++)
            for (int i = 0; i < flags; i++)
            {
                float f = (i + 0.5f) / flags, x = from + (s + f) * span, drop = 0.35f * 4 * f * (1 - f);
                Box(span / flags + 0.02f, 0.025f, 0.025f, x, y - drop, z, "e2e0e6", Mathf.RadToDeg(Mathf.Atan(-0.35f * 4 * (1 - 2 * f) / span)));
                string color = colors[(s * flags + i) % colors.Length];
                Box(0.2f, 0.12f, 0.02f, x, y - drop - 0.08f, z, color);
                Box(0.11f, 0.1f, 0.02f, x, y - drop - 0.18f, z, color);
            }
    }

    private void HeartBalloon(float x, float y, string color)
    {
        var heart = Group(new Vector3(x, y, 0.7f));
        foreach (float s in new[] { -0.13f, 0.13f }) Box(0.27f, 0.27f, 0.22f, s, 0.13f, 0, color);
        Box(0.36f, 0.36f, 0.2f, 0, 0.02f, 0, color, 45);
        Box(0.02f, 1.3f, 0.02f, 0, -0.85f, 0, "e2e0e6");
        Done();
        _moving.Add((heart, heart.Position, t => (new Vector3(0, Mathf.Sin(t * 1.1f + x) * 0.08f, 0), new Vector3(0, 0, Mathf.Sin(t * 0.9f + x) * 5f))));
    }

    private void Balloons(float x, float y, float z, string[] colors)
    {
        var bunch = Group(new Vector3(x, y, z));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 5, r = i == 5 ? 0 : 0.3f;
            Box(0.32f, 0.38f, 0.3f, Mathf.Cos(a) * r, Mathf.Sin(a) * r + (i == 5 ? 0.05f : 0), i == 5 ? 0.15f : 0, colors[i % colors.Length]);
        }
        Done();
        _moving.Add((bunch, bunch.Position, t => (new Vector3(0, Mathf.Sin(t * 1.2f + x) * 0.05f, 0), new Vector3(0, 0, Mathf.Sin(t + x) * 4f))));
    }

    private void Gift(float x, float y, float z, float size, string color, string ribbon)
    {
        Box(size, size, size, x, y, z, color);
        Box(size + 0.02f, size + 0.02f, size * 0.18f, x, y, z, ribbon);
        Box(size * 0.18f, size + 0.02f, size + 0.02f, x, y, z, ribbon);
        foreach (float s in new[] { -1f, 1f }) Box(size * 0.3f, size * 0.16f, size * 0.16f, x + s * size * 0.17f, y + size * 0.56f, z, ribbon, s * 25);
    }

    private void Palm(float x, float z, float height)
    {
        int parts = Mathf.RoundToInt(height / 0.4f);
        for (int i = 0; i < parts; i++) Box(0.3f - i * 0.012f, 0.42f, 0.3f - i * 0.012f, x + Mathf.Sin(i * 0.25f) * 0.2f, 0.2f + i * 0.4f, z, i % 2 == 0 ? "9a7a52" : "5a3a22");
        var crown = Group(new Vector3(x + Mathf.Sin(parts * 0.25f) * 0.2f, parts * 0.4f, z));
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.Tau / 7;
            foreach (var (r, y, w) in new[] { (0.4f, 0.12f, 0.34f), (0.9f, 0.0f, 0.3f), (1.25f, -0.25f, 0.2f) })
                Box(0.55f, 0.08f, w, Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.6f, i % 2 == 0 ? "1f8a5a" : "6ab04a", 0, -Mathf.RadToDeg(a));
        }
        Done();
        _moving.Add((crown, crown.Position, t => (Vector3.Zero, new Vector3(0, Mathf.Sin(t * 0.6f + x) * 4f, Mathf.Sin(t * 0.8f + x) * 2.5f))));
    }

    private void Paw(float x, float z)
    {
        Neon(0.22f, 0.012f, 0.18f, x, 0.03f, z, "3dff8a", 0.7f);
        for (int i = 0; i < 3; i++) Neon(0.07f, 0.012f, 0.09f, x - 0.09f + i * 0.09f, 0.03f, z - 0.17f, "3dff8a", 0.7f);
    }

    private void Candle(float x, float y)
    {
        Box(0.36f, 0.06f, 0.3f, x, y, 0.2f, "e0b030");
        for (int i = 0; i < 3; i++)
        {
            float h = 0.2f + (i == 1 ? 0.12f : 0);
            Box(0.08f, h, 0.08f, x - 0.12f + i * 0.12f, y + 0.03f + h / 2, 0.22f, "f6f2ea");
            Neon(0.05f, 0.1f, 0.05f, x - 0.12f + i * 0.12f, y + 0.1f + h, 0.22f, "ff7a1e");
        }
        var light = new OmniLight3D { Name = "Candle" + _count++, Position = new Vector3(x, y + 0.4f, 0.5f), OmniRange = 2.4f, LightColor = ClubStreet.Hex("ff7a1e"), LightEnergy = 1.3f };
        _root.AddChild(light);
        _candles.Add((light, 1.3f));
    }

    private void Stars()
    {
        for (int i = 0; i < 26; i++)
        {
            float x = -8f + (i * 5.37f) % 19f, y = 5.3f + (i * 1.73f) % 2.4f;
            Neon(0.05f, 0.05f, 0.05f, x, y, -1.2f, i % 4 == 0 ? "1ee6ff" : "f6f2ea", 1.6f);
        }
    }

    private void Burst(float x, float y, float size, string back, string front, string text, float roll)
    {
        for (int i = 0; i < 3; i++) Box(size * 2.0f, size * 1.15f, 0.05f, x, y, 0.24f + i * 0.004f, back, roll + (i - 1) * 32);
        for (int i = 0; i < 2; i++) Box(size * 1.55f, size * 0.8f, 0.05f, x, y, 0.28f + i * 0.004f, front, roll + (i * 2 - 1) * 9);
        _root.AddChild(new Label3D
        {
            Name = "Burst" + _count++, Text = text, Font = UI.Ui.Title, FontSize = 72, PixelSize = size * 0.0068f, OutlineSize = 12,
            Modulate = ClubStreet.Hex(back), OutlineModulate = ClubStreet.Hex("0a0a0e"), Position = new Vector3(x, y, 0.33f), RotationDegrees = new Vector3(0, 0, roll),
        });
    }

    private void Searchlight(float x)
    {
        Box(0.7f, 0.3f, 0.7f, x, 5.05f, 0.1f, "2e2c3a");
        var lamp = Group(new Vector3(x, 5.35f, 0.1f));
        Box(0.6f, 0.5f, 0.6f, 0, 0, 0, "7a7888");
        var beam = new MeshInstance3D
        {
            Name = "Beam", Position = new Vector3(0, 3f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new CylinderMesh { TopRadius = 1.1f, BottomRadius = 0.22f, Height = 6f, RadialSegments = 16, Rings = 1, CapTop = false, CapBottom = false, Material = StreetTextures.BeamMaterial() },
        };
        lamp.AddChild(beam);
        StreetTextures.Tint(beam, ClubStreet.Hex("f4d21c"));
        Done();
        _moving.Add((lamp, lamp.Position, t => (Vector3.Zero, new Vector3(-12, 0, Mathf.Sin(t * 0.5f + x) * 28f))));
    }
}
