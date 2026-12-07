using System;
using System.Collections.Generic;
using KommstHierNichtRein.Core.Match;

namespace KommstHierNichtRein.Core.Net;

/// <summary>Client einer Partie: meldet sich beim Host, schickt Befehle, hält den zuletzt empfangenen Zustand.</summary>
public sealed class ClientSession
{
    private readonly INetTransport _transport;
    private readonly string _hostId;

    public ClientSession(INetTransport transport, string hostId, string name)
    {
        _transport = transport;
        _hostId = hostId;
        transport.Received += OnReceived;
        Send(new HelloMessage(name, Protocol.Version));
    }

    public string Id => _transport.LocalPeerId;
    public IReadOnlyList<LobbyPlayer> Lobby { get; private set; } = Array.Empty<LobbyPlayer>();
    public MatchState? State { get; private set; }
    public string? LastError { get; private set; }

    public event Action<MatchState>? StateChanged;

    public void Send(GameCommand command) => Send(new CommandMessage(command));

    private void Send(NetMessage message) => _transport.Send(_hostId, Protocol.Encode(message));

    private void OnReceived(string peer, byte[] data)
    {
        if (peer != _hostId) return;
        switch (Protocol.Decode(data))
        {
            case LobbyMessage lobby:
                Lobby = lobby.Players;
                break;
            case StateMessage state when State is null || state.State.Version >= State.Version:
                State = state.State;
                StateChanged?.Invoke(State);
                break;
            case ErrorMessage error:
                LastError = error.Reason;
                break;
        }
    }
}
