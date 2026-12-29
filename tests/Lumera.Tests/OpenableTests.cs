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

public class OpenableRuleTests
{
    [Theory]
    [InlineData("Trappe")]
    [InlineData("Volets")]
    [InlineData("Portillon")]
    public void Le_jeu_accepte_vraiment_douvrir(string piece)
    {
        var world = new World(1);
        var at = new BlockPos(0, 200, 0);
        var closed = Kit.Find(3, piece).First;
        Assert.True(world.Place(at, closed));
        var swing = Kit.SwingOf(closed, 0)!;
        Assert.True(world.Place(at, swing.Open));
        Assert.True(world.Place(at, swing.Closed));
    }
}

public class DoorTests
{
    [Fact]
    public void Chaque_pays_a_sa_porte_en_deux_moities_et_son_echelle()
    {
        var world = new World(1);
        foreach (var family in Kit.Families)
        {
            var door = Kit.Find(family.Index, "Porte").First;
            var at = new BlockPos(0, 200, 0);
            world.SetBlock(at, Block.Air);
            for (var turn = 0; turn < 4; turn++)
            {
                var low = (Block)((int)door + turn);
                var high = (Block)((int)low + 4);
                Assert.Equal(1, Kit.DoorHalf(low));
                Assert.Equal(-1, Kit.DoorHalf(high));
                var swing = Kit.SwingOf(high, 0)!;
                Assert.True(Kit.Toggles(high, swing.Open));
                Assert.Equal(-1, Kit.DoorHalf(swing.Open));
                Assert.Equal(door, Blocks.Get(swing.Open).Item);
                Assert.All(Blocks.BoxesOf(swing.Open), b => Assert.InRange(b.Z1, 0, 1.001f));
            }
            var ladder = Kit.Find(family.Index, "Échelle").First;
            Assert.True(Blocks.Get(ladder).Climbable);
            Assert.False(Blocks.IsSolid(ladder));
            Assert.Contains(Recipes.List, r => r.Result == (int)ladder);
            Assert.Contains(Recipes.List, r => r.Result == (int)door);
        }
    }

    [Fact]
    public void Loreille_ouvre_les_deux_moities_dune_porte()
    {
        var world = new World(1);
        var door = Kit.Find(0, "Porte").First;
        world.SetBlock(new BlockPos(0, 200, 0), Resonance.Of(Echo.Bourgeon, 0, true));
        world.SetBlock(new BlockPos(3, 200, 0), Resonance.Of(Echo.Oreille, 0));
        world.SetBlock(new BlockPos(4, 200, 0), door);
        world.SetBlock(new BlockPos(4, 201, 0), (Block)((int)door + 4));
        Resonance.Tick(world, [(0.5, 200, 0.5)], [], false);
        var open = Kit.SwingOf(door, 0)!.Open;
        Assert.Equal(open, world.GetBlock(new BlockPos(4, 200, 0)));
        Assert.Equal((Block)((int)open + 4), world.GetBlock(new BlockPos(4, 201, 0)));
    }
}

public class ChestLidTests
{
    [Fact]
    public void La_texture_du_couvercle_reste_dans_sa_case()
    {
        // Hors de 0 à 1, la carte graphique étire le bord : une moitié du couvercle devenait unie.
        Assert.All(Mesher.ChestLid().Uvs, uv =>
        {
            Assert.InRange(uv.X, -0.001f, 1.001f);
            Assert.InRange(uv.Y, -0.001f, 1.001f);
        });
    }
}
