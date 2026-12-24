using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.World;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Figur auf der Clubstraße (Umsetzungsplan 1.6): Gast-Grundkörper und Türsteher aus Blockbench
/// (<c>gast_grundkoerper.glb</c>, <c>tuersteher.glb</c>), Fußpunkt im Ursprung, Blick nach +Z (zur Straße).
/// Die Modelle haben die Sockets <c>head</c>, <c>jaw_pivot</c>, <c>hat_socket</c>, <c>glasses_socket</c> und
/// <c>hand_socket</c> (Konzept 13). Fehlt eine Datei, bleibt die Greybox-Säule mit Platzhalter-Mund stehen.
/// Rollen mit eigenem Körper (<c>body</c> in den props, z. B. Pinguin) laden <c>body_&lt;id&gt;.glb</c> statt des Gasts;
/// Hut, Brille und Accessoire hängen dann an dessen Sockets.
/// Menschliche Rollen bekommen dazu Hautton, Frisur, Bart und Kleidung aus dem <see cref="FigureCatalog"/>, und alle
/// Figuren bewegen sich über <see cref="Puppet"/>: atmen, gehen, reden, jubeln.
/// Der Türsteher ist im Modell schon doppelt so groß; weil die Straße die ganze Figur für ihn mit 2 skaliert
/// (Label, Megafon), hängt sein Modell hier mit Maßstab 0,5.
/// </summary>
public partial class Avatar : Node3D
{
    /// <summary>Hüte der Platzhalter-Gäste vor der Partie (Prop-IDs wie in den Rollenkarten).</summary>
    public static readonly string[] Hats = { "top_hat", "cap", "party" };
    private const float JawOpenDegrees = 28f;

    private readonly Color _color;
    private Node3D? _guest;
    private Node3D? _body;
    private string? _bodyId;
    private Node3D? _bouncerBody;
    private Node3D? _placeholder;
    private Node3D? _mouth;
    private Node3D? _hat;
    private Node3D? _glasses;
    private string? _hatId;
    private string? _glassesId;
    private Node3D? _accessory;
    private string? _accessoryId;
    private bool _bouncer;
    private Node3D? _hair;
    private Node3D? _beard;
    private Node3D? _outfit;
    private FigureCatalog.Figure? _figure;
    private Puppet? _puppet;
    private Puppet? _bouncerPuppet;
    private Vector3 _lastPosition;
    private float _voice;
    private Mood _mood;

    /// <summary>Hüte, unter denen die Frisur ganz zu sehen bleibt.</summary>
    private static readonly HashSet<string> OpenHats = new()
    {
        "headphones", "halo", "sweatband", "tiara", "crown", "flower_crown", "devil_horns", "cat_ears", "bunny_ears",
    };

    private static readonly string[] SkinParts = { "hand_r", "hand_l", "hals", "kopf", "nase", "kiefer" };
    private static readonly string[] TrouserParts = { "bein_r", "bein_l", "huefte" };

    /// <summary>Aus für Porträts: Die Figur hält still in ihrer Grundhaltung.</summary>
    public bool Animated { get; set; } = true;

    /// <summary>Stimmung nach dem Urteil: jubeln, wer reinkommt, hängende Schultern beim Rest.</summary>
    public Mood Mood
    {
        get => _mood;
        set
        {
            _mood = value;
            if (_puppet is not null) _puppet.Mood = value;
        }
    }

    public Avatar(Color color) => _color = color;

    public Avatar() : this(Colors.White) { }

    /// <summary><c>true</c>, wenn die Blockbench-Figur geladen ist (sonst Greybox).</summary>
    public bool HasModel => _guest is not null;

    /// <summary>ID des eigenen Körpers (<c>null</c>: Gast-Grundkörper).</summary>
    public string? BodyId => _body is null ? null : _bodyId;

    /// <summary>Das Modell, an dem die Props hängen: eigener Körper oder Gast-Grundkörper.</summary>
    private Node3D? Wearer => _body ?? _guest;

