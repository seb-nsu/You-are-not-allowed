using Godot;

namespace KommstHierNichtRein.Settings;

/// <summary>Sprache, Vollbild und Grafikstufe aus dem Hauptmenü, gespeichert in <c>user://settings.cfg</c>, Abschnitt <c>display</c>.</summary>
public static class DisplaySettings
{
    private const string Path = "user://settings.cfg";
    private const string Section = "display";

    public static bool Fullscreen => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    public static bool German => TranslationServer.GetLocale().StartsWith("de");

    /// <summary>
    /// Sparsame Grafik für schwache Grafikkarten: gröbere 3D-Szene und weniger Effekte, die Oberfläche bleibt scharf.
    /// Standard ist aus.
    /// </summary>
    public static bool LowGraphics { get; private set; }

    /// <summary>Die Grafikstufe hat gewechselt; Fenster und Straße stellen sich darauf ein.</summary>
    public static event System.Action? GraphicsChanged;

    /// <summary>Grafikstufe setzen, ohne sie zu speichern (Startschalter <c>--grafik=sparsam</c>).</summary>
    public static void UseLowGraphics(bool low)
    {
        if (LowGraphics == low) return;
        LowGraphics = low;
        GraphicsChanged?.Invoke();
    }

    public static void SetLowGraphics(bool low)
    {
        UseLowGraphics(low);
        Save("low_graphics", low);
    }

    /// <summary>Beim Start anwenden; ohne gespeicherte Wahl bleibt die Systemsprache.</summary>
    public static void Apply()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        if ((string)cfg.GetValue(Section, "language", "") is { Length: > 0 } language) TranslationServer.SetLocale(language);
        if ((bool)cfg.GetValue(Section, "fullscreen", false)) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        UseLowGraphics((bool)cfg.GetValue(Section, "low_graphics", false));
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
