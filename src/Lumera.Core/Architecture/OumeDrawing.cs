namespace Lumera.Core;

/// <summary>
/// Le dessin du sanctuaire d'Oumé, fait une seule fois puis recopié dans les chunks.
/// Repère : x vers l'est, y vers le haut (0 = le dallage, l'eau affleure sous lui), z vers le sud (la façade).
/// Au sud l'allée, au centre la coupole et l'autel, au nord la Mère ; sous l'eau, les salles et la galerie de verre.
/// Ni hasard libre ni horloge : le même dessin sur toutes les machines.
/// </summary>
internal sealed partial class OumeDrawing
{
    public const int MinX = -46, MaxX = 46, MinZ = -64, MaxZ = 66, MinY = -16, MaxY = 56;
    /// <summary>Le centre de la statue et les tours d'eau qui l'encadrent.</summary>
    public const int StatueZ = -46, TowerX = 25;

    public const int Canyon = 2, Brume = 3, Lacs = 4, Fonds = 5, Mer = 6, Ciel = 7, Vallees = 8, Veilleurs = 9;
    private const long Seed = 0x4F554D45;

    /// <summary>La coupole est une demi-boule posée un peu sous l'eau.</summary>
    private const double DomeR = 20.4, DomeY = -2;
    private const int Keep = ushort.MaxValue;

    private static readonly Lazy<OumeDrawing> Lazy = new(() => new OumeDrawing());
    public static OumeDrawing Instance => Lazy.Value;

    private readonly ShrineCanvas _c = new(new ShrineBox(MinX, MaxX, MinY, MaxY, MinZ, MaxZ));

    public ushort this[int x, int y, int z] => _c[x, y, z];

    /// <summary>Les coffres, là où l'on fouille : dortoir, herboristerie, bain, galerie, crypte, tour, cabane.</summary>
    public static readonly (int X, int Y, int Z, (int Item, int Count)[] Loot)[] Chests =
    [
        (-15, -9, -4, [((int)Block.Lanterne, 4), (Items.Baume, 3), (Items.Galette, 4)]),
        (15, -9, -4, [(Items.Nectar, 3), (Items.Baie, 8), (Items.Ragout, 2)]),
        (4, -9, 15, [(Items.Poisson, 6), ((int)Block.Cristal, 4)]),
        (0, 8, 15, [((int)Block.CristalAzur, 6), ((int)Block.Lunargent, 3)]),
        (0, -9, StatueZ - 6, [(Items.ReliqueOume, 1), ((int)Block.Lunargent, 8), ((int)Block.Cristal, 6)]),
        (TowerX, 25, StatueZ - 2, [((int)Block.AmbreBraise, 8), (Items.Talisman, 1)]),
        (-17, 1, 46, [(Items.PoissonGrille, 5), (Items.Galette, 2)]),
    ];

    /// <summary>Les colonnes pleines, au plus juste (rien devant les fenêtres) : on les fonde jusqu'au roc.</summary>
    public static bool Massive(int x, int z) =>
        x * x + z * z <= 19.3 * 19.3 || x * x + Sq(z - StatueZ) <= 10.4 * 10.4 || Sq(Math.Abs(x) - TowerX) + Sq(z - StatueZ) <= 4.6 * 4.6;

    /// <summary>Les colonnes à couvert : la coupole, ses salles, la galerie sous le lac et la crypte.</summary>
    public static bool Roofed(int x, int z) =>
        x * x + z * z <= 17 * 17 || Math.Abs(x) <= 2 && z < 0 && z >= StatueZ || x * x + Sq(z - StatueZ) <= 7 * 7;

    private static int Sq(int v) => v * v;
    private static double Sq(double v) => v * v;

    // ----- Matières -----

