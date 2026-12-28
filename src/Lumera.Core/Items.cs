namespace Lumera.Core;

public enum ToolKind { None, Pickaxe, Axe }

/// <summary>Un objet. Les blocs gardent leur numéro ; les autres objets commencent à 1000.</summary>
public sealed record ItemInfo(
    int Id, string Name, string Role, Tile Icon, int MaxStack = 64, ToolKind Tool = ToolKind.None, int Tier = 0);

public static class Items
{
    public const int Baton = 1000, PiocheBois = 1001, PiochePierre = 1002, PiocheLunargent = 1003,
        HacheBois = 1004, HachePierre = 1005;

    private static readonly Dictionary<int, ItemInfo> All = Build();

    private static Dictionary<int, ItemInfo> Build()
    {
        var items = Blocks.List
            .Where(b => b.Id is not (Block.Air or Block.Eau or Block.CoeurDuMonde))
            .Select(b => new ItemInfo((int)b.Id, b.Name, b.Role, b.Side))
            .ToList();
        items.AddRange(
        [
            new(Baton, "Bâton", "Manche des outils.", Tile.Baton),
            new(PiocheBois, "Pioche de bois clair", "Extrait la pierre.", Tile.PiocheBois, 1, ToolKind.Pickaxe, 1),
            new(PiochePierre, "Pioche de pierre", "Plus rapide ; extrait le lunargent.", Tile.PiochePierre, 1, ToolKind.Pickaxe, 2),
            new(PiocheLunargent, "Pioche de lunargent", "La plus rapide.", Tile.PiocheLunargent, 1, ToolKind.Pickaxe, 3),
            new(HacheBois, "Hache de bois clair", "Coupe le bois plus vite.", Tile.HacheBois, 1, ToolKind.Axe, 1),
            new(HachePierre, "Hache de pierre", "Coupe encore plus vite.", Tile.HachePierre, 1, ToolKind.Axe, 2),
        ]);
        return items.ToDictionary(i => i.Id);
    }

    public static IEnumerable<ItemInfo> List => All.Values;
    public static bool IsKnown(int id) => All.ContainsKey(id);
    public static ItemInfo Get(int id) => All[id];

    /// <summary>Le bloc que cet objet pose, ou null si ce n'est pas un bloc.</summary>
    public static Block? AsBlock(int id) => id < 1000 && All.ContainsKey(id) ? (Block)id : null;

    /// <summary>Dureté (secondes à la main), outil efficace, et niveau de pioche exigé pour récupérer le bloc.</summary>
    private static (double Hardness, ToolKind Tool, int Required) Mining(Block block) => block switch
    {
        Block.Pierre or Block.PierrePlume => (2.5, ToolKind.Pickaxe, 1),
        Block.Ardoise => (3.5, ToolKind.Pickaxe, 1),
        Block.AmbreBraise => (3, ToolKind.Pickaxe, 1),
        Block.Lunargent => (4, ToolKind.Pickaxe, 2),
        Block.Tronc or Block.Planches or Block.Etabli => (1.8, ToolKind.Axe, 0),
        Block.Herbe or Block.Terre or Block.Sable => (0.6, ToolKind.None, 0),
        Block.Feuillage => (0.3, ToolKind.None, 0),
        Block.Lanterne => (0.5, ToolKind.None, 0),
        _ => (0.05, ToolKind.None, 0),
    };

    public static double BreakSeconds(Block block, int heldItem)
    {
        var (hardness, tool, required) = Mining(block);
        var held = All.GetValueOrDefault(heldItem);
        var tier = held is not null && held.Tool == tool && tool != ToolKind.None ? held.Tier : 0;
        // Sans l'outil nécessaire, c'est long et on ne récupère rien.
        return tier < required ? hardness * 3 : hardness / (1 + tier * 1.5);
    }

    /// <summary>Ce que l'on récupère en cassant ce bloc avec cet objet en main, ou null.</summary>
    public static int? Drop(Block block, int heldItem)
    {
        var (_, _, required) = Mining(block);
        var held = All.GetValueOrDefault(heldItem);
        var tier = held is { Tool: ToolKind.Pickaxe } ? held.Tier : 0;
        if (tier < required || !IsKnown((int)block)) return null;
        return (int)block;
    }
}
