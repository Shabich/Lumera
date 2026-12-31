using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ReliefTests
{
    private static int[] Heights(TerrainGenerator g) =>
        [.. from x in Enumerable.Range(0, 200) from z in Enumerable.Range(0, 200) select g.HeightAt(x * 6 - 600, z * 6 - 600)];

    /// <summary>Le dénivelé moyen dans des carrés de 96 blocs de terre ferme : ce qu'on voit d'un coup d'œil.</summary>
    private static double Local(int[] h) =>
        (from cx in Enumerable.Range(0, 12)
         from cz in Enumerable.Range(0, 12)
         let tile = (from x in Enumerable.Range(0, 16) from z in Enumerable.Range(0, 16) select h[(cx * 16 + x) * 200 + cz * 16 + z]).ToArray()
         where tile.Min() > WorldConst.SeaLevel
         select (double)(tile.Max() - tile.Min())).Average();

    [Fact]
    public void LeNouveauReliefVarieDavantageSansToucherAuxFonds()
    {
        // Sans constructions : la montagne d'un sanctuaire n'est pas le relief du monde.
        var bare = new WorldOptions { Structures = false };
        var before = Heights(new TerrainGenerator(1, 1, bare));
        var after = Heights(new TerrainGenerator(1, 2, bare));
        Assert.True(Local(after) > Local(before) * 1.3, $"{Local(before)} -> {Local(after)}");
        Assert.All(before.Zip(after).Where(p => p.First < WorldConst.SeaLevel - 8), p => Assert.Equal(p.First, p.Second));
    }

    [Fact]
    public void LesVillagesTrouventToujoursDeLaPlace()
    {
        static Dictionary<People, int> Count(TerrainGenerator g) =>
            (from x in Enumerable.Range(-14, 28) from z in Enumerable.Range(-14, 28)
             let v = g.VillageIn(x, z) where v is not null group v by v!.People).ToDictionary(k => k.Key, k => k.Count());
        var (before, after) = (Count(new TerrainGenerator(1)), Count(new TerrainGenerator(1, 2)));
        // Chaque peuple garde au moins la moitié de ses villages.
        foreach (var (people, n) in before)
            Assert.True(after.GetValueOrDefault(people) * 2 >= n, $"{people} : {n} -> {after.GetValueOrDefault(people)}");
    }

    [Fact]
    public void UnAncienMondeGardeSonReliefEtUnNouveauPrendLeNouveau()
    {
        var root = Path.Combine(Path.GetTempPath(), "lumera-relief-" + Guid.NewGuid().ToString("N"));
        try
        {
            Assert.Equal(TerrainGenerator.DeepDwarfRelief, new World(1, WorldStorage.OpenOrCreate(Path.Combine(root, "neuf"), 1)).Generator.Relief);
            var old = Path.Combine(root, "ancien");
            Directory.CreateDirectory(old);
            File.WriteAllText(Path.Combine(old, "world.json"), """{"Format":2,"Seed":1,"GameVersion":"0.30.0","Id":"0123456789abcdef0123456789abcdef","Name":""}""");
            Assert.Equal(1, new World(1, WorldStorage.OpenOrCreate(old, 9)).Generator.Relief);
        }
        finally { Directory.Delete(root, true); }
    }
}
