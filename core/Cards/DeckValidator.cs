using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Cards;

public enum IssueLevel
{
    /// <summary>Hinweis, bricht den Build nicht (z. B. fehlende englische Fassung).</summary>
    Warning,
    /// <summary>Muss vor dem Merge behoben werden.</summary>
    Error,
}

public sealed record DeckIssue(IssueLevel Level, string CardId, string Message)
{
    public override string ToString() => $"{(Level == IssueLevel.Error ? "FEHLER" : "Hinweis")} {CardId}: {Message}";
}

/// <summary>
/// Karten-Linter (Konzept 13.7): prüft Deck-Dateien auf Pflichtfelder, doppelte IDs und Texte, Textlänge passend zur
/// Kartenbox, bekannte Tags, gültige Ausschlüsse, gesperrte Wörter (Marken, Promis, fremde Figuren) und Typografie.
/// Läuft als xUnit-Test über die mitgelieferten Decks und später beim Laden von Workshop-Decks.
/// </summary>
public static class DeckValidator
{
    /// <summary>Sprache, die jede Karte haben muss. Englisch ist bis zum Vertical Slice nur ein Hinweis.</summary>
    public const string RequiredLanguage = "de";
    public static readonly string[] Languages = ["de", "en"];

    /// <summary>Merkmale, die das Spiel an Rollen prüfen kann (Bann-Regeln über Tags, Konzept 6.2).</summary>
    public static readonly HashSet<string> KnownTags = ["tier", "hut", "brille", "uniform"];

    /// <summary>Höchstlänge des Haupttexts in Zeichen, damit er in die Kartenbox passt.</summary>
    public static int MaxTextLength(DeckKind kind) => kind switch
    {
        DeckKind.Roles => 48,
        DeckKind.Excuses => 64,
        DeckKind.SecretGoals => 80,
        DeckKind.BouncerRules => 64,
        DeckKind.Jokers => 120,
        DeckKind.Clubs => 100,
        _ => 80,
    };

    public const int MaxCueLength = 44;
    public const int MaxNameLength = 28;

    private static string Prefix(DeckKind kind) => kind switch
    {
        DeckKind.Roles => "role.",
        DeckKind.Excuses => "excuse.",
        DeckKind.SecretGoals => "goal.",
        DeckKind.Jokers => "joker.",
        DeckKind.Clubs => "club.",
        _ => "",
    };

    /// <summary>Prüft alle Decks gemeinsam (IDs und Ausschlüsse gelten deckübergreifend).</summary>
    /// <param name="blocklist">Wörter, die nicht vorkommen dürfen (Groß-/Kleinschreibung egal).</param>
    public static List<DeckIssue> Validate(IEnumerable<DeckFile> decks, IEnumerable<string>? blocklist = null)
    {
        var issues = new List<DeckIssue>();
        var all = decks.ToList();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        var blocked = (blocklist ?? []).Select(b => b.Trim()).Where(b => b.Length > 0 && !b.StartsWith('#')).ToList();

        foreach (var deck in all)
        foreach (var card in deck.Cards)
        {
            void Err(string m) => issues.Add(new DeckIssue(IssueLevel.Error, card.Id, m));
            void Warn(string m) => issues.Add(new DeckIssue(IssueLevel.Warning, card.Id, m));

            if (string.IsNullOrWhiteSpace(card.Id)) { Err("ID fehlt"); continue; }
            if (!ids.Add(card.Id)) Err("ID doppelt");
            if (card.Id != card.Id.ToLowerInvariant() || card.Id.Any(char.IsWhiteSpace))
                Err("ID nur klein und ohne Leerzeichen");

            var prefix = Prefix(deck.Deck);
            if (deck.Deck == DeckKind.BouncerRules)
            {
                prefix = card.Kind == RuleKind.Must ? "must." : "ban.";
                if (card.Kind is null) Err("Regel braucht kind (ban oder must)");
                if (card.Check is null) Err("Regel braucht check (tags, group oder queue)");
                if (card.Check == RuleCheck.Tags && card.MatchTags.Length == 0) Err("check tags ohne matchTags");
                foreach (var t in card.MatchTags.Where(t => !KnownTags.Contains(t))) Err($"unbekannter Tag „{t}“ in matchTags");
            }
            if (!card.Id.StartsWith(prefix, StringComparison.Ordinal)) Err($"ID muss mit „{prefix}“ beginnen");

            CheckTexts(card.Text, "Text", MaxTextLength(deck.Deck), Err, Warn, required: true);
            if (deck.Deck is DeckKind.Jokers or DeckKind.Clubs)
            {
                if (card.Name is null) Err("Name fehlt");
                else CheckTexts(card.Name, "Name", MaxNameLength, Err, Warn, required: true);
            }

            if (deck.Deck == DeckKind.Excuses)
            {
                if (card.Cues is null || !card.Cues.TryGetValue(RequiredLanguage, out var cues)) Err("Notfall-Stichworte (de) fehlen");
                else if (cues.Length != 3) Err($"genau 3 Notfall-Stichworte, nicht {cues.Length}");
                foreach (var (lang, list) in card.Cues ?? new())
                foreach (var cue in list)
                {
                    if (cue.Length > MaxCueLength) Err($"Stichwort ({lang}) zu lang ({cue.Length}/{MaxCueLength}): {cue}");
                    CheckTypography(cue, lang, Err);
                }
            }

            if (deck.Deck == DeckKind.Roles)
                foreach (var t in card.Tags.Where(t => !KnownTags.Contains(t))) Err($"unbekannter Tag „{t}“");

            foreach (var (lang, text) in card.Text)
            {
                var key = lang + ":" + Normalize(text);
                if (texts.TryGetValue(key, out var other)) Err($"gleicher Text ({lang}) wie {other}");
                else texts[key] = card.Id;
            }

            foreach (var word in blocked.Where(w => AllTexts(card).Any(t => ContainsWord(t, w))))
                Err($"gesperrtes Wort „{word}“ (Marke, Person oder fremde Figur?)");
        }

        // Ausschlüsse müssen auf vorhandene Karten oder Clubs zeigen
        foreach (var deck in all)
        foreach (var card in deck.Cards)
        foreach (var ex in card.Excludes.Where(ex => !ids.Contains(ex)))
            issues.Add(new DeckIssue(IssueLevel.Error, card.Id, $"Ausschluss „{ex}“ gibt es nicht"));

        return issues;
    }

