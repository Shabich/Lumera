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
        if (Scatter(chunk, x, z, wx, wz, ground, soil)) return;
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
        // Un sur cinq vient du catalogue : des touffes, fleurs et buissons propres au pays.
        if ((h >> 40) % 5 == 0)
            plant = Decor(FamilyOfSoil(soil, ground), ((h >> 44) % 10) switch { < 4 => "Touffe", < 6 => "Parterre", < 8 => "Haute fleur", _ => "Buisson" });
        // En jungle, çà et là, une plante qui mord.
        if (soil == Block.Mousse && (h >> 24) % 90 == 0) plant = Block.PlanteMachoire;
        chunk.Set(x, ground + 1, z, plant);
    }

    /// <summary>La famille du catalogue qui correspond à ce sol et à cette altitude.</summary>
    private static int FamilyOfSoil(Block soil, int ground) => soil switch
    {
        Block.Mousse => JungleKit,
        Block.HerbeBrume => 3,
        Block.SableAmbre or Block.GresAmbre or Block.GresRose or Block.GresSombre => 2,
        Block.Sable => 6,
        _ => ground > 260 ? SkyKit : ground > 214 ? ValleyKit : 0,
    };

    private static Block Decor(int family, string piece, int turn = 0)
    {
        var (first, facings) = Kit.Find(family, piece);
        return (Block)((int)first + (facings > 1 ? turn % facings : 0));
    }

    /// <summary>Çà et là, un rocher, des galets, un champignon ou des cristaux, aux couleurs du biome.</summary>
    private bool Scatter(Chunk chunk, int x, int z, int wx, int wz, int ground, Block soil)
    {
        if (soil is not (Block.Herbe or Block.Mousse or Block.HerbeBrume or Block.Sable or Block.SableAmbre or Block.GresAmbre or Block.GresRose or Block.GresSombre))
            return false;
        var h = Noise.Hash(Seed + 63, wx, ground, wz);
        if (h % 1000 >= 14) return false;
        var pick = (h >> 12) % 100;
        var piece = soil switch
        {
            Block.Mousse => pick < 45 ? "Grand champignon" : pick < 65 ? "Rocher" : pick < 85 ? "Galets" : "Grappe de cristaux",
            Block.Sable => "Galets",
            Block.HerbeBrume => pick < 40 ? "Grand champignon" : pick < 70 ? "Stalagmite" : "Rocher",
            Block.Herbe => pick < 40 ? "Rocher" : pick < 70 ? "Galets" : pick < 88 ? "Grand champignon" : "Grappe de cristaux",
            _ => pick < 45 ? "Rocher" : pick < 75 ? "Galets" : pick < 92 ? "Stalagmite" : "Grappe de cristaux",
        };
        chunk.Set(x, ground + 1, z, Decor(FamilyOfSoil(soil, ground), piece, (int)(h >> 32) & 3));
        return true;
    }
}
