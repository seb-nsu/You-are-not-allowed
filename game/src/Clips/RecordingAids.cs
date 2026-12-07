using System.Linq;
using Godot;
using KommstHierNichtRein.Cards;
using KommstHierNichtRein.Core.Round;
using KommstHierNichtRein.Match;
using KommstHierNichtRein.World;

namespace KommstHierNichtRein.Clips;

/// <summary>
/// Aufnahme-Hilfen für den Clip-Test (Umsetzungsplan 2.2), bis es einen echten Clip-Export gibt (E-08):
/// <list type="bullet">
/// <item>Karten-Overlay: Rolle und Ausrede des Gastes, der gerade vorspricht, groß oben im Bild (F9 schaltet um);</item>
/// <item>Kamerafahrt: beim Plädoyer etwas näher an die Tür, beim Urteil und Stempel nah auf Türsteher und Gast;</item>
/// <item>F10 blendet die Oberfläche aus (eigene Karten und Geheimziel gehören nicht in den Clip);</item>
/// <item>Hochformat (<c>--hochformat</c>): Fenster 9:16, die Kamera hält die Breite, damit Tür und Schlange drin bleiben.</item>
/// </list>
/// Aufgenommen wird mit OBS oder der Steam-Aufnahme. Start mit <c>--aufnahme</c>, zusammen mit <c>--hochformat</c> für Shorts.
/// </summary>
public partial class RecordingAids : Node
{
    public const double MoveSeconds = 0.8;
    private readonly ClubStreet _street;
    private readonly LocalMatch _match;
    private readonly bool _portrait;
    private CardTexts _texts = null!;
    private CanvasLayer _overlay = null!;
    private Label _role = null!;
    private Label _excuse = null!;
    private PanelContainer _card = null!;
    private Transform3D _base;
    private string _shot = "";
    private Tween? _move;

    public RecordingAids(ClubStreet street, LocalMatch match, bool portrait)
    {
        _street = street;
        _match = match;
        _portrait = portrait;
    }

    public RecordingAids() : this(null!, null!, false) { }

    /// <summary>Aktuelle Einstellung der Kamera („weit“, „plädoyer“, „urteil“), für Tests.</summary>
    public string Shot => _shot;
    public bool OverlayVisible => _overlay.Visible;
    public string OverlayText => _card.Visible ? $"{_role.Text}\n{_excuse.Text}" : "";

    /// <summary>Hochformat einstellen: Fenster 540 × 960 (Aufnahme in 1080 × 1920 mit Skalierung 2), Kamera hält die Breite.</summary>
    public static void ApplyPortrait(Window window, Camera3D camera)
    {
        window.Size = new Vector2I(540, 960);
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Expand;
        camera.KeepAspect = Camera3D.KeepAspectEnum.Width;
        camera.Fov = 78;
    }

    public override void _Ready()
    {
        _texts = new CardTexts(_match.Decks);
        if (_portrait && !DisplayServer.GetName().Equals("headless", System.StringComparison.OrdinalIgnoreCase))
            ApplyPortrait(GetWindow(), _street.Camera);
        else if (_portrait) { _street.Camera.KeepAspect = Camera3D.KeepAspectEnum.Width; _street.Camera.Fov = 78; }
        _base = _street.Camera.Transform;
        BuildOverlay();
        _match.ViewChanged += Sync;
        Sync();
    }

    private void BuildOverlay()
    {
        _overlay = new CanvasLayer { Name = "CardOverlay", Layer = 5 };
        AddChild(_overlay);
        var anchor = new MarginContainer();
        anchor.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        foreach (var side in new[] { "left", "right", "top" }) anchor.AddThemeConstantOverride("margin_" + side, _portrait ? 24 : 60);
        _overlay.AddChild(anchor);
        _card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(_portrait ? 480 : 640, 0) };
        _card.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.04f, 0.12f, 0.88f), BorderColor = new Color(1f, 0.3f, 0.75f),
            BorderWidthBottom = 4, BorderWidthTop = 4, BorderWidthLeft = 4, BorderWidthRight = 4,
            CornerRadiusBottomLeft = 14, CornerRadiusBottomRight = 14, CornerRadiusTopLeft = 14, CornerRadiusTopRight = 14,
            ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 14, ContentMarginBottom = 14,
        });
        anchor.AddChild(_card);
        var box = new VBoxContainer();
        _card.AddChild(box);
        _role = CardLabel(_portrait ? 34 : 30, new Color(1f, 0.85f, 0.2f));
        _excuse = CardLabel(_portrait ? 28 : 24, Colors.White);
        box.AddChild(_role);
        box.AddChild(_excuse);
    }

    private static Label CardLabel(int size, Color color)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F9 }) _overlay.Visible = !_overlay.Visible;
        // F10 blendet die Oberfläche aus, damit eigene Geheimkarten nicht im Clip landen.
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F10 } && Boot.Game.Current?.Hud is { } hud) hud.Visible = !hud.Visible;
    }

    private void Sync()
    {
        if (!_match.Started) return;
        var r = _match.View.Round;
        var guest = r.Phase == RoundPhase.Plea && r.Current >= 0 && r.Current < r.Queue.Count
            ? r.Guests.FirstOrDefault(g => g.PlayerId == r.Queue[r.Current])
            : null;
        _card.Visible = guest is not null;
        if (guest is not null)
        {
            string name = _match.View.Players.FirstOrDefault(p => p.Id == guest.PlayerId)?.Name ?? "";
            _role.Text = $"{name}: {_texts.Role(guest.RoleId)}";
            _excuse.Text = guest.ExcuseId is null ? "" : $"„{_texts.Excuse(guest.ExcuseId)}“";
        }
        Frame(r.Phase);
    }

    private void Frame(RoundPhase phase)
    {
        string shot = phase switch
        {
            RoundPhase.Plea => "plädoyer",
            RoundPhase.Verdict or RoundPhase.Stamp => "urteil",
            _ => "weit",
        };
        if (shot == _shot) return;
        _shot = shot;
        var target = shot switch
        {
            "plädoyer" => Looking(_base.Origin.Lerp(_street.Spotlight.Position + new Vector3(0, 1.6f, 0), 0.35f),
                _street.Spotlight.Position + new Vector3(0.3f, 1.3f, 0)),
            "urteil" => Looking((_street.Spotlight.Position + _street.BouncerSpot.Position) / 2 + new Vector3(1.2f, 2.0f, 3.2f),
                (_street.Spotlight.Position + _street.BouncerSpot.Position) / 2 + new Vector3(0, 1.7f, 0)),
            _ => _base,
        };
        _move?.Kill();
        _move = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _move.TweenProperty(_street.Camera, "transform", target, MoveSeconds);
    }

    private static Transform3D Looking(Vector3 from, Vector3 at) => Transform3D.Identity.Translated(from).LookingAt(at, Vector3.Up);
}
