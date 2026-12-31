using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Les mondes déjà créés ne doivent pas changer d'un seul bloc : empreintes de chunks prises sur les anciens reliefs.</summary>
public sealed class OldReliefTests(ITestOutputHelper output)
{
    // Des points de la graine 1 : prés, forêt, jungle, brume, canyons, lacs, océan, abysses, îles, lieux rares, villages.
    private static readonly (int X, int Z)[] Spots =
    [
        (0, 0), (-767, -1466), (1600, 1648), (3383, 3383), (440, 599), (-618, 1593), (216, 456), (94, 610),
        (1304, 871), (524, 1556), (-162, 281), (-87, 168), (-185, -49), (168, 64), (-18, 55), (-364, 378),
        (300, -568), (390, 800), (-784, -718), (1059, 353), (467, -814), (428, -371), (79, 888), (-1181, -938),
    ];

    private static ulong Print(long seed, int relief)
    {
        var generator = new TerrainGenerator(seed, relief);
        var hash = 14695981039346656037UL;
        foreach (var (x, z) in Spots)
        {
            var chunk = generator.Generate(new BlockPos(x, 0, z).Chunk);
            for (var y = 0; y < WorldConst.Height; y++)
            for (var lz = 0; lz < 16; lz++)
            for (var lx = 0; lx < 16; lx++)
                hash = (hash ^ (ulong)chunk.Get(lx, y, lz)) * 1099511628211UL;
        }
        return hash;
    }

    [Theory]
    [InlineData(1, 1, 15704016843148077238UL)]
    [InlineData(1, 2, 13425414050981682231UL)]
    [InlineData(1, 3, 10017910885217476321UL)]
    [InlineData(1, 4, 10941648229044927188UL)]
    [InlineData(98765, 4, 11241786782221682318UL)]
    [InlineData(1, 7, 5621839684738272419UL)]
    public void UnAncienReliefDonneExactementLesMemesBlocs(long seed, int relief, ulong expected)
    {
        var got = Print(seed, relief);
        output.WriteLine($"{seed} {relief} {got}UL");
        Assert.Equal(expected, got);
    }

    /// <summary>La première cité des Martelins (relief 7, publiée en 0.46.0) : porte en surface comprise.</summary>
    [Fact]
    public void LaPremiereCiteNaPasBouge()
    {
        var generator = new TerrainGenerator(1, 7);
        var city = generator.NearestDwarfCity(0, 0)!;
        var hash = 14695981039346656037UL;
        for (var cz = (city.Z - 116) >> 4; cz <= (city.Z + 136) >> 4; cz++)
        for (var cx = (city.X - 118) >> 4; cx <= (city.X + 118) >> 4; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(cx, cz));
            for (var y = 0; y < WorldConst.Height; y++)
            for (var lz = 0; lz < 16; lz++)
            for (var lx = 0; lx < 16; lx++)
                hash = (hash ^ (ulong)chunk.Get(lx, y, lz)) * 1099511628211UL;
        }
        output.WriteLine($"cité 7 : {hash}UL");
        Assert.Equal(17271832055235983865UL, hash);
    }
}
