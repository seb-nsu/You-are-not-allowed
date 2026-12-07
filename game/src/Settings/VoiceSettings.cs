using Godot;
using KommstHierNichtRein.Core.Voice;

namespace KommstHierNichtRein.Settings;

/// <summary>
/// Spieler-Einstellung zur Stimme in <c>user://settings.cfg</c>, Abschnitt <c>voice</c>: Mikro offen (Standard) oder
/// Push-to-Talk mit der Taste aus der Aktion <see cref="PushToTalkAction"/> (Standard V).
/// <c>--push-to-talk</c> bzw. <c>--open-mic</c> auf der Kommandozeile überschreiben die Datei für diesen Start.
/// </summary>
public static class VoiceSettings
{
    public const string PushToTalkAction = "voice_push_to_talk";
    public const Key DefaultKey = Key.V;
    private const string Path = "user://settings.cfg";
    private const string Section = "voice";

    private static bool _loaded;
    private static MicMode _mode;
    private static Key _key = DefaultKey;

    /// <summary>Wird bei jeder Änderung ausgelöst (Lobby-Knopf, HUD-Hinweis).</summary>
    public static event System.Action? Changed;

    public static MicMode Mode
    {
        get { Load(); return _mode; }
        set
        {
            Load();
            if (_mode == value) return;
            _mode = value;
            Save();
            Changed?.Invoke();
        }
    }

    public static Key PushToTalkKey { get { Load(); return _key; } }

    /// <summary>Name der Taste für Hinweise, z. B. „V“.</summary>
    public static string KeyName => OS.GetKeycodeString(PushToTalkKey);

    /// <summary>Taste gerade gehalten (nur sinnvoll bei <see cref="MicMode.PushToTalk"/>).</summary>
    public static bool KeyHeld => Input.IsActionPressed(PushToTalkAction);

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        var cfg = new ConfigFile();
        if (cfg.Load(Path) == Error.Ok)
        {
            _mode = MicControl.Parse((string)cfg.GetValue(Section, "mode", "open"));
            _key = (Key)(long)cfg.GetValue(Section, "push_to_talk_key", (long)DefaultKey);
        }
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--push-to-talk") _mode = MicMode.PushToTalk;
            else if (arg == "--open-mic") _mode = MicMode.Open;
        }
        EnsureAction();
    }

    private static void Save()
    {
        var cfg = new ConfigFile();
        cfg.Load(Path);
        cfg.SetValue(Section, "mode", MicControl.Format(_mode));
        cfg.SetValue(Section, "push_to_talk_key", (long)_key);
        cfg.Save(Path);
    }

    private static void EnsureAction()
    {
        if (InputMap.HasAction(PushToTalkAction)) return;
        InputMap.AddAction(PushToTalkAction);
        InputMap.ActionAddEvent(PushToTalkAction, new InputEventKey { PhysicalKeycode = _key });
    }
}
