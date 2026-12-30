using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class PixelFontTests
{
    [Fact]
    public void ToutesLesLettresFrancaisesSontDessinees()
    {
        const string wanted = "abcdefghijklmnopqrstuvwxyzàâäçéèêëîïôöùûüÿœæABCDEFGHIJKLMNOPQRSTUVWXYZÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸŒÆ" +
                              "0123456789.,:;!?'’\"()[]-–—…«»+=*/%&#@€°_×·•●○◆◀▶";
        Assert.DoesNotContain(wanted, c => !PixelFont.Glyphs.ContainsKey(c));
    }

    [Fact]
    public void LesLignesDUneLettreOntLaMemeLargeur() =>
        Assert.All(PixelFont.Glyphs, g => Assert.All(g.Value.Rows, row => Assert.Equal(g.Value.Width, row.Length)));

    [Fact]
    public void LeFichierTrueTypeAEntete()
    {
        var file = PixelFont.Build();
        Assert.Equal([0, 1, 0, 0, 0, 10], file.Take(6).Select(b => (int)b));
    }
}
