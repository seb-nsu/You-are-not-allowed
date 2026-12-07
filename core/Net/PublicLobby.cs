using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Net;

/// <summary>Altersstufe einer öffentlichen Lobby (E-16): frech ab 16 oder nur das Stream-Safe-Deck.</summary>
public enum LobbyAge
{
    Ab16,
    StreamSafe,
}

/// <summary>Was ein Host über seine öffentliche Lobby aushängt (Umsetzungsplan 5.5).</summary>
public sealed record LobbyTags(string Language, LobbyAge Age)
{
    /// <summary>Schlüssel der Lobby-Daten bei Steam. <see cref="GameKey"/> trägt die Protokollversion.</summary>
    public const string GameKey = "khnr";
    public const string LanguageKey = "lang";
    public const string AgeKey = "age";
    public const string HostKey = "host";
    public const string PublicKey = "public";

    /// <summary>Sprachen, für die es Karten gibt.</summary>
    public static readonly IReadOnlyList<string> Languages = new[] { "de", "en" };

    /// <summary>„de_DE“ oder „EN“ wird zu „de“ bzw. „en“; Unbekanntes zu „en“.</summary>
    public static string NormalizeLanguage(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale)) return "en";
        string code = locale.Trim().ToLowerInvariant();
        int cut = code.IndexOfAny(new[] { '_', '-' });
        if (cut > 0) code = code[..cut];
        return Languages.Contains(code) ? code : "en";
    }

    public static string AgeCode(LobbyAge age) => age == LobbyAge.StreamSafe ? "safe" : "16";

    public static LobbyAge? ParseAge(string? code) => code switch
    {
        "16" => LobbyAge.Ab16,
        "safe" => LobbyAge.StreamSafe,
        _ => null,
    };

    /// <summary>Lobby-Daten, die der Host setzt.</summary>
    public IReadOnlyDictionary<string, string> ToData(int protocol, string host) => new Dictionary<string, string>
    {
        [GameKey] = protocol.ToString(),
        [HostKey] = host,
        [LanguageKey] = NormalizeLanguage(Language),
        [AgeKey] = AgeCode(Age),
        [PublicKey] = "1",
    };
}

/// <summary>Eine gefundene öffentliche Lobby.</summary>
public sealed record LobbyListing(ulong Id, string Host, string Language, LobbyAge Age, int Protocol, int Members, int MaxMembers)
{
    public int FreeSlots => Math.Max(0, MaxMembers - Members);

    /// <summary>Liest eine Lobby aus ihren Steam-Daten; null, wenn sie nicht von diesem Spiel stammt oder unvollständig ist.</summary>
    public static LobbyListing? Parse(ulong id, Func<string, string> data, int members, int maxMembers)
    {
        if (!int.TryParse(data(LobbyTags.GameKey), out int protocol)) return null;
        if (data(LobbyTags.PublicKey) != "1") return null;
        if (LobbyTags.ParseAge(data(LobbyTags.AgeKey)) is not { } age) return null;
        string lang = data(LobbyTags.LanguageKey);
        if (!LobbyTags.Languages.Contains(lang)) return null;
        string host = data(LobbyTags.HostKey);
        return new LobbyListing(id, host.Length == 0 ? "?" : host, lang, age, protocol, members, maxMembers);
    }
}

/// <summary>Suchfilter der Lobby-Liste; null heißt „egal“.</summary>
public sealed record LobbyFilter(string? Language, LobbyAge? Age)
{
    public static readonly LobbyFilter Any = new(null, null);

    /// <summary>Passt, wenn Sprache und Alter stimmen, die Version gleich ist und noch ein Platz frei ist.</summary>
    public bool Matches(LobbyListing lobby, int protocol) =>
        lobby.Protocol == protocol
        && lobby.FreeSlots > 0
        && (Language is null || lobby.Language == Language)
        && (Age is null || lobby.Age == Age);

    /// <summary>Passende Lobbys, vollere zuerst (damit Runden schneller voll werden), dann nach ID für eine feste Reihenfolge.</summary>
    public IReadOnlyList<LobbyListing> Apply(IEnumerable<LobbyListing> lobbies, int protocol) =>
        lobbies.Where(l => Matches(l, protocol))
            .GroupBy(l => l.Id).Select(g => g.First())
            .OrderByDescending(l => l.Members).ThenBy(l => l.Id)
            .ToList();
}