    /// <summary>Zeigt den Türsteher-Körper statt des Gasts (Hut nur bei Gästen).</summary>
    public bool Bouncer
    {
        get => _bouncer;
        set
        {
            _bouncer = value;
            if (_guest is null) return;
            if (value && _bouncerBody is null)
            {
                _bouncerBody = Ps1Model.Load("tuersteher");
                if (_bouncerBody is not null)
                {
                    _bouncerBody.Scale = Vector3.One * 0.5f;
                    AddChild(_bouncerBody);
                    _bouncerPuppet = new Puppet(_bouncerBody, null, 0.7f);
                }
            }
            UpdateVisibility();
        }
    }

    private void UpdateVisibility()
    {
        bool bouncerShown = _bouncer && _bouncerBody is not null;
        if (_guest is not null) _guest.Visible = !bouncerShown && _body is null;
        if (_body is not null) _body.Visible = !bouncerShown;
        if (_bouncerBody is not null) _bouncerBody.Visible = bouncerShown;
    }

    public override void _Ready()
    {
        _guest = Ps1Model.Load("gast_grundkoerper");
        if (_guest is not null)
        {
            Ps1Model.Tint(_guest, "kleidung", _color);
            AddChild(_guest);
        }
        else Placeholder();
        Bouncer = _bouncer;
        _lastPosition = Position;
        RebuildPuppet();
    }

    public override void _Process(double delta)
    {
        if (!Animated || delta <= 0) return;
        var way = Position - _lastPosition;
        _lastPosition = Position;
        if (!Visible) return;
        (_bouncer && _bouncerPuppet is not null ? _bouncerPuppet : _puppet)?.Advance(delta, way, _voice);
    }

    /// <summary>
    /// Zieht der Figur eine Rolle an: Props von der Karte, dazu Hautton, Frisur, Bart und Kleidung aus dem
    /// <see cref="FigureCatalog"/>. Ohne Rolle steht ein Alltagsgast da, für denselben <paramref name="seed"/> immer derselbe.
    /// </summary>
    public void SetRole(Core.Cards.RoleCard? role, int seed = 0)
    {
        SetProps(role?.Props);
        SetFigure(role is null ? FigureCatalog.Casual(seed) : FigureCatalog.Of(role.Id));
    }

    /// <summary>Setzt das Aussehen des Gast-Grundkörpers; Tiere und Essen behalten ihr eigenes.</summary>
    public void SetFigure(FigureCatalog.Figure? figure)
    {
        if (_guest is null) return;
        if (figure != _figure)
        {
            ResetPose();
            Discard(_hair);
            Discard(_beard);
            Discard(_outfit);
            _hair = _beard = _outfit = null;
            _figure = figure;
            if (figure is not null)
            {
                foreach (var part in SkinParts) Ps1Model.Paint(_guest, part, figure.Skin);
                foreach (var part in TrouserParts) Ps1Model.Paint(_guest, part, figure.Trousers ?? Color.FromHtml("2e2c3a"));
                _hair = Wear("hair", figure.Hair, "hat_socket");
                _beard = Wear("beard", figure.Beard, "glasses_socket");
                _outfit = Wear("outfit", figure.Outfit, PropCatalog.BodySlot);
            }
        }
        UpdateHair();
        RebuildPuppet();
    }

    private Node3D? Wear(string kind, string? id, string slot)
    {
        if (id is null || _figure is null || _guest is null) return null;
        var model = Ps1Model.Load(PropCatalog.ModelName(kind, id));
        if (model is null) return null;
        Ps1Model.Tint(model, "kleidung", _color);
        Ps1Model.Tint(model, "haut", _figure.Skin);
        Ps1Model.Tint(model, "haar", _figure.HairColor);
        Ps1Model.Tint(model, "oben_haar", _figure.HairColor);
        // Bänder und Haargummis in der Frisur behalten ihre eigene Farbe.
        foreach (var part in new[] { "haar_gummi", "haar_schleife", "oben_haar_band" }) Ps1Model.Tint(model, part, _color);
        (slot == PropCatalog.BodySlot ? _guest : _guest.FindChild(slot, true, false))?.AddChild(model);
        return model;
    }

