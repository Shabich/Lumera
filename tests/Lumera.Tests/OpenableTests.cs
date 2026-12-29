using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class OpenableTests
{
    private static readonly double[] Yaws = [0, Math.PI / 2, Math.PI, -Math.PI / 2];

    [Theory]
    [InlineData("Trappe")]
    [InlineData("Volets")]
    [InlineData("Portillon")]
    public void Ouvrir_puis_fermer_rend_le_meme_bloc(string piece)
    {
        foreach (var family in Kit.Families)
        {
            var (first, facings) = Kit.Find(family.Index, piece);
            for (var turn = 0; turn < facings; turn++)
            foreach (var yaw in Yaws)
            {
                var closed = (Block)((int)first + turn);
                var open = Kit.SwingOf(closed, yaw)!.Open;
                Assert.NotEqual(closed, open);
                // Cassé ouvert, on récupère l'objet fermé.
                Assert.Equal(first, Blocks.Get(open).Item);
                Assert.Equal(closed, Kit.SwingOf(open, yaw + 1)!.Closed);
                Assert.All(Blocks.BoxesOf(open), b =>
                {
                    Assert.InRange(Math.Min(b.X0, Math.Min(b.Y0, b.Z0)), -0.001f, 1);
                    Assert.InRange(Math.Max(b.X1, Math.Max(b.Y1, b.Z1)), 0, 1.001f);
                });
            }
        }
    }

    [Fact]
    public void Un_bloc_ordinaire_ne_souvre_pas()
    {
        Assert.Null(Kit.SwingOf(Block.Terre, 0));
        Assert.Null(Kit.SwingOf(Kit.Find(0, "Table").First, 0));
    }
}
