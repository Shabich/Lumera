namespace Lumera.Core;

/// <summary>Autour de la coupole : le socle de lotus de la Mère, les tours d'eau, les terrasses, les passerelles.</summary>
internal sealed partial class OumeDrawing
{
    /// <summary>Le socle : une crypte sous l'eau, une chapelle au ras du lac, la terrasse de lotus par-dessus.</summary>
    private void Pedestal()
    {
        const int Z = StatueZ;
        Round(0, Z, 0, 10.4, MinY, Hips - 1, (x, y, z) => y is 0 or 6 ? K(Lacs, "Frise") : y == 3 && (x + z) % 4 == 0 ? K(Lacs, "Pierre gravée") : Stone(x, y, z));
        Lotus(0, Z, 14, 0.5, 11, 7, 9, 3.2);
        Lotus(0, Z, 16, 0, 9.5, 8, 4, 2.6);

        // La crypte de la relique.
        Round(0, Z, 0, 7.6, -9, -4, Block.Air);
        Round(0, Z, 0, 7.6, -10, -10, (x, _, z) => (x + z) % 2 == 0 ? K(Lacs, "Carrelage") : K(Lacs, "Mosaïque"));
        // La chapelle.
        Round(0, Z, 0, 7.6, 1, 4, Block.Air);
        Round(0, Z, 0, 6, 5, 5, Block.Air);
        Round(0, Z, 0, 7.6, 0, 0, (x, _, z) => K(Lacs, (x + z) % 2 == 0 ? "Carrelage" : "Grandes dalles"));
        // Des mosaïques à hauteur des yeux, dans la crypte et la chapelle.
        foreach (var y in (int[])[-7, 2])
            Round(0, Z, 7.6, 8.7, y, y, (x, _, z) => (x + z) % 3 == 0 ? K(Lacs, "Pierre gravée") : K(Lacs, "Mosaïque"));
        // La porte de la galerie de verre.
        for (var z = Z + 6; z <= Z + 11; z++)
        for (var x = -2; x <= 2; x++)
        for (var y = -9; y <= (Math.Abs(x) == 2 ? -6 : -5); y++)
            Set(x, y, z, Block.Air);
        foreach (var (x, z) in ((int, int)[])[(-3, -6), (3, -6), (-6, 0), (-3, 5), (3, 5)])
        {
            Set(x, -9, Z + z, K(Ciel, "Socle de colonne"));
            Set(x, -8, Z + z, K(Lacs, "Brasero"));
        }
        foreach (var x in (int[])[-2, -1, 1, 2]) Set(x, -9, Z - 6, K(Mer, x % 2 == 0 ? "Urne" : "Bougies"));
        for (var y = -7; y <= -5; y++)
        for (var x = -1; x <= 1; x++)
            Set(x, y, Z - 8, x == 0 && y == -6 ? Block.Glyphe : K(Lacs, "Pierre gravée"));
        Set(0, -4, Z, K(Lacs, "Lanterne suspendue"));

        // L'escalier entre la crypte et la chapelle.
        Stairs(4, -9, Z - 5, 0, 1, 10, 2, Lacs, "briques");
        for (var z = Z - 3; z <= Z + 4; z++) Set(3, 1, z, K(Lacs, "Balustrade"));

        // Dans la chapelle : l'effigie de la source, des bancs et des lampes.
        Set(0, 1, Z - 6, K(Mer, "Vasque"));
        foreach (var x in (int[])[-2, 2])
        {
            Set(x, 1, Z - 6, K(Lacs, "Bougies"));
            Set(x, 1, Z - 3, K(Lacs, "Banc", North));
            Set(x, 1, Z, K(Lacs, "Banc", North));
        }
        foreach (var (x, z) in ((int, int)[])[(-5, -4), (-5, 4), (1, -6), (-1, -6)])
            Set(x, 1, Z + z, K(Lacs, "Lampadaire"));
        Set(0, 5, Z, K(Lacs, "Lanterne suspendue"));
        // Les portes de l'est et de l'ouest, vers les tours.
        foreach (var s in (int[])[-1, 1])
        for (var a = 6; a <= 17; a++)
        for (var z = -2; z <= 2; z++)
        for (var y = 1; y <= (Math.Abs(z) == 2 ? 3 : 4); y++)
            if (a <= 11 || y <= 3) Set(s * a, y, Z + z, Block.Air);
    }

