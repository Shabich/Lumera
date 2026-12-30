namespace Lumera.Core;

/// <summary>
/// L'intérieur : la grande salle de l'autel (deux niveaux, avec sa galerie), les chambres creusées dans les
/// racines, puis sept salles superposées jusqu'à la neuvième lanterne, la terrasse et les ponts de branches.
/// </summary>
internal static partial class YshaelDrawing
{
    /// <summary>Les coffres : leur place et ce qu'ils gardent.</summary>
    public static readonly (int X, int Y, int Z, (int Item, int Count)[] Loot)[] Chests =
    [
        (2, 65, -7, [(Items.ReliqueYshael, 1), ((int)Block.Lunargent, 6), ((int)Block.Cristal, 4)]),
        (-25, 1, -2, [((int)Block.Lanterne, 6), (Items.Nectar, 4)]),
        (25, 1, -2, [((int)Block.Lunargent, 8), ((int)Block.AmbreBraise, 6)]),
        (-8, 25, -5, [((int)Block.Cristal, 3), (Items.Galette, 4)]),
        (23, 25, 2, [((int)Block.AmbreBraise, 8), (Items.Baie, 6)]),
        (-22, 41, -2, [((int)Block.Lunargent, 3), (Items.Duvet, 5)]),
        (2, 57, -20, [((int)Block.Cristal, 5), (Items.Nectar, 3)]),
        (7, 41, -5, [(Items.Baume, 2), (Items.Rappel, 1)]),
    ];

    private static Block Floor(int x, int y, int z)
    {
        var d = Math.Sqrt(x * x + z * z);
        // Des cernes de bois, comme dans un tronc coupé.
        var ring = ((int)(d + 0.5)) % 4;
        return ring == 0 ? K(Vallees, "Parquet") : ring == 2 ? K(Pres, "Parquet") : K(Vallees, "Planches");
    }

    private static Block Wall(int x, int y, int z)
    {
        var h = y % Tier;
        if (h == 1) return K(Vallees, "Lambris");
        if (h == 7) return K(Canyon, "Frise");
        // Neuf montants de cèdre, dans l'axe des contreforts, entre des panneaux de bois clair.
        if (Ridge(x, z) > 0.8) return K(Vallees, "Rondin");
        return h == 4 && Roll(x, y, z, 30) < 8 ? K(Canyon, "Pierre gravée") : K(Pres, "Planches");
    }

    private static void Hollow(Pen p)
    {
        for (var y = 0; y <= TrunkTop; y++)
        for (var z = -18; z <= 18; z++)
        for (var x = -18; x <= 18; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            var r = Inner(y);
            var floor = y % Tier == 0 && !(y == Tier && d <= 8.5);
            if (d <= r) p.Set(x, y, z, floor ? Floor(x, y, z) : Block.Air);
            else if (d <= r + 1.2 && y > 0) p.Set(x, y, z, Wall(x, y, z));
        }
    }

    /// <summary>Une fenêtre haute garnie de vitrail, au milieu de l'épaisseur du fût.</summary>
    private static void Window(Pen p, int floor, int way)
    {
        var (dx, dz) = way switch { North => (0, -1), East => (1, 0), South => (0, 1), _ => (-1, 0) };
        var from = (int)Inner(floor + 3) - 1;
        for (var d = from; d <= from + 9; d++)
        for (var a = -1; a <= 1; a++)
        for (var y = floor + 2; y <= floor + (a == 0 ? 5 : 4); y++)
        {
            int x = dx * d + (dz != 0 ? a : 0), z = dz * d + (dx != 0 ? a : 0);
            if (p.Get(x, y, z) == TerrainGenerator.ShrinePlan.Keep) continue;
            p.Set(x, y, z, d == from + 3 ? K(Canyon, "Vitre en vitrail") : Block.Air);
        }
    }

