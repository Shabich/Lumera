using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Le sanctuaire d'Oumé.</summary>
public sealed class OumeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void IlEstSurUnLacAuRasDeLEau(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = g.NearestShrine(0, 0, God.Oume)!;
        Assert.Equal(WorldConst.SeaLevel + 1, s.Ground);
        Assert.True(g.HeightAt(s.X, s.Z) <= WorldConst.SeaLevel + 2);
    }
}
