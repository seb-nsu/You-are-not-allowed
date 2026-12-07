using System;
using Godot;
using Steamworks;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Start und Takt von Steamworks (Umsetzungsplan 1.2, Muster aus Two behind the wheel). Der Prototyp nutzt die
/// öffentliche Test-App-ID 480 („Spacewar“): <c>--steam-app-id=…</c>, sonst <c>steam_appid.txt</c> neben der .exe oder
/// in <c>game/</c> (gitignored), sonst 480. Ohne laufenden, eingeloggten Steam-Client bleibt Steam aus.
/// </summary>
public static class SteamService
{
    public const uint TestAppId = 480;

    public static bool Available { get; private set; }
    public static string InitError { get; private set; } = "";
    public static uint AppId { get; } = ReadAppId();

    public static CSteamID Me => SteamUser.GetSteamID();
    public static string MyName => SteamFriends.GetPersonaName();

    public static string NameOf(CSteamID id) => SteamFriends.GetFriendPersonaName(id);

    private static uint ReadAppId()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--steam-app-id=") && uint.TryParse(a["--steam-app-id=".Length..], out var fromArg)) return fromArg;
        string[] candidates =
        {
            System.IO.Path.Combine(System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? "", "steam_appid.txt"),
            ProjectSettings.GlobalizePath("res://steam_appid.txt"),
        };
        foreach (var f in candidates)
        {
            try
            {
                if (System.IO.File.Exists(f) && uint.TryParse(System.IO.File.ReadAllText(f).Trim(), out var id)) return id;
            }
            catch (System.IO.IOException) { }
        }
        return TestAppId;
    }

    /// <summary>Einmal beim Start mit Steam-Schalter. Gibt false zurück, wenn Steam fehlt (Grund in <see cref="InitError"/>).</summary>
    public static bool TryInit()
    {
        if (Available) return true;
        try
        {
            SteamNative.Register();
            // Statt steam_appid.txt im Arbeitsordner: Steam liest die App-ID beim Init aus der Umgebung.
            System.Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
            System.Environment.SetEnvironmentVariable("SteamGameId", AppId.ToString());
            var init = SteamAPI.InitEx(out var message);
            if (init != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                InitError = init switch
                {
                    ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient => "Steam läuft nicht oder ist nicht eingeloggt",
                    ESteamAPIInitResult.k_ESteamAPIInitResult_VersionMismatch => "Steam-Client zu alt für SDK 1.65, bitte Steam aktualisieren",
                    _ => "Steam-Start fehlgeschlagen",
                } + (string.IsNullOrEmpty(message) ? "" : $" ({message})");
                return false;
            }
            SteamNetworkingUtils.InitRelayNetworkAccess();
            Available = true;
            GD.Print($"Steam bereit: {MyName} ({Me.m_SteamID}), App {SteamUtils.GetAppID()}, Bibliothek {SteamNative.LoadedFrom}");
            return true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            InitError = $"Steam-Bibliothek fehlt ({e.GetType().Name}: {e.Message})";
            return false;
        }
    }

    /// <summary>Jedes Bild, damit Callbacks (Lobby, Einladungen, Sitzungen) ankommen.</summary>
    public static void RunCallbacks()
    {
        if (Available) SteamAPI.RunCallbacks();
    }

    public static void Shutdown()
    {
        if (!Available) return;
        SteamAPI.Shutdown();
        Available = false;
    }

    /// <summary>Lobby-ID aus der Kommandozeile, wenn Steam das Spiel über eine Einladung gestartet hat.</summary>
    public static ulong? LobbyFromCommandLine()
    {
        var args = OS.GetCmdlineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out var id)) return id;
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--steam-join=") && ulong.TryParse(a["--steam-join=".Length..], out var id)) return id;
        return null;
    }
}
