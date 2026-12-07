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
/// Netz-Test (Abnahme Woche 2, Grundform des Chaos-Bots aus 1.18): ein Host und mehrere Clients über echtes ENet auf
/// 127.0.0.1 in einem Prozess, Bots spielen eine ganze Partie mit Zeitraffer. Endet mit „NETZ-TEST OK“ oder
/// „NETZ-TEST FEHLER“. <c>--net-test</c> nimmt 3 Spieler, <c>--net-test=6</c> eine andere Zahl.
/// </summary>
public partial class NetTest : Node
{
    /// <summary>Spielsekunden pro Bild; bei 60 Bildern pro Sekunde läuft eine Partie in wenigen Sekunden.</summary>
    private const double Speed = 2.0;
    private const double TimeoutSeconds = 120;

    private readonly int _players;
    private readonly List<EnetTransport> _transports = new();
    private readonly List<ClientSession> _clients = new();
    private EnetTransport _hostTransport = null!;
    private HostSession _host = null!;
    private double _elapsed;
    private bool _started;

    public NetTest(int players) => _players = Math.Clamp(players, NightPlan.MinPlayers, NightPlan.MaxPlayers);

    public NetTest() : this(3) { }

    public override void _Ready()
    {
        try
        {
            _hostTransport = EnetTransport.Host("host", 0, "127.0.0.1");
            _host = new HostSession(_hostTransport, CardData.Load(), "Host");
            for (int i = 1; i < _players; i++)
            {
                var t = EnetTransport.Connect($"bot{i}", "127.0.0.1", _hostTransport.Port);
                _transports.Add(t);
                _clients.Add(new ClientSession(t, "host", $"Bot {i}"));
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
        if (_elapsed > TimeoutSeconds) { Fail($"Zeitlimit, Lobby {_host.Lobby.Count}, Runde {_host.Engine?.State.RoundIndex}"); return; }
        Poll();

        if (!_started)
        {
            if (_host.Lobby.Count < _players) return;
            _host.Start(new MatchSettings { Seed = 7 });
            _started = true;
            return;
        }

        var engine = _host.Engine!;
        foreach (var c in _clients.Where(c => c.State is not null))
            foreach (var cmd in SimpleBot.Act(c.Id, c.State!)) c.Send(cmd);
        foreach (var cmd in SimpleBot.Act("host", _host.View!)) _host.Apply(cmd);
        _host.Tick(Speed);
        Poll();

        if (!engine.State.Finished || _clients.Any(c => c.State is not { Finished: true })) return;
        var vips = string.Join(", ", engine.State.Vips);
        GD.Print($"NETZ-TEST OK ({_players} Spieler, {engine.Rounds} Runden, VIP {vips}, größter Snapshot {_host.LargestSnapshot} Bytes)");
        Cleanup();
        GetTree().Quit(0);
    }

    private void Poll()
    {
        _hostTransport.Poll();
        foreach (var t in _transports) t.Poll();
    }

    private void Fail(string reason)
    {
        GD.PrintErr(reason);
        GD.Print("NETZ-TEST FEHLER");
        Cleanup();
        GetTree().Quit(1);
    }

    private void Cleanup()
    {
        foreach (var t in _transports) t.Dispose();
        _hostTransport?.Dispose();
    }
}
