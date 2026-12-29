using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Match;

/// <summary>
/// Buchprüfung für Netz- und Chaos-Tests: Bekommt jeden Stand des Hosts und meldet, wenn Punkte doppelt zählen oder
/// jemand nach einem Wiedereintritt etwas zurückbekommt, das er schon verbraucht hat. Der Vergleich von Gast- und
/// Host-Sicht findet das nicht, weil dann beide denselben falschen Stand haben. Idee der Fälle: <c>dup_kill</c> und
/// <c>reward_dup_on_rejoin</c> aus coop-anything, <c>tools/bots/coopbots/fakecoop.py</c> (MIT, Commit 0d47b39), neu geschrieben.
/// </summary>
public sealed class MatchAudit
{
    private sealed record Book(int Score, int Appearances, bool Joker, bool Goal, bool Complaint);

    private readonly Dictionary<string, Book> _books = new();
    private int _night = -1, _migrations = -1, _results;

    /// <summary>Prüft den Stand gegen sich selbst und gegen den vorigen. Gibt den ersten Fehler zurück, sonst null.</summary>
    public string? Observe(MatchState state)
    {
        // Neue Nacht, neues Buch. Nach einem Host-Wechsel gilt der Spiegel, der ein paar Schritte älter sein darf.
        if (state.Night != _night || state.Migrations != _migrations)
        {
            _books.Clear();
            (_night, _migrations, _results) = (state.Night, state.Migrations, state.Results.Count);
        }
        string? error = Totals(state) ?? Changes(state);
        foreach (var p in state.Players) _books[p.Id] = new Book(p.Score, p.Appearances, p.JokerUsed, p.GoalSwapUsed, p.ComplaintUsed);
        _results = state.Results.Count;
        return error;
    }

    private static string? Totals(MatchState state)
    {
        int settled = state.Finished ? state.Bouncers.Count : state.RoundIndex;
        if (state.Results.Count != settled) return $"{state.Results.Count} Abrechnungen nach {settled} Runden";
        foreach (var p in state.Players)
        {
            int sum = state.Results.Sum(r => r.GetValueOrDefault(p.Id));
            if (p.Score != sum) return $"{p.Id} hat {p.Score} Punkte, die Runden ergeben {sum}";
        }
        return null;
    }

    private string? Changes(MatchState state)
    {
        foreach (var p in state.Players)
        {
            if (!_books.TryGetValue(p.Id, out var old)) continue;
            if (state.Results.Count == _results && p.Score != old.Score) return $"{p.Id}: Punkte ohne Abrechnung, {old.Score} auf {p.Score}";
            if (p.Appearances - old.Appearances > state.Results.Count - _results) return $"{p.Id}: Auftritt doppelt verbucht";
            if (old.Joker && !p.JokerUsed) return $"{p.Id} hat den verbrauchten Joker wieder";
            if (old.Goal && !p.GoalSwapUsed) return $"{p.Id} darf das Geheimziel noch einmal tauschen";
            if (old.Complaint && !p.ComplaintUsed) return $"{p.Id} hat die verbrauchte Beschwerde wieder";
        }
        return null;
    }
}
