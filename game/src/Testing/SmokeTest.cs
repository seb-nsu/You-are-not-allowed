using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;
using KommstHierNichtRein.Core.Match;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Smoke-Test: prüft, dass Kern, Kartendaten, Shader und Texte im Build ankommen, lässt 60 Bilder laufen und beendet mit
/// „SMOKE-TEST OK“ (Exit 0) oder „SMOKE-TEST FEHLER“ (Exit 1). Läuft in der CI gegen Editor und Export.
/// </summary>
public partial class SmokeTest : Node
{
    private const int Frames = 60;
    private readonly List<string> _errors = new();
    private int _frame;
    private bool _doorOpened;

    public override void _Ready()
    {
        // Kern erreichbar (core/ ist als Projekt eingebunden)
        if (NightPlan.ActOf(4, 5) != Act.Afterhour) _errors.Add("NightPlan: letzte Runde ist nicht Afterhour");
        if (PleaTiming.PleaSeconds(5) != 45) _errors.Add("PleaTiming: 5 Spieler nicht 45 s");

        // PS1-Shader kompilieren und laden
        foreach (var path in new[] { "res://shaders/ps1_lit.gdshader", "res://shaders/ps1_unshaded.gdshader", "res://shaders/ps1_post.gdshader" })
        {
            if (GD.Load<Shader>(path) is null) _errors.Add($"Shader fehlt: {path}");
        }

        // Kartendaten aus res://data/ (im Export über include_filter)
        try
        {
            var decks = CardData.Load();
            if (decks.Roles.Count == 0 || decks.Clubs.Count == 0) _errors.Add("Kartendaten: keine Rollen oder Clubs");
        }
        catch (CardDataException e)
        {
            _errors.Add("Kartendaten: " + e.Message);
        }

        // Clubstraße mit Tür, Bass und Schlange (1.5)
        var street = Boot.Game.Current?.Street;
        if (street is null || street.Door is null) _errors.Add("Clubstraße fehlt");
        else
        {
            if (street.QueueSpots.Count != NightPlan.MaxPlayers - 1) _errors.Add("Clubstraße: Schlange hat nicht 7 Plätze");
            if (street.Bass.CutoffHz != Audio.ClubBass.ClosedHz) _errors.Add("Club-Bass: Tür-Filter nicht zu");
            street.Door.SetOpen(true);
            _doorOpened = true;
        }

        // Megafon-Bus (1.16)
        int mega = AudioServer.GetBusIndex(Audio.Megaphone.BusName);
        if (mega < 0 || AudioServer.GetBusEffectCount(mega) != 3) _errors.Add("Megafon-Bus fehlt oder ist unvollständig");

        // Clubs mit eigener Technik (1.15): Funkfilter-Bus, Tröte und Squelch
        int radio = Audio.Radio.EnsureBus();
        if (radio < 0 || AudioServer.GetBusEffectCount(radio) != 3) _errors.Add("Funk-Bus fehlt oder ist unvollständig");
        if (Audio.Sfx.Horn.Data.Length < 20000 || Audio.Sfx.Squelch.Data.Length < 8000) _errors.Add("Tröte oder Squelch zu kurz");
        Audio.Sfx.Play(this, Audio.Sfx.Horn, volumeDb: -80);
        // Zoo (5.1): Pitch-Shift-Bus
        int zoo = Audio.Zoo.EnsureBus();
        if (zoo < 0 || AudioServer.GetBusEffect(zoo, 0) is not AudioEffectPitchShift) _errors.Add("Zoo-Bus ohne Pitch-Shift");

        // Lobby-Schutz (3.8): Stummschalten, Meldungs-Notiz, Heiser-Pflaster
        Safety.PlayerSafety.ToggleMute("smoke");
        if (!Safety.PlayerSafety.IsMuted("smoke")) _errors.Add("Stummschalten wirkt nicht");
        Safety.PlayerSafety.Reset();
        string report = Safety.PlayerSafety.Report("smoke", "Smoke", "Smoke-Test");
        if (!FileAccess.FileExists(report)) _errors.Add("Meldung nicht geschrieben");
        else DirAccess.RemoveAbsolute(report);
        var dummy = new Node3D();
        AddChild(dummy);
        World.HoarsePatch.Show(dummy, true);
        if (dummy.GetNodeOrNull<Node3D>(World.HoarsePatch.NodeName) is not { Visible: true }) _errors.Add("Heiser-Pflaster fehlt");
        dummy.QueueFree();

        // Verbindungs-Log (4.2): Export ohne Steam-IDs
        Diagnostics.NetLog.Current.SetMe("76561198000000001");
        Diagnostics.NetLog.Add(Core.Diagnostics.ConnectionEvent.PeerLeft, "76561198000000002", "Smoke");
        string logPath = Diagnostics.NetLog.Export("smoke.txt");
        string logText = FileAccess.GetFileAsString(Diagnostics.NetLog.Dir + "/smoke.txt");
        if (!logText.Contains("PeerLeft") || logText.Contains("76561198")) _errors.Add("Verbindungs-Log falsch: " + logPath);
        DirAccess.RemoveAbsolute(Diagnostics.NetLog.Dir + "/smoke.txt");
        Diagnostics.NetLog.Reset();

        // Texte DE und EN
        foreach (var (locale, expected) in new[] { ("de", "KOMMST HIER NICHT REIN"), ("en", "YOU ARE NOT ALLOWED") })
        {
            TranslationServer.SetLocale(locale);
            var text = Tr("VERDICT_OUT");
            if (text != expected) _errors.Add($"Text VERDICT_OUT ({locale}) ist „{text}“");
            // Neue Schlüssel ohne Import zeigen sich selbst (Steam-Prüfung 07.12.: „VOICE_PTT_TOGGLE“ in der Lobby).
            foreach (var key in new[] { "VOICE_PTT_TOGGLE", "CLUB_SNITCHED", "TIMELINE_VERDICT", "AWAY_TOILET", "SAFETY_KICK", "HUD_POSTPONED", "NETLOG_EXPORT" })
                if (Tr(key) == key) _errors.Add($"Text {key} ({locale}) fehlt, Übersetzung neu importieren");
        }
    }

    public override void _Process(double delta)
    {
        if (++_frame < Frames) return;
        var street = Boot.Game.Current?.Street;
        if (_doorOpened && street is not null && street.Bass.CutoffHz < Audio.ClubBass.OpenHz * 0.99f)
            _errors.Add($"Club-Bass: Filter nach Türöffnung bei {street.Bass.CutoffHz:0} Hz");
        if (_errors.Count == 0)
        {
            GD.Print($"SMOKE-TEST OK ({Frames} Bilder)");
            GetTree().Quit(0);
        }
        else
        {
            foreach (var e in _errors) GD.PrintErr(e);
            GD.Print($"SMOKE-TEST FEHLER ({_errors.Count})");
            GetTree().Quit(1);
        }
    }
}
