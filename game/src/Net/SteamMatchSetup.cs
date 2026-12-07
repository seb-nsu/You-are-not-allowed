using System;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.UI;
using KommstHierNichtRein.Voice;
using KommstHierNichtRein.Core.Diagnostics;
using KommstHierNichtRein.Diagnostics;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Partie über Steam (Umsetzungsplan 1.2, 1.3): Steam starten, Lobby anlegen oder beitreten, dann die Partie als
/// Host (Lobby-Besitzer) oder Client über <see cref="SteamTransport"/> laufen lassen und die Stimme über einen
/// zweiten Steam-Kanal. Schalter:
/// <list type="bullet">
/// <item><c>--steam-host [--bots=N]</c>: Lobby anlegen; Freunde über das Overlay einladen; Host startet die Partie</item>
/// <item><c>--steam-join=LOBBYID</c> (oder <c>+connect_lobby</c> von Steam): Lobby beitreten</item>
/// <item><c>--steam-host --public [--lobby-lang=de|en] [--lobby-age=16|safe]</c>: öffentliche Lobby (5.5)</item>
/// <item><c>--steam-browse</c>: öffentliche Lobbys suchen, nach Sprache und Alter filtern, beitreten oder selbst hosten</item>
/// <item><c>--steam</c>: Steam starten und auf eine Einladung warten (im Overlay annehmen)</item>
/// <item><c>--no-voice</c>: ohne Stimme</item>
/// </list>
/// </summary>
public partial class SteamMatchSetup : Node
{
    public enum Mode { Host, Join, WaitForInvite, Browse }

    private readonly Mode _mode;
    private readonly ulong _joinId;
    private readonly int _bots;
    private readonly int _seed;
    private readonly bool _voice;
    private readonly Action<LocalMatch> _onMatch;
    private SteamLobby? _lobby;
    private SteamInviteListener? _invites;
    private SteamLobbySearch? _search;
    private LobbyBrowserPanel? _browser;
    private readonly Core.Net.LobbyTags? _publicTags;
    private LobbyPanel _panel = null!;
    private string _status = "";

    public SteamMatchSetup(Mode mode, ulong joinId, int bots, int seed, bool voice, Action<LocalMatch> onMatch,
        Core.Net.LobbyTags? publicTags = null)
    {
        _publicTags = publicTags;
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
            case Mode.Host: Enter(SteamLobby.Create(_publicTags)); break;
            case Mode.Browse: Browse(); break;
            case Mode.Join: Enter(SteamLobby.Join(_joinId)); break;
            default: _status = Tr("STEAM_WAIT_INVITE"); break;
        }
    }

    /// <summary>Lobby-Liste zeigen (5.5); Beitreten oder Hosten schließt sie wieder.</summary>
    private void Browse()
    {
        _panel.Visible = false;
        _search = new SteamLobbySearch();
        _browser = new LobbyBrowserPanel(
            filter => _search.Search(filter),
            id => Enter(SteamLobby.Join(id)),
            tags => Enter(SteamLobby.Create(tags)))
        {
            Name = "LobbyBrowser",
            DefaultLanguage = TranslationServer.GetLocale(),
        };
        _search.Updated += () => _browser?.Show(_search.Results);
        AddChild(_browser);
    }

    private void Enter(SteamLobby lobby)
    {
        if (_browser is not null)
        {
            _browser.QueueFree();
            _browser = null;
            _panel.Visible = true;
        }
        _lobby?.Dispose();
        _lobby = lobby;
        lobby.Entered += OnEntered;
    }

    private void OnEntered()
    {
        var lobby = _lobby!;
        NetLog.Current.SetMe(SteamService.Me.m_SteamID.ToString());
        NetLog.Add(ConnectionEvent.LobbyEntered, lobby.Owner.m_SteamID.ToString(),
            lobby.IsOwner ? "Lobby angelegt, ich bin Host" : "Lobby betreten, Host steht vorn");
        var game = new SteamTransport(lobby, SteamTransport.GameChannel);
        Match = lobby.IsOwner
            ? LocalMatch.NetHost(game, _bots, _seed)
            : LocalMatch.NetClient(game, lobby.Owner.m_SteamID.ToString());
        Match.Name = "LocalMatch";
        Match.StreamSafe = lobby.PublicTags?.Age == Core.Net.LobbyAge.StreamSafe;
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
        Voice.ZooFor = id => Match.Started && Match.View.Round.ClubId == Core.Clubs.ClubIds.Zoo && Match.View.Round.BouncerId != id;
        Voice.RadioOn = () => Match.Started && Match.View.Round.ClubId == Core.Clubs.ClubIds.SpaceLounge;
        AddChild(Voice);
    }

    private double _sinceQuality;

    public override void _Process(double delta)
    {
        SteamService.RunCallbacks();
        _sinceQuality += delta;
        if (_sinceQuality < QualityEverySeconds || _lobby is not { InLobby: true } lobby) return;
        _sinceQuality = 0;
        foreach (var member in lobby.Members)
        {
            if (member == SteamService.Me) continue;
            string id = member.m_SteamID.ToString();
            if (SteamTransport.Quality(id) is { } q)
                NetLog.Add(ConnectionEvent.Quality, id, $"Ping {q.Ping} ms, Qualität {q.QualityLocal:0.00}/{q.QualityRemote:0.00}, {q.State}");
        }
    }

    /// <summary>Alle so viele Sekunden Ping und Qualität je Mitspieler ins Verbindungs-Log (4.2).</summary>
    private const double QualityEverySeconds = 15;

    public override void _ExitTree()
    {
        _invites?.Dispose();
        _search?.Dispose();
        _lobby?.Dispose();
        SteamService.Shutdown();
    }
}
