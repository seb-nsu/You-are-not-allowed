using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Legt mehrere Transporte mit derselben lokalen Peer-ID zu einem zusammen, z. B. Steam für Menschen und Loopback
/// für Bots, damit eine <see cref="HostSession"/> beide bedient. Senden geht an den Transport, der den Peer kennt;
/// Ereignisse aller Transporte kommen hier an.
/// </summary>
public sealed class MuxTransport : INetTransport
{
    private readonly INetTransport[] _parts;

    public MuxTransport(params INetTransport[] parts)
    {
        if (parts.Length == 0) throw new ArgumentException("Mindestens ein Transport.", nameof(parts));
        if (parts.Any(p => p.LocalPeerId != parts[0].LocalPeerId))
            throw new ArgumentException("Alle Transporte brauchen dieselbe lokale Peer-ID.", nameof(parts));
        _parts = parts;
        foreach (var p in parts)
        {
            p.PeerJoined += id => PeerJoined?.Invoke(id);
            p.PeerLeft += id => PeerLeft?.Invoke(id);
            p.Received += (id, data) => Received?.Invoke(id, data);
        }
    }

    public string LocalPeerId => _parts[0].LocalPeerId;
    public IReadOnlyCollection<string> Peers => _parts.SelectMany(p => p.Peers).Distinct().ToList();

    public event Action<string>? PeerJoined;
    public event Action<string>? PeerLeft;
    public event Action<string, byte[]>? Received;

    public void Send(string peerId, byte[] data, Channel channel = Channel.Reliable)
    {
        var part = _parts.FirstOrDefault(p => p.Peers.Contains(peerId));
        part?.Send(peerId, data, channel);
    }

    public void Poll()
    {
        foreach (var p in _parts) p.Poll();
    }

    public void Dispose()
    {
        foreach (var p in _parts) p.Dispose();
    }
}
