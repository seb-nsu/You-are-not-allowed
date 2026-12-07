using System.Text.Json;
using System.Text.Json.Serialization;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>Liest Deck-Dateien (JSON). Ohne Dateizugriff, damit Godot, Tests und Workshop-Decks denselben Weg nutzen.</summary>
public static class DeckLoader
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>Wirft <see cref="JsonException"/> bei kaputtem JSON oder unbekannter Deck-Art.</summary>
    public static DeckFile Parse(string json) =>
        JsonSerializer.Deserialize<DeckFile>(json, Options) ?? throw new JsonException("Leere Deck-Datei");
}