    /// <summary>Une porte en plein cintre percée dans le fût, dans l'axe d'une direction cardinale.</summary>
    private static void Passage(Pen p, int floor, int way, int from, int to)
    {
        var (dx, dz) = way switch { North => (0, -1), East => (1, 0), South => (0, 1), _ => (-1, 0) };
        for (var d = from; d <= to; d++)
        for (var a = -2; a <= 2; a++)
        {
            int x = dx * d + (dz != 0 ? a : 0), z = dz * d + (dx != 0 ? a : 0);
            p.Set(x, floor, z, Math.Abs(a) == 2 ? K(Canyon, "Frise") : K(Vallees, "Planches"));
            for (var y = 1; y <= 5; y++)
                if (Math.Abs(a) < 2 && (y < 5 || a == 0)) p.Set(x, floor + y, z, Block.Air);
                else if (!p.Empty(x, floor + y, z)) p.Set(x, floor + y, z, K(Canyon, "Pierre ciselée"));
        }
    }

    private static void Table(Pen p, int x, int y, int z, int family = Vallees)
    {
        p.Set(x, y, z, K(family, "Table"));
        p.Set(x, y + 1, z, K(Canyon, "Bougies"));
    }

    private static void Rooms(Pen p)
    {
        GreatHall(p);
        RootChambers(p);
        // Sept salles, chacune avec ses fenêtres et ses lanternes.
        for (var k = 2; k < Tiers; k++)
        {
            var y = k * Tier;
            var r = (int)Inner(y + 3);
            foreach (var way in (int[])[North, East, West]) Window(p, y, way);
            // Au sud, deux fenêtres seulement : la façade reste un tronc.
            if (k is 5 or 7) Window(p, y, South);
            foreach (var (x, z) in ((int, int)[])[(-2, -1), (2, 1), (-2, 1), (2, -1)])
                p.Lamp(x, y + Tier, z * (r - 3), y + 5);
            foreach (var (x, z) in ((int, int)[])[(-1, -1), (1, 1), (-1, 1), (1, -1)])
                p.Lamp(x * (r - 2), y + Tier, z * 2, y + 4);
        }
        TeaRoom(p, 2 * Tier);
        Library(p, 3 * Tier);
        GameRoom(p, 4 * Tier);
        Dormitory(p, 5 * Tier);
        TailShrine(p, 6 * Tier);
        MoonRoom(p, 7 * Tier);
        NinthLantern(p, 8 * Tier);
    }

