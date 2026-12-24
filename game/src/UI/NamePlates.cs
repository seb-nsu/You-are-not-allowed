using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Namensschilder über den Figuren: Name in Spielerfarbe, Rolle und Merkmale. Liegt als eigene Ebene unter dem HUD und
/// folgt den Figuren im Bild. Schilder, die sich überdecken würden, rücken nach oben. Bleibt auch sichtbar, wenn die
/// Oberfläche für Aufnahmen ausgeblendet ist (F10).
/// </summary>
public partial class NamePlates : CanvasLayer
{
    /// <summary>Gruppe der Flächen, unter denen keine Schilder liegen sollen (Bühne, Gästeliste).</summary>
    public const string CoverGroup = "covers_plates";

    private const float PlateWidth = 146, TopEdge = 66, Edge = 6;

    public sealed record Info(string Name, Color Color, string Role, IReadOnlyList<string> Tags, string Note, bool Visible);

    private sealed class Plate
    {
        public required PanelContainer View;
        /// <summary>Nur der Name, wenn für das volle Schild kein Platz ist (acht Gäste).</summary>
        public required PanelContainer Short;
        public required Node3D Target;
        public Info? Info;
    }

    private readonly Camera3D _camera;
    private readonly Dictionary<string, Plate> _plates = new();

    public NamePlates(Camera3D camera)
    {
        _camera = camera;
        Layer = 0;
    }

    public NamePlates() : this(null!) { }

    public void Set(string id, Node3D target, Info info)
    {
        if (_plates.TryGetValue(id, out var plate) && Same(plate.Info, info)) return;
        plate?.View.QueueFree();
        plate?.Short.QueueFree();
        var view = Build(info);
        var small = Build(info with { Role = "", Tags = System.Array.Empty<string>(), Note = "" });
        view.Visible = small.Visible = false;
        AddChild(view);
        AddChild(small);
        _plates[id] = new Plate { View = view, Short = small, Target = target, Info = info };
    }

    private static bool Same(Info? a, Info b) =>
        a is not null && a.Name == b.Name && a.Color == b.Color && a.Role == b.Role && a.Note == b.Note && a.Visible == b.Visible && a.Tags.SequenceEqual(b.Tags);

    private static PanelContainer Build(Info info)
    {
        var box = Ui.Box(new Color(Ui.Night, 0.82f), 7, 7);
        box.BorderColor = info.Color;
        box.BorderWidthBottom = 4;
        var column = Ui.Column(2, Ui.Heading(info.Name, 16, wrap: false));
        ((Label)column.GetChild(0)).HorizontalAlignment = HorizontalAlignment.Center;
        if (info.Role.Length > 0)
        {
            var role = Ui.Text(info.Role, 13, Ui.Paper, Ui.Bold);
            role.HorizontalAlignment = HorizontalAlignment.Center;
            role.AddThemeConstantOverride("line_spacing", -1);
            column.AddChild(role);
        }
        if (info.Tags.Count > 0)
        {
            var traits = Ui.Traits(info.Tags, new Color(Ui.Paper, 0.16f), Ui.Paper, 11);
            traits.Alignment = FlowContainer.AlignmentMode.Center;
            column.AddChild(traits);
        }
        if (info.Note.Length > 0) column.AddChild(Ui.Text(info.Note, 13, Ui.Gold, Ui.Bold));
        var panel = Ui.Panel(box, column);
        panel.CustomMinimumSize = new Vector2(info.Role.Length > 0 ? PlateWidth : 60, 0);
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        return panel;
    }

    public override void _Process(double delta)
    {
        var screen = GetViewport().GetVisibleRect().Size;
        var placed = new List<Rect2>();
        var covers = GetTree().GetNodesInGroup(CoverGroup).OfType<Control>().Where(c => c.IsVisibleInTree()).Select(c => c.GetGlobalRect()).ToList();
        foreach (var plate in _plates.Values.OrderBy(p => p.Target.GlobalPosition.X))
        {
            var head = plate.Target.GlobalPosition + Vector3.Up * 2.0f * plate.Target.Scale.Y;
            bool show = plate.Info!.Visible && plate.Target.IsVisibleInTree() && !_camera.IsPositionBehind(head);
            plate.View.Visible = plate.Short.Visible = false;
            if (!show) continue;
            var at = _camera.UnprojectPosition(head);
            if (at.X < 0 || at.X > screen.X) continue;
            // Erst das volle Schild, sonst nur der Name; passt auch der nicht, bleibt das Schild weg.
            foreach (var view in new[] { plate.View, plate.Short })
                if (Place(view, at, screen, placed, covers)) break;
        }
    }

    private static bool Place(PanelContainer view, Vector2 at, Vector2 screen, List<Rect2> placed, List<Rect2> covers)
    {
        view.ResetSize();
        var size = view.Size;
        var rect = new Rect2(Mathf.Clamp(at.X - size.X / 2, Edge, screen.X - size.X - Edge), Mathf.Max(TopEdge, at.Y - size.Y), size);
        foreach (var other in placed)
            if (rect.Intersects(other)) rect.Position = new Vector2(rect.Position.X, Mathf.Max(TopEdge, other.Position.Y - size.Y - 4));
        if (placed.Any(r => rect.Intersects(r)) || covers.Any(r => rect.Intersects(r))) return false;
        placed.Add(rect);
        view.Position = rect.Position.Round();
        return view.Visible = true;
    }
}
