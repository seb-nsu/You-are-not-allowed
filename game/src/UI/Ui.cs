using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KommstHierNichtRein.UI;

/// <summary>
/// Gestaltungssystem der Oberfläche (Art-Bible 10): Palettenfarben, zwei Schriften (Anton für Titel, Barlow für Text),
/// Symbole aus <c>assets/ui/icons/</c> und die Bausteine Fläche, Knopf, Text und Marke. Jede Ansicht holt ihr Aussehen
/// hier, damit Lobby, Partie und Editor gleich aussehen. Die Symbole nutzt auch <c>tools/papierspiel.py</c>.
/// </summary>
public static class Ui
{
    public static readonly Color Night = Color.FromHtml("0a0a0e");
    public static readonly Color Ink = Color.FromHtml("1c1b24");
    public static readonly Color Slate = Color.FromHtml("2e2c3a");
    public static readonly Color Steel = Color.FromHtml("4a4858");
    public static readonly Color Muted = Color.FromHtml("b0b0bc");
    public static readonly Color Paper = Color.FromHtml("f6f2ea");
    public static readonly Color Pink = Color.FromHtml("ff2e88");
    public static readonly Color Gold = Color.FromHtml("f4d21c");
    public static readonly Color Green = Color.FromHtml("3dff8a");
    public static readonly Color Red = Color.FromHtml("c8203a");
    public static readonly Color Alarm = Color.FromHtml("ff7a1e");

    private const string FontFolder = "res://assets/fonts/";
    private const string IconFolder = "res://assets/ui/icons/";

    private static Font? _title, _body, _bold;
    private static Theme? _theme;

    public static Font Title => _title ??= GD.Load<Font>(FontFolder + "Anton-Regular.ttf");
    public static Font Body => _body ??= GD.Load<Font>(FontFolder + "Barlow-Medium.ttf");
    public static Font Bold => _bold ??= GD.Load<Font>(FontFolder + "Barlow-Bold.ttf");

    public enum Look { Normal, Primary, Danger, Quiet }

    // ---------- Flächen ----------

    public static StyleBoxFlat Box(Color fill, int radius = 8, float margin = 12, Color? border = null, int borderWidth = 0)
    {
        var box = new StyleBoxFlat { BgColor = fill, AntiAliasing = true };
        box.SetCornerRadiusAll(radius);
        box.SetContentMarginAll(margin);
        if (border is { } c)
        {
            box.BorderColor = c;
            box.SetBorderWidthAll(borderWidth);
        }
        return box;
    }

    /// <summary>Dunkle Fläche über der Straße, mit farbiger Oberkante als Zuordnung.</summary>
    public static StyleBoxFlat PanelBox(Color? accent = null, float margin = 14)
    {
        var box = Box(new Color(Night, 0.88f), 10, margin);
        box.ShadowColor = new Color(0, 0, 0, 0.35f);
        box.ShadowSize = 6;
        if (accent is { } c)
        {
            box.BorderColor = c;
            box.BorderWidthTop = 4;
        }
        return box;
    }

