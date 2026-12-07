using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Net;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Chaos-Bot-Test (Umsetzungsplan 1.18, <c>--test-lobby[=N]</c>, Standard 6 Spieler): Host und N−1 Clients über echtes
/// ENet auf 127.0.0.1 spielen Nächte mit Revanche, bis mindestens <see cref="MinRounds"/> Runden durch sind. Jeder
/// Client schickt neben normalen Zügen zufällige, oft unpassende Befehle (<see cref="ChaosBot"/>) und ab und zu Müll.
/// Sobald ein Client den aktuellen Stand hat, muss seine Sicht genau der geschwärzten Host-Sicht entsprechen (Punkte,
/// Karten, Stimmen). Zwischendurch reißen Verbindungen ab und kommen zurück (3.7). Endet mit „CHAOS-TEST OK“ oder „CHAOS-TEST FEHLER“.
/// </summary>
public partial class ChaosTest : Node
{
    private const int MinRounds = 10;
    private const double Speed = 2.0;
    private const double TimeoutSeconds = 240;

    private readonly int _players;
    private readonly Random _rng = new(1818);
    private readonly List<EnetTransport> _transports = new();
    private readonly List<ClientSession> _clients = new();
    private EnetTransport _hostTransport = null!;
    private HostSession _host = null!;
    private double _elapsed;
    private int _rounds;
    private int _chaos;
    private int _garbage;
    private int _syncChecks;
    private int _rejected;
    private int _drops;
    private int _rejoins;
    private readonly Dictionary<int, double> _away = new();

    public ChaosTest(int players) => _players = Math.Clamp(players, NightPlan.MinPlayers, NightPlan.MaxPlayers);

    public ChaosTest() : this(6) { }

    public override void _Ready()
    {
        try
        {
            _hostTransport = EnetTransport.Host("host", 0, "127.0.0.1");
            _host = new HostSession(_hostTransport, CardData.Load(), "Host");
            for (int i = 1; i < _players; i++)
            {
                var t = EnetTransport.Connect($"chaos{i}", "127.0.0.1", _hostTransport.Port);
                _transports.Add(t);
                _clients.Add(new ClientSession(t, "host", $"Chaos {i}"));
            }
        }
        catch (Exception e)
        {
            Fail("Start: " + e.Message);
        }
    }

    public override void _Process(double delta)
    {
        _elapsed += delta;
        if (_elapsed > TimeoutSeconds)
        {
            Fail($"Zeitlimit, Nacht {_host.Nights}, Runde {_host.Engine?.State.RoundIndex}, {_rounds} Runden fertig");
            return;
        }
        Poll();
        Reconnects();

        if (_host.Engine is null || _host.Engine.State.Finished)
        {
            if (_host.Engine is { } done)
            {
                if (_clients.Any(c => c.State is not { Finished: true } || c.State.Night != done.State.Night)) return;
                _rounds += done.Rounds;
                if (_rounds >= MinRounds && _drops == 0) { Fail("Kein Verbindungsabbruch getestet"); return; }
                if (_rounds >= MinRounds) { Succeed(); return; }
            }
            if (_host.Lobby.Count < _players) return;
            _host.Start(new MatchSettings { Seed = 18 + _host.Nights, ShortNight = false });
            return;
        }

        var engine = _host.Engine;
        for (int i = 0; i < _clients.Count; i++)
        {
            if (_away.ContainsKey(i)) continue;
            var c = _clients[i];
            if (c.State is null || c.State.Night != engine.State.Night) continue;
            if (_rng.Next(3) == 0) { c.Send(ChaosBot.Next(_rng, c.Id, c.State)); _chaos++; }
            else foreach (var cmd in SimpleBot.Act(c.Id, c.State)) c.Send(cmd);
            if (_rng.Next(40) == 0) { _transports[i].Send("host", ChaosBot.Garbage(_rng)); _garbage++; }
        }
        if (_rng.Next(4) == 0 && !_host.Apply(ChaosBot.Next(_rng, "host", _host.View!)).Ok) _rejected++;
        foreach (var cmd in SimpleBot.Act("host", _host.View!)) _host.Apply(cmd);
        _host.Tick(Speed);
        Poll();
        CheckSync(engine.State);
    }

    /// <summary>
    /// Reconnect über echtes ENet (3.7): ab und zu reißt einem Client die Verbindung ab, nach ein bis drei Sekunden
    /// kommt er mit derselben Kennung zurück und muss wieder den aktuellen Stand bekommen.
    /// </summary>
    private void Reconnects()
    {
        foreach (var (i, at) in _away.Where(a => a.Value <= _elapsed).ToList())
        {
            _away.Remove(i);
            string id = $"chaos{i + 1}";
            var t = EnetTransport.Connect(id, "127.0.0.1", _hostTransport.Port);
            _transports[i] = t;
            _clients[i] = new ClientSession(t, "host", $"Chaos {i + 1}");
            _rejoins++;
        }
        if (_host.Engine is { State.Finished: false } && _away.Count < 2 && _rng.Next(60) == 0)
        {
            int i = _rng.Next(_clients.Count);
            if (_away.ContainsKey(i)) return;
            _transports[i].Dispose();
            _away[i] = _elapsed + 1 + _rng.NextDouble() * 2;
            _drops++;
        }
    }

    /// <summary>Jeder Client mit aktuellem Stand muss genau die geschwärzte Host-Sicht haben (ohne die tickende Restzeit).</summary>
    private void CheckSync(MatchState state)
    {
        foreach (var (c, i) in _clients.Select((c, i) => (c, i)))
        {
            if (_away.ContainsKey(i) || c.State is null || c.State.Night != state.Night || c.State.Version != state.Version) continue;
            var expected = StateJson.ViewFor(state, c.Id);
            var actual = StateJson.Clone(c.State);
            expected.Round.Remaining = actual.Round.Remaining = 0;
            if (!StateJson.Serialize(expected).AsSpan().SequenceEqual(StateJson.Serialize(actual)))
            {
                Fail($"Sicht von {c.Id} weicht ab (Nacht {state.Night}, Version {state.Version})");
                return;
            }
            _syncChecks++;
        }
    }

    private void Succeed()
    {
        GD.Print($"CHAOS-TEST OK ({_players} Spieler, {_host.Nights} Nächte, {_rounds} Runden, {_chaos} Chaos-Befehle, " +
                 $"{_garbage} Müllpakete, {_drops} Abbrüche, {_rejoins} Rückkehrer, {_syncChecks} Sync-Prüfungen, größter Snapshot {_host.LargestSnapshot} Bytes)");
        Cleanup();
        GetTree().Quit(0);
    }

    private void Poll()
    {
        _hostTransport.Poll();
        foreach (var (t, i) in _transports.Select((t, i) => (t, i))) if (!_away.ContainsKey(i)) t.Poll();
    }

    private void Fail(string reason)
    {
        GD.PrintErr(reason);
        GD.Print("CHAOS-TEST FEHLER");
        Cleanup();
        GetTree().Quit(1);
    }

    private void Cleanup()
    {
        foreach (var (t, i) in _transports.Select((t, i) => (t, i))) if (!_away.ContainsKey(i)) t.Dispose();
        _hostTransport?.Dispose();
    }
}
