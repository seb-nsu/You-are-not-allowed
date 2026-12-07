using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Diagnostics;
using KommstHierNichtRein.Diagnostics;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Net;
using KommstHierNichtRein.Core.Workshop;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Match;

/// <summary>
/// Partie aus Sicht dieses Rechners, in drei Formen:
/// <list type="bullet">
/// <item>gegen Bots (<see cref="LocalMatch(int,int)"/>): Du bist Host, die anderen Plätze spielen Bots über das Loopback-Netz;</item>
/// <item>als Netz-Host (<see cref="NetHost"/>): Menschen kommen über einen Transport (Steam), Bots über Loopback, beide
/// über <see cref="MuxTransport"/> an derselben <see cref="HostSession"/>; der Host startet, wenn alle da sind;</item>
/// <item>als Netz-Client (<see cref="NetClient"/>): <see cref="ClientSession"/> zum Host, Befehle gehen an ihn.</item>
/// </list>
/// Bots warten ein paar Sekunden, bevor sie handeln, damit man die Phasen mitbekommt.
/// </summary>
public partial class LocalMatch : Node
{
    /// <summary>Peer-ID des Spielers in der Partie gegen Bots.</summary>
    public const string LocalId = "you";

    private readonly LoopbackNetwork _network = new();
    private readonly List<ClientSession> _bots = new();
    private readonly INetTransport? _remote;
    private readonly string? _remoteHostId;
    private readonly int _startBots;
    private INetTransport? _hostTransport;
    private HostSession? _host;
    private ClientSession? _client;
    private string? _clientError;
    private double _clientRemaining;
    private int _lobbyCount = -1;
    private string _phaseKey = "";
    private double _sincePhase;

    public LocalMatch(int players, int seed)
    {
        Players = Math.Clamp(players, NightPlan.MinPlayers, NightPlan.MaxPlayers);
        Seed = seed;
    }

    public LocalMatch() : this(5, 1) { }

    private LocalMatch(INetTransport remote, string? hostId, int bots, int seed)
    {
        _remote = remote;
        _remoteHostId = hostId;
        _startBots = bots;
        Seed = seed;
    }

    /// <summary>Host über <paramref name="remote"/> (Steam), mit <paramref name="bots"/> Bots von Anfang an.</summary>
    public static LocalMatch NetHost(INetTransport remote, int bots, int seed) => new(remote, null, bots, seed);

    /// <summary>Client beim Host <paramref name="hostId"/>.</summary>
    public static LocalMatch NetClient(INetTransport remote, string hostId) => new(remote, hostId, 0, 0);

    public int Players { get; }
    public int Seed { get; }
    /// <summary>Nur das Stream-Safe-Deck (öffentliche Lobby „Stream-Safe“, 5.5).</summary>
    public bool StreamSafe { get; set; }
    /// <summary>Eigener Türsteher-Stempel aus dem Karrierelevel (5.6).</summary>
    public string? Stamp { get; set; }
    /// <summary>VIP-Kordel an der Tür, wenn dieser Rechner Host ist (5.6).</summary>
    public string? Rope { get; set; }
    /// <summary>Über das Karrierelevel freigeschaltete Clubs, die zu den Startclubs in die Rotation kommen (5.6).</summary>
    public IReadOnlyList<string> ExtraClubs { get; set; } = Array.Empty<string>();

    private MatchSettings Settings()
    {
        var clubs = ExtraClubs.Count == 0
            ? new List<string>()
            : Decks.Clubs.Where(c => c.Prototype).Select(c => c.Id).Concat(ExtraClubs.Where(id => Decks.Clubs.Any(c => c.Id == id))).Distinct().ToList();
        return new MatchSettings { Seed = Seed, StreamSafe = StreamSafe, StreamerMode = StreamerMode, Rope = Rope, ClubIds = clubs };
    }
    /// <summary>Streamer-Modus (5.4): Der Twitch-Chat wählt den Publikumsliebling (<see cref="Streaming.StreamerMode"/>).</summary>
    public bool StreamerMode { get; set; }
    /// <summary>Zeitraffer für Tests.</summary>
    public double TimeScale { get; set; } = 1;
    /// <summary>So lange warten Bots, bevor sie in einer neuen Phase handeln (Plädoyer eines Bots: doppelt).</summary>
    public double BotDelay { get; set; } = 2.5;
    /// <summary>Name in der Lobby (Steam-Name im Netz).</summary>
    public string? PlayerName { get; set; }

    /// <summary>Eigene Peer-ID: <see cref="LocalId"/> gegen Bots, sonst die des Transports (SteamID).</summary>
    public string MyId => _remote?.LocalPeerId ?? LocalId;
    public bool Networked => _remote is not null;
    public bool IsHost => _host is not null || _remoteHostId is null;
    /// <summary>Aktueller Host der Nacht (wechselt bei Host-Migration).</summary>
    public string HostId => _host is not null ? MyId : _client?.HostId ?? _remoteHostId ?? MyId;
    /// <summary>Dieser Rechner hat als Nachfolger die Nacht übernommen (3.6).</summary>
    public event Action? BecameHost;
    public bool Started => View is not null;
    public IReadOnlyList<LobbyPlayer> Lobby => _host?.Lobby ?? _client?.Lobby ?? (IReadOnlyList<LobbyPlayer>)Array.Empty<LobbyPlayer>();

