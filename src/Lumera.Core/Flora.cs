namespace Lumera.Core;

/// <summary>Le tapis de plantes : en massifs, différents d'un biome à l'autre.</summary>
public sealed partial class TerrainGenerator
{
    private void PlaceFlora(Chunk chunk, int ox, int oz)
    {
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            var height = HeightAt(wx, wz);
            Grow(chunk, x, z, wx, wz, height);
            // Puis sur les îles, bien plus haut.
            for (var y = 460; y > 260; y--)
                if (chunk.Get(x, y, z) is Block.Herbe or Block.Mousse)
                {
                    Grow(chunk, x, z, wx, wz, y);
                    break;
                }
        }
    }

    private void Grow(Chunk chunk, int x, int z, int wx, int wz, int ground)
    {
        if (ground is < 1 or >= WorldConst.Height - 2 || chunk.Get(x, ground + 1, z) != Block.Air) return;
        var soil = chunk.Get(x, ground, z);
        if (soil is not (Block.Herbe or Block.Mousse or Block.HerbeBrume)) return;

        var h = Noise.Hash(Seed + 60, wx, ground, wz);
        // Des massifs : une même espèce domine sur quelques blocs, avec des trouées.
        var patch = Noise.Value2(Seed + 61, wx, wz, 9);
        var kind = Noise.Value2(Seed + 62, wx, wz, 21);
        var density = (uint)(patch > 40000 ? 62 : patch > 26000 ? 30 : 9);
        if (h % 100 >= density) return;
        var pick = (h >> 8) % 100;
        var plant = soil switch
        {
            Block.Mousse => kind < 26000 ? (pick < 55 ? Block.Fougere : pick < 80 ? Block.GrandeFeuille : pick < 92 ? Block.Mycene : Block.Anemone)
                : kind < 40000 ? (pick < 40 ? Block.HerbeHaute : pick < 68 ? Block.Fougere : pick < 84 ? Block.Anemone : pick < 94 ? Block.Clochette : Block.Corolle)
                : (pick < 45 ? Block.GrandeFeuille : pick < 65 ? Block.HerbeLueur : pick < 82 ? Block.FleurEtoile : pick < 93 ? Block.Mycene : Block.Corolle),
            Block.HerbeBrume => pick < 70 ? Block.HerbeHaute : pick < 88 ? Block.Fougere : Block.Clochette,
            _ => kind < 28000 ? (pick < 70 ? Block.HerbeHaute : pick < 90 ? Block.FleurEtoile : Block.Fougere)
                : kind < 40000 ? (pick < 55 ? Block.HerbeHaute : pick < 75 ? Block.Clochette : pick < 92 ? Block.HerbeLueur : Block.Anemone)
                : (pick < 45 ? Block.Fougere : pick < 70 ? Block.HerbeHaute : pick < 88 ? Block.FleurEtoile : pick < 96 ? Block.GrandeFeuille : Block.Corolle),
        };
        chunk.Set(x, ground + 1, z, plant);
    }
}
