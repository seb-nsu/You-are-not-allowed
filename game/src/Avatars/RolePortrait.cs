using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using KommstHierNichtRein.Core.Cards;

namespace KommstHierNichtRein.Avatars;

/// <summary>
/// Porträt einer Rolle für ihre Karte: stellt die Figur mit Hut, Brille und Accessoire in eine eigene kleine Bühne und
/// fotografiert sie mit durchsichtigem Hintergrund. Die Karte zeigt so dieselbe Figur, die gleich in der Schlange steht.
/// Das Papierspiel nutzt dieselben Bilder (<c>--portraits=ordner</c>, <see cref="Testing.PortraitExport"/>).
/// </summary>
public static class RolePortrait
{
    private static readonly Dictionary<string, Texture2D> Cache = new();
    private static readonly Dictionary<string, List<Action<Texture2D>>> Waiting = new();
    private static readonly string[] Clothes = { "c8203a", "2f6fd0", "1f8a5a", "7a4ab0", "e0b030", "2c3a5c", "8a1428", "6ab04a" };

    /// <summary>Ohne echten Renderer (headless) gibt es keine Bilder; die Karte zeigt dann ihr Symbol.</summary>
    public static bool Available => DisplayServer.GetName() != "headless";

    /// <summary>Ein Porträt bekommt, wer Props oder ein eigenes Aussehen hat. Ein Alltagsgast würde nichts über die Rolle sagen.</summary>
    public static bool Has(RoleCard role) => role.Props is { Count: > 0 } || FigureCatalog.All.ContainsKey(role.Id);

    /// <summary>Kleidungsfarbe fest nach ID, damit dieselbe Karte immer gleich aussieht.</summary>
    public static Color ClothesOf(string roleId) =>
        Color.FromHtml(Clothes[roleId.Aggregate(7, (h, c) => (h * 31 + c) & 0xffff) % Clothes.Length]);

    /// <summary>Ruft <paramref name="ready"/> mit dem Bild auf, sofort aus dem Speicher oder nach zwei gezeichneten Bildern.</summary>
    public static async void Request(Node host, RoleCard role, Action<Texture2D> ready)
    {
        if (!Available || !Has(role)) return;
        if (Cache.TryGetValue(role.Id, out var cached)) { ready(cached); return; }
        if (Waiting.TryGetValue(role.Id, out var list)) { list.Add(ready); return; }
        Waiting[role.Id] = new List<Action<Texture2D>> { ready };
        var image = await Render(host.GetTree().Root, role, new Vector2I(360, 300));
        var waiting = Waiting[role.Id];
        Waiting.Remove(role.Id);
        if (image is null) return;
        var texture = ImageTexture.CreateFromImage(image);
        Cache[role.Id] = texture;
        foreach (var w in waiting) w(texture);
    }

    /// <summary>Fotografiert die Rolle; <c>null</c>, wenn kein Bild entsteht.</summary>
    public static async Task<Image?> Render(Node root, RoleCard role, Vector2I size)
    {
        var stage = new SubViewport
        {
            Size = size, TransparentBg = true, OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        stage.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Color.FromHtml("e2e0e6"), AmbientLightEnergy = 0.75f,
            },
        });
        stage.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35, 35, 0), LightEnergy = 1.1f });
        stage.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-20, -70, 0), LightEnergy = 0.35f, LightColor = Color.FromHtml("ff5ad2") });
        var avatar = new Avatar(ClothesOf(role.Id)) { RotationDegrees = new Vector3(0, 18, 0), Animated = false };
        stage.AddChild(avatar);
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Perspective, Fov = 24, Current = true };
        stage.AddChild(camera);
        root.CallDeferred(Node.MethodName.AddChild, stage);
        await root.ToSignal(stage, Node.SignalName.Ready);
        avatar.SetRole(role);

        // Brustbild: von der Oberkante (mit Hut) knapp bis unter die Hände.
        var box = Bounds(avatar);
        float top = box.End.Y + 0.06f, bottom = Mathf.Max(box.Position.Y, top - Mathf.Max(1.25f, box.Size.Y * 0.62f));
        float half = Mathf.Max((top - bottom) / 2, Mathf.Min(box.Size.X, 1.5f) / 2 * size.Y / size.X + 0.05f);
        float y = top - half;
        float distance = half / Mathf.Tan(Mathf.DegToRad(camera.Fov / 2)) + box.Size.Z / 2;
        camera.LookAtFromPosition(new Vector3(0, y + 0.25f, distance), new Vector3(0, y, 0));

        for (int i = 0; i < 2; i++) await root.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var image = stage.GetTexture()?.GetImage();
        stage.QueueFree();
        return image is null || image.IsEmpty() ? null : image;
    }

    private static Aabb Bounds(Node3D root)
    {
        Aabb? all = null;
        foreach (var mesh in root.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>())
        {
            if (!mesh.IsVisibleInTree() || mesh.Mesh is null) continue;
            var box = mesh.GlobalTransform * mesh.GetAabb();
            all = all is { } a ? a.Merge(box) : box;
        }
        return all ?? new Aabb(new Vector3(-0.5f, 0, -0.3f), new Vector3(1, 1.8f, 0.6f));
    }
}
