namespace Lumera.Core;

/// <summary>Une pièce de la cité cachée : son emprise (à partir de la grand-place) et la hauteur de sa voûte.</summary>
public readonly record struct Room(int X0, int Z0, int X1, int Z1, int High);

/// <summary>
/// Ce que la cité cachée (relief 8) a de plus que la première : des quartiers au sud, à la place du grand
/// escalier et de la porte. Les mêmes nombres servent à bâtir, à tracer les rues et à loger les Martelins.
/// </summary>
public static class HiddenPlan
{
    public const int Floor = 52, Cell = 640;
    public const int HalfWidth = 160, NorthEdge = -160, SouthEdge = 200;

    public static readonly Room Street = new(-7, 90, 7, 194, 12);
    public static readonly Room CrossStreet = new(-92, 136, 118, 146, 10);
    public static readonly Room Commons = new(-44, 98, -9, 134, 14);
    public static readonly Room Tavern = new(9, 98, 44, 134, 11);
    public static readonly Room Stores = new(-96, 110, -48, 134, 10);
    public static readonly Room Dorms = new(47, 110, 105, 134, 9);
    public static readonly Room Farm = new(-44, 150, 44, 194, 14);
    public static readonly Room Shops = new(50, 147, 114, 162, 9);
    /// <summary>Trois couloirs : vers la grande salle, la forge et les quartiers, là où la roche pouvait fermer le passage.</summary>
    public static readonly Room North = new(0, -50, 6, -36, 8), West = new(-48, 0, -36, 4, 8), East = new(36, 0, 52, 4, 8);
    public static readonly Room[] Rooms = [Street, CrossStreet, Commons, Tavern, Stores, Dorms, Farm, Shops, North, West, East];

    /// <summary>Les passages percés dans les murs entre deux pièces (cinq de large, quatre de haut).</summary>
    public static readonly (int X0, int Z0, int X1, int Z1)[] Doors =
    [
        (-8, 115, -8, 119), (8, 115, 8, 119), (-74, 135, -70, 135), (70, 135, 74, 135),
        (-23, 135, -19, 135), (19, 135, 23, 135), (1, 147, 5, 149),
    ];

    /// <summary>Les rangées de tables de la salle commune et de la taverne.</summary>
    public static readonly int[] TableRows = [104, 112, 120, 128];

    /// <summary>Les lits des dortoirs : le pied ; la tête est au sud, on se couche depuis z + 2.</summary>
    public static readonly (int X, int Z)[] Beds =
        [.. new[] { 112, 116, 120, 124, 128 }.SelectMany(z => new[] { 48, 51, 54, 57, 60, 63, 66, 69, 75, 78, 81, 84, 87, 90, 93, 96, 99, 102 }.Select(x => (x, z)))];

    /// <summary>Les quatre boutiques de la rue des marchands.</summary>
    public static readonly (int X, DwarfGoods Goods)[] ShopFronts =
        [(58, DwarfGoods.Minerais), (74, DwarfGoods.Outils), (90, DwarfGoods.Lampes), (106, DwarfGoods.Vivres)];

    /// <summary>Les allées de la champignonnière ; les planches de champignons sont entre elles.</summary>
    public static readonly int[] FarmLanes = [156, 168, 180];

    /// <summary>Le tas de minerai de la forge : les wagonniers y vident leur hotte, les porteurs s'y servent.</summary>
    public static readonly (int X, int Z) ForgeStore = (-64, 2);
}
