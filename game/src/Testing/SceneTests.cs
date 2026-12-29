using System.Collections.Generic;
using System.Linq;
using Godot;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Core.Diagnostics;
using KommstHierNichtRein.Core.Round;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Spult die Partie gegen Bots im Zeitraffer bis zu einer Szene vor und hält dort die Uhr an. Club und Phase sind mit
/// gleichem <c>--players</c> und <c>--seed</c> gleich; Figuren und Punkte können abweichen, weil die Bots nach der Uhr ziehen.
/// </summary>
public static class SceneCue
{
    public const string Names = "plaedoyer, urteil, ehrung";
    private const double Settle = 1.5;
    private static double s_settled;

    /// <summary>Jedes Bild rufen; true, sobald die Szene steht und die Figuren angekommen sind. Null: Szene unbekannt.</summary>
    public static bool? Ready(string cue, double delta)
    {
        if (Boot.Game.Current?.LocalMatch is not { View: { } view } match) return false;
        bool? there = cue switch
        {
            "plaedoyer" => view.Round.Phase == RoundPhase.Plea && view.Round.Current == 1,
            "urteil" => view.Round.Phase == RoundPhase.Stamp,
            "ehrung" => view.Finished,
            _ => null,
        };
        if (there is null) return null;
        (match.TimeScale, match.BotDelay) = there.Value ? (0, 1) : (cue == "ehrung" ? 120 : 20, 1);
        if (!there.Value) { s_settled = 0; return false; }
        s_settled += delta;
        return s_settled >= Settle;
    }
}

/// <summary><see cref="Leistungsmessung"/> in einer festen Szene: <c>--spieltest=leistung --fall=plaedoyer|urteil|ehrung</c>.</summary>
public partial class SceneMeasurement : Leistungsmessung
{
    private bool _ready;

    public SceneMeasurement()
    {
        Eigene = new[]
        {
            Toggle("pfuetzen", () => Puddles()),
            Toggle("regenringe", () => Boot.Game.Current!.Street.RainRingSurfaces),
            Toggle("oberflaeche", () => Boot.Game.Current!.Hud is { } hud ? hud.GetChildren().OfType<CanvasItem>() : Enumerable.Empty<CanvasItem>()),
        };
    }

    protected override void Tick(double delta)
    {
        if (!_ready)
        {
            var state = SceneCue.Ready(Arg("fall") ?? "plaedoyer", delta);
            if (state is null) Finish(false, $"Szene unbekannt, es gibt {SceneCue.Names}");
            if (state != true) return;
            _ready = true;
        }
        base.Tick(delta);
    }

    private static IEnumerable<Node> Puddles() =>
        Boot.Game.Current!.Street.GetChildren().Where(n => n.Name.ToString() is "PuddleSign" or "PuddleRoad");

    /// <summary>Knoten aus- und wieder einblenden.</summary>
    private static Effekt Toggle(string name, System.Func<IEnumerable<Node>> nodes)
    {
        var hidden = new List<Node>();
        return new Effekt(name, () => nodes().Any(Visible),
            () => { hidden = nodes().Where(Visible).ToList(); hidden.ForEach(n => n.Set("visible", false)); },
            () => hidden.Where(GodotObject.IsInstanceValid).ToList().ForEach(n => n.Set("visible", true)));
    }

    private static bool Visible(Node n) => n.Get("visible").AsBool();
}

/// <summary>
/// Bild derselben Szenen: <c>--spieltest=bild --fall=… --bild=pfad.png [--ohne-oberflaeche]</c>. Braucht einen echten Renderer.
/// </summary>
public partial class SceneShot : BildTest
{
    private bool _ready;

    protected override void Tick(double delta)
    {
        if (!_ready)
        {
            var state = SceneCue.Ready(Arg("fall") ?? "plaedoyer", delta);
            if (state is null) Finish(false, $"Szene unbekannt, es gibt {SceneCue.Names}");
            if (state != true) return;
            _ready = true;
            if (OS.GetCmdlineUserArgs().Contains("--ohne-oberflaeche"))
                foreach (var layer in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) layer.Visible = false;
        }
        base.Tick(delta);
    }
}