    private static void CheckTexts(Dictionary<string, string> texts, string what, int max,
        Action<string> err, Action<string> warn, bool required)
    {
        if (required && (!texts.TryGetValue(RequiredLanguage, out var de) || string.IsNullOrWhiteSpace(de)))
            err($"{what} ({RequiredLanguage}) fehlt");
        foreach (var lang in Languages.Where(l => l != RequiredLanguage && !texts.ContainsKey(l)))
            warn($"{what} ({lang}) fehlt");
        foreach (var (lang, text) in texts)
        {
            if (!Languages.Contains(lang)) err($"unbekannte Sprache „{lang}“");
            if (text.Length > max) err($"{what} ({lang}) zu lang ({text.Length}/{max}): {text}");
            if (text != text.Trim()) err($"{what} ({lang}) hat Leerzeichen am Rand");
            CheckTypography(text, lang, err);
        }
    }

    /// <summary>Keine Gedankenstriche (Humanizer-Regel), im Deutschen „…“ statt gerader Anführungszeichen.</summary>
    private static void CheckTypography(string text, string lang, Action<string> err)
    {
        if (text.Contains('—') || text.Contains('–') || text.Contains(" - ") || text.Contains("--"))
            err($"Gedankenstrich im Text ({lang}), lieber Komma, Punkt oder Doppelpunkt: {text}");
        if (lang == "de" && text.Contains('"')) err($"gerade Anführungszeichen ({lang}), „…“ verwenden: {text}");
        if (text.Contains("  ")) err($"doppeltes Leerzeichen ({lang}): {text}");
    }

    private static IEnumerable<string> AllTexts(CardDefinition card)
    {
        foreach (var t in card.Text.Values) yield return t;
        foreach (var t in card.Name?.Values ?? Enumerable.Empty<string>()) yield return t;
        foreach (var list in card.Cues?.Values ?? Enumerable.Empty<string[]>())
        foreach (var t in list) yield return t;
    }

    private static bool ContainsWord(string text, string word)
    {
        int i = 0;
        while ((i = text.IndexOf(word, i, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            bool start = i == 0 || !char.IsLetter(text[i - 1]);
            int end = i + word.Length;
            bool stop = end >= text.Length || !char.IsLetter(text[end]);
            if (start && stop) return true;
            i = end;
        }
        return false;
    }

    private static string Normalize(string text) =>
        new string(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
}
