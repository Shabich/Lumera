using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Ce que les quatre sanctuaires doivent tous respecter. Chacun a en plus son fichier de tests.</summary>
public sealed class ShrineFoundationTests
{
    public static TheoryData<God> All => [God.Dorrun, God.Yshael, God.Oume, God.Seil];

    [Theory]
    [MemberData(nameof(All))]
    public void LAutelDeChaqueDivinitéEstÀSaPlaceEtNeSeCassePas(God god)
    {
        var world = new World(1);
        var s = world.Generator.NearestShrine(0, 0, god)!;
        Assert.Equal(god, s.God);
        Assert.Equal(Gods.Of(god).Altar, world.GetBlock(s.Altar));
        Assert.False(Blocks.Get(Gods.Of(god).Altar).Breakable);
        Assert.False(Items.IsKnown((int)Gods.Of(god).Altar));
        // On a la place de s'en approcher.
        Assert.False(Blocks.IsSolid(world.GetBlock(s.Altar.Offset(0, 0, 1))));
        Assert.False(Blocks.IsSolid(world.GetBlock(s.Altar.Offset(0, 1, 1))));
    }

    [Fact]
    public void LesSanctuairesNeSeChevauchentPasEtSontLesMêmesPartout()
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var (g, other) = (new TerrainGenerator(seed, 2), new TerrainGenerator(seed, 2));
            var all = g.ShrinesNear(0, 0, 1).ToList();
            foreach (var s in all)
                Assert.Equal(s, other.ShrineIn((int)Math.Floor(s.X / (double)TerrainGenerator.ShrineCell),
                    (int)Math.Floor(s.Z / (double)TerrainGenerator.ShrineCell), s.God));
            foreach (var a in all)
            foreach (var b in all.Where(b => b.God > a.God))
                Assert.True(Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Z - b.Z)) >= 300, $"trop près : {a.God} et {b.God}, graine {seed}");
        }
    }

    [Fact]
    public void DorrunNAPasBougé()
    {
        foreach (var (seed, x, ground, z) in ((long, int, int, int)[])[(1, -1182, 214, -1054), (2, -1044, 218, 972), (3, 2810, 199, 1814)])
            Assert.Equal(new Shrine(x, ground, z), new TerrainGenerator(seed, 2).NearestShrine(0, 0));
    }

    [Theory]
    [MemberData(nameof(All))]
    public void SansConstructionsAucunSanctuaire(God god) =>
        Assert.Null(new TerrainGenerator(1, 2, new WorldOptions { Structures = false }).NearestShrine(0, 0, god));
}
