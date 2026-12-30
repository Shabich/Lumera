using System.Numerics;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class SnapPlantModelTests
{
    private static readonly PlantMood Calm = new(0, 0, 0, -1);

    [Fact]
    public void ElleEstGrandeEtPoseeAuSol()
    {
        var tris = SnapPlant.Frozen(Calm);
        var points = tris.SelectMany(t => new[] { t.A, t.B, t.C }).ToList();
        Assert.InRange(points.Max(p => p.Y), 2f, 3f);
        Assert.InRange(points.Min(p => p.Y), -0.1f, 0.05f);
        Assert.InRange(points.Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z))), 0.9f, 1.8f);
        // Partagée entre toutes, mais raisonnable : la jungle en porte beaucoup.
        Assert.InRange(tris.Count, 2000, 30000);
    }

    [Fact]
    public void LaGueuleSOuvrePuisClaque()
    {
        var breathing = SnapPlant.Gape(Calm, 0);
        var near = SnapPlant.Gape(Calm with { Attention = 1 }, 0);
        Assert.True(near > breathing + 0.5f);
        Assert.Equal(0, SnapPlant.Gape(Calm with { Attention = 1, Snap = 0.1f }, 0));
        Assert.Equal(near, SnapPlant.Gape(Calm with { Attention = 1, Snap = SnapPlant.SnapEvery }, 0), 3);
    }

    [Fact]
    public void ChaqueMorceauSuitSonPorteur()
    {
        for (var i = 0; i < SnapPlant.Parts.Count; i++) Assert.True(SnapPlant.Parts[i].Parent < i);
        Assert.Equal(6, SnapPlant.Parts.Count(p => p.Role is PlantRole.UpperJaw or PlantRole.LowerJaw));
    }

    [Fact]
    public void LeDecorNeDessinePlusLaCroixMaisNoteLaPlante()
    {
        var world = new World(1);
        var p = new BlockPos(3, 250, 3);
        world.SetBlock(p, Block.PlanteMachoire);
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            _ = world.GetBlock(new BlockPos(dx * 16, 0, dz * 16));
        var snapshot = SectionSnapshot.Capture(world, p.Chunk, p.Y >> 4)!;
        var (solid, _) = Mesher.Build(snapshot);
        Assert.Equal(new Vector3(3, 250 & 15, 3), Assert.Single(solid.Plants));
    }
}
