using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Le golem endormi et le cimetière de baleines : posés à plat, et toujours les mêmes.</summary>
public class RareTests
{
    private static TerrainGenerator.RarePlace First(TerrainGenerator generator, RareKind kind) =>
        (from z in Enumerable.Range(-4, 9)
         from x in Enumerable.Range(-4, 9)
         let p = generator.RareIn(x, z)
         where p?.Kind == kind
         select p).First();

    [Theory]
    [InlineData(1, RareKind.GolemMontagne, 30)]
    [InlineData(2, RareKind.GolemMontagne, 30)]
    [InlineData(1, RareKind.Cimetiere, 36)]
    [InlineData(2, RareKind.Cimetiere, 36)]
    public void LeSolEstPlatSousLeMonument(int seed, RareKind kind, int reach)
    {
        var generator = new TerrainGenerator(seed, 2);
        var p = First(generator, kind);
        for (var z = -reach; z <= reach; z += 6)
        for (var x = -reach; x <= reach; x += 6)
            Assert.Equal(p.Ground, generator.HeightAt(p.X + x, p.Z + z));
    }

    [Theory]
    [InlineData(RareKind.GolemMontagne)]
    [InlineData(RareKind.Cimetiere)]
    public void LeMonumentEstToujoursLeMeme(RareKind kind)
    {
        var p = First(new TerrainGenerator(1, 2), kind);
        var pos = new ChunkPos(p.X >> 4, (p.Z + 20) >> 4);
        var (one, two) = (new TerrainGenerator(1, 2).Generate(pos), new TerrainGenerator(1, 2).Generate(pos));
        for (var y = p.Ground - 4; y < p.Ground + 40; y++)
        for (var i = 0; i < 256; i++)
            Assert.Equal(one.Get(i % 16, y, i / 16), two.Get(i % 16, y, i / 16));
    }
}
