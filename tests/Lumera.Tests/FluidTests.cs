using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class FluidTests
{
    private const int Y = 200;

    /// <summary>Un plancher en plein ciel, avec de la place autour.</summary>
    private static World Floor(int radius = 12)
    {
        var world = new World(1);
        world.Fluids.Enabled = false;
        for (var x = -radius; x <= radius; x++)
        for (var z = -radius; z <= radius; z++) world.SetBlock(At(x, -1, z), Block.Pierre);
        world.Fluids.Enabled = true;
        return world;
    }

    private static BlockPos At(int x, int y, int z) => new(x + 40, Y + y, z + 40);

    private static int Run(World world, double seconds = 30)
    {
        var changes = 0;
        for (var t = 0.0; t < seconds; t += 0.05) changes += world.Fluids.Tick(0.05).Count;
        return changes;
    }

    private static Block Get(World world, int x, int y, int z) => world.GetBlock(At(x, y, z));

    private static int Count(World world, Func<Block, bool> wanted)
    {
        var n = 0;
        for (var x = -12; x <= 12; x++)
        for (var z = -12; z <= 12; z++)
            if (wanted(Get(world, x, 0, z))) n++;
        return n;
    }

    [Fact]
    public void WaterSpreadsSevenBlocksGettingLower()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        Assert.Equal(Block.Eau, Get(world, 0, 0, 0));
        for (var d = 1; d <= 7; d++)
        {
            var there = Get(world, d, 0, 0);
            Assert.True(Fluids.IsWaterFlow(there), $"à {d} : {there}");
            Assert.Equal(d, Fluids.Level(there));
            Assert.True(Fluids.Height(there) < Fluids.Height(Get(world, d - 1, 0, 0)));
        }
        Assert.Equal(Block.Air, Get(world, 8, 0, 0));
        // Le losange de rayon 7.
        Assert.Equal(113, Count(world, b => Blocks.IsWater(b)));
        Assert.Equal(0, world.Fluids.Pending);
    }

    [Fact]
    public void WaterRecedesWhenTheSourceIsGone()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        Assert.True(world.Place(At(0, 0, 0), Block.Air));
        Run(world, 60);
        Assert.Equal(0, Count(world, b => b != Block.Air));
        Assert.Equal(0, world.Fluids.Pending);
    }

    [Fact]
    public void WaterFallsFirstThenSpreads()
    {
        var world = Floor();
        world.SetBlock(At(0, 3, 0), Block.Eau);
        Run(world);
        Assert.Equal(Block.EauChute, Get(world, 0, 2, 0));
        Assert.Equal(Block.EauChute, Get(world, 0, 0, 0));
        Assert.Equal(1, Fluids.Level(Get(world, 1, 0, 0)));
        // En l'air, la colonne ne s'étale pas.
        Assert.Equal(Block.Air, Get(world, 1, 1, 0));
    }

    [Fact]
    public void TwoSourcesMakeAThird()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        world.SetBlock(At(2, 0, 0), Block.Eau);
        Run(world);
        Assert.Equal(Block.Eau, Get(world, 1, 0, 0));
        world.Place(At(1, 0, 0), Block.Air);
        Run(world, 3);
        Assert.Equal(Block.Eau, Get(world, 1, 0, 0));
    }

    [Fact]
    public void LavaIsSlowerAndShorter()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Lave);
        Run(world, 1);
        Assert.Equal(Block.Air, Get(world, 1, 0, 0));
        Run(world, 30);
        Assert.Equal(3, Fluids.Level(Get(world, 3, 0, 0)));
        Assert.Equal(Block.Air, Get(world, 4, 0, 0));
        world.Place(At(0, 0, 0), Block.Air);
        Run(world, 60);
        Assert.Equal(0, Count(world, b => b != Block.Air));
    }

    [Fact]
    public void WaterAndLavaMakeRock()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Lave);
        world.SetBlock(At(1, 0, 0), Block.Eau);
        Run(world);
        Assert.Equal(Block.Basalte, Get(world, 0, 0, 0));

        world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Lave);
        Run(world);
        world.SetBlock(At(6, 0, 0), Block.Eau);
        Run(world);
        Assert.True(Count(world, b => b is Block.Pierre or Block.Basalte) > 0);
    }

    [Fact]
    public void WaterWashesPlantsButNotTorchesAndDrownsCampfires()
    {
        var world = Floor();
        world.SetBlock(At(1, 0, 0), Block.HerbeHaute);
        world.SetBlock(At(-1, 0, 0), Block.Torche);
        world.SetBlock(At(0, 0, 3), Block.FeuDeCampAllume);
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        Assert.True(Fluids.IsWaterFlow(Get(world, 1, 0, 0)));
        Assert.Equal(Block.Torche, Get(world, -1, 0, 0));
        world.SetBlock(At(0, 1, 3), Block.Eau);
        Run(world);
        Assert.Equal(Block.FeuDeCamp, Get(world, 0, 0, 3));
    }

    [Fact]
    public void PlacingABlockUnderAStreamDriesWhatItNoLongerFeeds()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        // Un trou dans le plancher : l'eau y descend.
        world.SetBlock(At(2, -1, 0), Block.Air);
        Run(world);
        Assert.Equal(Block.EauChute, Get(world, 2, -1, 0));
        world.SetBlock(At(2, -1, 0), Block.Pierre);
        Run(world);
        Assert.True(Fluids.IsWaterFlow(Get(world, 3, 0, 0)));
    }

    [Fact]
    public void WaterStillFlowingResumesWhenTheWorldIsOpenedAgain()
    {
        var folder = Directory.CreateTempSubdirectory("lumera-eau-").FullName;
        try
        {
            var world = new World(1, WorldStorage.OpenOrCreate(folder, 1));
            for (var x = -4; x <= 12; x++)
            for (var z = -4; z <= 4; z++)
            for (var y = -1; y <= 1; y++)
                world.SetBlock(At(x, y, z), y < 0 ? Block.Pierre : Block.Air);
            Run(world);
            world.SetBlock(At(0, 0, 0), Block.Eau);
            world.Fluids.Tick(FluidSim.WaterDelay + 0.01);
            Assert.True(world.Fluids.Pending > 0);
            Assert.Equal(Block.Air, Get(world, 5, 0, 0));
            world.Save();

            var again = new World(1, WorldStorage.OpenOrCreate(folder, 1));
            // Rien n'est chargé : la suite attend le chunk.
            Assert.Equal(0, Run(again));
            for (var x = -2; x <= 1; x++)
            for (var z = -2; z <= 1; z++)
                again.GetOrCreate(new ChunkPos(At(x * 16, 0, z * 16).Chunk.X, At(x * 16, 0, z * 16).Chunk.Z));
            Run(again);
            Assert.True(Fluids.IsWaterFlow(Get(again, 5, 0, 0)));
            Assert.Equal(0, again.Fluids.Pending);
            again.Save();
            Assert.False(File.Exists(Path.Combine(folder, "fluids.json")));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void YouCanBuildInFlowingWater()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        Assert.True(world.Place(At(1, 0, 0), Block.Planches));
        Assert.False(world.Break(At(2, 0, 0)));
        var hit = Raycast.Cast(world.Peek, new(At(3, 2, 0).X + 0.5f, Y + 2.5f, At(3, 2, 0).Z + 0.5f),
            -System.Numerics.Vector3.UnitY, 5, water: true);
        Assert.Equal(At(3, -1, 0), hit!.Value.Block);
    }

    [Fact]
    public void TheGeneratedSeaStaysStillAndOnlyEntersWhereAWallIsBroken()
    {
        // Une pièce sèche à côté d'une mer « d'origine » (posée sans que rien ne soit noté).
        var world = Floor();
        world.Fluids.Enabled = false;
        for (var x = -6; x <= 6; x++)
        for (var y = 0; y <= 3; y++)
        for (var z = -6; z <= 6; z++)
            world.SetBlock(At(x, y, z), x < 0 ? Block.Eau : x == 0 || x == 4 || Math.Abs(z) >= 2 || y == 3 ? Block.Pierre : Block.Air);
        // Une poche d'air contre la mer, qui ne doit pas se remplir toute seule.
        world.SetBlock(At(-3, 1, 0), Block.Air);
        world.Fluids.Enabled = true;

        // Bâtir et casser loin de la paroi ne change rien.
        world.SetBlock(At(4, 1, 0), Block.Planches);
        world.SetBlock(At(-3, 1, 1), Block.Pierre);
        Assert.Equal(0, Run(world));
        Assert.Equal(Block.Air, Get(world, 1, 0, 0));

        world.Place(At(0, 0, 0), Block.Air);
        Run(world);
        Assert.True(Fluids.IsWaterFlow(Get(world, 0, 0, 0)));
        Assert.True(Fluids.IsWaterFlow(Get(world, 1, 0, 0)));
        Assert.Equal(Block.Air, Get(world, 1, 1, 0));
        Assert.Equal(0, world.Fluids.Pending);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void TheGeneratedWorldDoesNotMoveByItself(long seed)
    {
        var world = new World(seed);
        for (var x = -2; x <= 2; x++)
        for (var z = -2; z <= 2; z++) world.GetOrCreate(new ChunkPos(x, z));
        Assert.Equal(0, world.Fluids.Pending);
        Assert.Equal(0, Run(world, 2));
    }

    [Fact]
    public void WorkPerTickIsBounded()
    {
        var world = Floor(30);
        for (var x = -20; x <= 20; x += 5)
        for (var z = -20; z <= 20; z += 5) world.SetBlock(At(x, 8, z), Block.Eau);
        var worst = 0;
        for (var i = 0; i < 2000; i++) worst = Math.Max(worst, world.Fluids.Tick(0.05).Count);
        Assert.InRange(worst, 1, 2 * FluidSim.PerTick);
        Assert.Equal(0, world.Fluids.Pending);
    }

    [Fact]
    public void FlowingWaterIsSavedAndReadBack()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        world.SetBlock(At(6, 0, 6), Block.Lave);
        Run(world);
        world.TryGet(At(1, 0, 0).Chunk, out var chunk);
        var read = ChunkCodec.Decode(ChunkCodec.Encode(chunk));
        var p = At(1, 0, 0);
        Assert.Equal(Get(world, 1, 0, 0), read.Get(p.X & 15, p.Y, p.Z & 15));
    }

    [Fact]
    public void FlowsAreNotItemsAndSwimmingFollowsTheDepth()
    {
        Assert.False(Items.IsKnown((int)Block.EauCoulante));
        Assert.True(Fluids.Covers(Block.EauCoulante, 3.5));
        Assert.False(Fluids.Covers(Block.EauCoulante + 6, 3.5));
        Assert.True(Fluids.Covers(Block.Eau, 3.99));
    }

    [Fact]
    public void TheCurrentPointsDownstream()
    {
        var world = Floor();
        world.SetBlock(At(0, 0, 0), Block.Eau);
        Run(world);
        var current = Fluids.Current(world.Peek, At(3, 0, 0));
        Assert.True(current.X > 0.9f);
        Assert.Equal(default, Fluids.Current(world.Peek, At(0, 0, 0)));
    }
}
