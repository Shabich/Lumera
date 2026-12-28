using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class LightTests
{
    private static SectionSnapshot Snapshot(World world)
    {
        for (var z = -1; z <= 1; z++)
        for (var x = -1; x <= 1; x++)
            world.GetOrCreate(new ChunkPos(x, z));
        return SectionSnapshot.Capture(world, new ChunkPos(0, 0), 300 >> 4)!;
    }

    [Fact]
    public void LaLanterneEclaireMaisPasATraversLesMurs()
    {
        var world = new World(1);
        const int y = 296; // soit la case 8 de la section
        // Une boîte fermée autour de la case (8, 8, 8).
        world.Place(new(8, y, 8), Block.Lanterne);
        for (var a = -1; a <= 1; a++)
        for (var b = -1; b <= 1; b++)
        for (var c = -1; c <= 1; c++)
            if (Math.Abs(a) + Math.Abs(b) + Math.Abs(c) == 1)
                world.Place(new(2 + a, y + 2 + b, 2 + c), Block.Pierre);
        var light = Snapshot(world).Light!;
        Assert.Equal(14, light.At(8, 8, 8));
        Assert.Equal(11, light.At(11, 8, 8));
        Assert.Equal(0, light.At(2, 2, 2));
    }

    [Fact]
    public void UneLampeDuCarreVoisinPorteIci()
    {
        var world = new World(1);
        world.GetOrCreate(new ChunkPos(-1, 0));
        world.Place(new(-3, 300, 4), Block.Lanterne);
        world.Place(new(8, 290, 8), Block.Pierre);
        Assert.Equal(14 - 3, Snapshot(world).Light!.At(0, 300 & 15, 4));
    }

    [Fact]
    public void SansLampeAucunCalcul()
    {
        var world = new World(1);
        world.Place(new(4, 300, 4), Block.Pierre);
        Assert.Null(Snapshot(world).Light);
    }
}
