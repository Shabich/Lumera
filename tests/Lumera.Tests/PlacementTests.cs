using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class PlacementTests
{
    private static readonly Block[] Wood = [Block.Tronc, Block.TroncArgent, Block.TroncSombre, Block.TroncVoute];

    /// <summary>Autour des constructions, chaque arbre qui existe doit tenir sur le sol.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void AucunArbreNeFlottePresDesConstructions(int seed)
    {
        var generator = new TerrainGenerator(seed);
        var chunks = new Dictionary<ChunkPos, Chunk>();
        Block At(int x, int y, int z)
        {
            var pos = new BlockPos(x, y, z).Chunk;
            if (!chunks.TryGetValue(pos, out var chunk)) chunks[pos] = chunk = generator.Generate(pos);
            return chunk.Get(x & 15, y, z & 15);
        }

        var places = new List<(int X, int Z)>();
        var cells = from z in Enumerable.Range(-6, 12) from x in Enumerable.Range(-6, 12) select (x, z);
        places.AddRange(cells.Select(c => generator.DeepIn(c.x, c.z)).Where(p => p is not null).Take(4).Select(p => (p!.Value.X, p.Value.Z)));
        places.AddRange(cells.Select(c => generator.RuinIn(c.x, c.z)).Where(p => p is { Kind: RuinKind.Temple or RuinKind.Statue }).Take(5).Select(p => (p!.Value.X, p.Value.Z)));
        places.Add((generator.WorldTree.X, generator.WorldTree.Z));
        Assert.True(places.Count >= 6, $"{places.Count} lieux");

        var checkedTrees = 0;
        foreach (var (px, pz) in places)
        {
            for (var cz = (pz - 40) / 10; cz <= (pz + 40) / 10; cz++)
            for (var cx = (px - 40) / 10; cx <= (px + 40) / 10; cx++)
            {
                if (generator.TreeIn(cx, cz) is not { Kind: not TreeKind.Buisson } t) continue;
                checkedTrees++;
                for (var y = 1; y <= 2; y++)
                    Assert.True(Wood.Contains(At(t.X, t.Ground + y, t.Z)), $"{t.Kind} en {t.X} {t.Ground + y} {t.Z} : {At(t.X, t.Ground + y, t.Z)}");
            }
        }
        Assert.True(checkedTrees > 20, $"{checkedTrees} arbres");
    }
}

public class FloatingPlantTests
{
    [Fact]
    public void DansTousLesBiomesAucunePlanteNeFlotte()
    {
        var generator = new TerrainGenerator(1);
        var cells = (from z in Enumerable.Range(-6, 12) from x in Enumerable.Range(-6, 12) select (x, z)).ToList();
        // Départ, jungle, brumes, grands lieux et ruines.
        var places = new List<(int X, int Z)> { (184, 184), (920, 379), (500, 260), (generator.WorldTree.X, generator.WorldTree.Z) };
        places.AddRange(cells.Select(c => generator.DeepIn(c.x, c.z)).Where(p => p is not null).Take(4).Select(p => (p!.Value.X, p.Value.Z)));
        places.AddRange(cells.Select(c => generator.RuinIn(c.x, c.z)).Where(p => p is not null).Take(5).Select(p => (p!.Value.X, p.Value.Z)));
        places.AddRange(cells.Select(c => generator.VillageIn(c.x, c.z)).Where(v => v is not null).Take(4).Select(v => (v!.X, v.Z)));

        foreach (var (px, pz) in places)
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
        {
            var chunk = generator.Generate(new ChunkPos((px >> 4) + dx, (pz >> 4) + dz));
            for (var y = 1; y < WorldConst.Height; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (TerrainGenerator.Stands(chunk.Get(x, y, z)))
                    Assert.True(chunk.Get(x, y - 1, z) != Block.Air,
                        $"{chunk.Get(x, y, z)} en {chunk.Pos.X * 16 + x} {y} {chunk.Pos.Z * 16 + z}");
        }
    }
}
