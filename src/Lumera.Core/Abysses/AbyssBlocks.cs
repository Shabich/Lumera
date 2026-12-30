namespace Lumera.Core;

/// <summary>
/// Les blocs, les objets et les recettes des abysses. Numéros de blocs 500 à 529 (écrits dans les
/// sauvegardes : ne jamais les renuméroter), objets 1200 à 1249.
/// </summary>
public static class Abysses
{
    // Cinq tubes de hauteurs différentes, comme un petit orgue.
    private static readonly Box[] Organ =
    [
        new(0.10f, 0, 0.14f, 0.34f, 0.62f, 0.38f), new(0.38f, 0, 0.30f, 0.64f, 0.95f, 0.56f), new(0.68f, 0, 0.16f, 0.88f, 0.44f, 0.36f),
        new(0.18f, 0, 0.60f, 0.40f, 0.40f, 0.82f), new(0.62f, 0, 0.62f, 0.86f, 0.74f, 0.86f),
    ];
    // Une perle ronde, faite de trois boîtes croisées.
    private static readonly Box[] Pearl =
    [
        new(0.12f, 0.12f, 0.24f, 0.88f, 0.76f, 0.76f), new(0.24f, 0.12f, 0.12f, 0.76f, 0.76f, 0.88f), new(0.24f, 0, 0.24f, 0.76f, 0.88f, 0.76f),
    ];

    public const int FirstId = 500, EndId = 530;

    public static bool Is(Block b) => (int)b >= FirstId && (int)b < EndId;

    public const int Perle = 1200, Encre = 1201, Epine = 1202, Coeur = 1203, Conque = 1204, GrandeConque = 1205,
        Doublon = 1206, Salade = 1207;

    private static readonly Box[] TubeBoxes =
    [
        new(0.12f, 0, 0.16f, 0.34f, 0.62f, 0.38f), new(0.40f, 0, 0.36f, 0.66f, 0.94f, 0.62f),
        new(0.68f, 0, 0.14f, 0.86f, 0.44f, 0.32f), new(0.18f, 0, 0.62f, 0.38f, 0.40f, 0.82f), new(0.66f, 0, 0.66f, 0.88f, 0.70f, 0.88f),
    ];

    private static readonly Box[] PearlBoxes =
        [new(0.24f, 0.08f, 0.24f, 0.76f, 0.60f, 0.76f), new(0.32f, 0, 0.32f, 0.68f, 0.68f, 0.68f), new(0.18f, 0.16f, 0.32f, 0.82f, 0.52f, 0.68f), new(0.32f, 0.16f, 0.18f, 0.68f, 0.52f, 0.82f)];

    internal static IEnumerable<BlockInfo> Build()
    {
        static BlockInfo Plant(Block id, string name, string role, Tile tile) =>
            new(id, name, role, Shape.Cross, false, false, true, tile, tile, tile);
        static BlockInfo Cube(Block id, string name, string role, Tile tile, int light = 0, bool lamp = false) =>
            new(id, name, role, Shape.Cube, true, true, true, tile, tile, tile) { Light = light, Lamp = lamp };

        yield return Plant(Block.EventailAbyssal, "Éventail des abysses", "Dentelle vivante des grands fonds.", Tile.EventailAbyssal);
        yield return Plant(Block.AnemoneMarine, "Anémone de mer", "Ses bras de lumière dansent avec le courant.", Tile.AnemoneMarine);
        yield return Plant(Block.PlumeDeMer, "Plume de mer", "Une plume qui luit, plantée dans le sable.", Tile.PlumeDeMer);
        yield return Plant(Block.VersTubes, "Vers-tubes", "En bouquets rouges au pied des cheminées.", Tile.VersTubes);
        yield return Plant(Block.FrondeVarech, "Fronde de varech géant", "Les longues feuilles des cathédrales sous-marines.", Tile.FrondeVarech);
        yield return new(Block.TigeVarech, "Tige de varech géant", "Le pilier des cathédrales de varech.", Shape.Cube, true, true, true,
            Tile.TigeVarechBout, Tile.TigeVarech, Tile.TigeVarechBout);
        yield return Cube(Block.BulbeVarech, "Bulbe-lanterne", "La vessie lumineuse du varech géant.", Tile.BulbeVarech, 9);
        yield return Cube(Block.CorailCerveau, "Corail-cerveau", "De lents méandres de pierre vivante.", Tile.CorailCerveau);
        yield return Cube(Block.CorailLueur, "Corail-lueur", "Un corail qui éclaire les forêts des fonds.", Tile.CorailLueur, 8);
        yield return new BlockInfo(Block.CorailTube, "Corail en orgue", "Des tubes dressés comme un petit orgue.", Shape.Boxes, false, false, true,
            Tile.CorailTube, Tile.CorailTube, Tile.CorailTube) { Shapes = Organ };
        yield return Cube(Block.Nacre, "Nacre", "La chair pâle des coquilles géantes.", Tile.Nacre);
        yield return Cube(Block.NacreRose, "Nacre rose", "Le creux des coquilles géantes.", Tile.NacreRose);
        yield return new BlockInfo(Block.PerleGeante, "Perle géante", "Née au creux d'un bénitier géant : on la récolte, elle éclaire.", Shape.Boxes,
            false, false, true, Tile.PerleGeante, Tile.PerleGeante, Tile.PerleGeante) { Light = 10, Shapes = Pearl };
        yield return Cube(Block.PaveNacre, "Pavé de nacre", "Le sol des galeries des fonds.", Tile.PaveNacre);
        yield return Cube(Block.BriqueAbysse, "Brique des abysses", "La maçonnerie sombre des bâtisseurs des fonds.", Tile.BriqueAbysse);
        yield return new(Block.VerreDesFonds, "Verre des fonds", "Un verre épais et clair, fait pour les galeries sous la mer.", Shape.Cube,
            true, false, true, Tile.VerreDesFonds, Tile.VerreDesFonds, Tile.VerreDesFonds);
        yield return new(Block.VoileDAir, "Voile d'air", "Une membrane de bulle : on la traverse, l'eau non. La porte des galeries des fonds.",
            Shape.Cube, false, false, true, Tile.VoileDAir, Tile.VoileDAir, Tile.VoileDAir);
        yield return Cube(Block.LampeNacre, "Lampe de nacre", "Une perle dans la nacre : la lampe des fonds.", Tile.LampeNacre, 14, true);
        yield return new(Block.CheminéeThermale, "Bouche de cheminée", "Le souffle chaud de la fosse.", Shape.Cube, true, true, true,
            Tile.ChemineeBouche, Tile.Cheminee, Tile.Cheminee) { Light = 8 };
        yield return Cube(Block.BoisEpave, "Bois d'épave", "Planches noircies par la mer, couvertes de coquillages.", Tile.BoisEpave);
    }