    /// <summary>
    /// Une couronne de pétales : chacun part du rayon <paramref name="from"/>, s'élance de
    /// <paramref name="reach"/> blocs et monte jusqu'à <paramref name="top"/>.
    /// </summary>
    private void Lotus(int cx, int cz, int petals, double turn, double from, double reach, int top, double width)
    {
        for (var k = 0; k < petals; k++)
        {
            var angle = (k + turn) * 2 * Math.PI / petals;
            double sx = Math.Sin(angle), sz = Math.Cos(angle);
            for (var i = 0; i <= 24; i++)
            {
                var t = i / 24.0;
                var r = from + reach * t * 0.8;
                var y = (int)Math.Round(-2 + (top + 2) * t * t);
                var w = width * Math.Sin(Math.PI * (0.25 + 0.75 * t));
                for (var j = -w; j <= w; j += 0.5)
                {
                    int x = cx + (int)Math.Round(sx * r + sz * j), z = cz + (int)Math.Round(sz * r - sx * j);
                    // Rien devant le bec de la vasque : l'eau tombe librement.
                    if (_c[x, y, z] == (ushort)Block.Eau) continue;
                    var tip = t > 0.7 || Math.Abs(j) > w - 0.6;
                    var b = tip ? K(Vallees, "Pierre polie") : K(Mer, "Pierre polie");
                    Set(x, y, z, b);
                    if (t < 0.55) Set(x, y - 1, z, K(Mer, "Pierre polie"));
                }
            }
        }
    }

    /// <summary>Les deux tours d'eau : un escalier tournant, une vasque d'où tombe une cascade, un belvédère.</summary>
    private void Towers()
    {
        const int Z = StatueZ, Top = 24;
        // Le tour de l'escalier : les seize cases au bord d'un carré de cinq.
        var ring = new List<(int X, int Z, int Way)>();
        for (var i = 0; i < 4; i++) ring.Add((-2 + i, 2, East));
        for (var i = 0; i < 4; i++) ring.Add((2, 2 - i, North));
        for (var i = 0; i < 4; i++) ring.Add((2 - i, -2, West));
        for (var i = 0; i < 4; i++) ring.Add((-2, -2 + i, South));
        foreach (var s in (int[])[-1, 1])
        {
            var cx = s * TowerX;
            Round(cx, Z, 0, 4.6, MinY, -1, Stone);
            Round(cx, Z, 0, 4.6, 0, Top, (x, y, z) => y % 8 == 0 ? K(Lacs, "Frise") : y % 8 == 4 && (x + z) % 2 == 0 ? K(Lacs, "Pierre ciselée") : Stone(x, y, z));
            Box(cx - 2, cx + 2, 1, Top - 1, Z - 2, Z + 2, Block.Air);
            Box(cx - 1, cx + 1, 1, Top, Z - 1, Z + 1, K(Lacs, "Briques"));
            // La porte du côté de la Mère, puis les marches à partir d'elle.
            for (var a = 2; a <= 4; a++)
            for (var z = -1; z <= 1; z++)
            for (var y = 1; y <= 3; y++)
                Set(cx - s * a, y, Z + z, Block.Air);
            var start = s > 0 ? 13 : 5;
            for (var y = 1; y <= Top; y++)
            {
                var (x, z, way) = ring[(start + y - 1) % ring.Count];
                Set(cx + x, y, Z + z, K(Lacs, "Escalier (briques)", way));
                if (y > 1) Set(cx + x, y - 1, Z + z, K(Lacs, "Dalle (briques)", 1));
                for (var k = y + 1; k <= y + 3; k++) Set(cx + x, k, Z + z, Block.Air);
                if (y % 5 == 0) Set(cx, y + 1, Z, Block.Lanterne);
            }
            // Les meurtrières de verre.
            foreach (var y in (int[])[9, 17])
            for (var a = 3; a <= 4; a++)
            {
                Box(cx + s * a, cx + s * a, y, y + 2, Z, Z, a == 4 ? K(Lacs, "Vitrail") : Block.Air);
                Box(cx, cx, y + 2, y + 4, Z - a, Z - a, a == 4 ? K(Lacs, "Vitrail") : Block.Air);
            }

            // La vasque au sud et sa cascade jusqu'au lac.
            Box(cx - 2, cx + 2, 19, 19, Z + 4, Z + 6, K(Mer, "Pierre polie"));
            Box(cx - 2, cx + 2, 20, 20, Z + 4, Z + 6, K(Mer, "Pierre polie"));
            Box(cx - 1, cx + 1, 20, 20, Z + 5, Z + 6, Block.Eau);
            Box(cx - 1, cx + 1, -1, 19, Z + 6, Z + 6, Block.Eau);
            foreach (var x in (int[])[cx - 2, cx + 2]) Set(x, 21, Z + 6, K(Mer, "Urne"));
            Set(cx, 21, Z + 4, K(Lacs, "Panneau sculpté"));
            Round(cx, Z, 4.6, 5.8, 18, 18, (x, _, z) => z > Z + 3 && Math.Abs(x - cx) <= 2 ? (Block)_c[x, 18, z] : K(Lacs, "Dalle (briques)", 1));

            // Le belvédère : un plancher large, des colonnes, un toit en coupole.
            Round(cx, Z, 0, 5.6, Top, Top, (x, _, z) => _c[x, Top, z] is (ushort)Block.Air ? Block.Air
                : Math.Abs(x - cx) <= 2 && Math.Abs(z - Z) <= 2 && !Free(x, Top, z) ? (Block)_c[x, Top, z] : K(Lacs, "Grandes dalles"));
            Round(cx, Z, 4.4, 5.6, Top + 1, Top + 1, (_, _, _) => K(Lacs, "Balustrade"));
            foreach (var (x, z) in ((int, int)[])[(3, 3), (-3, 3), (3, -3), (-3, -3)])
            {
                Set(cx + x, Top + 1, Z + z, K(Ciel, "Socle de colonne"));
                Box(cx + x, cx + x, Top + 2, Top + 4, Z + z, Z + z, K(Ciel, "Colonnette"));
            }
            Round(cx, Z, 0, 5.2, Top + 5, Top + 5, (_, _, _) => K(Lacs, "Tuiles"));
            Round(cx, Z, 0, 4.0, Top + 6, Top + 6, (_, _, _) => K(Lacs, "Tuiles"));
            Round(cx, Z, 0, 2.6, Top + 7, Top + 7, (_, _, _) => K(Lacs, "Tuiles"));
            Round(cx, Z, 0, 1.0, Top + 8, Top + 8, (_, _, _) => Gold());
            Set(cx, Top + 9, Z, K(Lacs, "Grappe de cristaux"));
            Set(cx, Top + 4, Z, K(Lacs, "Lanterne suspendue"));
            Smooth(cx - 6, cx + 6, Top + 5, Top + 7, Z - 6, Z + 6);
        }
    }

