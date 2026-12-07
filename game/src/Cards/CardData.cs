using Godot;
using System.Collections.Generic;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.Cards;

/// <summary>
/// Lädt die Kartendaten aus <c>res://data/</c> (Decks und Clubs) über den Kern. Die JSON-Dateien sind keine
/// Godot-Ressourcen; damit sie im Export landen, stehen sie im <c>include_filter</c> von <c>export_presets.cfg</c>.
/// </summary>
public static class CardData
{
    public const string Root = "res://data/";

    /// <summary>Lädt alle Stapel; wirft <see cref="CardDataException"/> mit Datei und Karten-ID bei Fehlern.</summary>
    public static DeckSet Load() => DeckSet.Load(Read);

    /// <summary>
    /// Lighting-Presets der Clubs aus <c>clubs/looks.json</c> (3.4). Fehlt die Datei oder ist sie kaputt, bleibt die
    /// Straße beim Ersatz-Look; der Fehler steht im Log.
    /// </summary>
    public static IReadOnlyDictionary<string, ClubLook> LoadLooks()
    {
        try
        {
            return ClubLooks.Read(Read("clubs/" + ClubLooks.File));
        }
        catch (CardDataException e)
        {
            GD.PushWarning(e.Message);
            return new Dictionary<string, ClubLook>();
        }
    }

    internal static string Read(string relativePath)
    {
        var path = Root + relativePath;
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file is null) throw new CardDataException($"{path}: nicht lesbar ({FileAccess.GetOpenError()})");
        return file.GetAsText();
    }
}
