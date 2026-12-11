using System;
using System.Threading.Tasks;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Progress;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Ergebniskarte am Partie-Ende (5.6, Konzept 10): Spitzname, Name, Rolle und beste Ausrede, Punkte und Platz.
/// Greybox in Palettenfarben. <see cref="SaveAsync"/> rendert sie in einer eigenen <see cref="SubViewport"/> als PNG
/// (1080 × 1080, teilbar), unabhängig vom aktuellen Bildschirm.
/// </summary>
public partial class ResultCardView : PanelContainer
{
    public static readonly Vector2I ImageSize = new(1080, 1080);
    private static readonly Color Paper = Color.FromHtml("1c1b24");
    private static readonly Color Ink = Color.FromHtml("f6f2ea");
    private static readonly Color Accent = Color.FromHtml("ff2e88");
    private static readonly Color Gold = Color.FromHtml("f4d21c");

    private readonly ResultCard _card;
    private readonly CardTexts _texts;
    private readonly float _scale;

    public ResultCardView(ResultCard card, CardTexts texts, float scale = 1f)
    {
        _card = card;
        _texts = texts;
        _scale = scale;
    }

    public ResultCardView() : this(new ResultCard("", Nickname.NightOwl, null, null, 0, 1, 0, 0), null!, 1f) { }

    public override void _Ready()
    {
        var style = new StyleBoxFlat { BgColor = Paper, BorderColor = Accent };
        style.SetBorderWidthAll((int)(6 * _scale));
        style.SetCornerRadiusAll((int)(12 * _scale));
        style.SetContentMarginAll(24 * _scale);
        AddThemeStyleboxOverride("panel", style);
        CustomMinimumSize = new Vector2(420, 0) * _scale;

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", (int)(10 * _scale));
        AddChild(box);
        box.AddChild(Line(Tr("RESULT_TITLE").ToUpperInvariant(), 16, Accent));
        box.AddChild(Line(Tr(_card.NicknameKey), 34, Gold));
        box.AddChild(Line(_card.PlayerName, 24, Ink));
        if (_card.RoleId is { } role) box.AddChild(Line(string.Format(Tr("RESULT_ROLE"), _texts.Role(role)), 18, Ink));
        if (_card.ExcuseId is { } excuse) box.AddChild(Line(string.Format(Tr("RESULT_EXCUSE"), _texts.Excuse(excuse)), 18, Ink));
        box.AddChild(Line(string.Format(Tr(_card.Score == 1 ? "RESULT_SCORE_ONE" : "RESULT_SCORE"), _card.Score, _card.Rank, _card.Admitted, _card.Appearances), 16, Ink));
        box.AddChild(Line(Tr("GAME_TITLE"), 14, Accent));
    }

    private Label Line(string text, int size, Color color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", (int)(size * _scale));
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    /// <summary>
    /// Rendert die Karte groß in eine eigene SubViewport und speichert sie als PNG unter <paramref name="path"/>.
    /// Gibt false zurück, wenn kein Bild entsteht (z. B. headless mit Dummy-Renderer).
    /// </summary>
    public static async Task<bool> SaveAsync(Node host, ResultCard card, CardTexts texts, string path)
    {
        var viewport = new SubViewport
        {
            Size = ImageSize,
            TransparentBg = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        var background = new ColorRect { Color = Color.FromHtml("0a0a0e"), Size = ImageSize };
        viewport.AddChild(background);
        var view = new ResultCardView(card, texts, 2.2f);
        viewport.AddChild(view);
        host.AddChild(viewport);
        try
        {
            // Zwei Frames: einer fürs Layout, einer fürs Zeichnen
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            view.Position = (new Vector2(ImageSize.X, ImageSize.Y) - view.Size) / 2;
            await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = viewport.GetTexture()?.GetImage();
            if (image is null || image.IsEmpty()) return false;
            DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
            return image.SavePng(path) == Error.Ok;
        }
        catch (Exception e)
        {
            GD.PushWarning("Ergebniskarte: " + e.Message);
            return false;
        }
        finally
        {
            viewport.QueueFree();
        }
    }
}
