using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Workshop;

namespace KommstHierNichtRein.Settings;

/// <summary>
/// Eigene Kartenpakete (Workshop 5.3) in <c>user://decks/&lt;id&gt;.json</c>; welche der Host in die Lobby mitnimmt,
/// steht in <c>user://decks/active.json</c>. Abonnierte Workshop-Pakete kommen über <see cref="Net.SteamWorkshop"/> dazu.
/// </summary>
public static class WorkshopStore
{
    public const string Folder = "user://decks";
    private const string ActiveFile = Folder + "/active.json";

    /// <summary>Alle eigenen Pakete, nach Titel.</summary>
    public static IReadOnlyList<PackDraft> All()
    {
        var list = new List<PackDraft>();
        using var dir = DirAccess.Open(Folder);
        if (dir is null) return list;
        foreach (var file in dir.GetFiles().Where(f => f.EndsWith(".json") && f != "active.json"))
        {
            try
            {
                list.Add(PackDraft.FromJson(Read($"{Folder}/{file}")));
            }
            catch (CardDataException e)
            {
                GD.PushWarning($"{file}: {e.Message}");
            }
        }
        return list.OrderBy(p => p.Title).ToList();
    }

    public static void Save(PackDraft pack)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        using var file = FileAccess.Open($"{Folder}/{pack.Id}.json", FileAccess.ModeFlags.Write);
        file?.StoreString(pack.ToJson());
    }

    public static void Delete(string id)
    {
        DirAccess.RemoveAbsolute($"{Folder}/{id}.json");
        SetActive(id, false);
    }

    public static IReadOnlyCollection<string> Active()
    {
        string json = Read(ActiveFile);
        if (json.Length == 0) return new HashSet<string>();
        var parsed = Json.ParseString(json);
        return parsed.VariantType == Variant.Type.Array ? parsed.AsStringArray().ToHashSet() : new HashSet<string>();
    }

    public static void SetActive(string id, bool active)
    {
        var set = Active().ToHashSet();
        if (active) set.Add(id); else set.Remove(id);
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        using var file = FileAccess.Open(ActiveFile, FileAccess.ModeFlags.Write);
        file?.StoreString(Json.Stringify(new Godot.Collections.Array(set.OrderBy(x => x).Select(x => Variant.From(x)))));
    }

    /// <summary>JSON der aktiven eigenen und aller abonnierten Pakete, kompakt für die Lobby.</summary>
    public static IReadOnlyList<string> ActiveJsons()
    {
        var active = Active();
        return All().Where(p => active.Contains(p.Id)).Select(p => p.ToJson(indented: false))
            .Concat(Net.SteamWorkshop.SubscribedJsons()).ToList();
    }

    private static string Read(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file?.GetAsText() ?? "";
    }
}
