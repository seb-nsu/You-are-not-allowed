using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// UI-Test: spielt eine ganze Partie gegen Bots nur über die Knöpfe der Oberfläche (Zeitraffer). Prüft, dass jede
/// Phase einen passenden Knopf anbietet und die Partie bis zur Siegerehrung kommt. Endet mit „UI-TEST OK“.
/// <c>--shots=ordner</c> speichert dazu ein Bild je Phase (braucht Renderer, siehe <see cref="ScreenshotTest"/>).
/// </summary>
public partial class UiTest : Node
{
    private const double TimeoutSeconds = 240;
    private const double PressEvery = 0.15;

    private static readonly string[] Priority =
    {
        "excuse_0", "play_joker", "bet_in", "end_plea", "admit_", "verdict", "guess_0", "goal_yes_", "favorite_", "next",
    };

    private readonly string? _shots;
    private double _finishedFor;
    private readonly Dictionary<string, int> _pressed = new();
    private readonly HashSet<string> _shotPhases = new();
    private readonly HashSet<string> _textFindings = new();
    private const int TextFrames = 6;
    private Dictionary<string, int> _textSeen = new();
    private Dictionary<string, int> _lostFor = new();
    private readonly HashSet<string> _lostButtons = new();
    private readonly HashSet<string> _cameraShots = new();
    private bool _overlayShown;
    private readonly HashSet<int> _codewordRounds = new();
    private readonly HashSet<int> _pleaRounds = new();
    private double _elapsed, _sincePress;
    private string _shotKey = "";
    private int _shotDelay;

    public UiTest(string? shots) => _shots = shots;

    public UiTest() : this(null) { }

    public override void _Ready()
    {
        var match = Boot.Game.Current?.LocalMatch;
        if (match is null) { Finish("keine Partie gestartet"); return; }
        match.TimeScale = 4;
        match.BotDelay = 1;
    }

