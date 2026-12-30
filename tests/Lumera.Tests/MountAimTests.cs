using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class MountAimTests
{
    private static PlayerBody Fly(float climb)
    {
        var body = new PlayerBody { X = 0.5, Y = 100, Z = 0.5, Mount = Species.FeeDragon };
        for (var i = 0; i < 20; i++) body.Step(_ => Block.Air, new MoveInput(0, -0.8f, false, false, false, climb), 0.05);
        return body;
    }

    [Fact]
    public void LaMontureVolanteSuitLeRegard()
    {
        Assert.True(Fly(0.6f).Y > 104);
        Assert.True(Fly(-0.6f).Y < 96);
        Assert.Equal(100, Fly(0).Y, 3);
        Assert.True(Fly(0.6f).Z < -5);
    }
}

public class MountLandingTests
{
    // Un sol plat à la hauteur 99 (on s'y tient à Y = 100).
    private static Block? Ground(BlockPos p) => p.Y < 100 ? Block.Pierre : Block.Air;

    private static void Run(PlayerBody body, MoveInput input, int steps = 40)
    {
        for (var i = 0; i < steps; i++) body.Step(Ground, input, 0.05);
    }

    [Fact]
    public void LaFeeDragonSePosePuisRedecolle()
    {
        var body = new PlayerBody { X = 0.5, Y = 104, Z = 0.5, Mount = Species.FeeDragon, Flying = true };
        Run(body, new MoveInput(0, 0, false, false, false));
        Assert.False(body.MountWalking);
        Assert.Equal(104, body.Y, 3);
        Run(body, new MoveInput(0, 0, false, false, true));
        Assert.True(body.MountWalking);
        Assert.Equal(100, body.Y, 2);
        Run(body, new MoveInput(0, -1, false, false, false));
        Assert.True(body.MountWalking);
        Run(body, new MoveInput(0, 0, true, false, false), 10);
        Assert.False(body.MountWalking);
        Assert.True(body.Y > 101);
    }
}
