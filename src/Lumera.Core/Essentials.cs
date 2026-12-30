namespace Lumera.Core;

/// <summary>
/// Les objets indispensables : torche, échafaudage, tonneau, panneau, cadre, feu de camp, sentier, gâteau,
/// pousses d'arbres, tableaux et blocs teints. Leurs numéros (210 à 467) sont écrits dans les sauvegardes :
/// ne jamais les renuméroter.
/// </summary>
public static class Essentials
{
    public const int FirstId = 210, EndId = 468;
    public const int Colors = 12, Paintings = 6, Bites = 6;
    private const int Painting0 = 240, Plaster0 = 300, Wool0 = 312, Glass0 = 324, Slab0 = 336, Carpet0 = 360, Stair0 = 372;

    public static readonly string[] ColorNames =
        ["blanc de lune", "gris cendre", "noir d'encre", "rouge braise", "orange d'ambre", "jaune de miel",
         "vert mousse", "vert lagon", "bleu d'azur", "bleu de nuit", "violet d'écho", "rose pétale"];

    public static readonly int[] ColorValues =
        [0xEDEBF5, 0x8C8E9C, 0x2A2833, 0xC2413B, 0xE8863A, 0xEFC94C, 0x5E9A48, 0x33B7A8, 0x4A9BE8, 0x2F3F92, 0x8E55C9, 0xE888B4];

    private static readonly string[] PaintingNames =
        ["Aube aux deux lunes", "L'île suspendue", "La baleine du soir", "Le grand arbre", "Lac Miroir", "Le veilleur endormi"];

    public static bool Is(Block b) => (int)b >= FirstId && (int)b < EndId;

    public static bool IsSign(Block? b) => b is >= Block.Panneau and <= Block.PanneauOuest;
    public static bool IsFrame(Block? b) => b is >= Block.Cadre and <= Block.CadreOuest;
    public static bool IsCake(Block? b) => b is >= Block.Gateau and <= (Block)((int)Block.Gateau + Bites - 1);
    public static bool IsSapling(Block? b) => b is >= Block.PousseArbre and <= Block.PousseSombre;
    public static bool IsPainting(Block? b) => b is { } x && (int)x >= Painting0 && (int)x < Painting0 + Paintings * 4;
    public static bool IsCampfire(Block? b) => b is Block.FeuDeCamp or Block.FeuDeCampAllume;
    public static bool IsDyed(Block b) => (int)b >= Plaster0 && (int)b < EndId;

    public static Block Painting(int picture, int turn) => (Block)(Painting0 + picture * 4 + turn);
    public static Block Plaster(int color) => (Block)(Plaster0 + color);
    public static Block Wool(int color) => (Block)(Wool0 + color);
    public static Block StainedGlass(int color) => (Block)(Glass0 + color);
    public static Block PlasterSlab(int color, bool top = false) => (Block)(Slab0 + color * 2 + (top ? 1 : 0));
    public static Block Carpet(int color) => (Block)(Carpet0 + color);
    public static Block PlasterStair(int color, int turn = 0, bool upside = false) => (Block)(Stair0 + color * 8 + turn + (upside ? 4 : 0));

    /// <summary>La direction du regard : 0 nord, 1 est, 2 sud, 3 ouest.</summary>
    private static int Look(double yaw)
    {
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        return Math.Abs(fx) > Math.Abs(fz) ? fx > 0 ? 1 : 3 : fz > 0 ? 2 : 0;
    }

    /// <summary>Le bloc à poser, tourné vers le regard (et monté ou renversé si on vise le haut).</summary>
    public static Block Oriented(Block item, double yaw, bool upper)
    {
        if (!Is(item)) return item;
        var look = Look(yaw);
        var id = (int)item;
        if (item is Block.Panneau or Block.Cadre) return (Block)(id + look);
        if (IsPainting(item)) return (Block)(id + look);
        if (id >= Slab0 && id < Carpet0) return (Block)(id + (upper ? 1 : 0));
        if (id >= Stair0) return (Block)(id + look + (upper ? 4 : 0));
        return item;
    }

    /// <summary>Le tableau suivant, accroché du même côté.</summary>
    public static Block NextPainting(Block b)
    {
        var index = (int)b - Painting0;
        return Painting((index / 4 + 1) % Paintings, index % 4);
    }

    /// <summary>Le gâteau après une part mangée.</summary>
    public static Block Bitten(Block cake) => (int)cake - (int)Block.Gateau >= Bites - 1 ? Block.Air : (Block)((int)cake + 1);

    /// <summary>Les changements propres à ces blocs (en plus de poser et casser).</summary>
    public static bool Changes(Block current, Block wanted) =>
        (current, wanted) is (Block.FeuDeCamp, Block.FeuDeCampAllume) or (Block.FeuDeCampAllume, Block.FeuDeCamp)
        || IsCake(current) && (wanted == Bitten(current))
        || IsPainting(current) && wanted == NextPainting(current);

    /// <summary>Un sol où une pousse d'arbre peut prendre racine.</summary>
    public static bool Fertile(Block b) => b is Block.Herbe or Block.Terre or Block.Mousse or Block.HerbeBrume or Block.Labour or Block.LabourHumide;