    public override void _Process(double delta)
    {
        var game = Boot.Game.Current!;
        var match = game.LocalMatch;
        if (match?.View is null) return;
        _elapsed += delta;
        _sincePress += delta;
        if (_elapsed > TimeoutSeconds) { Finish($"Zeitlimit in Runde {match.View.Round.Index + 1}, Phase {match.View.Round.Phase}"); return; }

        // Geheimbund-Keller: Das Codewort wird stumm bestätigt; der Gast sieht es erst nach dem Urteil.
        if (match.View.Round.Guests.Any(g => g.PlayerId == match.MyId && g.ByCodeword)) _codewordRounds.Add(match.View.Round.Index);
        if (match.View.Round.Phase == Core.Round.RoundPhase.Plea && match.View.Round.Queue[match.View.Round.Current] == match.MyId)
            _pleaRounds.Add(match.View.Round.Index);

        // Aufnahme-Hilfen (2.2): welche Kameraeinstellungen und ob das Karten-Overlay beim Plädoyer etwas zeigt.
        if (game.Recording is { } rec)
        {
            _cameraShots.Add(rec.Shot);
            if (rec.OverlayText.Length > 0) _overlayShown = true;
        }

        if (_shots is not null)
        {
            // Bild erst ein paar Bilder nach dem Phasenwechsel, damit Oberfläche und Straße nachgezogen haben.
            if (match.View.Finished) _finishedFor += delta;
            // Siegerehrung mit Konfetti, danach die Ergebniskarte: zwei Bilder
            if (match.View.Finished && _finishedFor < 3) return;
            string key = match.View.Finished ? _finishedFor < 6 && !_shotPhases.Contains("award") ? "award" : _finishedFor < 6 ? "wait" : "done" : match.View.Round.Phase.ToString().ToLowerInvariant();
            // Als Türsteher und im eigenen Plädoyer sieht die Oberfläche anders aus: eigene Bilder
            if (!match.View.Finished && match.View.Round.BouncerId == match.MyId) key += "-tuer";
            else if (!match.View.Finished && match.View.Round.Phase == RoundPhase.Plea && match.View.Round.Queue[match.View.Round.Current] == match.MyId) key += "-ich";
            if (key == "wait") return;
            if (key != _shotKey) { _shotKey = key; _shotDelay = key == "award" ? 1 : 20; }
            if (--_shotDelay == 0 && _shotPhases.Add(key))
            {
                DirAccess.MakeDirRecursiveAbsolute(_shots);
                GetViewport().GetTexture().GetImage().SavePng($"{_shots}/{_shotPhases.Count:00}-{key}.png");
            }
            // Erst weiterklicken, wenn das Bild dieser Phase da ist; so lange steht auch die Uhr, sonst läuft die Phase
            // beim langsamen Software-Renderer ab, bevor geklickt wurde.
            match.TimeScale = _shotDelay > 0 && !_shotPhases.Contains(key) ? 0 : 4;
            if (_shotDelay > 0 && !_shotPhases.Contains(key)) return;
            if (match.View.Finished && !_shotPhases.Contains("done")) return;
        }

        if (match.View.Finished)
        {
            // Raten und Wetten hängen davon ab, wie die Bots urteilen; das Urteil nur, wenn du Türsteher warst.
            var required = new List<string> { "excuse_0", "goal_yes_", "next" };
            if (_pleaRounds.Except(_codewordRounds).Any()) required.Add("end_plea");
            if (match.View.Bouncers.Contains(Match.LocalMatch.LocalId)) required.Add("verdict");
            var missing = required.Where(a => !_pressed.Keys.Any(k => k.StartsWith(a))).ToList();
            if (missing.Count > 0)
            {
                Finish($"nie gedrückt: {string.Join(", ", missing)} (gedrückt: {string.Join(", ", _pressed.Keys)}; eigene Plädoyers in Runde {string.Join("/", _pleaRounds)}, Codewort in {string.Join("/", _codewordRounds)})");
                return;
            }
            if (game.Recording is not null)
            {
                var shots = new[] { "weit", "plädoyer", "urteil" }.Where(x => !_cameraShots.Contains(x)).ToList();
                if (shots.Count > 0) { Finish("Kamera nie in: " + string.Join(", ", shots)); return; }
                if (!_overlayShown) { Finish("Karten-Overlay nie gezeigt"); return; }
                GD.Print($"AUFNAHME OK (Kamera {string.Join("/", _cameraShots)}, Overlay gezeigt)");
            }
            if (match.LastError is { } err) GD.Print("Letzte Meldung: " + err);
            // Ein Knopf außerhalb des Bilds ist nicht erreichbar, der Test drückt ihn trotzdem: deshalb ein Fehler.
            if (_lostButtons.Count > 0) { Finish("Knöpfe außerhalb des Bilds: " + string.Join(", ", _lostButtons)); return; }
            // Nur eine Meldung: Einblendungen dürfen kurz über den Rand ragen, das beurteilt ein Mensch.
            foreach (string finding in _textFindings.OrderBy(f => f)) GD.Print("TEXT " + finding);
            GD.Print($"UI-TEST TEXTE {TextFit.Checked} geprüft, {_textFindings.Count} Fundstellen");
            GD.Print($"UI-TEST OK ({match.Players} Spieler, {match.View.Bouncers.Count} Runden, {_pressed.Values.Sum()} Klicks, VIP {string.Join(", ", match.View.Vips)})");
            GetTree().Quit(0);
            return;
        }
        // Nach einem Neuaufbau steht das Layout erst nach einigen Bildern: Nur was so lange gleich bleibt, zählt.
        _textSeen = TextFit.Check(game.Hud!, GetViewport().GetVisibleRect()).Distinct().ToDictionary(t => t, t => _textSeen.GetValueOrDefault(t) + 1);
        _textFindings.UnionWith(_textSeen.Where(t => t.Value >= TextFrames).Select(t => t.Key));
        var screen = GetViewport().GetVisibleRect().Grow(1);
        // Nur die Bühne: Handkarten fliegen beim Austeilen absichtlich von unten ein.
        _lostFor = Buttons(game.Hud!.FindChild("Stage", owned: false)).Where(b => b.IsVisibleInTree() && !Doomed(b) && !screen.Encloses(b.GetGlobalRect()))
            .Select(b => (string)b.GetMeta("action")).Distinct().ToDictionary(x => x, x => _lostFor.GetValueOrDefault(x) + 1);
        _lostButtons.UnionWith(_lostFor.Where(x => x.Value >= TextFrames).Select(x => $"{x.Key} ({match.View.Round.Phase})"));
        if (_sincePress < PressEvery) return;

        // Alte Knöpfe hängen nach einem Neuaufbau noch bis zum Bildende im Baum (QueueFree); die zählen nicht.
        var all = Buttons(game.Hud!).Where(b => b.IsVisibleInTree() && !Doomed(b)).ToList();
        var buttons = all.Where(b => !b.Disabled).ToList();
        foreach (var prefix in Priority)
        {
            var button = buttons.FirstOrDefault(b => ((string)b.GetMeta("action")).StartsWith(prefix) && !(b.ToggleMode && b.ButtonPressed));
            if (button is null) continue;
            if (prefix == "favorite_" && all.Any(b => ((string)b.GetMeta("action")).StartsWith("favorite_") && b.Disabled)) continue;
            if (prefix == "admit_" && buttons.Count(b => b.ToggleMode && b.ButtonPressed) >= (match.Players <= 4 ? 1 : 2)) continue;
            string action = (string)button.GetMeta("action");
            _pressed[action] = _pressed.GetValueOrDefault(action) + 1;
            if (button.ToggleMode) button.ButtonPressed = true;
            else button.EmitSignal(BaseButton.SignalName.Pressed);
            _sincePress = 0;
            return;
        }
    }

    private static bool Doomed(Node node)
    {
        for (var n = node; n is not null; n = n.GetParent()) if (n.IsQueuedForDeletion()) return true;
        return false;
    }

    private static IEnumerable<BaseButton> Buttons(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is BaseButton b && b.HasMeta("action")) yield return b;
            foreach (var inner in Buttons(child)) yield return inner;
        }
    }

    private void Finish(string reason)
    {
        GD.PrintErr(reason);
        GD.Print("UI-TEST FEHLER");
        GetTree().Quit(1);
    }
}
