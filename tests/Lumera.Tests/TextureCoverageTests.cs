using Lumera.Core;
using Xunit;

public class TextureCoverageTests
{
    [Fact]
    public void UnBlocPleinNEstJamaisTroue()
    {
        foreach (var block in Enum.GetValues<Block>().Where(Blocks.IsOpaque))
        foreach (var tile in (Tile[])[Blocks.Get(block).Top, Blocks.Get(block).Side, Blocks.Get(block).Bottom])
        {
            var image = Textures.Draw(tile).Color;
            var holes = Enumerable.Range(0, 32 * 32).Count(i => image.Rgba[i * 4 + 3] < 255);
            Assert.True(holes == 0, $"{block} / {tile} : {holes} pixels transparents");
        }
    }

    [Fact]
    public void ChaqueTextureEstDessinee()
    {
        // Aucune case de la liste ne reste vide : au moins quelques dizaines de pixels visibles.
        foreach (var tile in Enum.GetValues<Tile>())
        {
            var image = Textures.Draw(tile).Color;
            var seen = Enumerable.Range(0, 32 * 32).Count(i => image.Rgba[i * 4 + 3] > 0 && (image.Rgba[i * 4] | image.Rgba[i * 4 + 1] | image.Rgba[i * 4 + 2]) != 0);
            Assert.True(seen > 60, $"{tile} : {seen} pixels");
        }
    }
}
