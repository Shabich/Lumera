using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ItemTests
{
    private static bool Alone(Station s) => false;

    private static Recipe For(int result) => Recipes.List.First(r => r.Result == result);

    [Fact]
    public void LesPilesSeCompletentAvantDOuvrirUneCase()
    {
        var bag = new Bag();
        bag.Add((int)Block.Terre, 60);
        bag.Add((int)Block.Terre, 10);
        Assert.Equal(64, bag.Slots[0]!.Count);
        Assert.Equal(6, bag.Slots[1]!.Count);
        Assert.Equal(30, bag.Add((int)Block.Terre, 64 * 36 - 70 + 30));
    }

    [Fact]
    public void DuBoisAuPremierOutil()
    {
        var bag = new Bag();
        bag.Add((int)Block.Tronc, 3);
        for (var i = 0; i < 3; i++) Assert.True(bag.Craft(For((int)Block.Planches), Alone));
        Assert.True(bag.Craft(For((int)Block.Etabli), Alone));
        Assert.True(bag.Craft(For(Items.Baton), Alone));
        Assert.False(bag.Craft(For(Items.PiocheBois), Alone));
        Assert.True(bag.Craft(For(Items.PiocheBois), s => s == Station.Workbench));
        Assert.Equal(1, bag.Count(Items.PiocheBois));
        Assert.Equal(3, bag.Count((int)Block.Planches));
    }

    [Fact]
    public void LaPierreDemandeUnePioche()
    {
        Assert.Empty(Items.Drops(Block.Pierre, 0));
        Assert.Equal([((int)Block.Pierre, 1)], Items.Drops(Block.Pierre, Items.PiocheBois));
        Assert.Empty(Items.Drops(Block.Lunargent, Items.PiocheBois));
        Assert.True(Items.BreakSeconds(Block.Pierre, Items.PiochePierre) < Items.BreakSeconds(Block.Pierre, Items.PiocheBois));
        Assert.True(Items.BreakSeconds(Block.Tronc, Items.HacheBois) < Items.BreakSeconds(Block.Tronc, 0));
    }

    [Fact]
    public void UnChunkRemplaceReprendLaRecolteEtRendCeQuiEtaitPose()
    {
        var chunk = new ChunkPos(1, 1);
        var bag = new Bag();
        bag.Add((int)Block.Planches, 5);
        bag.Remove((int)Block.Planches, 2);
        bag.Note(chunk, (int)Block.Planches, -2); // posées
        bag.Add((int)Block.Lunargent, 3);
        bag.Note(chunk, (int)Block.Lunargent, 3); // récoltés
        bag.Remove((int)Block.Lunargent, 2);       // dont deux déjà dépensés

        bag.Revert(chunk);
        Assert.Equal(5, bag.Count((int)Block.Planches));
        Assert.Equal(0, bag.Count((int)Block.Lunargent));
        Assert.Equal(2, bag.Debt[(int)Block.Lunargent]);
        bag.Add((int)Block.Lunargent, 3);
        Assert.Equal(1, bag.Count((int)Block.Lunargent));
    }

    [Fact]
    public void LInventaireSurvitALaSauvegarde()
    {
        var bag = new Bag();
        bag.Add(Items.PiocheBois, 1);
        bag.Note(new ChunkPos(-3, 4), (int)Block.Terre, 2);
        var copy = new Bag();
        copy.Load(System.Text.Json.JsonSerializer.Deserialize<BagState>(System.Text.Json.JsonSerializer.Serialize(bag.Save())));
        Assert.Equal(1, copy.Count(Items.PiocheBois));
        Assert.Equal(2, copy.Ledger[new ChunkPos(-3, 4)][(int)Block.Terre]);
    }

    [Fact]
    public void ChaqueObjetAUnUsageOuUneSource()
    {
        foreach (var recipe in Recipes.List)
        {
            Assert.True(Items.IsKnown(recipe.Result));
            Assert.All(recipe.Needs, n => Assert.True(Items.IsKnown(n.Item)));
        }
    }

    [Fact]
    public void IlYADesFilonsSousTerre()
    {
        var generator = new TerrainGenerator(1);
        var found = new HashSet<Block>();
        for (var cx = 0; cx < 6; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(cx, 0));
            for (var y = 1; y < 190; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                found.Add(chunk.Get(x, y, z));
        }
        Assert.Contains(Block.AmbreBraise, found);
        Assert.Contains(Block.Lunargent, found);
    }
}

public class BagMoveTests
{
    [Fact]
    public void OnRangeSonSacSansRienPerdreNiCreer()
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack((int)Block.Terre, 40);
        bag.Slots[1] = new Stack((int)Block.Pierre, 3);
        var half = bag.Split(0);
        Assert.Equal(20, bag.Slots[half]!.Count);
        bag.Move(half, 0, 1);
        Assert.Equal((21, 19), (bag.Slots[0]!.Count, bag.Slots[half]!.Count));
        bag.Move(half, 0);
        Assert.Equal(40, bag.Slots[0]!.Count);
        Assert.Null(bag.Slots[half]);
        bag.Move(0, 1);
        Assert.Equal(((int)Block.Pierre, (int)Block.Terre), (bag.Slots[0]!.Item, bag.Slots[1]!.Item));
        Assert.Equal((40, 3), (bag.Count((int)Block.Terre), bag.Count((int)Block.Pierre)));
    }
}
