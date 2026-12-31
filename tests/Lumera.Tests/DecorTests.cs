using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Le décor des mondes récents (relief 6) : falaises, eaux, îles et lieux rares.</summary>
public sealed class DecorTests(ITestOutputHelper output)
{
    private static TerrainGenerator New(long seed = 1) => new(seed, TerrainGenerator.FinishRelief, new WorldOptions());

    [Fact]
    public void LeMemeMondeSeRegenereAlIdentiqueEnParallele()
    {
        ChunkPos[] spots = [new(13, 28), new(81, 54), new(-11, 17), new(-23, 23), new(10, 4), new(0, 0)];
        var alone = spots.Select(p => Blocks(New().Generate(p))).ToArray();
        var shared = New();
        var together = new int[spots.Length][];
        Parallel.For(0, spots.Length, i => together[spots.Length - 1 - i] = Blocks(shared.Generate(spots[spots.Length - 1 - i])));
        for (var i = 0; i < spots.Length; i++) Assert.Equal(alone[i], together[i]);

        static int[] Blocks(Chunk c) =>
            [.. from y in Enumerable.Range(0, WorldConst.Height) from z in Enumerable.Range(0, 16) from x in Enumerable.Range(0, 16) select (int)c.Get(x, y, z)];
    }

    [Fact]
    public void LesLieuxRaresSontLaEtPasTropNombreux()
    {
        var g = New();
        var havens = (from x in Enumerable.Range(-6, 12) from z in Enumerable.Range(-6, 12)
                      let h = g.HavenIn(x, z) where h is not null select h.Value).ToList();
        foreach (var h in havens.OrderBy(h => Math.Abs(h.X) + Math.Abs(h.Z)).GroupBy(h => h.Kind).Select(k => k.First()))
            output.WriteLine($"{h.Kind} {h.X} {h.Ground} {h.Z}");
        output.WriteLine($"{havens.Count} sur 144 cases");
        Assert.Equal(3, havens.Select(h => h.Kind).Distinct().Count());
        Assert.InRange(havens.Count, 6, 90);

        var cenote = havens.First(h => h.Kind == HavenKind.Cenote);
        Assert.True(g.HeightAt(cenote.X + 10, cenote.Z) < WorldConst.SeaLevel);
        var ring = havens.First(h => h.Kind == HavenKind.CercleChantant);
        var echoes = 0;
        for (var dx = -1; dx <= 1; dx++)
        for (var dz = -1; dz <= 1; dz++)
        {
            var chunk = g.Generate(new ChunkPos((ring.X >> 4) + dx, (ring.Z >> 4) + dz));
            for (var s = 0; s < WorldConst.SectionCount; s++) echoes += chunk.Section(s).Echoes().Count();
        }
        Assert.InRange(echoes, 18, 30);
        // Le grand cercle : toujours neuf bourgeons, et de la couleur que les mondes d'avant n'avaient pas.
        output.WriteLine($"echos {echoes}");
    }

    [Fact]
    public void LesMerveillesDuCielExistent()
    {
        var g = New();
        var found = new Dictionary<TerrainGenerator.SkyWonder, TerrainGenerator.Island>();
        for (var x = -20; x < 20; x++)
        for (var z = -20; z < 20; z++)
            if (g.IslandIn(x, z) is { } island && g.WonderOn(island) is { } wonder &&
                (!found.TryGetValue(wonder, out var best) || Math.Abs(island.X) + Math.Abs(island.Z) < Math.Abs(best.X) + Math.Abs(best.Z)))
                found[wonder] = island;
        foreach (var (w, i) in found) output.WriteLine($"{w} {i.X} {i.Top} {i.Z} r{i.Radius}");
        for (var x = -20; x < 20; x++)
        for (var z = -20; z < 20; z++)
            if (g.IslandIn(x, z) is { Radius: > 22 } island && g.WonderOn(island) == TerrainGenerator.SkyWonder.Etang)
                output.WriteLine($"autre {island.X} {island.Top} {island.Z} r{island.Radius}");
        Assert.Equal(4, found.Count);
    }

    [Fact]
    public void LesVillagesEtLesRuinesTrouventToujoursDeLaPlace()
    {
        static (int, int) Count(TerrainGenerator g)
        {
            var cells = from x in Enumerable.Range(-12, 24) from z in Enumerable.Range(-12, 24) select (x, z);
            return (cells.Count(c => g.VillageIn(c.x, c.z) is not null), cells.Count(c => g.RuinIn(c.x, c.z) is not null));
        }
        var (before, after) = (Count(new TerrainGenerator(1, 4, new WorldOptions())), Count(New()));
        output.WriteLine($"{before} -> {after}");
        Assert.True(after.Item1 >= before.Item1 * 0.8 && after.Item2 >= before.Item2 * 0.8, $"{before} -> {after}");
    }

    [Fact]
    public void LeGrandCercleEtLesFleursNeChangentPasLesMondesDAvant()
    {
        var old = new TerrainGenerator(1, TerrainGenerator.DecorRelief, new WorldOptions());
        var recent = New();
        var ring = (from x in Enumerable.Range(-6, 12) from z in Enumerable.Range(-6, 12)
                    let h = recent.HavenIn(x, z) where h is { Kind: HavenKind.CercleChantant } select h.Value).First();
        var centre = new ChunkPos(ring.X >> 4, ring.Z >> 4);
        int Height(TerrainGenerator g)
        {
            var chunk = g.Generate(centre);
            var top = 0;
            for (var y = ring.Ground + 1; y < ring.Ground + 20; y++)
                if (chunk.Get(ring.X & 15, y, ring.Z & 15) != Block.Air) top = y - ring.Ground;
            return top;
        }
        // Avant : une pierre de deux blocs et sa lueur au centre ; maintenant : une aiguille de dix.
        Assert.True(Height(recent) >= 10);
        Assert.True(Height(old) < 10);
    }
}
