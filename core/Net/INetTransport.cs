using System;
using System.Collections.Generic;

namespace KommstHierNichtRein.Core.Net;

/// <summary>Zustellart eines Pakets: Spielzustand zuverlässig und geordnet, Sprache später unzuverlässig.</summary>
public enum Channel : byte
{
    Reliable,
    Unreliable,
}

/// <summary>
/// Netz für bis zu 8 Peers (Umsetzungsplan 1.1). Umsetzungen: <see cref="LoopbackNetwork"/> für Tests, ENet und
/// Steam Networking Sockets im Spiel (<c>game/src/Net/</c>). Ereignisse kommen nur aus <see cref="Poll"/>, damit
/// alles auf dem Spiel-Thread läuft.
/// </summary>
public interface INetTransport : IDisposable
{
    string LocalPeerId { get; }
    IReadOnlyCollection<string> Peers { get; }
    void Send(string peerId, byte[] data, Channel channel = Channel.Reliable);
    void Poll();
    event Action<string>? PeerJoined;
    event Action<string>? PeerLeft;
    event Action<string, byte[]>? Received;
}
