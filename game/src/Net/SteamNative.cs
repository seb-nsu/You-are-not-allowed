using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Godot;
using Steamworks.AnyCPU;

namespace KommstHierNichtRein.Net;

/// <summary>
/// Findet die native Steam-Bibliothek (steam_api64.dll bzw. libsteam_api.so). Der Build kopiert sie aus dem NuGet-Paket
/// Steamworks.NET.AnyCPU nach <c>game/native/</c> (siehe KommstHierNichtRein.csproj); im Export liegt sie neben der .exe.
/// AnyCPU ruft die Bibliothek unter einem Kunstnamen auf (<c>AnyCPU``steam_api</c>); den echten Dateinamen liefert
/// <see cref="SteamNativeLibraryNameHelper"/>. Muss vor dem ersten Steam-Aufruf registriert werden.
/// </summary>
public static class SteamNative
{
    private static bool s_registered;
    public static string? LoadedFrom { get; private set; }

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        NativeLibrary.SetDllImportResolver(typeof(SteamNativeLibraryNameHelper).Assembly, Resolve);
    }

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path)
    {
        if (!name.Contains("steam_api", StringComparison.OrdinalIgnoreCase)) return IntPtr.Zero;
        string file = FileName(name);
        foreach (var candidate in Candidates(file))
        {
            if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out var handle))
            {
                LoadedFrom = candidate;
                return handle;
            }
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// Echter Dateiname zum Kunstnamen. <see cref="SteamNativeLibraryNameHelper.ResolvePlatformBinaryFileName"/> liefert
    /// in 2026.165.2 unter Linux „libAnyCPU``steam_api.so“ (Präfix bleibt drin, geprüft 07.12.2026), daher selbst.
    /// </summary>
    public static string FileName(string libraryName)
    {
        string baseName = libraryName[(libraryName.LastIndexOf('`') + 1)..];
        if (OperatingSystem.IsWindows()) return baseName + (System.Environment.Is64BitProcess ? "64" : "") + ".dll";
        return "lib" + baseName + (OperatingSystem.IsMacOS() ? ".dylib" : ".so");
    }

    private static System.Collections.Generic.IEnumerable<string> Candidates(string file)
    {
        bool windows = OperatingSystem.IsWindows();
        string rid = windows ? "win-x64" : OperatingSystem.IsMacOS() ? "osx" : "linux-x64";
        yield return ProjectSettings.GlobalizePath($"res://native/{rid}/{file}");
        yield return Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", file);
        yield return Path.Combine(AppContext.BaseDirectory, file);
        yield return Path.Combine(AppContext.BaseDirectory, "runtimes", rid, "native", file);
    }
}
