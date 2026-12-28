namespace Lumera.Core;

/// <summary>Les Pics de Brume : aiguilles de pierre pâle, cascades et pins penchés.</summary>
public sealed partial class TerrainGenerator
{
    private const int NeedleCell = 26, PineCell = 7;

    /// <summary>De 0 (ailleurs) à 1 (en plein dans les pics).</summary>
    private double Mist(int x, int z) =>
        Math.Clamp((Noise.Fractal2(Seed + 60, x, z, 560, 2) - 40000) / 2500.0, 0, 1) *
        Math.Clamp(1 - Canyon(x, z) * 4, 0, 1) *
        // Le départ reste dans les clairières.
        Math.Clamp((Math.Sqrt((double)x * x + (double)z * z) - 320) / 160, 0, 1);

    public bool IsMist(int x, int z) => Mist(x, z) > 0.5 && HeightAt(x, z) > WorldConst.SeaLevel + 2;

    /// <summary>L'aiguille d'une case de 26×26 : centre, rayon, hauteur, et le côté de sa cascade (-1 : aucune).</summary>
    public (int X, int Z, int Radius, int Height, int Fall)? NeedleIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 61, cx, 0, cz);
        if (r % 4 == 0) return null;
        var x = cx * NeedleCell + 5 + (int)((r >> 2) % 16);
        var z = cz * NeedleCell + 5 + (int)((r >> 6) % 16);
        if (Mist(x, z) <= 0.5) return null;
        var height = 18 + (int)((r >> 13) % 44);
        return (x, z, 4 + (int)((r >> 10) % 6), height, height > 30 && (r >> 20) % 3 == 0 ? (int)((r >> 22) % 4) : -1);
    }

    private static int NeedleDiv(int a) => (int)Math.Floor(a / (double)NeedleCell);

    /// <summary>Ce que l'aiguille la plus haute ajoute ici, et si l'on est sur son sommet.</summary>
    private (double Add, bool Top) Needle(int x, int z)
    {
        double add = 0;
        var top = false;
        var jitter = (Noise.Value2(Seed + 62, x, z, 5) / 65536.0 - 0.5) * 2.5;
        for (var cz = NeedleDiv(z) - 1; cz <= NeedleDiv(z) + 1; cz++)
        for (var cx = NeedleDiv(x) - 1; cx <= NeedleDiv(x) + 1; cx++)
        {
            if (NeedleIn(cx, cz) is not { } n) continue;
            var d = Math.Sqrt((x - n.X) * (x - n.X) + (z - n.Z) * (z - n.Z)) + jitter;
            var part = Math.Clamp((n.Radius - d) / (n.Radius * 0.4), 0, 1);
            if (part * n.Height > add) (add, top) = (part * n.Height, part >= 1);
        }
        return (add, top);
    }

    private int RaiseMist(int x, int z, int height)
    {
        var strength = Mist(x, z) * Math.Clamp((height - WorldConst.SeaLevel - 2) / 8.0, 0, 1);
        return strength <= 0 ? height : height + (int)(strength * (12 + Needle(x, z).Add));
    }

    private void PlaceMist(Chunk chunk, int ox, int oz)
    {
        // Les cascades, et leur bassin au pied.
        for (var cz = NeedleDiv(oz - NeedleCell); cz <= NeedleDiv(oz + 15 + NeedleCell); cz++)
        for (var cx = NeedleDiv(ox - NeedleCell); cx <= NeedleDiv(ox + 15 + NeedleCell); cx++)
        {
            if (NeedleIn(cx, cz) is not { Fall: >= 0 } n) continue;
            var (dx, dz) = n.Fall switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) };
            var pool = (X: n.X + dx * (n.Radius + 4), Z: n.Z + dz * (n.Radius + 4));
            // Pas de cascade au-dessus de la mer : il n'y a pas d'aiguille.
            if (HeightAt(n.X, n.Z) <= WorldConst.SeaLevel + 12) continue;
            if (pool.X + 4 >= ox && pool.X - 4 <= ox + 15 && pool.Z + 4 >= oz && pool.Z - 4 <= oz + 15)
            {
                var level = HeightAt(n.X + dx * (n.Radius + 2), n.Z + dz * (n.Radius + 2));
                for (var z = -3; z <= 3; z++)
                for (var x = -3; x <= 3; x++)
                {
                    if (x * x + z * z > 10) continue;
                    int wx = pool.X + x, wz = pool.Z + z, h = HeightAt(wx, wz);
                    // Là où le sol est plus bas, l'eau ne tiendrait pas.
                    if (h < level) continue;
                    for (var y = level + 1; y <= h + 3; y++) Put(chunk, wx - ox, y, wz - oz, Block.Air);
                    Put(chunk, wx - ox, level, wz - oz, Block.Eau);
                    Put(chunk, wx - ox, level - 1, wz - oz, Block.Eau);
                }
            }
            for (var s = n.Radius / 2; s <= n.Radius + 2; s++)
            for (var side = 0; side < 2; side++)
            {
                int wx = n.X + dx * s + dz * side, wz = n.Z + dz * s + dx * side;
                if ((uint)(wx - ox) >= 16 || (uint)(wz - oz) >= 16) continue;
                var h = HeightAt(wx, wz);
                for (var y = h + 1; y <= Math.Max(h + 1, HeightAt(wx - dx, wz - dz)); y++)
                    Put(chunk, wx - ox, y, wz - oz, Block.Eau);
            }
        }

        // Les pins, penchés par le vent, là où le sol est à peu près plat.
        static int Cell(int a) => (int)Math.Floor(a / (double)PineCell);
        for (var cz = Cell(oz - 8); cz <= Cell(oz + 23); cz++)
        for (var cx = Cell(ox - 8); cx <= Cell(ox + 23); cx++)
        {
            var r = Noise.Hash(Seed + 63, cx, 0, cz);
            if (r % 3 != 0) continue;
            var x = cx * PineCell + 1 + (int)((r >> 4) % 5);
            var z = cz * PineCell + 1 + (int)((r >> 8) % 5);
            if (Mist(x, z) <= 0.5) continue;
            var ground = HeightAt(x, z);
            if (ground <= WorldConst.SeaLevel + 2 || Math.Abs(HeightAt(x + 1, z) - ground) > 1 ||
                Math.Abs(HeightAt(x, z + 1) - ground) > 1 || Math.Abs(HeightAt(x - 1, z) - ground) > 1) continue;
            var (dx, dz) = ((r >> 12) % 4) switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) };
            var trunk = 4 + (int)((r >> 16) % 4);
            int tx = x, tz = z;
            for (var y = 1; y <= trunk; y++)
            {
                if (y % 2 == 0) (tx, tz) = (tx + dx, tz + dz);
                // Deux blocs au coude, pour que le tronc reste d'un seul tenant.
                if (y % 2 == 0) Put(chunk, tx - dx - ox, ground + y, tz - dz - oz, Block.Tronc);
                Put(chunk, tx - ox, ground + y, tz - oz, Block.Tronc);
            }
            void Pad(int px, int y, int pz, int radius)
            {
                for (var b = -radius; b <= radius; b++)
                for (var a = -radius; a <= radius; a++)
                {
                    int lx = px + a - ox, lz = pz + b - oz;
                    if (a * a + b * b <= radius * radius + 1 && (uint)lx < 16 && (uint)lz < 16 && chunk.Get(lx, y, lz) == Block.Air)
                        chunk.Set(lx, y, lz, Block.AiguillesPin);
                }
            }
            Pad(tx + dx, ground + trunk, tz + dz, 3);
            Pad(tx + dx, ground + trunk + 1, tz + dz, 2);
            Pad(x - dx, ground + trunk - 2, z - dz, 1);
        }
    }
}
