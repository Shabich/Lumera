namespace Lumera.Core;

/// <summary>Où se cache la cité du relief 8, et par où ses boyaux montent vers les grottes.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Il faut au moins cela de terrain au-dessus : la cité et ses boyaux ne dépassent pas y = 106.</summary>
    private const int DeepCover = 124;

    private DwarfCity? FindDeepCity(int cx, int cz)
    {
        for (var i = 0; i < DwarfTries; i++)
        {
            var r = Noise.Hash(Seed + 500, cx, i, cz);
            var x = cx * HiddenPlan.Cell + 170 + (int)(r % 301);
            var z = cz * HiddenPlan.Cell + 180 + (int)((r >> 16) % 221);
            if (Cover(x, z) is not { } cover) continue;
            var (tracks, spots) = DwarfPlan.Places(x, HiddenPlan.Floor, z);
            return new DwarfCity(x, HiddenPlan.Floor, z, cover, tracks, spots) { Deep = true, Burrows = DigBurrows(x, z) };
        }
        return null;
    }

    /// <summary>Le sol le plus bas au-dessus de l'emprise, s'il y a partout assez de terre par-dessus.</summary>
    private int? Cover(int x, int z)
    {
        var low = int.MaxValue;
        for (var dz = HiddenPlan.NorthEdge; dz <= HiddenPlan.SouthEdge; dz += 24)
        for (var dx = -HiddenPlan.HalfWidth; dx <= HiddenPlan.HalfWidth; dx += 20)
        {
            int px = x + dx, pz = z + dz;
            var h = HeightAt(px, pz);
            // Les sanctuaires et les antres restent près du sol, bien au-dessus : seule la mer profonde gêne.
            if (h < DeepCover) return null;
            low = Math.Min(low, h);
        }
        return low;
    }

    /// <summary>D'où partent les boyaux (à la hauteur des pieds au-dessus du sol), et vers où.</summary>
    private static readonly (int X, int Z, int Up, int Dx, int Dz)[] BurrowStarts =
    [
        (-104, -84, -5, -1, 0), (104, -90, 1, 1, 0), (14, -101, 1, 0, -1), (40, 180, 1, 1, 0),
    ];

    private IReadOnlyList<IReadOnlyList<BlockPos>> DigBurrows(int cx, int cz)
    {
        var all = new List<IReadOnlyList<BlockPos>>();
        for (var n = 0; n < BurrowStarts.Length; n++)
        {
            var (sx, sz, up, dx, dz) = BurrowStarts[n];
            var path = new List<BlockPos>();
            double x = cx + sx, y = HiddenPlan.Floor + up + (up < 0 ? 0 : 0), z = cz + sz;
            void Add()
            {
                var p = new BlockPos((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));
                if (path.Count == 0 || path[^1] != p) path.Add(p);
            }
            for (var k = 0; k < 12; k++, x += dx, z += dz) Add();
            // Une cheminée qui tourne sur elle-même et grimpe d'un bloc tous les deux pas.
            const double Radius = 9;
            double ax = x + dx * Radius, az = z + dz * Radius, angle = Math.Atan2(z - az, x - ax);
            var top = 98 + (int)(Noise.Hash(Seed + 501, cx, n, cz) % 4);
            while (y < top)
            {
                angle += 1 / Radius;
                (x, z) = (ax + Math.Cos(angle) * Radius, az + Math.Sin(angle) * Radius);
                y = Math.Min(top, y + 0.5);
                Add();
            }
            // Puis le plus court chemin vers une caverne, en serpentant ; faute de caverne, droit devant.
            var (tx, ty, tz) = NearestCavern(cx, cz, x, z) ?? (x + dx * 20, top, z + dz * 20);
            double fx = x, fy = y, fz = z;
            var length = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((tx - fx) * (tx - fx) + (tz - fz) * (tz - fz)) * 1.4));
            var (px, pz) = (-(tz - fz), tx - fx);
            var norm = Math.Max(1, Math.Sqrt(px * px + pz * pz));
            for (var k = 1; k <= length; k++)
            {
                var t = k / (double)length;
                var wobble = Math.Sin(t * Math.PI * 3) * 4 * Math.Sin(t * Math.PI);
                x = fx + (tx - fx) * t + px / norm * wobble;
                z = fz + (tz - fz) * t + pz / norm * wobble;
                y = fy + (ty - fy) * t;
                x = Math.Clamp(x, cx - HiddenPlan.HalfWidth + 3, cx + HiddenPlan.HalfWidth - 3);
                z = Math.Clamp(z, cz + HiddenPlan.NorthEdge + 3, cz + HiddenPlan.SouthEdge - 3);
                Add();
            }
            all.Add(path);
        }
        return all;
    }

    private (double X, double Y, double Z)? NearestCavern(int cx, int cz, double x, double z)
    {
        if (!Options.Caves) return null;
        for (var far = 6; far <= 60; far += 6)
        for (var a = 0; a < 16; a++)
        {
            var px = x + Math.Cos(a * Math.Tau / 16) * far;
            var pz = z + Math.Sin(a * Math.Tau / 16) * far;
            if (Math.Abs(px - cx) > HiddenPlan.HalfWidth - 3 || pz - cz < HiddenPlan.NorthEdge + 3 || pz - cz > HiddenPlan.SouthEdge - 3) continue;
            if (CavernAt((int)Math.Floor(px), (int)Math.Floor(pz)) is var (floor, _) && floor <= 102)
                return (px, Math.Max(floor, LavaLevel + 1), pz);
        }
        return null;
    }
}
