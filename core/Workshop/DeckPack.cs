using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.Core.Workshop;

/// <summary>Text einer Karte in beiden Sprachen, wie in den Deck-Dateien.</summary>
public sealed class DraftText
{
    public string De { get; set; } = "";
    public string En { get; set; } = "";
}

public sealed class DraftRole
{
    public string Id { get; set; } = "";
    public DraftText Text { get; set; } = new();
    public List<string> Tags { get; set; } = new();
    public bool StreamSafe { get; set; } = true;
}

public sealed class DraftEmergency
{
    public List<string> De { get; set; } = new();
    public List<string> En { get; set; } = new();
}

public sealed class DraftExcuse
{
    public string Id { get; set; } = "";
    public DraftText Text { get; set; } = new();
    public DraftEmergency Emergency { get; set; } = new();
    public bool StreamSafe { get; set; } = true;
}

public sealed class DraftGoal
{
    public string Id { get; set; } = "";
    public DraftText Text { get; set; } = new();
    public bool StreamSafe { get; set; } = true;
}

/// <summary>
/// Eigenes Kartenpaket aus dem In-Game-Deck-Editor (Umsetzungsplan 5.3, Konzept 13.4): Rollen, Ausreden und
/// Geheimziele im Format der Deck-Dateien (<c>docs/cards/FORMAT.md</c>). Aufträge und Joker bleiben beim Grunddeck,
/// weil sie Spielregeln tragen. Gespeichert als JSON; der Host schickt aktive Pakete beim Start an die Lobby.
/// Später lädt der Editor dieselbe Datei über <c>SteamUGC</c> in den Workshop (braucht die eigene App-ID).
/// </summary>
public sealed class PackDraft
{
    public const int FormatVersion = 1;
    /// <summary>Höchstgröße eines Pakets als JSON, damit es in einer Nachricht an die Lobby passt.</summary>
    public const int MaxBytes = 64 * 1024;
    public const int MaxCardsPerKind = 150;
    /// <summary>Längen wie im Karten-Linter (<c>tools/karten_linter.py</c>, <c>MAX_LEN</c>).</summary>
    public const int MaxRole = 52, MaxExcuse = 64, MaxEmergency = 50, MaxGoal = 80, MaxTitle = 40, MaxAuthor = 32;

    public int Workshop { get; set; } = FormatVersion;
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public List<DraftRole> Roles { get; set; } = new();
    public List<DraftExcuse> Excuses { get; set; } = new();
    public List<DraftGoal> SecretGoals { get; set; } = new();

    public int CardCount => Roles.Count + Excuses.Count + SecretGoals.Count;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions Compact = new(Options) { WriteIndented = false };

    public string ToJson(bool indented = true) => JsonSerializer.Serialize(this, indented ? Options : Compact);

