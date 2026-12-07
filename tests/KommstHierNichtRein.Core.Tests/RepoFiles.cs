using System;
using System.IO;

namespace KommstHierNichtRein.Core.Tests;

/// <summary>Findet Dateien im Repo, egal aus welchem Ordner die Tests laufen (Wurzel: Ordner mit <c>.godot-version</c>).</summary>
internal static class RepoFiles
{
    public static string Root { get; } = FindRoot();

    public static string Path(params string[] parts) => System.IO.Path.Combine([Root, .. parts]);

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(System.IO.Path.Combine(dir.FullName, ".godot-version"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repo-Wurzel (.godot-version) nicht gefunden");
    }
}
