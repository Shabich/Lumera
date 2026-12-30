using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class OreTests
{
    private static readonly Block[] Ores = [Block.AmbreBraise, Block.Lunargent, Block.Cristal, Block.PierrePlume];

    /// <summary>Tous les minerais d'un carré de terrain nu : bloc, position et hauteur du sol de sa colonne.</summary>
    private static List<(Block Ore, int X, int Y, int Z, int Ground)> Mine(long seed, WorldOptions options, int side = 6)
    {
        var g = new TerrainGenerator(seed, TerrainGenerator.OreRelief, options);
        var found = new List<(Block, int, int, int, int)>();
        for (var cz = 0; cz < side; cz++)
        for (var cx = 0; cx < side; cx++)
        {
            var chunk = g.Generate(new ChunkPos(cx * 9 - 20, cz * 9 - 20));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int wx = chunk.Pos.X * 16 + x, wz = chunk.Pos.Z * 16 + z, ground = g.HeightAt(wx, wz);
                for (var y = 1; y <= ground; y++)
                    if (chunk.Get(x, y, z) is var b && Ores.Contains(b))
                        found.Add((b, wx, y, wz, ground));
            }
        }
        return found;
    }

    private static readonly WorldOptions Bare = new() { Structures = false, Islands = true, Forests = Amount.Aucun };

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    public void ChaqueMineraiEstEnterreEtDansSaCouche(long seed)
    {
        var found = Mine(seed, Bare);
        Assert.All(found.Where(f => f.Ore != Block.PierrePlume && f.Ore != Block.Cristal), f =>
        {
            Assert.True(f.Y <= f.Ground - TerrainGenerator.OreCover, $"{f.Ore} trop près de la surface : {f}");
            // Un filon s'étale de quelques blocs autour de la hauteur de sa couche.
            Assert.Contains(TerrainGenerator.OreBands, b => b.Ore == f.Ore && f.Y >= b.Low - b.MaxSize && f.Y <= b.High + b.MaxSize);
        });
    }

    [Fact]
    public void PlusCEstPrecieuxPlusCEstProfondEtRare()
    {
        var found = Mine(7, Bare);
        var amber = found.Where(f => f.Ore == Block.AmbreBraise).ToList();
        var silver = found.Where(f => f.Ore == Block.Lunargent).ToList();
        var crystal = found.Where(f => f.Ore == Block.Cristal && f.Y < 60).ToList();
        Assert.True(crystal.Count > 0 && crystal.Count < silver.Count && silver.Count < amber.Count,
            $"ambre {amber.Count}, lunargent {silver.Count}, cristal {crystal.Count}");
        Assert.True(crystal.Average(f => f.Y) < silver.Average(f => f.Y));
        Assert.True(silver.Average(f => f.Y) < amber.Average(f => f.Y));
    }

    [Fact]
    public void LesMineraisVontParFilons()
    {
        var found = Mine(1, Bare);
        var at = found.Select(f => (f.Ore, f.X, f.Y, f.Z)).ToHashSet();
        var alone = found.Count(f => !at.Contains((f.Ore, f.X + 1, f.Y, f.Z)) && !at.Contains((f.Ore, f.X - 1, f.Y, f.Z))
            && !at.Contains((f.Ore, f.X, f.Y + 1, f.Z)) && !at.Contains((f.Ore, f.X, f.Y - 1, f.Z))
            && !at.Contains((f.Ore, f.X, f.Y, f.Z + 1)) && !at.Contains((f.Ore, f.X, f.Y, f.Z - 1)));
        Assert.True(alone * 20 < found.Count, $"{alone} blocs seuls sur {found.Count}");
    }

    [Fact]
    public void SansCavernesNiIlesToutResteTrouvable()
    {
        var found = Mine(1, new WorldOptions { Structures = false, Caves = false, Islands = false }).Select(f => f.Ore).ToHashSet();
        Assert.Equal(Ores.ToHashSet(), found);
    }

    [Fact]
    public void ChaqueMineraiDemandeSaPioche()
    {
        Assert.NotEmpty(Items.Drops(Block.AmbreBraise, Items.PiocheBois));
        foreach (var ore in (Block[])[Block.Lunargent, Block.Cristal])
        {
            Assert.Empty(Items.Drops(ore, Items.PiocheBois));
            Assert.NotEmpty(Items.Drops(ore, Items.PiochePierre));
        }
        Assert.Empty(Items.Drops(Block.RocheBrume, 0));
    }
}