    /// <summary>Unter einem geschlossenen Hut verschwindet der obere Teil der Frisur, Seiten und Nacken bleiben.</summary>
    private void UpdateHair()
    {
        if (_hair is null) return;
        bool covered = _hat is not null && _hatId is not null && !OpenHats.Contains(_hatId);
        foreach (var part in _hair.FindChildren("oben_*", nameof(MeshInstance3D), true, false))
            ((MeshInstance3D)part).Visible = !covered;
    }

    /// <summary>Bringt die Gelenke in Ruhe, bevor sich Teile ändern; sonst merkt sich die neue Puppe eine schiefe Haltung.</summary>
    private void ResetPose()
    {
        _puppet?.Rest();
        _puppet = null;
    }

    private void RebuildPuppet()
    {
        ResetPose();
        if (Wearer is not { } wearer) return;
        string? held = _accessory is not null && _accessoryId is not null && PropCatalog.SlotOf("accessory", _accessoryId) != PropCatalog.BodySlot ? _accessoryId : null;
        _puppet = new Puppet(wearer, held, _color.R * 5 + _color.G * 3) { Mood = _mood };
    }

    /// <summary>
    /// Setzt Hut, Brille und Accessoire aus den <c>props</c> einer Rollenkarte (Konzept 4.2); <c>null</c> nimmt alles ab.
    /// Der Körper (<c>body</c>) kommt zuerst, damit die anderen Props an seinen Sockets hängen.
    /// </summary>
    public void SetProps(IReadOnlyDictionary<string, string>? props)
    {
        if (SameProps(props)) return;
        ResetPose();
        SetBody(props?.GetValueOrDefault("body"));
        SetHat(props?.GetValueOrDefault("hat"));
        SetGlasses(props?.GetValueOrDefault("glasses"));
        SetAccessory(props?.GetValueOrDefault("accessory"));
        UpdateHair();
        RebuildPuppet();
    }

    private bool SameProps(IReadOnlyDictionary<string, string>? props) =>
        _puppet is not null && props?.GetValueOrDefault("body") == _bodyId && props?.GetValueOrDefault("hat") == _hatId
        && props?.GetValueOrDefault("glasses") == _glassesId && props?.GetValueOrDefault("accessory") == _accessoryId;

    /// <summary>
    /// Setzt den Körper <c>body_&lt;id&gt;.glb</c> statt des Gast-Grundkörpers (Tier- und Essensrollen):
    /// <c>kleidung_*</c> in der Spielerfarbe, Hut, Brille und Accessoire wandern an seine Sockets, Lip-Sync an
    /// seinen <c>jaw_pivot</c>. <c>null</c> oder eine fehlende Datei: wieder der Gast-Grundkörper.
    /// </summary>
    public void SetBody(string? id)
    {
        if (id == _bodyId && (_body is not null || id is null)) return;
        ResetPose();
        // Props hängen womöglich am alten Körper: erst abnehmen, dann den Körper freigeben, sonst sind sie mit ihm weg.
        string? hat = _hatId, glasses = _glassesId, accessory = _accessoryId;
        DropProps();
        Discard(_body);
        _body = null;
        _bodyId = id;
        if (id is not null && _guest is not null)
        {
            _body = Ps1Model.Load(PropCatalog.ModelName("body", id));
            if (_body is not null)
            {
                Ps1Model.Tint(_body, "kleidung", _color);
                AddChild(_body);
            }
        }
        UpdateVisibility();
        SetHat(hat);
        SetGlasses(glasses);
        SetAccessory(accessory);
        RebuildPuppet();
    }