    /// <summary>La grande salle : l'autel sur son estrade, neuf lanternes en couronne et les renards qui veillent.</summary>
    private static void GreatHall(Pen p)
    {
        // Le sol : une rosace autour de l'estrade et l'allée de l'entrée.
        for (var z = -15; z <= 15; z++)
        for (var x = -15; x <= 15; x++)
        {
            var d = Math.Sqrt(x * x + (z - AltarZ) * (z - AltarZ));
            if (Math.Sqrt(x * x + z * z) > Inner(0)) continue;
            if (d is >= 7 and < 8.2) p.Set(x, 0, z, K(Canyon, "Mosaïque"));
            else if (d < 7) p.Set(x, 0, z, K(Jungle, "Carrelage"));
            if (Math.Abs(x) <= 2 && z > AltarZ + 4)
                p.Set(x, 0, z, Math.Abs(x) == 2 ? K(Canyon, "Frise") : x == 0 && z % 4 == 0 ? Block.Glyphe : K(Jungle, "Grandes dalles"));
        }
        // L'estrade, deux marches de jaspe, et l'autel.
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
        {
            var a = Math.Max(Math.Abs(x), Math.Abs(z));
            var way = Math.Abs(x) > Math.Abs(z) ? x > 0 ? West : East : z > 0 ? North : South;
            if (a == 4) p.Set(x, 1, AltarZ + z, K(Jungle, "Escalier (pierre polie)", way));
            else if (a < 4) p.Set(x, 1, AltarZ + z, K(Jungle, "Briques"));
            if (a == 3) p.Set(x, 2, AltarZ + z, K(Jungle, "Escalier (pierre polie)", way));
            else if (a < 3) p.Set(x, 2, AltarZ + z, a == 2 ? K(Canyon, "Frise") : K(Canyon, "Mosaïque"));
        }
        p.Set(0, AltarY, AltarZ, Block.AutelYshael);
        foreach (var s in (int[])[-1, 1])
        {
            p.Set(s * 2, 3, AltarZ - 1, K(Canyon, "Bougies"));
            p.Set(s * 2, 3, AltarZ + 2, K(Canyon, "Urne"));
            // Les deux renards gardiens, de part et d'autre de l'allée et au fond.
            SmallFox(p.Set, s * 7, 1, 6, South);
            SmallFox(p.Set, s * 6, 1, -10, South);
        }
        // La couronne des neuf lanternes, suspendue au-dessus de l'autel.
        foreach (var (dx, dz) in Nine)
        {
            int x = (int)Math.Round(dx * 5), z = AltarZ + (int)Math.Round(dz * 5);
            p.Lamp(x, 2 * Tier, z, 9);
        }
        p.Lamp(0, 2 * Tier, AltarZ, 7);
        p.Set(0, 6, AltarZ, K(Canyon, "Grappe de cristaux"));
        // Des piliers de bois sous la galerie, entre lesquels pendent des bannières.
        for (var i = 0; i < 9; i++)
        {
            var (dx, dz) = Nine[i];
            int x = (int)Math.Round(dx * 9), z = (int)Math.Round(dz * 9);
            p.Set(x, 1, z, K(Vallees, "Socle de colonne"));
            for (var y = 2; y < Tier - 1; y++) p.Set(x, y, z, K(Vallees, "Poteau"));
            p.Set(x, Tier - 1, z, K(Canyon, "Chapiteau"));
            // La rambarde de la galerie au-dessus.
        }
        // Le garde-corps autour du vide central.
        for (var z = -10; z <= 10; z++)
        for (var x = -10; x <= 10; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            if (d > 8.5 && d <= 9.7) p.Set(x, Tier + 1, z, K(Vallees, "Clôture"));
        }
        // La galerie : bancs, jarres et lanternes murales.
        for (var i = 0; i < 9; i++)
        {
            var (dx, dz) = Nine[i];
            int x = (int)Math.Round(dx * 13), z = (int)Math.Round(dz * 13);
            if (Math.Abs(x) >= 8 && Math.Abs(z) <= 7) continue;
            p.Set(x, Tier + 1, z, i % 2 == 0 ? K(Canyon, "Urne") : K(Vallees, "Tonneau"));
            p.Lamp(x, 2 * Tier, z, Tier + 5);
        }
        foreach (var s in (int[])[-1, 1])
        {
            p.Lamp(s * 12, 2 * Tier, -6, Tier + 5);
            p.Lamp(s * 12, 2 * Tier, 6, Tier + 5);
            p.Lamp(s * 13, Tier, 2, 5);
        }
        Window(p, Tier, East);
        Window(p, Tier, West);
        Window(p, Tier, North);
    }

