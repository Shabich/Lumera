using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Le sanctuaire de Séïl.</summary>
public sealed class SeilTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void IlEstDansLeCielEtLaisseLeSolTranquille(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = g.NearestShrine(0, 0, God.Seil)!;
        Assert.True(s.Ground > 300);
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        Assert.Equal(bare.HeightAt(s.X, s.Z), g.HeightAt(s.X, s.Z));
    }
}
