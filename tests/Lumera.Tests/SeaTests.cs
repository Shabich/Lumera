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

public sealed class RuinTests
{
    [Fact]
    public void ChaqueSorteDeRuineExisteEtSeConstruit()
    {
        var generator = new TerrainGenerator(1);
        var found = new Dictionary<RuinKind, TerrainGenerator.Ruin>();
        for (var cz = -40; cz <= 40 && found.Count < 3; cz++)
        for (var cx = -40; cx <= 40; cx++)
            if (generator.RuinIn(cx, cz) is { } ruin) found.TryAdd(ruin.Kind, ruin);
        for (var cz = -20; cz <= 20; cz++)
        for (var cx = -20; cx <= 20; cx++)
            if (generator.IslandIn(cx, cz) is { } island && generator.ObservatoryOn(island) is { } ruin)
                found.TryAdd(ruin.Kind, ruin);
        Assert.Equal(4, found.Count);
        foreach (var ruin in found.Values)
        {
            var chunk = generator.Generate(new BlockPos(ruin.X, 0, ruin.Z).Chunk);
            var stones = 0;
            for (var y = 1; y < WorldConst.Height; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (chunk.Get(x, y, z) is Block.PierreSculptee or Block.PierreMoussue or Block.Glyphe) stones++;
            Assert.True(stones > 10, $"{ruin.Kind} en {ruin.X},{ruin.Ground},{ruin.Z} : {stones} pierres");
        }
    }
}
