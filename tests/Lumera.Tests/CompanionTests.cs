using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class CompanionTests
{
    private static Func<BlockPos, Block?> Wall => p => p.Y < 10 || (p.X >= 4 && p.Y < 20) ? Block.Pierre : Block.Air;

    [Fact]
    public void LeDrakeGrimpeUneFalaiseEtUnPietonNon()
    {
        foreach (var (mount, climbs) in (( Species?, bool)[])[(Species.Drake, true), (null, false)])
        {
            var body = new PlayerBody { X = 1.5, Y = 10.01, Z = 0.5, Mount = mount };
            for (var i = 0; i < 240; i++) body.Step(Wall, new MoveInput(1, 0, false, false, false), 1.0 / 60);
            Assert.Equal(climbs, body.X > 4 && body.Y >= 19.9);
        }
    }

    [Fact]
    public void LeDrakePlaneSansJamaisRemonter()
    {
        var body = new PlayerBody { X = 0.5, Y = 200, Z = 0.5, Mount = Species.Drake };
        var highest = 200.0;
        for (var i = 0; i < 120; i++)
        {
            body.Step(_ => Block.Air, new MoveInput(1, 0, true, false, false), 1.0 / 60);
            highest = Math.Max(highest, body.Y);
        }
        Assert.True(body.Gliding);
        Assert.Equal(200, highest);
        Assert.InRange(body.Y, 191, 195);
    }

    [Fact]
    public void LaFeeDragonMonteEtDescend()
    {
        var body = new PlayerBody { X = 0.5, Y = 200, Z = 0.5, Mount = Species.FeeDragon };
        for (var i = 0; i < 60; i++) body.Step(_ => Block.Air, new MoveInput(0, 0, true, false, false), 1.0 / 60);
        Assert.True(body.Y > 208);
        for (var i = 0; i < 30; i++) body.Step(_ => Block.Air, default, 1.0 / 60);
        var hover = body.Y;
        body.Step(_ => Block.Air, default, 1.0 / 60);
        Assert.Equal(hover, body.Y);
    }

    [Fact]
    public void LEpreuveSeGagneEnCompensantEtSePerdSinon()
    {
        var won = new Trial(new Random(1));
        while (!won.Won && !won.Lost) won.Update(1.0 / 60, -Math.Sign(won.Balance));
        Assert.True(won.Won);

        var lost = new Trial(new Random(1));
        while (!lost.Won && !lost.Lost) lost.Update(1.0 / 60, 0);
        Assert.True(lost.Lost);
    }

    [Fact]
    public void UnSeulCompagnonQuOnPeutLiberer()
    {
        var path = Path.Combine(Path.GetTempPath(), "lumera-comp-" + Guid.NewGuid().ToString("N"));
        new CompanionData(Species.Drake, "Braise", 1).Save(path);
        Assert.Equal("Braise", CompanionData.Load(path)!.Name);
        CompanionData.Release(path);
        Assert.Null(CompanionData.Load(path));
        Assert.Contains("Braise", File.ReadAllText(path + ".souvenirs"));
        File.Delete(path + ".souvenirs");
    }

    [Theory]
    [InlineData(Species.FeeDragon)]
    [InlineData(Species.Drake)]
    public void AuSiffletLeCompagnonArriveDeLoin(Species species)
    {
        var world = new World(1);
        for (var cz = -3; cz <= 3; cz++)
        for (var cx = -3; cx <= 3; cx++)
        {
            var chunk = world.GetOrCreate(new ChunkPos(cx, cz));
            for (var y = 200; y < 300; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++) chunk.Set(x, y, z, Block.Air);
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++) chunk.Set(x, 299, z, Block.Herbe);
        }
        var walker = new CompanionWalker(new Random(2));
        walker.Whistle(species, 0.5, 300, 0.5);
        Assert.True(Math.Sqrt(walker.Body.X * walker.Body.X + walker.Body.Z * walker.Body.Z) > 25);
        var frames = 0;
        while (walker.Coming && frames++ < 600) Assert.Null(walker.Update(world, 0.5, 300, 0.5, 1.0 / 30));
        Assert.False(walker.Coming);
        Assert.InRange(frames / 30.0, 1, 10);
    }
}
