using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Stempel beim Urteil (Konzept 3.3: „Ein Stempel knallt auf den Screen“): schräger Schriftzug fällt groß ins
/// Bild und rastet mit Überschwinger ein, Rahmen in Grün (rein) oder Rot (raus).
/// </summary>
public partial class StampOverlay : Control
{
    public const double SlamSeconds = 0.35;
    private readonly PanelContainer _stamp = new();
    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private StyleBoxFlat _style = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _style = new StyleBoxFlat { BgColor = new Color(Ui.Night, 0.82f), BorderColor = Colors.Red, DrawCenter = true };
        _style.SetBorderWidthAll(8);
        _style.SetContentMarginAll(14);
        _style.ContentMarginLeft = _style.ContentMarginRight = 34;
        _stamp.AddThemeStyleboxOverride("panel", _style);
        _label.AddThemeFontOverride("font", Ui.Title);
        _label.AddThemeFontSizeOverride("font_size", 92);
        _stamp.AddChild(_label);
        AddChild(_stamp);
        Visible = false;
    }

    /// <summary>Stempel des Türstehers (5.6): <c>stamp.classic</c>, <c>stamp.laser</c>, <c>stamp.slime</c>, <c>stamp.flames</c>.</summary>
    public string StampId { get; private set; } = Core.Progress.Career.DefaultStamp;

    /// <summary>
    /// Schriftfarbe zeigt das Urteil (grün rein, rot raus), der Rahmen den Stempel des Türstehers: Laser dünn und
    /// doppelt, Schleim dick und weich, Flammen mit Zittern.
    /// </summary>
    public void Slam(string text, bool admitted, string? stampId = null, Color? stampColor = null)
    {
        var color = admitted ? Ui.Green : Color.FromHtml("ff4a5e");
        StampId = stampId ?? Core.Progress.Career.DefaultStamp;
        _label.Text = text;
        _label.AddThemeColorOverride("font_color", color);
        _style.BorderColor = StampId == Core.Progress.Career.DefaultStamp || stampColor is null ? color : stampColor.Value;
        _style.SetBorderWidthAll(StampId switch { "stamp.laser" => 3, "stamp.slime" => 14, _ => 8 });
        _style.SetCornerRadiusAll(StampId == "stamp.slime" ? 28 : 6);
        _style.ShadowColor = StampId == "stamp.laser" ? _style.BorderColor : new Color(0, 0, 0, 0);
        _style.ShadowSize = StampId == "stamp.laser" ? 10 : 0;
        Visible = true;
        Modulate = Colors.White;
        // Pivot erst nach dem Layout bekannt
        Callable.From(() =>
        {
            // Kein Container als Eltern: Container setzen Drehung und Skalierung ihrer Kinder zurück.
            _stamp.ResetSize();
            _stamp.Position = (Size - _stamp.Size) / 2;
            _stamp.PivotOffset = _stamp.Size / 2;
            _stamp.Rotation = Mathf.DegToRad(-12);
            _stamp.Scale = Vector2.One * 3.5f;
            var tween = CreateTween();
            tween.TweenProperty(_stamp, "scale", Vector2.One, SlamSeconds).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            if (StampId == "stamp.flames")
                foreach (var deg in new[] { -9f, -15f, -10f, -13f, -12f })
                    tween.TweenProperty(_stamp, "rotation", Mathf.DegToRad(deg), 0.05f);
        }).CallDeferred();
    }

    public void Fade()
    {
        if (!Visible) return;
        CreateTween().TweenProperty(this, "modulate:a", 0f, 0.25f).Finished += () => Visible = false;
    }
}
