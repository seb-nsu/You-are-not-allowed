using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Glücksrad beim Karten-Draft (Konzept 3.3), Greybox: Rollennamen laufen erst schnell, dann langsamer durch und
/// bleiben auf deiner Rolle stehen. Danach blendet das Rad aus.
/// </summary>
public partial class DraftWheel : PanelContainer
{
    public const double SpinSeconds = 1.8;
    private const double HoldSeconds = 1.2;

    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private IReadOnlyList<string> _names = Array.Empty<string>();
    private string _result = "";
    private double _t = -1;
    private double _nextTick;
    private int _index;

    public bool Spinning => _t >= 0;

    public override void _Ready()
    {
        var style = new StyleBoxFlat { BgColor = new Color(0.9f, 0.1f, 0.5f, 0.92f), CornerRadiusTopLeft = 12, CornerRadiusTopRight = 12, CornerRadiusBottomLeft = 12, CornerRadiusBottomRight = 12 };
        style.SetContentMarginAll(18);
        AddThemeStyleboxOverride("panel", style);
        _label.AddThemeFontSizeOverride("font_size", 30);
        AddChild(_label);
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Dreht das Rad und hält auf <paramref name="result"/>.</summary>
    public void Spin(IEnumerable<string> names, string result)
    {
        _names = names.Where(n => n != result).OrderBy(_ => Random.Shared.Next()).Take(24).Append(result).ToList();
        _result = result;
        _t = 0;
        _nextTick = 0;
        _index = 0;
        Modulate = Colors.White;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (_t < 0) return;
        _t += delta;
        if (_t < SpinSeconds)
        {
            if (_t < _nextTick) return;
            _label.Text = _names[_index++ % Math.Max(1, _names.Count - 1)];
            // Wird langsamer: Abstand wächst quadratisch mit der Zeit
            double p = _t / SpinSeconds;
            _nextTick = _t + 0.04 + 0.25 * p * p;
            return;
        }
        if (_label.Text != _result) _label.Text = _result;
        if (_t > SpinSeconds + HoldSeconds)
        {
            _t = -1;
            CreateTween().TweenProperty(this, "modulate:a", 0f, 0.3f).Finished += () => Visible = false;
        }
    }
}
