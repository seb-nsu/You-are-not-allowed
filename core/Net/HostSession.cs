using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Workshop;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Host einer Partie (Konzept 13.3: host-autoritatives P2P). Sammelt die Lobby, startet die <see cref="MatchEngine"/>,
/// nimmt Befehle an und schickt nach jeder Änderung jedem Client seine geschwärzte Sicht. Der Host spielt selbst mit
/// (<see cref="Apply"/>). Abbrüche während der Partie (E-14) und Host-Wechsel kommen nach dem Prototyp.
/// </summary>
public sealed class HostSession
{
    private readonly INetTransport _transport;
    private DeckSet _decks;
    private readonly List<LobbyPlayer> _lobby = new();
    private readonly HashSet<string> _banned = new();

    public HostSession(INetTransport transport, DeckSet decks, string hostName, string? hostStamp = null)
    {
        _transport = transport;
        _decks = decks;
        _lobby.Add(new LobbyPlayer(transport.LocalPeerId, hostName, hostStamp));
        transport.Received += OnReceived;
        transport.PeerLeft += OnPeerLeft;
    }

    public IReadOnlyList<LobbyPlayer> Lobby => _lobby;
    public MatchEngine? Engine { get; private set; }
    /// <summary>Sicht des Hosts als Spieler.</summary>
    public MatchState? View => Engine is null ? null : StateJson.ViewFor(Engine.State, _transport.LocalPeerId);
    /// <summary>Größter verschickter Snapshot in Bytes (Ziel: unter <see cref="StateJson.MaxSnapshotBytes"/>).</summary>
    public int LargestSnapshot { get; private set; }
    /// <summary>Gestartete Nächte in dieser Lobby.</summary>
    public int Nights { get; private set; }

    /// <summary>Startet eine Nacht; nach dem Ende einer Nacht startet derselbe Aufruf die Revanche mit derselben Lobby.</summary>
    /// <summary>
    /// Host-Migration (3.6): Dieser Rechner übernimmt die laufende Nacht aus dem gespiegelten Zustand. Der alte Host gilt
    /// als weg; die anderen melden sich mit einem neuen Hello wieder an.
    /// </summary>
    public static HostSession Resume(INetTransport transport, DeckSet decks, MatchState mirror, string oldHostId, MatchSettings? settings = null,
        IReadOnlyList<string>? packs = null)
    {
        var me = mirror.Players.First(p => p.Id == transport.LocalPeerId);
        var host = new HostSession(transport, decks, me.Name, me.Stamp);
        host._banned.UnionWith(mirror.Banned);
        foreach (var p in mirror.Players.Where(p => p.Id != me.Id && !host._banned.Contains(p.Id))) host._lobby.Add(new LobbyPlayer(p.Id, p.Name, p.Stamp));
        host.Nights = mirror.Night;
        // Die Pakete hat jeder schon; der neue Host schickt sie nur an Nachzügler weiter (Karten stecken in decks).
        host._packs = packs ?? Array.Empty<string>();
        host._settings = settings;
        host.Engine = MatchEngine.Resume(decks, mirror, settings);
        host.Engine.Changed += _ => host.Broadcast();
        // Wer jetzt nicht verbunden ist, steht als Pappaufsteller da, bis er sich meldet.
        foreach (var p in mirror.Players.Where(p => p.Id != me.Id && p.Id != oldHostId && !transport.Peers.Contains(p.Id)))
            host.Engine.SetAway(p.Id, true);
        host.Engine.TakeOver(me.Id, oldHostId);
        return host;
    }

    private MatchSettings? _settings;
    private IReadOnlyList<string> _packs = Array.Empty<string>();
    private DeckSet? _baseDecks;

    /// <summary>Aktive Kartenpakete (5.3) als JSON. Fehlerhafte fallen weg.</summary>
    public IReadOnlyList<string> Packs => _packs;

    /// <summary>
    /// Kartenpakete für die nächste Nacht setzen (nur vor dem Start). Sie gehen sofort an alle in der Lobby, damit jeder
    /// die Texte hat, bevor die erste Karte gezogen wird. Gibt die Fehler kaputter Pakete zurück.
    /// </summary>
    public IReadOnlyList<string> SetPacks(IReadOnlyList<string> packs)
    {
        if (Engine is { State.Finished: false }) throw new InvalidOperationException("Die Partie läuft schon.");
        _baseDecks ??= _decks;
        var good = new List<string>();
        var read = new List<DeckPack>();
        var errors = new List<string>();
        foreach (var json in packs)
        {
            var (one, problems) = DeckPacks.Read(new[] { json }, _baseDecks.Tags.RoleTags);
            if (problems.Count > 0) { errors.AddRange(problems); continue; }
            good.Add(json);
            read.AddRange(one);
        }
        _packs = good;
        _decks = _baseDecks.WithPacks(read);
        foreach (var p in _lobby.Skip(1)) Send(p.Id, new PacksMessage(_packs));
        return errors;
    }

    /// <summary>Karten der nächsten Nacht: Grunddeck plus Pakete.</summary>
    public DeckSet Decks => _decks;

    public void Start(MatchSettings? settings = null)
    {
        if (Engine is { State.Finished: false }) throw new InvalidOperationException("Die Partie läuft schon.");
        Engine = new MatchEngine(_decks, _lobby.Select(p => (p.Id, p.Name)).ToList(), settings);
        Engine.State.Night = ++Nights;
        Engine.State.MatchId = Guid.NewGuid().ToString("N")[..12];
        foreach (var p in Engine.State.Players) p.Stamp = _lobby.First(l => l.Id == p.Id).Stamp;
        Engine.State.Banned.AddRange(_banned);
        Engine.Changed += _ => Broadcast();
        Broadcast();
    }

