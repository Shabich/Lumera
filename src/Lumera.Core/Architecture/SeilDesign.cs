namespace Lumera.Core;

/// <summary>
/// Le dessin du sanctuaire de Séïl, fait une seule fois puis recopié dans les chunks.
/// Repère : x vers l'est, y vers le haut (0 = le dallage central), z vers le sud. Le vent souffle vers l'est :
/// bannières, voile et robe de la déesse s'envolent de ce côté.
/// Uniquement des additions, des produits et des racines : le même dessin sur toutes les machines.
/// </summary>
internal sealed partial class SeilDesign
{
    public const int MinX = -58, MaxX = 58, MinZ = -60, MaxZ = 64, MinY = -34, MaxY = 82;
    public const int Lift = 20;
    public const int LadderZ = 60;
    /// <summary>Le dallage du quai d'arrivée, en haut de l'échelle.</summary>
    private const int QuayY = -3;
    private const ushort Keep = ushort.MaxValue;
    private const long Seed = 0x5345494C;

    private const int Width = MaxX - MinX + 1, Depth = MaxZ - MinZ + 1;
    private static readonly Lazy<SeilDesign> Lazy = new(() => new SeilDesign());
    public static SeilDesign Instance => Lazy.Value;

    private readonly ushort[] _cells = new ushort[Width * Depth * (MaxY - MinY + 1)];
    /// <summary>Ce qui appartient à la statue : on l'arrondit ensuite.</summary>
    private readonly bool[] _statue = new bool[Width * Depth * (MaxY - MinY + 1)];
    private bool _carving;

    private static int Index(int x, int y, int z) => ((y - MinY) * Depth + z - MinZ) * Width + x - MinX;

    private static bool Inside(int x, int y, int z) =>
        x is >= MinX and <= MaxX && y is >= MinY and <= MaxY && z is >= MinZ and <= MaxZ;

    public ushort this[int x, int y, int z] => Inside(x, y, z) ? _cells[Index(x, y, z)] : Keep;

    private void Set(int x, int y, int z, Block b)
    {
        if (!Inside(x, y, z)) return;
        var i = Index(x, y, z);
        _cells[i] = (ushort)b;
        _statue[i] = _carving && b != Block.Air;
    }

    private bool Free(int x, int y, int z) => this[x, y, z] is Keep or (ushort)Block.Air;

    private void Box(int x0, int x1, int y0, int y1, int z0, int z1, Block b)
    {
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
            Set(x, y, z, b);
    }

    private void Box(int x0, int x1, int y0, int y1, int z0, int z1, Func<int, int, int, Block> b)
    {
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
            Set(x, y, z, b(x, y, z));
    }

    // ----- Matières -----

    private const int Pres = 0, Canyon = 2, Brume = 3, Fonds = 5, Mer = 6, Ciel = 7, Vallees = 8;

    private const int North = 0, East = 1, South = 2, West = 3;

