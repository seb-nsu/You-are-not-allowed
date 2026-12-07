using Godot;
using KommstHierNichtRein.Net;

namespace KommstHierNichtRein.Voice;

/// <summary>
/// Echo-Test für die Stimme auf einem Rechner (<c>--voice-echo-test</c>, mit <c>=megafon</c> über den Megafon-Bus, mit <c>=funk</c> über den Funkfilter der Raumstation, mit <c>=zoo</c> über den Pitch-Shift des Zoos):
/// Steam nimmt auf, komprimiert, entpackt und spielt die eigene Stimme sofort zurück. Zeigt den Lip-Sync-Pegel als
/// Balken und schreibt alle zwei Sekunden eine Zeile „VOICE-ECHO …“ ins Log. Kopfhörer aufsetzen, sonst koppelt es.
/// </summary>
public partial class VoiceEchoTest : Node
{
    private readonly bool _megaphone;
    private readonly bool _radio;
    private readonly bool _zoo;
    private VoiceChat? _voice;
    private ProgressBar _bar = null!;
    private Label _label = null!;
    private double _sinceLog;
    private float _peak;

    public VoiceEchoTest(bool megaphone, bool radio = false, bool zoo = false)
    {
        _megaphone = megaphone;
        _radio = radio;
        _zoo = zoo;
    }

    public VoiceEchoTest() : this(false) { }

    public override void _Ready()
    {
        var layer = new CanvasLayer { Name = "EchoUi" };
        AddChild(layer);
        var box = new VBoxContainer { Position = new Vector2(24, 24), CustomMinimumSize = new Vector2(420, 0) };
        layer.AddChild(box);
        _label = new Label();
        _label.AddThemeFontSizeOverride("font_size", 20);
        box.AddChild(_label);
        _bar = new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.01, CustomMinimumSize = new Vector2(420, 28), ShowPercentage = false };
        box.AddChild(_bar);

        if (!SteamService.TryInit())
        {
            _label.Text = Tr("VOICE_NO_STEAM") + "\n" + SteamService.InitError;
            GD.Print("VOICE-ECHO FEHLER: " + SteamService.InitError);
            return;
        }
        _voice = new VoiceChat(null, echo: true) { Name = "VoiceChat" };
        if (_megaphone) _voice.MegaphoneFor = id => id == VoiceChat.EchoId;
        if (_radio) _voice.RadioOn = () => true;
        if (_zoo) _voice.ZooFor = _ => true;
        AddChild(_voice);
        _label.Text = Tr(_megaphone ? "VOICE_ECHO_MEGAPHONE" : "VOICE_ECHO");
        GD.Print($"VOICE-ECHO bereit ({SteamService.MyName}, Megafon {(_megaphone ? "an" : "aus")}, Funk {(_radio ? "an" : "aus")}, Zoo {(_zoo ? "an" : "aus")})");
    }

    public override void _Process(double delta)
    {
        SteamService.RunCallbacks();
        if (_voice is null) return;
        float level = _voice.Level(VoiceChat.EchoId);
        _bar.Value = level;
        _peak = Mathf.Max(_peak, level);
        _sinceLog += delta;
        if (_sinceLog < 2) return;
        _sinceLog = 0;
        var gate = _voice.Gate;
        GD.Print($"VOICE-ECHO aufgenommen {_voice.BytesRecorded} B, {_voice.SampleRate} Hz, Pegel max {_peak:0.00}, Steam {_voice.LastCapture}, " +
                 $"Gate {(gate.IsOpen ? "offen" : "zu")} (Schwelle {gate.ThresholdDb:0} dB): durch {gate.Passed}, gesperrt {gate.Blocked}, " +
                 $"lautestes Paket {Db(gate.MaxInputDb)} dB, lautestes gesperrtes {Db(gate.MaxBlockedDb)} dB");
        _peak = 0;
        gate.ResetPeaks();
    }

    private static string Db(float db) => float.IsNegativeInfinity(db) ? "-" : db.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
}
