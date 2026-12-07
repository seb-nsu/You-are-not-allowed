using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.Net;
using Steamworks;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Steam-Test auf einem Rechner (<c>--steam-test</c>, braucht den laufenden Steam-Client): Steam starten, Lobby
/// anlegen, prüfen, dass man selbst Besitzer und Mitglied ist, dann als Steam-Host über <see cref="SteamTransport"/>
/// mit zwei Bots eine ganze Partie im Zeitraffer spielen und die Lobby verlassen. Endet mit „STEAM-TEST OK“ oder
/// „STEAM-TEST FEHLER“. Den Weg zu einem zweiten Steam-Konto prüft er nicht (Umsetzungsplan 1.8).
/// </summary>
public partial class SteamTest : Node
{
    private const double TimeoutSeconds = 90;
    private SteamLobby? _lobby;
    private LocalMatch? _match;
    private double _elapsed;
    private bool _entered;
    private bool _done;
    private string _info = "";

    public override void _Ready()
    {
        if (!SteamService.TryInit()) { Finish(false, "Steam: " + SteamService.InitError); return; }
        _lobby = SteamLobby.Create();
        // Nur merken: Arbeit und Shutdown nicht mitten im Steam-Callback (sonst Absturz in RunCallbacks).
        _lobby.Entered += () => _entered = true;
    }

    public override void _Process(double delta)
    {
        SteamService.RunCallbacks();
        if (_done) return;
        _elapsed += delta;
        if (_lobby?.Failed == true) { Finish(false, _lobby.Status); return; }
        if (_elapsed > TimeoutSeconds) { Finish(false, $"Zeitlimit: {_lobby?.Status}, Runde {_match?.View?.RoundIndex}"); return; }
        if (_entered && _match is null) StartMatch();
        if (_match is { Started: true } m && m.View.Finished)
            Finish(true, $"{_info}, Partie als Steam-Host mit {m.View.Players.Count} Spielern, {m.View.RoundIndex + 1} Runden, VIP {string.Join(",", m.View.Vips)}");
    }

    private void StartMatch()
    {
        var lobby = _lobby!;
        if (!lobby.IsOwner) { Finish(false, "nicht Besitzer der eigenen Lobby"); return; }
        if (!lobby.Members.Contains(SteamService.Me)) { Finish(false, "nicht Mitglied der eigenen Lobby"); return; }
        var game = new SteamTransport(lobby, SteamTransport.GameChannel);
        game.Poll();
        if (game.Peers.Count != 0) { Finish(false, $"fremde Peers: {string.Join(",", game.Peers)}"); return; }
        if (game.LocalPeerId != SteamService.Me.m_SteamID.ToString()) { Finish(false, "Peer-ID ist nicht die SteamID"); return; }
        _info = $"Lobby {lobby.Id.m_SteamID}, Peer {game.LocalPeerId}, Voice {SteamUser.GetVoiceOptimalSampleRate()} Hz, " +
                $"Relay {SteamNetworkingUtils.GetRelayNetworkStatus(out _)}";
        _match = LocalMatch.NetHost(game, 2, 3);
        _match.Name = "SteamMatch";
        _match.PlayerName = SteamService.MyName;
        _match.TimeScale = 30;
        _match.BotDelay = 0.05;
        AddChild(_match);
        if (_match.Lobby.Count != NightPlan.MinPlayers) { Finish(false, $"Lobby hat {_match.Lobby.Count} statt 3 Plätze"); return; }
        if (!_match.StartMatch()) Finish(false, "Start: " + _match.LastError);
    }

    private void Finish(bool ok, string text)
    {
        if (_done) return;
        _done = true;
        GD.Print(ok ? "STEAM-TEST OK: " + text : "STEAM-TEST FEHLER: " + text);
        _match?.QueueFree();
        _lobby?.Dispose();
        GetTree().Quit(ok ? 0 : 1);
    }

    public override void _ExitTree() => SteamService.Shutdown();
}
