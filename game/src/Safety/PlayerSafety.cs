using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Net;
using Steamworks;

namespace KommstHierNichtRein.Safety;

/// <summary>
/// Schutz in öffentlichen Lobbys (Konzept 9, Umsetzungsplan 3.8), Teil auf diesem Rechner: Stummschalten wirkt nur
/// hier und gilt für die laufende Sitzung. Melden schreibt eine Notiz nach <c>user://meldungen/</c> und öffnet das
/// Steam-Profil des Spielers im Overlay; dort sitzt die Steam-eigene Melde- und Blockierfunktion. Ein eigener
/// Melde-Server wäre laufende Kosten (wie E-12).
/// </summary>
public static class PlayerSafety
{
    public const string ReportDir = "user://meldungen";
    private static readonly HashSet<string> Muted = new();

    public static event Action? Changed;

    public static bool IsMuted(string playerId) => Muted.Contains(playerId);

    public static void SetMuted(string playerId, bool muted)
    {
        if (muted ? Muted.Add(playerId) : Muted.Remove(playerId)) Changed?.Invoke();
    }

    public static void ToggleMute(string playerId) => SetMuted(playerId, !IsMuted(playerId));

    /// <summary>Schreibt die Meldung und öffnet das Steam-Profil. Gibt den Pfad der Notiz zurück.</summary>
    public static string Report(string playerId, string name, string context)
    {
        DirAccess.MakeDirRecursiveAbsolute(ReportDir);
        string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string path = $"{ReportDir}/{stamp}_{Sanitize(playerId)}.txt";
        using (var file = FileAccess.Open(path, FileAccess.ModeFlags.Write))
        {
            file?.StoreString($"Meldung {DateTime.Now:yyyy-MM-dd HH:mm:ss}\nSpieler: {name}\nID: {playerId}\n" +
                              $"Profil: https://steamcommunity.com/profiles/{playerId}\nLage: {context}\n");
        }
        GD.Print($"MELDUNG: {name} ({playerId}) -> {ProjectSettings.GlobalizePath(path)}");
        if (SteamService.Available && ulong.TryParse(playerId, out var steamId))
            SteamFriends.ActivateGameOverlayToUser("steamid", new CSteamID(steamId));
        return path;
    }

    private static string Sanitize(string id)
    {
        var chars = id.ToCharArray();
        for (int i = 0; i < chars.Length; i++) if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
        return new string(chars);
    }

    /// <summary>Nur für Tests.</summary>
    public static void Reset() => Muted.Clear();
}