    public static PackDraft FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<PackDraft>(json, Options) ?? throw new CardDataException("Paket ist leer");
        }
        catch (JsonException e)
        {
            throw new CardDataException($"Paket: kein gültiges JSON ({e.Message})", e);
        }
    }

    /// <summary>Neues Paket mit einer ID aus dem Titel und einer Zufallszahl, damit zwei „Mein Deck“ sich nicht stören.</summary>
    public static PackDraft Create(string title, string author, int nonce) => new()
    {
        Id = $"{Slug(title, 20)}_{Math.Abs(nonce % 100000):00000}",
        Title = title.Trim(),
        Author = author.Trim(),
    };

    public DraftRole AddRole(string de, string en, IEnumerable<string> tags, bool streamSafe)
    {
        var card = new DraftRole { Id = NewId("role", en.Length > 0 ? en : de), Text = new DraftText { De = de.Trim(), En = en.Trim() }, Tags = tags.ToList(), StreamSafe = streamSafe };
        Roles.Add(card);
        return card;
    }

    public DraftExcuse AddExcuse(string de, string en, IEnumerable<string> emergencyDe, IEnumerable<string> emergencyEn, bool streamSafe)
    {
        var card = new DraftExcuse
        {
            Id = NewId("excuse", en.Length > 0 ? en : de),
            Text = new DraftText { De = de.Trim(), En = en.Trim() },
            Emergency = new DraftEmergency { De = emergencyDe.Select(s => s.Trim()).ToList(), En = emergencyEn.Select(s => s.Trim()).ToList() },
            StreamSafe = streamSafe,
        };
        Excuses.Add(card);
        return card;
    }

    public DraftGoal AddGoal(string de, string en, bool streamSafe)
    {
        var card = new DraftGoal { Id = NewId("goal", en.Length > 0 ? en : de), Text = new DraftText { De = de.Trim(), En = en.Trim() }, StreamSafe = streamSafe };
        SecretGoals.Add(card);
        return card;
    }

    /// <summary>Karte mit dieser ID entfernen, egal welcher Art.</summary>
    public bool Remove(string id) =>
        Roles.RemoveAll(c => c.Id == id) + Excuses.RemoveAll(c => c.Id == id) + SecretGoals.RemoveAll(c => c.Id == id) > 0;

    private string NewId(string prefix, string text)
    {
        var all = Roles.Select(c => c.Id).Concat(Excuses.Select(c => c.Id)).Concat(SecretGoals.Select(c => c.Id)).ToHashSet();
        string stem = $"{prefix}.{Slug(text, 28)}";
        string id = stem;
        for (int i = 2; all.Contains(id); i++) id = $"{stem}_{i}";
        return id;
    }

    /// <summary>Kleinbuchstaben, Ziffern und „_“; Umlaute ausgeschrieben.</summary>
    public static string Slug(string text, int max)
    {
        var sb = new StringBuilder();
        foreach (char raw in text.Trim().ToLowerInvariant())
        {
            string c = raw switch { 'ä' => "ae", 'ö' => "oe", 'ü' => "ue", 'ß' => "ss", _ => raw.ToString() };
            foreach (char ch in c)
            {
                if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(ch);
                else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
            }
        }
        string slug = sb.ToString().Trim('_');
        if (slug.Length > max) slug = slug[..max].TrimEnd('_');
        return slug.Length == 0 ? "karte" : slug;
    }

    private static bool ValidId(string id, string prefix) =>
        id.StartsWith(prefix + ".", StringComparison.Ordinal) && id.Length > prefix.Length + 1
        && id[(prefix.Length + 1)..].All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');

    /// <summary>Was am Paket nicht stimmt; leer heißt spielbar. <paramref name="roleTags"/> aus <c>tags.json</c>.</summary>
    public IReadOnlyList<string> Check(IReadOnlyCollection<string> roleTags)
    {
        var errors = new List<string>();
        if (Workshop != FormatVersion) errors.Add($"Paketformat {Workshop} unbekannt");
        if (Id.Length is < 3 or > 40 || !Id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_')) errors.Add("Paket-ID: 3 bis 40 Zeichen a–z, 0–9, _");
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > MaxTitle) errors.Add($"Titel: 1 bis {MaxTitle} Zeichen");
        if (Author.Length > MaxAuthor) errors.Add($"Autor: höchstens {MaxAuthor} Zeichen");
        if (CardCount == 0) errors.Add("Das Paket hat noch keine Karten");
        foreach (var (kind, count) in new[] { ("Rollen", Roles.Count), ("Ausreden", Excuses.Count), ("Geheimziele", SecretGoals.Count) })
            if (count > MaxCardsPerKind) errors.Add($"{kind}: höchstens {MaxCardsPerKind}");
        foreach (var dup in Roles.Select(c => c.Id).Concat(Excuses.Select(c => c.Id)).Concat(SecretGoals.Select(c => c.Id)).GroupBy(x => x).Where(g => g.Count() > 1))
            errors.Add($"{dup.Key}: doppelte ID");

        foreach (var r in Roles)
        {
            if (!ValidId(r.Id, "role")) errors.Add($"{r.Id}: ID muss mit „role.“ beginnen (a–z, 0–9, _)");
            CheckText(errors, r.Id, r.Text, MaxRole);
            foreach (var tag in r.Tags.Where(t => !roleTags.Contains(t))) errors.Add($"{r.Id}: Tag „{tag}“ unbekannt");
        }
        foreach (var e in Excuses)
        {
            if (!ValidId(e.Id, "excuse")) errors.Add($"{e.Id}: ID muss mit „excuse.“ beginnen (a–z, 0–9, _)");
            CheckText(errors, e.Id, e.Text, MaxExcuse);
            if (e.Emergency.De.Count != ExcuseCard.EmergencyCount || e.Emergency.En.Count != ExcuseCard.EmergencyCount)
                errors.Add($"{e.Id}: genau {ExcuseCard.EmergencyCount} Notfall-Stichworte je Sprache");
            foreach (var cue in e.Emergency.De.Concat(e.Emergency.En))
                if (string.IsNullOrWhiteSpace(cue) || cue.Length > MaxEmergency) errors.Add($"{e.Id}: Stichwort leer oder länger als {MaxEmergency} Zeichen");
        }
        foreach (var g in SecretGoals)
        {
            if (!ValidId(g.Id, "goal")) errors.Add($"{g.Id}: ID muss mit „goal.“ beginnen (a–z, 0–9, _)");
            CheckText(errors, g.Id, g.Text, MaxGoal);
        }
        if (Encoding.UTF8.GetByteCount(ToJson(indented: false)) > MaxBytes) errors.Add($"Paket größer als {MaxBytes / 1024} KB");
        return errors;
    }

    private static void CheckText(List<string> errors, string id, DraftText text, int max)
    {
        foreach (var (lang, value) in new[] { ("de", text.De), ("en", text.En) })
        {
            if (string.IsNullOrWhiteSpace(value)) errors.Add($"{id}: Text {lang} fehlt");
            else if (value.Length > max) errors.Add($"{id}: Text {lang} länger als {max} Zeichen");
        }
    }

    /// <summary>
    /// Spielbare Karten mit eindeutigen IDs (<c>role.ws_&lt;paket&gt;_&lt;karte&gt;</c>), damit Pakete sich nicht
    /// mit dem Grunddeck oder untereinander beißen. Wirft bei Fehlern aus <see cref="Check"/>.
    /// </summary>
    public DeckPack Build(IReadOnlyCollection<string> roleTags)
    {
        var errors = Check(roleTags);
        if (errors.Count > 0) throw new CardDataException($"Paket {Id}: {errors[0]}");
        string Prefixed(string id)
        {
            int dot = id.IndexOf('.');
            return $"{id[..dot]}.ws_{Id}_{id[(dot + 1)..]}";
        }
        static LocalizedText T(DraftText t) => new(t.De.Trim(), t.En.Trim());
        var empty = new Dictionary<string, string>();
        return new DeckPack(
            Id,
            Title,
            Author,
            Roles.Select(r => new RoleCard(Prefixed(r.Id), T(r.Text), r.Tags.ToList(), empty, r.StreamSafe)).ToList(),
            Excuses.Select(e => new ExcuseCard(Prefixed(e.Id), T(e.Text),
                e.Emergency.De.Zip(e.Emergency.En, (de, en) => new LocalizedText(de, en)).ToList(), e.StreamSafe)).ToList(),
            SecretGoals.Select(g => new SecretGoalCard(Prefixed(g.Id), T(g.Text), g.StreamSafe)).ToList());
    }
}