    public static Block K(int family, string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + (way < facings ? way : 0));
    }

    private static int Roll(int x, int y, int z, int salt = 0) => (int)(Noise.Hash(Seed + salt, x, y, z) % 100);

    private const int North = 0, East = 1, South = 2, West = 3;

    private static Block Stone(int x, int y, int z) =>
        Roll(x, y, z, 1) < 7 ? K(Lacs, "Briques moussues") : K(Lacs, "Briques");

    private static Block Marble(int x, int y, int z) =>
        Roll(x, y, z, 2) < 6 ? K(Ciel, "Grandes dalles") : K(Ciel, "Pierre polie");

    private static Block Gold() => K(Ciel, "Frise");

    // ----- Outils -----

    private void Set(int x, int y, int z, Block b) => _c.Set(x, y, z, b);

    private bool Free(int x, int y, int z) => _c[x, y, z] is Keep or (ushort)Block.Air or (ushort)Block.Eau;

    /// <summary>Tout ce qui, dans ces bornes, vérifie la condition.</summary>
    private void Volume(int x0, int x1, int y0, int y1, int z0, int z1, Func<int, int, int, bool> inside, Func<int, int, int, Block> block)
    {
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
            if (inside(x, y, z)) Set(x, y, z, block(x, y, z));
    }

    private void Box(int x0, int x1, int y0, int y1, int z0, int z1, Block b) => _c.Fill(x0, x1, y0, y1, z0, z1, b);

    /// <summary>Un disque (ou un anneau) centré en (cx, cz), sur une hauteur.</summary>
    private void Round(int cx, int cz, double inner, double outer, int y0, int y1, Func<int, int, int, Block> block)
    {
        var r = (int)Math.Ceiling(outer);
        Volume(cx - r, cx + r, y0, y1, cz - r, cz + r, (x, _, z) =>
        {
            var d = Sq((double)x - cx) + Sq((double)z - cz);
            return d <= outer * outer && (inner <= 0 || d > inner * inner);
        }, block);
    }

    private void Round(int cx, int cz, double inner, double outer, int y0, int y1, Block b) => Round(cx, cz, inner, outer, y0, y1, (_, _, _) => b);

    /// <summary>
    /// Une volée d'escalier : la première marche est à (x, y, z), chacune monte d'un bloc en avançant de
    /// (dx, dz). On creuse au-dessus pour pouvoir passer, et un plein porte chaque marche.
    /// </summary>
    private void Stairs(int x, int y, int z, int dx, int dz, int count, int width, int family, string matter)
    {
        var way = dz < 0 ? North : dx > 0 ? East : dz > 0 ? South : West;
        for (var i = 0; i < count; i++)
        for (var w = 0; w < width; w++)
        {
            int px = x + dx * i + (dx == 0 ? w : 0), pz = z + dz * i + (dz == 0 ? w : 0);
            Set(px, y + i, pz, K(family, $"Escalier ({matter})", way));
            Set(px, y + i - 1, pz, K(family, matter == "planches" ? "Planches" : "Briques"));
            Box(px, px, y + i + 1, y + i + 3, pz, pz, Block.Air);
        }
    }

    private OumeDrawing()
    {
        DomeBody();
        Hall();
        Gallery();
        Depths();
        Tunnel();
        DomeStairs();
        Statue();
        Pedestal();
        Towers();
        Terraces();
        Walkways();
        Approach();
        Huts();
    }

    // ----- La coupole -----

    private static double DomeDist(int x, int y, int z) => Math.Sqrt(x * x + Sq(y - DomeY) + z * z);

    private void DomeBody()
    {
        // La base pleine, sous les salles.
        Round(0, 0, 0, 19.6, MinY, -11, Stone);
        for (var y = 0; y <= 20; y++)
        for (var z = -22; z <= 22; z++)
        for (var x = -22; x <= 22; x++)
        {
            var d = DomeDist(x, y, z);
            if (d > DomeR + 1) continue;
            if (d <= DomeR - 1.3)
            {
                Set(x, y, z, Block.Air);
                continue;
            }
            var angle = Math.Atan2(x, z) * 180 / Math.PI + 360;
            var rib = Math.Abs(angle % 30 - 15) * Math.PI / 180 * Math.Sqrt(x * x + z * z);
            var isRib = rib < 0.95;
            if (d > DomeR + (isRib ? 0.65 : 0)) continue;
            var middle = Math.Abs((angle + 15) % 30 - 15) * Math.PI / 180 * Math.Sqrt(x * x + z * z);
            Block b;
            if (isRib) b = Marble(x, y, z);
            else if (y <= 1) b = K(Lacs, "Grandes dalles");
            else if (y == 2 || y == 14) b = Gold();
            // Une rosace de vitraux entre deux nervures.
            else if (Sq(middle / 2.0) + Sq((y - 10) / 2.6) <= 1) b = Sq(middle / 2.0) + Sq((y - 10) / 2.6) > 0.55 ? Gold() : K(Lacs, "Vitrail");
            else b = Roll(x, y, z, 3) < 6 ? K(Brume, "Tuiles") : K(Lacs, "Tuiles");
            Set(x, y, z, b);
        }
        Smooth(-22, 22, 3, 20, -22, 22);

        // Les quatre grandes arches.
        Door(0, 1, 4, 10, south: true);
        Door(0, -1, 4, 10, south: true);
        Door(1, 0, 3, 8, south: false);
        Door(-1, 0, 3, 8, south: false);

        // L'œil de la coupole et son lanternon : le jour tombe sur l'autel.
        Round(0, 0, 0, 3.4, 15, 24, Block.Air);
        Round(0, 0, 3.4, 4.8, 17, 18, (_, _, _) => Gold());
        foreach (var (x, z) in ((int, int)[])[(3, 3), (-3, 3), (3, -3), (-3, -3)])
        {
            Box(x, x, 19, 22, z, z, K(Ciel, "Colonnette"));
            Set(x, 19, z, K(Ciel, "Socle de colonne"));
        }
        Round(0, 0, 3.0, 4.8, 23, 23, (_, _, _) => K(Ciel, "Pierre polie"));
        Round(0, 0, 1.8, 3.6, 24, 24, (_, _, _) => K(Lacs, "Tuiles"));
        Round(0, 0, 0, 2.2, 25, 25, (_, _, _) => K(Lacs, "Tuiles"));
        Set(0, 26, 0, Gold());
        Set(0, 27, 0, K(Lacs, "Grappe de cristaux"));
        foreach (var (x, z) in ((int, int)[])[(4, 0), (-4, 0), (0, 4), (0, -4)])
            Set(x, 24, z, K(Lacs, "Brasero"));
        Set(0, 24, 0, K(Lacs, "Lanterne suspendue"));
    }

    /// <summary>Une arche en plein cintre dans la direction (sx, sz), avec son encadrement en saillie.</summary>
    private void Door(int sx, int sz, int half, int top, bool south)
    {
        for (var a = -half - 1; a <= half + 1; a++)
        for (var y = 1; y <= top + 1; y++)
        {
            var inside = Math.Abs(a) <= half && y <= top - half + Math.Sqrt(Math.Max(0, half * half - a * a) + 0.8);
            var frame = !inside && y <= top - half + Math.Sqrt(Math.Max(0, (half + 1) * (half + 1) - a * a) + 0.8);
            if (!inside && !frame) continue;
            for (var depth = 14; depth <= 22; depth++)
            {
                int x = south ? a : sx * depth, z = south ? sz * depth : a;
                var d = DomeDist(x, y, z);
                if (inside && d >= DomeR - 2.5) Set(x, y, z, Block.Air);
                else if (frame && d >= DomeR - 1.5 && d <= DomeR + 1.4) Set(x, y, z, y % 4 == 0 ? K(Lacs, "Pierre gravée") : Marble(x, y, z));
            }
        }
        // La clef de l'arche et sa lampe.
        int cx = south ? 0 : sx * 19, cz = south ? sz * 19 : 0;
        Set(cx, top + 1, cz, Gold());
        Set(cx, top, cz, K(Lacs, "Lanterne suspendue"));
    }

    // ----- La grande salle : le bassin et l'autel -----

    private void Hall()
    {
        Round(0, 0, 0, 19.3, -1, -1, Stone);
        Round(0, 0, 0, 19.3, 0, 0, (x, _, z) =>
        {
            var d = Math.Sqrt(x * x + z * z);
            var petal = d - 2.2 * Math.Abs(Math.Sin(Math.Atan2(x, z) * 6));
            return d is >= 9 and < 10.4 ? Gold()
                : petal is >= 11.5 and < 13 ? K(Lacs, "Mosaïque")
                : d >= 17 ? K(Lacs, "Frise")
                : (Math.Abs(x) + Math.Abs(z)) % 7 == 0 ? K(Lacs, "Pierre polie") : K(Ciel, "Grandes dalles");
        });
        // Le miroir d'eau autour de l'autel, sur un fond de vitrail qu'on voit d'en dessous.
        Round(0, 0, 4.3, 9, -2, -2, (x, _, z) => (x + z) % 5 == 0 ? K(Lacs, "Pierre gravée") : K(Lacs, "Verre teinté"));
        Round(0, 0, 4.3, 9, -1, -1, Block.Eau);
        Round(0, 0, 4.3, 9, 0, 0, Block.Air);
        foreach (var (x, z) in ((int, int)[])[(3, 6), (6, 3), (7, 4), (-6, 5), (-4, 6), (-7, -3), (-3, -7), (5, -6), (4, -5), (6, -4)])
            Set(x, 0, z, Block.Nenuphar);
        // Quatre passerelles.
        foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            for (var i = 4; i <= 10; i++)
            for (var w = -1; w <= 1; w++)
            {
                int x = dx * i + Math.Abs(dz) * w, z = dz * i + Math.Abs(dx) * w;
                Set(x, -1, z, K(Lacs, "Grandes dalles"));
                Set(x, 0, z, w == 0 ? K(Lacs, "Carrelage") : K(Ciel, "Grandes dalles"));
            }
        // L'île de l'autel : deux marches en corolle et quatre flammes.
        Round(0, 0, 0, 4.4, -1, 0, (_, _, _) => K(Ciel, "Pierre polie"));
        Round(0, 0, 0, 2.3, 1, 1, (x, _, z) => x == 0 && z == 0 ? K(Lacs, "Pierre gravée") : K(Mer, "Pierre polie"));
        foreach (var (dx, dz, way) in ((int, int, int)[])[(0, 3, North), (0, -3, South), (3, 0, West), (-3, 0, East)])
            for (var w = -1; w <= 1; w++)
                Set(dx + Math.Abs(dz) / 3 * w, 1, dz + Math.Abs(dx) / 3 * w, K(Mer, "Escalier (pierre polie)", way));
        foreach (var (x, z) in ((int, int)[])[(2, 2), (-2, 2), (2, -2), (-2, -2)])
        {
            Set(x, 1, z, K(Mer, "Pierre polie"));
            Set(x, 2, z, K(Lacs, "Bougies"));
        }
        foreach (var (x, z) in ((int, int)[])[(3, 3), (-3, 3), (3, -3), (-3, -3)])
        {
            Set(x, 1, z, K(Mer, "Vasque"));
        }
        Set(0, 2, 0, Block.AutelOume);

        // La colonnade qui porte la galerie.
        for (var k = 0; k < 12; k++)
        {
            var angle = (15 + 30 * k) * Math.PI / 180;
            int x = (int)Math.Round(14.2 * Math.Sin(angle)), z = (int)Math.Round(14.2 * Math.Cos(angle));
            Set(x, 1, z, K(Ciel, "Socle de colonne"));
            Box(x, x, 2, 5, z, z, K(Ciel, "Colonne cannelée"));
            Set(x, 6, z, K(Ciel, "Chapiteau"));
        }
    }

    private void Gallery()
    {
        // Le balcon rond, à sept blocs au-dessus du sol.
        for (var z = -19; z <= 19; z++)
        for (var x = -19; x <= 19; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            if (d < 12.6 || DomeDist(x, 7, z) > DomeR - 1.3) continue;
            Set(x, 7, z, d < 13.6 ? K(Lacs, "Frise") : K(Lacs, "Parquet"));
            if (d < 13.6) Set(x, 8, z, K(Lacs, "Balustrade"));
        }
        // Les arches sud et nord montent plus haut que le balcon : un pont de pierre le referme.
        // Le coin des veilleuses : bancs, coussins, livres et lanternes.
        for (var x = -5; x <= 5; x++)
        {
            var z = 16 - Math.Abs(x) / 4;
            if (Math.Abs(x) >= 2) Set(x, 8, z, K(Lacs, "Bibliothèque", South));
        }
        foreach (var x in (int[])[-1, 1]) Set(x, 8, 14, K(Lacs, "Coussin"));
        foreach (var (x, z) in ((int, int)[])[(15, 3), (-15, 3), (15, -3), (-15, -3)])
        {
            Set(x, 8, z, K(Lacs, "Banc", x > 0 ? East : West));
        }
        foreach (var (x, z) in ((int, int)[])[(14, 7), (-14, 7), (14, -7), (-14, -7), (6, 14), (-6, 14), (7, -13), (-7, -13)])
            Set(x, 8, z, K(Lacs, "Lampadaire"));
        // Des lanternes pendues sous le balcon et de grands lustres au-dessus du miroir d'eau.
        for (var k = 0; k < 12; k++)
        {
            var angle = 30 * k * Math.PI / 180;
            int x = (int)Math.Round(14.8 * Math.Sin(angle)), z = (int)Math.Round(14.8 * Math.Cos(angle));
            if (Free(x, 6, z) && !Free(x, 7, z)) Set(x, 6, z, K(Lacs, "Lanterne suspendue"));
        }
        foreach (var (x, z) in ((int, int)[])[(7, 7), (-7, 7), (7, -7), (-7, -7)])
        {
            var y = 8;
            while (y < 19 && Free(x, y + 1, z)) y++;
            for (var k = y; k > 9; k--) Set(x, k, z, K(Lacs, "Poteau"));
            Set(x, 9, z, K(Lacs, "Lanterne suspendue"));
            Set(x, 8, z, K(Lacs, "Grappe de cristaux"));
        }
    }

    // ----- Sous le lac -----

    private void Depths()
    {
        // Sol, plafond et muraille ; puis l'air des salles.
        Round(0, 0, 0, 19.3, -10, -2, (x, y, z) =>
        {
            var d = Math.Sqrt(x * x + z * z);
            if (d > 16.8) return y == -6 && d > 18 ? K(Lacs, "Frise") : Stone(x, y, z);
            if (y == -10) return d < 8.4 && (int)(d + 0.5) % 3 == 0 ? K(Lacs, "Mosaïque") : d < 10 ? K(Lacs, "Carrelage") : K(Lacs, "Parquet");
            // Le plafond de vitrail sous le miroir d'eau reste tel quel.
            if (y == -2) return d is > 4.3 and <= 9 ? (Block)_c[x, y, z] : (x % 4 == 0 || z % 4 == 0 ? K(Ciel, "Pierre polie") : K(Lacs, "Pierre polie"));
            return Block.Air;
        });
        // La muraille intérieure de la rotonde et les cloisons des quatre salles.
        Round(0, 0, 9.4, 10.6, -9, -3, (x, y, z) => y == -3 ? K(Lacs, "Frise") : Stone(x, y, z));
        for (var i = 7; i <= 13; i++)
        foreach (var (sx, sz) in ((int, int)[])[(1, 1), (-1, 1), (1, -1), (-1, -1)])
        {
            if (i * i * 2 < 110) continue;
            for (var y = -9; y <= -3; y++)
            {
                Set(sx * i, y, sz * i, Stone(sx * i, y, sz * i));
                Set(sx * (i - 1), y, sz * i, Stone(sx * (i - 1), y, sz * i));
            }
        }
        // Les quatre portes de la rotonde.
        foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            for (var i = 9; i <= 11; i++)
            for (var w = -2; w <= 2; w++)
            {
                int x = dx * i + Math.Abs(dz) * w, z = dz * i + Math.Abs(dx) * w;
                for (var y = -9; y <= -5 - w * w / 3; y++) Set(x, y, z, Block.Air);
                Set(x, -10, z, K(Lacs, "Carrelage"));
            }

        // Les grandes fenêtres sur le lac.
        for (var k = 0; k < 16; k++)
        {
            var angle = (11.25 + 22.5 * k) * Math.PI / 180;
            Volume(-20, 20, -8, -4, -20, 20, (x, y, z) =>
            {
                var d = Math.Sqrt(x * x + z * z);
                if (d is <= 16.8 or > 19.4) return false;
                var a = Math.Atan2(x, z) - angle;
                a -= Math.Round(a / (2 * Math.PI)) * 2 * Math.PI;
                var w = Math.Abs(a) * d;
                return w <= 2.1 && (y > -8 && y < -4 || w <= 1.2);
            }, (x, y, z) => Math.Sqrt(x * x + z * z) > 18.1 ? K(Lacs, "Verre teinté") : Block.Air);
        }

        Rotunda();
        Dormitory();
        Herbs();
        Bath();
    }

    /// <summary>La salle des souffles : huit colonnes, un banc rond et les lampes, sous l'eau du miroir.</summary>
    private void Rotunda()
    {
        for (var k = 0; k < 8; k++)
        {
            var angle = (22.5 + 45 * k) * Math.PI / 180;
            int x = (int)Math.Round(7.4 * Math.Sin(angle)), z = (int)Math.Round(7.4 * Math.Cos(angle));
            Set(x, -9, z, K(Ciel, "Socle de colonne"));
            Box(x, x, -8, -4, z, z, K(Ciel, "Colonne cannelée"));
            Set(x, -3, z, K(Ciel, "Chapiteau"));
        }
        // Au centre, la source : une vasque, des coussins en cercle et quatre lanternes.
        Round(0, 0, 0, 1.5, -9, -9, (_, _, _) => K(Mer, "Pierre polie"));
        Set(0, -8, 0, K(Mer, "Vasque"));
        Set(0, -3, 0, K(Lacs, "Lanterne suspendue"));
        foreach (var (x, z) in ((int, int)[])[(3, 0), (-3, 0), (0, 3), (0, -3)])
            Set(x, -9, z, K(Lacs, "Coussin"));
        foreach (var (x, z) in ((int, int)[])[(3, 3), (-3, 3), (3, -3), (-3, -3)])
        {
            Set(x, -9, z, K(Lacs, "Brasero"));
            Set(x, -3, z, K(Lacs, "Lanterne suspendue"));
        }
    }

    /// <summary>À l'ouest, le dortoir des guérisseuses.</summary>
    private void Dormitory()
    {
        foreach (var z in (int[])[-9, -7, 7, 9])
        {
            Set(-13, -9, z, Block.Lit);
            Set(-14, -9, z, K(Lacs, "Caisse"));
            Set(-13, -9, z + (z > 0 ? 1 : -1), K(Lacs, "Bannière", East));
        }
        foreach (var z in (int[])[-6, 2, 6]) Set(-16, -9, z, K(Lacs, "Bibliothèque", West));
        foreach (var z in (int[])[-2, -1]) Set(-14, -9, z, K(Lacs, "Table"));
        Set(-15, -9, -1, K(Lacs, "Chaise", West));
        Set(-14, -8, -1, K(Lacs, "Bougies"));
        for (var z = -3; z <= 4; z++)
        for (var x = -13; x <= -12; x++)
            if (Free(x, -9, z)) Set(x, -9, z, K(Lacs, "Tapis"));
        foreach (var z in (int[])[-7, 0, 7]) Set(-13, -3, z, K(Lacs, "Lanterne suspendue"));
    }

    /// <summary>À l'est, l'herboristerie : les plantes du lac, les urnes et la table des remèdes.</summary>
    private void Herbs()
    {
        for (var z = -3; z <= 2; z++)
        {
            Set(14, -9, z, K(Lacs, "Table"));
            if (z is -2 or 1) Set(14, -8, z, K(Lacs, "Bougies"));
            else if (z is 0) Set(14, -8, z, K(Lacs, "Urne"));
        }
        foreach (var z in (int[])[-2, 1]) Set(13, -9, z, K(Lacs, "Tabouret"));
        foreach (var z in (int[])[-9, -8, -7, 7, 8]) Set(13, -9, z, K(Lacs, "Jardinière", East));
        foreach (var z in (int[])[-6, 6]) Set(16, -9, z, K(Lacs, "Tonneau"));
        foreach (var z in (int[])[-8, -5, 4]) Set(16, -9, z, K(Lacs, "Bibliothèque", East));
        foreach (var (x, z) in ((int, int)[])[(12, -10), (12, 10)])
            Set(x, -9, z, K(Mer, "Urne"));
        foreach (var z in (int[])[-7, 0, 7]) Set(13, -3, z, K(Lacs, "Lanterne suspendue"));
    }

    /// <summary>Au sud, le bain des lotus : un bassin où l'on nage, dans le sol de la salle.</summary>
    private void Bath()
    {
        Volume(-6, 6, -14, -10, 11, 15, (_, _, _) => true, (x, y, z) =>
            y == -14 || Math.Abs(x) == 6 || z is 11 or 15 ? K(Lacs, "Mosaïque") : Block.Eau);
        // La margelle affleure ; l'eau s'arrête au niveau du sol.
        Box(-6, 6, -10, -10, 11, 11, K(Lacs, "Frise"));
        Box(-6, 6, -10, -10, 15, 15, K(Lacs, "Frise"));
        foreach (var x in (int[])[-6, 6]) Box(x, x, -10, -10, 11, 15, K(Lacs, "Frise"));
        // Des marches pour en sortir.
        for (var z = 12; z <= 14; z++)
        {
            Set(-5, -11, z, K(Lacs, "Escalier (briques)", West));
            Set(-5, -12, z, K(Lacs, "Briques"));
            Set(-4, -12, z, K(Lacs, "Escalier (briques)", West));
        }
        Set(3, -13, 13, K(Lacs, "Grappe de cristaux"));
        Set(-2, -13, 13, K(Lacs, "Grappe de cristaux"));
        foreach (var x in (int[])[-7, 7])
        {
            Set(x, -9, 11, K(Lacs, "Brasero"));
            Set(x, -9, 13, K(Lacs, "Banc", x > 0 ? East : West));
        }
        Set(0, -3, 13, K(Lacs, "Lanterne suspendue"));
        Set(-9, -3, 10, K(Lacs, "Lanterne suspendue"));
        Set(9, -3, 10, K(Lacs, "Lanterne suspendue"));
    }

    /// <summary>La galerie de verre sous le lac, de la rotonde jusqu'à la crypte de la Mère.</summary>
    private void Tunnel()
    {
        for (var z = StatueZ + 8; z <= -17; z++)
        {
            var rib = z % 5 == 0 || z >= -19;
            for (var x = -3; x <= 3; x++)
            for (var y = -11; y <= -3; y++)
            {
                var a = Math.Abs(x);
                var shell = y <= -10 || a == 3 && y <= -6 || a == 2 && y == -5 || a <= 1 && y == -4;
                var inside = y >= -9 && (a <= 2 && y <= -6 || a <= 1 && y == -5);
                if (inside) Set(x, y, z, Block.Air);
                else if (shell)
                    Set(x, y, z, y <= -10 ? (y == -10 && x == 0 ? (rib ? Block.Glyphe : K(Lacs, "Carrelage")) : K(Lacs, "Grandes dalles"))
                        : rib ? K(Ciel, "Pierre polie") : K(Lacs, "Verre teinté"));
            }
            if (z % 5 == 0)
            {
                Set(0, -5, z, K(Lacs, "Lanterne suspendue"));
                foreach (var x in (int[])[-2, 2]) Box(x, x, MinY, -12, z, z, K(Lacs, "Pilier"));
            }
        }
        // Le passage à travers la muraille de la coupole.
        for (var z = -20; z <= -9; z++)
        for (var x = -2; x <= 2; x++)
        for (var y = -9; y <= (Math.Abs(x) == 2 ? -6 : -5); y++)
            Set(x, y, z, Block.Air);
    }

    private void DomeStairs()
    {
        // Vers le balcon, de chaque côté.
        foreach (var x in (int[])[-12, 11])
        {
            Stairs(x, 1, 1, 0, -1, 7, 2, Lacs, "planches");
            // Le balcon s'ouvre au-dessus des dernières marches.
            for (var z = -4; z <= -2; z++)
            for (var w = 0; w < 2; w++)
                for (var y = 7; y <= 10; y++) if (y > 1 - z) Set(x + w, y, z, Block.Air);
        }
        // Vers les salles sous l'eau : on descend vers le nord, depuis le sud de la grande salle.
        foreach (var x in (int[])[-12, 11])
        {
            Stairs(x, -9, -1, 0, 1, 10, 2, Lacs, "briques");
            // Un garde-corps autour de la trémie.
            for (var z = -1; z <= 7; z++)
            foreach (var side in (int[])[x - 1, x + 2])
                if (z >= 2 && !Free(side, 0, z)) Set(side, 1, z, K(Lacs, "Balustrade"));
        }
    }
}
