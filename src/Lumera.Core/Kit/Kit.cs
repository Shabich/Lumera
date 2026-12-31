namespace Lumera.Core;

/// <summary>Les matières peintes pour chaque famille (une texture chacune).</summary>
public enum Mat
{
    Brute, Paves, Briques, Briquettes, GrandesDalles, Polie, Ciselee, Gravee, Mosaique, Moussue, Fissuree, Carrelage, Frise, Tuiles,
    Planches, Lambris, Parquet, Ecorce, BoutDeBois, Colombage, Croisillon,
    Etoffe, Brodee, Banniere, Verre, Vitrail, Treillis, Lampe, Metal,
    Touffe, Fleur, Parterre, Buisson, Liane, Chapeau, Cristal,
}

public enum KitKind { Stone, Wood, Cloth, Glass, Light, Nature }

/// <summary>Un modèle de bloc, décliné dans chaque famille.</summary>
public sealed record Piece(
    string Name, string Role, KitKind Kind, Mat Mat, Box[]? Shapes, int Facings = 1, Connect Connect = Connect.None,
    bool Cross = false, bool Opaque = false, bool Solid = true, int Light = 0, Mat[]? Extra = null, Mat? Top = null,
    string? Opens = null, Box[][]? Variants = null);

/// <summary>Le catalogue de construction : chaque modèle existe dans chaque famille de biome.</summary>
public static partial class Kit
{
    /// <summary>Premier numéro de bloc du catalogue ; chaque famille dispose de 512 numéros.</summary>
    public const int FirstId = 4096;
    public const int PerFamily = 512;
    public const int FirstTile = (int)Tile.IconeBiereNoire + 1;
    public static int Mats => Enum.GetValues<Mat>().Length;
    public static int TileCount => Families.Length * Mats;

    public static Tile TileOf(Family f, Mat mat) => (Tile)(FirstTile + f.Index * Mats + (int)mat);

    public static string TileName(Tile tile)
    {
        var i = (int)tile - FirstTile;
        return $"{Families[i / Mats].Key}_{(Mat)(i % Mats)}";
    }

