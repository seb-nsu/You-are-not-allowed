using Godot;
using KommstHierNichtRein.Core.Cards;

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

    private static string Read(string relativePath)
    {
        var path = Root + relativePath;
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file is null) throw new CardDataException($"{path}: nicht lesbar ({FileAccess.GetOpenError()})");
        return file.GetAsText();
    }
}