    /// <summary>Les terrasses de lotus, chacune avec son petit pavillon.</summary>
    private void Terraces()
    {
        foreach (var s in (int[])[-1, 1])
        {
            Terrace(s * 33, 4, 8);
            Terrace(s * 31, -22, 6);
        }
        // À l'ouest, le cercle de méditation.
        foreach (var (x, z) in ((int, int)[])[(3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, 2), (2, -2), (-2, -2)])
            Set(-33 + x, 1, 4 + z, K(Lacs, "Coussin"));
        Set(-33, 1, 4, K(Mer, "Vasque"));
        // À l'est, les lits des malades sous leur auvent.
        foreach (var z in (int[])[-2, 0, 2])
        {
            Set(34, 1, 4 + z, Block.Lit);
            Set(35, 1, 4 + z, K(Lacs, "Caisse"));
        }
        Set(31, 1, 2, K(Lacs, "Table"));
        Set(31, 2, 2, K(Lacs, "Bougies"));
        // Au nord, les cloches à offrandes.
        foreach (var x in (int[])[-31, 31])
        {
            Set(x, 1, -22, K(Ciel, "Socle de colonne"));
            Set(x, 2, -22, K(Mer, "Urne"));
        }
    }

    private void Terrace(int cx, int cz, int radius)
    {
        // Le tablier sur pilotis.
        Round(cx, cz, 0, radius + 0.4, -1, -1, (_, _, _) => K(Lacs, "Grandes dalles"));
        Round(cx, cz, 0, radius + 0.4, 0, 0, (x, _, z) =>
        {
            var d = Math.Sqrt(Sq(x - cx) + Sq(z - cz));
            return d > radius - 1.2 ? K(Mer, "Pierre polie") : d is > 2.4 and < 3.6 ? K(Lacs, "Mosaïque") : K(Lacs, "Parquet");
        });
        Round(cx, cz, 0, radius + 0.4, 1, 8, Block.Air);
        foreach (var (x, z) in ((int, int)[])[(0, 0), (1, 1), (-1, 1), (1, -1), (-1, -1)])
        {
            var far = radius * 0.65;
            int px = cx + (int)Math.Round(x * far), pz = cz + (int)Math.Round(z * far);
            Box(px, px, MinY, -2, pz, pz, K(Lacs, "Pilier"));
        }
        // Les pétales tout autour, à fleur d'eau puis relevés.
        var petals = radius + 4;
        for (var k = 0; k < petals; k++)
        {
            var angle = k * 2 * Math.PI / petals;
            double sx = Math.Sin(angle), sz = Math.Cos(angle);
            for (var i = 0; i <= 8; i++)
            for (var j = -1.4 * (1 - i / 10.0); j <= 1.4 * (1 - i / 10.0); j += 0.5)
            {
                var r = radius + 0.8 + i * 0.35;
                int x = cx + (int)Math.Round(sx * r + sz * j), z = cz + (int)Math.Round(sz * r - sx * j);
                if (i < 5) Set(x, -1, z, K(Mer, "Pierre polie"));
                else Set(x, 0, z, i >= 7 ? K(Vallees, "Dalle (pierre polie)") : K(Mer, "Pierre polie"));
            }
        }
        // Le pavillon.
        var c = radius - 4;
        foreach (var (x, z) in ((int, int)[])[(c, c), (-c, c), (c, -c), (-c, -c)])
        {
            Box(cx + x, cx + x, 1, 4, cz + z, cz + z, K(Lacs, "Poteau"));
            Set(cx + x, 3, cz + z + (z > 0 ? 1 : -1), K(Lacs, "Lanterne suspendue"));
            Set(cx + x, 4, cz + z + (z > 0 ? 1 : -1), K(Lacs, "Dalle (planches)", 1));
        }
        for (var k = 0; k <= c + 1; k++)
        {
            var half = c + 1 - k;
            for (var z = -half; z <= half; z++)
            for (var x = -half; x <= half; x++)
            {
                if (Math.Max(Math.Abs(x), Math.Abs(z)) != half) continue;
                var way = Math.Abs(x) > Math.Abs(z) ? (x > 0 ? West : East) : z > 0 ? North : South;
                Set(cx + x, 5 + k, cz + z, half == 0 ? K(Lacs, "Tuiles") : K(Lacs, "Escalier (tuiles)", way));
            }
        }
        Set(cx, 6 + c + 1, cz, K(Lacs, "Grappe de cristaux"));
        Set(cx, 4 + c, cz, K(Lacs, "Lanterne suspendue"));
    }

