using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class HabitatTests
{
    [Fact]
    public void ToutLeBestiaireAUnPaysSaufLeBoss()
    {
        var missing = Enum.GetValues<Species>().Where(s => s > Species.Crabe && !Wildlife.Homes.ContainsKey(s));
        Assert.Equal([Species.Leviathan], missing);
    }

    [Fact]
    public void DesCreaturesDuBestiaireApparaissentEtRestentHorsDeLaRoche()
    {
        var world = new World(1);
        for (var cz = -5; cz <= 5; cz++)
        for (var cx = -5; cx <= 5; cx++)
            world.GetBlock(new BlockPos(cx * 16, 1, cz * 16));
        var life = new Wildlife(new Random(4));
        var me = new Presence(0, 0, world.Generator.HeightAt(0, 0) + 1, 0, 0);
        for (var i = 0; i < 2400; i++) life.Update(world, [me], false, 0.05);
        var beasts = life.All.Where(c => Wildlife.Homes.ContainsKey(c.Species)).ToList();
        Assert.True(beasts.Select(c => c.Species).Distinct().Count() >= 3, string.Join(", ", beasts.Select(c => c.Species)));
        Assert.True(beasts.Count <= Wildlife.BeastsPerPlayer + 4);
        Assert.All(beasts.Where(c => c.Species != Species.VerSables), c => Assert.False(Blocks.IsSolid(world.GetBlock(
            new BlockPos((int)Math.Floor(c.X), (int)Math.Floor(c.Y + 0.5), (int)Math.Floor(c.Z)))), $"{c.Species} dans la roche"));
    }
}
