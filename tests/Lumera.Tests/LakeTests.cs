using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class LakeTests
{
    [Fact]
    public void LesLacsOntDeLEauPeuProfondeDesNenupharsDesRoseauxEtDesCarpes()
    {
        var world = new World(1);
        var g = world.Generator;
        var (lx, lz) = Enumerable.Range(-60, 121).SelectMany(z => Enumerable.Range(-60, 121).Select(x => (x * 32, z * 32)))
            .First(p => g.IsLake(p.Item1, p.Item2) && g.IsLake(p.Item1 + 48, p.Item2 + 48) && g.IsLake(p.Item1 - 48, p.Item2 - 48));
        var found = new Dictionary<Block, int>();
        for (var cz = (lz - 48) >> 4; cz <= (lz + 48) >> 4; cz++)
        for (var cx = (lx - 48) >> 4; cx <= (lx + 48) >> 4; cx++)
        {
            var chunk = world.Create(new ChunkPos(cx, cz));
            world.Insert(chunk);
            for (var y = WorldConst.SeaLevel - 4; y < WorldConst.SeaLevel + 4; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                found[chunk.Get(x, y, z)] = found.GetValueOrDefault(chunk.Get(x, y, z)) + 1;
        }
        foreach (var b in (Block[])[Block.Eau, Block.Vase, Block.Nenuphar, Block.Roseau, Block.Herbe])
            Assert.True(found.GetValueOrDefault(b) > 20, $"{b} : {found.GetValueOrDefault(b)}");

        var wild = new Wildlife(new Random(2));
        var player = new Presence(0, lx, WorldConst.SeaLevel + 2, lz, 0);
        for (var i = 0; i < 400; i++) wild.Update(world, [player], false, 0.1);
        var fish = wild.All.First(c => c.Species == Species.Carpe);
        Assert.Equal(0, wild.Interact(fish.Id, 0).Count);
        Assert.Equal(Items.Poisson, wild.Interact(fish.Id, Items.Filet).Item);
    }
}