    /// <summary>Deux chambres creusées dans les racines : les offrandes à l'ouest, le trésor des ruses à l'est.</summary>
    private static void RootChambers(Pen p)
    {
        foreach (var s in (int[])[-1, 1])
        {
            // La motte de racines qui les abrite.
            p.Ball(s * 23, 0, 0, 9, 10, 8.5, (x, y, z) => y >= 0 && Math.Sqrt(x * x + z * z) > Inner(y) + 1.2 ? Bark(x, y, z) : null);
            for (var z = -4; z <= 4; z++)
            for (var a = 18; a <= 27; a++)
            for (var y = 0; y <= 6; y++)
            {
                var round = Sq(z / 4.6) + Sq((y - 1) / 5.0) + Sq((a - 22.5) / 5.5) <= 1;
                if (y == 0) p.Set(s * a, 0, z, Math.Abs(z) >= 3 ? Block.Mousse : K(Vallees, "Parquet"));
                else if (round) p.Set(s * a, y, z, Block.Air);
            }
            // Des murs et une voûte de bois clair autour du creux.
            var shell = new List<(int X, int Y, int Z)>();
            for (var z = -6; z <= 6; z++)
            for (var a = 16; a <= 29; a++)
            for (var y = 1; y <= 7; y++)
            {
                if (p.Get(s * a, y, z) == (ushort)Block.Air) continue;
                if (p.Get(s * a - 1, y, z) == (ushort)Block.Air || p.Get(s * a + 1, y, z) == (ushort)Block.Air || p.Get(s * a, y - 1, z) == (ushort)Block.Air ||
                    p.Get(s * a, y, z - 1) == (ushort)Block.Air || p.Get(s * a, y, z + 1) == (ushort)Block.Air)
                    shell.Add((s * a, y, z));
            }
            foreach (var (x, y, z) in shell) p.Set(x, y, z, z % 4 == 0 ? K(Vallees, "Rondin") : y == 1 ? K(Vallees, "Lambris") : K(Pres, "Planches"));
            Passage(p, 0, s > 0 ? East : West, 14, 19);
            p.Lamp(s * 22, 6, 0, 4);
            p.Set(s * 26, 1, 0, K(Vallees, "Table"));
            p.Set(s * 26, 2, 0, K(Canyon, "Bougies"));
        }
        // Les offrandes : jarres, paniers, coussins.
        foreach (var (a, z, piece) in ((int, int, string)[])[(20, -3, "Tonneau"), (21, -3, "Caisse"), (20, 3, "Urne"), (22, 3, "Urne"), (24, 2, "Coussin"), (24, -2, "Coussin")])
            p.Set(-a, 1, z, K(Canyon, piece));
        // Le trésor : cristaux et pierres qui luisent.
        foreach (var (a, z) in ((int, int)[])[(20, -3), (20, 3), (25, 2), (23, -3)])
            p.Set(a, 1, z, K(Canyon, "Grappe de cristaux"));
        p.Set(22, 1, 3, Block.Lunargent);
        p.Set(22, 2, 3, K(Canyon, "Bougies"));
    }

    private static void TeaRoom(Pen p, int y)
    {
        // Le foyer central et ses coussins.
        for (var z = -2; z <= 2; z++)
        for (var x = -2; x <= 2; x++)
            p.Set(x, y, z, K(Jungle, "Carrelage"));
        p.Set(0, y + 1, 0, K(Canyon, "Brasero"));
        foreach (var (x, z) in ((int, int)[])[(-2, -5), (2, -5), (-2, 6), (2, 6)])
        {
            Table(p, x, y + 1, z);
            foreach (var d in (int[])[-1, 1]) p.Set(x + d, y + 1, z, K(Canyon, "Coussin"));
        }
        foreach (var s in (int[])[-1, 1])
        {
            p.Set(s * 8, y + 1, -8, K(Vallees, "Tonneau"));
            p.Set(s * 8, y + 2, -8, K(Canyon, "Urne"));
            p.Set(s * 8, y + 1, 8, K(Pres, "Jardinière", s > 0 ? West : East));
        }
        SmallFox(p.Set, 0, y + 1, -10, South);
        // Des paravents ajourés isolent l'alcôve du renard, et ses étagères à bols.
        foreach (var s in (int[])[-1, 1])
        {
            for (var a = 4; a <= 6; a++)
            for (var h = 1; h <= 3; h++)
                p.Set(s * a, y + h, -8, K(Vallees, "Treillis"));
            p.Set(s * 2, y + 1, -10, K(Vallees, "Bibliothèque"));
            p.Set(s * 2, y + 2, -10, K(Canyon, "Urne"));
        }
    }

