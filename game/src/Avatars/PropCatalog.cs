using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Liste der Figuren-Props aus <c>res://data/props/props.json</c> (Umsetzungsplan 3.2): je Prop Art (<c>hat</c>,
/// <c>glasses</c>, <c>accessory</c>, <c>body</c>), Slot und Namen DE/EN. Der Slot sagt, wo das Modell hängt: an einem Socket
/// des Gast-Grundkörpers (<c>hat_socket</c>, <c>glasses_socket</c>, <c>hand_socket</c>) oder bei <c>body</c> an der
/// Wurzel des Gast-Modells. Fehlt die Datei oder ein Eintrag, gilt der Standard-Slot der Art.
/// </summary>
public static class PropCatalog
{
    public const string Path = "res://data/props/props.json";
    public const string BodySlot = "body";
    /// <summary>Slot der Grundkörper (Art <c>body</c>): Sie ersetzen den Gast an der Wurzel der Figur.</summary>
    public const string RootSlot = "root";

    public sealed record Entry(string Id, string Kind, string Slot, string NameDe, string NameEn);

    private static Dictionary<(string Kind, string Id), Entry>? _entries;

    /// <summary>Alle Props aus der Datei (leer, wenn sie fehlt oder nicht lesbar ist).</summary>
    public static IReadOnlyCollection<Entry> All => Entries.Values;

    /// <summary>Slot für ein Prop; ohne Eintrag der Standard-Slot der Art.</summary>
    public static string SlotOf(string kind, string id) =>
        Entries.TryGetValue((kind, id), out var entry) ? entry.Slot : DefaultSlot(kind);

    public static string DefaultSlot(string kind) => kind switch
    {
        "hat" => "hat_socket",
        "glasses" => "glasses_socket",
        "body" => RootSlot,
        _ => "hand_socket",
    };

    /// <summary>Dateiname ohne Endung, z. B. <c>accessory_cape</c>.</summary>
    public static string ModelName(string kind, string id) => kind + "_" + id;

    private static Dictionary<(string, string), Entry> Entries => _entries ??= Read();

    private static Dictionary<(string, string), Entry> Read()
    {
        var result = new Dictionary<(string, string), Entry>();
        using var file = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
        if (file is null)
        {
            GD.PushWarning($"{Path}: nicht lesbar ({FileAccess.GetOpenError()}), Props hängen am Standard-Slot");
            return result;
        }
        try
        {
            using var doc = JsonDocument.Parse(file.GetAsText());
            foreach (var p in doc.RootElement.GetProperty("props").EnumerateArray())
            {
                var name = p.GetProperty("name");
                var entry = new Entry(p.GetProperty("id").GetString()!, p.GetProperty("kind").GetString()!,
                    p.GetProperty("slot").GetString()!, name.GetProperty("de").GetString()!, name.GetProperty("en").GetString()!);
                result[(entry.Kind, entry.Id)] = entry;
            }
        }
        catch (JsonException e)
        {
            GD.PushWarning($"{Path}: {e.Message}");
        }
        catch (KeyNotFoundException e)
        {
            GD.PushWarning($"{Path}: {e.Message}");
        }
        return result;
    }
}
