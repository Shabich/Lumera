using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class SwordTests
{
    [Fact]
    public void Swords_exist_can_be_crafted_and_have_an_icon()
    {
        foreach (var id in new[] { Items.EpeeBois, Items.EpeePierre, Items.EpeeLunargent })
        {
            Assert.Equal(ToolKind.Sword, Items.Get(id).Tool);
            // Les textures du catalogue viennent après : une icône ne doit pas tomber dans leur plage.
            Assert.True((int)Items.Get(id).Icon < Kit.FirstTile);
            Assert.Contains(Recipes.List, r => r.Result == id);
            Assert.Contains(Textures.Draw(Items.Get(id).Icon).Color.Rgba.Where((_, i) => i % 4 == 3), a => a > 0);
        }
    }
}
