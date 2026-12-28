namespace Lumera.Core;

/// <summary>Les Profondeurs : grandes cavernes de cristal, champignons-phares et lacs de lave.</summary>
public sealed partial class TerrainGenerator
{
    public const int LavaLevel = 98;

    /// <summary>Le vide de la caverne sur cette colonne (sol, hauteur libre), ou null.</summary>
    public (int Floor, int Room)? CavernAt(int x, int z)
    {
        var room = Math.Min(20, (Noise.Fractal2(Seed + 29, x, z, 260, 2) - 39000) / 300);
        if (room < 3) return null;
        var floor = 100 + (Noise.Fractal2(Seed + 30, x, z, 90, 3) - 32768) * 18 / 32768;
        return (floor, room);
    }

    private void PlaceCavern(Chunk chunk, int x, int z, int wx, int wz, int ground)
    {
        if (CavernAt(wx, wz) is not var (floor, room) || floor + room > ground - 12) return;
        for (var y = floor; y <= floor + room; y++)
            chunk.Set(x, y, z, y <= LavaLevel ? Block.Lave : Block.Air);

        var r = Noise.Hash(Seed + 31, wx, 0, wz);
        if (floor > LavaLevel)
        {
            if (r % 41 == 0)
                for (var k = 0; k <= (int)((r >> 8) % 3) && k < room; k++) chunk.Set(x, floor + k, z, Block.Cristal);
            else if (r % 23 == 1)
                chunk.Set(x, floor, z, Block.ChampignonPhare);
        }
        // Quelques cristaux pendent aussi de la voûte.
        if ((r >> 12) % 67 == 0 && room > 5)
            for (var k = 0; k <= (int)((r >> 20) % 3); k++) chunk.Set(x, floor + room - k, z, Block.Cristal);
    }
}
