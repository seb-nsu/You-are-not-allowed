using System;
using System.Collections.Generic;
using System.Linq;

namespace KommstHierNichtRein.Core.Net;

/// <summary>
/// Netz im Speicher: Jeder Peer sieht jeden. Pakete kommen erst beim nächsten <see cref="INetTransport.Poll"/> an,
/// wie über ein echtes Netz. Optional geht jedes n-te unzuverlässige Paket verloren.
/// </summary>
public sealed class LoopbackNetwork
{
    private readonly Dictionary<string, LoopbackTransport> _peers = new();

    /// <summary>Jedes n-te Paket auf <see cref="Channel.Unreliable"/> verwerfen (0 = keins).</summary>
    public int DropEveryUnreliable { get; set; }
    private int _unreliableCount;

    public LoopbackTransport Join(string peerId)
    {
        if (_peers.ContainsKey(peerId)) throw new ArgumentException($"Peer {peerId} ist schon da", nameof(peerId));
        var peer = new LoopbackTransport(this, peerId);
        foreach (var other in _peers.Values)
        {
            other.Enqueue(new Event(EventKind.Joined, peerId, null));
            peer.Enqueue(new Event(EventKind.Joined, other.LocalPeerId, null));
        }
        _peers[peerId] = peer;
        return peer;
    }

    /// <summary>Alle Peers abarbeiten, bis keine Pakete mehr unterwegs sind.</summary>
    public void PollAll()
    {
        for (int i = 0; i < 100 && _peers.Values.Any(p => p.Pending > 0); i++)
        {
            foreach (var peer in _peers.Values.ToList()) peer.Poll();
        }
    }

    internal IReadOnlyCollection<string> PeersOf(string self) => _peers.Keys.Where(k => k != self).ToList();

    internal void Deliver(string from, string to, byte[] data, Channel channel)
    {
        if (!_peers.TryGetValue(to, out var target)) return;
        if (channel == Channel.Unreliable && DropEveryUnreliable > 0 && ++_unreliableCount % DropEveryUnreliable == 0) return;
        target.Enqueue(new Event(EventKind.Data, from, (byte[])data.Clone()));
    }

    internal void Leave(string peerId)
    {
        if (!_peers.Remove(peerId)) return;
        foreach (var other in _peers.Values) other.Enqueue(new Event(EventKind.Left, peerId, null));
    }

    internal enum EventKind : byte { Joined, Left, Data }

    internal readonly record struct Event(EventKind Kind, string Peer, byte[]? Data);
}

public sealed class LoopbackTransport : INetTransport
{
    private readonly LoopbackNetwork _network;
    private readonly Queue<LoopbackNetwork.Event> _inbox = new();
    private bool _disposed;

    internal LoopbackTransport(LoopbackNetwork network, string id)
    {
        _network = network;
        LocalPeerId = id;
    }

    public string LocalPeerId { get; }
    public IReadOnlyCollection<string> Peers => _disposed ? Array.Empty<string>() : _network.PeersOf(LocalPeerId);
    internal int Pending => _inbox.Count;

    public event Action<string>? PeerJoined;
    public event Action<string>? PeerLeft;
    public event Action<string, byte[]>? Received;

    public void Send(string peerId, byte[] data, Channel channel = Channel.Reliable)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(LoopbackTransport));
        _network.Deliver(LocalPeerId, peerId, data, channel);
    }

    public void Poll()
    {
        while (_inbox.Count > 0)
        {
            var e = _inbox.Dequeue();
            switch (e.Kind)
            {
                case LoopbackNetwork.EventKind.Joined: PeerJoined?.Invoke(e.Peer); break;
                case LoopbackNetwork.EventKind.Left: PeerLeft?.Invoke(e.Peer); break;
                default: Received?.Invoke(e.Peer, e.Data!); break;
            }
        }
    }

    internal void Enqueue(LoopbackNetwork.Event e)
    {
        if (!_disposed) _inbox.Enqueue(e);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _inbox.Clear();
        _network.Leave(LocalPeerId);
    }
}