    private static void Library(Pen p, int y)
    {
        var r = Inner(y + 2);
        for (var z = -12; z <= 12; z++)
        for (var x = -12; x <= 12; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            // Des rayonnages tout autour, sauf devant les fenêtres et la porte du pont.
            if (d > r - 1 || d <= r - 2.1 || Math.Abs(x) <= 2 || Math.Abs(z) <= 2) continue;
            var way = Math.Abs(x) > Math.Abs(z) ? x > 0 ? East : West : z > 0 ? South : North;
            // Le dos au mur : une bibliothèque est dessinée dos au nord.
            for (var k = 1; k <= 3; k++) p.Set(x, y + k, z, K(Vallees, "Bibliothèque", way));
        }
        Table(p, 0, y + 1, -5);
        Table(p, 1, y + 1, -5);
        p.Set(0, y + 1, -4, K(Vallees, "Chaise", South));
        p.Set(-1, y + 1, -8, K(Canyon, "Stèle gravée", North));
        for (var z = -2; z <= 3; z++)
        for (var x = -2; x <= 2; x++)
            p.Set(x, y + 1, z, K(Canyon, "Tapis"));
    }

    private static void GameRoom(Pen p, int y)
    {
        // La grande table des paris : la chance sous toutes ses formes.
        for (var z = -1; z <= 1; z++)
        for (var x = -1; x <= 1; x++)
            p.Set(x, y + 1, z, K(Vallees, "Table"));
        p.Set(0, y + 2, 0, K(Canyon, "Grappe de cristaux"));
        p.Set(-1, y + 2, 1, K(Canyon, "Bougies"));
        p.Set(1, y + 2, -1, K(Canyon, "Bougies"));
        foreach (var (x, z) in ((int, int)[])[(-2, 0), (2, 0), (0, -2), (0, 2)])
            p.Set(x, y + 1, z, K(Vallees, "Tabouret"));
        // La roue de la fortune, en mosaïque sur le mur du fond.
        for (var dy = -3; dy <= 3; dy++)
        for (var dx = -3; dx <= 3; dx++)
        {
            var d = dx * dx + dy * dy;
            if (d > 11) continue;
            var block = d == 0 ? Block.AmbreBraise : d > 5 ? K(Canyon, "Frise") : dx == 0 || dy == 0 ? K(Ciel, "Pierre polie")
                : (dx > 0) == (dy > 0) ? K(Canyon, "Mosaïque") : K(Jungle, "Mosaïque");
            p.Set(dx, y + 4 + dy, -(int)Inner(y + 4) - 1, block);
        }
        foreach (var (x, z) in ((int, int)[])[(-7, -5), (-7, 5), (7, 5), (6, -6), (-5, 7)])
            p.Set(x, y + 1, z, K(Vallees, (x + z) % 2 == 0 ? "Tonneau" : "Caisse"));
    }

    private static void Dormitory(Pen p, int y)
    {
        // Les couchettes des pèlerins, le long des murs.
        foreach (var (x, z) in ((int, int)[])[(-3, -8), (0, -8), (3, -8), (-3, 7), (0, 7), (3, 7)])
        {
            p.Set(x, y + 1, z, Block.Lit);
            p.Set(x + 1, y + 1, z, K(Vallees, "Caisse"));
        }
        for (var z = -3; z <= 3; z++)
        for (var x = -2; x <= 2; x++)
            p.Set(x, y + 1, z, K((x + z) % 2 == 0 ? Canyon : Jungle, "Tapis"));
        p.Set(-8, y + 1, 4, K(Canyon, "Vasque"));
        p.Set(8, y + 1, 4, K(Pres, "Jardinière", West));
    }

