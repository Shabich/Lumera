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

public class MountBulkTests
{
    // Un mur à partir de z = -10, en allant vers les z négatifs.
    private static Block? Wall(BlockPos p) => p.Z <= -10 ? Block.Pierre : Block.Air;

    [Fact]
    public void LaTeteDuDragonNEntrePasDansLeMur()
    {
        var body = new PlayerBody { X = 0.5, Y = 100, Z = 0.5, Mount = Species.FeeDragon };
        for (var i = 0; i < 80; i++) body.Step(Wall, new MoveInput(0, -1, false, false, false), 0.05);
        // La tête (3,3 devant, demi-largeur 0,55) s'arrête contre le mur, dont la face est à z = -9.
        Assert.InRange(body.Z, -5.2, -4.9);
        // Et l'on peut toujours reculer.
        for (var i = 0; i < 20; i++) body.Step(Wall, new MoveInput(0, 1, false, false, false), 0.05);
        Assert.True(body.Z > -2);
    }
}

public class MountStepAndBreathTests
{
    // Un sol à la hauteur 100, qui monte d'un bloc à partir de z = -5.
    private static Block? Stair(BlockPos p) => p.Y < (p.Z <= -5 ? 101 : 100) ? Block.Pierre : Block.Air;

    [Fact]
    public void LaMontureEnjambeUneMarcheDUnBloc()
    {
        var body = new PlayerBody { X = 0.5, Y = 100, Z = 0.5, Mount = Species.FeeDragon };
        for (var i = 0; i < 40; i++) body.Step(Stair, new MoveInput(0, -1, false, false, false), 0.05);
        Assert.True(body.Z < -7);
        Assert.Equal(101, body.Y, 2);
        Assert.True(body.MountWalking);
    }

    [Fact]
    public void LeCrachatEstFaibleEtNePartPasEnRafale()
    {
        var wildlife = new Wildlife(new Random(1));
        var rider = new Presence(0, 0, 100, 0, 0);
        Assert.True(wildlife.Fire(rider, Arms.Breath, new System.Numerics.Vector3(0, 0, -1), 1));
        Assert.False(wildlife.Fire(rider, Arms.Breath, new System.Numerics.Vector3(0, 0, -1), 1));
        var shot = Assert.Single(wildlife.Shots);
        Assert.True(shot.Z < -3 && shot.Y > 103);
    }
}
