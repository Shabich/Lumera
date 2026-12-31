namespace Lumera.Core;

/// <summary>
/// Les blocs des Forgefonds, la cité des Martelins (le peuple nain) : pierre de taille, cuivre, fer forgé,
/// étais, lanternes, rails et minerais. Numéros 600 à 649, écrits dans les sauvegardes : ne jamais les renuméroter.
/// </summary>
public static class Dwarves
{
    public const int FirstId = 600, EndId = 650;

    public static bool Is(Block b) => (int)b >= FirstId && (int)b < EndId;

    private static Box Px(int x0, int y0, int z0, int x1, int y1, int z1, int tile = -1) =>
        new(x0 / 16f, y0 / 16f, z0 / 16f, x1 / 16f, y1 / 16f, z1 / 16f, tile);

    private static readonly Box[] PropShape = [Px(5, 0, 5, 11, 16, 11), Px(4, 0, 4, 12, 2, 12), Px(4, 14, 4, 12, 16, 12)];
    private static readonly Box[] BeamNS = [Px(4, 8, 0, 12, 16, 16), Px(3, 11, 2, 13, 14, 4, 1), Px(3, 11, 12, 13, 14, 14, 1)];
    private static readonly Box[] BeamEW = [Px(0, 8, 4, 16, 16, 12), Px(2, 11, 3, 4, 14, 13, 1), Px(12, 11, 3, 14, 14, 13, 1)];

