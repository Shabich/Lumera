namespace Lumera.Core;

/// <summary>Les fonds marins : sable, prairies, forêts d'algues et récifs de coraux.</summary>
public sealed partial class TerrainGenerator
{
    private void PlaceReef(Chunk chunk, int x, int z, int wx, int wz, int floor)
    {
        var depth = WorldConst.SeaLevel - floor;
        if (chunk.Get(x, floor, z) is Block.Herbe or Block.Mousse) chunk.Set(x, floor, z, Block.Sable);
        if (chunk.Get(x, floor, z) == Block.Air) return;

        var h = Noise.Hash(Seed + 80, wx, 0, wz);
        var reef = Noise.Value2(Seed + 81, wx, wz, 19);
        var forest = Noise.Value2(Seed + 82, wx, wz, 27);
        var pick = (h >> 8) % 100;
        Block Coral(uint of) => (of % 3) switch { 0 => Block.CorailRose, 1 => Block.CorailBleu, _ => Block.CorailBraise };

        if (reef > 40000)
        {
            // Un récif : des mamelons de roche vivante coiffés de coraux, sans jamais crever la surface.
            var rise = Math.Min((int)((reef - 40000) / 4500 + (h >> 16) % 2), Math.Max(0, depth - 3));
            for (var k = 1; k <= rise; k++) chunk.Set(x, floor + k, z, Block.Recif);
            if (h % 100 < 68) chunk.Set(x, floor + rise + 1, z, pick < 84 ? Coral((h >> 20) + (uint)((wx >> 3) + (wz >> 3))) : Block.HerbeMarine);
        }
        else if (forest > 38000)
        {
            // Une forêt d'algues : de hauts rubans, par touffes.
            if (h % 100 < 13 && depth > 4)
                for (var k = 1; k <= Math.Min(depth - 2, 3 + (int)((h >> 16) % 9)); k++) chunk.Set(x, floor + k, z, Block.Algue);
            else if (h % 100 < 55) chunk.Set(x, floor + 1, z, Block.HerbeMarine);
        }
        else if (h % 100 < 14)
            chunk.Set(x, floor + 1, z, pick < 60 ? Block.HerbeMarine : pick < 76 ? Block.EtoileDeMer : pick < 86 ? Block.Coquillage : Coral(h >> 20));
    }
}
