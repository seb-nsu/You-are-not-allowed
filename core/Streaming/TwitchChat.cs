using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Streaming;

/// <summary>
/// Twitch-Chat über IRC (Streamer-Modus 5.4, Konzept 13.6): anonym und nur lesend, ohne Server. Diese Klasse kennt
/// nur das Protokoll; die Verbindung (TLS auf <see cref="Host"/>:<see cref="Port"/>) baut das Spiel auf.
/// </summary>
public static class TwitchIrc
{
    public const string Host = "irc.chat.twitch.tv";
    public const int Port = 6697;

    /// <summary>Kanalname ohne „#“, „twitch.tv/“ oder Großbuchstaben; null, wenn es kein gültiger Twitch-Name ist.</summary>
    public static string? NormalizeChannel(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        string name = input.Trim().ToLowerInvariant();
        int slash = name.LastIndexOf('/');
        if (slash >= 0) name = name[(slash + 1)..];
        name = name.TrimStart('#', '@');
        bool valid = name.Length is >= 3 and <= 25 && name.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
        return valid ? name : null;
    }

    /// <summary>Anmeldung als anonymer Leser („justinfan“ mit Zufallszahl) und Beitritt zum Kanal.</summary>
    public static IReadOnlyList<string> Handshake(string channel, int nonce) => new[]
    {
        "PASS SCHMOOPIIE",
        $"NICK justinfan{Math.Abs(nonce % 100000) + 10000}",
        $"JOIN #{channel}",
    };

    /// <summary>Antwort auf eine Serverzeile (nur <c>PING</c> braucht eine), sonst null.</summary>
    public static string? Reply(string line) => line.StartsWith("PING", StringComparison.Ordinal) ? "PONG" + line[4..] : null;

    /// <summary>Liest eine Chatnachricht: <c>:nutzer!nutzer@nutzer.tmi.twitch.tv PRIVMSG #kanal :text</c>.</summary>
    public static ChatLine? Parse(string line)
    {
        line = line.TrimEnd('\r', '\n');
        if (line.StartsWith('@'))
        {
            // Tags (falls angefordert) überspringen
            int space = line.IndexOf(' ');
            if (space < 0) return null;
            line = line[(space + 1)..];
        }
        if (!line.StartsWith(':')) return null;
        int bang = line.IndexOf('!');
        int cmd = line.IndexOf(" PRIVMSG #", StringComparison.Ordinal);
        if (bang < 2 || cmd < bang) return null;
        int text = line.IndexOf(" :", cmd + 10, StringComparison.Ordinal);
        if (text < 0) return null;
        return new ChatLine(line[1..bang].ToLowerInvariant(), line[(text + 2)..]);
    }
}

public sealed record ChatLine(string User, string Text);

/// <summary>
/// Zählt <c>!1</c> bis <c>!7</c> für den Publikumsliebling. Jeder Zuschauer hat eine Stimme; eine neue ersetzt die alte.
/// Die Nummer ist der Platz des Gastes in der Schlange (1 = vorn).
/// </summary>
public sealed class ChatFavoriteVote
{
    private readonly Dictionary<string, string> _votes = new();
    private IReadOnlyList<string> _guests = Array.Empty<string>();

    public bool Open { get; private set; }

    /// <summary>Abstimmung für diese Gäste (in Schlangenreihenfolge) öffnen; alte Stimmen verfallen.</summary>
    public void Start(IReadOnlyList<string> guestIds)
    {
        _guests = guestIds.ToList();
        _votes.Clear();
        Open = true;
    }

    public void Stop() => Open = false;

    /// <summary>Nimmt eine Chatzeile; true, wenn sich die Wertung geändert hat.</summary>
    public bool Add(ChatLine line)
    {
        if (!Open || Number(line.Text) is not { } n || n < 1 || n > _guests.Count) return false;
        string guest = _guests[n - 1];
        if (_votes.TryGetValue(line.User, out var old) && old == guest) return false;
        _votes[line.User] = guest;
        return true;
    }

    /// <summary>Stimmen je Gast (nur Gäste mit Stimmen).</summary>
    public IReadOnlyDictionary<string, int> Tally() =>
        _votes.Values.GroupBy(g => g).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>„!2“, „!2 der war gut“ oder „! 2“ → 2; sonst null.</summary>
    public static int? Number(string text)
    {
        string t = text.Trim();
        if (!t.StartsWith('!')) return null;
        t = t[1..].TrimStart();
        int end = 0;
        while (end < t.Length && char.IsAsciiDigit(t[end])) end++;
        if (end == 0 || end > 1 || (end < t.Length && !char.IsWhiteSpace(t[end]))) return null;
        return t[0] - '0';
    }
}
