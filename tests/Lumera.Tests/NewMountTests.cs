using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class NewMountTests
{
    [Fact]
    public void ToutesLesSellesSApprivoisent()
    {
        Assert.Equal(17, Saddles.All.Count);
        foreach (var species in Saddles.All.Keys)
        {
            Assert.True(CompanionData.IsMount(species));
            var food = CompanionData.FavoriteFood(species);
            Assert.True(Items.IsKnown(food));
            // Ce qu'on offre pour un cadeau n'est pas ce qui lance l'épreuve.
            if (Wildlife.Gifts.TryGetValue(species, out var gift)) Assert.NotEqual(gift.Want, food);
        }
    }

    [Fact]
    public void LeLionAileDevientUnCompagnon()
    {
        var path = Path.GetTempFileName();
        try
        {
            new CompanionData(Species.LionAile, "Zéphyr", 2).Save(path);
            Assert.Equal(Species.LionAile, CompanionData.Load(path)!.Species);
        }
        finally { File.Delete(path); }
    }
}
