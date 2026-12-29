using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class StackTests
{
    [Fact]
    public void LesAiguillesSortentDeLEauEtReposentSurLeFond()
    {
        var g = new TerrainGenerator(1, 2);
        var s = (from x in Enumerable.Range(-40, 80)
                 from z in Enumerable.Range(-40, 80)
                 let found = g.StackIn(x, z)
                 where found is not null
                 select found!.Value).First();
        var chunk = g.Generate(new ChunkPos(s.X >> 4, s.Z >> 4));
        for (var y = s.Bed; y <= WorldConst.SeaLevel + s.Top; y++)
            Assert.True(Blocks.IsSolid(chunk.Get(s.X & 15, y, s.Z & 15)), $"vide à la hauteur {y}");
        Assert.Null(new TerrainGenerator(1).StackIn(s.X / 56, s.Z / 56));
    }
}
