using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;
using KommstHierNichtRein.Core.Net;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// <see cref="INetTransport"/> über Steam Networking Messages (Umsetzungsplan 1.1): Verbindungen baut Steam selbst auf,
/// über Valves Relay (SDR), ohne eigene Server und ohne offene Ports. Peer-ID ist die SteamID als Zahl-String.
/// Peers sind die anderen Mitglieder der <see cref="SteamLobby"/>; nur von ihnen nimmt der Transport Sitzungen an.
/// Jeder Transport lauscht auf einem eigenen Steam-Kanal: <see cref="GameChannel"/> für den Spielzustand,
/// <see cref="VoiceChannel"/> für Sprache, damit Sprachpakete nie bei der <see cref="HostSession"/> landen.
/// <see cref="Channel.Reliable"/> geht zuverlässig und geordnet, <see cref="Channel.Unreliable"/> unzuverlässig ohne
/// Verzögerung (wie Kanal 1 bei <c>EnetTransport</c>).
/// </summary>
public sealed class SteamTransport : INetTransport
{
    public const int GameChannel = 0;
    public const int VoiceChannel = 1;

    private readonly SteamLobby _lobby;
    private readonly int _steamChannel;
    private readonly IntPtr[] _messages = new IntPtr[64];
    private readonly Queue<(bool joined, string peer)> _peerEvents = new();
    private readonly HashSet<string> _peers = new();
    private readonly Callback<SteamNetworkingMessagesSessionRequest_t> _sessionRequest;
    private readonly Callback<SteamNetworkingMessagesSessionFailed_t> _sessionFailed;
    private bool _disposed;

    public SteamTransport(SteamLobby lobby, int steamChannel)
    {
        _lobby = lobby;
        _steamChannel = steamChannel;
        LocalPeerId = SteamService.Me.m_SteamID.ToString();
        _sessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
        _sessionFailed = Callback<SteamNetworkingMessagesSessionFailed_t>.Create(OnSessionFailed);
        lobby.MemberJoined += OnMemberJoined;
        lobby.MemberLeft += OnMemberLeft;
        foreach (var m in lobby.Members) OnMemberJoined(m);
    }

    public string LocalPeerId { get; }
    public IReadOnlyCollection<string> Peers => _peers.ToList();
    /// <summary>Gesendete und empfangene Bytes (für die Anzeige im Voice-Test).</summary>
    public long BytesSent { get; private set; }
    public long BytesReceived { get; private set; }

    public event Action<string>? PeerJoined;
    public event Action<string>? PeerLeft;
    public event Action<string, byte[]>? Received;

    private void OnMemberJoined(CSteamID id)
    {
        var peer = id.m_SteamID.ToString();
        if (peer != LocalPeerId) _peerEvents.Enqueue((true, peer));
    }

    private void OnMemberLeft(CSteamID id)
    {
        var peer = id.m_SteamID.ToString();
        if (peer != LocalPeerId) _peerEvents.Enqueue((false, peer));
    }

    private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t r)
    {
        var remote = r.m_identityRemote;
        var from = remote.GetSteamID();
        if (_lobby.Members.Contains(from)) SteamNetworkingMessages.AcceptSessionWithUser(ref remote);
        else GD.PushWarning($"Steam: Sitzung von {from.m_SteamID} abgelehnt (nicht in der Lobby)");
    }

    private static void OnSessionFailed(SteamNetworkingMessagesSessionFailed_t r) =>
        GD.PushWarning($"Steam: Sitzung mit {r.m_info.m_identityRemote.GetSteamID().m_SteamID} getrennt ({r.m_info.m_eEndReason})");

    public void Send(string peerId, byte[] data, Channel channel = Channel.Reliable)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(SteamTransport));
        if (!_peers.Contains(peerId) || !ulong.TryParse(peerId, out var steamId)) return;
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID(new CSteamID(steamId));
        int flags = channel == Channel.Reliable
            ? Constants.k_nSteamNetworkingSend_Reliable | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession
            : Constants.k_nSteamNetworkingSend_UnreliableNoDelay | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession;
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            var result = SteamNetworkingMessages.SendMessageToUser(ref identity, handle.AddrOfPinnedObject(), (uint)data.Length, flags, _steamChannel);
            if (result == EResult.k_EResultOK) BytesSent += data.Length;
            else if (channel == Channel.Reliable) GD.PushWarning($"Steam: Senden an {peerId} fehlgeschlagen ({result})");
        }
        finally
        {
            handle.Free();
        }
    }

    public void Poll()
    {
        if (_disposed) return;
        while (_peerEvents.Count > 0)
        {
            var (joined, peer) = _peerEvents.Dequeue();
            if (joined && _peers.Add(peer)) PeerJoined?.Invoke(peer);
            else if (!joined && _peers.Remove(peer)) PeerLeft?.Invoke(peer);
        }
        while (true)
        {
            int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(_steamChannel, _messages, _messages.Length);
            if (n <= 0) break;
            for (int i = 0; i < n; i++)
            {
                var msg = Marshal.PtrToStructure<SteamNetworkingMessage_t>(_messages[i]);
                var data = new byte[msg.m_cbSize];
                Marshal.Copy(msg.m_pData, data, 0, msg.m_cbSize);
                var from = msg.m_identityPeer.GetSteamID().m_SteamID.ToString();
                SteamNetworkingMessage_t.Release(_messages[i]);
                BytesReceived += data.Length;
                if (_peers.Contains(from)) Received?.Invoke(from, data);
            }
            if (n < _messages.Length) break;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lobby.MemberJoined -= OnMemberJoined;
        _lobby.MemberLeft -= OnMemberLeft;
        foreach (var peer in _peers)
        {
            if (!SteamService.Available) break;
            if (!ulong.TryParse(peer, out var id)) continue;
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID(new CSteamID(id));
            SteamNetworkingMessages.CloseChannelWithUser(ref identity, _steamChannel);
        }
        _peers.Clear();
        _sessionRequest.Dispose();
        _sessionFailed.Dispose();
    }
}
