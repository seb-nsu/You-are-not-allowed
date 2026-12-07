using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.Core.Clubs;

/// <summary>Punkt eines Neon-Symbols im Raster 0 bis 6 (x nach rechts, y nach oben).</summary>
public readonly record struct NeonPoint(float X, float Y);

/// <summary>
/// Lighting-Preset und Neonschild eines Clubs (Umsetzungsplan 3.4, Art-Bible Abschnitt 6 und 7). Farben sind
/// Hex-Werte aus der 32-Farben-Palette (<c>docs/art/palette-32.hex</c>), ohne „#“.
/// </summary>
/// <param name="Sign">Schrift auf dem Neonschild, höchstens <see cref="ClubLooks.MaxSignLength"/> Zeichen.</param>
/// <param name="Primary">Schild, Türspalt, Lichtfarbe des Schilds.</param>
/// <param name="Secondary">Röhrenrahmen, Symbol, Umgebungslicht und Nebel.</param>
/// <param name="Spot">Farbe des Türspots.</param>
/// <param name="SpotEnergy">Stärke des Türspots (Godot-Lichtenergie).</param>
/// <param name="AmbientEnergy">Stärke des Umgebungslichts.</param>
/// <param name="FogDensity">Nebeldichte.</param>
/// <param name="Flicker">0 = ruhig, 1 = flackert ständig.</param>
/// <param name="Icon">Symbol als Linienzüge aus geraden Röhrenstücken.</param>
public sealed record ClubLook(
    string ClubId,
    LocalizedText Sign,
    string Primary,
    string Secondary,
    string Spot,
    float SpotEnergy,
    float AmbientEnergy,
    float FogDensity,
    float Flicker,
    IReadOnlyList<IReadOnlyList<NeonPoint>> Icon)
{
    /// <summary>Alle Farben des Presets, zum Abgleich mit der Palette.</summary>
    public IEnumerable<string> Colors => new[] { Primary, Secondary, Spot };
}

/// <summary>Liest <c>game/data/clubs/looks.json</c> und prüft es gegen Clubs und Palette.</summary>
public static class ClubLooks
{
    public const string File = "looks.json";
    public const int MaxSignLength = 16;
    public const float IconGrid = 6f;

    /// <summary>Ersatz, wenn ein Club kein Preset hat: das alte Greybox-Schild in Pink und Cyan.</summary>
    public static ClubLook Fallback(string clubId, LocalizedText name) => new(
        clubId, name, "ff2e88", "1ee6ff", "f6f2ea", 6f, 1.1f, 0.015f, 0f, Array.Empty<IReadOnlyList<NeonPoint>>());