    /// <summary>Une passerelle de bambou sur pilotis, d'un point à un autre (droite ou coudée en x puis z).</summary>
    private void Walk(int x0, int z0, int x1, int z1)
    {
        var alongX = z0 == z1;
        var length = alongX ? Math.Abs(x1 - x0) : Math.Abs(z1 - z0);
        for (var i = 0; i <= length; i++)
        {
            int x = alongX ? x0 + Math.Sign(x1 - x0) * i : x0, z = alongX ? z0 : z0 + Math.Sign(z1 - z0) * i;
            for (var w = -2; w <= 2; w++)
            {
                int px = alongX ? x : x + w, pz = alongX ? z + w : z;
                // Elle ne coupe rien : là où il y a déjà un sol, elle s'arrête.
                var deck = Free(px, 0, pz);
                if (Math.Abs(w) < 2)
                {
                    if (deck) Set(px, 0, pz, K(Lacs, "Planches"));
                    if (_c[px, 1, pz] is (ushort)Block.Air or Keep || Blocks.Get((Block)_c[px, 1, pz]).Name.StartsWith("Balustrade", StringComparison.Ordinal)
                        || Blocks.Get((Block)_c[px, 1, pz]).Name.StartsWith("Clôture", StringComparison.Ordinal))
                        Box(px, px, 1, 3, pz, pz, Block.Air);
                }
                else if (deck)
                {
                    Set(px, 0, pz, K(Lacs, "Rondin"));
                    if (!Free(px, 1, pz)) continue;
                    if (i % 6 == 3)
                    {
                        Box(px, px, MinY, -1, pz, pz, K(Lacs, "Poteau"));
                        Box(px, px, 1, 2, pz, pz, K(Lacs, "Poteau"));
                        Set(px, 3, pz, Block.Lanterne);
                    }
                    else Set(px, 1, pz, K(Lacs, "Clôture"));
                }
            }
        }
    }

