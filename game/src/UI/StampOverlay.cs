using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Stempel beim Urteil (Konzept 3.3: „Ein Stempel knallt auf den Screen“), Greybox: schräger Schriftzug fällt groß ins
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
        _style = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Colors.Red, DrawCenter = false };
        _style.SetBorderWidthAll(8);
        _style.SetContentMarginAll(20);
        _stamp.AddThemeStyleboxOverride("panel", _style);
        _label.AddThemeFontSizeOverride("font_size", 64);
        _stamp.AddChild(_label);
        AddChild(_stamp);
        Visible = false;
    }

    public void Slam(string text, bool admitted)
    {
        var color = admitted ? new Color(0.2f, 1f, 0.4f) : new Color(1f, 0.15f, 0.2f);
        _label.Text = text;
        _label.AddThemeColorOverride("font_color", color);
        _style.BorderColor = color;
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
        }).CallDeferred();
    }

    public void Fade()
    {
        if (!Visible) return;
        CreateTween().TweenProperty(this, "modulate:a", 0f, 0.25f).Finished += () => Visible = false;
    }
}