    /// <summary>
    /// La liste des modèles. Les numéros enregistrés en dépendent : on ajoute uniquement à la fin,
    /// sans jamais retirer, déplacer ni changer le nombre d'orientations d'un modèle existant.
    /// </summary>
    public static IReadOnlyList<Piece> Pieces()
    {
        var list = new List<Piece>();

        void Full(string name, string role, KitKind kind, Mat mat, bool opaque = true, Mat? top = null, int light = 0) =>
            list.Add(new(name, role, kind, mat, null, Opaque: opaque, Top: top, Light: light));
        void Shape(string name, string role, KitKind kind, Mat mat, Box[] boxes, int facings = 1, Mat[]? extra = null, int light = 0, bool solid = true) =>
            list.Add(new(name, role, kind, mat, boxes, facings, Extra: extra, Light: light, Solid: solid));
        void Linked(string name, string role, KitKind kind, Mat mat, Connect connect, Box[] post) =>
            list.Add(new(name, role, kind, mat, post, Connect: connect));
        void Plant(string name, string role, Mat mat, int light = 0) =>
            list.Add(new(name, role, KitKind.Nature, mat, null, Cross: true, Solid: false, Light: light));

        // ----- Blocs pleins -----
        Full("Pierre brute", "La roche du pays, telle qu'on la trouve.", KitKind.Stone, Mat.Brute);
        Full("Pavés", "De gros galets jointoyés.", KitKind.Stone, Mat.Paves);
        Full("Briques", "La maçonnerie des murs soignés.", KitKind.Stone, Mat.Briques);
        Full("Petites briques", "Pour les détails fins et les encadrements.", KitKind.Stone, Mat.Briquettes);
        Full("Grandes dalles", "De larges blocs ajustés, pour les monuments.", KitKind.Stone, Mat.GrandesDalles);
        Full("Pierre polie", "Lisse, avec un reflet.", KitKind.Stone, Mat.Polie);
        Full("Pierre ciselée", "Porte l'emblème de son pays.", KitKind.Stone, Mat.Ciselee);
        Full("Pierre gravée", "Une écriture ancienne qui luit un peu.", KitKind.Stone, Mat.Gravee, light: 3);
        Full("Mosaïque", "Des tesselles de couleur en rosace.", KitKind.Stone, Mat.Mosaique);
        Full("Briques moussues", "La nature reprend ses droits.", KitKind.Stone, Mat.Moussue);
        Full("Briques fissurées", "Le temps est passé par là.", KitKind.Stone, Mat.Fissuree);
        Full("Carrelage", "Un damier pour les sols.", KitKind.Stone, Mat.Carrelage);
        Full("Frise", "Un bandeau ouvragé, pour couronner un mur.", KitKind.Stone, Mat.Frise);
        Full("Tuiles", "Des écailles pour les toits.", KitKind.Stone, Mat.Tuiles);
        Full("Planches", "Le bois du pays, scié.", KitKind.Wood, Mat.Planches);
        Full("Lambris", "Des panneaux moulurés.", KitKind.Wood, Mat.Lambris);
        Full("Parquet", "Des lattes en chevrons.", KitKind.Wood, Mat.Parquet);
        Full("Rondin", "Le tronc avec son écorce.", KitKind.Wood, Mat.Ecorce, top: Mat.BoutDeBois);
        Full("Colombage", "Enduit clair entre des poutres.", KitKind.Wood, Mat.Colombage);
        Full("Colombage croisé", "Enduit clair et croix de bois.", KitKind.Wood, Mat.Croisillon);
        Full("Étoffe", "Un tissage épais, couleur du pays.", KitKind.Cloth, Mat.Etoffe);
        Full("Étoffe brodée", "Des motifs au fil clair.", KitKind.Cloth, Mat.Brodee);
        Full("Verre teinté", "Laisse passer le regard.", KitKind.Glass, Mat.Verre, opaque: false);
        Full("Vitrail", "Des éclats de couleur sertis.", KitKind.Glass, Mat.Vitrail, opaque: false, light: 4);

        // ----- Dalles et escaliers (en bas ou en haut de la case) -----
        foreach (var (label, kind, mat) in new[] { ("pierre brute", KitKind.Stone, Mat.Brute), ("pavés", KitKind.Stone, Mat.Paves),
                     ("briques", KitKind.Stone, Mat.Briques), ("pierre polie", KitKind.Stone, Mat.Polie), ("tuiles", KitKind.Stone, Mat.Tuiles), ("planches", KitKind.Wood, Mat.Planches) })
            Shape($"Dalle ({label})", "Une demi-hauteur, en bas ou en haut de la case.", kind, mat, SlabShape, 2);
        foreach (var (label, kind, mat) in new[] { ("pavés", KitKind.Stone, Mat.Paves), ("briques", KitKind.Stone, Mat.Briques),
                     ("pierre polie", KitKind.Stone, Mat.Polie), ("tuiles", KitKind.Stone, Mat.Tuiles), ("planches", KitKind.Wood, Mat.Planches) })
            Shape($"Escalier ({label})", "Se tourne selon le regard ; se renverse sous un plafond.", kind, mat, StairShape, 8);

        // ----- Ce qui se relie aux voisins -----
        Linked("Muret (pierre brute)", "Se raccorde aux murs et aux murets.", KitKind.Stone, Mat.Brute, Connect.Wall, [B(4, 0, 4, 12, 16, 12)]);
        Linked("Muret (briques)", "Se raccorde aux murs et aux murets.", KitKind.Stone, Mat.Briques, Connect.Wall, [B(4, 0, 4, 12, 16, 12), B(3, 14, 3, 13, 16, 13)]);
        Linked("Muret (pavés)", "Se raccorde aux murs et aux murets.", KitKind.Stone, Mat.Paves, Connect.Wall, [B(4, 0, 4, 12, 14, 12)]);
        Linked("Clôture", "Des lisses entre des poteaux.", KitKind.Wood, Mat.Planches, Connect.Fence, [B(6, 0, 6, 10, 16, 10)]);
        Linked("Balustrade", "Un garde-corps de pierre.", KitKind.Stone, Mat.Polie, Connect.Fence, [B(5, 0, 5, 11, 3, 11), B(6, 3, 6, 10, 13, 10), B(5, 13, 5, 11, 16, 11)]);
        Linked("Vitre", "Un carreau mince.", KitKind.Glass, Mat.Verre, Connect.Pane, [B(7, 0, 7, 9, 16, 9)]);
        Linked("Vitre en vitrail", "Un vitrail mince.", KitKind.Glass, Mat.Vitrail, Connect.Pane, [B(7, 0, 7, 9, 16, 9)]);
        Linked("Treillis", "Des croisillons de bois ajourés.", KitKind.Wood, Mat.Treillis, Connect.Pane, [B(7, 0, 7, 9, 16, 9)]);

        // ----- Pierre ouvragée -----
        Shape("Pilier", "Fût massif.", KitKind.Stone, Mat.Polie, PillarShape);
        Shape("Colonne cannelée", "Fût à cannelures, pour les temples.", KitKind.Stone, Mat.Polie, ColumnShape);
        Shape("Colonnette", "Fût élancé.", KitKind.Stone, Mat.Polie, ThinPillarShape);
        Shape("Socle de colonne", "Le pied d'une colonne.", KitKind.Stone, Mat.GrandesDalles, PlinthShape);
        Shape("Chapiteau", "La tête d'une colonne.", KitKind.Stone, Mat.Ciselee, CapitalShape);
        Shape("Corniche", "Un débord mouluré sous un toit.", KitKind.Stone, Mat.Polie, CorniceShape, 4);
        Shape("Arche (côté gauche)", "La moitié d'une voûte.", KitKind.Stone, Mat.Briques, Mirror(Turn(ArchShape, 0), false), 4);
        Shape("Arche (côté droit)", "La moitié d'une voûte.", KitKind.Stone, Mat.Briques, Mirror(Turn(ArchShape, 0), true), 4);
        Shape("Créneau", "Couronne les remparts et les tours.", KitKind.Stone, Mat.Briques, MerlonShape, 4);
        Shape("Panneau sculpté", "Un relief qui se plaque contre un mur.", KitKind.Stone, Mat.Ciselee, PanelShape, 4);
        Shape("Borne", "Marque un chemin.", KitKind.Stone, Mat.Polie, BollardShape);
        Shape("Vasque", "Un bassin sur pied, plein d'eau claire.", KitKind.Stone, Mat.Polie, BasinShape, extra: [Mat.Metal, Mat.Verre, Mat.Metal]);
        Shape("Urne", "Un grand vase de pierre.", KitKind.Stone, Mat.Frise, UrnShape);
        Shape("Stèle gravée", "Raconte ce qui fut.", KitKind.Stone, Mat.Gravee, SteleShape, 4, light: 3);
        Shape("Marche basse", "Un quart de bloc.", KitKind.Stone, Mat.GrandesDalles, StepShape);
        Shape("Dallage", "Une fine couche pour les allées.", KitKind.Stone, Mat.Paves, PavingShape);

        // ----- Menuiserie et meubles -----
        Shape("Poutre", "Une poutre couchée, sous les plafonds.", KitKind.Wood, Mat.Planches, BeamShape, 2, [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Poteau", "Un montant de charpente.", KitKind.Wood, Mat.Planches, PostShape, extra: [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Trappe", "Un panneau au sol ou sous plafond.", KitKind.Wood, Mat.Lambris, TrapShape, 2);
        Shape("Volets", "De chaque côté d'une fenêtre.", KitKind.Wood, Mat.Planches, ShutterShape, 4);
        Shape("Portillon", "La barrière d'un jardin.", KitKind.Wood, Mat.Planches, GateShape, 2);
        Shape("Table", "Plateau et quatre pieds.", KitKind.Wood, Mat.Parquet, TableShape, extra: [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Chaise", "Avec son dossier.", KitKind.Wood, Mat.Planches, ChairShape, 4, [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Banc", "Pour deux.", KitKind.Wood, Mat.Planches, BenchShape, 4, [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Tabouret", "Un petit siège.", KitKind.Wood, Mat.Planches, StoolShape, extra: [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Tonneau", "Cerclé de métal.", KitKind.Wood, Mat.Planches, BarrelShape, extra: [Mat.Metal, Mat.Metal, Mat.Metal]);
        Shape("Caisse", "Renforcée aux angles.", KitKind.Wood, Mat.Planches, CrateShape, extra: [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Bibliothèque", "Des livres et des rouleaux.", KitKind.Wood, Mat.Planches, ShelfShape, 4, [Mat.Ecorce, Mat.Etoffe, Mat.Brodee]);
        Shape("Fenêtre à croisillons", "Un vrai cadre de fenêtre, avec son appui.", KitKind.Wood, Mat.Planches, WindowShape, 4, [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce]);
        Shape("Jardinière", "Un bac fleuri.", KitKind.Wood, Mat.Planches, PlanterShape, 4, [Mat.Metal, Mat.Touffe, Mat.Fleur], solid: false);

        // ----- Étoffes -----
        Shape("Tapis", "Habille un sol.", KitKind.Cloth, Mat.Brodee, CarpetShape, solid: false);
        Shape("Coussin", "Pour s'asseoir par terre.", KitKind.Cloth, Mat.Etoffe, CushionShape, extra: [Mat.Brodee, Mat.Brodee, Mat.Brodee]);
        Shape("Bannière", "Les couleurs du pays, contre un mur.", KitKind.Cloth, Mat.Banniere, BannerShape, 4, [Mat.Ecorce, Mat.Ecorce, Mat.Ecorce], solid: false);
        Shape("Auvent", "Une toile inclinée au-dessus d'une porte ou d'un étal.", KitKind.Cloth, Mat.Etoffe, AwningShape, 4);

        // ----- Lumières -----
        Shape("Lampadaire", "Éclaire une rue.", KitKind.Light, Mat.Lampe, LampPostShape, extra: [Mat.Metal, Mat.Metal, Mat.Metal], light: 13);
        Shape("Lanterne suspendue", "Pend d'une poutre.", KitKind.Light, Mat.Lampe, HangingShape, extra: [Mat.Metal, Mat.Metal, Mat.Metal], light: 12, solid: false);
        Shape("Brasero", "Un feu dans sa coupe.", KitKind.Light, Mat.Lampe, BrazierShape, extra: [Mat.Metal, Mat.Metal, Mat.Metal], light: 14);
        Shape("Bougies", "Trois petites flammes.", KitKind.Light, Mat.Lampe, CandlesShape, extra: [Mat.Colombage, Mat.Metal, Mat.Metal], light: 9, solid: false);
        Shape("Applique", "Une lampe de mur.", KitKind.Light, Mat.Lampe, SconceShape, 4, [Mat.Metal, Mat.Metal, Mat.Metal], 11, solid: false);

        // ----- Nature -----
        Shape("Rocher", "Une grosse pierre posée là.", KitKind.Nature, Mat.Brute, BoulderShape, 4);
        Shape("Galets", "Quelques cailloux.", KitKind.Nature, Mat.Paves, PebbleShape, 4, solid: false);
        Shape("Grand champignon", "Chapeau coloré et petit voisin.", KitKind.Nature, Mat.Chapeau, MushroomShape, 4, [Mat.Colombage, Mat.Colombage, Mat.Colombage], 6, solid: false);
        Shape("Grappe de cristaux", "Des prismes qui luisent.", KitKind.Nature, Mat.Cristal, CrystalShape, 4, light: 9);
        Shape("Stalagmite", "Une aiguille de pierre.", KitKind.Nature, Mat.Brute, StalagmiteShape);
        Plant("Touffe", "Une touffe d'herbe du pays.", Mat.Touffe);
        Plant("Haute fleur", "Une fleur sur sa tige.", Mat.Fleur);
        Plant("Parterre", "Plein de petites fleurs.", Mat.Parterre);
        Plant("Buisson", "Rond et dense.", Mat.Buisson);
        Plant("Liane", "Retombe des murs et des corniches.", Mat.Liane);
        Shape("Œuf de dragon", "Tacheté, encore tiède.", KitKind.Nature, Mat.Chapeau, EggShape, light: 6);
        list.AddRange(OpenPieces());
        // Ajoutés après : les numéros déjà enregistrés ne bougent pas.
        list.Add(new(Ladder, "Contre un mur : Espace pour monter, C pour descendre.", KitKind.Wood, Mat.Planches, LadderShape, 4, Extra: [Mat.Ecorce], Solid: false));
        list.Add(new(Door, "Une porte de deux blocs de haut. Clic droit pour l'ouvrir.", KitKind.Wood, Mat.Lambris, DoorShapes(h => h == 0 ? DoorLow : DoorHigh)[0], 8,
            Extra: [Mat.Metal, Mat.Verre], Variants: DoorShapes(h => h == 0 ? DoorLow : DoorHigh)));
        list.Add(new(Door + " ouverte", "Ouvert.", KitKind.Wood, Mat.Lambris, DoorShapes(h => [.. Opened(DoorLeaf(h)[0])])[0], 8,
            Extra: [Mat.Metal, Mat.Verre], Opens: Door, Variants: DoorShapes(h => [.. Opened(DoorLeaf(h)[0])])));
        // Les doigts des colosses : deux doigts voisins restent séparés par un creux.
        Shape("Doigt sculpté", "Un long doigt de pierre, pour les statues géantes.", KitKind.Stone, Mat.Polie, FingerShape);
        Shape("Bout de doigt sculpté", "Le bout arrondi et son ongle.", KitKind.Stone, Mat.Polie, FingerTipShape, extra: [Mat.GrandesDalles]);
        list.AddRange(UnlitPieces(list));

        return list;
    }

    private static int Width(Piece p) => Math.Max(1, p.Facings);

    private static Dictionary<string, (int Offset, int Facings)>? _byName;

    /// <summary>Le premier bloc d'un modèle dans une famille, et son nombre d'orientations.</summary>
    public static (Block First, int Facings) Find(int family, string piece)
    {
        if (_byName is null)
        {
            var map = new Dictionary<string, (int, int)>();
            var next = 0;
            foreach (var p in Pieces())
            {
                map[p.Name] = (next, Width(p));
                next += Width(p);
            }
            _byName = map; // publié entier : la génération tourne sur plusieurs fils
        }
        var (offset, facings) = _byName[piece];
        return ((Block)(FirstId + family * PerFamily + offset), facings);
    }

    internal static IEnumerable<BlockInfo> Build()
    {
        var pieces = Pieces();
        foreach (var family in Families)
        {
            var next = FirstId + family.Index * PerFamily;
            foreach (var piece in pieces)
            {
                // Un état ouvert compte pour le même objet que le bloc fermé.
                var first = piece.Opens is null ? (Block)next : Find(family.Index, piece.Opens).First;
                for (var turn = 0; turn < Width(piece); turn++)
                    yield return Info(family, piece, (Block)next++, first, turn);
            }
        }
    }

    private static BlockInfo Info(Family f, Piece p, Block id, Block item, int turn)
    {
        var material = p.Kind switch
        {
            KitKind.Wood => f.Wood,
            KitKind.Cloth => f.Cloth,
            KitKind.Stone or KitKind.Glass => f.Stone,
            _ => f.Nature,
        };
        var name = p.Kind is KitKind.Light or KitKind.Nature ? $"{p.Name} {material}" : $"{p.Name} · {material}";
        var side = TileOf(f, p.Mat);
        var top = TileOf(f, p.Top ?? p.Mat);
        var shape = p.Cross ? Lumera.Core.Shape.Cross : p.Shapes is null ? Lumera.Core.Shape.Cube : Lumera.Core.Shape.Boxes;
        Box[]? boxes = p.Shapes switch
        {
            null => null,
            _ when p.Variants is { } variants => variants[turn],
            var b when p.Facings == 2 && ReferenceEquals(b, SlabShape) || p.Facings == 2 && ReferenceEquals(b, TrapShape) => turn == 0 ? b : Flip(b),
            var b when p.Facings == 8 => turn < 4 ? Turn(b, turn) : Flip(Turn(b, turn - 4)),
            var b => Turn(b, turn),
        };
        return new BlockInfo(id, name, p.Role, shape, p.Solid && !p.Cross, p.Opaque, true, top, side, top)
        {
            Shapes = boxes,
            Connect = p.Connect,
            Item = item,
            Facings = Width(p),
            Light = p.Light,
            Lamp = p.Kind == KitKind.Light,
            Extra = p.Extra?.Select(m => TileOf(f, m)).ToArray(),
            Family = f,
            Climbable = p.Name == Ladder,
        };
    }

    /// <summary>Renverse une forme de haut en bas.</summary>
    private static Box[] Flip(Box[] boxes) => [.. boxes.Select(b => new Box(b.X0, 1 - b.Y1, b.Z0, b.X1, 1 - b.Y0, b.Z1, b.Tile))];

    /// <summary>Garde la forme, ou la retourne de gauche à droite.</summary>
    private static Box[] Mirror(Box[] boxes, bool flip) =>
        flip ? [.. boxes.Select(b => new Box(1 - b.X1, b.Y0, b.Z0, 1 - b.X0, b.Y1, b.Z1, b.Tile))] : boxes;

    /// <summary>
    /// Le bloc à poser quand on tient <paramref name="item"/> : tourné vers le regard, et renversé
    /// (ou monté en haut de la case) si on vise le dessous d'un bloc ou la moitié haute d'un mur.
    /// </summary>
    public static Block Oriented(Block item, double yaw, bool upper)
    {
        if (item is Block.Coffre or Block.Four)
        {
            // La face avant regarde celui qui pose : s'il regarde vers le nord, elle est au sud.
            double lx = -Math.Sin(yaw), lz = -Math.Cos(yaw);
            var facing = Math.Abs(lx) > Math.Abs(lz) ? lx > 0 ? 1 : 3 : lz > 0 ? 2 : 0;
            var west = item == Block.Coffre ? Block.CoffreOuest : Block.FourOuest;
            return facing == 0 ? item : (Block)((int)west + facing - 1);
        }
        if ((int)item < FirstId) return item;
        var info = Blocks.Get(item);
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        var look = Math.Abs(fx) > Math.Abs(fz) ? fx > 0 ? 1 : 3 : fz > 0 ? 2 : 0;
        // La porte se pose par le bas ; le haut la suit.
        if (DoorHalf(item) is not null) return (Block)((int)item + look);
        var turn = info.Facings switch
        {
            // Dalles et trappes : bas ou haut. Poutres et portillons : dans un sens ou l'autre.
            2 => info.Shapes![0].Y0 == 0 && info.Shapes[0].Y1 <= 0.5f && info.Shapes.Length == 1 ? upper ? 1 : 0 : look & 1,
            4 => look,
            8 => look + (upper ? 4 : 0),
            _ => 0,
        };
        return (Block)((int)item + turn);
    }

    /// <summary>Les bras d'une clôture, d'un muret ou d'une vitre vers ses voisins.</summary>
    internal static IEnumerable<Box> Arms(BlockInfo info, Func<int, int, Block> neighbor)
    {
        Box[] north = info.Connect switch
        {
            Connect.Fence => [B(7, 5, 0, 9, 8, 6), B(7, 11, 0, 9, 14, 6)],
            Connect.Wall => [B(5, 0, 0, 11, 13, 4)],
            _ => [B(7, 0, 0, 9, 16, 7)],
        };
        ReadOnlySpan<(int X, int Z)> sides = [(0, -1), (1, 0), (0, 1), (-1, 0)];
        var arms = new List<Box>();
        for (var turn = 0; turn < 4; turn++)
        {
            var other = Blocks.Get(neighbor(sides[turn].X, sides[turn].Z));
            if (other.Opaque || other.Connect == info.Connect) arms.AddRange(Turn(north, turn));
        }
        return arms;
    }

    internal static (double Hardness, ToolKind Tool, int Required) Mining(BlockInfo info) =>
        info.Family is null ? (0.05, ToolKind.None, 0)
        : info.Shape == Lumera.Core.Shape.Cross ? (0.05, ToolKind.None, 0)
        : KindOf(info) switch
        {
            KitKind.Stone => (1.8, ToolKind.Pickaxe, 1),
            KitKind.Wood => (1.2, ToolKind.Axe, 0),
            _ => (0.4, ToolKind.None, 0),
        };

    private static KitKind[]? _kinds;

    public static KitKind KindOf(BlockInfo info)
    {
        _kinds ??= [.. Pieces().SelectMany(p => Enumerable.Repeat(p.Kind, Width(p)))];
        return _kinds[((int)info.Id - FirstId) % PerFamily];
    }

    /// <summary>La famille d'un objet du catalogue, ou -1 pour tout le reste.</summary>
    public static int FamilyOf(int item) => item < FirstId ? -1 : (item - FirstId) / PerFamily;

    /// <summary>Tout se fabrique à l'établi, à partir d'un peu de matière et d'un souvenir du biome.</summary>
    internal static IEnumerable<Recipe> Recipes()
    {
        var pieces = Pieces();
        foreach (var f in Families)
        {
            var next = FirstId + f.Index * PerFamily;
            var (stone, wood, cloth) = (0, 0, 0);
            foreach (var p in pieces)
            {
                var item = next;
                next += Width(p);
                // Un état ouvert n'est pas un objet : rien à fabriquer.
                if (p.Opens is not null) continue;
                (int, int)[] needs;
                var count = 4;
                if (p.Kind == KitKind.Stone && stone == 0) { stone = item; needs = [((int)Block.Pierre, 4), ((int)f.Signature, 1)]; }
                else if (p.Kind == KitKind.Wood && wood == 0) { wood = item; needs = [((int)Block.Planches, 4), ((int)f.Signature, 1)]; }
                else if (p.Kind == KitKind.Cloth && cloth == 0) { cloth = item; needs = [(Items.Duvet, 2), ((int)f.Signature, 1)]; }
                else
                {
                    needs = p.Kind switch
                    {
                        KitKind.Stone => [(stone, p.Shapes is null ? 4 : 2)],
                        KitKind.Wood => [(wood, p.Shapes is null ? 4 : 2)],
                        KitKind.Cloth => [(cloth, 2)],
                        KitKind.Glass => [((int)Block.Verre, 2), ((int)f.Signature, 1)],
                        KitKind.Light => [((int)Block.Lanterne, 1), (stone, 1)],
                        _ => [((int)f.Signature, 1)],
                    };
                    if (p.Kind == KitKind.Light) count = 2;
                }
                yield return new Recipe(item, count, needs, Station.Workbench);
            }
        }
    }
}
