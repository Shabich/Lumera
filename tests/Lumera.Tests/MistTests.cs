using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class MistTests
{
    [Fact]
    public void LesPicsOntDesAiguillesDesCascadesEtDesPins()
    {
        var world = new World(1);
        var g = world.Generator;
        var n = Enumerable.Range(-40, 81).SelectMany(cz => Enumerable.Range(-40, 81).Select(cx => g.NeedleIn(cx, cz)))
            .First(n => n is { Fall: >= 0, Radius: >= 6 })!.Value;
        Assert.True(g.IsMist(n.X, n.Z));
        Assert.True(g.HeightAt(n.X, n.Z) - g.HeightAt(n.X + 12, n.Z + 12) > 10 || g.HeightAt(n.X, n.Z) > 240);

        var found = new Dictionary<Block, int>();
        for (var cz = (n.Z - 40) >> 4; cz <= (n.Z + 40) >> 4; cz++)
        for (var cx = (n.X - 40) >> 4; cx <= (n.X + 40) >> 4; cx++)
        {
            var chunk = world.Create(new ChunkPos(cx, cz));
            for (var y = WorldConst.SeaLevel; y < 300; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (chunk.Get(x, y, z) is var b and not Block.Air)
                    found[b] = found.GetValueOrDefault(b) + 1;
        }
        foreach (var b in (Block[])[Block.HerbeBrume, Block.RocheBrume, Block.AiguillesPin, Block.Eau, Block.Lunargent])
            Assert.True(found.GetValueOrDefault(b) > 20, $"{b} : {found.GetValueOrDefault(b)}");
    }

    [Fact]
    public void LeCabriTrouveDuLunargentContreUneBaie()
    {
        var wild = new Wildlife(new Random(1));
        var goat = wild.Add(Species.Cabri, 0, 0, 0);
        Assert.Equal((int)Block.Lunargent, wild.Interact(goat.Id, Items.Baie).Item);
        Assert.Equal(0, wild.Interact(goat.Id, Items.Baie).Count);
    }
}
