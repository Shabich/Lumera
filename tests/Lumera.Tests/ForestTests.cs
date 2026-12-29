using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ForestTests
{
    [Fact]
    public void LesForetsOntPlusieursEssencesEtDesHauteursVariees()
    {
        var generator = new TerrainGenerator(1);
        var trees = new List<TerrainGenerator.TreeSpot>();
        for (var cz = -60; cz < 60; cz++)
        for (var cx = -60; cx < 60; cx++)
            if (generator.TreeIn(cx, cz) is { } tree) trees.Add(tree);

        // Les palmiers ne poussent qu'en jungle : on la cherche autour d'un arbre colossal.
        var giant = (from cz in Enumerable.Range(-60, 120) from cx in Enumerable.Range(-60, 120)
            select generator.GiantTreeIn(cx, cz)).First(t => t is not null)!.Value;
        for (var cz = giant.Z / 10 - 12; cz <= giant.Z / 10 + 12; cz++)
        for (var cx = giant.X / 10 - 12; cx <= giant.X / 10 + 12; cx++)
            if (generator.TreeIn(cx, cz) is { } tree) trees.Add(tree);

        foreach (var kind in Enum.GetValues<TreeKind>()) Assert.Contains(trees, t => t.Kind == kind);
        var grown = trees.Where(t => t.Kind != TreeKind.Buisson).Select(t => t.Height).ToList();
        Assert.True(grown.Max() - grown.Min() >= 20, $"{grown.Min()} à {grown.Max()}");
    }

    [Fact]
    public void AucunTroncAuDepart()
    {
        var generator = new TerrainGenerator(1);
        var spawn = generator.FindSpawn();
        var chunk = generator.Generate(spawn.Chunk);
        for (var y = spawn.Y; y < spawn.Y + 2; y++)
            // Une plante de décor peut s'y trouver, mais ni bois ni feuillage.
            Assert.DoesNotContain(chunk.Get(spawn.X & 15, y, spawn.Z & 15),
                new[] { Block.Tronc, Block.TroncArgent, Block.TroncSombre, Block.TroncVoute, Block.Feuillage, Block.FeuillageClair, Block.FeuillageDore, Block.AiguillesPin });
    }
}
