using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Le sanctuaire d'Yshael.</summary>
public sealed class YshaelTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void IlEstDansLaJungleDesKitsas(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = g.NearestShrine(0, 0, God.Yshael)!;
        Assert.True(g.IsJungle(s.X, s.Z));
    }
}
