using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class GirthTests
{
    private const int Y = 200;

    private static World Floor()
    {
        var world = new World(1);
        for (var x = 30; x <= 60; x++)
        for (var z = 30; z <= 60; z++) world.SetBlock(new(x, Y - 1, z), Block.Pierre);
        return world;
    }

    private static Creature At(Species s, double x, double z) => new() { Id = 1, Species = s, X = x, Y = Y, Z = z };

    private static void Walk(World world, Creature c, double dx, double dz)
    {
        for (var i = 0; i < 200; i++) Wildlife.Step(world, c, dx * 0.05, dz * 0.05);
    }

    [Fact]
    public void UneLargeBeteNEntrePasSesFlancsDansUnMur()
    {
        var world = Floor();
        // Un passage d'un bloc : une bête fine passe, une large s'arrête devant.
        for (var z = 30; z <= 60; z++)
        for (var h = 0; h < 4; h++)
            if (z != 45) world.SetBlock(new(45, Y + h, z), Block.Pierre);
        var thin = At(Species.Cabri, 40.5, 45.5);
        var wide = At(Species.Basilic, 40.5, 45.5);
        Walk(world, thin, 1, 0);
        Walk(world, wide, 1, 0);
        Assert.True(thin.X > 46);
        // Rond, il frôle les deux bords du passage : son nez ne dépasse pas le mur.
        Assert.InRange(wide.X, 43, 44.3);
    }

    [Fact]
    public void ElleSePoseSurLaMarcheQueSonFlancTouche()
    {
        var world = Floor();
        for (var x = 42; x <= 60; x++) world.SetBlock(new(x, Y, 46), Block.Pierre);
        // Le talus longe son flanc droit : son milieu est sur la case d'à côté.
        var wide = At(Species.Basilic, 40.5, 45.5);
        Walk(world, wide, 0.5, 0);
        Assert.True(wide.X > 43);
        Assert.Equal(Y + 1, wide.Y);
    }

    [Fact]
    public void DejaPriseDansUnMurElleEnSort()
    {
        var world = Floor();
        for (var h = 0; h < 4; h++)
        for (var z = 40; z <= 50; z++) world.SetBlock(new(45, Y + h, z), Block.Pierre);
        var wide = At(Species.Basilic, 44.6, 45.5);
        Walk(world, wide, -0.5, 0);
        Assert.True(wide.X < 42);
    }
}
