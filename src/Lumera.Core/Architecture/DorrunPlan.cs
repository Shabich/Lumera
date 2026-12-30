namespace Lumera.Core;

/// <summary>
/// Le plan du sanctuaire de Dorrun : la montagne, la grande arche, le géant endormi assis,
/// le parvis entre ses mains et la salle de l'autel. Dessiné une seule fois, puis recopié dans les chunks.
/// Repère : x vers l'est, y vers le haut (0 = le dallage), z vers le sud, du côté de la façade.
/// Uniquement des additions, des produits et des racines : le même dessin sur toutes les machines.
/// </summary>
internal sealed class DorrunPlan
{
    public const int MinX = -60, MaxX = 60, MinZ = -74, MaxZ = 52, MaxY = 114;
    public const int AltarX = 0, AltarY = 3, AltarZ = -49;
    public const int SummitY = 105, SummitZ = -38;
    /// <summary>« Ne rien toucher » : le terrain reste tel quel.</summary>
    public const ushort Keep = ushort.MaxValue;

    private const int Width = MaxX - MinX + 1, Depth = MaxZ - MinZ + 1;
    private const long Seed = 0x444F5252;

    private static readonly Lazy<DorrunPlan> Lazy = new(() => new DorrunPlan());
    public static DorrunPlan Instance => Lazy.Value;

    private readonly ushort[] _cells = new ushort[Width * Depth * (MaxY + 1)];
    /// <summary>Ce qui appartient au géant : la mousse s'y pose autrement que sur la montagne.</summary>
    private readonly bool[] _giant = new bool[Width * Depth * (MaxY + 1)];
    private bool _carvingGiant;

    public static bool Covers(int x, int z) => x is >= MinX and <= MaxX && z is >= MinZ and <= MaxZ;

    /// <summary>Jusqu'à quelle hauteur la lumière du jour n'entre pas, ou 0.</summary>
    public static int Roofed(int x, int z)
    {
        var a = Math.Abs(x);
        if (a <= 19 && z is >= -55 and <= -18) return 28;
        return a <= 5 && z is >= -17 and <= 2 ? 18 : 0;
    }

    public ushort this[int x, int y, int z] => _cells[Index(x, y, z)];

    /// <summary>
    /// La hauteur à partir de laquelle le jour éclaire cette colonne : sous la montagne, la voûte ;
    /// ailleurs, le dallage, même là où le parvis a entaillé une colline.
    /// </summary>
    public int Shade(int x, int z, int terrain, int ground) =>
        Roofed(x, z) is var roof and > 0 ? Math.Max(terrain, ground + roof)
        : this[x, 0, z] != Keep ? Math.Min(terrain, ground) : terrain;

    private static int Index(int x, int y, int z) => (y * Depth + z - MinZ) * Width + x - MinX;

    private static bool Inside(int x, int y, int z) => Covers(x, z) && y is >= 0 and <= MaxY;

    private void Set(int x, int y, int z, Block b)
    {
        if (!Inside(x, y, z)) return;
        var i = Index(x, y, z);
        _cells[i] = (ushort)b;
        _giant[i] = _carvingGiant && b != Block.Air;
    }

    private Block Get(int x, int y, int z) =>
        !Inside(x, y, z) || _cells[Index(x, y, z)] == Keep ? Block.Air : (Block)_cells[Index(x, y, z)];

    // ----- Matières -----

    private const int Pres = 0, Canyon = 2, Brume = 3, Fonds = 5, Ciel = 7, Vallees = 8;

