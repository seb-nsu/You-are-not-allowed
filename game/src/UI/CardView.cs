using System;
using System.Linq;
using Godot;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Eine Spielkarte in der Oberfläche: helles Papier, farbiger Kopf mit Symbol je Kartenart, darunter der Inhalt.
/// Aufbau und Farben entsprechen den gedruckten Karten aus <c>tools/papierspiel.py</c> (Art-Bible 10). Rollenkarten
/// zeigen die Figur aus der Schlange (<see cref="RolePortrait"/>). Texte wählen ihre Schriftgröße nach Länge.
/// </summary>
public partial class CardView : Control
{
    public static readonly Color RoleColor = Color.FromHtml("ff2e88");
    public static readonly Color ExcuseColor = Color.FromHtml("ff7a1e");
    public static readonly Color GoalColor = Color.FromHtml("3dff8a");
    public static readonly Color OrderColor = Color.FromHtml("2f6fd0");
    public static readonly Color JokerColor = Color.FromHtml("b44cff");

    private const float Pad = 10;
    private const float HeaderHeight = 26;

    private readonly PanelContainer _face = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly VBoxContainer _body = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly float _width, _height;

    private CardView(string kind, string icon, Color color, Vector2 size)
    {
        CustomMinimumSize = size;
        MouseFilter = MouseFilterEnum.Ignore;
        _width = size.X - 2 * Pad;
        _height = size.Y - HeaderHeight - 2 * Pad;

        var paper = Ui.Box(Ui.Paper, 10, 0);
        paper.ShadowColor = new Color(0, 0, 0, 0.45f);
        paper.ShadowSize = 7;
        paper.ShadowOffset = new Vector2(0, 3);
        _face.AddThemeStyleboxOverride("panel", paper);
        _face.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_face);

        var ink = color.Luminance > 0.33f ? Ui.Night : Ui.Paper;
        var band = Ui.Box(color, 0, 0);
        band.CornerRadiusTopLeft = band.CornerRadiusTopRight = 10;
        band.ContentMarginLeft = band.ContentMarginRight = Pad;
        var head = Ui.Panel(band, Ui.Row(6, Ui.Icon(icon, 16, ink), Ui.Text(kind.ToUpper(), 13, ink, Ui.Title, wrap: false)));
        head.CustomMinimumSize = new Vector2(0, HeaderHeight);
        head.MouseFilter = MouseFilterEnum.Ignore;

