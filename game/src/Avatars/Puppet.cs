using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Bewegt ein Würfelmodell ohne Skelett: Arme, Beine und Flügel drehen sich um ihr Gelenk, Kopf und Rumpf wippen.
/// Welche Teile zusammengehören, sagt ihr Name (<c>arm_r</c>, <c>hand_r</c>, <c>bein_l</c>, <c>schuh_l</c> …), darum läuft
/// dieselbe Bewegung auf Gast, Tieren und Essen und nimmt Kleidung und getragene Props mit.
/// </summary>
public sealed class Puppet
{
    private static readonly string[] ArmNames = { "arm", "hand", "pfote", "greifer", "kralle", "aermel", "seitenflosse", "handschuh", "fluegel" };
    private static readonly string[] LegNames = { "bein", "schuh", "fuss", "huf", "knie" };
    private static readonly string[] WingNames = { "fluegel", "feder", "augenfleck" };

    /// <summary>Handprops, die man hochhält; alles andere hängt am gestreckten Arm.</summary>
    private static readonly HashSet<string> Raised = new()
    {
        "microphone", "phone", "magnifier", "beer_mug", "shot_tray", "flowers", "wand", "lollipop", "torch", "trophy", "crystal_ball",
        "mouth_mirror", "carrot", "rubber_duck", "onion", "pizza_box", "clipboard", "teddy", "foil", "scissors", "plunger", "umbrella", "balloon",
    };

    private sealed class Limb
    {
        public required Vector3 Pivot;
        public readonly List<(Node3D Node, Transform3D Home)> Parts = new();
    }

    private readonly Node3D _model;
    private readonly Transform3D _modelRest;
    private readonly Node3D? _head;
    private readonly Transform3D _headRest;
    private readonly Node3D? _hand;
    private readonly Transform3D _handRest;
    private readonly Limb _armR, _armL, _legR, _legL, _wingR, _wingL;
    private readonly float _hold;
    private readonly float _phase;

    private double _time;
    private float _walk, _talk, _cheer, _sad, _heading;

    /// <summary>Wie die Figur gerade drauf ist; kommt vom Urteil an der Tür.</summary>
    public Mood Mood { get; set; }

    public Puppet(Node3D model, string? accessoryId, float phase)
    {
        _model = model;
        _modelRest = model.Transform;
        _phase = phase;
        _head = model.FindChild("head", true, false) as Node3D;
        _headRest = _head?.Transform ?? Transform3D.Identity;
        _hand = model.FindChild("hand_socket", true, false) as Node3D;
        _handRest = _hand?.Transform ?? Transform3D.Identity;

        var parts = new List<MeshInstance3D>();
        Collect(model, parts);
        bool hasArms = parts.Any(p => Is(p, new[] { "arm" }, "_r"));
        bool Wing(Node3D n) => hasArms && WingNames.Any(w => n.Name.ToString().Contains(w));
        Limb Make(Func<MeshInstance3D, bool> belongs)
        {
            var own = parts.Where(belongs).ToList();
            var limb = new Limb { Pivot = PivotOf(own) };
            limb.Parts.AddRange(own.Select(n => ((Node3D)n, n.Transform)));
            return limb;
        }
        _armR = Make(n => !Wing(n) && Is(n, ArmNames, "_r"));
        _armL = Make(n => !Wing(n) && Is(n, ArmNames, "_l"));
        _legR = Make(n => !Is(n, ArmNames, "_r") && Is(n, LegNames, "_r"));
        _legL = Make(n => !Is(n, ArmNames, "_l") && Is(n, LegNames, "_l"));
        _wingR = Make(n => Wing(n) && n.Name.ToString().EndsWith("_r"));
        _wingL = Make(n => Wing(n) && n.Name.ToString().EndsWith("_l"));
        _hold = accessoryId is not null && Raised.Contains(accessoryId) ? -62f : 0f;
        Pose(0, 0);
    }

    /// <summary>Ein Bild weiter: <paramref name="way"/> ist der Weg seit dem letzten Bild, <paramref name="voice"/> geht von 0 bis 1.</summary>
    public void Advance(double delta, Vector3 way, float voice)
    {
        float speed = way.Length() / (float)delta;
        _time += delta;
        float step = Mathf.Clamp((float)delta * 9f, 0, 1);
        _walk = Mathf.Lerp(_walk, Mathf.Clamp(speed / 1.2f, 0, 1), step);
        _talk = Mathf.Lerp(_talk, voice > 0.08f ? 1 : 0, step);
        _cheer = Mathf.Lerp(_cheer, Mood == Mood.Cheer ? 1 : 0, step);
        _sad = Mathf.Lerp(_sad, Mood == Mood.Sad ? 1 : 0, step * 0.6f);
        // Beim Gehen dreht sich die Figur in Laufrichtung, danach wieder nach vorn.
        float heading = speed > 0.25f ? Mathf.Clamp(Mathf.Atan2(way.X, way.Z), -1.35f, 1.35f) : 0;
        _heading = Mathf.LerpAngle(_heading, heading, step);
        Pose((float)_time + _phase, voice);
    }

    /// <summary>Zurück in die Haltung, in der das Modell gebaut wurde.</summary>
    public void Rest()
    {
        foreach (var limb in new[] { _armR, _armL, _legR, _legL, _wingR, _wingL }) Turn(limb, Vector3.Zero);
        if (GodotObject.IsInstanceValid(_head) && _head is not null) _head.Transform = _headRest;
        if (GodotObject.IsInstanceValid(_hand) && _hand is not null) _hand.Transform = _handRest;
        if (GodotObject.IsInstanceValid(_model)) _model.Transform = _modelRest;
    }

