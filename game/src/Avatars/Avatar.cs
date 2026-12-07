using System.Collections.Generic;
using Godot;
using KommstHierNichtRein.World;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Figur auf der Clubstraße (Umsetzungsplan 1.6): Gast-Grundkörper und Türsteher aus Blockbench
/// (<c>gast_grundkoerper.glb</c>, <c>tuersteher.glb</c>), Fußpunkt im Ursprung, Blick nach +Z (zur Straße).
/// Die Modelle haben die Sockets <c>head</c>, <c>jaw_pivot</c>, <c>hat_socket</c>, <c>glasses_socket</c> und
/// <c>hand_socket</c> (Konzept 13). Fehlt eine Datei, bleibt die Greybox-Säule mit Platzhalter-Mund stehen.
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
    private Node3D? _bouncerBody;
    private Node3D? _placeholder;
    private Node3D? _mouth;
    private Node3D? _hat;
    private Node3D? _glasses;
    private string? _hatId;
    private string? _glassesId;
    private bool _bouncer;

    public Avatar(Color color) => _color = color;

    public Avatar() : this(Colors.White) { }

    /// <summary><c>true</c>, wenn die Blockbench-Figur geladen ist (sonst Greybox).</summary>
    public bool HasModel => _guest is not null;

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
                }
            }
            _guest.Visible = !value || _bouncerBody is null;
            if (_bouncerBody is not null) _bouncerBody.Visible = value;
        }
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
    }

    /// <summary>
    /// Setzt Hut und Brille aus den <c>props</c> einer Rollenkarte (Konzept 4.2); <c>null</c> nimmt beides ab.
    /// Körper und Accessoires kommen später.
    /// </summary>
    public void SetProps(IReadOnlyDictionary<string, string>? props)
    {
        SetHat(props?.GetValueOrDefault("hat"));
        SetGlasses(props?.GetValueOrDefault("glasses"));
    }

    /// <summary>Setzt den Hut <c>hat_&lt;id&gt;.glb</c> auf den Hut-Socket; <c>null</c> oder eine fehlende Datei: kein Hut.</summary>
    public void SetHat(string? id) => _hat = Attach(_hat, ref _hatId, id, "hat_", "hat_socket");

    /// <summary>Setzt die Brille <c>glasses_&lt;id&gt;.glb</c> auf den Brillen-Socket; <c>null</c> oder eine fehlende Datei: keine Brille.</summary>
    public void SetGlasses(string? id) => _glasses = Attach(_glasses, ref _glassesId, id, "glasses_", "glasses_socket");

    /// <summary>ID des aktuellen Huts bzw. der Brille (<c>null</c>, wenn keiner sitzt).</summary>
    public string? HatId => _hat is null ? null : _hatId;
    public string? GlassesId => _glasses is null ? null : _glassesId;

    private Node3D? Attach(Node3D? current, ref string? currentId, string? id, string prefix, string socketName)
    {
        if (id == currentId && (current is not null || id is null)) return current;
        current?.QueueFree();
        currentId = id;
        if (id is null || _guest?.FindChild(socketName, true, false) is not Node3D socket) return null;
        var prop = Ps1Model.Load(prefix + id);
        if (prop is not null) socket.AddChild(prop);
        return prop;
    }

    /// <summary>Lip-Sync (1.4): 0 bis 1 öffnet den Kiefer (bzw. den Platzhalter-Mund).</summary>
    public void SetVoiceLevel(float level)
    {
        var body = _bouncer && _bouncerBody is not null ? _bouncerBody : _guest;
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
