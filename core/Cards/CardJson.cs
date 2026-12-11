using System;
using System.Collections.Generic;
using System.Text.Json;
using KommstHierNichtRein.Core.Clubs;

namespace KommstHierNichtRein.Core.Cards;

/// <summary>Fehler in Kartendaten, mit Datei bzw. Karten-ID im Text.</summary>
public sealed class CardDataException : Exception
{
    public CardDataException(string message) : base(message) { }

    public CardDataException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Liest die Kartendaten aus <c>game/data/decks/*.json</c> und <c>game/data/clubs/clubs.json</c> (Format in
/// <c>docs/cards/FORMAT.md</c>). Prüft den Aufbau, so weit das Spiel ihn braucht; Stil, Längen und Duplikate prüft
/// <c>tools/karten_linter.py</c>. Enginefrei: Das Spiel reicht nur den Dateiinhalt herein.
/// </summary>
public static class CardJson
{
    /// <summary>Dateiname (ohne Ordner) je Kartentyp bzw. für Clubs und Tags.</summary>
    public static readonly IReadOnlyDictionary<CardKind, string> DeckFiles = new Dictionary<CardKind, string>
    {
        [CardKind.Role] = "roles.json",
        [CardKind.Excuse] = "excuses.json",
        [CardKind.SecretGoal] = "secret_goals.json",
        [CardKind.BouncerOrder] = "bouncer_orders.json",
        [CardKind.Joker] = "jokers.json",
    };

    public const string TagsFile = "tags.json";
    public const string ClubsFile = "clubs.json";

    private static readonly IReadOnlyDictionary<CardKind, string> DeckNames = new Dictionary<CardKind, string>
    {
        [CardKind.Role] = "roles",
        [CardKind.Excuse] = "excuses",
        [CardKind.SecretGoal] = "secret_goals",
        [CardKind.BouncerOrder] = "bouncer_orders",
        [CardKind.Joker] = "jokers",
    };

    private static readonly IReadOnlyDictionary<string, JokerEffect> Effects = new Dictionary<string, JokerEffect>
    {
        ["bribe"] = JokerEffect.Bribe,
        ["know_the_boss"] = JokerEffect.KnowTheBoss,
        ["cut_in_line"] = JokerEffect.CutInLine,
        ["identity_theft"] = JokerEffect.IdentityTheft,
        ["raid"] = JokerEffect.Raid,
        ["silent_film"] = JokerEffect.SilentFilm,
        ["slow_motion"] = JokerEffect.SlowMotion,
        ["second_chance"] = JokerEffect.SecondChance,
    };

    /// <summary>Erlaubte Prop-Sockets einer Rollenkarte (Konzept 13.1).</summary>
    public static readonly IReadOnlyList<string> PropSlots = new[] { "body", "hat", "glasses", "accessory" };

    public static IReadOnlyList<RoleCard> ReadRoles(string json) =>
        ReadDeck(json, CardKind.Role, (card, id) => new RoleCard(
            id,
            Text(card, "text", id),
            Strings(card, "tags", id),
            Props(card, id),
            StreamSafe(card, id)));

    public static IReadOnlyList<ExcuseCard> ReadExcuses(string json) =>
        ReadDeck(json, CardKind.Excuse, (card, id) => new ExcuseCard(
            id,
            Text(card, "text", id),
            Emergency(card, id),
            StreamSafe(card, id)));

    public static IReadOnlyList<SecretGoalCard> ReadSecretGoals(string json) =>
        ReadDeck(json, CardKind.SecretGoal, (card, id) => new SecretGoalCard(id, Text(card, "text", id), StreamSafe(card, id)));

    public static IReadOnlyList<BouncerOrderCard> ReadBouncerOrders(string json) =>
        ReadDeck(json, CardKind.BouncerOrder, (card, id) => new BouncerOrderCard(
            id,
            Rule(card, "ban", id),
            Rule(card, "duty", id),
            OptionalStrings(card, "tags", id),
            StreamSafe(card, id)));

    public static IReadOnlyList<JokerCard> ReadJokers(string json) =>
        ReadDeck(json, CardKind.Joker, (card, id) =>
        {
            var effect = String(card, "effect", id);
            if (!Effects.TryGetValue(effect, out var value)) throw new CardDataException($"{id}: unbekannte Wirkung „{effect}“");
            return new JokerCard(id, Text(card, "title", id), Text(card, "text", id), value, StreamSafe(card, id));
        });

    /// <summary>Liest <c>clubs.json</c>: <c>{"clubs": [{"id", "name", "rule", "excludes_order_tags", "prototype"}]}</c>.</summary>
    public static IReadOnlyList<Club> ReadClubs(string json)
    {
        using var doc = Parse(json, ClubsFile);
        var list = new List<Club>();
        foreach (var club in Array(doc.RootElement, "clubs", ClubsFile).EnumerateArray())
        {
            var id = String(club, "id", ClubsFile);
            if (!id.StartsWith("club.", StringComparison.Ordinal)) throw new CardDataException($"{id}: Club-IDs beginnen mit „club.“");
            list.Add(new Club(
                id,
                Text(club, "name", id),
                Text(club, "rule", id),
                OptionalStrings(club, "excludes_order_tags", id),
                club.TryGetProperty("prototype", out var p) && p.ValueKind == JsonValueKind.True,
                club.TryGetProperty("codewords", out var words) && words.ValueKind == JsonValueKind.Array
                    ? Codewords(words, id)
                    : null));
        }
        return list;
    }

    /// <summary>Tag-Verzeichnis aus <c>tags.json</c>: Rollen-Tags und Auftrags-Tags mit deutscher Erklärung.</summary>
    public static TagCatalog ReadTags(string json)
    {
        using var doc = Parse(json, TagsFile);
        return new TagCatalog(Keys(doc.RootElement, "role_tags"), Keys(doc.RootElement, "order_tags"));
    }

    private static HashSet<string> Keys(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var obj) || obj.ValueKind != JsonValueKind.Object)
            throw new CardDataException($"{TagsFile}: Objekt „{name}“ fehlt");
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var prop in obj.EnumerateObject()) keys.Add(prop.Name);
        return keys;
    }

    private static List<T> ReadDeck<T>(string json, CardKind kind, Func<JsonElement, string, T> read) where T : Card
    {
        var file = DeckFiles[kind];
        using var doc = Parse(json, file);
        var deck = String(doc.RootElement, "deck", file);
        if (deck != DeckNames[kind]) throw new CardDataException($"{file}: „deck“ ist „{deck}“, erwartet „{DeckNames[kind]}“");

        var prefix = DeckNames[kind] switch
        {
            "roles" => "role.",
            "excuses" => "excuse.",
            "secret_goals" => "goal.",
            "bouncer_orders" => "order.",
            _ => "joker.",
        };
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var list = new List<T>();
        foreach (var card in Array(doc.RootElement, "cards", file).EnumerateArray())
        {
            var id = String(card, "id", file);
            if (!id.StartsWith(prefix, StringComparison.Ordinal)) throw new CardDataException($"{id}: IDs in {file} beginnen mit „{prefix}“");
            if (!ids.Add(id)) throw new CardDataException($"{id}: doppelte ID in {file}");
            list.Add(read(card, id));
        }
        if (list.Count == 0) throw new CardDataException($"{file}: keine Karten");
        return list;
    }

    private static JsonDocument Parse(string json, string file)
    {
        try
        {
            return JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = false });
        }
        catch (JsonException e)
        {
            throw new CardDataException($"{file}: kein gültiges JSON ({e.Message})", e);
        }
    }

    private static JsonElement Array(JsonElement obj, string name, string where)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
            throw new CardDataException($"{where}: Liste „{name}“ fehlt");
        return value;
    }

    private static string String(JsonElement obj, string name, string where)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
            throw new CardDataException($"{where}: Text „{name}“ fehlt oder ist leer");
        return value.GetString()!;
    }

    private static List<LocalizedText> Codewords(JsonElement words, string id)
    {
        var list = new List<LocalizedText>();
        int i = 0;
        foreach (var w in words.EnumerateArray())
        {
            string where = $"{id}.codewords[{i++}]";
            if (w.ValueKind != JsonValueKind.Object) throw new CardDataException($"{where}: Objekt mit de und en erwartet");
            list.Add(new LocalizedText(String(w, "de", where), String(w, "en", where)));
        }
        return list;
    }

    private static LocalizedText Text(JsonElement obj, string name, string id)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
            throw new CardDataException($"{id}: „{name}“ fehlt (Objekt mit de und en)");
        return new LocalizedText(String(value, "de", $"{id}.{name}"), String(value, "en", $"{id}.{name}"));
    }

    private static bool StreamSafe(JsonElement card, string id)
    {
        if (!card.TryGetProperty("stream_safe", out var value) || (value.ValueKind != JsonValueKind.True && value.ValueKind != JsonValueKind.False))
            throw new CardDataException($"{id}: „stream_safe“ fehlt (true oder false)");
        return value.GetBoolean();
    }

    private static IReadOnlyList<string> Strings(JsonElement obj, string name, string id)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
            throw new CardDataException($"{id}: Liste „{name}“ fehlt");
        var list = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
                throw new CardDataException($"{id}: „{name}“ enthält einen leeren oder falschen Eintrag");
            list.Add(item.GetString()!);
        }
        return list;
    }

    private static IReadOnlyList<string> OptionalStrings(JsonElement obj, string name, string id) =>
        obj.TryGetProperty(name, out _) ? Strings(obj, name, id) : System.Array.Empty<string>();

    private static IReadOnlyDictionary<string, string> Props(JsonElement card, string id)
    {
        var props = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!card.TryGetProperty("props", out var value)) return props;
        if (value.ValueKind != JsonValueKind.Object) throw new CardDataException($"{id}: „props“ ist kein Objekt");
        foreach (var prop in value.EnumerateObject())
        {
            if (!((IList<string>)PropSlots).Contains(prop.Name)) throw new CardDataException($"{id}: unbekannter Prop-Socket „{prop.Name}“");
            if (prop.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(prop.Value.GetString()))
                throw new CardDataException($"{id}: Prop „{prop.Name}“ ist leer");
            props[prop.Name] = prop.Value.GetString()!;
        }
        return props;
    }

    private static IReadOnlyList<LocalizedText> Emergency(JsonElement card, string id)
    {
        if (!card.TryGetProperty("emergency", out var value) || value.ValueKind != JsonValueKind.Object)
            throw new CardDataException($"{id}: „emergency“ fehlt (Objekt mit de und en)");
        var de = Strings(value, "de", id);
        var en = Strings(value, "en", id);
        if (de.Count != ExcuseCard.EmergencyCount || en.Count != ExcuseCard.EmergencyCount)
            throw new CardDataException($"{id}: genau {ExcuseCard.EmergencyCount} Notfall-Stichworte je Sprache nötig");
        var list = new List<LocalizedText>();
        for (int i = 0; i < ExcuseCard.EmergencyCount; i++) list.Add(new LocalizedText(de[i], en[i]));
        return list;
    }

    private static OrderRule Rule(JsonElement card, string name, string id)
    {
        if (!card.TryGetProperty(name, out var rule) || rule.ValueKind != JsonValueKind.Object)
            throw new CardDataException($"{id}: Regel „{name}“ fehlt");
        var where = $"{id}.{name}";
        var check = String(rule, "check", where);
        return check switch
        {
            "tag" => new OrderRule(Text(rule, "text", where), RuleCheck.Tag, String(rule, "tag", where)),
            "group" => new OrderRule(Text(rule, "text", where), RuleCheck.Group, null),
            _ => throw new CardDataException($"{where}: „check“ ist „{check}“, erlaubt sind tag und group"),
        };
    }
}

/// <summary>Bekannte Tags: Rollen-Tags (Merkmale für automatische Regeln) und Auftrags-Tags (für Club-Ausschlüsse).</summary>
public sealed record TagCatalog(IReadOnlySet<string> RoleTags, IReadOnlySet<string> OrderTags);
