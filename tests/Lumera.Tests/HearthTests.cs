using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class HearthTests
{
    [Fact]
    public void OnlyLitFiresHaveDancingFlames()
    {
        Assert.Equal(Hearths.Kind.Camp, Hearths.Of(Block.FeuDeCampAllume));
        Assert.Equal(Hearths.Kind.None, Hearths.Of(Block.FeuDeCamp));
        foreach (var family in Kit.Families)
        {
            var lit = Kit.Find(family.Index, "Brasero").First;
            Assert.Equal(Hearths.Kind.Brazier, Hearths.Of(lit));
            Assert.Equal(Hearths.Kind.None, Hearths.Of(Kit.Switched(lit)));
        }
    }

    [Fact]
    public void TheBarrelSplitsIntoABodyAndALid()
    {
        var body = Mesher.BarrelBody();
        var lid = Mesher.BarrelLid();
        Assert.All(body.Positions, p => Assert.InRange(p.Y, 0, Mesher.BarrelHinge));
        // Le couvercle est dans le repère de sa charnière : il part de 0 vers l'avant.
        Assert.All(lid.Positions, p => Assert.InRange(p.Y, 0, 1 - Mesher.BarrelHinge));
        Assert.All(lid.Positions, p => Assert.InRange(p.Z, 0, 14 / 16f));
    }
}
