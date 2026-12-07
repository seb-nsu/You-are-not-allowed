using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Match;

/// <summary>
/// Partie auf einem Rechner: Du bist Host, die anderen Plätze spielen Bots über das Loopback-Netz. Läuft über dieselbe
/// <see cref="HostSession"/> wie später mit Steam, nur ohne Voice. Bots warten ein paar Sekunden, bevor sie handeln,
/// damit man die Phasen mitbekommt.
/// </summary>
public partial class LocalMatch : Node
{
    public const string LocalId = "you";

    private readonly LoopbackNetwork _network = new();
    private readonly List<ClientSession> _bots = new();
    private HostSession _host = null!;
    private string _phaseKey = "";
    private double _sincePhase;

    public LocalMatch(int players, int seed)
    {
        Players = Math.Clamp(players, NightPlan.MinPlayers, NightPlan.MaxPlayers);
        Seed = seed;
    }

    public LocalMatch() : this(5, 1) { }

    public int Players { get; }
    public int Seed { get; }
    /// <summary>Zeitraffer für Tests.</summary>
    public double TimeScale { get; set; } = 1;
    /// <summary>So lange warten Bots, bevor sie in einer neuen Phase handeln (Plädoyer eines Bots: doppelt).</summary>
    public double BotDelay { get; set; } = 2.5;

    public DeckSet Decks { get; private set; } = null!;
    public MatchState View { get; private set; } = null!;
    public string? LastError { get; private set; }

    [Signal]
    public delegate void ViewChangedEventHandler();

    public override void _Ready()
    {
        Decks = CardData.Load();
        _host = new HostSession(_network.Join(LocalId), Decks, Tr("PLAYER_YOU"));
        for (int i = 1; i < Players; i++)
            _bots.Add(new ClientSession(_network.Join($"bot{i}"), LocalId, BotNames[(i - 1) % BotNames.Length]));
        _network.PollAll();
        _host.Start(new MatchSettings { Seed = Seed });
        _network.PollAll();
        Refresh();
    }

    private static readonly string[] BotNames = { "Mia", "Ole", "Kemal", "Jule", "Sven", "Paula", "Tarek" };

    /// <summary>Befehl des lokalen Spielers.</summary>
    public bool Send(GameCommand command)
    {
        var result = _host.Apply(command);
        LastError = result.Ok ? null : result.Error;
        _network.PollAll();
        Refresh();
        return result.Ok;
    }

    public double Remaining => _host.Engine?.Round.Remaining ?? 0;

    public override void _Process(double delta)
    {
        double dt = delta * TimeScale;
        var r = _host.Engine!.Round;
        string key = $"{r.Index}/{r.Phase}/{r.Current}";
        if (key != _phaseKey) { _phaseKey = key; _sincePhase = 0; }
        _sincePhase += dt;

        foreach (var bot in _bots.Where(b => b.State is not null))
        {
            var view = bot.State!;
            bool pleading = view.Round.Phase == RoundPhase.Plea && view.Round.Queue[view.Round.Current] == bot.Id;
            if (_sincePhase < BotDelay * (pleading ? 2 : 1)) continue;
            foreach (var cmd in SimpleBot.Act(bot.Id, view)) bot.Send(cmd);
        }
        _network.PollAll();
        int before = _host.Engine.State.Version;
        _host.Tick(dt);
        _network.PollAll();
        if (_host.Engine.State.Version != before || View.Version != _host.Engine.State.Version) Refresh();
    }

    private void Refresh()
    {
        View = _host.View!;
        EmitSignal(SignalName.ViewChanged);
    }
}
