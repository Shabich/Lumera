namespace Lumera.Core;

/// <summary>La Jungle-Cathédrale : mousse de voûte, arbres colossaux, lianes et lanternes pendantes.</summary>
public sealed partial class TerrainGenerator
{
    private const int GiantCell = 24, CrownRadius = 9;

    public bool IsJungle(int x, int z) => IsJungle(x, z, HeightAt(x, z));

    private bool IsJungle(int x, int z, int height) =>
        height > WorldConst.SeaLevel + 2 && height < 240 && Canyon(x, z) <= 0 && Mist(x, z) <= 0 && Lake(x, z) <= 0 && Noise.Fractal2(Seed + 22, x, z, 480, 2) > 40000;

    /// <summary>Le tronc (centre) et sa hauteur pour cette case de 24×24, ou null.</summary>
    public (int X, int Ground, int Z, int Height)? GiantTreeIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 23, cx, 0, cz);
        var x = cx * GiantCell + 4 + (int)(r % 16);
        var z = cz * GiantCell + 4 + (int)((r >> 8) % 16);
        var ground = HeightAt(x, z);
        return IsJungle(x, z, ground) && !InVillage(x, z) ? (x, ground, z, 22 + (int)((r >> 16) % 20)) : null;
    }

    private void PlaceGiantTrees(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)GiantCell);
        for (var cz = Cell(oz - CrownRadius); cz <= Cell(oz + 15 + CrownRadius); cz++)
        for (var cx = Cell(ox - CrownRadius); cx <= Cell(ox + 15 + CrownRadius); cx++)
        {
            if (GiantTreeIn(cx, cz) is not { } tree) continue;
            int tx = tree.X - ox, tz = tree.Z - oz, top = tree.Ground + tree.Height;

            // La couronne : trois disques, avec des lianes et des lanternes qui en pendent.
            for (var dz = -CrownRadius; dz <= CrownRadius; dz++)
            for (var dx = -CrownRadius; dx <= CrownRadius; dx++)
            {
                var d = dx * dx + dz * dz;
                if (d > CrownRadius * CrownRadius) continue;
                Leaf(chunk, tx + dx, top, tz + dz);
                if (d <= 49) Leaf(chunk, tx + dx, top + 1, tz + dz);
                if (d <= 20) Leaf(chunk, tx + dx, top + 2, tz + dz);
                var h = Noise.Hash(Seed + 24, tree.X + dx, 0, tree.Z + dz);
                if (d < 9 || h % 11 != 0) continue;
                var length = 2 + (int)((h >> 8) % 12);
                for (var k = 1; k <= length; k++) Hang(chunk, tx + dx, top - k, tz + dz, Block.Liane);
                if ((h >> 16) % 3 == 0) Hang(chunk, tx + dx, top - length - 1, tz + dz, Block.LanternePendante);
            }

            // Le tronc, large de trois blocs, et ses racines.
            for (var dz = -1; dz <= 1; dz++)
            for (var dx = -1; dx <= 1; dx++)
            for (var y = tree.Ground - 2; y <= top; y++)
                Put(chunk, tx + dx, y, tz + dz, Block.TroncVoute);
            foreach (var (dx, dz) in ((int, int)[])[(2, 1), (-2, -1), (1, -2), (-1, 2)])
            for (var y = tree.Ground - 2; y <= tree.Ground + 3; y++)
                Put(chunk, tx + dx, y, tz + dz, Block.TroncVoute);

            // Une liane continue, du sol au-dessus de la couronne : le chemin pour monter.
            for (var y = tree.Ground + 1; y <= top + 1; y++) Put(chunk, tx + 2, y, tz, Block.Liane);
        }
    }

    private static void Leaf(Chunk chunk, int x, int y, int z)
    {
        if ((uint)x < 16 && (uint)z < 16 && chunk.Get(x, y, z) is Block.Air or Block.Liane or Block.LanternePendante)
            chunk.Set(x, y, z, Block.FeuillageVoute);
    }

    private static void Hang(Chunk chunk, int x, int y, int z, Block b)
    {
        if ((uint)x < 16 && (uint)z < 16 && chunk.Get(x, y, z) == Block.Air) chunk.Set(x, y, z, b);
    }
}
