using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using KommstHierNichtRein.Core.Net;

namespace KommstHierNichtRein.Net;

/// <summary>
/// <see cref="INetTransport"/> über Godots ENet (Umsetzungsplan 1.1: Test-Transport neben Steam). Stern-Topologie:
/// Der Host nimmt bis zu 7 Clients an, Clients sehen nur den Host. Nach dem Verbinden schickt jede Seite ihre
/// Peer-ID; erst dann gilt der Peer als beigetreten. Kanal 0 ist zuverlässig, Kanal 1 unzuverlässig (Sprache).
/// </summary>
public sealed class EnetTransport : INetTransport
{
    private const byte Handshake = 0;
    private const byte Payload = 1;
    private const int Channels = 2;

    private readonly ENetConnection _connection = new();
    private readonly Dictionary<ENetPacketPeer, string> _ids = new();
    private readonly List<ENetPacketPeer> _pending = new();
    private bool _disposed;

    private EnetTransport(string localId) => LocalPeerId = localId;

    public string LocalPeerId { get; }
    public IReadOnlyCollection<string> Peers => _ids.Values.ToList();
    /// <summary>Port, auf dem der Host lauscht (bei Port 0 vom System vergeben).</summary>
    public int Port => _connection.GetLocalPort();

    public event Action<string>? PeerJoined;
    public event Action<string>? PeerLeft;
    public event Action<string, byte[]>? Received;

    /// <summary>Host auf <paramref name="port"/> (0 = freier Port).</summary>
    public static EnetTransport Host(string localId, int port, string bindAddress = "*")
    {
        var t = new EnetTransport(localId);
        var error = t._connection.CreateHostBound(bindAddress, port, 7, Channels);
        if (error != Error.Ok) throw new InvalidOperationException($"ENet-Host auf Port {port}: {error}");
        return t;
    }

    /// <summary>Client, der sich mit dem Host verbindet.</summary>
    public static EnetTransport Connect(string localId, string address, int port)
    {
        var t = new EnetTransport(localId);
        var error = t._connection.CreateHost(1, Channels);
        if (error != Error.Ok) throw new InvalidOperationException($"ENet-Client: {error}");
        var peer = t._connection.ConnectToHost(address, port, Channels);
        if (peer is null) throw new InvalidOperationException($"ENet: keine Verbindung zu {address}:{port}");
        return t;
    }

    public void Send(string peerId, byte[] data, Channel channel = Channel.Reliable)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(EnetTransport));
        var peer = _ids.FirstOrDefault(p => p.Value == peerId).Key;
        if (peer is null) return;
        var packet = new byte[data.Length + 1];
        packet[0] = Payload;
        Buffer.BlockCopy(data, 0, packet, 1, data.Length);
        bool reliable = channel == Channel.Reliable;
        peer.Send(reliable ? 0 : 1, packet, reliable ? (int)ENetPacketPeer.FlagReliable : (int)ENetPacketPeer.FlagUnsequenced);
    }

    public void Poll()
    {
        if (_disposed) return;
        for (int guard = 0; guard < 1000; guard++)
        {
            var ev = _connection.Service();
            var type = (ENetConnection.EventType)(int)ev[0];
            if (type is ENetConnection.EventType.None or ENetConnection.EventType.Error) break;
            var peer = ev[1].As<ENetPacketPeer>();
            switch (type)
            {
                case ENetConnection.EventType.Connect:
                    _pending.Add(peer);
                    var hello = Encoding.UTF8.GetBytes(LocalPeerId);
                    var packet = new byte[hello.Length + 1];
                    packet[0] = Handshake;
                    Buffer.BlockCopy(hello, 0, packet, 1, hello.Length);
                    peer.Send(0, packet, (int)ENetPacketPeer.FlagReliable);
                    break;
                case ENetConnection.EventType.Disconnect:
                    _pending.Remove(peer);
                    if (_ids.Remove(peer, out var gone)) PeerLeft?.Invoke(gone);
                    break;
                case ENetConnection.EventType.Receive:
                    OnPacket(peer, peer.GetPacket());
                    break;
            }
        }
    }

    private void OnPacket(ENetPacketPeer peer, byte[] packet)
    {
        if (packet.Length == 0) return;
        if (packet[0] == Handshake)
        {
            if (_ids.ContainsKey(peer)) return;
            var id = Encoding.UTF8.GetString(packet, 1, packet.Length - 1);
            if (id.Length == 0 || _ids.ContainsValue(id) || id == LocalPeerId) { peer.PeerDisconnect(); return; }
            _pending.Remove(peer);
            _ids[peer] = id;
            PeerJoined?.Invoke(id);
            return;
        }
        if (packet[0] == Payload && _ids.TryGetValue(peer, out var from)) Received?.Invoke(from, packet[1..]);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var peer in _ids.Keys.Concat(_pending)) peer.PeerDisconnectNow();
        _connection.Flush();
        _connection.Destroy();
        _ids.Clear();
        _pending.Clear();
    }
}
