using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class FeelTests
{
    [Fact]
    public void Les_fissures_grandissent_et_ne_changent_pas()
    {
        var before = 0;
        for (var stage = 0; stage < Cracks.Stages; stage++)
        {
            var mask = Cracks.Mask(stage);
            Assert.Equal(mask, Cracks.Mask(stage));
            var count = mask.Count(c => c);
            Assert.True(count > before);
            if (stage > 0)
                Assert.All(Cracks.Mask(stage - 1).Zip(mask), p => Assert.True(!p.First || p.Second));
            before = count;
        }
        // Même à la fin, le bloc reste lisible.
        Assert.InRange(before, 20, Cracks.Size * Cracks.Size / 2);
        Assert.Equal(0, Cracks.Stage(0));
        Assert.Equal(4, Cracks.Stage(0.5));
        Assert.Equal(Cracks.Stages - 1, Cracks.Stage(2));
    }

    [Fact]
    public void Le_recul_est_court_et_ne_fait_pas_tomber()
    {
        // Un sol jusqu'à x = 1 : au-delà, le vide.
        Block? At(BlockPos p) => p.Y == 0 && p.X < 1 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = -3, Y = 1, Z = 0.5 };
        body.Land(1);
        var knock = new Knockback();
        knock.Start(body, -4, 0.5);
        for (var i = 0; i < 30; i++) knock.Step(body, At, 0.016);
        Assert.Equal(-3 + Knockback.Distance, body.X, 3);

        body.X = 0.9;
        knock.Start(body, 0, 0.5);
        for (var i = 0; i < 30; i++) knock.Step(body, At, 0.016);
        Assert.True(body.X < 1.01);
    }
}