    private static void TailShrine(Pen p, int y)
    {
        // Neuf stèles en couronne, une par queue, autour d'un renard.
        foreach (var (dx, dz) in Nine)
        {
            int x = (int)Math.Round(dx * 7), z = (int)Math.Round(dz * 7);
            if (Math.Abs(x) >= 3 && Math.Abs(x) <= 7 && Math.Abs(z) <= 5) continue;
            p.Set(x, y + 1, z, K(Canyon, "Stèle gravée", Math.Abs(dx) > Math.Abs(dz) ? East : North));
        }
        for (var z = -2; z <= 2; z++)
        for (var x = -2; x <= 2; x++)
            p.Set(x, y, z, x * x + z * z <= 2 ? Block.Glyphe : K(Canyon, "Mosaïque"));
        SmallFox(p.Set, 0, y + 1, 0, South);
        foreach (var (x, z) in ((int, int)[])[(-2, 1), (2, 1), (0, 2)])
            p.Set(x, y + 1, z, K(Canyon, "Bougies"));
        foreach (var s in (int[])[-1, 1])
        for (var k = 4; k <= 5; k++)
        {
            p.Set(s * 4, y + k, -(int)Inner(y + 4), K(Canyon, "Bannière", North));
        }
    }

    private static void MoonRoom(Pen p, int y)
    {
        // Le ciel de la chance : une carte de la lune au sol et une lunette.
        for (var z = -6; z <= 6; z++)
        for (var x = -3; x <= 3; x++)
        {
            var d = x * x + z * z;
            if (d <= 10) p.Set(x, y, z, (x - 1) * (x - 1) + z * z <= 5 ? K(Brume, "Pierre polie") : K(Ciel, "Pierre polie"));
        }
        p.Set(0, y + 1, 0, K(Brume, "Socle de colonne"));
        p.Set(0, y + 2, 0, K(Canyon, "Grappe de cristaux"));
        foreach (var (x, z) in ((int, int)[])[(-7, -3), (7, 3), (-5, 6), (6, -5)])
        {
            p.Set(x, y + 1, z, K(Vallees, "Banc", x > 0 ? East : West));
            p.Set(x, y + 4, z, Block.Cristal);
            p.Set(x, y + 5, z, K(Vallees, "Treillis"));
            p.Set(x, y + 6, z, K(Vallees, "Treillis"));
            p.Set(x, y + 7, z, K(Vallees, "Treillis"));
        }
    }

    /// <summary>La chambre de la neuvième lanterne, au sommet du creux : la plus grande, et la relique.</summary>
    private static void NinthLantern(Pen p, int y)
    {
        GreatLantern(p, 0, y + 7, 0, 5);
        for (var z = -3; z <= 3; z++)
        for (var x = -3; x <= 3; x++)
            if (x * x + z * z <= 10) p.Set(x, y, z, x * x + z * z <= 2 ? Block.Glyphe : K(Canyon, "Mosaïque"));
        SmallFox(p.Set, -1, y + 1, -7, South);
        p.Set(2, y + 1, -6, K(Canyon, "Bougies"));
        p.Set(3, y + 1, -7, K(Canyon, "Urne"));
    }

