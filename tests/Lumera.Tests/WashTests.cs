using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class WashTests
{
    [Fact]
    public void LesRivieresDesGorgesSontRetenuesEtLesAnciensMondesRestentSecs()
    {
        var g = new TerrainGenerator(1, 2);
        var river = (from x in Enumerable.Range(-150, 301)
                     from z in Enumerable.Range(-150, 301)
                     let p = (X: x * 6, Z: z * 6)
                     where g.WashAt(p.X, p.Z, g.HeightAt(p.X, p.Z)) == TerrainGenerator.Wash.River
                     select p).Take(40).ToList();
        Assert.NotEmpty(river);
        Assert.All(river, p =>
        {
            var h = g.HeightAt(p.X, p.Z);
            foreach (var (dx, dz) in ((int, int)[])[(-1, 0), (1, 0), (0, -1), (0, 1)])
                Assert.True(g.HeightAt(p.X + dx, p.Z + dz) >= h);
            Assert.Equal(TerrainGenerator.Wash.Dry, new TerrainGenerator(1).WashAt(p.X, p.Z, h));
        });
        var (rx, rz) = river[0];
        var chunk = g.Generate(new ChunkPos(rx >> 4, rz >> 4));
        Assert.Equal(Block.Eau, chunk.Get(rx & 15, g.HeightAt(rx, rz), rz & 15));
    }
}