/// <summary>
/// Beobachtet alle Figuren über die erste Runde einer Partie und gibt die Befunde von <see cref="MotionCheck"/> als Liste
/// aus (<c>--spieltest=bewegung</c>). Die Liste ist eine Meldung und kein Fehlschlag: Was davon stört, entscheidet ein Mensch.
/// </summary>
public partial class MotionTest : Spieltest
{
    private const double SampleEvery = 1 / 30.0;
    private const int Rounds = 1;
    private static readonly string[] Legs = { "bein", "schuh", "fuss", "huf" };

    private readonly Dictionary<string, List<MotionSample>> _samples = new();
    private readonly Dictionary<string, string> _bodies = new();
    private double _time, _next;

    protected override double TimeoutSeconds => 900;

    protected override void Tick(double delta)
    {
        if (Boot.Game.Current?.LocalMatch is not { View: { } view } match) return;
        // Die ganze Szene schneller, damit Tween, Beine und Phasen im Verhältnis bleiben.
        Engine.TimeScale = 6;
        match.BotDelay = 2.5;
        _time += delta;
        if (_time >= _next)
        {
            _next = _time + SampleEvery;
            foreach (var avatar in Boot.Game.Current.Street.FindChildren("Avatar_*", "Node3D", true, false).OfType<Avatar>()) Sample(avatar);
        }
        if (view.RoundIndex < Rounds && !view.Finished) return;

        Engine.TimeScale = 1;
        var findings = _samples.OrderBy(s => s.Key).SelectMany(s => MotionCheck.Check(s.Key, s.Value)).ToList();
        foreach (var f in findings.OrderBy(f => f.Fault)) GD.Print("BEWEGUNG " + f);
        int samples = _samples.Values.Sum(s => s.Count);
        Finish(samples > 1000, $"{_samples.Count} Auftritte, {samples} Messpunkte, {findings.Count} Befunde");
    }

    /// <summary>Ein Messpunkt. Unsichtbare Figuren und neue Körper beginnen einen neuen Abschnitt.</summary>
    private void Sample(Avatar avatar)
    {
        string id = avatar.Name;
        string role = Boot.Game.Current!.LocalMatch!.View.Round.Guests.FirstOrDefault(g => id == "Avatar_" + g.PlayerId)?.RoleId ?? "";
        string body = avatar.Bouncer ? "tuersteher" : $"{avatar.BodyId ?? "gast"} ({role})";
        if (!avatar.IsVisibleInTree()) { _bodies.Remove(id); return; }
        if (!_bodies.TryGetValue(id, out var key) || !key.StartsWith(body + "#")) _bodies[id] = key = $"{body}#{_samples.Count}";
        if (!_samples.TryGetValue(key, out var list)) _samples[key] = list = new List<MotionSample>();

        var meshes = avatar.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.IsVisibleInTree()).ToList();
        var legs = meshes.Where(m => Legs.Any(m.Name.ToString().Contains)).ToList();
        if (meshes.Count == 0) return;
        double foot = meshes.Min(Lowest) - avatar.GlobalPosition.Y;
        double pose = meshes.Sum(m => m.Transform.Basis.GetEuler().X + m.Transform.Basis.GetEuler().Z + m.GlobalTransform.Basis.GetEuler().Y);
        double? leg = legs.Count == 0 ? null : legs.Max(m => System.Math.Abs(Mathf.RadToDeg(m.Transform.Basis.GetEuler().X)));
        list.Add(new MotionSample(_time, avatar.GlobalPosition.X, avatar.GlobalPosition.Z, foot, Mathf.RadToDeg(meshes[0].GlobalTransform.Basis.GetEuler().Y), leg, pose));
    }

    private static double Lowest(MeshInstance3D mesh)
    {
        var box = mesh.GetAabb();
        return Enumerable.Range(0, 8).Min(i => (mesh.GlobalTransform * box.GetEndpoint(i)).Y);
    }
}
