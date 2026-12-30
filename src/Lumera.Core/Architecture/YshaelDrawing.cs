namespace Lumera.Core;

/// <summary>
/// Le dessin de l'arbre-sanctuaire, fait une seule fois puis recopié dans les chunks.
/// Repère : x vers l'est, y vers le haut (0 = le dallage), z vers le sud (la façade).
/// Une seule unité : le « palier », 8 blocs, la hauteur d'un niveau. Neuf paliers habités, de y = 0 à y = 72.
/// Sens des formes orientées : 0 nord, 1 est, 2 sud, 3 ouest.
/// Uniquement des additions, des produits et des racines : le même dessin sur toutes les machines.
/// </summary>
internal static partial class YshaelDrawing
{
    public const int Tier = 8, Tiers = 9, TrunkTop = Tier * Tiers;
    public const int AltarY = 3, AltarZ = -3, BeaconY = 104;
    private const long Seed = 0x59534841;
    private const int North = 0, East = 1, South = 2, West = 3;
    private const int Pres = 0, Jungle = 1, Canyon = 2, Brume = 3, Fonds = 5, Ciel = 7, Vallees = 8;

    public static readonly ShrineBox Box = new(-40, 40, -1, 103, -40, 40);

    private static readonly Lazy<(ShrineCanvas Canvas, byte[] Roof)> Lazy = new(Draw);
    public static ShrineCanvas Canvas => Lazy.Value.Canvas;

    /// <summary>Jusqu'à quelle hauteur le jour n'entre pas dans cette colonne (0 : à ciel ouvert).</summary>
    public static int Roof(int x, int z) => Box.Covers(x, z) ? Lazy.Value.Roof[(z - Box.MinZ) * (Box.MaxX - Box.MinX + 1) + x - Box.MinX] : 0;

    /// <summary>Neuf directions, tous les 40°, à partir de 20° du sud (cos et sin écrits en dur).</summary>
    public static readonly (double X, double Z)[] Nine =
    [
        (0.342, 0.940), (0.866, 0.500), (0.985, -0.174), (0.643, -0.766), (0, -1),
        (-0.643, -0.766), (-0.985, -0.174), (-0.866, 0.500), (-0.342, 0.940),
    ];

    // ----- Matières et outils -----

    private static Block K(int family, string piece, int way = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + (way < facings ? way : 0));
    }

    private static int Roll(int x, int y, int z, int salt = 0) => (int)(Noise.Hash(Seed + salt, x, y, z) % 100);

    private static double Sq(double v) => v * v;

    private sealed class Pen
    {
        public readonly ShrineCanvas C = new(Box);

        public void Set(int x, int y, int z, Block b) => C.Set(x, y, z, b);
        public ushort Get(int x, int y, int z) => C[x, y, z];
        public bool Empty(int x, int y, int z) => Get(x, y, z) is TerrainGenerator.ShrinePlan.Keep or (ushort)Block.Air;

        public void Fill(int x0, int x1, int y0, int y1, int z0, int z1, Block b) =>
            C.Fill(Math.Min(x0, x1), Math.Max(x0, x1), y0, y1, Math.Min(z0, z1), Math.Max(z0, z1), b);

        public void Ball(double cx, double cy, double cz, double rx, double ry, double rz, Func<int, int, int, Block?> block)
        {
            for (var y = (int)(cy - ry) - 1; y <= (int)(cy + ry) + 1; y++)
            for (var z = (int)(cz - rz) - 1; z <= (int)(cz + rz) + 1; z++)
            for (var x = (int)(cx - rx) - 1; x <= (int)(cx + rx) + 1; x++)
                if (Sq((x - cx) / rx) + Sq((y - cy) / ry) + Sq((z - cz) / rz) <= 1 && block(x, y, z) is { } b)
                    Set(x, y, z, b);
        }

        /// <summary>Un fuseau arrondi d'un point à un autre.</summary>
        public void Limb((double X, double Y, double Z) a, (double X, double Y, double Z) b, double ra, double rb,
            Func<int, int, int, Block?> block)
        {
            var most = Math.Max(ra, rb) + 1;
            double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, length = dx * dx + dy * dy + dz * dz;
            for (var y = (int)(Math.Min(a.Y, b.Y) - most); y <= (int)(Math.Max(a.Y, b.Y) + most); y++)
            for (var z = (int)Math.Floor(Math.Min(a.Z, b.Z) - most); z <= (int)(Math.Max(a.Z, b.Z) + most); z++)
            for (var x = (int)Math.Floor(Math.Min(a.X, b.X) - most); x <= (int)(Math.Max(a.X, b.X) + most); x++)
            {
                var t = length == 0 ? 0 : Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy + (z - a.Z) * dz) / length, 0, 1);
                var r = ra + (rb - ra) * t;
                if (Sq(x - a.X - dx * t) + Sq(y - a.Y - dy * t) + Sq(z - a.Z - dz * t) <= r * r && block(x, y, z) is { } v)
                    Set(x, y, z, v);
            }
        }

        /// <summary>Une lanterne qui pend au bout d'une chaîne, depuis un plafond.</summary>
        public void Lamp(int x, int ceiling, int z, int y)
        {
            for (var k = y + 1; k < ceiling; k++) Set(x, k, z, K(Vallees, "Treillis"));
            Set(x, y, z, K(Canyon, "Lanterne suspendue"));
        }
    }

    private static (ShrineCanvas, byte[]) Draw()
    {
        var p = new Pen();
        Trunk(p);
        Crown(p);
        Hollow(p);
        Terrace(p);
        Rooms(p);
        Branches(p);
        Bridges(p);
        Stairs(p);
        TierLanterns(p);
        GreatLanterns(p);
        GreatFox(p);

        var roof = new byte[(Box.MaxX - Box.MinX + 1) * (Box.MaxZ - Box.MinZ + 1)];
        for (var z = Box.MinZ; z <= Box.MaxZ; z++)
        for (var x = Box.MinX; x <= Box.MaxX; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            var top = 0;
            for (var y = 1; y < TrunkTop; y++)
                if (d <= Inner(y)) top = y + 1;
            roof[(z - Box.MinZ) * (Box.MaxX - Box.MinX + 1) + x - Box.MinX] = (byte)top;
        }
        return (p.C, roof);
    }
}