    internal static (double Hardness, ToolKind Tool, int Required) Mining(Block b) => b switch
    {
        _ when Blocks.IsAquatic(b) || b is Block.VoileDAir or Block.CorailTube or Block.PerleGeante => (0.05, ToolKind.None, 0),
        Block.TigeVarech or Block.BoisEpave => (1.5, ToolKind.Axe, 0),
        Block.VerreDesFonds or Block.BulbeVarech => (0.5, ToolKind.None, 0),
        Block.LampeNacre => (0.8, ToolKind.None, 0),
        _ => (2.2, ToolKind.Pickaxe, 1),
    };

    internal static IEnumerable<ItemInfo> Items() =>
    [
        new(Perle, "Perle des fonds", "Au cœur des bénitiers et des épaves ; sert aux objets des profondeurs.", Tile.IconePerle),
        new(Encre, "Encre de calmar", "Se broie en pigment noir.", Tile.IconeEncre),
        new(Epine, "Épine d'oursin-astre", "Dure et fine : de quoi empenner des flèches.", Tile.IconeEpine),
        new(Coeur, "Cœur de cheminée", "Encore brûlant : il souffle des bulles.", Tile.IconeCoeur),
        new(Conque, "Conque de souffle", "Dans ton sac : tu tiens trois fois plus longtemps sous l'eau.", Tile.IconeConque, 1),
        new(GrandeConque, "Grande conque de souffle", "Dans ton sac : tu tiens huit fois plus longtemps sous l'eau.", Tile.IconeGrandeConque, 1),
        new(Doublon, "Pièce engloutie", "La monnaie des épaves ; six se refondent en lunargent.", Tile.IconeDoublon),
        new(Salade, "Salade des fonds", "Varech tendre et perles de sel (clic droit).", Tile.IconeSalade),
    ];

    internal static IEnumerable<Recipe> Recipes()
    {
        static Recipe R(int result, int count, Station station, params (int, int)[] needs) => new(result, count, needs, station);
        const Station Bench = Station.Workbench;
        yield return R(Conque, 1, Bench, (Perle, 2), ((int)Block.Coquillage, 2));
        yield return R(GrandeConque, 1, Bench, (Conque, 1), (Perle, 4), (Coeur, 1));
        yield return R((int)Block.LampeNacre, 2, Bench, (Perle, 1), ((int)Block.Nacre, 2));
        yield return R((int)Block.VerreDesFonds, 4, Station.Furnace, ((int)Block.Sable, 4), ((int)Block.Nacre, 1));
        yield return R((int)Block.VoileDAir, 2, Bench, ((int)Block.VerreDesFonds, 1), (Perle, 1));
        yield return R((int)Block.PaveNacre, 4, Bench, ((int)Block.Nacre, 4));
        yield return R((int)Block.BriqueAbysse, 4, Bench, ((int)Block.Basalte, 4), ((int)Block.Nacre, 1));
        yield return R(Salade, 1, Station.Hand, ((int)Block.FrondeVarech, 3));
        yield return R((int)Block.Lunargent, 1, Station.Furnace, (Doublon, 6));
        yield return R(Lumera.Core.Items.Pigment + 2, 4, Station.Hand, (Encre, 1));
        yield return R(Arms.Fleche, 4, Bench, (Epine, 1), (Lumera.Core.Items.Baton, 1));
    }
}
