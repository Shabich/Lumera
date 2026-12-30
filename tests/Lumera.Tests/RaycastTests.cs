using System.Numerics;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class RaycastTests
{
    private static readonly BlockPos Thing = new(2, 0, 0), Wall = new(4, 0, 0);

    private static RayHit? Cast(Block block, float y, float z, bool water = false) =>
        Raycast.Cast(p => p == Thing ? block : p == Wall ? Block.Pierre : Block.Air,
            new Vector3(0.5f, y, z), Vector3.UnitX, 10, water);

    [Theory]
    [InlineData(Block.Torche, 0.5f, 0.1f)]
    [InlineData(Block.Torche, 0.95f, 0.5f)]
    [InlineData(Block.HerbeHaute, 0.5f, 0.05f)]
    public void OnViseDerriereUnBlocFin(Block block, float y, float z) => Assert.Equal(Wall, Cast(block, y, z)!.Value.Block);

    [Fact]
    public void LaTorcheElleMemeSeViseEtSeComplete()
    {
        var hit = Cast(Block.Torche, 0.5f, 0.5f)!.Value;
        Assert.Equal((Thing, new BlockPos(1, 0, 0)), (hit.Block, hit.Previous));
        Assert.InRange(hit.Distance, 1.5f, 2.5f);
    }

    [Fact]
    public void UnTapisSeViseParDessus()
    {
        var floor = new BlockPos(0, 0, 0);
        var hit = Raycast.Cast(p => p == floor ? Essentials.Carpet(0) : Block.Air, new(0.5f, 2.5f, 0.5f), -Vector3.UnitY, 5)!.Value;
        Assert.Equal((floor, new BlockPos(0, 1, 0)), (hit.Block, hit.Previous));
        Assert.Equal(2.5f - 1 / 16f, hit.Distance, 3);
        // Juste au-dessus du tapis, le regard passe.
        Assert.Equal(Wall, Cast(Essentials.Carpet(0), 0.5f, 0.5f)!.Value.Block);
    }

    [Fact]
    public void LaPlanteDesMersCompteCommeLEauPourLeSeau() =>
        Assert.Equal(Thing, Cast(Block.Algue, 0.5f, 0.05f, water: true)!.Value.Block);

    [Fact]
    public void LEchafaudageAjoureEtLeGateauEntameSeVisentAuMilieu()
    {
        Assert.Equal(Thing, Cast(Block.Echafaudage, 0.5f, 0.5f)!.Value.Block);
        Assert.Equal(Thing, Cast((Block)((int)Block.Gateau + 5), 0.3f, 0.2f)!.Value.Block);
    }
}
