using System;
using System.Threading.Tasks;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Progress;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Ergebniskarte am Partie-Ende (5.6, Konzept 10): Spitzname, Name, Rolle und beste Ausrede, Punkte und Platz.
/// Heller Ausweis mit dem Porträt der Rolle. <see cref="SaveAsync"/> rendert sie in einer eigenen <see cref="SubViewport"/> als PNG
/// (1080 × 1080, teilbar), unabhängig vom aktuellen Bildschirm.
/// </summary>
public partial class ResultCardView : PanelContainer
{
    public static readonly Vector2I ImageSize = new(1080, 1080);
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
        var style = Ui.Box(Ui.Paper, (int)(12 * _scale), 0, Ui.Pink, (int)(5 * _scale));
        AddThemeStyleboxOverride("panel", style);
        CustomMinimumSize = new Vector2(420, 0) * _scale;

        var band = Ui.Box(Ui.Pink, 0, 7 * _scale);
        var photo = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps, CustomMinimumSize = new Vector2(0, 150) * _scale, Visible = false,
        };
        var box = Ui.Column((int)(6 * _scale), Ui.Panel(band, Line(Tr("RESULT_TITLE").ToUpperInvariant(), 17, Ui.Night, Ui.Title)), photo,
            Line(Tr(_card.NicknameKey), 38, Ui.Pink.Darkened(0.12f), Ui.Title), Line(_card.PlayerName, 24, Ui.Night, Ui.Title));
        AddChild(box);
        if (_card.RoleId is { } role)
        {
            box.AddChild(Line(string.Format(Tr("RESULT_ROLE"), _texts.Role(role)), 17, Ui.Ink, Ui.Bold));
            if (IsInsideTree())
                Avatars.RolePortrait.Request(this, _texts.Card<Core.Cards.RoleCard>(role), texture =>
                {
                    if (!IsInstanceValid(photo)) return;
                    photo.Texture = texture;
                    photo.Visible = true;
                });
        }
        if (_card.ExcuseId is { } excuse) box.AddChild(Line(string.Format(Tr("RESULT_EXCUSE"), _texts.Excuse(excuse)), 17, Ui.Ink, Ui.Body));
        var score = Ui.Box(Ui.Night, 0, 8 * _scale);
        box.AddChild(Ui.Panel(score, Line(string.Format(Tr(_card.Score == 1 ? "RESULT_SCORE_ONE" : "RESULT_SCORE"), _card.Score, _card.Rank, _card.Admitted, _card.Appearances), 17, Ui.Gold, Ui.Title)));
        var title = Line(Tr("GAME_TITLE").ToUpper(), 14, Ui.Ink, Ui.Title);
        title.CustomMinimumSize = new Vector2(0, 26 * _scale);
        box.AddChild(title);
    }

    private Label Line(string text, int size, Color color, Font font)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", (int)(size * _scale));
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontOverride("font", font);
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
            // Ein paar Frames für Porträt und Layout, dann zeichnen
            for (int i = 0; i < 6; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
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
