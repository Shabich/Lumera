using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class CanyonTests
{
    [Fact]
    public void LesCanyonsOntDesStratesDesArchesEtDesGorges()
    {
        var generator = new TerrainGenerator(1);
        var arch = Enumerable.Range(-30, 61).SelectMany(z => Enumerable.Range(-30, 61).Select(x => generator.ArchIn(x, z)))
            .First(a => a is not null)!.Value;
        var top = new BlockPos(arch.X, arch.Ground + arch.Radius, arch.Z);
        var block = generator.Generate(top.Chunk).Get(top.X & 15, top.Y, top.Z & 15);
        Assert.Contains(block, new[] { Block.GresAmbre, Block.GresRose, Block.GresSombre });

        // Autour d'une arche, le relief varie beaucoup : plateaux et gorges.
        var heights = new List<int>();
        for (var x = -200; x <= 200; x += 4)
        for (var z = -200; z <= 200; z += 4)
            if (generator.IsCanyon(arch.X + x, arch.Z + z)) heights.Add(generator.HeightAt(arch.X + x, arch.Z + z));
        Assert.True(heights.Max() - heights.Min() > 20, $"{heights.Min()} à {heights.Max()}");
    }

    [Fact]
    public void LeBaumeSoigne()
    {
        var vitals = new Vitals();
        Assert.False(vitals.Eat(Items.Baume));
        vitals.Land(25);
        var hurt = vitals.Health;
        Assert.True(vitals.Eat(Items.Baume));
        Assert.True(vitals.Health > hurt);
    }

    [Fact]
    public void LeFouisseurDeterreDeLAmbre()
    {
        var wild = new Wildlife(new Random(1), clock: () => 5000);
        var c = wild.Add(Species.Fouisseur, 0, 0, 0);
        var gift = wild.Interact(c.Id, Items.Graines);
        Assert.Equal((true, (int)Block.AmbreBraise), (gift.Consumed, gift.Item));
        Assert.False(wild.Interact(c.Id, Items.Graines).Consumed);
    }
}

public sealed class BlockListTests
{
    [Fact]
    public void ChaqueNumeroDesigneBienSonBloc()
    {
        foreach (var id in Enum.GetValues<Block>()) Assert.Equal(id, Blocks.Get(id).Id);
    }
}

public sealed class UnstickTests
{
    [Fact]
    public void UnJoueurEnterreParLeNouveauTerrainRemonte()
    {
        Func<BlockPos, Block?> blocks = p => p.Y < 40 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 12, Z = 0.5 };
        body.Step(blocks, default, 1.0 / 60);
        Assert.InRange(body.Y, 39.9, 40.1);
    }

    [Fact]
    public void LeDepartResteUneClairiere()
    {
        foreach (var seed in new long[] { 1, 2, 3, 123456789 })
        {
            var generator = new TerrainGenerator(seed);
            var spawn = generator.FindSpawn();
            if (Math.Abs(spawn.X) + Math.Abs(spawn.Z) < 300) Assert.False(generator.IsCanyon(spawn.X, spawn.Z));
        }
    }
}
