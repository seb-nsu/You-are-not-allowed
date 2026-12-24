using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Aussehen der menschlichen Rollen aus <c>res://data/props/figures.json</c>: Hautton, Frisur, Haarfarbe, Bart, Kleidung
/// und Hosenfarbe. Das ist reine Optik und steht deshalb nicht auf der Rollenkarte; Regeln und Merkmale hängen nur an
/// den <c>props</c>. Rollen ohne Eintrag (Workshop-Decks) und Gäste ohne Rolle bekommen ein festes Alltagsaussehen.
/// </summary>
public static class FigureCatalog
{
    public const string Path = "res://data/props/figures.json";

    public sealed record Figure(Color Skin, string? Hair, Color HairColor, string? Beard, string? Outfit, Color? Trousers);

    private static readonly string[] CasualHair = { "short", "bob", "curly", "ponytail", "side_part", "long", "buzz", "bun", "afro", "spiky" };
    private static readonly string?[] CasualOutfits = { "hoodie", "stripes", "leather", "vest", null };

    private static Dictionary<string, Figure>? _figures;
    private static List<Color> _skins = new();
    private static List<Color> _hairColors = new();

    public static IReadOnlyDictionary<string, Figure> All => _figures ??= Read();

    /// <summary>Aussehen einer Rolle; ohne Eintrag ein Alltagsaussehen, das für dieselbe ID immer gleich bleibt.</summary>
    public static Figure Of(string roleId) =>
        All.TryGetValue(roleId, out var figure) ? figure : Casual(roleId.Aggregate(7, (h, c) => (h * 31 + c) & 0xffff));

    /// <summary>Alltagsaussehen Nummer <paramref name="seed"/> für Gäste ohne Rolle.</summary>
    public static Figure Casual(int seed)
    {
        _ = All;
        seed = Math.Abs(seed);
        if (_skins.Count == 0) return new Figure(Color.FromHtml("f0c8a0"), null, Colors.Black, null, null, null);
        return new Figure(_skins[seed % _skins.Count], CasualHair[seed % CasualHair.Length], _hairColors[(seed / 2 + 1) % _hairColors.Count],
            null, CasualOutfits[seed % CasualOutfits.Length], null);
    }

    private static Dictionary<string, Figure> Read()
    {
        var result = new Dictionary<string, Figure>();
        using var file = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
        if (file is null)
        {
            GD.PushWarning($"{Path}: nicht lesbar ({FileAccess.GetOpenError()}), Gäste bleiben ohne Frisur");
            return result;
        }
        try
        {
            using var doc = JsonDocument.Parse(file.GetAsText());
            var skins = ReadColors(doc.RootElement.GetProperty("skins"));
            var hair = ReadColors(doc.RootElement.GetProperty("hair_colors"));
            // Alltag: die vier Hauttöne und die vier natürlichen Haarfarben, ohne Vampir, Zombie und Neonblau
            _skins = skins.Values.Take(4).ToList();
            _hairColors = hair.Values.Take(4).ToList();
            foreach (var f in doc.RootElement.GetProperty("figures").EnumerateObject())
            {
                string? Text(string key) => f.Value.TryGetProperty(key, out var v) ? v.GetString() : null;
                result[f.Name] = new Figure(skins[Text("skin")!], Text("hair"), hair[Text("hair_color") ?? "brown"], Text("beard"),
                    Text("outfit"), Text("trousers") is { } t ? Color.FromHtml(t) : null);
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException)
        {
            GD.PushWarning($"{Path}: {e.Message}");
        }
        return result;
    }

    private static Dictionary<string, Color> ReadColors(JsonElement element) =>
        element.EnumerateObject().ToDictionary(c => c.Name, c => Color.FromHtml(c.Value.GetString()!));
}
