namespace Lumera.Core;

/// <summary>
/// Le plan du sanctuaire de Dorrun : la montagne, la grande arche, le géant endormi assis,
/// le parvis entre ses mains et la salle de l'autel. Dessiné une seule fois, puis recopié dans les chunks.
/// Repère : x vers l'est, y vers le haut (0 = le dallage), z vers le sud, du côté de la façade.
/// Uniquement des additions, des produits et des racines : le même dessin sur toutes les machines.
/// </summary>
internal sealed partial class DorrunPlan
{
    public const int MinX = -60, MaxX = 60, MinZ = -74, MaxZ = 52, MinY = -9, MaxY = 114;
    public const int AltarX = 0, AltarY = 3, AltarZ = -64;
    public const int SummitY = 105, SummitZ = -38;
    /// <summary>« Ne rien toucher » : le terrain reste tel quel.</summary>
    public const ushort Keep = ushort.MaxValue;

    private const int Width = MaxX - MinX + 1, Depth = MaxZ - MinZ + 1;
    private const long Seed = 0x444F5252;
    /// <summary>La colonne du puits de lumière : le jour descend jusqu'à l'autel.</summary>
    private const byte Shaft = byte.MaxValue;

    private static readonly Lazy<DorrunPlan> Lazy = new(() => new DorrunPlan());
    public static DorrunPlan Instance => Lazy.Value;

    private readonly ushort[] _cells = new ushort[Width * Depth * (MaxY - MinY + 1)];
    /// <summary>Ce qui appartient au géant : la mousse s'y pose autrement que sur la montagne.</summary>
    private readonly bool[] _giant = new bool[Width * Depth * (MaxY - MinY + 1)];
    /// <summary>Par colonne : jusqu'à quelle hauteur le jour n'entre pas (0 : à ciel ouvert).</summary>
    private readonly byte[] _roof = new byte[Width * Depth];
    private bool _carvingGiant;

    public static bool Covers(int x, int z) => x is >= MinX and <= MaxX && z is >= MinZ and <= MaxZ;

    private static int Column2(int x, int z) => (z - MinZ) * Width + x - MinX;

    private void Cover(int x, int z, int height)
    {
        if (Covers(x, z) && _roof[Column2(x, z)] != Shaft) _roof[Column2(x, z)] = (byte)Math.Max(_roof[Column2(x, z)], height);
    }

    /// <summary>Vrai sur les neuf colonnes du puits de lumière.</summary>
    public bool IsShaft(int x, int z) => _roof[Column2(x, z)] == Shaft;

    public ushort this[int x, int y, int z] => _cells[Index(x, y, z)];

    /// <summary>
    /// La hauteur à partir de laquelle le jour éclaire cette colonne : sous la montagne, la voûte ;
    /// ailleurs, le dallage, même là où le parvis a entaillé une colline.
    /// </summary>
    public int Shade(int x, int z, int terrain, int ground) =>
        _roof[Column2(x, z)] switch
        {
            Shaft => ground + 3,
            > 0 and var roof => Math.Max(terrain, ground + roof),
            _ => z >= -16 && this[x, 0, z] != Keep ? Math.Min(terrain, ground) : terrain,
        };

    private static int Index(int x, int y, int z) => ((y - MinY) * Depth + z - MinZ) * Width + x - MinX;

    private static bool Inside(int x, int y, int z) => Covers(x, z) && y is >= MinY and <= MaxY;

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

    private const int Pres = 0, Jungle = 1, Canyon = 2, Brume = 3, Fonds = 5, Ciel = 7, Vallees = 8;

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

    /// <summary>Le granit rose de la peau du géant.</summary>
    private static Block Skin(int x, int y, int z) =>
        Roll(x, y, z, 3) < 3 ? K(Vallees, "Briques fissurées") : K(Vallees, "Pierre polie");