    // Une lanterne de mine : un pied, une cage de fer, la flamme au milieu, un chapeau.
    private static readonly Box[] LampStanding =
    [
        Px(4, 0, 4, 12, 2, 12), Px(5, 2, 5, 11, 9, 11, 1), Px(4, 2, 4, 5, 9, 5), Px(11, 2, 4, 12, 9, 5), Px(4, 2, 11, 5, 9, 12),
        Px(11, 2, 11, 12, 9, 12), Px(4, 9, 4, 12, 11, 12), Px(6, 11, 6, 10, 13, 10),
    ];
    private static readonly Box[] LampHanging =
    [
        Px(7, 12, 7, 9, 16, 9), Px(4, 10, 4, 12, 12, 12), Px(5, 3, 5, 11, 10, 11, 1), Px(4, 3, 4, 5, 10, 5), Px(11, 3, 4, 12, 10, 5),
        Px(4, 3, 11, 5, 10, 12), Px(11, 3, 11, 12, 10, 12), Px(4, 1, 4, 12, 3, 12),
    ];
    private static readonly Box[] ChainShape = [Px(7, 0, 6, 9, 9, 10), Px(6, 7, 7, 10, 16, 9)];
    private static readonly Box[] AnvilNS =
    [
        Px(3, 0, 2, 13, 3, 14), Px(5, 3, 4, 11, 5, 12), Px(6, 5, 5, 10, 9, 11), Px(3, 9, 1, 13, 14, 13), Px(5, 10, 13, 11, 13, 16),
    ];
    private static readonly Box[] AnvilEW = [.. AnvilNS.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
    private static readonly Box[] OrePile =
    [
        Px(1, 0, 2, 9, 5, 10), Px(7, 0, 6, 15, 4, 14), Px(3, 0, 9, 8, 3, 15), Px(5, 4, 5, 11, 9, 11), Px(9, 0, 1, 14, 6, 6),
    ];

    private static Box[] Turn(Box[] boxes, int turns)
    {
        for (var t = 0; t < turns; t++)
            boxes = [.. boxes.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
        return boxes;
    }

    internal static IEnumerable<BlockInfo> Build()
    {
        static BlockInfo Cube(Block id, string name, string role, Tile tile, int light = 0, bool lamp = false) =>
            new(id, name, role, Shape.Cube, true, true, true, tile, tile, tile) { Light = light, Lamp = lamp };
        static BlockInfo Boxes(Block id, string name, string role, Tile tile, Box[] boxes, bool solid = true, Block? item = null, int light = 0, params Tile[] extra) =>
            new(id, name, role, Shape.Boxes, solid, false, true, tile, tile, tile)
            {
                Shapes = boxes, Item = item ?? id, Light = light, Lamp = light > 0, Extra = extra.Length > 0 ? extra : null,
            };

        yield return Cube(Block.PierreForgee, "Pierre de forge", "Les grands blocs sombres que taillent les Martelins.", Tile.PierreForgee);
        yield return Cube(Block.PierreRunique, "Pierre runique", "Ses runes d'or gardent la mémoire d'une famille.", Tile.PierreRunique, 8, true);
        yield return Cube(Block.DallageMartele, "Dallage martelé", "Le sol des grandes salles des Martelins.", Tile.DallageMartele);
        yield return Cube(Block.BriqueSuie, "Brique de suie", "Noircie par des siècles de forge.", Tile.BriqueSuie);
        yield return Cube(Block.CuivreMartele, "Cuivre martelé", "Des plaques frappées une à une.", Tile.CuivreMartele);
        yield return Cube(Block.CuivreOxyde, "Cuivre vert-de-gris", "Le vieux cuivre, verdi par le temps.", Tile.CuivreOxyde);
        yield return Cube(Block.Dorure, "Or battu", "La parure des statues d'ancêtres.", Tile.Dorure);
        yield return Cube(Block.FerForge, "Fer riveté", "Des plaques de fer noir tenues par des rivets.", Tile.FerForge);
        yield return new(Block.GrilleFer, "Grille de fer", "On voit au travers, on ne passe pas.", Shape.Cube, true, false, true,
            Tile.GrilleFer, Tile.GrilleFer, Tile.GrilleFer);
        yield return Cube(Block.Braises, "Lit de braises", "La forge ne dort jamais : des braises toujours vives.", Tile.Braises, 11, true);
        yield return Cube(Block.CristalLampe, "Cristal-lampe", "Un cristal miel serti de cuivre : la grande lampe des Martelins.", Tile.CristalLampe, 14, true);
        yield return Cube(Block.Houille, "Veine de houille", "La pierre qui brûle : le pain des forges.", Tile.Houille);
        yield return Cube(Block.FilonCuivre, "Filon de cuivre", "Des nervures orangées dans la roche.", Tile.FilonCuivre);
        yield return Cube(Block.FilonOr, "Filon d'or", "Le trésor que les Martelins suivent au plus profond.", Tile.FilonOr);
        yield return Cube(Block.Cadran, "Cadran d'horloge", "Une aiguille pour le jour, une pour la nuit.", Tile.Cadran, 7, true);
        yield return Boxes(Block.EtaiMine, "Étai de mine", "Un montant de chêne noir qui retient la voûte.", Tile.BoisEtai, PropShape);
        yield return Boxes(Block.ChapeauEtai, "Chapeau d'étai", "La poutre posée en travers des étais.", Tile.BoisEtai, BeamNS, extra: Tile.FerForge);
        yield return Boxes(Block.ChapeauEtaiEO, "Chapeau d'étai", "La poutre posée en travers des étais.", Tile.BoisEtai, BeamEW,
            item: Block.ChapeauEtai, extra: Tile.FerForge);
        yield return Boxes(Block.LanterneMine, "Lanterne de mine", "Une flamme dans sa cage de cuivre ; posée ou pendue.", Tile.CuivreMartele,
            LampStanding, false, light: 13, extra: Tile.VerreAmbre);
        yield return Boxes(Block.LanterneMineSuspendue, "Lanterne de mine", "Une flamme dans sa cage de cuivre.", Tile.CuivreMartele,
            LampHanging, false, Block.LanterneMine, 13, Tile.VerreAmbre);
        yield return Boxes(Block.ChaineFer, "Chaîne de fer", "Elle porte les lustres, les seaux et les cloches ; on y grimpe.", Tile.FerForge, ChainShape, false)
            with { Climbable = true };
        yield return Boxes(Block.Enclume, "Enclume", "Là où chante le marteau.", Tile.FerForge, AnvilNS);
        yield return Boxes(Block.EnclumeEO, "Enclume", "Là où chante le marteau.", Tile.FerForge, AnvilEW, item: Block.Enclume);
        yield return Boxes(Block.TasMinerai, "Tas de minerai", "La récolte du jour, prête à partir en chariot.", Tile.TasMinerai, OrePile);

        foreach (var info in Rails.Build()) yield return info;
    }

    internal static (double Hardness, ToolKind Tool, int Required) Mining(Block b) => b switch
    {
        _ when Rails.Is(b) => (0.3, ToolKind.Pickaxe, 0),
        Block.EtaiMine or Block.ChapeauEtai or Block.ChapeauEtaiEO => (1.2, ToolKind.Axe, 0),
        Block.LanterneMine or Block.LanterneMineSuspendue or Block.CristalLampe or Block.Cadran => (0.6, ToolKind.None, 0),
        Block.Braises or Block.TasMinerai => (0.8, ToolKind.Shovel, 0),
        Block.FilonOr => (3.5, ToolKind.Pickaxe, 2),
        _ => (2.5, ToolKind.Pickaxe, 1),
    };

    internal static IEnumerable<Recipe> Recipes()
    {
        static Recipe R(Block result, int count, Station station, params (Block, int)[] needs) =>
            new((int)result, count, [.. needs.Select(n => ((int)n.Item1, n.Item2))], station);
        const Station Bench = Station.Workbench;
        yield return R(Block.PierreForgee, 4, Bench, (Block.Ardoise, 4));
        yield return R(Block.PierreRunique, 4, Bench, (Block.PierreForgee, 4), (Block.FilonOr, 1));
        yield return R(Block.DallageMartele, 4, Bench, (Block.Pierre, 4));
        yield return R(Block.BriqueSuie, 4, Station.Furnace, (Block.Pierre, 4), (Block.Houille, 1));
        yield return R(Block.CuivreMartele, 4, Station.Furnace, (Block.FilonCuivre, 2));
        yield return R(Block.CuivreOxyde, 4, Bench, (Block.CuivreMartele, 4));
        yield return R(Block.Dorure, 2, Station.Furnace, (Block.FilonOr, 1));
        yield return R(Block.FerForge, 4, Station.Furnace, (Block.Ardoise, 4), (Block.Houille, 1));
        yield return R(Block.GrilleFer, 6, Bench, (Block.FerForge, 2));
        yield return R(Block.Braises, 2, Bench, (Block.Houille, 2), (Block.AmbreBraise, 1));
        yield return R(Block.CristalLampe, 2, Bench, (Block.FilonCuivre, 1), (Block.AmbreBraise, 1));
        yield return R(Block.Cadran, 1, Bench, (Block.CuivreMartele, 4), (Block.FilonOr, 1));
        yield return R(Block.EtaiMine, 4, Bench, (Block.Planches, 4));
        yield return R(Block.ChapeauEtai, 4, Bench, (Block.Planches, 4), (Block.Pierre, 1));
        yield return R(Block.LanterneMine, 4, Bench, (Block.FilonCuivre, 1), (Block.Houille, 1));
        yield return R(Block.ChaineFer, 6, Bench, (Block.FerForge, 1));
        yield return R(Block.Enclume, 1, Bench, (Block.FerForge, 5));
        yield return R(Block.TasMinerai, 2, Bench, (Block.Houille, 1), (Block.FilonCuivre, 1));
        yield return R(Block.Rail, 16, Bench, (Block.FerForge, 1), (Block.Planches, 1));
        yield return new(Items.Chariot, 1, [((int)Block.FerForge, 3), ((int)Block.Planches, 4)], Station.Workbench);
        yield return R(Block.Butoir, 1, Bench, (Block.Planches, 2), (Block.FerForge, 1));
    }
}

public static class DwarvesPlacing
{
    /// <summary>
    /// La forme que prend un bloc des Martelins qu'on pose ici : le rail se raccorde, le butoir ferme la voie,
    /// la lanterne se pend sous un plafond, la poutre et l'enclume se tournent.
    /// </summary>
    public static Block Oriented(Block item, double yaw, bool underCeiling, Func<BlockPos, Block?> at, BlockPos p)
    {
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        var look = Math.Abs(fx) > Math.Abs(fz) ? fx > 0 ? 1 : 3 : fz > 0 ? 2 : 0;
        switch (item)
        {
            case Block.Rail:
                return Rails.Placed(at, p, yaw);
            case Block.Butoir:
                // Du côté d'où vient la voie ; sans voie voisine, du côté de celui qui pose.
                for (var way = 0; way < 4; way++)
                {
                    var (dx, dz) = Rails.Step(way);
                    if (at(p.Offset(dx, 0, dz)) is { } b && Rails.IsTrack(b) && Rails.Ends(b).Any(e => e.Way == Rails.Back(way) && e.Rise == 0))
                        return Rails.Stop(way);
                }
                return Rails.Stop(Rails.Back(look));
            case Block.LanterneMine:
                return underCeiling ? Block.LanterneMineSuspendue : item;
            case Block.ChapeauEtai:
                return (look & 1) == 0 ? Block.ChapeauEtaiEO : item;
            case Block.Enclume:
                return (look & 1) == 1 ? Block.EnclumeEO : item;
            default:
                return item;
        }
    }
}
