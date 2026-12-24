using Godot;

namespace KommstHierNichtRein.World;

/// <summary>Spielerfarben aus der Palette (Art-Bible 5): Kleidung der Figur und Farbmarke in der Oberfläche.</summary>
public static class PlayerColors
{
    private static readonly string[] All = { "c8203a", "e0b030", "1f8a5a", "2f6fd0", "7a4ab0", "f0a0b8", "6ab04a", "9a7a52" };

    public static Color Of(int index) => Color.FromHtml(All[index % All.Length]);
}
