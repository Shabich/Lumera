using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class ApparitionTests
{
    [Fact]
    public void RareEtSeulementLaNuit()
    {
        var nights = Enumerable.Range(0, 3000).Count(i => Apparition.Glow(1, 0.0, i * 420L) > 0);
        Assert.InRange(nights, 800, 1200);
        Assert.All(Enumerable.Range(0, 300), i => Assert.Equal(0, Apparition.Glow(1, 0.5, i * 420L)));
        Assert.Equal(Apparition.Glow(1, 0.01, 840), Apparition.Glow(1, 0.99, 840));
    }
}
