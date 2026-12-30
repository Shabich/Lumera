using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ItemIconTests
{
    [Fact]
    public void ChaquePiecePorteeAUneIconeEnVolume()
    {
        Assert.Equal(21, ItemIcons.Items.Count);
        var seen = new HashSet<string>();
        foreach (var item in ItemIcons.Items)
        {
            var rgba = ItemIcons.Rgba(item);
            var covered = 0;
            for (var i = 3; i < rgba.Length; i += 4) if (rgba[i] >= 128) covered++;
            // Assez grande pour être reconnue, sans remplir toute la case.
            Assert.InRange(covered, ItemIcons.Side * ItemIcons.Side / 6, ItemIcons.Side * ItemIcons.Side * 9 / 10);
            // Aucune pièce n'a la même image qu'une autre.
            Assert.True(seen.Add(Convert.ToBase64String(rgba)));
        }
    }

    [Fact]
    public void LesAutresObjetsGardentLeurDessin()
    {
        Assert.False(ItemIcons.Has(Items.Baton));
        Assert.False(ItemIcons.Has(Abysses.Conque));
    }
}
