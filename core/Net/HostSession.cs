using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Host einer Partie (Konzept 13.3: host-autoritatives P2P). Sammelt die Lobby, startet die <see cref="MatchEngine"/>,
/// nimmt Befehle an und schickt nach jeder Änderung jedem Client seine geschwärzte Sicht. Der Host spielt selbst mit
/// (<see cref="Apply"/>). Abbrüche während der Partie (E-14) und Host-Wechsel kommen nach dem Prototyp.
/// </summary>
public sealed class HostSession
{
    private readonly INetTransport _transport;
    private readonly DeckSet _decks;
    private readonly List<LobbyPlayer> _lobby = new();

    public HostSession(INetTransport transport, DeckSet decks, string hostName)
    {
        _transport = transport;
        _decks = decks;
        _lobby.Add(new LobbyPlayer(transport.LocalPeerId, hostName));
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
    public void Start(MatchSettings? settings = null)
    {
        if (Engine is { State.Finished: false }) throw new InvalidOperationException("Die Partie läuft schon.");
        Engine = new MatchEngine(_decks, _lobby.Select(p => (p.Id, p.Name)).ToList(), settings);
        Engine.State.Night = ++Nights;
        Engine.Changed += _ => Broadcast();
        Broadcast();
    }

    public CommandResult Apply(GameCommand command) =>
        Engine?.Apply(command with { PlayerId = _transport.LocalPeerId }) ?? CommandResult.Fail("Die Partie läuft noch nicht.");

    public void Tick(double seconds) => Engine?.Tick(seconds);

    private void OnReceived(string peer, byte[] data)
    {
        switch (Protocol.Decode(data))
        {
            case HelloMessage hello:
                if (Engine is { State.Finished: false }) Send(peer, new ErrorMessage("Die Partie läuft schon."));
                else if (hello.Protocol != Protocol.Version) Send(peer, new ErrorMessage("Andere Spielversion."));
                else if (_lobby.Count >= NightPlan.MaxPlayers && _lobby.All(p => p.Id != peer)) Send(peer, new ErrorMessage("Die Lobby ist voll."));
                else
                {
                    int known = _lobby.FindIndex(p => p.Id == peer);
                    if (known >= 0) _lobby[known] = new LobbyPlayer(peer, hello.Name);
                    else _lobby.Add(new LobbyPlayer(peer, hello.Name));
                    SendLobby();
                }
                break;
            case CommandMessage cmd:
                if (Engine is null) { Send(peer, new ErrorMessage("Die Partie läuft noch nicht.")); break; }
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
        if (Engine is { State.Finished: false }) return;
        if (_lobby.RemoveAll(p => p.Id == peer) > 0) SendLobby();
    }

    private void SendLobby()
    {
        foreach (var p in _lobby.Skip(1)) Send(p.Id, new LobbyMessage(_lobby.ToList()));
    }

    private void Broadcast()
    {
        foreach (var p in Engine!.State.Players.Where(p => p.Id != _transport.LocalPeerId))
        {
            var bytes = Protocol.Encode(new StateMessage(StateJson.ViewFor(Engine.State, p.Id)));
            LargestSnapshot = Math.Max(LargestSnapshot, bytes.Length);
            _transport.Send(p.Id, bytes);
        }
    }

    private void Send(string peer, NetMessage message) => _transport.Send(peer, Protocol.Encode(message));
}
