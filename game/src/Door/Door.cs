using Godot;

namespace KommstHierNichtRein.Door;

/// <summary>
/// Stahltür des Clubs (Umsetzungsplan 1.5, Modell aus 1.6: <c>stahltuer.glb</c>, Ursprung am Scharnier unten links):
/// Scharnier links, schwingt beim Urteil nach innen auf. Fehlt das Modell, steht das Greybox-Türblatt da.
/// <see cref="Opened"/> meldet sich, damit der Club-Bass den Tür-Filter öffnet.
/// </summary>
public partial class Door : Node3D
{
    public const float Width = 1.4f;
    public const float Height = 2.4f;
    private const float OpenDegrees = -100f;
    private const double SwingSeconds = 0.4;

    private Tween? _tween;

    [Signal]
    public delegate void OpenedEventHandler(bool open);

    public bool IsOpen { get; private set; }

    public override void _Ready()
    {
        if (World.Ps1Model.Load("stahltuer") is { } model)
        {
            AddChild(model);
            return;
        }
        var leaf = new CsgBox3D
        {
            Name = "Leaf",
            Size = new Vector3(Width, Height, 0.12f),
            Position = new Vector3(Width / 2, Height / 2, 0),
            Material = World.Greybox.Material(new Color(0.32f, 0.34f, 0.38f)),
        };
        AddChild(leaf);
        var handle = new CsgBox3D
        {
            Name = "Handle",
            Size = new Vector3(0.08f, 0.5f, 0.1f),
            Position = new Vector3(Width - 0.2f, Height / 2, 0.11f),
            Material = World.Greybox.Material(new Color(0.75f, 0.75f, 0.7f)),
        };
        AddChild(handle);
    }

    public void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        IsOpen = open;
        _tween?.Kill();
        _tween = CreateTween().SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _tween.TweenProperty(this, "rotation_degrees:y", open ? OpenDegrees : 0f, SwingSeconds);
        EmitSignal(SignalName.Opened, open);
    }
}
