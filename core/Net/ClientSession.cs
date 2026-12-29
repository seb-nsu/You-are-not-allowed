using System;
using System.Collections.Generic;
using System.Linq;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Net;

/// <summary>Client einer Partie: meldet sich beim Host, schickt Befehle, hält den zuletzt empfangenen Zustand.</summary>
public sealed class ClientSession
{
    private readonly INetTransport _transport;
    private string _hostId;

    public ClientSession(INetTransport transport, string hostId, string name, string? stamp = null)
    {
        _stamp = stamp;
        _transport = transport;
        _hostId = hostId;
        _name = name;
        transport.Received += OnReceived;
        // Ist der Host schon verbunden, geht das Hello sofort raus, sonst sobald er auftaucht (ENet braucht einen Handshake).
        transport.PeerJoined += OnPeerJoined;
        transport.PeerLeft += OnPeerLeft;
        if (transport.Peers.Contains(hostId)) SendHello();
    }

    private readonly string _name;
    private readonly string? _stamp;
    private bool _helloSent;

    private void SendHello()
    {
        if (_helloSent) return;
        _helloSent = true;
        Send(new HelloMessage(_name, Protocol.Version, _stamp));
    }

    public string Id => _transport.LocalPeerId;
    /// <summary>Aktueller Host (ändert sich bei Host-Migration).</summary>
    public string HostId => _hostId;
    /// <summary>Ungeschwärzter Zustand, falls dieser Client als Nächster übernehmen würde (3.6).</summary>
    public MatchState? Mirror { get; private set; }
    /// <summary>Nach einem Host-Wechsel gilt der erste Stand des neuen Hosts, auch wenn seine Version kleiner ist.</summary>
    private bool _newHost;

    /// <summary>
    /// Der Host ist weg und dieser Client ist laut Nachfolge-Liste dran. Der Aufrufer legt mit
    /// <see cref="HostSession.Resume"/> die neue Host-Sitzung an (Spiegel, alter Host). Danach ist dieser Client abgemeldet.
    /// </summary>
    public event Action<MatchState, string>? TakeOver;
    /// <summary>Der Host hat gewechselt (neuer Host, nicht dieser Client).</summary>
    public event Action<string>? HostChanged;

    private void OnPeerJoined(string peer)
    {
        if (peer == _hostId) SendHello();
    }

    /// <summary>
    /// Host weg mitten in der Nacht: Alle rechnen mit derselben Nachfolge-Liste den neuen Host aus. Ist es dieser Client
    /// und liegt ein Spiegel vor, übernimmt er; sonst meldet er sich beim neuen Host neu an.
    /// </summary>
    private void OnPeerLeft(string peer)
    {
        if (peer != _hostId || State is not { Finished: false }) return;
        var connected = _transport.Peers.Append(Id).ToList();
        // Der Spiegel kommt nur, solange dieser Client Nachfolger ist; danach kann der normale Stand neuer sein.
        var basis = Mirror is { } m && (m.Night > State.Night || (m.Night == State.Night && m.Version >= State.Version)) ? m : State;
        string? next = HostSession.NextHost(basis, peer, connected);
        if (next is null) { LastError = "Host weg, niemand kann übernehmen."; return; }
        if (next == Id)
        {
            if (Mirror is null) { LastError = "Host weg, aber kein Spiegel zum Übernehmen."; return; }
            Detach();
            TakeOver?.Invoke(Mirror, peer);
            return;
        }
        _hostId = next;
        _helloSent = false;
        _newHost = true;
        HostChanged?.Invoke(next);
        if (_transport.Peers.Contains(next)) SendHello();
    }

    /// <summary>Löst den Client vom Transport (bei Übernahme als Host).</summary>
    public void Detach()
    {
        _transport.Received -= OnReceived;
        _transport.PeerJoined -= OnPeerJoined;
        _transport.PeerLeft -= OnPeerLeft;
    }
    public IReadOnlyList<LobbyPlayer> Lobby { get; private set; } = Array.Empty<LobbyPlayer>();
    public MatchState? State { get; private set; }
    public string? LastError { get; private set; }

    public event Action<MatchState>? StateChanged;
    /// <summary>Der Host hat diesen Spieler rausgeworfen (3.8); der Client ist danach abgemeldet.</summary>
    public event Action? KickedOut;
    /// <summary>Kartenpakete des Hosts (5.3); kommen vor dem Zustand der Nacht, für die sie gelten.</summary>
    public event Action<IReadOnlyList<string>>? PacksReceived;
    public IReadOnlyList<string> Packs { get; private set; } = Array.Empty<string>();
    public bool Kicked { get; private set; }

    public void Send(GameCommand command) =>
        Send(new CommandMessage(command, State is not null && PleaRef.Needed(command) ? PleaRef.Of(State) : null));

    private void Send(NetMessage message) => _transport.Send(_hostId, Protocol.Encode(message));

    private void OnReceived(string peer, byte[] data)
    {
        if (peer != _hostId) return;
        switch (Protocol.Decode(data))
        {
            case LobbyMessage lobby:
                Lobby = lobby.Players;
                break;
            case StateMessage state when _newHost || State is null || state.State.Night > State.Night
                                         || (state.State.Night == State.Night && state.State.Version >= State.Version):
                State = state.State;
                _newHost = false;
                StateChanged?.Invoke(State);
                break;
            case KickedMessage:
                Kicked = true;
                LastError = "Du wurdest rausgeworfen.";
                Detach();
                KickedOut?.Invoke();
                break;
            case PacksMessage packs:
                Packs = packs.Packs;
                PacksReceived?.Invoke(Packs);
                break;
            case ErrorMessage error:
                LastError = error.Reason;
                break;
            case MirrorMessage mirror when Mirror is null || mirror.State.Night > Mirror.Night
                                           || (mirror.State.Night == Mirror.Night && mirror.State.Version >= Mirror.Version):
                Mirror = mirror.State;
                break;
        }
    }
}
