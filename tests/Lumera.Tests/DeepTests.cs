using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class DeepTests
{
    [Fact]
    public void ChaqueLieuEnfouiSeDescendEtCacheUnTresor()
    {
        var world = new World(1);
        var generator = world.Generator;
        var found = new Dictionary<DeepKind, TerrainGenerator.DeepPlace>();
        for (var cz = -12; cz <= 12; cz++)
        for (var cx = -12; cx <= 12; cx++)
            if (generator.DeepIn(cx, cz) is { } place) found.TryAdd(place.Kind, place);
        Assert.Equal(4, found.Count);

        foreach (var p in found.Values)
        {
            var chests = 0;
            var lianas = 0;
            for (var cz = (p.Z - 26) >> 4; cz <= (p.Z + 26) >> 4; cz++)
            for (var cx = (p.X - 26) >> 4; cx <= (p.X + 26) >> 4; cx++)
            {
                var chunk = world.Create(new ChunkPos(cx, cz));
                foreach (var ((x, y, z), slots) in chunk.Chests)
                {
                    Assert.Equal(Block.Coffre, chunk.Get(x, y, z));
                    Assert.Contains(slots, s => s is not null);
                    chests++;
                }
                for (var x = 0; x < 16; x++)
                for (var z = 0; z < 16; z++)
                    if (chunk.Get(x, p.Floor + 6, z) == Block.Liane) lianas++;
            }
            Assert.True(chests > 0, $"{p.Kind} sans coffre en {p.X},{p.Floor},{p.Z}");
            Assert.True(lianas > 0, $"{p.Kind} sans puits en {p.X},{p.Floor},{p.Z}");
        }
    }
}

public class SkyNestTests
{
    [Fact]
    public void DesNidsDeDragonsCoiffentCertainesIles()
    {
        var world = new World(1);
        var g = world.Generator;
        (int X, int Y, int Z)? found = null;
        for (var cz = -10; cz <= 10 && found is null; cz++)
        for (var cx = -10; cx <= 10 && found is null; cx++)
            if (g.IslandIn(cx, cz) is { } island)
                found = g.DragonNestOn(island);
        Assert.NotNull(found);
        var n = found.Value;
        var chunk = world.Create(new BlockPos(n.X, n.Y, n.Z).Chunk);
        Assert.Contains("Œuf de dragon", Blocks.Get(chunk.Get(n.X & 15, n.Y + 1, n.Z & 15)).Name);
        Console.WriteLine($"NID {n.X} {n.Y} {n.Z}");
    }
}

public class SecretMarkTests
{
    [Fact]
    public void LaCarteConnaitLesLieuxCachesAlentour()
    {
        var g = new World(1).Generator;
        var all = g.SecretsNear(0, 0).ToList();
        Assert.Contains(all, s => !s.Nest);
        var nests = Enumerable.Range(-10, 20).SelectMany(x => g.SecretsNear(x * 500, 0)).Where(s => s.Nest);
        Assert.NotEmpty(nests);
    }
}
