using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class CrystalTests
{
    [Fact]
    public void LaPointeSeTourneDuCoteLibre()
    {
        var standing = Blocks.Crystal(Block.Pierre, Block.Air);
        var hanging = Blocks.Crystal(Block.Air, Block.Pierre);
        Assert.Equal(1, standing.Max(b => b.Y1));
        Assert.Equal(0, standing.Min(b => b.Y0));
        // La plus fine est en haut quand il est posé, en bas quand il pend.
        Assert.True(standing.Single(b => b.Y1 == 1).Y0 > 0.5f);
        Assert.True(hanging.Single(b => b.Y0 == 0).Y1 < 0.5f);
        // Au milieu d'une colonne, le fût traverse toute la case.
        Assert.Contains(Blocks.Crystal(Block.Cristal, Block.Cristal), b => b.Y0 == 0 && b.Y1 == 1);
    }

    [Fact]
    public void LeCristalNeCachePasSesVoisins()
    {
        Assert.False(Blocks.IsOpaque(Block.Cristal));
    }
}
