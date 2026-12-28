using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class SeaTests
{
    [Fact]
    public void ArracherUnePlanteMarineLaisseDeLEau()
    {
        var world = new World(1);
        var at = new BlockPos(3, 100, 3);
        world.SetBlock(at, Block.Eau);
        Assert.True(world.SetBlock(at, Block.Algue));
        Assert.True(world.SetBlock(at, Block.Air));
        Assert.Equal(Block.Eau, world.GetBlock(at));
    }

    [Fact]
    public void LaVieDesMersNeSePoseQueDansLEau()
    {
        Assert.True(Rules.Allowed(Block.Eau, Block.CorailRose, Block.Sable));
        Assert.False(Rules.Allowed(Block.Air, Block.CorailRose, Block.Sable));
        Assert.True(Rules.Allowed(Block.Algue, Block.Planches, Block.Sable));
    }

    [Fact]
    public void LesFondsMarinsSontHabitesEtNeCreventPasLaSurface()
    {
        var generator = new TerrainGenerator(1);
        var found = 0;
        for (var cz = -12; cz <= 12; cz++)
        for (var cx = -12; cx <= 12; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            for (var y = 90; y <= WorldConst.SeaLevel + 1; y++)
            {
                if (!Blocks.IsAquatic(chunk.Get(x, y, z))) continue;
                found++;
                Assert.True(y < WorldConst.SeaLevel, $"plante marine à l'air libre en {cx * 16 + x},{y},{cz * 16 + z}");
            }
        }
        Assert.True(found > 200, $"seulement {found} plantes marines");
    }
}