    public DeckSet Decks
    {
        get => _decks;
        private set { _decks = value; _texts = null; }
    }
    private DeckSet _decks = null!;
    private DeckSet? _baseDecks;
    private Cards.CardTexts? _texts;

    /// <summary>Kartentexte zu <see cref="Decks"/> (mit Workshop-Paketen), neu, sobald Pakete ankommen.</summary>
    public Cards.CardTexts Texts => _texts ??= new Cards.CardTexts(Decks);

    /// <summary>Aktive eigene Kartenpakete als JSON (Workshop 5.3); nur als Host wirksam.</summary>
    public IReadOnlyList<string> Packs { get; set; } = Array.Empty<string>();
    /// <summary>Fehler beim Laden der Pakete (kaputte fallen weg).</summary>
    public IReadOnlyList<string> PackErrors { get; private set; } = Array.Empty<string>();

    private void UsePacks()
    {
        if (Packs.Count == 0 || _host is null) return;
        PackErrors = _host.SetPacks(Packs);
        foreach (var e in PackErrors) GD.PushWarning("Kartenpaket: " + e);
        Decks = _host.Decks;
    }

    /// <summary>Client: Pakete vom Host in die eigenen Karten mischen.</summary>
    private void OnPacks(IReadOnlyList<string> packs)
    {
        _baseDecks ??= Decks;
        var (read, errors) = Core.Workshop.DeckPacks.Read(packs, _baseDecks.Tags.RoleTags);
        PackErrors = errors;
        Decks = _baseDecks.WithPacks(read);
    }
    /// <summary>Eigene geschwärzte Sicht; <c>null</c>, solange die Partie noch nicht läuft (Lobby).</summary>
    public MatchState View { get; private set; } = null!;
    public string? LastError { get; private set; }

    [Signal]
    public delegate void ViewChangedEventHandler();

    /// <summary>Lobby hat sich geändert (vor dem Start).</summary>
    [Signal]
    public delegate void LobbyChangedEventHandler();

    public override void _Ready()
    {
        Decks = CardData.Load();
        string name = PlayerName ?? Tr("PLAYER_YOU");
        if (_remote is null)
        {
            _hostTransport = _network.Join(LocalId);
            _host = new HostSession(_hostTransport, Decks, name, Stamp);
            UsePacks();
            for (int i = 1; i < Players; i++) AddBot();
            _network.PollAll();
            _host.Start(Settings());
            _network.PollAll();
            Refresh();
        }
        else if (IsHost)
        {
            _hostTransport = new MuxTransport(_remote, _network.Join(MyId));
            _host = new HostSession(_hostTransport, Decks, name, Stamp);
            UsePacks();
            for (int i = 0; i < _startBots; i++) AddBot();
        }
        else
        {
            _client = new ClientSession(_remote, _remoteHostId!, name, Stamp);
            _client.PacksReceived += OnPacks;
            _client.StateChanged += state =>
            {
                _clientRemaining = state.Round.Remaining;
                Refresh();
            };
            // Host-Migration (3.6): Ist dieser Rechner laut Nachfolge-Liste dran, übernimmt er die Nacht.
            _client.TakeOver += (mirror, oldHost) =>
            {
                GD.Print($"HOST-MIGRATION: übernehme von {oldHost} (Nacht {mirror.Night}, Version {mirror.Version})");
                NetLog.Add(ConnectionEvent.HostMigration, oldHost, $"ich übernehme (Nacht {mirror.Night}, Version {mirror.Version})");
                var packs = _client.Packs;
                _client = null;
                _hostTransport = _remote;
                _host = HostSession.Resume(_remote, Decks, mirror, oldHost, Settings(), packs);
                Refresh();
                BecameHost?.Invoke();
            };
            _client.HostChanged += host =>
            {
                GD.Print($"HOST-MIGRATION: neuer Host {host}");
                NetLog.Add(ConnectionEvent.HostMigration, host, "neuer Host");
            };
            _client.KickedOut += () =>
            {
                GD.Print("RAUSGEWORFEN");
                NetLog.Add(ConnectionEvent.Kicked, MyId, "vom Host rausgeworfen");
                LastError = Tr("SAFETY_KICKED");
                _clientError = _client.LastError;
                Kicked?.Invoke();
                EmitSignal(SignalName.LobbyChanged);
            };
        }
    }

    private static readonly string[] BotNames = { "Mia", "Ole", "Kemal", "Jule", "Sven", "Paula", "Tarek" };

    /// <summary>Bot in die Lobby holen (nur Host, nur vor dem Start).</summary>
    public bool AddBot()
    {
        if (_host is null || Started || _host.Lobby.Count >= NightPlan.MaxPlayers) return false;
        int n = _bots.Count + 1;
        _bots.Add(new ClientSession(_network.Join($"bot{n}"), MyId, BotNames[(n - 1) % BotNames.Length]));
        _network.PollAll();
        return true;
    }

