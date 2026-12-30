using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class LampTests
{
    [Fact]
    public void LesLampesDuCatalogueSEteignentEtSeRallument()
    {
        foreach (var family in Kit.Families)
        foreach (var piece in (string[])["Lampadaire", "Lanterne suspendue", "Brasero", "Bougies", "Applique"])
        {
            var (lit, many) = Kit.Find(family.Index, piece);
            for (var turn = 0; turn < many; turn++)
            {
                var on = (Block)((int)lit + turn);
                var off = Kit.Switched(on)!.Value;
                Assert.Equal(on, Kit.Switched(off));
                Assert.True(LightField.Emission(on) > 0);
                Assert.Equal(0, LightField.Emission(off));
                Assert.True(Rules.Allowed(on, off, Block.Pierre) && Rules.Allowed(off, on, Block.Pierre));
                Assert.Equal(Blocks.Get(on).Item, Blocks.Get(off).Item);
            }
        }
        Assert.Null(Kit.Switched(Block.Pierre));
    }
}