    internal static (double Hardness, ToolKind Tool, int Required) Mining(Block b) => b switch
    {
        _ when IsSapling(b) || b is Block.Torche => (0.05, ToolKind.None, 0),
        Block.Sentier => (0.6, ToolKind.Shovel, 0),
        Block.Tonneau or Block.Echafaudage or Block.FeuDeCamp or Block.FeuDeCampAllume => (b == Block.Echafaudage ? 0.2 : 1.2, ToolKind.Axe, 0),
        _ when IsSign(b) || IsFrame(b) || IsPainting(b) => (0.5, ToolKind.Axe, 0),
        _ when (int)b >= Plaster0 && (int)b < Wool0 || (int)b >= Slab0 && (int)b < Carpet0 || (int)b >= Stair0 => (1.5, ToolKind.Pickaxe, 1),
        _ => (0.4, ToolKind.None, 0),
    };

    internal static (int Item, int Count)[] Drops(Block b) => b switch
    {
        Block.Sentier => [((int)Block.Terre, 1)],
        _ when IsCake(b) && b != Block.Gateau => [],
        _ => [((int)Blocks.Get(b).Item, 1)],
    };

    // ----- Les formes -----
    private static Box Px(int x0, int y0, int z0, int x1, int y1, int z1, int tile = -1) =>
        new(x0 / 16f, y0 / 16f, z0 / 16f, x1 / 16f, y1 / 16f, z1 / 16f, tile);

