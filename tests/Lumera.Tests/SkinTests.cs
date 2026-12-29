using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class SkinTests
{
    [Fact]
    public void UnSkinTientDansUnNombreEtSeDessine()
    {
        var mine = new Skin(true, 6, 11, 7, true, 7, 11, 6, 7);
        Assert.Equal(mine, Skin.From(mine.Code));
        Assert.Null(Skin.From(9));
        Assert.Equal(Creatures.Variants(Species.Veilleur), Skin.Presets.Length);
        var model = Creatures.Get(Species.Veilleur, mine.Code);
        Assert.NotEmpty(model.Triangles);
        Assert.Contains("Ta composition", model.Role);
    }

    [Fact]
    public void ToutesLesValeursDeChaqueChoixDonnentUnModele()
    {
        for (var i = 0; i < 12; i++)
        {
            var s = new Skin(i % 2 == 0, i % Skin.Tones.Length, i, i % Skin.Styles.Length, i % 3 == 0,
                i % Skin.EyeColors.Length, i, i % Skin.Extras.Length, i % Skin.Accents.Length);
            Assert.NotEmpty(Creatures.Get(Species.Veilleur, s.Code).Triangles);
        }
    }

    [Fact]
    public void UnNombreAbimeResteDansLesListes()
    {
        var s = Skin.From(unchecked((int)0x7FFFFFFF))!;
        Assert.InRange(s.Extra, 0, Skin.Extras.Length - 1);
        Assert.InRange(s.Outfit, 0, Skin.Outfits.Length - 1);
    }
}
