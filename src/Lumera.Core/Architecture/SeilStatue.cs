namespace Lumera.Core;

/// <summary>
/// La déesse ailée et la grande roue à voiles. L'unité de la statue est la hauteur de sa tête (6 blocs) :
/// 7 têtes et demie de haut, épaules de deux têtes, mains de trois quarts de tête, doigts à mi-cuisse.
/// </summary>
internal sealed partial class SeilDesign
{
    /// <summary>La hauteur d'une tête.</summary>
    private const int Head = 6;
    /// <summary>La plante de ses pieds, sur le socle du toit.</summary>
    private const int Sole = RoofY + 3;
    private const int StatueZ = -9;
    public const int WheelY = 44, WheelZ = -20, WheelRadius = 31;

    private static Block Marble(int x, int y, int z) => K(Ciel, "Pierre polie");

    private static Block Robe(int x, int y, int z) => K(Brume, "Pierre polie");

    private static Block Gold => K(Canyon, "Frise");

    private static Block Hair => K(Vallees, "Lambris");

    /// <summary>Un membre : un fuseau arrondi d'un point à un autre.</summary>
    private void Limb((double X, double Y, double Z) a, (double X, double Y, double Z) b, double ra, double rb, Func<int, int, int, double, Block> block)
    {
        var most = Math.Max(ra, rb) + 1;
        double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, length = dx * dx + dy * dy + dz * dz;
        for (var y = (int)(Math.Min(a.Y, b.Y) - most); y <= (int)(Math.Max(a.Y, b.Y) + most); y++)
        for (var z = (int)Math.Floor(Math.Min(a.Z, b.Z) - most); z <= (int)(Math.Max(a.Z, b.Z) + most); z++)
        for (var x = (int)Math.Floor(Math.Min(a.X, b.X) - most); x <= (int)(Math.Max(a.X, b.X) + most); x++)
        {
            var t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy + (z - a.Z) * dz) / length, 0, 1);
            var r = ra + (rb - ra) * t;
            if (Sq(x - a.X - dx * t) + Sq(y - a.Y - dy * t) + Sq(z - a.Z - dz * t) <= r * r)
                Set(x, y, z, block(x, y, z, t));
        }
    }

    private void Statue()
    {
        // Le socle, sur le toit.
        for (var y = RoofY + 1; y < Sole; y++)
        for (var z = StatueZ - 6; z <= StatueZ + 6; z++)
        for (var x = -9; x <= 9; x++)
        {
            var half = y == RoofY + 1 ? 9 : 8;
            if (Math.Abs(x) > half || Math.Abs(z - StatueZ) > half - 3 || Math.Abs(x) + Math.Abs(z - StatueZ) > half + 2) continue;
            Set(x, y, z, y == Sole - 1 ? Gold : (x + z + 40) % 4 == 0 ? K(Ciel, "Pierre gravée") : K(Ciel, "Grandes dalles"));
        }
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 8, Sole, StatueZ + 4, K(Canyon, "Brasero"));
            Set(s * 8, Sole, StatueZ - 4, K(Canyon, "Grappe de cristaux"));
        }

        _carving = true;
        Wings();
        Gown();
        Chest();
        Arms();
        Face();
        _carving = false;
        Ribbon();
    }

    /// <summary>La robe, des pieds à la taille (trois têtes trois quarts), gonflée par le vent vers l'est.</summary>
    private void Gown()
    {
        const int Waist = 4 * Head + 3;
        for (var h = 0; h <= Waist; h++)
        {
            var t = h / (double)Waist;
            // La demi-largeur : ample en bas, resserrée aux genoux, les hanches puis la taille fine.
            var wide = h < 12 ? 7.2 - h * 0.25 : h < 22 ? 4.2 + (h - 12) * 0.05 : 4.7 - (h - 22) * 0.3;
            var deep = h < 12 ? 5.0 - h * 0.18 : 2.9 - (h > 22 ? (h - 22) * 0.12 : 0);
            var drift = Sq(1 - t) * 3.5;
            for (var z = -8; z <= 8; z++)
            for (var x = -12; x <= 12; x++)
            {
                // La traîne ne s'envole que d'un côté.
                var u = x > 0 ? x / (wide + drift) : x / wide;
                var v = (z + (x > 0 ? x * 0.12 : 0)) / deep;
                if (u * u + v * v > 1.05) continue;
                var fold = h < 20 && (x + 20 + h / 7) % 4 == 0 && v > 0.3;
                Set(x, Sole + h, StatueZ + z, h == 0 ? Gold : h == 2 ? Gold : fold ? K(Brume, "Briques") : Robe(x, h, z));
            }
        }
        // La jambe droite avance sous l'étoffe.
        Limb((-1.6, Sole + 21, StatueZ + 1.2), (-2.6, Sole + 11, StatueZ + 3.2), 1.9, 1.5, (x, y, z, _) => Robe(x, y, z));
        Limb((-2.6, Sole + 11, StatueZ + 3.2), (-2.4, Sole + 2, StatueZ + 4), 1.5, 1.1, (x, y, z, _) => Robe(x, y, z));
        // Les pieds nus, d'une tête de long.
        foreach (var s in (int[])[-1, 1])
        for (var k = 0; k < Head - 1; k++)
        {
            var z = StatueZ + 2 + k + (s < 0 ? 1 : 0);
            Set(s * 2, Sole, z, k == 4 ? K(Ciel, "Dalle (pierre polie)") : K(Ciel, "Pierre polie"));
            Set(s * 3, Sole, z, k >= 3 ? K(Ciel, "Dalle (pierre polie)") : K(Ciel, "Pierre polie"));
        }
    }

    private void Chest()
    {
        const int Waist = 4 * Head + 3, Shoulder = 6 * Head;
        for (var h = Waist; h <= Shoulder; h++)
        {
            var t = (h - Waist) / (double)(Shoulder - Waist);
            var wide = h >= Shoulder - 1 ? 4.6 - (h - Shoulder + 1) * 0.8 : 3.0 + t * 2.0;
            var deep = 2.0 + (t is > 0.35 and < 0.8 ? 0.8 : 0.2);
            for (var z = -4; z <= 4; z++)
            for (var x = -6; x <= 6; x++)
            {
                if (Sq(x / wide) + Sq(z / deep) > 1.08) continue;
                var collar = h > Waist + 4 && Math.Abs(Math.Abs(x) - (h - Waist - 4) * 0.6) < 0.6 && z > 0;
                Set(x, Sole + h, StatueZ + z, h <= Waist + 1 ? Gold : collar ? Gold : Robe(x, h, z));
            }
        }
        // La broche d'ambre à la ceinture, et le cou.
        Set(0, Sole + Waist + 1, StatueZ + 3, Block.AmbreBraise);
        Limb((0, Sole + Shoulder, StatueZ), (0, Sole + Shoulder + 3, StatueZ + 0.3), 1.45, 1.3, (x, y, z, _) => Marble(x, y, z));
        foreach (var x in (int[])[-1, 0, 1]) Set(x, Sole + Shoulder, StatueZ + 2, Gold);
    }

    /// <summary>
    /// Bras d'une tête et demie, avant-bras d'un peu plus d'une tête : la main droite levée dans le vent,
    /// la gauche ouverte vers le voyageur, à hauteur de cuisse.
    /// </summary>
    private void Arms()
    {
        const int Y = Sole + 6 * Head - 1;
        var z = StatueZ;
        foreach (var s in (int[])[-1, 1])
            Limb((s * 3.4, Y, z), (s * 5, Y - 0.3, z + 0.5), 1.7, 1.7, (x, y, q, _) => Robe(x, y, q));
        // Droit (à l'ouest) : le coude dehors, la main au-dessus de l'épaule, devant les ailes, et la lampe du vent.
        // Des manches bleues, qui se détachent sur le blanc des ailes, et un large bracelet d'or.
        Limb((-5, Y - 0.3, z + 0.5), (-11, Y - 1, z + 5), 1.75, 1.45, (x, y, q, _) => Robe(x, y, q));
        Limb((-11, Y - 1, z + 5), (-12, Y + 6, z + 6), 1.45, 1.0, (x, y, q, t) => t > 0.78 ? Gold : t > 0.55 ? Marble(x, y, q) : Robe(x, y, q));
        Hand(-13, Y + 6, z + 6, up: true);
        Set(-12, Y + 10, z + 6, Gold);
        Set(-12, Y + 11, z + 6, Block.AmbreBraise);
        Set(-12, Y + 12, z + 6, K(Canyon, "Grappe de cristaux"));
        // Gauche : le long du corps, l'avant-bras tendu vers le voyageur.
        Limb((5, Y - 0.3, z + 0.5), (8.5, Y - 7.5, z + 2), 1.75, 1.45, (x, y, q, _) => Robe(x, y, q));
        Limb((8.5, Y - 7.5, z + 2), (9.5, Y - 11, z + 8), 1.45, 1.0, (x, y, q, t) => t > 0.78 ? Gold : t > 0.55 ? Marble(x, y, q) : Robe(x, y, q));
        Hand(10, Y - 12, z + 8, up: false);
    }

    /// <summary>Une main de trois quarts de tête : paume de deux blocs, quatre doigts fins et le pouce.</summary>
    private void Hand(int x, int y, int z, bool up)
    {
        var skin = K(Ciel, "Pierre polie");
        var fine = K(Ciel, "Colonnette");
        if (up)
        {
            Box(x, x + 1, y, y + 1, z, z, skin);
            Set(x, y + 2, z, skin);
            Set(x + 1, y + 2, z, skin);
            Set(x, y + 3, z, fine);
            Set(x + 1, y + 3, z, K(Ciel, "Dalle (pierre polie)"));
            Set(x + 2, y + 1, z, K(Ciel, "Dalle (pierre polie)"));
        }
        else
        {
            var s = x > 0 ? 1 : -1;
            Box(x, x + s, y, y, z, z + 1, skin);
            Set(x, y - 1, z + 2, skin);
            Set(x + s, y - 1, z + 2, skin);
            Set(x, y - 2, z + 2, fine);
            Set(x + s, y - 2, z + 2, fine);
            Set(x - s, y, z + 1, K(Ciel, "Dalle (pierre polie)"));
        }
    }

    /// <summary>
    /// Le visage : un ovale de cinq blocs de large sur six, les yeux mi-clos sous l'arcade (de petites ombres),
    /// le nez droit, la bouche close. Les cheveux s'envolent derrière, vers l'est.
    /// </summary>
    private void Face()
    {
        const int Chin = Sole + 45 - Head;
        var z = StatueZ + 1;
        // Le crâne, rang par rang : demi-largeur et profondeur avant.
        ReadOnlySpan<(int Half, int Front)> rows = [(1, 1), (2, 1), (2, 2), (2, 2), (2, 2), (2, 1)];
        for (var r = 0; r < Head; r++)
        {
            var (half, front) = rows[r];
            for (var x = -half; x <= half; x++)
            for (var q = -3; q <= front; q++)
            {
                if (Math.Abs(x) == half && (q == front && half == 2 || q == -3) && r != 4) continue;
                Set(x, Chin + r, z + q, Marble(x, r, q) == K(Ciel, "Petites briques") && q < 0 ? K(Ciel, "Petites briques") : K(Ciel, "Pierre polie"));
            }
        }
        var f = z + 2;
        // Menton et mâchoire arrondis.
        Set(-2, Chin + 1, f - 1, Stairs(Ciel, "pierre polie", East, true));
        Set(2, Chin + 1, f - 1, Stairs(Ciel, "pierre polie", West, true));
        Set(0, Chin, f - 1, Stairs(Ciel, "pierre polie", North, true));
        // La bouche : une fine lèvre.
        Set(0, Chin + 1, f, Stairs(Ciel, "pierre polie", North, true));
        Set(-1, Chin + 1, f, Stairs(Ciel, "pierre polie", North));
        Set(1, Chin + 1, f, Stairs(Ciel, "pierre polie", North));
        // Les yeux mi-clos : une fine ombre sous la paupière, pas de grands yeux.
        foreach (var x in (int[])[-1, 1]) Set(x, Chin + 3, f, K(Ciel, "Dalle (pierre polie)", 1));
        foreach (var x in (int[])[-1, 1]) Set(x, Chin + 3, f - 1, K(Brume, "Pierre polie"));
        foreach (var x in (int[])[-2, 0, 2]) Set(x, Chin + 3, f, K(Ciel, "Pierre polie"));
        // Le nez droit.
        Set(0, Chin + 2, f + 1, Stairs(Ciel, "pierre polie", North));
        // L'arcade des sourcils.
        for (var x = -2; x <= 2; x++) Set(x, Chin + 4, f, K(Ciel, "Pierre polie"));
        foreach (var x in (int[])[-1, 1]) Set(x, Chin + 4, f + 1, K(Ciel, "Dalle (pierre polie)", 1));

        // La chevelure : un casque, une raie, des mèches sur les côtés et la longue vague au vent.
        for (var y = Chin + 1; y <= Chin + Head; y++)
        for (var q = -4; q <= 1; q++)
        for (var x = -3; x <= 3; x++)
        {
            var cap = y == Chin + Head && Math.Abs(x) <= 2 && q >= -3;
            var back = q <= -3 && Math.Abs(x) <= 3 && y < Chin + Head;
            var side = Math.Abs(x) == 3 && q <= 0 && y is > Chin + 1 and < Chin + Head;
            if (cap || back || side) Set(x, y, z + q, Hair);
        }
        foreach (var x in (int[])[-2, 2]) Set(x, Chin + 5, f, Hair);
        // La longue mèche que le vent emporte : derrière l'épaule, en retombant.
        Limb((1, Chin + 4, z - 3), (6, Chin + 1, z - 4), 2.2, 1.7, (_, _, _, _) => Hair);
        Limb((6, Chin + 1, z - 4), (9, Chin - 4, z - 4), 1.7, 0.8, (_, _, _, _) => Hair);
        Limb((0, Chin + 2, z - 4), (3, Chin - 8, z - 5), 2.4, 1.0, (_, _, _, _) => Hair);
        // Le diadème et sa grande gemme.
        for (var x = -2; x <= 2; x++) Set(x, Chin + 5, f, Gold);
        Set(0, Chin + 5, f, Block.AmbreBraise);
        Set(0, Chin + 6, f - 1, Gold);
        Set(0, Chin + 7, f - 1, K(Canyon, "Grappe de cristaux"));
        foreach (var x in (int[])[-2, 2]) Set(x, Chin + 6, f - 1, K(Canyon, "Stalagmite"));
    }

    /// <summary>Une plume : une lame plate, fine au départ, ronde au bout.</summary>
    private void Feather(int side, double x0, double y0, double x1, double y1, int z, double width, Block body, Block tip)
    {
        double dx = x1 - x0, dy = y1 - y0, length = dx * dx + dy * dy;
        for (var y = (int)Math.Floor(Math.Min(y0, y1) - width); y <= (int)(Math.Max(y0, y1) + width); y++)
        for (var x = (int)Math.Floor(Math.Min(x0, x1) - width); x <= (int)(Math.Max(x0, x1) + width); x++)
        {
            var t = Math.Clamp(((x - x0) * dx + (y - y0) * dy) / length, 0, 1);
            var r = width * (t > 0.8 ? 1 - (t - 0.8) * 2 : 0.7 + t * 0.4);
            if (Sq(x - x0 - dx * t) + Sq(y - y0 - dy * t) > r * r) continue;
            Set(side * x, y, z, t > 0.86 ? tip : body);
        }
    }

    /// <summary>Les ailes : le bord d'attaque monte très haut, les longues plumes retombent en éventail.</summary>
    private void Wings()
    {
        const int Back = StatueZ - 5;
        const int Root = Sole + 33;
        var white = K(Ciel, "Pierre polie");
        var shade = K(Ciel, "Grandes dalles");
        var edge = K(Ciel, "Pierre ciselée");
        foreach (var s in (int[])[-1, 1])
        {
            // L'os de l'aile : épaule, coude, poignet, pointe.
            ReadOnlySpan<(double X, double Y)> bone = [(3, Root), (10, Root + 11), (19, Root + 18), (29, Root + 17)];
            // Les rémiges, de la pointe vers l'épaule : longues et serrées, une sur deux en retrait.
            const int Count = 13;
            for (var i = 0; i < Count; i++)
            {
                var u = i / (double)(Count - 1) * 2.9;
                var k = Math.Min(2, (int)u);
                var v = u - k;
                var (x0, y0) = (bone[k].X + (bone[k + 1].X - bone[k].X) * v, bone[k].Y + (bone[k + 1].Y - bone[k].Y) * v);
                // En haut les plumes filent vers l'extérieur ; près du corps elles tombent droit.
                var (ex, ey) = i switch
                {
                    12 => (34.0, Root + 20.0), 11 => (34, Root + 13), 10 => (32, Root + 6), 9 => (30, Root),
                    8 => (27, Root - 5), 7 => (23, Root - 9), 6 => (20, Root - 12), 5 => (17, Root - 14),
                    4 => (14, Root - 15), 3 => (11, Root - 15), 2 => (9, Root - 13), 1 => (7, Root - 10), _ => (5, Root - 7),
                };
                Feather(s, x0, y0, ex, ey, Back - i % 2, 1.75, i % 2 == 0 ? white : shade, edge);
            }
            // Les couvertures : un rang de plumes courtes, devant.
            for (var i = 0; i < 11; i++)
            {
                var u = i / 10.0 * 2.8;
                var k = Math.Min(2, (int)u);
                var v = u - k;
                var (x0, y0) = (bone[k].X + (bone[k + 1].X - bone[k].X) * v, bone[k].Y + (bone[k + 1].Y - bone[k].Y) * v);
                Feather(s, x0, y0, x0 + 2 + i * 0.3, y0 - 9 + i * 0.3, Back + 1, 1.3, i % 2 == 0 ? shade : white, edge);
            }
            for (var k = 0; k < 3; k++)
                Limb((s * bone[k].X, bone[k].Y, Back + 1), (s * bone[k + 1].X, bone[k + 1].Y, Back + 1), 1.6 - k * 0.25, 1.35 - k * 0.25,
                    (_, _, _, _) => white);
        }
    }

    /// <summary>Le voile de Séïl : deux longs rubans bleus qui partent de ses mains et flottent au vent, sans la cacher.</summary>
    private void Ribbon()
    {
        const int Y = Sole + 6 * Head + 7;
        Stream(
        [
            (-14, Y, StatueZ + 3), (-19, Y - 3, StatueZ + 5), (-23, Y - 11, StatueZ + 6), (-21, Y - 20, StatueZ + 6),
            (-15, Y - 26, StatueZ + 7), (-18, Y - 33, StatueZ + 6),
        ]);
        Stream(
        [
            (11, Y - 22, StatueZ + 6), (15, Y - 27, StatueZ + 7), (21, Y - 27, StatueZ + 6), (26, Y - 21, StatueZ + 5),
            (31, Y - 23, StatueZ + 3),
        ]);
    }

    private void Stream(ReadOnlySpan<(double X, double Y, double Z)> path)
    {
        for (var i = 0; i + 1 < path.Length; i++)
        for (var k = 0; k <= 12; k++)
        {
            var t = k / 12.0;
            var (a, b) = (path[i], path[i + 1]);
            var x = (int)Math.Round(a.X + (b.X - a.X) * t);
            var y = (int)Math.Round(a.Y + (b.Y - a.Y) * t);
            var z = (int)Math.Round(a.Z + (b.Z - a.Z) * t);
            var tail = i == path.Length - 2 && k > 6;
            Grow(x, y, z, K(Ciel, "Étoffe"));
            if (!tail) Grow(x, y - 1, z, K(Ciel, "Étoffe brodée"));
        }
    }

    // ----- La grande roue à voiles -----

    private void Wheel()
    {
        const int R = WheelRadius, Inner = 10;
        var wood = K(Vallees, "Rondin");
        for (var y = -R - 1; y <= R + 1; y++)
        for (var x = -R - 1; x <= R + 1; x++)
        {
            var d = Math.Sqrt(x * x + y * y);
            if (d > R + 0.5) continue;
            // La jante, double et cerclée d'or.
            if (d > R - 1.6 || d is > Inner - 1 and <= Inner + 0.6)
            {
                var gold = Roll(x, y, 0, 60) < 0 || (Turn(x, y) * 8 % 1) < 0.16;
                Set(x, WheelY + y, WheelZ, gold ? Gold : wood);
                Set(x, WheelY + y, WheelZ + 1, gold ? Gold : K(Vallees, "Planches"));
                continue;
            }
            if (d < 3.5)
            {
                Set(x, WheelY + y, WheelZ, K(Canyon, "Mosaïque"));
                Set(x, WheelY + y, WheelZ + 1, d < 1.5 ? Block.AmbreBraise : Gold);
                Set(x, WheelY + y, WheelZ + 2, d < 1.5 ? Block.AmbreBraise : Block.Air);
                continue;
            }
            // Huit voiles gonflées, tendues d'un rayon vers le suivant : plus étroites vers le bord.
            var a = Turn(x, y) * 2;
            var sector = (int)a;
            var f = a - sector;
            if (d <= Inner + 0.6) continue;
            var reach = 0.95 - 0.55 * (d - Inner) / (R - Inner);
            if (f > reach) continue;
            var bulge = (int)Math.Round(3.2 * (f / reach) * (1 - f / reach) * Math.Min(1, (R - d) / 8));
            var cloth = f < 0.09 || f > reach - 0.09 ? K(Ciel, "Étoffe brodée")
                : sector % 2 == 0 ? K(Ciel, "Étoffe") : K(Pres, "Étoffe");
            Set(x, WheelY + y, WheelZ - bulge, cloth);
        }
        // Les huit rayons.
        ReadOnlySpan<(double X, double Y)> ways = [(1, 0), (0.707, 0.707), (0, 1), (-0.707, 0.707), (-1, 0), (-0.707, -0.707), (0, -1), (0.707, -0.707)];
        foreach (var (wx, wy) in ways)
        {
            for (var r = 3.0; r <= R + 3; r += 0.4)
            {
                var (x, y) = ((int)Math.Round(wx * r), (int)Math.Round(wy * r));
                Set(x, WheelY + y, WheelZ, r > R ? K(Vallees, "Pierre polie") : wood);
            }
            var (ex, ey) = ((int)Math.Round(wx * (R + 3)), (int)Math.Round(wy * (R + 3)));
            Set(ex, WheelY + ey, WheelZ, K(Canyon, "Grappe de cristaux"));
            Set(ex, WheelY + ey - 1, WheelZ, K(Canyon, "Lanterne suspendue"));
        }
        // Les deux grands mâts qui portent l'axe, plantés au nord du parvis.
        foreach (var s in (int[])[-1, 1])
        {
            Limb((s * 13, 0, WheelZ - 1), (s * 2, WheelY, WheelZ - 2), 1.7, 1.2, (x, y, z, _) =>
                y % 9 == 0 ? Gold : K(Vallees, "Rondin"));
            Limb((s * 8, 1, WheelZ - 1), (s * 2, WheelY - 14, WheelZ - 2), 0.9, 0.9, (_, _, _, _) => K(Vallees, "Rondin"));
        }
        Box(-2, 2, WheelY - 1, WheelY + 1, WheelZ - 3, WheelZ - 1, Gold);
    }

    /// <summary>Le temps du sculpteur : les arêtes de la statue s'arrondissent en escaliers et en dalles.</summary>
    private void Smooth()
    {
        bool Full(int x, int y, int z) => !Free(x, y, z) && Blocks.IsOpaque((Block)this[x, y, z]);
        var changes = new List<(int X, int Y, int Z, Block B)>();
        ReadOnlySpan<(int X, int Z, int High)> sides = [(0, 1, 0), (1, 0, 3), (0, -1, 2), (-1, 0, 1)];
        var polished = (int)K(Ciel, "Pierre polie");
        var robe = (int)K(Brume, "Pierre polie");
        var hair = (int)Hair;
        for (var y = Sole + 1; y <= Sole + 60; y++)
        for (var z = StatueZ - 8; z <= StatueZ + 9; z++)
        for (var x = -35; x <= 35; x++)
        {
            if (!Inside(x, y, z) || !_statue[Index(x, y, z)] || !Full(x, y, z)) continue;
            // Le visage garde ses traits tels qu'ils ont été dessinés.
            if (Math.Abs(x) <= 2 && y >= Sole + 38 && y <= Sole + 46 && z >= StatueZ) continue;
            var id = (int)this[x, y, z];
            var family = id == polished ? Ciel : id == robe ? Brume : id == hair ? Vallees : -1;
            if (family < 0) continue;
            var matter = family == Vallees ? "planches" : "pierre polie";
            var up = Free(x, y + 1, z);
            var down = Free(x, y - 1, z);
            if (up == down) continue;
            var open = 0;
            var high = -1;
            foreach (var (dx, dz, h) in sides)
                if (Free(x + dx, y, z + dz))
                {
                    open++;
                    if (!Free(x - dx, y, z - dz)) high = h;
                }
            if (up && open >= 3) changes.Add((x, y, z, K(family, $"Dalle ({matter})")));
            else if (high >= 0) changes.Add((x, y, z, Stairs(family, matter, high, down)));
        }
        foreach (var (x, y, z, b) in changes) Set(x, y, z, b);
    }
}
