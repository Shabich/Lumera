namespace Lumera.Core;

/// <summary>Les Lacs Miroirs : des plaines d'eau peu profonde, des îlots, des nénuphars-lampes et des roseaux.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>De 0 (ailleurs) à 1 (en plein lac).</summary>
    private double Lake(int x, int z) =>
        Math.Clamp((Noise.Fractal2(Seed + 70, x, z, 520, 2) - 36500) / 6000.0, 0, 1) *
        Math.Clamp(1 - Canyon(x, z) * 4, 0, 1) * Math.Clamp(1 - Mist(x, z) * 4, 0, 1) *
        // Le départ reste dans les clairières.
        Math.Clamp((Math.Sqrt((double)x * x + (double)z * z) - 320) / 160, 0, 1);

    public bool IsLake(int x, int z) => Lake(x, z) > 0.5 && HeightAt(x, z) <= WorldConst.SeaLevel + 3;

    /// <summary>Aplanit les terres jusque sous le niveau de l'eau, en laissant des îlots.</summary>
    private int FloodLake(int x, int z, int height)
    {
        var strength = Lake(x, z);
        if (strength <= 0 || height <= WorldConst.SeaLevel - 4) return height;
        var islet = Math.Clamp((Noise.Value2(Seed + 71, x, z, 34) - 42000) / 3000.0, 0, 1);
        var bed = WorldConst.SeaLevel - 3 + islet * 4;
        return (int)Math.Round(height + (bed - height) * strength);
    }

    private const int StoneCell = 26;

    /// <summary>Le portique (Roll % 5 == 0) ou la borne de cette case de 26×26, ou null.</summary>
    public (int X, int Z, ulong Roll)? LakeStoneIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 74, cx, 0, cz);
        if (r % 5 > 2) return null;
        var x = cx * StoneCell + 6 + (int)((r >> 8) % 14);
        var z = cz * StoneCell + 6 + (int)((r >> 14) % 14);
        return IsLake(x, z) && HeightAt(x, z) < WorldConst.SeaLevel && !Built(x, z) ? (x, z, r) : null;
    }

    /// <summary>Les vestiges qui sortent de l'eau : des portiques de pierre moussue et des bornes à lanterne.</summary>
    private void PlaceLakeStones(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)StoneCell);
        for (var cz = Cell(oz - 6); cz <= Cell(oz + 21); cz++)
        for (var cx = Cell(ox - 6); cx <= Cell(ox + 21); cx++)
        {
            if (LakeStoneIn(cx, cz) is not var (x, z, r)) continue;

            void Set(int wx, int y, int wz, Block block)
            {
                int lx = wx - ox, lz = wz - oz;
                if ((uint)lx < 16 && (uint)lz < 16) chunk.Set(lx, y, lz, block);
            }
            void Pillar(int wx, int wz, int top)
            {
                for (var y = HeightAt(wx, wz); y <= top; y++)
                    Set(wx, y, wz, Noise.Hash(Seed + 75, wx, y, wz) % 3 == 0 ? Block.PierreSculptee : Block.PierreMoussue);
            }

            var high = WorldConst.SeaLevel + 3 + (int)((r >> 20) % 4);
            if (r % 5 == 0)
            {
                // Un portique : deux piliers et un linteau qui déborde, une lanterne pendue au milieu.
                var alongX = (r >> 24) % 2 == 0;
                Pillar(x, z, high);
                Pillar(x + (alongX ? 4 : 0), z + (alongX ? 0 : 4), high);
                for (var i = -1; i <= 5; i++)
                    Set(x + (alongX ? i : 0), high + 1, z + (alongX ? 0 : i), i is -1 or 5 ? Block.PierreMoussue : Block.PierreSculptee);
                Set(x + (alongX ? 2 : 0), high, z + (alongX ? 0 : 2), Block.LanternePendante);
            }
            else
            {
                // Une borne : un fût et sa lanterne.
                Pillar(x, z, high - 2);
                Set(x, high - 1, z, Block.Lanterne);
            }
        }
    }
}
