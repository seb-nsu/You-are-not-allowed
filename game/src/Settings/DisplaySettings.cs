using Godot;

namespace KommstHierNichtRein.Settings;

/// <summary>Sprache und Vollbild aus dem Hauptmenü, gespeichert in <c>user://settings.cfg</c>, Abschnitt <c>display</c>.</summary>
public static class DisplaySettings
{
    private const string Path = "user://settings.cfg";
    private const string Section = "display";

    public static bool Fullscreen => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    public static bool German => TranslationServer.GetLocale().StartsWith("de");

    /// <summary>Beim Start anwenden; ohne gespeicherte Wahl bleibt die Systemsprache.</summary>
    public static void Apply()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        if ((string)cfg.GetValue(Section, "language", "") is { Length: > 0 } language) TranslationServer.SetLocale(language);
        if ((bool)cfg.GetValue(Section, "fullscreen", false)) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
    }

    public static void SetLanguage(string language)
    {
        TranslationServer.SetLocale(language);
        Save("language", language);
    }

    public static void SetFullscreen(bool on)
    {
        DisplayServer.WindowSetMode(on ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        Save("fullscreen", on);
    }

    private static void Save(string key, Variant value)
    {
        var cfg = new ConfigFile();
        cfg.Load(Path);
        cfg.SetValue(Section, key, value);
        cfg.Save(Path);
    }
}