    private void Walkways()
    {
        // Le quai rond autour de la coupole, sur ses pilotis.
        Round(0, 0, 19.3, 23.4, 0, 0, (x, _, z) => x * x + z * z > 22.2 * 22.2 ? K(Lacs, "Frise") : K(Lacs, "Grandes dalles"));
        Round(0, 0, 19.3, 23.4, 1, 3, (x, y, z) => DomeDist(x, y, z) > DomeR + 0.7 ? Block.Air : (Block)_c[x, y, z]);
        for (var k = 0; k < 24; k++)
        {
            var angle = (k * 15 + 7.5) * Math.PI / 180;
            int x = (int)Math.Round(22.6 * Math.Sin(angle)), z = (int)Math.Round(22.6 * Math.Cos(angle));
            Box(x, x, MinY, -1, z, z, K(Lacs, "Pilier"));
            if (k % 2 == 0 && Math.Abs(x) > 5)
            {
                Set(x, 1, z, K(Lacs, "Socle de colonne"));
                Set(x, 2, z, K(Lacs, "Brasero"));
            }
        }
        foreach (var s in (int[])[-1, 1])
        {
            Walk(s * 23, 4, s * 26, 4);
            Walk(s * 33, -4, s * 33, -16);
            Walk(s * 31, -28, s * 31, -39);
            Walk(s * 31, -39, s * 27, -39);
            // Des tours au socle de la Mère.
            for (var a = 10; a <= TowerX - 5; a++)
            for (var w = -2; w <= 2; w++)
            {
                var x = s * a;
                var z = StatueZ + w;
                Set(x, 0, z, Math.Abs(w) == 2 ? K(Lacs, "Frise") : K(Lacs, "Grandes dalles"));
                Box(x, x, 1, 3, z, z, Block.Air);
                if (Math.Abs(w) == 2) Set(x, 1, z, a % 5 == 0 ? K(Lacs, "Lampadaire") : K(Lacs, "Balustrade"));
                if (a % 6 == 2 && Math.Abs(w) == 2) Box(x, x, MinY, -1, z, z, K(Lacs, "Pilier"));
            }
        }
    }

    /// <summary>La grande allée du sud, sur ses arches, avec son portique et ses lampes.</summary>
    private void Approach()
    {
        for (var z = 22; z <= MaxZ; z++)
        for (var x = -4; x <= 4; x++)
        {
            var a = Math.Abs(x);
            Set(x, 0, z, a == 4 ? K(Lacs, "Frise") : a == 0 && z % 6 == 0 ? Block.Glyphe : a <= 1 ? K(Lacs, "Carrelage") : K(Lacs, "Grandes dalles"));
            Box(x, x, 1, 4, z, z, Block.Air);
            var arch = z % 8;
            if (arch == 0) Box(x, x, MinY, -1, z, z, Stone(x, -1, z));
            else if (arch is 1 or 7) Set(x, -1, z, K(Lacs, "Escalier (briques)", arch == 1 ? North + 4 : South + 4));
            if (a != 4) continue;
            Set(x, 1, z, arch == 0 ? K(Lacs, "Socle de colonne") : K(Lacs, "Muret (briques)"));
            if (arch == 0) Set(x, 2, z, K(Lacs, "Brasero"));
        }
        // Les marches du bout, qui plongent dans le lac ou rejoignent le ponton.
        for (var x = -2; x <= 2; x++) Set(x, 1, MaxZ, Block.Air);
        // Le portique du souffle.
        const int Z = 44;
        foreach (var s in (int[])[-1, 1])
        {
            Box(s * 5, s * 5, MinY, 0, Z, Z, K(Ciel, "Pierre polie"));
            Set(s * 4, 0, Z, K(Lacs, "Grandes dalles"));
            Set(s * 5, 1, Z, K(Ciel, "Socle de colonne"));
            Box(s * 5, s * 5, 2, 8, Z, Z, K(Ciel, "Colonne cannelée"));
            Set(s * 5, 9, Z, K(Ciel, "Chapiteau"));
            Set(s * 4, 1, Z, K(Lacs, "Muret (briques)"));
        }
        for (var x = -7; x <= 7; x++)
        {
            var a = Math.Abs(x);
            var y = a <= 2 ? 11 : 10;
            Set(x, y, Z, a % 3 == 0 ? K(Lacs, "Pierre gravée") : K(Ciel, "Pierre polie"));
            if (a >= 3 && a <= 5) Set(x, 10, Z, K(Ciel, "Pierre polie"));
            Set(x, y + 1, Z, a == 7 ? K(Lacs, "Escalier (tuiles)", x > 0 ? West : East) : K(Lacs, "Dalle (tuiles)"));
        }
        foreach (var x in (int[])[-3, 0, 3]) Set(x, x == 0 ? 10 : 9, Z, K(Lacs, "Lanterne suspendue"));
        Set(0, 13, Z, K(Lacs, "Grappe de cristaux"));
    }