    private static Block K(int family, string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + (way < facings ? way : 0));
    }

    private static int Roll(int x, int y, int z, int salt = 0) => (int)(Noise.Hash(Seed + salt, x, y, z) % 100);

    /// <summary>La roche de la montagne, en strates.</summary>
    public static Block Rock(int x, int y, int z)
    {
        var band = y + 200 + Noise.Value2(Seed + 1, x, z, 17) / 9000 - 3;
        var grain = Noise.Value3(Seed + 2, x, y, z, 5);
        if (band % 13 == 0) return Block.Ardoise;
        if (band % 13 is 6 or 7) return grain > 30000 ? K(Vallees, "Pierre brute") : Block.Pierre;
        return grain > 45000 ? K(Brume, "Pierre brute") : grain < 17000 ? Block.Ardoise : Block.Pierre;
    }

    /// <summary>Le granit rose de la peau du géant, en assises.</summary>
    private static Block Skin(int x, int y, int z)
    {
        var r = Roll(x, y, z, 3);
        if (y % 5 == 0) return K(Vallees, "Grandes dalles");
        return r < 3 ? K(Vallees, "Briques fissurées") : K(Vallees, "Pierre polie");
    }

    /// <summary>La robe d'ardoise bleutée.</summary>
    private static Block Robe(int x, int y, int z)
    {
        var r = Roll(x, y, z, 4);
        return r < 4 ? K(Brume, "Briques fissurées") : y % 4 == 0 ? K(Brume, "Grandes dalles") : K(Brume, "Briques");
    }

    private static Block Marble(int x, int y, int z) =>
        Roll(x, y, z, 5) < 30 ? K(Ciel, "Petites briques") : K(Ciel, "Pierre polie");

    private static Block Gold(int x, int y, int z) =>
        (Math.Abs(x) + y + Math.Abs(z)) % 3 == 0 ? K(Canyon, "Pierre ciselée") : K(Canyon, "Frise");

    // ----- Volumes -----

    private void Volume(int x0, int x1, int y0, int y1, int z0, int z1, Func<int, int, int, bool> inside, Func<int, int, int, Block> block)
    {
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
            if (inside(x, y, z)) Set(x, y, z, block(x, y, z));
    }

    private void Box(int x0, int x1, int y0, int y1, int z0, int z1, Func<int, int, int, Block> block) =>
        Volume(x0, x1, y0, y1, z0, z1, (_, _, _) => true, block);

    private void Box(int x0, int x1, int y0, int y1, int z0, int z1, Block block) => Box(x0, x1, y0, y1, z0, z1, (_, _, _) => block);

    private void Ball(double cx, double cy, double cz, double rx, double ry, double rz, Func<int, int, int, Block> block) =>
        Volume((int)(cx - rx) - 1, (int)(cx + rx) + 1, (int)(cy - ry) - 1, (int)(cy + ry) + 1, (int)(cz - rz) - 1, (int)(cz + rz) + 1,
            (x, y, z) => Sq((x - cx) / rx) + Sq((y - cy) / ry) + Sq((z - cz) / rz) <= 1, block);

    private static double Sq(double v) => v * v;

    /// <summary>Un membre : un fuseau arrondi d'un point à un autre.</summary>
    private void Limb((double X, double Y, double Z) a, (double X, double Y, double Z) b, double ra, double rb,
        Func<int, int, int, double, Block> block)
    {
        var most = Math.Max(ra, rb) + 1;
        double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, length = dx * dx + dy * dy + dz * dz;
        for (var y = (int)(Math.Min(a.Y, b.Y) - most); y <= (int)(Math.Max(a.Y, b.Y) + most); y++)
        for (var z = (int)(Math.Min(a.Z, b.Z) - most); z <= (int)(Math.Max(a.Z, b.Z) + most); z++)
        for (var x = (int)(Math.Min(a.X, b.X) - most); x <= (int)(Math.Max(a.X, b.X) + most); x++)
        {
            var t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy + (z - a.Z) * dz) / length, 0, 1);
            var r = ra + (rb - ra) * t;
            if (Sq(x - a.X - dx * t) + Sq(y - a.Y - dy * t) + Sq(z - a.Z - dz * t) <= r * r)
                Set(x, y, z, block(x, y, z, t));
        }
    }

    private DorrunPlan()
    {
        Array.Fill(_cells, Keep);
        Mountain();
        Forecourt();
        Niche();
        Arch();
        Halo();
        _carvingGiant = true;
        Seat();
        Legs();
        Torso();
        Arms();
        Head();
        Beard();
        Hands();
        _carvingGiant = false;
        NightLights();
        Entrance();
        Hall();
        Approach();
        Weather();
        Pines();
        Summit();
    }

    // ----- La montagne -----

    /// <summary>La demi-largeur de la grande niche à cette hauteur : droite, puis en plein cintre.</summary>
    private static double NicheHalf(int y) => y <= 44 ? 37 : y >= 80 ? 0 : 37 * Math.Sqrt(1 - Sq((y - 44) / 36.0));

    private static int Crest(int x, int z)
    {
        var u = Math.Abs(x) / 61.0;
        var h = 84 * (1 - u * u * u);
        // L'arrière redescend en pente ronde.
        if (z < -38) h *= Math.Sqrt(Math.Max(0, 1 - Sq((-38 - z) / 37.0)));
        // Deux épaules rocheuses, en avant de chaque côté, encadrent le parvis.
        var spur = 0.0;
        var out_ = Sq((Math.Abs(x) - 51) / 10.0) + Sq((z + 2) / 17.0);
        if (out_ < 1) spur = 46 * Math.Sqrt(1 - out_);
        // La façade : une falaise, un peu en retrait vers le haut.
        var front = -7 + Math.Max(0, Math.Abs(x) - 38) * 2 / 3;
        if (z > front) h = 0;
        else if (z > front - 9) h *= 1 - 0.34 * Sq((z - front + 9) / 9.0);
        h = Math.Max(h, spur);
        // Trois pics déchiquetés dominent l'arche : de loin, c'est bien une montagne.
        foreach (var (px, pz, tall, wide) in ((int, int, int, int)[])[(-29, -36, 104, 25), (27, -44, 96, 24), (-4, -52, 90, 26), (41, -30, 80, 16), (-45, -40, 76, 18)])
        {
            var d = Math.Sqrt(Sq(x - px) + Sq(z - pz)) / wide;
            if (d < 1 && z < -8) h = Math.Max(h, tall * (1 - d * d * 0.55 - d * 0.2));
        }
        if (h <= 0) return 0;
        var rough = (Noise.Value2(Seed + 10, x, z, 15) - 32768) / 3600 + (Noise.Value2(Seed + 11, x, z, 6) - 32768) / 9000;
        return Math.Clamp((int)h + rough, 0, 106);
    }

    private void Mountain()
    {
        for (var z = MinZ; z <= MaxZ; z++)
        for (var x = MinX; x <= MaxX; x++)
        {
            var top = Crest(x, z);
            for (var y = 0; y <= top; y++) Set(x, y, z, Rock(x, y, z));
        }
    }

    // ----- Le parvis -----

    private void Forecourt()
    {
        for (var z = -17; z <= MaxZ; z++)
        for (var x = -37; x <= 37; x++)
        {
            var a = Math.Abs(x);
            // Le parvis se resserre vers son entrée.
            if (z > 30 && a > 37 - (z - 30) * 2 / 3) continue;
            var far = x * x + (z - 30) * (z - 30);
            var floor = a <= 2 ? (z % 5 == 0 && x == 0 ? Block.Glyphe : K(Canyon, "Carrelage"))
                : a == 3 ? K(Canyon, "Frise")
                : far is >= 420 and <= 500 ? K(Canyon, "Briques")
                : far is >= 180 and <= 220 ? K(Vallees, "Mosaïque")
                : (x + 64) % 8 == 0 || (z + 80) % 8 == 0 ? K(Brume, "Briques")
                : Roll(x, 0, z, 12) < 9 ? K(Brume, "Briques moussues") : K(Brume, "Grandes dalles");
            var edge = z == MaxZ && a > 3 || z > -7 && (a == 37 || z > 30 && a >= 37 - (z - 30) * 2 / 3);
            Set(x, 0, z, edge ? K(Canyon, "Frise") : floor);
            if (edge && z > 8) Set(x, 1, z, z % 8 == 0 ? K(Vallees, "Socle de colonne") : K(Vallees, "Muret (briques)"));
            if (edge && z > 8 && z % 8 == 0) Set(x, 2, z, K(Canyon, "Brasero"));
            // Pas plus haut que 78 : on ne rogne pas la pointe des îles du ciel.
            for (var y = 1; y <= 78; y++)
            {
                if (y <= 2 && edge && z > 8) continue;
                // La montagne garde ses flancs : on ne dégage que ce qui est à l'air.
                if (y <= Crest(x, z) && a > 34) continue;
                Set(x, y, z, Block.Air);
            }
        }
    }

    private void Niche()
    {
        for (var y = 1; y <= 79; y++)
        {
            var half = NicheHalf(y);
            for (var z = -16; z <= MaxZ; z++)
            for (var x = -(int)half; x <= (int)half; x++)
                Set(x, y, z, Block.Air);
            // La paroi du fond : une pierre de nuit, pour que le géant s'en détache.
            for (var x = -(int)half - 1; x <= (int)half + 1; x++)
            {
                Set(x, y, -17, y % 9 == 0 ? K(Fonds, "Frise") : Roll(x, y, 0, 13) < 5 ? K(Fonds, "Briques fissurées") : K(Fonds, "Briques"));
                Set(x, y, -18, K(Fonds, "Briques"));
            }
        }
    }

    private void Arch()
    {
        static double Outer(int y) => y <= 44 ? 43 : y >= 86 ? -1 : 43 * Math.Sqrt(1 - Sq((y - 44) / 42.0));
        for (var y = 1; y <= 85; y++)
        for (var x = -43; x <= 43; x++)
        {
            var a = Math.Abs(x);
            var inner = NicheHalf(y);
            if (a > Outer(y) || (y < 80 && a <= inner)) continue;
            // Trois ressauts : l'arche s'avance en gradins.
            var edge = y < 80 ? a - inner : 4;
            var front = edge <= 1.2 ? -4 : edge <= 3.5 ? -1 : -2;
            var glyph = edge > 1.2 && edge <= 3.5 && (y + a) % 7 == 0;
            for (var z = -16; z <= front; z++)
                Set(x, y, z, z < front ? Rock(x, y, z)
                    : glyph ? K(Canyon, "Pierre gravée")
                    : edge <= 1.2 ? K(Canyon, "Frise")
                    : edge <= 3.5 ? K(Vallees, "Grandes dalles")
                    : y % 6 == 0 ? K(Canyon, "Pierre ciselée") : K(Vallees, "Briques"));
        }
        // La clef de voûte et son œil d'ambre.
        Box(-3, 3, 80, 86, -4, 0, (x, y, z) => K(Vallees, "Grandes dalles"));
        Box(-4, 4, 87, 87, -4, 0, K(Canyon, "Frise"));
        Ball(0, 83, 1, 2.3, 2.3, 1.2, (_, _, _) => Block.AmbreBraise);
        Set(0, 83, 2, K(Canyon, "Grappe de cristaux"));

        // Deux grands pylônes de part et d'autre, avec leurs bannières et leurs feux.
        foreach (var s in (int[])[-1, 1])
        {
            int X(int a) => s * a;
            void Slab(int from, int to, int y0, int y1, int z0, int z1, Func<int, int, int, Block> block) =>
                Box(Math.Min(X(from), X(to)), Math.Max(X(from), X(to)), y0, y1, z0, z1, block);
            Slab(39, 49, 1, 3, -6, 6, (_, _, _) => K(Brume, "Grandes dalles"));
            Slab(40, 48, 4, 5, -6, 5, (_, _, _) => K(Canyon, "Briques"));
            Slab(41, 47, 6, 42, -6, 4, (x, y, z) => y % 9 == 0 ? K(Canyon, "Frise")
                : Math.Abs(x) is 41 or 47 ? K(Vallees, "Grandes dalles") : K(Vallees, "Briques"));
            Slab(40, 48, 43, 43, -6, 5, (_, _, _) => K(Canyon, "Frise"));
            Slab(39, 49, 44, 45, -6, 6, (_, _, _) => K(Brume, "Grandes dalles"));
            Slab(41, 47, 46, 48, -5, 3, (x, y, z) => K(Vallees, "Briques"));
            Slab(40, 48, 49, 49, -5, 4, (_, _, _) => K(Canyon, "Frise"));
            foreach (var a in (int[])[41, 47])
            {
                Set(X(a), 50, 3, K(Vallees, "Socle de colonne"));
                Set(X(a), 51, 3, K(Canyon, "Brasero"));
                Set(X(a), 46, 6, K(Canyon, "Brasero"));
                for (var y = 30; y <= 36; y++) Set(X(a == 41 ? 42 : 46), y, 5, K(Canyon, "Bannière"));
                for (var y = 16; y <= 20; y++) Set(X(a == 41 ? 42 : 46), y, 5, K(Canyon, "Bannière"));
            }
            for (var y = 8; y <= 38; y++) Set(X(44), y, 5, y % 6 == 2 ? K(Canyon, "Pierre gravée") : K(Canyon, "Panneau sculpté"));
        }
    }

    /// <summary>L'auréole gravée sur la paroi, derrière la tête.</summary>
    private void Halo()
    {
        const int Cy = 60;
        for (var y = Cy - 26; y <= Cy + 19; y++)
        for (var x = -27; x <= 27; x++)
        {
            var d = Math.Sqrt(x * x + (y - Cy) * (y - Cy));
            if (Math.Abs(x) > NicheHalf(y) - 1) continue;
            var (bx, by) = (Math.Abs(x), Math.Abs(y - Cy));
            var ray = bx <= 0 || by <= 0 || Math.Abs(bx - by) <= 0 || Math.Abs(bx - by * 5 / 2) <= 0 || Math.Abs(by - bx * 5 / 2) <= 0;
            if (d is >= 16 and < 18) Set(x, y, -16, K(Canyon, "Pierre polie"));
            else if (d is >= 19.5 and < 20.7) Set(x, y, -16, (x + y) % 4 == 0 ? K(Canyon, "Pierre gravée") : K(Ciel, "Pierre polie"));
            else if (d is >= 18 and < 19.5 && (x + y) % 5 == 0) Set(x, y, -17, Block.Glyphe);
            else if (d is >= 22.5 and < 24) Set(x, y, -16, K(Canyon, "Frise"));
            else if (ray && d is >= 24 and < 27) Set(x, y, -16, K(Canyon, "Pierre ciselée"));
        }
        foreach (var (x, y) in ((int, int)[])[(-21, 60), (21, 60), (-15, 75), (15, 75), (-15, 45), (15, 45)])
            if (Math.Abs(x) <= NicheHalf(y) - 1) Set(x, y, -15, K(Canyon, "Grappe de cristaux"));
    }

    // ----- Le géant -----

    private void Seat()
    {
        // Le trône de pierre sombre, à gradins.
        Box(-30, 30, 1, 2, -16, -1, (x, y, z) => K(Fonds, "Grandes dalles"));
        Box(-27, 27, 3, 20, -16, -4, (x, y, z) => y is 3 or 20 ? K(Canyon, "Frise")
            : Math.Abs(x) % 9 == 0 ? K(Fonds, "Pierre ciselée") : y == 12 && x % 3 == 0 ? K(Canyon, "Pierre gravée") : K(Fonds, "Briques"));
        // Ses deux accoudoirs, coiffés de feux.
        foreach (var s in (int[])[-1, 1])
        {
            Box(Math.Min(s * 28, s * 33), Math.Max(s * 28, s * 33), 3, 16, -16, -5, (x, y, z) => y % 7 == 2 ? K(Canyon, "Briques") : K(Fonds, "Briques"));
            Box(Math.Min(s * 27, s * 34), Math.Max(s * 27, s * 34), 17, 17, -16, -4, K(Canyon, "Frise"));
            Set(s * 31, 18, -5, K(Vallees, "Socle de colonne"));
            Set(s * 31, 19, -5, K(Canyon, "Brasero"));
        }
    }

    private void Legs()
    {
        foreach (var s in (int[])[-1, 1])
        {
            // La cuisse, le genou, puis le tibia qui descend jusqu'à la cheville.
            Limb((s * 11, 24, -9), (s * 13, 23.5, 3), 6.6, 6.8, (x, y, z, _) => Robe(x, y, z));
            Ball(s * 13, 23, 4.5, 7.2, 7.2, 6.5, Robe);
            Limb((s * 13, 21, 5), (s * 12.5, 5, 8), 5.8, 4.6, (x, y, z, t) => t is > 0.72 and < 0.86 ? Gold(x, y, z) : Robe(x, y, z));
            // La genouillère : un disque d'or et son ambre.
            Ball(s * 13, 23, 11, 3.4, 3.4, 1.2, Gold);
            Set(s * 13, 23, 13, Block.AmbreBraise);
            // Le pied, ses orteils.
            for (var z = 6; z <= 17; z++)
            for (var dx = -5; dx <= 5; dx++)
            for (var y = 1; y <= 5; y++)
            {
                var x = s * 13 + dx;
                if (y >= 4 && (z > 13 || Math.Abs(dx) > 3) || y == 3 && z > 15) continue;
                if (z > 13 && Math.Abs(dx) is 2) continue;
                Set(x, y, z, Skin(x, y, z));
            }
        }
    }

    private void Torso()
    {
        // La poitrine s'élargit vers les épaules ; sa coupe est un carré très arrondi.
        static double Half(int y) => 11.5 + (y - 22) * 0.2;
        for (var y = 21; y <= 48; y++)
        {
            var belt = y is >= 29 and <= 31;
            var a = Half(y) + (belt ? 0.9 : 0);
            var b = 8.2 + (belt ? 0.9 : 0);
            for (var z = -18; z <= 2; z++)
            for (var x = -22; x <= 22; x++)
            {
                double u = x / a, v = (z + 8) / b;
                if (u * u * u * u + v * v * v * v > 1) continue;
                // Le col croisé, bordé d'or.
                var lapel = y > 33 ? Math.Abs(Math.Abs(x) - (y - 30) * 0.75) : 9;
                Set(x, y, z, belt ? (y == 30 ? K(Canyon, "Mosaïque") : K(Canyon, "Frise")) : lapel < 1.1 ? Gold(x, y, z) : Robe(x, y, z));
            }
        }
        Ball(0, 30, 1.5, 3.6, 3.2, 1.3, Gold);
        Ball(0, 30, 2.5, 1.8, 1.6, 1, (_, _, _) => Block.AmbreBraise);
        foreach (var s in (int[])[-1, 1])
        {
            Ball(s * 20, 45, -8, 8, 7, 8, Robe);
            // Les épaulières de granit, cerclées d'or.
            Ball(s * 22, 49, -8, 8.5, 4.5, 8, (x, y, z) => y <= 47 ? Gold(x, y, z) : Skin(x, y, z));
        }
        Ball(0, 46, -8, 18, 6, 8, Robe);
        // Le cou.
        Box(-6, 6, 48, 53, -13, -3, Skin);
    }

    private void Arms()
    {
        foreach (var s in (int[])[-1, 1])
        {
            Limb((s * 25, 44, -8), (s * 29, 27, -3), 5.4, 4.8, (x, y, z, t) => t > 0.84 || t is > 0.34 and < 0.44 ? Gold(x, y, z) : Robe(x, y, z));
            Ball(s * 29, 26, -3, 5.4, 5.4, 5.4, Skin);
            Limb((s * 29, 25, -2), (s * 18, 9, 20), 4.8, 4.8,
                (x, y, z, t) => t is > 0.8 and < 0.93 ? Gold(x, y, z) : Skin(x, y, z));
        }
    }

    /// <summary>La case la plus en avant du crâne, pour y poser les traits.</summary>
    private static int FaceZ(int x, int y)
    {
        for (var z = 4; z >= -8; z--)
            if (Sq(x / 10.3) + Sq((y - 60) / 12.3) + Sq((z + 7) / 9.3) <= 1) return z;
        return -8;
    }

    private void Head()
    {
        Ball(0, 60, -7, 10.3, 12.3, 9.3, Skin);
        Box(-8, 8, 50, 56, -13, -1, Skin);
        foreach (var s in (int[])[-1, 1])
        {
            // Les longues oreilles et leurs anneaux.
            Box(Math.Min(s * 10, s * 11), Math.Max(s * 10, s * 11), 53, 63, -9, -6, Skin);
            Set(s * 11, 52, -7, Block.AmbreBraise);
            Set(s * 11, 51, -7, K(Canyon, "Grappe de cristaux"));
            // L'arcade, la paupière close, et la ligne sombre des cils.
            for (var a = 2; a <= 7; a++)
            {
                var x = s * a;
                var brow = a >= 6 ? 63 : 64;
                Set(x, brow, FaceZ(x, brow) + 1, K(Vallees, "Grandes dalles"));
                Set(x, brow, FaceZ(x, brow), K(Vallees, "Grandes dalles"));
                Set(x, 61, FaceZ(x, 61) + 1, K(Ciel, "Dalle (pierre polie)"));
                Set(x, 60, FaceZ(x, 60), K(Fonds, "Pierre polie"));
                if (a is >= 3 and <= 6) Set(x, 59, FaceZ(x, 59), K(Fonds, "Pierre polie"));
                if (a is >= 3 and <= 6) Set(x, 61, FaceZ(x, 61), K(Vallees, "Pierre polie"));
            }
        }
        // Le grand nez droit.
        var nose = FaceZ(0, 58);
        for (var y = 55; y <= 63; y++)
        for (var x = -2; x <= 2; x++)
        {
            var reach = y <= 57 ? (Math.Abs(x) <= 1 ? 3 : 2) : y <= 60 ? (x == 0 ? 2 : Math.Abs(x) == 1 ? 1 : 0) : x == 0 ? 1 : 0;
            for (var k = 1; k <= reach; k++) Set(x, y, nose + k, K(Vallees, "Pierre polie"));
        }
        // La couronne : un bandeau d'or et des pics de roche à pointe d'ambre.
        Volume(-12, 12, 67, 69, -18, 4,
            (x, y, z) => Sq(x / 10.8) + Sq((z + 7) / 9.8) <= 1 && (Sq(x / 8.6) + Sq((z + 7) / 7.6) > 1 || y == 69),
            (x, y, z) => y == 68 && (x + z + 40) % 5 == 0 ? Block.AmbreBraise : K(Canyon, "Frise"));
        Ball(0, 68, 3, 2, 2, 1.2, (_, _, _) => Block.AmbreBraise);
        foreach (var (x, z, tall) in ((int, int, int)[])[(0, 1, 8), (-5, 0, 6), (5, 0, 6), (-9, -4, 4), (9, -4, 4), (-9, -11, 4), (9, -11, 4), (0, -15, 6)])
        {
            for (var k = 0; k < tall; k++)
            {
                var half = k < tall / 2 ? 1 : 0;
                for (var dx = -half; dx <= half; dx++) Set(x + dx, 70 + k, z, Skin(x + dx, 70 + k, z));
            }
            Set(x, 70 + tall, z, K(Canyon, "Grappe de cristaux"));
        }
    }

    private void Beard()
    {
        for (var y = 28; y <= 54; y++)
        {
            var half = y >= 44 ? 9 : y >= 36 ? 8 : 8 - (36 - y) / 2;
            for (var x = -half; x <= half; x++)
            {
                // Des tresses : une rainure toutes les quatre colonnes, et les pointes inégales.
                var groove = (x + 40) % 4 == 0;
                if (y < 31 && ((x + 40) % 4 == 2 ? y < 28 : y < 30)) continue;
                var front = y >= 48 ? 3 : y >= 34 ? 3 : 3 + (34 - y);
                if (Math.Abs(x) >= half - 1) front -= 1;
                if (groove) front -= 1;
                for (var z = y >= 48 ? -2 : front - 3; z <= front; z++)
                    Set(x, y, z, y is 37 or 32 ? Gold(x, y, z) : Marble(x, y, z));
            }
        }
        // La moustache retombe de chaque côté d'une bouche close.
        foreach (var s in (int[])[-1, 1])
        {
            Limb((s * 1, 53.5, 3.5), (s * 8, 51, 3), 1.7, 1.6, (x, y, z, _) => Marble(x, y, z));
            Limb((s * 8, 51, 3), (s * 10, 42, 2), 1.6, 0.8, (x, y, z, _) => Marble(x, y, z));
            Set(s * 10, 41, 2, Block.AmbreBraise);
        }
        for (var x = -3; x <= 3; x++) Set(x, 51, 4, K(Fonds, "Pierre polie"));
    }

    private void Hands()
    {
        foreach (var s in (int[])[-1, 1])
        {
            void Stone(int a, int y, int z) => Set(s * a, y, z, Skin(s * a, y, z));
            // La paume posée à plat, les bords arrondis.
            for (var z = 18; z <= 31; z++)
            for (var a = 8; a <= 27; a++)
            for (var y = 1; y <= 10; y++)
            {
                if (y >= 8 && (a is 8 or 27 || z is 18 or 31) || y == 9 && (a < 11 || a > 24 || z < 21) || y == 10 && (a < 13 || a > 22 || z < 23 || z > 28)) continue;
                Stone(a, y, z);
            }
            // Quatre doigts bien séparés : phalanges en gradins, ongle pâle au bout.
            foreach (var (from, length) in ((int, int)[])[(8, 41), (13, 45), (18, 44), (23, 39)])
            {
                for (var z = 32; z <= length; z++)
                for (var a = from; a <= from + 3; a++)
                for (var y = 1; y <= 8; y++)
                {
                    var tall = z <= 35 ? 7 : z >= length - 2 ? 4 : 6;
                    var edge = a == from || a == from + 3;
                    if (y > tall - (edge ? 1 : 0) || z == length && (edge || y > 2)) continue;
                    Stone(a, y, z);
                }
                // La jointure, renflée et cerclée.
                for (var a = from; a <= from + 3; a++) Set(s * a, a == from || a == from + 3 ? 7 : 8, 33, K(Vallees, "Grandes dalles"));
                foreach (var a in (int[])[from + 1, from + 2])
                {
                    Set(s * a, 4, length - 1, K(Vallees, "Carrelage"));
                    Set(s * a, 4, length - 2, K(Vallees, "Carrelage"));
                }
            }
            // Le pouce, le long du chemin.
            for (var z = 21; z <= 36; z++)
            for (var a = 5; a <= 7; a++)
            for (var y = 1; y <= (z > 32 ? 3 : 5); y++)
            {
                if (y == 5 && a != 6 || z == 36 && (y > 2 || a != 6)) continue;
                Stone(a, y, z);
            }
            // La bague d'or et son ambre.
            for (var a = 13; a <= 16; a++)
            for (var y = 1; y <= 6; y++)
            {
                if (y == 6 && a is 13 or 16) continue;
                Set(s * a, y, 37, Gold(a, y, 37));
            }
            Set(s * 14, 7, 37, Block.AmbreBraise);
            Set(s * 15, 7, 37, Block.AmbreBraise);
        }
    }

    /// <summary>Les feux posés sur le géant : la nuit, son visage sort de l'ombre.</summary>
    private void NightLights()
    {
        // Sur les épaules et les genoux : chaque feu repose sur la première pierre sous lui.
        foreach (var (x, z, from) in ((int, int, int)[])[(14, -2, 58), (22, -4, 58), (13, 5, 36)])
        foreach (var s in (int[])[-1, 1])
        {
            var y = from;
            while (y > 1 && Get(s * x, y - 1, z) == Block.Air) y--;
            Set(s * x, y, z, K(Canyon, "Brasero"));
        }
        // Et des cristaux autour de l'auréole.
        foreach (var (x, y) in ((int, int)[])[(13, 50), (15, 59), (13, 68), (7, 74)])
        foreach (var s in (int[])[-1, 1])
            Set(s * x, y, -15, K(Canyon, "Grappe de cristaux"));
    }

    // ----- L'entrée et la salle -----

    private static int DoorTop(int x) => 13 - x * x / 4;

    private void Entrance()
    {
        // La façade entre les tibias : le pan de la robe, où s'ouvre la porte.
        Box(-7, 7, 1, 22, -3, 7, (x, y, z) => z == 7 && Math.Abs(x) == 7 ? Gold(x, y, z) : y == 22 ? K(Canyon, "Frise") : Robe(x, y, z));
        // Le cadre de la porte et son linteau gravé.
        Box(-6, 6, 1, 17, 8, 8, (x, y, z) => Math.Abs(x) == 6 ? K(Vallees, "Grandes dalles")
            : y >= 15 ? (y == 16 ? K(Canyon, "Pierre gravée") : K(Canyon, "Frise"))
            : K(Vallees, "Briques"));
        Box(-7, 7, 18, 18, 7, 9, K(Vallees, "Grandes dalles"));
        foreach (var x in (int[])[-7, -5, 5, 7]) Set(x, 19, 8, K(Vallees, "Borne"));
        Set(0, 19, 8, K(Canyon, "Grappe de cristaux"));
        // Le passage, à travers la robe, le trône et la montagne.
        for (var z = -19; z <= 8; z++)
        for (var x = -5; x <= 5; x++)
        {
            var a = Math.Abs(x);
            Set(x, 0, z, a <= 2 ? (x == 0 && z % 4 == 0 ? Block.Glyphe : K(Canyon, "Carrelage")) : K(Canyon, "Frise"));
            for (var y = 1; y <= 15; y++)
            {
                if (a <= 4 && y <= DoorTop(x)) Set(x, y, z, Block.Air);
                else if (z <= 7 && y <= DoorTop(a >= 5 ? 4 : x) + 2)
                    Set(x, y, z, a >= 5 ? (y == 5 ? K(Canyon, "Frise") : z % 6 == 0 ? K(Canyon, "Pierre gravée") : K(Vallees, "Briques"))
                        : K(Vallees, "Grandes dalles"));
            }
        }
        foreach (var z in (int[])[6, -3, -12])
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 4, 1, z, K(Vallees, "Socle de colonne"));
            Set(s * 4, 2, z, K(Canyon, "Brasero"));
        }
    }

    private static int Vault(int x) => 13 + (int)(10 * Math.Sqrt(Math.Max(0, 1 - Sq(x / 17.5))));

    private void Hall()
    {
        // La coque, puis le vide.
        for (var z = -55; z <= -19; z++)
        for (var x = -19; x <= 19; x++)
        {
            var a = Math.Abs(x);
            var inside = a <= 16 && z >= -52;
            var mouth = z == -19 && a <= 4;
            for (var y = 1; y <= Vault(Math.Min(a, 16)) + 3; y++)
            {
                if (inside && y <= Vault(x)) Set(x, y, z, Block.Air);
                else if (mouth && y <= DoorTop(x)) Set(x, y, z, Block.Air);
                else
                {
                    var vein = Noise.Value3(Seed + 20, x, y, z, 3);
                    Set(x, y, z, y is 1 or 2 ? K(Vallees, "Grandes dalles")
                        : y == 3 || y == 10 ? K(Canyon, "Frise")
                        // Les filons du dieu de la mine affleurent dans les murs.
                        : vein > 56000 && y < 10 ? (x * 7 + z > 0 ? Block.AmbreBraise : Block.Lunargent)
                        : y > 15 ? K(Brume, "Briques") : K(Vallees, "Briques"));
                }
            }
            // Le sol : une allée d'ambre, une grande rosace au milieu.
            var ring = x * x + (z + 34) * (z + 34);
            var floor = ring is >= 36 and <= 49 ? K(Canyon, "Mosaïque") : ring is >= 81 and <= 90 ? K(Canyon, "Briques")
                : a <= 2 ? (x == 0 && z % 4 == 0 ? Block.Glyphe : K(Canyon, "Carrelage")) : a == 3 ? K(Canyon, "Frise")
                : (x + z + 100) % 2 == 0 ? K(Vallees, "Carrelage") : K(Brume, "Grandes dalles");
            Set(x, 0, z, floor);
        }

        foreach (var z in (int[])[-23, -30, -37, -44])
        {
            // Les arcs de la voûte, et leurs lanternes.
            for (var x = -16; x <= 16; x++)
            for (var dz = -1; dz <= 0; dz++)
            for (var y = Vault(x) - 1; y <= Vault(x); y++)
                Set(x, y, z + dz, y == Vault(x) - 1 ? K(Canyon, "Grandes dalles") : K(Vallees, "Grandes dalles"));
            foreach (var x in (int[])[-5, 5])
            {
                for (var y = Vault(x) - 5; y <= Vault(x) - 2; y++) Set(x, y, z, K(Brume, "Muret (briques)"));
                Set(x, Vault(x) - 6, z, K(Canyon, "Lanterne suspendue"));
            }
            foreach (var s in (int[])[-1, 1])
            {
                // De gros piliers de géants, à deux cases de côté.
                Box(Math.Min(s * 9, s * 12), Math.Max(s * 9, s * 12), 1, 1, z - 2, z + 1, K(Canyon, "Briques"));
                Box(Math.Min(s * 10, s * 11), Math.Max(s * 10, s * 11), 2, Vault(11) - 1, z - 1, z, (x, y, _) =>
                    y is 2 or 13 ? K(Canyon, "Frise") : y == 7 ? K(Canyon, "Pierre gravée") : K(Vallees, "Pierre polie"));
                Box(Math.Min(s * 9, s * 12), Math.Max(s * 9, s * 12), 14, 14, z - 2, z + 1, K(Canyon, "Pierre ciselée"));
                Set(s * 9, 2, z + 1, K(Canyon, "Brasero"));
                Set(s * 9, 9, z, K(Canyon, "Applique", s > 0 ? 1 : 3));
            }
        }

        // Entre les piliers, de petits géants assis dans les murs.
        foreach (var z in (int[])[-27, -34, -41])
        foreach (var s in (int[])[-1, 1])
        {
            void Stone(int a, int y, int dz, Block b) => Set(s * a, y, z + dz, b);
            for (var dz = -2; dz <= 2; dz++)
            {
                for (var y = 4; y <= 11; y++) Stone(17, y, dz, y == 11 ? K(Canyon, "Frise") : K(Fonds, "Briques"));
                Stone(17, 12, dz, Math.Abs(dz) == 2 ? K(Fonds, "Briques") : K(Canyon, "Frise"));
                Stone(16, 3, dz, K(Canyon, "Grandes dalles"));
            }
            for (var dz = -1; dz <= 1; dz++)
            {
                Stone(16, 4, dz, K(Brume, "Briques"));
                Stone(16, 6, dz, K(Brume, "Briques"));
                Stone(16, 7, dz, K(Brume, "Grandes dalles"));
            }
            Stone(16, 5, -1, K(Vallees, "Pierre polie"));
            Stone(16, 5, 1, K(Vallees, "Pierre polie"));
            Stone(16, 5, 0, K(Ciel, "Pierre polie"));
            Stone(16, 6, 0, K(Ciel, "Pierre polie"));
            Stone(16, 8, 0, K(Vallees, "Pierre polie"));
            Stone(16, 9, 0, K(Canyon, "Grappe de cristaux"));
            Stone(16, 4, -2, K(Canyon, "Bougies"));
            Stone(16, 4, 2, K(Canyon, "Bougies"));
        }

        // L'estrade : deux marches basses, puis l'autel.
        for (var x = -9; x <= 9; x++)
        {
            Set(x, 1, -45, K(Vallees, "Dalle (pierre polie)"));
            for (var z = -52; z <= -46; z++) Set(x, 1, z, K(Vallees, "Grandes dalles"));
            if (Math.Abs(x) > 7) continue;
            Set(x, 2, -47, K(Vallees, "Dalle (pierre polie)"));
            for (var z = -52; z <= -48; z++) Set(x, 2, z, Math.Abs(x) == 7 ? K(Canyon, "Frise") : K(Canyon, "Carrelage"));
        }
        Set(AltarX, AltarY, AltarZ, Block.AutelDorrun);
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 5, 3, -49, K(Vallees, "Socle de colonne"));
            Set(s * 5, 4, -49, K(Canyon, "Brasero"));
            Set(s * 7, 3, -51, K(Canyon, "Grappe de cristaux"));
            Set(s * 8, 2, -50, K(Canyon, "Urne"));
            Set(s * 3, 3, -51, K(Canyon, "Stèle gravée"));
            for (var y = 4; y <= 14; y++) Set(s * 13, y, -52, K(Canyon, "Bannière"));
        }
        // Le grand disque du dieu, au fond : des anneaux d'ambre autour d'un cœur de cristal.
        for (var y = 4; y <= 22; y++)
        for (var x = -10; x <= 10; x++)
        {
            var d = Math.Sqrt(x * x + (y - 13) * (y - 13));
            if (d > 10) continue;
            Set(x, y, -53, d >= 9 ? K(Canyon, "Frise") : d >= 7.5 ? K(Ciel, "Pierre polie")
                : d >= 6 ? K(Canyon, "Pierre gravée") : d >= 3.5 ? K(Canyon, "Mosaïque") : d >= 2 ? Block.AmbreBraise : Block.Lanterne);
            var (bx, by) = (Math.Abs(x), Math.Abs(y - 13));
            if (d is >= 3.5 and < 9 && (bx == 0 || by == 0 || bx == by)) Set(x, y, -52, K(Canyon, "Panneau sculpté"));
        }
        // Une stèle d'obsidienne détache l'autel du grand disque.
        Box(-2, 2, 3, 6, -52, -52, (x, y, _) => Math.Abs(x) == 2 || y == 6 ? K(Canyon, "Frise") : K(Fonds, "Grandes dalles"));
    }

    // ----- L'allée -----

    private void Approach()
    {
        foreach (var s in (int[])[-1, 1])
        {
            foreach (var z in (int[])[41, 50])
            {
                Box(Math.Min(s * 10, s * 12), Math.Max(s * 10, s * 12), 1, 1, z - 1, z + 1, K(Brume, "Grandes dalles"));
                var tall = z == 50 ? 12 : 9;
                for (var y = 2; y <= tall; y++) Set(s * 11, y, z, y % 4 == 0 ? K(Canyon, "Pierre gravée") : K(Vallees, "Pilier"));
                Set(s * 11, tall + 1, z, K(Canyon, "Chapiteau"));
                Set(s * 11, tall + 2, z, K(Canyon, "Grappe de cristaux"));
            }
            foreach (var z in (int[])[15, 45])
            {
                Set(s * 4, 1, z, K(Vallees, "Socle de colonne"));
                Set(s * 4, 2, z, K(Canyon, "Brasero"));
            }
            // De grands feux sur le parvis, et quelques blocs tombés.
            Box(Math.Min(s * 32, s * 34), Math.Max(s * 32, s * 34), 1, 3, 30, 32, (x, y, z) => y == 3 ? K(Canyon, "Frise") : K(Vallees, "Briques"));
            Set(s * 33, 4, 31, K(Canyon, "Brasero"));
            Set(s * 29, 1, 40, K(Vallees, "Rocher"));
            Set(s * 30, 1, 8, K(Brume, "Rocher", 1));
        }
    }

    /// <summary>Le temps a passé : l'herbe sur la montagne, la mousse sur les genoux du dormeur.</summary>
    private void Weather()
    {
        for (var y = MaxY - 1; y >= 1; y--)
        for (var z = MinZ; z <= MaxZ; z++)
        for (var x = MinX; x <= MaxX; x++)
        {
            var i = Index(x, y, z);
            var b = _cells[i];
            if (b == Keep || b == (ushort)Block.Air) continue;
            var above = _cells[Index(x, y + 1, z)];
            if (above != Keep && above != (ushort)Block.Air) continue;
            var patch = Noise.Value3(Seed + 30, x, y, z, 6);
            if (_giant[i])
            {
                var hand = y <= 11 && z >= 18 && Math.Abs(x) >= 5;
                if (!hand && Blocks.IsOpaque((Block)b) && patch > 45000 && b != (ushort)Block.AmbreBraise)
                    Set(x, y, z, patch > 52000 ? Block.Mousse : Block.PierreMoussue);
                continue;
            }
            if (!IsRock((Block)b)) continue;
            // Les sommets blanchissent, les replats verdissent.
            if (y > 74 + patch / 6000) Set(x, y, z, K(Ciel, "Pierre brute"));
            else if (patch > 22000) Set(x, y, z, y > 45 ? Block.Mousse : Block.Herbe);
        }
    }

    private static bool IsRock(Block b) =>
        b is Block.Pierre or Block.Ardoise || b == K(Brume, "Pierre brute") || b == K(Vallees, "Pierre brute");

    /// <summary>Des pins accrochés aux replats : ils donnent l'échelle.</summary>
    private void Pines()
    {
        for (var cz = MinZ + 3; cz <= MaxZ - 3; cz += 5)
        for (var cx = MinX + 3; cx <= MaxX - 3; cx += 5)
        {
            var r = Noise.Hash(Seed + 31, cx, 0, cz);
            int x = cx + (int)(r % 3) - 1, z = cz + (int)((r >> 4) % 3) - 1;
            if ((r >> 8) % 100 >= 55 || Math.Abs(x) < 46 && z > -16) continue;
            var top = MaxY - 14;
            while (top > 0 && Get(x, top, z) == Block.Air) top--;
            if (top is < 2 or > 66 || Get(x, top, z) is not (Block.Herbe or Block.Mousse)) continue;
            var tall = 4 + (int)((r >> 16) % 5);
            for (var k = 1; k <= tall; k++) Set(x, top + k, z, Block.TroncSombre);
            for (var k = 2; k <= tall + 1; k++)
            {
                var half = k > tall ? 0 : k % 2 == 0 ? Math.Min(2, (tall + 1 - k) / 2 + 1) : 1;
                for (var dz = -half; dz <= half; dz++)
                for (var dx = -half; dx <= half; dx++)
                    if (Math.Abs(dx) + Math.Abs(dz) <= half + (half > 1 ? 1 : 0) && Get(x + dx, top + k, z + dz) == Block.Air)
                        Set(x + dx, top + k, z + dz, Block.AiguillesPin);
            }
        }
    }

    /// <summary>Le grand cristal d'ambre du sommet, d'où monte la colonne de lumière.</summary>
    private void Summit()
    {
        Box(-4, 4, 74, 99, SummitZ - 4, SummitZ + 4, (x, y, z) => Rock(x, y, z));
        Box(-5, 5, 100, 100, SummitZ - 5, SummitZ + 5, K(Canyon, "Frise"));
        Box(-3, 3, 101, 101, SummitZ - 3, SummitZ + 3, K(Vallees, "Grandes dalles"));
        Box(-1, 1, 102, 105, SummitZ - 1, SummitZ + 1, Block.AmbreBraise);
        Set(0, 106, SummitZ, K(Canyon, "Grappe de cristaux"));
        foreach (var (x, z) in ((int, int)[])[(-3, -3), (3, -3), (-3, 3), (3, 3)])
        {
            Set(x, 102, SummitZ + z, K(Vallees, "Colonnette"));
            Set(x, 103, SummitZ + z, K(Canyon, "Brasero"));
        }
    }
}