    /// <summary>Dieser Spieler wurde vom Host rausgeworfen (3.8).</summary>
    public event Action? Kicked;
    public bool WasKicked => _client?.Kicked ?? false;

    /// <summary>Host wirft einen Spieler raus (3.8); Bots gehen auch.</summary>
    public bool Kick(string playerId)
    {
        if (_host is null || !_host.Kick(playerId)) return false;
        GD.Print($"RAUSWURF: {playerId}");
        if (Networked) NetLog.Add(ConnectionEvent.Kicked, playerId, "von mir rausgeworfen");
        _bots.RemoveAll(b => b.Id == playerId);
        PollNetwork();
        EmitSignal(SignalName.LobbyChanged);
        if (Started) Refresh();
        return true;
    }

    /// <summary>Bot auf diesem Rechner (gegen Bots: alle außer dir). Bots haben keine Stimme zum Stummschalten.</summary>
    public bool IsBot(string playerId) => !Networked ? playerId != LocalId : _bots.Any(b => b.Id == playerId);

    /// <summary>Darf die Stimme von <paramref name="playerId"/> hier zu hören sein? Nur Mitspieler, nicht Rausgeworfene.</summary>
    public bool MayHear(string playerId)
    {
        if (_host?.Banned.Contains(playerId) == true || View?.Banned.Contains(playerId) == true) return false;
        if (Started && View!.Players.Exists(p => p.Id == playerId)) return true;
        return Lobby.Any(p => p.Id == playerId);
    }

    /// <summary>Host startet die Partie mit allen in der Lobby.</summary>
    public bool StartMatch()
    {
        if (_host is null || Started) return false;
        PollNetwork();
        if (_host.Lobby.Count < NightPlan.MinPlayers)
        {
            LastError = string.Format(Tr("LOBBY_TOO_FEW"), NightPlan.MinPlayers);
            EmitSignal(SignalName.LobbyChanged);
            return false;
        }
        _host.Start(Settings());
        PollNetwork();
        Refresh();
        return true;
    }

    /// <summary>Befehl des lokalen Spielers. Als Client kommt ein Fehler erst mit der Antwort des Hosts.</summary>
    public bool Send(GameCommand command)
    {
        if (_client is not null)
        {
            _client.Send(command);
            return true;
        }
        var result = _host!.Apply(command);
        LastError = result.Ok ? null : result.Error;
        PollNetwork();
        Refresh();
        return result.Ok;
    }

    public double Remaining => _host?.Engine?.Round.Remaining ?? Math.Max(0, _clientRemaining);

    private void PollNetwork()
    {
        _hostTransport?.Poll();
        _network.PollAll();
        if (!ReferenceEquals(_hostTransport, _remote)) _remote?.Poll();
    }

    public override void _Process(double delta)
    {
        double dt = delta * TimeScale;
        PollNetwork();

        if (_client is not null)
        {
            _clientRemaining -= dt;
            if (_client.LastError != _clientError && !_client.Kicked)
            {
                _clientError = _client.LastError;
                LastError = _clientError;
                if (_clientError is not null) NetLog.Add(ConnectionEvent.Error, HostId, _clientError);
                if (Started) EmitSignal(SignalName.ViewChanged);
            }
            CheckLobby();
            return;
        }

        var engine = _host?.Engine;
        if (engine is null)
        {
            CheckLobby();
            return;
        }
        var r = engine.Round;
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
        PollNetwork();
        int before = engine.State.Version;
        _host!.Tick(dt);
        PollNetwork();
        if (engine.State.Version != before || View is null || View.Version != engine.State.Version) Refresh();
    }

    private void CheckLobby()
    {
        int count = Lobby.Count;
        if (count == _lobbyCount) return;
        _lobbyCount = count;
        EmitSignal(SignalName.LobbyChanged);
    }

    private void Refresh()
    {
        var view = _host is not null ? _host.View : _client!.State;
        if (view is null) return;
        if (Networked) LogAbsence(view);
        View = view;
        EmitSignal(SignalName.ViewChanged);
    }

    private readonly HashSet<string> _away = new();

    /// <summary>Wer gerade als „Auf Toilette“ gilt, kommt mit Wechseln ins Verbindungs-Log (4.2).</summary>
    private void LogAbsence(MatchState view)
    {
        foreach (var p in view.Players)
        {
            if (p.Away && _away.Add(p.Id)) NetLog.Add(ConnectionEvent.Away, p.Id, $"Runde {view.Round.Index + 1}, {view.Round.Phase}");
            else if (!p.Away && _away.Remove(p.Id)) NetLog.Add(ConnectionEvent.Back, p.Id, $"Runde {view.Round.Index + 1}, {view.Round.Phase}");
        }
    }

    public override void _ExitTree()
    {
        _hostTransport?.Dispose();
        if (_hostTransport is null) _remote?.Dispose();
    }
}