        var margin = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, (int)Pad);
        _body.AddThemeConstantOverride("separation", 5);
        margin.AddChild(_body);
        var column = Ui.Column(0, head, margin);
        column.MouseFilter = MouseFilterEnum.Ignore;
        _face.AddChild(column);
    }

    public CardView() : this("", "kind_role", RoleColor, new Vector2(160, 220)) { }

    // ---------- Kartenarten ----------

    public static CardView Role(CardTexts texts, string roleId, Vector2 size)
    {
        var card = new CardView(T("CARD_ROLE"), "kind_role", RoleColor, size);
        var role = texts.Card<RoleCard>(roleId);
        float chips = role.Tags.Count == 0 ? 0 : role.Tags.Count > 2 ? 40 : 20;
        float picture = card._height * 0.46f;
        card._body.AddChild(card.Picture(role, picture));
        card.Fit(texts.Role(roleId), Ui.Title, card._height - picture - chips - 12, 22, 12);
        card._body.AddChild(Ui.Spacer());
        if (role.Tags.Count > 0) card._body.AddChild(Ui.Traits(role.Tags, RoleColor, Ui.Night, 11));
        return card;
    }

    public static CardView Excuse(CardTexts texts, string excuseId, Vector2 size)
    {
        var card = new CardView(T("CARD_EXCUSE"), "kind_excuse", ExcuseColor, size);
        var cues = texts.Cues(excuseId).ToList();
        float cueSpace = card._height * 0.5f;
        card.Fit(texts.Excuse(excuseId), Ui.Bold, card._height - cueSpace - 8, 22, 12);
        card._body.AddChild(Ui.Spacer());
        foreach (var (cue, i) in cues.Select((c, i) => (c, i)))
        {
            var text = Ui.Fitted(cue, Ui.Body, card._width - 18, cueSpace / 3 - 5, 15, 10, Ui.Ink);
            var number = Ui.Text($"{i + 1}", 14, ExcuseColor.Darkened(0.15f), Ui.Title, wrap: false);
            number.CustomMinimumSize = new Vector2(10, 0);
            number.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            card._body.AddChild(new ColorRect { Color = new Color(Ui.Ink, 0.14f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
            card._body.AddChild(Ui.Row(8, number, text));
        }
        card._body.AddThemeConstantOverride("separation", 2);
        return card;
    }

    public static CardView Goal(CardTexts texts, string goalId, Vector2 size)
    {
        var card = new CardView(T("CARD_GOAL"), "kind_goal", GoalColor, size);
        card._body.AddChild(Ui.Spacer());
        card._body.AddChild(Badge("kind_goal", Color.FromHtml("1f8a5a"), 40));
        card.Fit(texts.Goal(goalId), Ui.Bold, card._height - 56, 20, 12, center: true);
        card._body.AddChild(Ui.Spacer());
        return card;
    }

    /// <summary>Auftrag des Türstehers: Bann rot, Pflicht grün.</summary>
    public static CardView Order(CardTexts texts, string orderId, Vector2 size)
    {
        var card = new CardView(T("CARD_ORDER"), "kind_order", OrderColor, size);
        float half = card._height / 2 - 28;
        card.OrderPart("ban", T("CARD_BAN"), Ui.Red, texts.Ban(orderId), half);
        card._body.AddChild(Ui.Spacer());
        card._body.AddChild(new ColorRect { Color = new Color(Ui.Ink, 0.14f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
        card.OrderPart("check", T("CARD_DUTY"), Color.FromHtml("1f8a5a"), texts.Duty(orderId), half);
        card._body.AddChild(Ui.Spacer());
        return card;
    }

    /// <summary>Joker oder Chaos-Karte; <paramref name="footer"/> ist z. B. der Knopf zum Zünden.</summary>
    public static CardView Joker(CardTexts texts, string jokerId, bool chaos, Vector2 size, Control? footer = null, float footerHeight = 0)
    {
        var card = new CardView(T(chaos ? "CARD_CHAOS" : "CARD_JOKER"), JokerIcon(jokerId), JokerColor, size);
        float space = card._height - footerHeight - 10;
        card.Fit(texts.JokerTitle(jokerId), Ui.Title, space * 0.36f, 18, 12);
        card.Fit(texts.JokerText(jokerId), Ui.Body, space * 0.62f, 15, 10);
        card._body.AddChild(Ui.Spacer());
        if (footer is not null) card._body.AddChild(footer);
        return card;
    }

    /// <summary>Jeder Joker aus dem Grundspiel hat ein eigenes Symbol, Karten aus eigenen Decks bekommen den Stern.</summary>
    private static string JokerIcon(string jokerId)
    {
        string own = jokerId.Replace('.', '_');
        return Ui.IconTexture(own) is null ? "kind_joker" : own;
    }

    // ---------- Verhalten ----------

    /// <summary>Karte von unten einblenden, nach <paramref name="delay"/> Sekunden.</summary>
    public void Deal(float delay)
    {
        TreeEntered += () =>
        {
            Modulate = new Color(1, 1, 1, 0);
            Callable.From(() =>
            {
                _face.Position = new Vector2(0, 90);
                var tween = CreateTween().SetParallel();
                tween.TweenProperty(_face, "position:y", 0f, 0.35f).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                tween.TweenProperty(this, "modulate:a", 1f, 0.15f).SetDelay(delay);
            }).CallDeferred();
        };
    }

    /// <summary>
    /// Karte als Knopf. Mit <paramref name="toggle"/> lässt sie sich an- und abwählen (Urteil); gewählt trägt sie einen
    /// grünen Rahmen.
    /// </summary>
    public Button AsButton(string action, Action<bool> pressed, bool toggle = false, bool selected = false)
    {
        var button = new Button { CustomMinimumSize = CustomMinimumSize, ToggleMode = toggle, ButtonPressed = selected, MouseDefaultCursorShape = CursorShape.PointingHand };
        SetAnchorsPreset(LayoutPreset.FullRect);
        button.AddChild(this);
        var empty = new StyleBoxEmpty();
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" }) button.AddThemeStyleboxOverride(state, empty);
        var frame = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        button.AddChild(frame);
        void Outline()
        {
            bool on = toggle && button.ButtonPressed, hot = button.IsHovered() || button.HasFocus();
            var style = Ui.Box(Colors.Transparent, 10, 0, on ? Ui.Green : Ui.Paper, on ? 5 : 3);
            style.DrawCenter = false;
            style.SetExpandMarginAll(on ? 4 : 2);
            frame.AddThemeStyleboxOverride("panel", style);
            frame.Visible = on || hot;
        }
        foreach (var change in new Action<Action>[] { a => button.MouseEntered += a, a => button.MouseExited += a, a => button.FocusEntered += a, a => button.FocusExited += a })
            change(Outline);
        button.SetMeta("action", action);
        if (toggle) button.Toggled += on => { Outline(); pressed(on); };
        else button.Pressed += () => pressed(true);
        Ui.Juice(button, 1.04f);
        Outline();
        return button;
    }

    // ---------- Bausteine ----------

    private void Fit(string text, Font font, float height, int max, int min, bool center = false)
    {
        var label = Ui.Fitted(text, font, _width, height, max, min, Ui.Night);
        if (center) label.HorizontalAlignment = HorizontalAlignment.Center;
        _body.AddChild(label);
    }

    private void OrderPart(string icon, string title, Color color, string text, float height)
    {
        _body.AddChild(Ui.Row(6, Ui.Icon(icon, 16, color), Ui.Text(title.ToUpper(), 14, color, Ui.Title, wrap: false)));
        Fit(text, Ui.Bold, height, 17, 11);
    }

    /// <summary>Ausweisfoto der Rolle auf farbigem Grund; ohne Kostüm ihr Merkmal als großes Symbol.</summary>
    private Control Picture(RoleCard role, float height)
    {
        var back = Ui.Box(RoleColor.Lerp(Ui.Paper, 0.72f), 6, 0);
        var icon = Ui.Icon(role.Tags.Count > 0 ? "tag_" + role.Tags[0] : "player", height * 0.62f, RoleColor.Darkened(0.1f));
        icon.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var photo = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore,
        };
        var panel = Ui.Panel(back, icon);
        panel.AddChild(photo);
        panel.CustomMinimumSize = new Vector2(0, height);
        panel.MouseFilter = MouseFilterEnum.Ignore;
        void Request() => RolePortrait.Request(this, role, texture =>
        {
            if (!IsInstanceValid(photo)) return;
            photo.Texture = texture;
            icon.Visible = false;
        });
        TreeEntered += Request;
        return panel;
    }

    private static TextureRect Badge(string icon, Color color, float size)
    {
        var badge = Ui.Icon(icon, size, color);
        badge.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        return badge;
    }

    private static string T(string key) => TranslationServer.Translate(key);
}
