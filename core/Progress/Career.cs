using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Progress;

/// <summary>Was das Karrierelevel freischaltet (Konzept 10): Clubs, Türsteher-Stempel, VIP-Kordeln. Rein kosmetisch bzw. inhaltlich.</summary>
public enum UnlockKind
{
    Club,
    Stamp,
    Rope,
}

/// <param name="Level">Ab diesem Karrierelevel frei.</param>
/// <param name="Color">Farbe aus der Palette (Stempel und Kordeln), sonst leer.</param>
public sealed record Unlock(int Level, UnlockKind Kind, string Id, string Color);

/// <summary>
/// Nachtleben-Karrierelevel (Umsetzungsplan 5.6, Konzept 10). Erfahrung gibt es pro Partie: fürs Mitspielen, je Punkt
/// und für den VIP-Titel. Die Kosten je Stufe steigen langsam, damit die ersten Freischaltungen schnell kommen.
/// </summary>
public static class Career
{
    public const int XpPerMatch = 20;
    public const int XpPerPoint = 3;
    public const int XpVip = 15;
    public const int FirstLevelCost = 100;
    public const int LevelCostStep = 25;
    public const string DefaultStamp = "stamp.classic";
    public const string DefaultRope = "rope.red";
    public const string File = "unlocks.json";

    /// <summary>Erfahrung für <paramref name="playerId"/> aus einer beendeten Partie; 0 für eine laufende.</summary>
    public static int MatchXp(MatchState state, string playerId)
    {
        if (!state.Finished || state.Players.FirstOrDefault(p => p.Id == playerId) is not { } me) return 0;
        return XpPerMatch + XpPerPoint * Math.Max(0, me.Score) + (state.Vips.Contains(playerId) ? XpVip : 0);
    }

    /// <summary>Erfahrung, die man von Stufe <paramref name="level"/> zur nächsten braucht.</summary>
    public static int LevelCost(int level) => FirstLevelCost + LevelCostStep * (Math.Max(1, level) - 1);

    /// <summary>Karrierelevel zu einer Gesamterfahrung, ab 1.</summary>
    public static int Level(int xp)
    {
        int level = 1;
        while (xp >= LevelCost(level))
        {
            xp -= LevelCost(level);
            level++;
        }
        return level;
    }

    /// <summary>Erfahrung innerhalb der aktuellen Stufe und was die Stufe kostet (für den Fortschrittsbalken).</summary>
    public static (int Into, int Cost) Progress(int xp)
    {
        int level = 1;
        while (xp >= LevelCost(level))
        {
            xp -= LevelCost(level);
            level++;
        }
        return (xp, LevelCost(level));
    }

    /// <summary>Alles, was bis einschließlich <paramref name="level"/> frei ist.</summary>
    public static IEnumerable<Unlock> UnlockedAt(IEnumerable<Unlock> all, int level) => all.Where(u => u.Level <= level);

    /// <summary>Was genau beim Aufstieg von <paramref name="before"/> auf <paramref name="after"/> neu dazukommt.</summary>
    public static IReadOnlyList<Unlock> NewUnlocks(IEnumerable<Unlock> all, int before, int after) =>
        all.Where(u => u.Level > before && u.Level <= after).OrderBy(u => u.Level).ThenBy(u => u.Kind).ToList();

    /// <summary>Liest <c>game/data/progress/unlocks.json</c>.</summary>
    public static IReadOnlyList<Unlock> ReadUnlocks(string json)
    {
        var file = JsonSerializer.Deserialize<UnlockFile>(json, Options) ?? throw new FormatException("unlocks.json ist leer");
        return file.Unlocks.Select(u => new Unlock(u.Level, Enum.Parse<UnlockKind>(u.Kind, ignoreCase: true), u.Id, u.Color ?? "")).ToList();
    }

