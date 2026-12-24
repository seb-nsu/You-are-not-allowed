using System.Linq;
using Godot;
using KommstHierNichtRein.Avatars;
using KommstHierNichtRein.Cards;

namespace KommstHierNichtRein.Testing;

/// <summary>
/// Rollenporträts für die gedruckten Karten: <c>--portraits=ordner</c> speichert je Rolle mit Kostüm ein PNG
/// (<c>role.penguin_tux.png</c>), das <c>tools/papierspiel.py</c> einsetzt. Braucht einen echten Renderer, Aufruf in
/// <c>tools/portraits.sh</c>. <c>--portrait-limit=N</c> nimmt für einen Probelauf nur die ersten N.
/// </summary>
public partial class PortraitExport : Node
{
    private static readonly Vector2I Size = new(660, 480);
    private readonly string _folder;
    private readonly int _limit;

    public PortraitExport(string folder, int limit)
    {
        _folder = folder;
        _limit = limit;
    }

    public PortraitExport() : this("user://portraits", 0) { }

    public override async void _Ready()
    {
        DirAccess.MakeDirRecursiveAbsolute(_folder);
        // Fürs Papier ohne das Zittern der Eckpunkte
        RenderingServer.GlobalShaderParameterSet("ps1_jitter", 0f);
        var roles = CardData.Load().Roles.Where(RolePortrait.Has).ToList();
        if (_limit > 0) roles = roles.Take(_limit).ToList();
        int saved = 0;
        foreach (var chunk in roles.Chunk(12))
        {
            var images = await System.Threading.Tasks.Task.WhenAll(chunk.Select(r => RolePortrait.Render(GetTree().Root, r, Size)));
            for (int i = 0; i < chunk.Length; i++)
                if (images[i] is { } image && image.SavePng($"{_folder}/{chunk[i].Id}.png") == Error.Ok) saved++;
        }
        GD.Print(saved == roles.Count ? $"PORTRAITS OK ({saved})" : $"PORTRAITS FEHLER ({saved} von {roles.Count})");
        GetTree().Quit(saved == roles.Count ? 0 : 1);
    }
}
