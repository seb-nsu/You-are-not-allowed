using System;
using System.Collections.Generic;
using Godot;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Steam-Lobby (Umsetzungsplan 1.2): nur für Freunde, bis 8 Plätze, der Besitzer ist Host der Partie. Freunde lädt der
/// Host über das Steam-Overlay ein; wer die Einladung annimmt, während das Spiel läuft, landet über
/// <see cref="JoinRequested"/> hier. Alternativ tritt man per Lobby-ID bei (<c>--steam-join=…</c>).
/// Die Mitgliederliste ist zugleich die Peer-Liste von <see cref="SteamTransport"/>.
/// </summary>
public sealed class SteamLobby : IDisposable
{
    public const int MaxMembers = 8;
    private const string GameKey = "khnr";

    // Callbacks müssen referenziert bleiben, sonst sammelt der GC sie ein.
    private CallResult<LobbyCreated_t>? _created;
    private CallResult<LobbyEnter_t>? _entered;
    private readonly Callback<LobbyChatUpdate_t> _chatUpdate;
    private readonly Callback<LobbyDataUpdate_t> _dataUpdate;

    private SteamLobby()
    {
        _chatUpdate = Callback<LobbyChatUpdate_t>.Create(r => { if (r.m_ulSteamIDLobby == Id.m_SteamID) RefreshMembers(); });
        _dataUpdate = Callback<LobbyDataUpdate_t>.Create(r => { if (r.m_ulSteamIDLobby == Id.m_SteamID) RefreshMembers(); });
    }

    public CSteamID Id { get; private set; } = CSteamID.Nil;
    public bool InLobby => Id != CSteamID.Nil;
    public bool Failed { get; private set; }
    public string Status { get; private set; } = "";
    public CSteamID Owner => InLobby ? SteamMatchmaking.GetLobbyOwner(Id) : CSteamID.Nil;
    public bool IsOwner => InLobby && Owner == SteamService.Me;
    public IReadOnlyList<CSteamID> Members => _members;
    private readonly List<CSteamID> _members = new();

    /// <summary>Lobby betreten oder angelegt.</summary>
    public event Action? Entered;
    public event Action<CSteamID>? MemberJoined;
    public event Action<CSteamID>? MemberLeft;

    /// <summary>Neue Lobby anlegen; der Ersteller ist Besitzer und Host.</summary>
    public static SteamLobby Create()
    {
        var lobby = new SteamLobby { Status = "Lobby wird angelegt …" };
        lobby._created = CallResult<LobbyCreated_t>.Create(lobby.OnCreated);
        lobby._created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, MaxMembers));
        return lobby;
    }

    /// <summary>Einer Lobby beitreten (Lobby-ID aus Einladung, <c>+connect_lobby</c> oder <c>--steam-join</c>).</summary>
    public static SteamLobby Join(ulong lobbyId)
    {
        var lobby = new SteamLobby { Status = $"Trete Lobby {lobbyId} bei …" };
        lobby._entered = CallResult<LobbyEnter_t>.Create(lobby.OnEntered);
        lobby._entered.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
        return lobby;
    }

    /// <summary>Steam-Overlay „Freunde einladen“ für diese Lobby.</summary>
    public void InviteFriends()
    {
        if (InLobby) SteamFriends.ActivateGameOverlayInviteDialog(Id);
    }

    /// <summary>Lobby schließen, sobald die Partie läuft (kein Beitritt mitten in der Nacht, E-14 kommt später).</summary>
    /// <summary>
    /// Host-Migration (3.6): Steam gibt den Lobby-Besitz beim Ausfall an irgendwen weiter. Wer Besitzer geworden ist,
    /// aber nicht Host der Nacht, reicht ihn an den Host aus der Nachfolge-Liste weiter.
    /// </summary>
    public void HandOver(CSteamID host)
    {
        if (InLobby && IsOwner && host != SteamService.Me) SteamMatchmaking.SetLobbyOwner(Id, host);
    }

    public void SetJoinable(bool joinable)
    {
        if (InLobby && IsOwner) SteamMatchmaking.SetLobbyJoinable(Id, joinable);
    }

    private void OnCreated(LobbyCreated_t r, bool ioFailure)
    {
        if (ioFailure || r.m_eResult != EResult.k_EResultOK)
        {
            Fail($"Lobby fehlgeschlagen ({r.m_eResult})");
            return;
        }
        Id = new CSteamID(r.m_ulSteamIDLobby);
        SteamMatchmaking.SetLobbyData(Id, GameKey, Core.Net.Protocol.Version.ToString());
        SteamMatchmaking.SetLobbyData(Id, "host", SteamService.MyName);
        Status = "Lobby offen";
        GD.Print($"STEAM-LOBBY {Id.m_SteamID} angelegt");
        RefreshMembers();
        Entered?.Invoke();
    }

    private void OnEntered(LobbyEnter_t r, bool ioFailure)
    {
        if (ioFailure || r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
        {
            Fail($"Lobby-Beitritt fehlgeschlagen ({(EChatRoomEnterResponse)r.m_EChatRoomEnterResponse})");
            return;
        }
        Id = new CSteamID(r.m_ulSteamIDLobby);
        var proto = SteamMatchmaking.GetLobbyData(Id, GameKey);
        if (proto != Core.Net.Protocol.Version.ToString())
        {
            Fail(proto.Length == 0 ? "Das ist keine Lobby von „Kommst hier nicht rein“" : "Andere Spielversion");
            SteamMatchmaking.LeaveLobby(Id);
            Id = CSteamID.Nil;
            return;
        }
        Status = $"In der Lobby von {SteamService.NameOf(Owner)}";
        GD.Print($"STEAM-LOBBY {Id.m_SteamID} betreten, Host {Owner.m_SteamID}");
        RefreshMembers();
        Entered?.Invoke();
    }

    private void Fail(string reason)
    {
        Failed = true;
        Status = reason;
        GD.PushWarning("Steam-Lobby: " + reason);
    }

    private void RefreshMembers()
    {
        if (!InLobby) return;
        var now = new List<CSteamID>();
        int n = SteamMatchmaking.GetNumLobbyMembers(Id);
        for (int i = 0; i < n; i++) now.Add(SteamMatchmaking.GetLobbyMemberByIndex(Id, i));
        var before = new List<CSteamID>(_members);
        _members.Clear();
        _members.AddRange(now);
        foreach (var m in now) if (!before.Contains(m)) MemberJoined?.Invoke(m);
        foreach (var m in before) if (!now.Contains(m)) MemberLeft?.Invoke(m);
    }

    public void Dispose()
    {
        if (InLobby && SteamService.Available) SteamMatchmaking.LeaveLobby(Id);
        Id = CSteamID.Nil;
        _created?.Dispose();
        _entered?.Dispose();
        _chatUpdate.Dispose();
        _dataUpdate.Dispose();
    }
}

/// <summary>Einladung im Steam-Overlay angenommen, während das Spiel schon läuft (bei App 480 der einzige Weg).</summary>
public sealed class SteamInviteListener : IDisposable
{
    private readonly Callback<GameLobbyJoinRequested_t> _cb;

    public SteamInviteListener()
    {
        _cb = Callback<GameLobbyJoinRequested_t>.Create(r =>
        {
            GD.Print($"Einladung von {SteamService.NameOf(r.m_steamIDFriend)} angenommen");
            Accepted?.Invoke(r.m_steamIDLobby.m_SteamID);
        });
    }

    public event Action<ulong>? Accepted;

    public void Dispose() => _cb.Dispose();
}