    /// <summary>Tourne d'un quart de tour autour de la verticale (nord → est → sud → ouest).</summary>
    private static Box[] Turn(Box[] boxes, int turns)
    {
        for (var t = 0; t < turns; t++)
            boxes = [.. boxes.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
        return boxes;
    }

    private static readonly Box[] TorchShape = [Px(7, 0, 7, 9, 10, 9), Px(6, 10, 6, 10, 14, 10, 1)];

    private static readonly Box[] ScaffoldShape =
    [
        Px(0, 0, 0, 2, 14, 2), Px(14, 0, 0, 16, 14, 2), Px(0, 0, 14, 2, 14, 16), Px(14, 0, 14, 16, 14, 16),
        Px(0, 14, 0, 16, 16, 3), Px(0, 14, 13, 16, 16, 16), Px(0, 14, 3, 3, 16, 13), Px(13, 14, 3, 16, 16, 13), Px(6, 14, 3, 10, 16, 13),
    ];

    private static readonly Box[] BarrelShape =
        [Px(2, 0, 2, 14, 16, 14), Px(1, 2, 3, 15, 14, 13), Px(3, 2, 1, 13, 14, 15)];

    private static readonly Box[] SignShape = [Px(7, 0, 7, 9, 6, 9), Px(1, 6, 7, 15, 15, 9)];
    // Le panneau regarde celui qui le pose : sa planche est au milieu de la case, dans le sens du regard.
    private static readonly Box[] FrameShape = [Px(2, 2, 0, 14, 14, 1), Px(2, 2, 1, 14, 3, 2), Px(2, 13, 1, 14, 14, 2), Px(2, 3, 1, 3, 13, 2), Px(13, 3, 1, 14, 13, 2)];
    private static readonly Box[] PaintingShape = [Px(0, 0, 0, 16, 16, 1)];

    private static readonly Box[] CampShape =
        [Px(1, 0, 3, 15, 3, 6), Px(1, 0, 10, 15, 3, 13), Px(3, 3, 1, 6, 6, 15), Px(10, 3, 1, 13, 6, 15), Px(4, 0, 4, 12, 1, 12, 1)];

    private static readonly Box[] LitCampShape =
        [.. CampShape, Px(5, 3, 5, 11, 9, 11, 2), Px(6, 9, 6, 10, 12, 10, 2), Px(7, 12, 7, 9, 15, 9, 2)];

    private static readonly Box[] PathShape = [Px(0, 0, 0, 16, 15, 16)];
    private static readonly Box[] CarpetShape = [Px(0, 0, 0, 16, 1, 16)];
    private static readonly Box[] SlabLow = [Px(0, 0, 0, 16, 8, 16)], SlabHigh = [Px(0, 8, 0, 16, 16, 16)];
    private static readonly Box[] StairShape = [Px(0, 0, 0, 16, 8, 16), Px(0, 8, 0, 16, 16, 8)];

    // ----- Le catalogue -----
    internal static IEnumerable<BlockInfo> Build()
    {
        BlockInfo Boxes(Block id, string name, string role, Tile tile, Box[] boxes, bool solid = true, Block? item = null, params Tile[] extra) =>
            new(id, name, role, Shape.Boxes, solid, false, true, tile, tile, tile)
            {
                Shapes = boxes, Item = item ?? id, Extra = extra.Length > 0 ? extra : null,
            };

        yield return Boxes(Block.Torche, "Torche", "Un bâton et une braise : la lumière la moins chère. Elle tient les monstres à distance.",
            Tile.TorcheBois, TorchShape, false, extra: Tile.TorcheFlamme) with { Light = 13, Lamp = true };
        yield return Boxes(Block.Echafaudage, "Échafaudage", "Espace pour monter, C pour descendre. Cassé à la base, tout tombe d'un coup.",
            Tile.EchafaudageBois, ScaffoldShape, false) with { Climbable = true };
        yield return Boxes(Block.Tonneau, "Tonneau de rangement", "Range des objets, comme un coffre. Clic droit pour l'ouvrir.",
            Tile.TonneauCote, BarrelShape) with { Top = Tile.TonneauDessus, Bottom = Tile.TonneauDessus };
        for (var t = 0; t < 4; t++)
            yield return Boxes((Block)((int)Block.Panneau + t), "Panneau", "Clic droit : écrire dessus.",
                Tile.PanneauBois, Turn(SignShape, t), false, Block.Panneau);
        for (var t = 0; t < 4; t++)
            yield return Boxes((Block)((int)Block.Cadre + t), "Cadre", "Accroche-le au mur, puis clic droit avec un objet pour l'exposer.",
                Tile.CadreBois, Turn(FrameShape, t), false, Block.Cadre);
        yield return Boxes(Block.FeuDeCamp, "Feu de camp", "Allume-le au briquet : il éclaire et cuit comme un four.",
            Tile.FeuBois, CampShape, true, extra: [Tile.FeuBraise, Tile.FeuFlamme]);
        yield return Boxes(Block.FeuDeCampAllume, "Feu de camp allumé", "Il cuit comme un four. Ne marche pas dedans ; le briquet l'éteint.",
            Tile.FeuBois, LitCampShape, false, Block.FeuDeCamp, [Tile.FeuBraise, Tile.FeuFlamme]) with { Light = 13, Lamp = true };
        yield return Boxes(Block.Sentier, "Sentier", "De la terre tassée à la pelle : on y marche plus vite.",
            Tile.SentierDessus, PathShape) with { Side = Tile.Terre, Bottom = Tile.Terre };
        for (var bite = 0; bite < Bites; bite++)
            yield return Boxes((Block)((int)Block.Gateau + bite), "Gâteau de lune", "Posé, puis clic droit : une part à la fois, six parts à partager.",
                Tile.GateauCote, [Px(1 + bite * 2, 0, 1, 15, 8, 15)], true, Block.Gateau) with { Top = Tile.GateauDessus };

        (Block Id, string Name, string Role, Tile Tile)[] saplings =
        [
            (Block.PousseArbre, "Pousse d'arbre clair", "Plante-la : elle deviendra un arbre.", Tile.PousseArbre),
            (Block.PousseArgent, "Pousse de bouleau-lune", "Plante-la : un tronc argenté poussera.", Tile.PousseArgent),
            (Block.PousseSombre, "Pousse de sapin", "Plante-la : un grand sapin poussera.", Tile.PousseSombre),
        ];
        foreach (var (id, name, role, tile) in saplings)
            yield return new BlockInfo(id, name, role, Shape.Cross, false, false, true, tile, tile, tile);

        for (var p = 0; p < Paintings; p++)
        for (var t = 0; t < 4; t++)
            yield return Boxes(Painting(p, t), p == 0 ? "Tableau" : PaintingNames[p], "Accroche-le au mur ; clic droit, main vide : changer de toile.",
                Tile.Tableau0 + p, Turn(PaintingShape, t), false, Painting(0, 0));

        for (var c = 0; c < Colors; c++)
        {
            var color = ColorNames[c];
            var tile = Tile.EnduitBlanc + c;
            var wool = Tile.LaineBlanc + c;
            var glass = Tile.VerreTeintBlanc + c;
            yield return new BlockInfo(Plaster(c), $"Enduit {color}", "Un mur lisse et coloré.", Shape.Cube, true, true, true, tile, tile, tile);
            yield return new BlockInfo(Wool(c), $"Laine {color}", "Douce et chaude, pour décorer.", Shape.Cube, true, true, true, wool, wool, wool);
            yield return new BlockInfo(StainedGlass(c), $"Verre {color}", "Un vitrage de couleur.", Shape.Cube, true, false, true, glass, glass, glass);
            yield return Boxes(PlasterSlab(c), $"Dalle d'enduit {color}", "Une demi-hauteur, en bas ou en haut de la case.", tile, SlabLow);
            yield return Boxes(PlasterSlab(c, true), $"Dalle d'enduit {color}", "Une demi-hauteur.", tile, SlabHigh, item: PlasterSlab(c));
            yield return Boxes(Carpet(c), $"Tapis {color}", "Habille un sol.", wool, CarpetShape, false);
            for (var t = 0; t < 8; t++)
            {
                var boxes = Turn(StairShape, t % 4);
                if (t >= 4) boxes = [.. boxes.Select(b => new Box(b.X0, 1 - b.Y1, b.Z0, b.X1, 1 - b.Y0, b.Z1, b.Tile))];
                yield return Boxes(PlasterStair(c, t % 4, t >= 4), $"Escalier d'enduit {color}", "Se tourne selon le regard ; se renverse sous un plafond.",
                    tile, boxes, item: PlasterStair(c));
            }
        }
    }
}
