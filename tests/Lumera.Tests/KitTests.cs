using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class KitTests
{
    private static IEnumerable<BlockInfo> Items_ => Blocks.List.Where(b => b.Family is not null && b.Id == b.Item);

    [Fact]
    public void LeCatalogueDepasseLargementCinqCentsBlocs()
    {
        Assert.True(Items_.Count() >= 500);
        Assert.Equal(Items_.Count(), Items_.Select(b => b.Name).Distinct().Count());
        Assert.All(Items_, b => Assert.True(Items.IsKnown((int)b.Id)));
    }

    [Fact]
    public void LesNumerosDuCatalogueNeBougentPas()
    {
        // Ces numéros sont dans les sauvegardes : si ce test casse, un modèle a été inséré au milieu.
        Assert.Equal("Pierre brute · pierre des prés", Blocks.Get((Block)4096).Name);
        Assert.Equal("Dalle (pierre brute) · pierre des prés", Blocks.Get((Block)4120).Name);
        Assert.Equal("Pierre brute · jaspe vert", Blocks.Get((Block)(4096 + Kit.PerFamily)).Name);
        Assert.All(Kit.Families, f => Assert.True(Kit.Pieces().Sum(p => Math.Max(1, p.Facings)) <= Kit.PerFamily));
    }

    [Fact]
    public void ChaqueTextureEstDessinee()
    {
        foreach (var tile in Textures.All.Where(t => (int)t >= Kit.FirstTile))
        {
            var (color, _) = Textures.Draw(tile);
            Assert.Contains(color.Rgba.Where((_, i) => i % 4 == 3), a => a > 0);
        }
        // Le shader des blocs n'accepte que mille couches de texture.
        Assert.True(Textures.All.Count() < 1000);
    }

    [Fact]
    public void ChaqueBlocAUneIconeEtTientDansSaCase()
    {
        foreach (var block in Items_)
            Assert.Contains(Kit.Icon(block.Id).Rgba.Where((_, i) => i % 4 == 3), a => a > 0);
        Assert.All(Blocks.List.Where(b => b.Shapes is not null), b => Assert.All(b.Shapes!, box =>
        {
            Assert.True(box.X0 >= 0 && box.Y0 >= 0 && box.Z0 >= 0 && box.X1 <= 1 && box.Y1 <= 1 && box.Z1 <= 1, b.Name);
            Assert.True(box.X1 > box.X0 && box.Y1 > box.Y0 && box.Z1 > box.Z0, b.Name);
        }));
    }

    [Fact]
    public void UnEscalierSeTourneEtSeRenverse()
    {
        var stair = Items_.First(b => b.Name.StartsWith("Escalier")).Id;
        Assert.Equal(stair, Kit.Oriented(stair, 0, false));
        var east = Kit.Oriented(stair, -Math.PI / 2, false);
        Assert.Contains(Blocks.BoxesOf(east), b => b.Y1 == 1 && b.X0 == 0.5f);
        var upside = Kit.Oriented(stair, 0, true);
        Assert.Contains(Blocks.BoxesOf(upside), b => b.Y0 == 0.5f && b.Z1 == 1);
        Assert.Equal((int)stair, Items.Drops(upside, Items.PiochePierre).Single().Item);
    }

    [Fact]
    public void UneDallePeutMonterEnHautDeLaCase()
    {
        var slab = Items_.First(b => b.Name.StartsWith("Dalle (")).Id;
        Assert.Equal(1, Blocks.BoxesOf(Kit.Oriented(slab, 0, true))[0].Y1);
        Assert.Equal(0.5f, Blocks.BoxesOf(Kit.Oriented(slab, 0, false))[0].Y1);
    }

    [Fact]
    public void UneClotureTendSesBrasVersSesVoisines()
    {
        var fence = Items_.First(b => b.Name.StartsWith("Clôture")).Id;
        var alone = Blocks.BoxesAt(fence, (_, _) => Block.Air).Count();
        var joined = Blocks.BoxesAt(fence, (dx, _) => dx == 1 ? fence : Block.Air).Count();
        Assert.True(joined > alone);
    }
}

public class BlockIconTests
{
    [Fact]
    public void ChaqueBlocQuOnTientAUneIconeVisible()
    {
        foreach (var info in Blocks.List.Where(b => b.Id == b.Item && b.Shape is not (Shape.None or Shape.Liquid) && b.Id != Block.Air))
            Assert.True(Kit.Icon(info.Id).Rgba.Where((_, i) => i % 4 == 3).Any(a => a > 0), info.Name);
    }
}
