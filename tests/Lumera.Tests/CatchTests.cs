using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class CatchTests
{
    private static Block? Flat(BlockPos p) => p.Y <= 10 ? Block.Pierre : Block.Air;

    private static PlayerBody Falling(Func<PlayerBody, bool> until)
    {
        var body = new PlayerBody { X = 0.5, Y = 80, Z = 0.5 };
        for (var i = 0; i < 600 && !until(body); i++) body.Step(Flat, default, 0.05);
        return body;
    }

    [Fact]
    public void UneLongueChutePeutEtreRattrapee()
    {
        var body = Falling(b => b.NeedsCatch(Flat));
        Assert.True(body.NeedsCatch(Flat));
        Assert.True(body.Y > 17);

        body.Cradle();
        Assert.False(body.NeedsCatch(Flat));
        for (var i = 0; i < 600 && !body.OnGround; i++)
        {
            body.Step(Flat, default, 0.05);
            Assert.True(body.VelocityY >= -6.01);
            Assert.Equal(0, body.LandingSpeed);
        }
        Assert.True(body.OnGround);
    }

    [Fact]
    public void UneChuteVoulueNEstPasRattrapee()
    {
        var body = new PlayerBody { X = 0.5, Y = 80, Z = 0.5, Flying = true };
        body.ToggleFlight();
        for (var i = 0; i < 600 && !body.OnGround; i++)
        {
            body.Step(Flat, default, 0.05);
            Assert.False(body.NeedsCatch(Flat));
        }
    }
}