    /// <summary>La terrasse de la renarde : la porte passe dessous, on y monte par la galerie.</summary>
    private static void Terrace(Pen p)
    {
        for (var z = 12; z <= 33; z++)
        for (var x = -14; x <= 14; x++)
        {
            var a = Math.Abs(x);
            if (Math.Sqrt(x * x + z * z) <= Inner(1) + 0.5) continue;
            // Les angles de devant s'arrondissent.
            if (z > 27 && Sq(a - 8) + Sq(z - 27) > 40 && a > 8) continue;
            for (var y = 0; y <= Tier; y++)
                p.Set(x, y, z, y == Tier ? (a >= 13 || z == 33 ? K(Canyon, "Frise") : (x + z) % 2 == 0 ? K(Vallees, "Grandes dalles") : K(Vallees, "Pierre polie"))
                    : y == Tier - 1 ? K(Canyon, "Frise") : a >= 12 && z % 4 == 0 ? Block.TroncVoute : Roll(x, y, z, 31) < 12 ? K(Jungle, "Briques moussues") : K(Jungle, "Briques"));
            // Le garde-corps.
            if ((a >= 13 && z > 17) || z == 33 || (z > 27 && a > 8 && Sq(a - 7) + Sq(z - 27) > 36))
                p.Set(x, Tier + 1, z, K(Vallees, "Balustrade"));
        }
        foreach (var s in (int[])[-1, 1])
        {
            p.Set(s * 12, Tier + 1, 30, K(Vallees, "Socle de colonne"));
            p.Set(s * 12, Tier + 2, 30, K(Canyon, "Brasero"));
        }

        // Le porche et le couloir, jusqu'à la grande salle.
        for (var z = 12; z <= 34; z++)
        for (var x = -4; x <= 4; x++)
        {
            var a = Math.Abs(x);
            if (z <= 33) p.Set(x, 0, z, a == 3 ? K(Canyon, "Frise") : x == 0 && z % 4 == 0 ? Block.Glyphe : K(Jungle, "Grandes dalles"));
            for (var y = 1; y <= 6; y++)
                if (a <= 2 && (y <= 4 || a <= 1 && y == 5) && z <= 33) p.Set(x, y, z, Block.Air);
                else if (a <= 3 && z is <= 33 and >= 16) p.Set(x, y, z, y == 6 ? K(Canyon, "Frise") : K(Vallees, "Briques"));
        }
        // Les montants rouges de la porte et son linteau.
        foreach (var s in (int[])[-1, 1])
        {
            for (var y = 1; y <= 6; y++) p.Set(s * 4, y, 34, K(Canyon, "Rondin"));
            p.Set(s * 3, 4, 34, K(Canyon, "Lanterne suspendue"));
            p.Set(s * 3, 5, 34, K(Canyon, "Poutre", 0));
            p.Lamp(s * 2, 6, 24, 4);
        }
        for (var x = -5; x <= 5; x++) p.Set(x, 6, 34, K(Canyon, "Rondin"));
        for (var x = -6; x <= 6; x++) p.Set(x, 7, 34, K(Canyon, "Dalle (tuiles)", Math.Abs(x) == 6 ? 1 : 0));

        // Depuis la galerie, deux portes vers la terrasse.
        foreach (var s in (int[])[-1, 1])
        for (var z = 7; z <= 22; z++)
        for (var x = 9; x <= 11; x++)
        {
            if (Math.Sqrt(x * x + z * z) <= Inner(Tier + 1) - 1) continue;
            p.Set(s * x, Tier, z, K(Vallees, "Planches"));
            for (var y = Tier + 1; y <= Tier + (x == 10 ? 5 : 4); y++) p.Set(s * x, y, z, Block.Air);
        }
    }

