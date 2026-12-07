using System;
using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Core.Diagnostics;

namespace KommstHierNichtRein.Diagnostics;

/// <summary>
/// Verbindungs-Log dieses Rechners (4.2). Einträge kommen aus Steam-Transport, Lobby und Partie. „Exportieren“ schreibt
/// eine Textdatei nach <c>user://verbindungslog/</c> und öffnet den Ordner; beim Beenden landet der Stand in
/// <c>letzte-sitzung.txt</c>, damit nach einem Absturz oder Abbruch etwas da ist.
/// </summary>
public static class NetLog
{
    public const string Dir = "user://verbindungslog";
    private static readonly ulong Start = Time.GetTicksMsec();

    public static ConnectionLog Current { get; private set; } = New();

    private static ConnectionLog New() => new(() => TimeSpan.FromMilliseconds(Time.GetTicksMsec() - Start));

    public static void Add(ConnectionEvent kind, string? peer = null, string detail = "")
    {
        Current.Add(kind, peer, detail);
        GD.Print($"NETLOG {kind} {(peer is null ? "-" : Current.Alias(peer))} {detail}");
    }

    private static IEnumerable<string> Header()
    {
        yield return $"Spielversion: {ProjectSettings.GetSetting("application/config/version", "?")}";
        yield return $"Protokoll: {Core.Net.Protocol.Version}";
        yield return $"System: {OS.GetName()} {OS.GetVersion()}, Godot {Engine.GetVersionInfo()["string"]}";
        yield return $"Exportiert: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
    }

    /// <summary>Schreibt das Log; gibt den Pfad im Dateisystem zurück.</summary>
    public static string Export(string? fileName = null, bool openFolder = false)
    {
        DirAccess.MakeDirRecursiveAbsolute(Dir);
        string path = $"{Dir}/{fileName ?? $"verbindungslog_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt"}";
        using (var file = FileAccess.Open(path, FileAccess.ModeFlags.Write))
            file?.StoreString(Current.Export(Header()));
        string global = ProjectSettings.GlobalizePath(path);
        GD.Print("VERBINDUNGSLOG: " + global);
        if (openFolder) OS.ShellOpen(ProjectSettings.GlobalizePath(Dir));
        return global;
    }

    /// <summary>Beim Beenden: Stand der Sitzung sichern, falls etwas drin steht.</summary>
    public static void SaveLast()
    {
        if (Current.Entries.Count > 0) Export("letzte-sitzung.txt");
    }

    /// <summary>Nur für Tests.</summary>
    public static void Reset() => Current = New();
}