    /// <summary>Nimmt Hut, Brille und Accessoire ab, bevor der Körper wechselt.</summary>
    private void DropProps()
    {
        Discard(_hat);
        Discard(_glasses);
        Discard(_accessory);
        _hat = _glasses = _accessory = null;
        _hatId = _glassesId = _accessoryId = null;
    }

    /// <summary>Setzt den Hut <c>hat_&lt;id&gt;.glb</c> auf den Hut-Socket; <c>null</c> oder eine fehlende Datei: kein Hut.</summary>
    public void SetHat(string? id)
    {
        _hat = Attach(_hat, ref _hatId, id, "hat");
        UpdateHair();
    }

    /// <summary>Setzt die Brille <c>glasses_&lt;id&gt;.glb</c> auf den Brillen-Socket; <c>null</c> oder eine fehlende Datei: keine Brille.</summary>
    public void SetGlasses(string? id) => _glasses = Attach(_glasses, ref _glassesId, id, "glasses");

    /// <summary>
    /// Setzt das Accessoire <c>accessory_&lt;id&gt;.glb</c>: Handprops an den Hand-Socket, getragene Accessoires
    /// (Slot <c>body</c> in <c>props.json</c>) an die Wurzel des Gast- bzw. Rollen-Körpers; <c>null</c> oder eine fehlende Datei: keins.
    /// </summary>
    public void SetAccessory(string? id) => _accessory = Attach(_accessory, ref _accessoryId, id, "accessory");

    /// <summary>ID des aktuellen Huts, der Brille bzw. des Accessoires (<c>null</c>, wenn keins sitzt).</summary>
    public string? HatId => _hat is null ? null : _hatId;
    public string? GlassesId => _glasses is null ? null : _glassesId;
    public string? AccessoryId => _accessory is null ? null : _accessoryId;

    private Node3D? Attach(Node3D? current, ref string? currentId, string? id, string kind)
    {
        if (id == currentId && (current is not null || id is null)) return current;
        Discard(current);
        currentId = id;
        var wearer = Wearer;
        if (id is null || wearer is null) return null;
        string slot = PropCatalog.SlotOf(kind, id);
        var parent = slot == PropCatalog.BodySlot ? wearer : wearer.FindChild(slot, true, false) as Node3D;
        if (parent is null) return null;
        var prop = Ps1Model.Load(PropCatalog.ModelName(kind, id));
        if (prop is not null) parent.AddChild(prop);
        return prop;
    }

    /// <summary>Gibt einen Knoten sofort frei, damit ein neuer gleichen Namens nicht umbenannt wird.</summary>
    private static void Discard(Node? node)
    {
        if (node is null) return;
        node.GetParent()?.RemoveChild(node);
        node.Free();
    }

    /// <summary>Lip-Sync (1.4): 0 bis 1 öffnet den Kiefer (bzw. den Platzhalter-Mund).</summary>
    public void SetVoiceLevel(float level)
    {
        _voice = level;
        var body = _bouncer && _bouncerBody is not null ? _bouncerBody : Wearer;
        if (body?.FindChild("jaw_pivot", true, false) is Node3D jaw)
            jaw.RotationDegrees = new Vector3(level * JawOpenDegrees, 0, 0);
        else if (_mouth is not null)
            _mouth.Scale = new Vector3(1, 1 + level * 5f, 1);
    }

    private void Placeholder()
    {
        _placeholder = new CsgCylinder3D
        {
            Name = "Placeholder", Radius = 0.3f, Height = 1.7f, Sides = 10,
            Position = new Vector3(0, 0.85f, 0), Material = Greybox.Material(_color),
        };
        AddChild(_placeholder);
        _mouth = new CsgBox3D
        {
            Name = "Mouth", Size = new Vector3(0.2f, 0.04f, 0.05f), Position = new Vector3(0, 1.45f, 0.29f),
            Material = Greybox.Material(new Color(0.08f, 0.05f, 0.05f)),
        };
        AddChild(_mouth);
    }
}