    /// <summary>La robe d'ardoise bleutée.</summary>
    private static Block Robe(int x, int y, int z) =>
        Roll(x, y, z, 4) < 4 ? K(Brume, "Briques fissurées") : K(Brume, "Briques");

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
        Feet();
        _carvingGiant = false;
        NightLights();
        Entrance();
        Interior();
        Approach();
        Smooth();
        Weather();
        Summit();
    }

    // ----- Le parvis -----

    /// <summary>La hauteur de la clef de la niche : la couronne du géant s'arrête juste en dessous.</summary>
    private const int NicheTop = 86;

    /// <summary>La demi-largeur de la grande niche à cette hauteur : droite, puis en plein cintre.</summary>
    private static double NicheHalf(int y) => y <= 48 ? 30 : y >= NicheTop ? 0 : 30 * Math.Sqrt(1 - Sq((y - 48.0) / (NicheTop - 48)));

    private void Forecourt()
    {
        for (var z = -16; z <= MaxZ; z++)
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
                Set(x, y, z, Block.Air);
            }
        }
    }

    private void Niche()
    {
        for (var y = 1; y < NicheTop; y++)
        {
            var half = NicheHalf(y);
            for (var z = -16; z <= (y > 78 ? -5 : MaxZ); z++)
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
        static double Outer(int y) => y <= 48 ? 43 : y >= 92 ? -1 : 43 * Math.Sqrt(1 - Sq((y - 48) / 44.0));
        for (var y = 1; y <= 91; y++)
        for (var x = -43; x <= 43; x++)
        {
            var a = Math.Abs(x);
            var inner = NicheHalf(y);
            if (a > Outer(y) || (y < NicheTop && a <= inner)) continue;
            // Des ressauts : l'arche s'avance en gradins et encadre le géant.
            var edge = y < NicheTop ? a - inner : 4;
            var (front, face) = edge <= 1.2 ? (-4, K(Canyon, "Frise"))
                : edge <= 3.5 ? (-2, (y + a) % 7 == 0 ? K(Canyon, "Pierre gravée") : K(Vallees, "Grandes dalles"))
                : edge <= 6 ? (-3, y % 6 == 0 ? K(Canyon, "Pierre ciselée") : K(Vallees, "Briques"))
                : edge <= 8 ? (-1, K(Canyon, "Frise"))
                : (-2, y % 6 == 0 ? K(Canyon, "Pierre ciselée") : K(Vallees, "Briques"));
            for (var z = -16; z <= front; z++) Set(x, y, z, z < front ? Rock(x, y, z) : face);
        }
        // La clef de voûte et son œil d'ambre.
        Box(-3, 3, NicheTop, 92, -4, 0, (x, y, z) => K(Vallees, "Grandes dalles"));
        Box(-4, 4, 93, 93, -4, 0, K(Canyon, "Frise"));
        Ball(0, 89, 1, 2.3, 2.3, 1.2, (_, _, _) => Block.AmbreBraise);
        Set(0, 89, 2, K(Canyon, "Grappe de cristaux"));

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
        const int Cy = HeadTop - Head1 / 2;
        for (var y = Cy - 17; y <= Cy + 16; y++)
        for (var x = -18; x <= 18; x++)
        {
            var d = Math.Sqrt(x * x + (y - Cy) * (y - Cy));
            if (Math.Abs(x) > NicheHalf(y) - 1 || y >= NicheTop - 1) continue;
            var (bx, by) = (Math.Abs(x), Math.Abs(y - Cy));
            var ray = bx == 0 || by == 0 || bx == by || bx == by * 5 / 2 || by == bx * 5 / 2;
            if (d is >= 9 and < 10.5) Set(x, y, -16, K(Canyon, "Pierre polie"));
            else if (d is >= 10.5 and < 13 && (x + y) % 5 == 0) Set(x, y, -17, Block.Glyphe);
            else if (d is >= 13.5 and < 15) Set(x, y, -16, K(Canyon, "Frise"));
            else if (ray && d is >= 15 and < 18) Set(x, y, -16, K(Canyon, "Pierre ciselée"));
        }
    }

    // ----- Le géant -----
    // Un colosse assis, comme ceux des temples anciens. Tout se mesure en « têtes » (menton → sommet du crâne) :
    // assis, il en fait 5,4 ; les épaules 2,6 de large ; le bras 1,4 ; l'avant-bras 1,2 ; la main 0,8.

    /// <summary>La hauteur de sa tête, l'unité de toute la statue.</summary>
    private const int Head1 = 12;
    /// <summary>Le dessus du socle, où se posent ses pieds.</summary>
    private const int Sole = 11;
    /// <summary>Le sommet de son crâne.</summary>
    private const int HeadTop = Sole + Head1 * 54 / 10 + 1;
    /// <summary>Le bout du socle, où s'ouvre la porte.</summary>
    private const int PlinthFront = 23;

    private void Seat()
    {
        // Le grand socle qui porte ses pieds : la porte le traverse.
        Box(-19, 19, 1, Sole - 1, -16, PlinthFront, (x, y, z) => y is 1 ? K(Fonds, "Grandes dalles")
            : y == Sole - 1 ? K(Canyon, "Frise")
            : y == 5 && z == PlinthFront && x % 3 == 0 ? K(Canyon, "Pierre gravée")
            : (Math.Abs(x) is 19 or 13 || z is PlinthFront) && (Math.Abs(x) + z) % 6 == 0 ? K(Fonds, "Pierre ciselée") : K(Fonds, "Briques"));
        // Le siège, à gradins.
        Box(-18, 18, Sole, 28, -16, -4, (x, y, z) => y == 28 ? K(Canyon, "Frise")
            : Math.Abs(x) % 9 == 0 ? K(Fonds, "Pierre ciselée") : y == 19 && x % 3 == 0 ? K(Canyon, "Pierre gravée") : K(Fonds, "Briques"));
        // Le haut dossier, contre la paroi.
        Box(-18, 18, 29, 50, -16, -15, (x, y, z) => y == 50 || Math.Abs(x) == 18 ? K(Canyon, "Frise") : K(Fonds, "Briques"));
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 18, 51, -15, K(Vallees, "Socle de colonne"));
            Set(s * 18, 52, -15, K(Canyon, "Brasero"));
            // Les deux joues du siège, plus basses que les cuisses.
            Box(Math.Min(s * 19, s * 22), Math.Max(s * 19, s * 22), 1, 27, -16, -5, (x, y, z) => y % 8 == 3 ? K(Canyon, "Briques") : K(Fonds, "Briques"));
            Box(Math.Min(s * 18, s * 23), Math.Max(s * 18, s * 23), 28, 28, -16, -4,
                (x, y, z) => Math.Abs(x) == 23 || z == -4 ? K(Canyon, "Frise") : K(Fonds, "Grandes dalles"));
            Set(s * 21, 29, -6, K(Vallees, "Socle de colonne"));
            Set(s * 21, 30, -6, K(Canyon, "Brasero"));
        }
    }

    private void Legs()
    {
        // La robe tendue sur les genoux, entre les deux cuisses.
        Box(-7, 7, 29, 32, -9, 9, Robe);
        foreach (var s in (int[])[-1, 1])
        {
            // La cuisse vient vers l'avant, le genou, puis la jambe descend droit jusqu'à la cheville.
            Limb((s * 6.8, 32.8, -9), (s * 10.3, 33.2, 10), 4.8, 4.1, (x, y, z, _) => Robe(x, y, z));
            Ball(s * 10.3, 33.2, 11, 4.3, 4.4, 4.2, (x, y, z) => y == 30 ? Gold(x, y, z) : Robe(x, y, z));
            Limb((s * 10.3, 30, 11.3), (s * 10.3, 15, 11.5), 4.1, 3, (x, y, z, t) => t is > 0.8 and < 0.9 ? Gold(x, y, z) : Skin(x, y, z));
            // Le galbe du mollet.
            Ball(s * 10.3, 25, 10.6, 4.3, 5.5, 4, Skin);
        }
        // Le pan de la robe qui retombe entre les jambes, au-dessus de la porte.
        for (var y = Sole; y <= 33; y++)
        for (var x = -5; x <= 5; x++)
        {
            var a = Math.Abs(x);
            var front = y >= 29 ? 12 : y >= 20 ? 11 : 10;
            for (var z = -4; z <= front; z++)
                Set(x, y, z, z == front && (a == 4 || y == Sole) ? Gold(x, y, z) : Robe(x, y, z));
            if (x % 3 == 0 && a != 4 && y is > Sole and < 29) Set(x, y, front, K(Brume, "Grandes dalles"));
        }
    }

    private void Torso()
    {
        // La demi-largeur : hanches, taille fine, puis la poitrine et les épaules tombantes.
        static double Half(int y) => y <= 33 ? 10 : y <= 43 ? 10 - (y - 33) * 0.16 : y <= 53 ? 8.4 + (y - 43) * 0.3 : y <= 56 ? 11.4 : 11.4 - (y - 56) * 1.6;
        for (var y = 30; y <= 60; y++)
        {
            var belt = y is >= 41 and <= 43;
            var a = Half(y) + (belt ? 0.7 : 0);
            var b = (y is >= 48 and <= 55 ? 6.4 : 5.8) + (belt ? 0.7 : 0);
            for (var z = -16; z <= -1; z++)
            for (var x = -14; x <= 14; x++)
            {
                double u = x / a, v = (z + 9) / b;
                if (u * u * u * u + v * v * v * v > 1) continue;
                // Le col croisé, bordé d'or.
                var lapel = y > 44 ? Math.Abs(Math.Abs(x) - (y - 43) * 0.45) : 9;
                Set(x, y, z, belt ? (y == 42 ? K(Canyon, "Mosaïque") : K(Canyon, "Frise")) : lapel < 0.7 ? Gold(x, y, z) : Robe(x, y, z));
            }
        }
        Ball(0, 42, -2.2, 2.2, 2, 1.2, Gold);
        Set(0, 42, -1, Block.AmbreBraise);
        // Le cou.
        for (var y = 58; y <= 65; y++)
        for (var z = -12; z <= -4; z++)
        for (var x = -4; x <= 4; x++)
            if (Sq(x / 3.6) + Sq((z + 8) / 3.8) <= 1) Set(x, y, z, y == 59 ? Gold(x, y, z) : Skin(x, y, z));
    }

    private void Arms()
    {
        foreach (var s in (int[])[-1, 1])
        {
            // L'épaule ronde, le bras qui descend jusqu'à la taille, l'avant-bras posé sur la cuisse.
            Ball(s * 12.3, 56.5, -9, 3.6, 3.4, 3.8, (x, y, z) => y == 54 ? Gold(x, y, z) : Skin(x, y, z));
            Limb((s * 12.8, 56, -9), (s * 14.8, 42, -7), 3.1, 2.6, (x, y, z, t) => t is > 0.3 and < 0.42 ? Gold(x, y, z) : Skin(x, y, z));
            Ball(s * 14.8, 41.5, -7, 2.8, 2.8, 2.8, Skin);
            Limb((s * 14.6, 40.8, -6), (s * 9.8, 39, 7), 2.7, 1.7, (x, y, z, t) => t is > 0.72 and < 0.88 ? Gold(x, y, z) : Skin(x, y, z));
        }
    }

    // ----- La tête -----

    /// <summary>La case la plus en avant du crâne, pour y poser les traits.</summary>
    private static int FaceZ(int x, int y)
    {
        for (var z = 2; z >= -8; z--)
            if (Skull(x, y, z)) return z;
        return -8;
    }

    private static bool Skull(int x, int y, int z) => Sq(x / 5.4) + Sq((y - 70) / 6.3) + Sq((z + 7.5) / 6.0) <= 1;

    private void Head()
    {
        Volume(-6, 6, HeadTop - Head1 + 1, HeadTop, -14, -1, Skull, Skin);
        // La mâchoire et le menton.
        Box(-3, 3, 64, 66, -9, -2, Skin);
        foreach (var s in (int[])[-1, 1])
        {
            // Les longues oreilles et leurs anneaux.
            Box(s * 6, s * 6, 66, 72, -9, -8, Skin);
            Set(s * 6, 65, -8, Block.AmbreBraise);
            for (var a = 2; a <= 3; a++)
            {
                var x = s * a;
                // L'arcade en surplomb, puis la paupière close, soulignée d'un trait sombre : il dort.
                Set(x, 72, FaceZ(x, 72) + 1, K(Vallees, "Escalier (pierre polie)", North + 4));
                Set(x, 70, FaceZ(x, 70), K(Vallees, "Pierre polie"));
                Set(x, 69, FaceZ(x, 69), K(Vallees, "Pierre polie"));
                Set(x, 69, FaceZ(x, 69) + 1, K(Fonds, "Dalle (briques)", 1));
            }
        }
        // Le nez droit : une arête en pente, une pointe plus large.
        var nose = FaceZ(0, 69);
        for (var y = 68; y <= 71; y++) Set(0, y, nose + 1, K(Vallees, "Grandes dalles"));
        for (var x = -1; x <= 1; x++) Set(x, 67, nose + 1, K(Vallees, "Grandes dalles"));
        Set(0, 67, nose + 2, K(Vallees, "Escalier (pierre polie)", North));
        Set(0, 68, nose + 2, K(Vallees, "Escalier (pierre polie)", North));
        // La couronne : un bandeau d'or et des pics de roche à pointe d'ambre.
        Volume(-7, 7, 74, 75, -15, 1,
            (x, y, z) => Sq(x / 5.6) + Sq((z + 7.5) / 6.2) <= 1,
            (x, y, z) => y == 74 && (x + z + 40) % 3 == 0 ? Block.AmbreBraise : K(Canyon, "Frise"));
        Set(0, 75, -1, Block.AmbreBraise);
        foreach (var (x, z, tall) in ((int, int, int)[])[(0, -3, 3), (-3, -4, 2), (3, -4, 2), (-5, -8, 1), (5, -8, 1), (0, -12, 3)])
        {
            for (var k = 0; k < tall; k++) Set(x, HeadTop - 1 + k, z, K(Canyon, "Pierre polie"));
            Set(x, HeadTop - 1 + tall, z, K(Canyon, "Grappe de cristaux"));
        }
    }

    private void Beard()
    {
        // La longue barbe claire : une tête de haut, qui s'affine sur la poitrine.
        for (var y = 51; y <= 64; y++)
        {
            var half = y >= 60 ? 3 : y >= 54 ? 2 : 1;
            for (var x = -half; x <= half; x++)
            {
                var front = Math.Abs(x) == half ? -2 : -1;
                for (var z = y >= 60 ? -5 : -4; z <= front; z++)
                    Set(x, y, z, y is 58 or 53 ? Gold(x, y, z) : Marble(x, y, z));
            }
        }
        foreach (var s in (int[])[-1, 1])
        {
            // La moustache retombe de chaque côté de la bouche close.
            Set(s, 66, FaceZ(s, 66) + 1, Marble(s, 66, 0));
            Set(s * 2, 66, FaceZ(s * 2, 66) + 1, Marble(s * 2, 66, 0));
            for (var y = 62; y <= 65; y++) Set(s * 3, y, -1, Marble(s * 3, y, -1));
            Set(s * 3, 61, -1, K(Ciel, "Dalle (pierre polie)", 1));
        }
        for (var x = -1; x <= 1; x++) Set(x, 65, FaceZ(x, 65), K(Fonds, "Pierre polie"));
    }

    // ----- Les mains et les pieds -----

    /// <summary>Un doigt sculpté (ou un orteil), allongé vers le sud.</summary>
    private static Block Finger => K(Vallees, "Doigt sculpté");
    private static Block FingerTip => K(Vallees, "Bout de doigt sculpté");

    /// <summary>Les mains, à plat sur les genoux : quatre doigts bien dessinés et le pouce.</summary>
    private void Hands()
    {
        foreach (var s in (int[])[-1, 1])
        {
            void Stone(int a, int y, int z, Block b) => Set(s * a, y, z, b);
            // La paume.
            for (var z = 7; z <= 10; z++)
            for (var a = 8; a <= 11; a++)
            {
                Stone(a, 38, z, Skin(s * a, 38, z));
                Stone(a, 39, z, z == 10 || a is 8 or 11 ? K(Vallees, "Dalle (pierre polie)") : Skin(s * a, 39, z));
            }
            // De l'index au petit doigt (le majeur est le plus long).
            foreach (var (a, end) in ((int, int)[])[(8, 15), (9, 16), (10, 15), (11, 14)])
            {
                for (var z = 11; z < end; z++) Stone(a, 38, z, Finger);
                Stone(a, 38, end, FingerTip);
            }
            // Le pouce, vers l'intérieur.
            Stone(7, 38, 7, Skin(s * 7, 38, 7));
            Stone(7, 38, 8, Skin(s * 7, 38, 8));
            for (var z = 9; z <= 11; z++) Stone(7, 38, z, z == 11 ? FingerTip : Finger);
            // Sous les doigts, le genou remonte jusqu'à eux : rien ne flotte.
            for (var z = 7; z <= 14; z++)
            for (var a = 8; a <= 11; a++)
            for (var y = 37; y >= 34 && Get(s * a, y, z) == Block.Air; y--)
                Stone(a, y, z, Robe(s * a, y, z));
        }
    }

    private void Feet()
    {
        foreach (var s in (int[])[-1, 1])
        {
            void Stone(int a, int y, int z, Block b) => Set(s * a, y, z, b);
            for (var a = 8; a <= 13; a++)
            {
                var edge = a is 8 or 13;
                // Le talon et le cou-de-pied, qui descend vers les orteils.
                for (var z = 9; z <= 19; z++)
                {
                    Stone(a, Sole, z, Skin(s * a, Sole, z));
                    if (z <= 16) Stone(a, Sole + 1, z, edge && z > 13 ? K(Vallees, "Dalle (pierre polie)") : Skin(s * a, Sole + 1, z));
                    if (z <= 13 && !edge) Stone(a, Sole + 2, z, Skin(s * a, Sole + 2, z));
                }
            }
            // Cinq orteils : le gros, double, vers l'intérieur.
            for (var z = 20; z <= 22; z++)
            {
                for (var a = 8; a <= 9; a++) Stone(a, Sole, z, z == 22 ? K(Vallees, "Dalle (pierre polie)") : Skin(s * a, Sole, z));
                for (var a = 10; a <= 13; a++)
                {
                    var end = a >= 12 ? 21 : 22;
                    if (z <= end) Stone(a, Sole, z, z == end ? FingerTip : Finger);
                }
            }
        }
    }

    /// <summary>Les feux posés sur le géant : la nuit, son visage sort de l'ombre.</summary>
    private void NightLights()
    {
        // Sur les épaules et aux coins du socle : chaque feu repose sur la première pierre sous lui.
        foreach (var (x, z, from) in ((int, int, int)[])[(13, -8, 68), (17, 21, 20), (17, 4, 20)])
        foreach (var s in (int[])[-1, 1])
        {
            var y = from;
            while (y > 1 && Get(s * x, y - 1, z) == Block.Air) y--;
            Set(s * x, y, z, K(Canyon, "Brasero"));
        }
        // Et des cristaux autour de l'auréole.
        foreach (var (x, y) in ((int, int)[])[(14, 62), (17, 70), (13, 79)])
        foreach (var s in (int[])[-1, 1])
            Set(s * x, y, -15, K(Canyon, "Grappe de cristaux"));
    }

    // ----- L'entrée et la salle -----

    private static int DoorTop(int x) => 9 - x * x / 7;

    private void Entrance()
    {
        // Le cadre de la porte, en saillie du socle, et son linteau gravé.
        Box(-6, 6, 1, Sole - 1, PlinthFront + 1, PlinthFront + 1, (x, y, z) => Math.Abs(x) == 6 ? K(Vallees, "Grandes dalles")
            : y >= Sole - 1 ? K(Canyon, "Pierre gravée")
            : K(Vallees, "Briques"));
        Box(-7, 7, Sole, Sole, PlinthFront - 1, PlinthFront + 2, K(Vallees, "Grandes dalles"));
        foreach (var x in (int[])[-7, -5, 5, 7]) Set(x, Sole + 1, PlinthFront + 1, K(Vallees, "Borne"));
        Set(0, Sole + 1, PlinthFront + 1, K(Canyon, "Grappe de cristaux"));
        for (var z = -18; z <= 2; z++)
        for (var x = -5; x <= 5; x++)
            Cover(x, z, 18);
        // Le passage, à travers le socle, le trône et la montagne.
        for (var z = -19; z <= PlinthFront + 1; z++)
        for (var x = -5; x <= 5; x++)
        {
            var a = Math.Abs(x);
            Set(x, 0, z, a <= 2 ? (x == 0 && z % 4 == 0 ? Block.Glyphe : K(Canyon, "Carrelage")) : K(Canyon, "Frise"));
            for (var y = 1; y <= Sole - 1; y++)
            {
                if (a <= 4 && y <= DoorTop(x)) Set(x, y, z, Block.Air);
                else if (z <= PlinthFront && y <= DoorTop(a >= 5 ? 4 : x) + 2)
                    Set(x, y, z, a >= 5 ? (y == 5 ? K(Canyon, "Frise") : z % 6 == 0 ? K(Canyon, "Pierre gravée") : K(Vallees, "Briques"))
                        : K(Vallees, "Grandes dalles"));
            }
        }
        foreach (var z in (int[])[18, 6, -3, -12])
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 4, 1, z, K(Vallees, "Socle de colonne"));
            Set(s * 4, 2, z, K(Canyon, "Brasero"));
        }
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
            foreach (var z in (int[])[30, 45])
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

    /// <summary>Les arêtes du géant sont adoucies : des pans inclinés et des dalles à la place des gradins.</summary>
    private void Smooth()
    {
        bool Free(int x, int y, int z) => !Inside(x, y, z) || _cells[Index(x, y, z)] is Keep or (ushort)Block.Air;
        bool Full(int x, int y, int z) => !Free(x, y, z) && Blocks.IsOpaque((Block)_cells[Index(x, y, z)]);
        var changes = new List<(int X, int Y, int Z, Block B)>();
        ReadOnlySpan<(int X, int Z, int High)> sides = [(0, 1, 0), (1, 0, 3), (0, -1, 2), (-1, 0, 1)];
        for (var y = 12; y <= 80; y++)
        for (var z = -15; z <= PlinthFront; z++)
        for (var x = -23; x <= 23; x++)
        {
            if (!Inside(x, y, z) || !_giant[Index(x, y, z)] || !Full(x, y, z)) continue;
            // Le visage garde ses traits tels qu'ils ont été dessinés.
            if (Math.Abs(x) <= 5 && y is >= 64 and <= 73 && z >= -5) continue;
            var id = (int)_cells[Index(x, y, z)];
            if (id < Kit.FirstId) continue;
            var family = (id - Kit.FirstId) / Kit.PerFamily;
            var matter = family == Brume ? "briques" : "pierre polie";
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
            else if (high >= 0) changes.Add((x, y, z, K(family, $"Escalier ({matter})", high + (down ? 4 : 0))));
        }
        foreach (var (x, y, z, b) in changes) Set(x, y, z, b);
        // Les nouvelles formes restent au géant.
        foreach (var (x, y, z, _) in changes) _giant[Index(x, y, z)] = true;
    }

    /// <summary>Le temps a passé : un peu de mousse sur le socle, les genoux et les épaules du dormeur.</summary>
    private void Weather()
    {
        for (var y = MaxY - 1; y >= 1; y--)
        for (var z = MinZ; z <= MaxZ; z++)
        for (var x = MinX; x <= MaxX; x++)
        {
            var i = Index(x, y, z);
            var b = _cells[i];
            if (!_giant[i] || b == Keep || b == (ushort)Block.Air) continue;
            var above = _cells[Index(x, y + 1, z)];
            if (above != Keep && above != (ushort)Block.Air) continue;
            var patch = Noise.Value3(Seed + 30, x, y, z, 6);
            // Le visage et les mains restent nets.
            if (y is > Sole + 3 and < 60 && Blocks.IsOpaque((Block)b) && patch > 50000 && b != (ushort)Block.AmbreBraise)
                Set(x, y, z, patch > 55000 ? Block.Mousse : Block.PierreMoussue);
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