    public static PanelContainer Panel(StyleBox style, Control content)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", style);
        panel.AddChild(content);
        return panel;
    }

    public static VBoxContainer Column(int gap = 8, params Control[] children) => Fill(new VBoxContainer(), gap, children);
    public static HBoxContainer Row(int gap = 8, params Control[] children) => Fill(new HBoxContainer(), gap, children);

    private static T Fill<T>(T box, int gap, Control[] children) where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", gap);
        foreach (var c in children) box.AddChild(c);
        return box;
    }

    public static Control Spacer() => new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };

    // ---------- Text ----------

    public static Label Text(string text, int size = 16, Color? color = null, Font? font = null, bool wrap = true)
    {
        var label = new Label { Text = text, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off };
        label.AddThemeFontOverride("font", font ?? Body);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Paper);
        return label;
    }

    public static Label Heading(string text, int size = 24, Color? color = null, bool wrap = true) => Text(text, size, color, Title, wrap);

    /// <summary>
    /// Text, der sicher in <paramref name="width"/> × <paramref name="height"/> passt: nimmt die größte Schriftgröße
    /// zwischen <paramref name="max"/> und <paramref name="min"/>. Kartentexte sind je nach Karte 10 bis 120 Zeichen lang.
    /// </summary>
    public static Label Fitted(string text, Font font, float width, float height, int max, int min, Color color)
    {
        int size = max;
        while (size > min && !Fits(text, font, width, height, size)) size--;
        var label = Text(text, size, color, font);
        label.CustomMinimumSize = new Vector2(width, 0);
        label.AddThemeConstantOverride("line_spacing", 0);
        return label;
    }

    private static bool Fits(string text, Font font, float width, float height, int size)
    {
        if (text.Split(' ', '-').Any(w => font.GetStringSize(w, HorizontalAlignment.Left, -1, size).X > width)) return false;
        return font.GetMultilineStringSize(text, HorizontalAlignment.Left, width, size).Y <= height;
    }

    // ---------- Symbole ----------

    public static Texture2D? IconTexture(string name)
    {
        string path = IconFolder + name + ".svg";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>Symbol in fester Größe und Farbe für Theme-Einträge, die Godot weder skaliert noch einfärbt.</summary>
    private static Texture2D? Glyph(string name, int size, Color color)
    {
        if (IconTexture(name)?.GetImage() is not { } image) return null;
        image.ClearMipmaps();
        image.Resize(size * 3, size * 3, Image.Interpolation.Lanczos);
        for (int y = 0; y < image.GetHeight(); y++)
            for (int x = 0; x < image.GetWidth(); x++)
                image.SetPixel(x, y, new Color(color, image.GetPixel(x, y).A));
        image.GenerateMipmaps();
        var texture = ImageTexture.CreateFromImage(image);
        texture.SetSizeOverride(new Vector2I(size, size));
        return texture;
    }

    public static TextureRect Icon(string name, float size, Color? color = null, string tooltip = "") => new()
    {
        Texture = IconTexture(name), Modulate = color ?? Paper, CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, TooltipText = tooltip,
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = tooltip.Length > 0 ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Ignore,
    };

    /// <summary>Merkmale einer Rolle (Tier, Hut …) als Marken mit Symbol und Wort: Danach urteilen die Aufträge.</summary>
    public static HFlowContainer Traits(IEnumerable<string> tags, Color fill, Color ink, int size = 12)
    {
        var flow = new HFlowContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        flow.AddThemeConstantOverride("h_separation", 4);
        flow.AddThemeConstantOverride("v_separation", 3);
        foreach (var tag in tags)
        {
            string word = TranslationServer.Translate("TAG_" + tag.ToUpperInvariant());
            var box = Box(fill, 4, 0);
            box.ContentMarginLeft = 4;
            box.ContentMarginRight = 5;
            var chip = Panel(box, Row(3, Icon("tag_" + tag, size + 1, ink), Text(word, size, ink, Bold, wrap: false)));
            chip.MouseFilter = Control.MouseFilterEnum.Ignore;
            flow.AddChild(chip);
        }
        return flow;
    }

    // ---------- Knöpfe ----------

    /// <summary>Knopf mit Namen in den Metadaten <c>action</c>, damit Spieltests ihn finden.</summary>
    public static Button Button(string action, string text, Action pressed, Look look = Look.Normal, string? icon = null, int size = 17)
    {
        var button = new Button
        {
            Text = text, AutowrapMode = text.Length > 34 ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off, Theme = Theme,
        };
        button.AddThemeFontSizeOverride("font_size", size);
        if (icon is not null) SetIcon(button, icon, size + 5);
        Style(button, look);
        button.SetMeta("action", action);
        button.Pressed += pressed;
        Juice(button);
        return button;
    }

    /// <summary>Quadratischer Knopf nur mit Symbol; was er tut, steht im Tooltip.</summary>
    public static Button IconButton(string action, string icon, string tooltip, Action pressed, Look look = Look.Quiet)
    {
        var button = Button(action, "", pressed, look);
        SetIcon(button, icon, 16);
        button.TooltipText = tooltip;
        button.IconAlignment = HorizontalAlignment.Center;
        button.CustomMinimumSize = new Vector2(28, 28);
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
            if (button.GetThemeStylebox(state) is StyleBoxFlat box)
            {
                var small = (StyleBoxFlat)box.Duplicate();
                small.SetContentMarginAll(5);
                button.AddThemeStyleboxOverride(state, small);
            }
        return button;
    }

    private static void SetIcon(Button button, string icon, int size)
    {
        button.Icon = IconTexture(icon);
        button.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        button.AddThemeConstantOverride("icon_max_width", size);
        button.AddThemeConstantOverride("h_separation", 8);
    }

    private static void Style(Button button, Look look)
    {
        if (look == Look.Normal) return;
        var (fill, ink) = look switch
        {
            Look.Primary => (Pink, Night),
            Look.Danger => (Red, Paper),
            _ => (new Color(Paper, 0.08f), Paper),
        };
        button.AddThemeStyleboxOverride("normal", Key(fill, look != Look.Quiet));
        button.AddThemeStyleboxOverride("hover", Key(look == Look.Quiet ? new Color(Paper, 0.2f) : fill.Lightened(0.18f), look != Look.Quiet));
        button.AddThemeStyleboxOverride("pressed", Key(fill.Darkened(0.2f), false));
        if (look == Look.Primary) button.AddThemeFontOverride("font", Title);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" })
            button.AddThemeColorOverride(state, ink);
    }

    /// <summary>Tastenfläche mit dunkler Unterkante, damit Knöpfe griffig wirken.</summary>
    private static StyleBoxFlat Key(Color fill, bool raised)
    {
        var box = Box(fill, 7, 0);
        box.ContentMarginLeft = box.ContentMarginRight = 14;
        box.ContentMarginTop = raised ? 6 : 8;
        box.ContentMarginBottom = raised ? 9 : 7;
        box.BorderColor = fill.Darkened(0.4f);
        box.BorderWidthBottom = raised ? 4 : 0;
        return box;
    }

    /// <summary>Kleine Rückmeldung beim Überfahren und Drücken.</summary>
    public static void Juice(BaseButton button, float scale = 1.03f)
    {
        void To(float target, float seconds)
        {
            if (!button.IsInsideTree() || button.Disabled) return;
            button.PivotOffset = button.Size / 2;
            button.CreateTween().TweenProperty(button, "scale", Vector2.One * target, seconds).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
        button.MouseEntered += () => To(scale, 0.12f);
        button.MouseExited += () => To(1f, 0.12f);
        button.ButtonDown += () => To(0.97f, 0.05f);
        button.ButtonUp += () => To(1f, 0.12f);
    }

    // ---------- Theme ----------

    /// <summary>Theme für alle Standard-Elemente. Jede Ansicht setzt es an ihrer obersten Fläche.</summary>
    public static Theme Theme => _theme ??= BuildTheme();

    private static Theme BuildTheme()
    {
        var t = new Theme { DefaultFont = Body, DefaultFontSize = 16 };
        var focus = Box(Colors.Transparent, 8, 0, Paper, 2);
        focus.DrawCenter = false;
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            t.SetStylebox("normal", type, Key(Steel, true));
            t.SetStylebox("hover", type, Key(Steel.Lightened(0.15f), true));
            t.SetStylebox("pressed", type, Key(Steel.Darkened(0.2f), false));
            t.SetStylebox("disabled", type, Key(new Color(Slate, 0.7f), false));
            t.SetStylebox("focus", type, focus);
            t.SetFont("font", type, Bold);
            t.SetColor("font_color", type, Paper);
            t.SetColor("font_hover_color", type, Colors.White);
            t.SetColor("font_pressed_color", type, Paper);
            t.SetColor("font_focus_color", type, Paper);
            t.SetColor("font_disabled_color", type, new Color(Muted, 0.6f));
            t.SetColor("icon_disabled_color", type, new Color(Muted, 0.5f));
        }
        var field = Box(Ink, 6, 9, Steel, 2);
        t.SetStylebox("normal", "LineEdit", field);
        t.SetStylebox("focus", "LineEdit", Box(Ink, 6, 9, Pink, 2));
        t.SetColor("font_placeholder_color", "LineEdit", Muted);
        t.SetColor("font_color", "LineEdit", Paper);
        foreach (var type in new[] { "CheckBox", "CheckButton" })
        {
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
                t.SetStylebox(state, type, Box(state.StartsWith("hover") ? new Color(Paper, 0.1f) : Colors.Transparent, 6, 6));
            t.SetStylebox("focus", type, focus);
            t.SetColor("font_color", type, Paper);
            string icon = type == "CheckBox" ? "box" : "switch";
            foreach (var suffix in new[] { "", "_disabled" })
            {
                t.SetIcon("checked" + suffix, type, Glyph(icon + "_on", type == "CheckBox" ? 18 : 30, Pink));
                t.SetIcon("unchecked" + suffix, type, Glyph(icon + "_off", type == "CheckBox" ? 18 : 30, Muted));
            }
            t.SetColor("font_pressed_color", type, Paper);
            t.SetColor("font_hover_color", type, Colors.White);
        }
        t.SetStylebox("panel", "PanelContainer", PanelBox());
        t.SetStylebox("panel", "PopupMenu", Box(Ink, 8, 8, Steel, 2));
        t.SetStylebox("hover", "PopupMenu", Box(Pink, 5, 4));
        t.SetColor("font_hover_color", "PopupMenu", Night);
        t.SetStylebox("panel", "TooltipPanel", Box(Paper, 6, 8));
        t.SetColor("font_color", "TooltipLabel", Night);
        t.SetFontSize("font_size", "TooltipLabel", 14);
        t.SetStylebox("scroll", "VScrollBar", Box(new Color(Paper, 0.06f), 4, 4));
        t.SetStylebox("grabber", "VScrollBar", Box(Steel, 4, 4));
        t.SetStylebox("grabber_highlight", "VScrollBar", Box(Pink, 4, 4));
        t.SetStylebox("grabber_pressed", "VScrollBar", Box(Pink, 4, 4));
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Steel, Thickness = 2 });
        return t;
    }

    public static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