    /// <summary>Les ponts de branches et leurs pavillons : à l'est au 4e niveau, à l'ouest au 6e, au nord au 8e.</summary>
    private static void Bridges(Pen p)
    {
        foreach (var (level, way, family) in ((int, int, int)[])[(3, East, Canyon), (5, West, Canyon), (7, North, Canyon)])
        {
            var y = level * Tier;
            var (dx, dz) = way switch { North => (0, -1), East => (1, 0), _ => (-1, 0) };
            var end = (int)Outer(y) + 8;
            (int X, int Z) At(int d, int a) => (dx * d + (dz != 0 ? a : 0), dz * d + (dx != 0 ? a : 0));
            // La branche qui porte le tout.
            p.Limb((dx * (Outer(y) - 3), y - 11, dz * (Outer(y) - 3)), (dx * (end - 1), y - 2.2, dz * (end - 1)), 3, 1.7, Limb);
            var from = (int)Inner(y + 1) - 1;
            Passage(p, y, way, from, (int)Outer(y) + 2);
            for (var d = (int)Outer(y) + 1; d <= end - 3; d++)
            for (var a = -2; a <= 2; a++)
            {
                var (x, z) = At(d, a);
                p.Set(x, y, z, Math.Abs(a) == 2 ? Block.TroncSombre : K(Vallees, "Planches"));
                for (var k = 1; k <= 4; k++) p.Set(x, y + k, z, Block.Air);
                if (Math.Abs(a) != 2) continue;
                p.Set(x, y + 1, z, K(family, "Clôture"));
                if (d % 3 == 0)
                {
                    p.Set(x, y + 2, z, K(family, "Clôture"));
                    p.Set(x, y + 3, z, K(family, "Lanterne suspendue"));
                    p.Set(x, y + 4, z, K(family, "Dalle (tuiles)"));
                }
            }
            // Le pavillon.
            var (cx, cz) = At(end, 0);
            for (var z = -3; z <= 3; z++)
            for (var x = -3; x <= 3; x++)
            {
                var edge = Math.Max(Math.Abs(x), Math.Abs(z)) == 3;
                p.Set(cx + x, y, cz + z, edge ? Block.TroncSombre : K(Vallees, "Parquet"));
                for (var k = 1; k <= 4; k++) p.Set(cx + x, y + k, cz + z, Block.Air);
                p.Set(cx + x, y - 1, cz + z, edge ? K(family, "Frise") : Block.TroncVoute);
                // Le garde-corps, ouvert côté pont.
                var inward = x * -dx + z * -dz == 3 && Math.Abs(x * dz + z * dx) <= 1;
                if (edge && !inward) p.Set(cx + x, y + 1, cz + z, K(family, "Clôture"));
                if (Math.Abs(x) == 3 && Math.Abs(z) == 3)
                    for (var k = 1; k <= 4; k++) p.Set(cx + x, y + k, cz + z, K(family, "Rondin"));
            }
            // Le plafond du pavillon, qui porte la toiture.
            for (var k = 0; k < 3; k++)
                p.Fill(cx - (2 - k), cx + (2 - k), y + 5 + k, y + 5 + k, cz - (2 - k), cz + (2 - k), Block.Planches);
            var roof = new Architect(p.Set, family, cx, 0, cz);
            roof.HipRoof(y + 5, 2, ridge: "Dalle (tuiles)");
            p.Set(cx, y + 4, cz, K(family, "Lanterne suspendue"));
            // Le renard du pavillon regarde vers le pont.
            var (fx, fz) = At(end + 1, 0);
            SmallFox(p.Set, fx, y + 1, fz, way == East ? West : way == West ? East : South);
        }
    }

    /// <summary>Huit volées d'escalier droites, d'un côté puis de l'autre, de la salle de l'autel au sommet.</summary>
    private static void Stairs(Pen p)
    {
        for (var k = 0; k < Tiers - 1; k++)
        {
            var side = k % 2 == 0 ? -1 : 1;
            var near = k == 0 ? 10 : k == 1 ? 9 : 4;
            var (start, step, high) = k % 2 == 0 ? (-4, 1, South) : (4, -1, North);
            var y = k * Tier;
            for (var i = 0; i < Tier; i++)
            {
                var z = start + step * i;
                for (var a = 0; a < 3; a++)
                {
                    var x = side * (near + a);
                    // La trémie au-dessus de la volée.
                    for (var h = y + i + 2; h <= Math.Min(TrunkTop - 1, y + i + 5); h++) p.Set(x, h, z, Block.Air);
                    if (i < Tier - 1) p.Set(x, y + Tier, z, Block.Air);
                    p.Set(x, y + 1 + i, z, K(Vallees, "Escalier (planches)", high));
                    if (i > 0) p.Set(x, y + i, z, K(Vallees, "Escalier (planches)", (high + 2) % 4 + 4));
                }
                // La rampe, côté salle.
                if (i < Tier - 2) p.Set(side * (near - 1), y + Tier + 1, z, K(Vallees, "Clôture"));
            }
            // Au pied et en haut, la place est nette.
            for (var a = 0; a < 3; a++)
            foreach (var z in (int[])[start - step, start + step * Tier])
            {
                var foot = z == start - step;
                var level = foot ? y : y + Tier;
                p.Set(side * (near + a), level, z, K(Vallees, "Planches"));
                for (var h = 1; h <= 4; h++) p.Set(side * (near + a), level + h, z, Block.Air);
            }
        }
    }
}
