using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class DetailTests
{
    [Fact]
    public void Des_troncs_couches_parsement_le_pays()
    {
        var generator = new TerrainGenerator(1);
        var logs = Enumerable.Range(0, 10).Select(f => Kit.Find(f, "Poutre").First).SelectMany(b => new[] { b, (Block)((int)b + 1) }).ToHashSet();
        var home = generator.FindSpawn().Chunk;
        var found = 0;
        for (var cz = -6; cz < 6; cz++)
        for (var cx = -6; cx < 6; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(home.X + cx, home.Z + cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                var y = generator.HeightAt((home.X + cx) * 16 + x, (home.Z + cz) * 16 + z);
                if (!logs.Contains(chunk.Get(x, y + 1, z))) continue;
                found++;
                Assert.True(Blocks.IsOpaque(chunk.Get(x, y, z)));
            }
        }
        Assert.True(found > 10, $"{found} bouts de tronc seulement");
    }
}