    /// <summary>
    /// <c>{"looks": [{"club", "sign": {"de","en"}, "primary", "secondary", "spot", "spot_energy", "ambient_energy",
    /// "fog_density", "flicker", "icon": [[[x,y], ...], ...]}]}</c>
    /// </summary>
    public static IReadOnlyDictionary<string, ClubLook> Read(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException e) { throw new CardDataException($"{File}: kein gültiges JSON ({e.Message})", e); }
        using (doc)
        {
            if (!doc.RootElement.TryGetProperty("looks", out var looks) || looks.ValueKind != JsonValueKind.Array)
                throw new CardDataException($"{File}: Liste „looks“ fehlt");
            var result = new Dictionary<string, ClubLook>(StringComparer.Ordinal);
            foreach (var e in looks.EnumerateArray())
            {
                var id = Str(e, "club", File);
                var look = new ClubLook(
                    id,
                    Sign(e, id),
                    Hex(e, "primary", id),
                    Hex(e, "secondary", id),
                    Hex(e, "spot", id),
                    Num(e, "spot_energy", id, 0f, 20f),
                    Num(e, "ambient_energy", id, 0f, 4f),
                    Num(e, "fog_density", id, 0f, 0.2f),
                    Num(e, "flicker", id, 0f, 1f),
                    Icon(e, id));
                if (!result.TryAdd(id, look)) throw new CardDataException($"{id}: doppeltes Preset");
            }
            return result;
        }
    }

    /// <summary>Fehlerliste: Clubs ohne Preset, Presets ohne Club, Farben außerhalb der Palette.</summary>
    public static IReadOnlyList<string> Check(IReadOnlyDictionary<string, ClubLook> looks, IEnumerable<Club> clubs, IEnumerable<string> palette)
    {
        var errors = new List<string>();
        var ids = clubs.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var colors = palette.Select(p => p.Trim().TrimStart('#').ToLowerInvariant()).Where(p => p.Length > 0).ToHashSet();
        foreach (var id in ids.Where(id => !looks.ContainsKey(id))) errors.Add($"{id}: kein Lighting-Preset");
        foreach (var look in looks.Values)
        {
            if (!ids.Contains(look.ClubId)) errors.Add($"{look.ClubId}: Preset ohne Club");
            foreach (var c in look.Colors.Where(c => !colors.Contains(c))) errors.Add($"{look.ClubId}: Farbe {c} nicht in der Palette");
        }
        return errors;
    }

    private static LocalizedText Sign(JsonElement e, string id)
    {
        if (!e.TryGetProperty("sign", out var s) || s.ValueKind != JsonValueKind.Object)
            throw new CardDataException($"{id}: „sign“ fehlt");
        var text = new LocalizedText(Str(s, "de", id), Str(s, "en", id));
        foreach (var t in new[] { text.De, text.En })
            if (t.Length == 0 || t.Length > MaxSignLength) throw new CardDataException($"{id}: Schild „{t}“ hat nicht 1 bis {MaxSignLength} Zeichen");
        return text;
    }

    private static string Hex(JsonElement e, string name, string id)
    {
        var v = Str(e, name, id).ToLowerInvariant();
        if (v.Length != 6 || !int.TryParse(v, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            throw new CardDataException($"{id}: „{name}“ ist keine Farbe wie „ff2e88“");
        return v;
    }

    private static float Num(JsonElement e, string name, string id, float min, float max)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number)
            throw new CardDataException($"{id}: Zahl „{name}“ fehlt");
        var f = v.GetSingle();
        if (f < min || f > max) throw new CardDataException($"{id}: „{name}“ = {f.ToString(CultureInfo.InvariantCulture)} liegt nicht in {min}..{max}");
        return f;
    }

    private static IReadOnlyList<IReadOnlyList<NeonPoint>> Icon(JsonElement e, string id)
    {
        if (!e.TryGetProperty("icon", out var icon) || icon.ValueKind != JsonValueKind.Array)
            throw new CardDataException($"{id}: „icon“ fehlt");
        var strokes = new List<IReadOnlyList<NeonPoint>>();
        foreach (var stroke in icon.EnumerateArray())
        {
            var points = new List<NeonPoint>();
            foreach (var p in stroke.EnumerateArray())
            {
                if (p.ValueKind != JsonValueKind.Array || p.GetArrayLength() != 2)
                    throw new CardDataException($"{id}: Symbol-Punkt braucht [x, y]");
                var pt = new NeonPoint(p[0].GetSingle(), p[1].GetSingle());
                if (pt.X < 0 || pt.Y < 0 || pt.X > IconGrid || pt.Y > IconGrid)
                    throw new CardDataException($"{id}: Symbol-Punkt außerhalb 0..{IconGrid}");
                points.Add(pt);
            }
            if (points.Count < 2) throw new CardDataException($"{id}: Linienzug braucht mindestens zwei Punkte");
            strokes.Add(points);
        }
        return strokes;
    }

    private static string Str(JsonElement e, string name, string where)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String)
            throw new CardDataException($"{where}: Text „{name}“ fehlt");
        return v.GetString()!;
    }
}
