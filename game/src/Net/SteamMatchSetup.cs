using System;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.UI;
using KommstHierNichtRein.Voice;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Partie über Steam (Umsetzungsplan 1.2, 1.3): Steam starten, Lobby anlegen oder beitreten, dann die Partie als
/// Host (Lobby-Besitzer) oder Client über <see cref="SteamTransport"/> laufen lassen und die Stimme über einen
/// zweiten Steam-Kanal. Schalter:
/// <list type="bullet">
/// <item><c>--steam-host [--bots=N]</c>: Lobby anlegen; Freunde über das Overlay einladen; Host startet die Partie</item>
/// <item><c>--steam-join=LOBBYID</c> (oder <c>+connect_lobby</c> von Steam): Lobby beitreten</item>
/// <item><c>--steam</c>: Steam starten und auf eine Einladung warten (im Overlay annehmen)</item>
/// <item><c>--no-voice</c>: ohne Stimme</item>
/// </list>
/// </summary>
public partial class SteamMatchSetup : Node
{
    public enum Mode { Host, Join, WaitForInvite }

    private readonly Mode _mode;
    private readonly ulong _joinId;
    private readonly int _bots;
    private readonly int _seed;
    private readonly bool _voice;
    private readonly Action<LocalMatch> _onMatch;
    private SteamLobby? _lobby;
    private SteamInviteListener? _invites;
    private LobbyPanel _panel = null!;
    private string _status = "";

    public SteamMatchSetup(Mode mode, ulong joinId, int bots, int seed, bool voice, Action<LocalMatch> onMatch)
    {
        _mode = mode;
        _joinId = joinId;
        _bots = bots;
        _seed = seed;
        _voice = voice;
        _onMatch = onMatch;
    }

    public SteamMatchSetup() : this(Mode.WaitForInvite, 0, 0, 1, false, _ => { }) { }

    public LocalMatch? Match { get; private set; }
    public VoiceChat? Voice { get; private set; }
    public SteamLobby? Lobby => _lobby;

    public override void _Ready()
    {
        _panel = new LobbyPanel(() => _lobby?.Failed == true || _lobby is null ? _status : _lobby.Status, () => _lobby?.Id.m_SteamID ?? 0,
            () => _lobby?.InviteFriends()) { Name = "LobbyPanel" };
        AddChild(_panel);
        if (!SteamService.TryInit())
        {
            _status = Tr("STEAM_UNAVAILABLE") + ": " + SteamService.InitError;
            GD.Print("STEAM FEHLER: " + SteamService.InitError);
            return;
        }
        _invites = new SteamInviteListener();
        _invites.Accepted += id => { if (Match is null) Enter(SteamLobby.Join(id)); };
        switch (_mode)
        {
            case Mode.Host: Enter(SteamLobby.Create()); break;
            case Mode.Join: Enter(SteamLobby.Join(_joinId)); break;
            default: _status = Tr("STEAM_WAIT_INVITE"); break;
        }
    }

    private void Enter(SteamLobby lobby)
    {
        _lobby?.Dispose();
        _lobby = lobby;
        lobby.Entered += OnEntered;
    }

    private void OnEntered()
    {
        var lobby = _lobby!;
        var game = new SteamTransport(lobby, SteamTransport.GameChannel);
        Match = lobby.IsOwner
            ? LocalMatch.NetHost(game, _bots, _seed)
            : LocalMatch.NetClient(game, lobby.Owner.m_SteamID.ToString());
        Match.Name = "LocalMatch";
        Match.PlayerName = SteamService.MyName;
        Match.ViewChanged += () =>
        {
            if (!Match.Started) return;
            lobby.SetJoinable(false);
            if (Match.HostId != Match.MyId && ulong.TryParse(Match.HostId, out var host)) lobby.HandOver(new CSteamID(host));
        };
        Match.Kicked += () =>
        {
            // Rausgeworfen (3.8): Steam-Lobby und Sprachkanal verlassen, die Meldung bleibt im Lobby-Fenster stehen.
            _status = Tr("SAFETY_KICKED");
            Voice?.QueueFree();
            Voice = null;
            _lobby?.Dispose();
            _lobby = null;
        };
        _onMatch(Match);
        _panel.Attach(Match);
        AddChild(new Clips.SteamTimelineRecorder(Match) { Name = "Timeline" });
        if (lobby.IsOwner) lobby.InviteFriends();

        if (!_voice) return;
        Voice = new VoiceChat(new SteamTransport(lobby, SteamTransport.VoiceChannel), echo: false) { Name = "VoiceChat" };
        Voice.MegaphoneFor = id => Match.Started && Match.View.Round.BouncerId == id && Match.View.Round.Act == Act.PeakTime;
        Voice.MayPlay = id => !Safety.PlayerSafety.IsMuted(id) && Match.MayHear(id);
        Voice.RadioOn = () => Match.Started && Match.View.Round.ClubId == Core.Clubs.ClubIds.SpaceLounge;
        AddChild(Voice);
    }

    public override void _Process(double delta) => SteamService.RunCallbacks();

    public override void _ExitTree()
    {
        _invites?.Dispose();
        _lobby?.Dispose();
        SteamService.Shutdown();
    }
}
