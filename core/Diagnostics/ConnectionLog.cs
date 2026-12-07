using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace KommstHierNichtRein.Core.Diagnostics;

/// <summary>Art eines Eintrags im <see cref="ConnectionLog"/>.</summary>
public enum ConnectionEvent
{
    Info,
    LobbyEntered,
    PeerJoined,
    PeerLeft,
    SessionFailed,
    SendFailed,
    Quality,
    Away,
    Back,
    HostMigration,
    Kicked,
    Error,
}

public sealed record ConnectionEntry(TimeSpan At, ConnectionEvent Kind, string? Peer, string Detail);

/// <summary>
/// Verbindungs-Telemetrie ohne Server (Umsetzungsplan 4.2): Jeder Rechner merkt sich, was mit seinen Verbindungen
/// passiert (wer kam, wer ging und warum, Ping und Qualität, Host-Wechsel). Der Spieler kann das als Text exportieren
/// und einem Fehlerbericht anhängen. Steam-IDs und Namen stehen nicht drin: Peers heißen „Ich“ und „P1“, „P2“ … in der
/// Reihenfolge, in der sie auftauchen.
/// </summary>
public sealed class ConnectionLog
{
    public const int Capacity = 2000;

    private readonly Func<TimeSpan> _clock;
    private readonly Queue<ConnectionEntry> _entries = new();
    private readonly Dictionary<string, string> _aliases = new();
    private readonly Dictionary<ConnectionEvent, int> _counts = new();
    private string? _me;
    private int _dropped;

    public ConnectionLog(Func<TimeSpan> clock) => _clock = clock;

    public IReadOnlyCollection<ConnectionEntry> Entries => _entries;

    /// <summary>Eigene Peer-ID, damit sie als „Ich“ erscheint.</summary>
    public void SetMe(string id)
    {
        _me = id;
        _aliases[id] = "Ich";
    }

    /// <summary>Pseudonym einer Peer-ID (stabil für dieses Log).</summary>
    public string Alias(string id)
    {
        if (_aliases.TryGetValue(id, out var alias)) return alias;
        alias = id == _me ? "Ich" : "P" + (_aliases.Count(a => a.Value != "Ich") + 1);
        _aliases[id] = alias;
        return alias;
    }

    public void Add(ConnectionEvent kind, string? peer = null, string detail = "")
    {
        if (peer is not null) Alias(peer);
        // IDs, die im Text stehen (z. B. aus Steam-Meldungen), werden ebenfalls ersetzt.
        foreach (var (id, alias) in _aliases) detail = detail.Replace(id, alias, StringComparison.Ordinal);
        _entries.Enqueue(new ConnectionEntry(_clock(), kind, peer, detail));
        _counts[kind] = _counts.GetValueOrDefault(kind) + 1;
        while (_entries.Count > Capacity)
        {
            _entries.Dequeue();
            _dropped++;
        }
    }

    public int Count(ConnectionEvent kind) => _counts.GetValueOrDefault(kind);

    /// <summary>Text zum Exportieren; <paramref name="header"/> sind Kopfzeilen wie Spielversion und Protokoll.</summary>
    public string Export(IEnumerable<string>? header = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Kommst hier nicht rein · Verbindungs-Log");
        foreach (var line in header ?? Array.Empty<string>()) sb.AppendLine(Scrub(line));
        sb.AppendLine("Zusammenfassung: " + string.Join(", ",
            Enum.GetValues<ConnectionEvent>().Where(k => Count(k) > 0).Select(k => $"{k} {Count(k)}")));
        if (_dropped > 0) sb.AppendLine($"(ältere {_dropped} Einträge verworfen)");
        sb.AppendLine();
        foreach (var e in _entries)
        {
            string at = e.At.ToString(@"hh\:mm\:ss\.f", CultureInfo.InvariantCulture);
            string who = e.Peer is null ? "-" : Alias(e.Peer);
            sb.Append(at).Append("  ").Append(e.Kind.ToString().PadRight(14)).Append(' ').Append(who.PadRight(4));
            if (e.Detail.Length > 0) sb.Append("  ").Append(e.Detail);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private string Scrub(string text)
    {
        foreach (var (id, alias) in _aliases) text = text.Replace(id, alias, StringComparison.Ordinal);
        return text;
    }
}