    /// <summary>Fehler in der Freischalt-Liste: doppelte IDs, Stufe unter 1, unbekannte Clubs, Farben außerhalb der Palette, fehlende Standards.</summary>
    public static IReadOnlyList<string> Check(IReadOnlyList<Unlock> unlocks, IEnumerable<string> clubIds, IEnumerable<string> palette)
    {
        var errors = new List<string>();
        var clubs = clubIds.ToHashSet();
        var colors = palette.Select(p => p.Trim().ToLowerInvariant()).Where(p => p.Length == 6).ToHashSet();
        foreach (var dup in unlocks.GroupBy(u => u.Id).Where(g => g.Count() > 1)) errors.Add($"{dup.Key}: doppelt");
        foreach (var u in unlocks)
        {
            if (u.Level < 1) errors.Add($"{u.Id}: Stufe {u.Level} < 1");
            if (u.Kind == UnlockKind.Club && !clubs.Contains(u.Id)) errors.Add($"{u.Id}: Club unbekannt");
            if (u.Kind != UnlockKind.Club && !colors.Contains(u.Color.ToLowerInvariant())) errors.Add($"{u.Id}: Farbe {u.Color} nicht in der Palette");
        }
        foreach (var start in new[] { DefaultStamp, DefaultRope })
            if (!unlocks.Any(u => u.Id == start && u.Level == 1)) errors.Add($"{start}: fehlt oder nicht ab Stufe 1");
        return errors;
    }

    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private sealed record UnlockFile(List<UnlockEntry> Unlocks);

    private sealed record UnlockEntry(int Level, string Kind, string Id, string? Color);
}

/// <summary>Gespeicherter Stand des eigenen Karrierelevels (im Spiel <c>user://career.json</c>).</summary>
public sealed class CareerProfile
{
    public int Xp { get; set; }
    public int Matches { get; set; }
    public int Vips { get; set; }
    public string Stamp { get; set; } = Career.DefaultStamp;
    public string Rope { get; set; } = Career.DefaultRope;

    /// <summary>Zuletzt verbuchte Partie (<see cref="MatchState.MatchId"/>).</summary>
    public string? LastMatch { get; set; }

    public int Level => Career.Level(Xp);

    /// <summary>
    /// Partie verbuchen; gibt die Stufe vorher und nachher zurück. Dieselbe Partie zählt nur einmal: Wer nach dem Ende neu
    /// beitritt, bekommt das Ergebnis vom Host noch einmal geschickt.
    /// </summary>
    public (int Before, int After) AddMatch(MatchState state, string playerId)
    {
        int before = Level;
        int xp = Career.MatchXp(state, playerId);
        if (xp == 0 || (state.MatchId is not null && state.MatchId == LastMatch)) return (before, before);
        LastMatch = state.MatchId;
        Xp += xp;
        Matches++;
        if (state.Vips.Contains(playerId)) Vips++;
        return (before, Level);
    }

    /// <summary>Stempel bzw. Kordel wählen; nur was frei ist, sonst bleibt die alte Wahl.</summary>
    public bool Choose(IEnumerable<Unlock> all, string id)
    {
        var unlock = Career.UnlockedAt(all, Level).FirstOrDefault(u => u.Id == id);
        if (unlock is null) return false;
        if (unlock.Kind == UnlockKind.Stamp) Stamp = id;
        else if (unlock.Kind == UnlockKind.Rope) Rope = id;
        else return false;
        return true;
    }

    public string ToJson() => JsonSerializer.Serialize(this, Career.Options);

    /// <summary>Liest den Stand; kaputte oder leere Dateien ergeben einen frischen Stand statt eines Absturzes.</summary>
    public static CareerProfile FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new CareerProfile();
        try
        {
            var p = JsonSerializer.Deserialize<CareerProfile>(json, Career.Options) ?? new CareerProfile();
            p.Xp = Math.Max(0, p.Xp);
            return p;
        }
        catch (JsonException)
        {
            return new CareerProfile();
        }
    }
}
