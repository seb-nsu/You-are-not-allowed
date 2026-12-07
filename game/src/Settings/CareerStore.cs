using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Progress;

namespace KommstHierNichtRein.Settings;

/// <summary>
/// Eigenes Karrierelevel (5.6) in <c>user://career.json</c>, Freischaltungen aus <c>data/progress/unlocks.json</c>.
/// <c>--career-xp=N</c> setzt die Erfahrung für diesen Start (Tests, Screenshots), ohne die Datei zu ändern.
/// </summary>
public static class CareerStore
{
    private const string Path = "user://career.json";
    private static CareerProfile? _profile;
    private static IReadOnlyList<Unlock>? _unlocks;
    private static bool _temporary;

    public static CareerProfile Profile
    {
        get
        {
            if (_profile is not null) return _profile;
            using var file = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
            _profile = CareerProfile.FromJson(file?.GetAsText());
            var arg = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--career-xp="));
            if (arg is not null && int.TryParse(arg["--career-xp=".Length..], out int xp))
            {
                _profile.Xp = xp;
                _temporary = true;
            }
            return _profile;
        }
    }

    public static IReadOnlyList<Unlock> Unlocks
    {
        get
        {
            if (_unlocks is not null) return _unlocks;
            try
            {
                _unlocks = Career.ReadUnlocks(Cards.CardData.Read("progress/" + Career.File));
            }
            catch (System.Exception e)
            {
                GD.PushWarning("Freischaltungen nicht lesbar: " + e.Message);
                _unlocks = System.Array.Empty<Unlock>();
            }
            return _unlocks;
        }
    }

    /// <summary>Clubs, die zusätzlich zu den Startclubs in die Rotation dürfen.</summary>
    public static IReadOnlyList<string> UnlockedClubs() =>
        Career.UnlockedAt(Unlocks, Profile.Level).Where(u => u.Kind == UnlockKind.Club).Select(u => u.Id).ToList();

    /// <summary>Farbe eines Stempels oder einer Kordel (Hex ohne „#“), sonst die des Standards.</summary>
    public static Color ColorOf(string? id, string fallbackId)
    {
        var unlock = Unlocks.FirstOrDefault(u => u.Id == (id ?? fallbackId)) ?? Unlocks.FirstOrDefault(u => u.Id == fallbackId);
        return unlock is null ? Colors.Red : Color.FromHtml(unlock.Color);
    }

    /// <summary>Partie verbuchen und speichern; gibt neue Freischaltungen zurück.</summary>
    public static (int Before, int After, IReadOnlyList<Unlock> New) AddMatch(MatchState state, string playerId)
    {
        var (before, after) = Profile.AddMatch(state, playerId);
        Save();
        return (before, after, Career.NewUnlocks(Unlocks, before, after));
    }

    public static bool Choose(string id)
    {
        if (!Profile.Choose(Unlocks, id)) return false;
        Save();
        return true;
    }

    private static void Save()
    {
        if (_temporary) return;
        using var file = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        file?.StoreString(Profile.ToJson());
    }
}
