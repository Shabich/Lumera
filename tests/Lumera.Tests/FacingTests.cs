using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class FacingTests
{
    [Fact]
    public void LAvantDuCoffreRegardeCeluiQuiLePose()
    {
        // Lacet 0 : on regarde vers le nord (-Z), l'avant est donc au sud (+Z, face 4).
        Assert.Equal(Block.Coffre, Kit.Oriented(Block.Coffre, 0, false));
        Assert.Equal(4, Blocks.Get(Block.Coffre).FrontFace);
        // Demi-tour : l'avant passe au nord (face 5).
        Assert.Equal(Block.CoffreNord, Kit.Oriented(Block.Coffre, Math.PI, false));
        Assert.Equal(5, Blocks.Get(Block.CoffreNord).FrontFace);
        // On regarde vers l'est : l'avant est à l'ouest (face 3), et l'inverse.
        Assert.Equal(3, Blocks.Get(Kit.Oriented(Block.Four, -Math.PI / 2, false)).FrontFace);
        Assert.Equal(2, Blocks.Get(Kit.Oriented(Block.Four, Math.PI / 2, false)).FrontFace);
    }

    [Fact]
    public void UnCoffreTourneRangeEtRendLeMemeObjet()
    {
        var world = new World(1);
        var at = new BlockPos(3, 150, 3);
        world.GetOrCreate(at.Chunk);
        Assert.True(world.SetBlock(at, Block.CoffreNord));
        Assert.NotNull(world.ChestAt(at));
        Assert.Equal((int)Block.Coffre, Items.Drops(Block.CoffreNord, 0)[0].Item);
    }
}