/// <summary>Spielbereites Paket: Karten mit Workshop-IDs.</summary>
public sealed record DeckPack(
    string Id,
    string Title,
    string Author,
    IReadOnlyList<RoleCard> Roles,
    IReadOnlyList<ExcuseCard> Excuses,
    IReadOnlyList<SecretGoalCard> SecretGoals);

public static class DeckPacks
{
    /// <summary>Grunddeck plus Pakete. Aufträge, Joker, Clubs und Tags bleiben die des Grunddecks.</summary>
    public static DeckSet WithPacks(this DeckSet decks, IEnumerable<DeckPack> packs)
    {
        var list = packs.GroupBy(p => p.Id).Select(g => g.First()).ToList();
        if (list.Count == 0) return decks;
        return new DeckSet(
            decks.Roles.Concat(list.SelectMany(p => p.Roles)).ToList(),
            decks.Excuses.Concat(list.SelectMany(p => p.Excuses)).ToList(),
            decks.SecretGoals.Concat(list.SelectMany(p => p.SecretGoals)).ToList(),
            decks.BouncerOrders,
            decks.Jokers,
            decks.Clubs,
            decks.Tags);
    }

    /// <summary>Pakete aus JSON lesen, die der Host geschickt hat; kaputte werden übersprungen und gemeldet.</summary>
    public static (IReadOnlyList<DeckPack> Packs, IReadOnlyList<string> Errors) Read(IEnumerable<string> jsons, IReadOnlyCollection<string> roleTags)
    {
        var packs = new List<DeckPack>();
        var errors = new List<string>();
        foreach (var json in jsons)
        {
            try
            {
                if (Encoding.UTF8.GetByteCount(json) > PackDraft.MaxBytes) throw new CardDataException("Paket zu groß");
                packs.Add(PackDraft.FromJson(json).Build(roleTags));
            }
            catch (CardDataException e)
            {
                errors.Add(e.Message);
            }
        }
        return (packs, errors);
    }
}
