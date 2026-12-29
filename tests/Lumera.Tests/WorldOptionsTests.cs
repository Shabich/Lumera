using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class WorldOptionsTests
{
    [Fact]
    public void LesReglagesSontGardesAvecLeMonde()
    {
        var root = Directory.CreateTempSubdirectory("lumera-reglages").FullName;
        try
        {
            var worlds = Path.Combine(root, "worlds");
            var chosen = new WorldOptions(GameMode.Creatif, ReliefStyle.Plat, Amount.Aucun, Structures: false, Creatures: Amount.Peu);
            var folder = WorldCatalog.Create(worlds, "Plat", "1", chosen);
            var storage = WorldStorage.OpenOrCreate(Path.Combine(worlds, folder), 0);
            var world = new World(storage.Meta.Seed, storage);
            Assert.Equal(chosen, world.Generator.Options);
            Assert.True(world.Generator.CanFly);
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void SansReglagesUnAncienMondeResteCommeAvant()
    {
        var old = new TerrainGenerator(1, 2);
        var plain = new TerrainGenerator(1, 2, new WorldOptions());
        Assert.True(old.CanFly);
        Assert.False(plain.CanFly);
        for (var x = -400; x <= 400; x += 37) Assert.Equal(old.HeightAt(x, -x), plain.HeightAt(x, -x));
    }

    [Fact]
    public void LaGenerationSuitLesChoix()
    {
        var bare = new TerrainGenerator(1, 2, new WorldOptions(Forests: Amount.Aucun, Structures: false, Islands: false));
        var full = new TerrainGenerator(1, 2);
        var cells = from x in Enumerable.Range(-30, 60) from z in Enumerable.Range(-30, 60) select (x, z);
        Assert.DoesNotContain(cells, c => bare.TreeIn(c.x, c.z) is not null);
        Assert.Contains(cells, c => full.TreeIn(c.x, c.z) is not null);
        Assert.DoesNotContain(cells, c => bare.VillageIn(c.x, c.z) is not null || bare.RuinIn(c.x, c.z) is not null || bare.IslandIn(c.x, c.z) is not null);

        var flat = new TerrainGenerator(1, 2, new WorldOptions(Relief: ReliefStyle.Plat));
        var spread = (TerrainGenerator g) =>
        {
            var heights = cells.Select(c => g.HeightAt(c.x * 11, c.z * 11)).Where(h => h > WorldConst.SeaLevel).ToList();
            return heights.Average(h => Math.Abs(h - heights.Average()));
        };
        Assert.True(spread(flat) < spread(full) / 2);
    }

    [Fact]
    public void SansCreaturesRienNApparait()
    {
        var folder = Directory.CreateTempSubdirectory("lumera-vide").FullName;
        try
        {
            var storage = WorldStorage.OpenOrCreate(folder, 1, options: new WorldOptions(Creatures: Amount.Aucun));
            var world = new World(1, storage);
            var spawn = world.Generator.FindSpawn();
            for (var dx = -5; dx <= 5; dx++)
            for (var dz = -5; dz <= 5; dz++)
                world.GetOrCreate(new ChunkPos((spawn.X >> 4) + dx, (spawn.Z >> 4) + dz));
            var life = new Wildlife(new Random(3));
            var player = new[] { new Presence(1, spawn.X, spawn.Y, spawn.Z, 0) };
            for (var i = 0; i < 400; i++) life.Update(world, player, false, 0.1);
            Assert.Empty(life.All);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