    /// <summary>Gebannt in dieser Lobby (3.8).</summary>
    public IReadOnlyCollection<string> Banned => _banned;

    /// <summary>
    /// Rauswerfen (3.8): Der Spieler bekommt <see cref="KickedMessage"/>, verschwindet aus der Lobby und kommt nicht wieder
    /// rein. Mitten in der Nacht bleibt er als Abwesender stehen (wie bei einem Abbruch) und wird nie Host.
    /// </summary>
    public bool Kick(string playerId)
    {
        if (playerId == _transport.LocalPeerId || !_banned.Add(playerId)) return false;
        Send(playerId, new KickedMessage());
        _lobby.RemoveAll(p => p.Id == playerId);
        if (Engine is { State.Finished: false } engine && engine.State.Players.Any(p => p.Id == playerId)) engine.Ban(playerId);
        else SendLobby();
        return true;
    }

    public CommandResult Apply(GameCommand command) =>
        Engine?.Apply(command with { PlayerId = _transport.LocalPeerId }) ?? CommandResult.Fail("Die Partie läuft noch nicht.");

    public void Tick(double seconds) => Engine?.Tick(seconds);

    private void OnReceived(string peer, byte[] data)
    {
        var message = Protocol.Decode(data);
        if (_banned.Contains(peer))
        {
            if (message is HelloMessage) Send(peer, new KickedMessage());
            return;
        }
        switch (message)
        {
            case HelloMessage hello when Engine is { State.Finished: false } && Engine.State.Players.Any(p => p.Id == peer):
                // Reconnect (3.6): Wer zur Nacht gehört, kommt zurück; sein Pappaufsteller verschwindet.
                if (hello.Protocol != Protocol.Version) { Send(peer, new ErrorMessage("Andere Spielversion.")); break; }
                Engine.SetAway(peer, false);
                Broadcast();
                break;
            case HelloMessage hello:
                if (Engine is { State.Finished: false }) Send(peer, new ErrorMessage("Die Partie läuft schon."));
                else if (hello.Protocol != Protocol.Version) Send(peer, new ErrorMessage("Andere Spielversion."));
                else if (_lobby.Count >= NightPlan.MaxPlayers && _lobby.All(p => p.Id != peer)) Send(peer, new ErrorMessage("Die Lobby ist voll."));
                else
                {
                    int known = _lobby.FindIndex(p => p.Id == peer);
                    if (known >= 0) _lobby[known] = new LobbyPlayer(peer, hello.Name, hello.Stamp);
                    else _lobby.Add(new LobbyPlayer(peer, hello.Name, hello.Stamp));
                    if (_packs.Count > 0) Send(peer, new PacksMessage(_packs));
                    SendLobby();
                    // Wer nach dem Ende einer Nacht zurückkommt, sieht noch deren Ergebnis.
                    if (Engine is { State.Finished: true } done && done.State.Players.Any(p => p.Id == peer))
                        Send(peer, new StateMessage(StateJson.ViewFor(done.State, peer)));
                }
                break;
            case CommandMessage cmd:
                if (Engine is null) { Send(peer, new ErrorMessage("Die Partie läuft noch nicht.")); break; }
                if (cmd.Plea is { } plea && PleaRef.Needed(cmd.Command) && plea != PleaRef.Of(Engine.State))
                {
                    Send(peer, new ErrorMessage("Zu spät, es ist schon weitergegangen."));
                    break;
                }
                var result = Engine.Apply(cmd.Command with { PlayerId = peer });
                if (!result.Ok) Send(peer, new ErrorMessage(result.Error!));
                break;
            default:
                Send(peer, new ErrorMessage("Unbekannte Nachricht."));
                break;
        }
    }

    private void OnPeerLeft(string peer)
    {
        if (Engine is { State.Finished: false })
        {
            Engine.SetAway(peer, true);
            return;
        }
        if (_lobby.RemoveAll(p => p.Id == peer) > 0) SendLobby();
    }

    private void SendLobby()
    {
        foreach (var p in _lobby.Skip(1)) Send(p.Id, new LobbyMessage(_lobby.ToList()));
    }

    private void Broadcast()
    {
        var peers = _transport.Peers;
        foreach (var p in Engine!.State.Players.Where(p => p.Id != _transport.LocalPeerId && peers.Contains(p.Id) && !_banned.Contains(p.Id)))
        {
            var bytes = Protocol.Encode(new StateMessage(StateJson.ViewFor(Engine.State, p.Id)));
            LargestSnapshot = Math.Max(LargestSnapshot, bytes.Length);
            _transport.Send(p.Id, bytes);
        }
        if (NextHost(Engine.State, _transport.LocalPeerId, peers) is { } successor)
            _transport.Send(successor, Protocol.Encode(new MirrorMessage(Engine.State)));
    }

    /// <summary>
    /// Wer übernimmt, wenn <paramref name="leaving"/> ausfällt: der erste in der Nachfolge-Liste, der nicht weg ist und
    /// verbunden ist. Alle Clients rechnen mit derselben Liste und kommen so auf denselben Nachfolger.
    /// </summary>
    public static string? NextHost(MatchState state, string leaving, IReadOnlyCollection<string> connected) =>
        state.Successors.FirstOrDefault(id => id != leaving && connected.Contains(id)
                                              && state.Players.Any(p => p.Id == id && !p.Away));

    /// <summary>Gibt den Transport frei (vor dem Wechsel der Rolle).</summary>
    public void Detach()
    {
        _transport.Received -= OnReceived;
        _transport.PeerLeft -= OnPeerLeft;
    }

    private void Send(string peer, NetMessage message) => _transport.Send(peer, Protocol.Encode(message));
}