    /// <summary>Deux maisons sur pilotis des cueilleurs, au bord de l'allée.</summary>
    private void Huts()
    {
        foreach (var s in (int[])[-1, 1])
        {
            int cx = s * 16, cz = 48;
            // Le plancher et ses pilotis.
            Box(cx - 5, cx + 5, 0, 0, cz - 4, cz + 5, K(Lacs, "Planches"));
            Box(cx - 5, cx + 5, 1, 8, cz - 4, cz + 5, Block.Air);
            foreach (var (x, z) in ((int, int)[])[(-5, -4), (5, -4), (-5, 5), (5, 5), (0, -4), (0, 5)])
                Box(cx + x, cx + x, MinY, -1, cz + z, cz + z, K(Lacs, "Poteau"));
            // Les murs, les fenêtres et le toit à deux pans.
            for (var z = -3; z <= 2; z++)
            for (var x = -4; x <= 4; x++)
            {
                if (Math.Abs(x) != 4 && z is not (-3 or 2)) continue;
                var corner = Math.Abs(x) == 4 && z is -3 or 2;
                for (var y = 1; y <= 3; y++)
                    Set(cx + x, y, cz + z, corner ? K(Lacs, "Rondin") : K(Lacs, "Lambris"));
                if (!corner && (x is -2 or 2 || z is -1 or 0)) Set(cx + x, 2, cz + z, K(Lacs, "Treillis"));
            }
            Box(cx, cx, 1, 2, cz + 2, cz + 2, Block.Air);
            for (var k = 0; k <= 4; k++)
            for (var x = -5; x <= 5; x++)
            {
                var y = 4 + k;
                Set(cx + x, y, cz - 4 + k, K(Lacs, "Escalier (tuiles)", South));
                Set(cx + x, y, cz + 3 - k, K(Lacs, "Escalier (tuiles)", North));
                if (Math.Abs(x) == 4)
                    for (var z = cz - 3 + k; z <= cz + 2 - k; z++) Set(cx + x, y, z, K(Lacs, "Lambris"));
            }
            Set(cx + 2, 1, cz - 2, Block.Lit);
            Set(cx - 2, 1, cz - 2, K(Lacs, "Table"));
            Set(cx + 3, 1, cz - 2, K(Lacs, "Tonneau"));
            Set(cx - 3, 1, cz + 1, K(Lacs, "Caisse"));
            Set(cx, 3, cz, K(Lacs, "Lanterne suspendue"));
            Set(cx, 4, cz, K(Lacs, "Poutre"));
            Set(cx + 3, 1, cz + 4, K(Lacs, "Tonneau"));
            Set(cx - 4, 1, cz + 4, K(Lacs, "Lampadaire"));
            // La petite passerelle vers l'allée.
            for (var a = 4; a <= 11; a++)
            {
                for (var z = 3; z <= 4; z++)
                {
                    Set(s * a, 0, cz + z, K(Lacs, "Planches"));
                    Box(s * a, s * a, 1, 3, cz + z, cz + z, Block.Air);
                }
                if (a == 8) Box(s * a, s * a, MinY, -1, cz + 3, cz + 3, K(Lacs, "Poteau"));
            }
        }
    }
}