    private static Block K(int family, string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + (way < facings ? way : 0));
    }

    private static Block Stairs(int family, string matter, int high, bool upside = false) =>
        K(family, $"Escalier ({matter})", high + (upside ? 4 : 0));

    private static int Roll(int x, int y, int z, int salt = 0) => (int)(Noise.Hash(Seed + salt, x, y, z) % 100);

    private static double Sq(double v) => v * v;

    /// <summary>Un angle sans trigonométrie, de 0 à 4 (un tour) : 0 à l'est, 1 au sud, 2 à l'ouest, 3 au nord.</summary>
    private static double Turn(double x, double z)
    {
        var sum = Math.Abs(x) + Math.Abs(z);
        if (sum == 0) return 0;
        var a = z / sum;
        return x < 0 ? 2 - a : z < 0 ? 4 + a : a;
    }

    /// <summary>La roche des îles, comme la nature la fait : strates, veines claires, coulées de mousse.</summary>
    private static Block Stone(int x, int y, int z)
    {
        if (Noise.Value3(Seed + 1, x, y / 3, z, 4) > 39000) return Block.Feuillage;
        var band = (y + 400 + Noise.Value2(Seed + 2, x, z, 23) / 8000) % 17;
        if (band is 0 or 1) return Block.Ardoise;
        if (Noise.Value3(Seed + 3, x, y, z, 4) > 52000 || Roll(x, y, z, 4) < 1) return Block.PierrePlume;
        return band == 9 ? Block.Pierre : Block.RocheCeleste;
    }

    /// <summary>Ajoute dans le vide seulement.</summary>
    private void Grow(int x, int y, int z, Block b)
    {
        if (Inside(x, y, z) && this[x, y, z] == Keep) Set(x, y, z, b);
    }

    private SeilDesign()
    {
        Array.Fill(_cells, Keep);
        Clearings();
        Ring();
        Terrace();
        Root();
        Hall();
        Crypt();
        Pavilions();
        Wheel();
        Statue();
        Bridges();
        Chains();
        Banners();
        Smooth();
        Doorways();
    }

    // ----- Les îles -----

    /// <summary>
    /// Une île flottante dessinée comme celles du ciel : épaules rondes, pointe déchiquetée, racines et lianes.
    /// Son dessus est plat à la hauteur <paramref name="top"/>.
    /// </summary>
    private void Islet(int cx, int top, int cz, int radius, int depth, int salt)
    {
        var reach = radius * 3 / 2 + 2;
        for (var z = cz - reach; z <= cz + reach; z++)
        for (var x = cx - reach; x <= cx + reach; x++)
        {
            double dx = x - cx, dz = z - cz, d2 = dx * dx + dz * dz;
            var wide = radius * (1 + (Noise.Value2(Seed + 10 + salt, x, z, 7) - 32768) / 150000.0);
            var needle = Noise.Hash(Seed + 11, x / 2, salt, z / 2) % 8 == 0;
            var lowest = int.MaxValue;
            for (var d = 0; d <= depth + 8; d++)
            {
                var y = top - d;
                var ratio = 1 - 0.8 * d * d / ((double)depth * depth);
                if (d < 2) ratio -= (2 - d) * 0.04;
                ratio += (Noise.Value3(Seed + 12 + salt, x, y / 3, z, 5) - 32768) / 85000.0;
                ratio += (Noise.Value3(Seed + 13, x, y, z, 3) - 32768) / 300000.0;
                if (needle && d > depth * 2 / 3) ratio += 0.18;
                if (ratio <= 0 || d2 > Sq(wide * ratio)) continue;
                var block = d == 0 ? Block.Mousse : d < 3 ? Block.Terre : Stone(x, y, z);
                if (d == 0 && Noise.Value2(Seed + 14, x, z, 9) > 30000) block = Block.Herbe;
                Set(x, y, z, block);
                lowest = y;
            }
            if (lowest == int.MaxValue) continue;

            // Des touffes débordent du bord, des lianes pendent dessous.
            var h = Noise.Hash(Seed + 15, x, salt, z);
            if (d2 > Sq(wide - 2.2) && h % 7 == 0) Tuft(x, top - (int)(h >> 8) % 4, z, 1 + (int)((h >> 12) % 2));
            if (h % 5 == 1)
            {
                var length = 2 + (int)((h >> 8) % ((h >> 16) % 4 == 0 ? 15u : 7u));
                var vine = (h >> 20) % 3 == 0 ? Block.Liane : Block.Racines;
                for (var k = 1; k <= length; k++) Grow(x, lowest - k, z, vine);
                if ((h >> 24) % 5 == 0) Grow(x, lowest - length - 1, z, Block.LanternePendante);
            }
            else if (h % 61 == 2) Grow(x, lowest - 1, z, Block.CristalAzur);
        }
    }

    /// <summary>Une boule de feuillage aplatie et dentelée, d'où pendent des lianes.</summary>
    private void Tuft(int cx, int cy, int cz, int radius, Block leaves = Block.Feuillage)
    {
        for (var dz = -radius; dz <= radius; dz++)
        for (var dx = -radius; dx <= radius; dx++)
        {
            for (var dy = -radius / 2; dy <= radius * 2 / 3 + 1; dy++)
            {
                var limit = radius * radius + (int)(Noise.Hash(Seed + 16, cx + dx, cy + dy, cz + dz) % 3) - 1;
                if (dx * dx + dz * dz + dy * dy * 3 <= limit) Grow(cx + dx, cy + dy, cz + dz, leaves);
            }
            var h = Noise.Hash(Seed + 17, cx + dx, cy, cz + dz);
            if (h % 8 != 0) continue;
            for (var k = 1; k <= 1 + (int)((h >> 8) % 5); k++) Grow(cx + dx, cy - radius / 2 - k, cz + dz, Block.Liane);
        }
    }

    /// <summary>Un arbre des îles.</summary>
    private void Tree(int x, int y, int z, int trunk, Block leaves)
    {
        for (var k = 1; k <= trunk; k++) Set(x, y + k, z, Block.Tronc);
        Tuft(x, y + trunk, z, 2 + trunk / 4, leaves);
        Tuft(x + 1, y + trunk - 2, z - 1, 2, leaves);
    }

    /// <summary>Les six îles de la couronne : sud (le quai), puis en tournant par l'est.</summary>
    private static readonly (int X, int Y, int Z, int Radius)[] Crown =
    [
        (0, QuayY, 43, 11), (39, 1, 22, 10), (39, 5, -23, 10), (0, 8, -46, 11), (-39, 5, -23, 10), (-39, 1, 22, 10),
    ];

    private void Ring()
    {
        for (var i = 0; i < Crown.Length; i++)
        {
            var (x, y, z, r) = Crown[i];
            Clear(x, z, r - 1, y + 1, y + 9);
            Islet(x, y, z, r, r + 7, i * 7);
        }
        // De petits rochers en orbite entre les grandes îles.
        foreach (var (x, y, z, r) in ((int, int, int, int)[])
                 [(21, -6, 41, 3), (-23, -3, 40, 2), (50, -4, 1, 3), (-49, 2, -3, 3), (22, 0, -48, 2), (-22, 4, -45, 3),
                  (52, 10, -38, 2), (-52, -8, 36, 2), (16, -13, 30, 2), (-31, -12, -4, 3), (33, -10, -5, 2)])
        {
            Islet(x, y, z, r, r + 2, 100 + x);
            Tuft(x, y + 1, z, 1);
        }
    }

    private void Clear(int cx, int cz, int radius, int y0, int y1)
    {
        for (var z = -radius; z <= radius; z++)
        for (var x = -radius; x <= radius; x++)
            if (x * x + z * z <= radius * radius + radius)
                Box(cx + x, cx + x, y0, y1, cz + z, cz + z, Block.Air);
    }

    /// <summary>Les arbres de l'île d'accueil ne traversent pas le sanctuaire.</summary>
    private void Clearings()
    {
        Clear(0, 0, 17, -Lift + 4, -4);
        Clear(0, 0, 21, -1, 6);
    }

    // ----- Ponts et chaînes -----

    /// <summary>Un demi-bloc de tablier dont le dessus est à <paramref name="half"/> demi-blocs.</summary>
    private void Deck(int x, int z, int half, int family = Ciel, string matter = "planches")
    {
        var odd = (half & 1) != 0;
        var y = odd ? (half - 1) / 2 : half / 2 - 1;
        Set(x, y, z, K(family, $"Dalle ({matter})", odd ? 0 : 1));
        for (var k = 1; k <= 3; k++) Set(x, y + k, z, Block.Air);
    }

    /// <summary>
    /// Un pont suspendu entre deux dallages : le tablier descend doucement au milieu, avec ses cordages,
    /// ses poteaux et des lianes qui pendent.
    /// </summary>
    private void Bridge((int X, int Y, int Z) a, (int X, int Y, int Z) b, int skipA, int skipB)
    {
        double dx = b.X - a.X, dz = b.Z - a.Z, length = Math.Sqrt(dx * dx + dz * dz);
        double ux = dx / length, uz = dz / length;
        double from = skipA, to = length - skipB, span = to - from;
        var sag = span > 16 ? 1.0 : 0.4;
        var cells = new Dictionary<(int, int), (int Half, double Side, double Along)>();
        for (var z = Math.Min(a.Z, b.Z) - 3; z <= Math.Max(a.Z, b.Z) + 3; z++)
        for (var x = Math.Min(a.X, b.X) - 3; x <= Math.Max(a.X, b.X) + 3; x++)
        {
            double along = (x - a.X) * ux + (z - a.Z) * uz, side = Math.Abs((x - a.X) * uz - (z - a.Z) * ux);
            if (along < from - 0.5 || along > to + 0.5 || side > 2.3) continue;
            var t = Math.Clamp((along - from) / span, 0, 1);
            var y = a.Y + 1 + (b.Y - a.Y) * t - sag * 4 * t * (1 - t);
            cells[(x, z)] = ((int)Math.Round(y * 2), side, along);
        }
        foreach (var ((x, z), (half, side, along)) in cells)
        {
            var edge = side > 1.35;
            var y = (half & 1) != 0 ? (half - 1) / 2 : half / 2 - 1;
            Deck(x, z, half, edge ? Vallees : Ciel);
            if (!edge) continue;
            // Le garde-corps, sur les planches de rive.
            var post = (int)Math.Round(along) % 6 == 0;
            Set(x, y + 1, z, K(Vallees, "Clôture"));
            if (post)
            {
                Set(x, y + 2, z, K(Vallees, "Poteau"));
                if ((int)Math.Round(along) % 12 == 0) Set(x, y + 3, z, K(Ciel, "Lanterne suspendue"));
            }
            var h = Noise.Hash(Seed + 20, x, y, z);
            if (h % 4 == 0)
                for (var k = 1; k <= 1 + (int)((h >> 8) % 4); k++) Grow(x, y - k, z, Block.Liane);
        }
    }

    private void Bridges()
    {
        for (var i = 0; i < Crown.Length; i++)
        {
            var (a, b) = (Crown[i], Crown[(i + 1) % Crown.Length]);
            Bridge((a.X, a.Y, a.Z), (b.X, b.Y, b.Z), a.Radius - 3, b.Radius - 3);
        }
        // Les trois ponts qui mènent au cœur.
        Bridge((0, 0, 0), (0, QuayY, 43), 20, 8);
        Bridge((0, 0, 0), (39, 1, 22), 20, 7);
        Bridge((0, 0, 0), (-39, 1, 22), 20, 7);
        // Le quai, jusqu'à l'échelle du vent.
        for (var z = 50; z <= LadderZ - 1; z++)
        for (var x = -3; x <= 3; x++)
        {
            Deck(x, z, 2 * (QuayY + 1), Math.Abs(x) == 3 ? Vallees : Ciel);
            if (Math.Abs(x) != 3) continue;
            Set(x, QuayY + 1, z, K(Vallees, "Clôture"));
            if (z % 3 != 0) continue;
            Set(x, QuayY + 2, z, K(Vallees, "Poteau"));
            Set(x, QuayY + 3, z, K(Ciel, "Lampadaire"));
        }
    }

    /// <summary>Une chaîne pendante : des maillons sombres, à plat puis debout, d'un point à un autre.</summary>
    private void Chain((int X, int Y, int Z) a, (int X, int Y, int Z) b, double sag)
    {
        int dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
        var steps = 3 * Math.Max(Math.Max(Math.Abs(dx), Math.Abs(dz)), Math.Abs(dy) + (int)sag * 2);
        var (px, py, pz) = a;
        var count = 0;
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (double)steps;
            var x = (int)Math.Round(a.X + dx * t);
            var y = (int)Math.Round(a.Y + dy * t - sag * 4 * t * (1 - t));
            var z = (int)Math.Round(a.Z + dz * t);
            // Un pas à la fois : les maillons se touchent.
            while (px != x || py != y || pz != z)
            {
                var vertical = py != y;
                if (vertical) py += Math.Sign(y - py);
                else if (px != x) px += Math.Sign(x - px);
                else pz += Math.Sign(z - pz);
                var link = ++count % 3 == 0 ? K(Fonds, "Pierre ciselée")
                    : vertical ? K(Fonds, "Pilier") : K(Fonds, "Colonnette");
                if (!vertical && count % 3 != 0) link = K(Fonds, "Poutre", Math.Abs(dx) >= Math.Abs(dz) ? 0 : 1);
                // Une chaîne ne traverse ni les salles ni les ponts.
                if (this[px, py, pz] == Keep) Set(px, py, pz, link);
            }
        }
    }

    private void Chains()
    {
        for (var i = 0; i < Crown.Length; i++)
        {
            var (a, b) = (Crown[i], Crown[(i + 1) % Crown.Length]);
            double dx = b.X - a.X, dz = b.Z - a.Z, length = Math.Sqrt(dx * dx + dz * dz);
            var (ax, az) = ((int)Math.Round(a.X + dx * 7 / length), (int)Math.Round(a.Z + dz * 7 / length));
            var (bx, bz) = ((int)Math.Round(b.X - dx * 7 / length), (int)Math.Round(b.Z - dz * 7 / length));
            Chain((ax, a.Y - 8, az), (bx, b.Y - 8, bz), 7);
            // Chaque île est aussi amarrée au cœur.
            double far = Math.Sqrt((double)a.X * a.X + (double)a.Z * a.Z);
            Chain(((int)Math.Round(a.X - a.X * 6 / far), a.Y - 9, (int)Math.Round(a.Z - a.Z * 6 / far)),
                ((int)Math.Round(a.X * 14 / far), -8, (int)Math.Round(a.Z * 14 / far)), 4);
        }
    }

    /// <summary>Un mât et sa longue flamme, qui ondule vers l'est.</summary>
    private void Banner(int x, int y, int z, int height, int length, int family)
    {
        Set(x, y + 1, z, K(Ciel, "Socle de colonne"));
        for (var k = 2; k <= height; k++) Set(x, y + k, z, K(Vallees, "Colonnette"));
        Set(x, y + height + 1, z, K(Canyon, "Grappe de cristaux"));
        for (var k = 1; k <= length; k++)
        {
            // La vague de l'étoffe : un bloc de côté et de hauteur, en rythme.
            var wave = (k % 8) switch { 2 or 3 => 1, 6 or 7 => -1, _ => 0 };
            var drop = k / 5;
            var tall = Math.Max(1, 4 - k * 4 / (length + 1));
            for (var j = 0; j < tall; j++)
                Grow(x + k, y + height - j - drop, z + wave,
                    K(family, j == 0 || j == tall - 1 && tall > 2 ? "Étoffe brodée" : "Étoffe"));
        }
    }

    private void Banners()
    {
        foreach (var (x, y, z, h, l, f) in ((int, int, int, int, int, int)[])
                 [(6, QuayY, 50, 13, 9, Ciel), (-6, QuayY, 50, 13, 4, Ciel),
                  (44, 1, 24, 15, 11, Canyon), (44, 5, -27, 18, 11, Ciel), (-44, 5, -27, 18, 12, Canyon), (-45, 1, 20, 15, 11, Ciel),
                  (5, 8, -52, 17, 13, Ciel), (-5, 8, -52, 17, 4, Canyon),
                  (17, 0, 9, 14, 8, Ciel), (-19, 0, 6, 14, 5, Ciel)])
            Banner(x, y, z, h, l, f);
    }
}