    private void Pose(float t, float voice)
    {
        float stride = Mathf.Sin(t * 11f) * _walk;
        float breath = Mathf.Sin(t * 1.9f);
        float sway = Mathf.Sin(t * 0.8f);
        float gesture = _talk * (0.6f + 0.4f * Mathf.Sin(t * 5.3f));
        float jump = _cheer * Mathf.Abs(Mathf.Sin(t * 7f));

        // Arme: vor und zurück beim Gehen, links gestikulierend beim Reden, hoch beim Jubeln
        float swing = 38f * stride;
        Turn(_armR, new Vector3(Mathf.Lerp(-swing * (_hold < 0 ? 0.2f : 1) + _hold - gesture * 14f, -165, _cheer) + _sad * 6f, 0, -(3f + breath * 1.2f) * (1 - _cheer) - _cheer * 14f));
        Turn(_armL, new Vector3(Mathf.Lerp(swing - gesture * 55f, -165, _cheer) + _sad * 6f, 0, (3f + breath * 1.2f) * (1 - _cheer) + _cheer * 14f + gesture * 10f));
        Turn(_legR, new Vector3(swing * 0.9f, 0, 0));
        Turn(_legL, new Vector3(-swing * 0.9f, 0, 0));
        float flap = Mathf.Sin(t * 9f) * (4f + 14f * Mathf.Max(_talk, _cheer));
        Turn(_wingR, new Vector3(0, flap, 0));
        Turn(_wingL, new Vector3(0, -flap, 0));

        if (_hand is not null)
        {
            // Der Griffpunkt wandert mit der Hand, das Prop selbst bleibt aufrecht.
            var pivot = _armR.Pivot;
            float x = Mathf.DegToRad(Mathf.Lerp(-swing * (_hold < 0 ? 0.2f : 1) + _hold - gesture * 14f, -165, _cheer) + _sad * 6f);
            _hand.Transform = new Transform3D(_handRest.Basis, _armR.Parts.Count == 0 ? _handRest.Origin : pivot + new Basis(Vector3.Right, x) * (_handRest.Origin - pivot));
        }
        if (_head is not null)
        {
            float nod = breath * 0.8f + _talk * Mathf.Sin(t * 6.1f) * 4f + _sad * 24f - _cheer * 10f;
            float tilt = sway * 1.6f + _talk * Mathf.Sin(t * 2.7f) * 4f + _sad * Mathf.Sin(t * 3f) * 4f;
            _head.Transform = new Transform3D(_headRest.Basis * Basis.FromEuler(new Vector3(Mathf.DegToRad(nod), Mathf.DegToRad(sway * 4f * (1 - _sad)), Mathf.DegToRad(tilt))),
                _headRest.Origin + new Vector3(0, breath * 0.006f - _sad * 0.02f, _sad * 0.03f));
        }
        float bob = Mathf.Abs(stride) * 0.05f + jump * 0.22f;
        var lean = Basis.FromEuler(new Vector3(Mathf.DegToRad(_sad * 7f), _heading, Mathf.DegToRad(stride * 3f + sway * 0.6f)));
        _model.Transform = new Transform3D(_modelRest.Basis * lean, _modelRest.Origin + new Vector3(0, bob, 0));
    }

    private static void Turn(Limb limb, Vector3 degrees)
    {
        var basis = Basis.FromEuler(new Vector3(Mathf.DegToRad(degrees.X), Mathf.DegToRad(degrees.Y), Mathf.DegToRad(degrees.Z)));
        foreach (var (node, rest) in limb.Parts)
            if (GodotObject.IsInstanceValid(node)) node.Transform = new Transform3D(basis * rest.Basis, limb.Pivot + basis * (rest.Origin - limb.Pivot));
    }

    /// <summary>Alle Meshes unterhalb des Körpers, ohne den Kopf und ohne Dinge in der Hand.</summary>
    private static void Collect(Node node, List<MeshInstance3D> result)
    {
        foreach (var child in node.GetChildren())
        {
            string name = child.Name.ToString();
            if (name is "head" or "hand_socket") continue;
            if (child is MeshInstance3D mesh) result.Add(mesh);
            Collect(child, result);
        }
    }

    private static bool Is(Node node, string[] names, string side)
    {
        string name = node.Name.ToString();
        return name.EndsWith(side) && names.Any(name.Contains) && !(names == ArmNames && name.Contains("schuh") && !name.Contains("handschuh"));
    }

    /// <summary>Gelenk: Mitte der Oberkante aller Teile, ein Stück nach innen gerückt (Schulter oder Hüfte).</summary>
    private static Vector3 PivotOf(List<MeshInstance3D> parts)
    {
        // Kleidung und Props zählen nicht mit, sonst säße die Schulter bei Flügeln und Polstern zu weit außen.
        Aabb? all = null;
        foreach (var p in parts)
        {
            var box = p.Transform * p.GetAabb();
            all = all is { } a ? a.Merge(box) : box;
        }
        if (all is not { } b) return Vector3.Zero;
        float inner = Mathf.Abs(b.Position.X) < Mathf.Abs(b.End.X) ? b.Position.X : b.End.X;
        return new Vector3(Mathf.Lerp(inner, b.GetCenter().X, 0.6f), b.End.Y - 0.07f, b.GetCenter().Z);
    }
}

/// <summary>Stimmung einer Figur nach dem Urteil.</summary>
public enum Mood { None, Cheer, Sad }
