using System;
using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>Uhr der Phase: Ring, der abläuft, mit den Sekunden darin. Die letzten zehn Sekunden pulsieren orange.</summary>
public partial class TimerRing : Control
{
    private const double Hurry = 10;
    private double _total = 1, _left;
    private bool _running;

    public TimerRing() => CustomMinimumSize = new Vector2(52, 52);

    /// <summary>Neue Phase: ab hier gilt die erste gemeldete Restzeit als voller Ring.</summary>
    public void Restart() => _total = 0;

    public void Show(double left, bool running)
    {
        _left = Math.Max(0, left);
        _running = running;
        _total = Math.Max(_total, _left);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_running) return;
        var center = Size / 2;
        float radius = Mathf.Min(Size.X, Size.Y) / 2 - 4;
        bool hurry = _left <= Hurry;
        var color = hurry ? Ui.Alarm : Ui.Paper;
        if (hurry) radius += Mathf.Sin((float)_left * Mathf.Tau) * 1.5f;
        DrawArc(center, radius, 0, Mathf.Tau, 48, new Color(Ui.Paper, 0.15f), 5, true);
        if (_left > 0) DrawArc(center, radius, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)(_left / Math.Max(1, _total)), 48, color, 5, true);
        string text = $"{Math.Ceiling(_left):0}";
        var size = Ui.Title.GetStringSize(text, HorizontalAlignment.Left, -1, 20);
        DrawString(Ui.Title, center + new Vector2(-size.X / 2, Ui.Title.GetAscent(20) - size.Y / 2), text, HorizontalAlignment.Left, -1, 20, color);
    }
}
