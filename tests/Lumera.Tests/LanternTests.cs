using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class LanternTests
{
    [Fact]
    public void ElleSEteintSeRallumeEtRendUneLanterne()
    {
        Assert.True(Rules.Allowed(Block.Lanterne, Block.LanterneEteinte, Block.Pierre));
        Assert.True(Rules.Allowed(Block.LanterneEteinte, Block.Lanterne, Block.Pierre));
        Assert.False(Rules.Allowed(Block.Air, Block.LanterneEteinte, Block.Pierre));
        Assert.Equal(0, LightField.Emission(Block.LanterneEteinte));
        Assert.Equal([((int)Block.Lanterne, 1)], Items.Drops(Block.LanterneEteinte, 0));
        Assert.False(Items.IsKnown((int)Block.LanterneEteinte));
    }
}
