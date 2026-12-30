using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class SwimTests
{
    // Un bassin à l'ouest (eau jusqu'à y=13), une berge à l'est dont le dessus est à la hauteur donnée.
    private static PlayerBody Swim(int bankTop)
    {
        Block? At(BlockPos p) => p.Y <= 10 || p.X >= 5 && p.Y < bankTop ? Block.Pierre : p.X < 5 && p.Y <= 13 ? Block.Eau : Block.Air;
        var body = new PlayerBody { X = 3.5, Y = 12, Z = 0.5 };
        for (var i = 0; i < 200; i++) body.Step(At, new MoveInput(1, 0, true, false, false), 0.02);
        return body;
    }

    [Theory]
    [InlineData(14)] // au ras de l'eau
    [InlineData(15)] // un bloc au-dessus
    public void OnSortDeLEauSurLaBerge(int bankTop)
    {
        var body = Swim(bankTop);
        Assert.True(body.X > 5.3, $"x={body.X:F2} y={body.Y:F2}");
        Assert.True(body.Y >= bankTop - 0.01);
    }

    [Fact]
    public void UneFalaiseResteInfranchissable() => Assert.True(Swim(18).X < 5);
}
