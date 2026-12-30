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
