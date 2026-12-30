using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class EssentialTests
{
    private static World Flat(out BlockPos at)
    {
        var world = new World(1);
        at = new BlockPos(8, 200, 8);
        for (var x = 0; x < 16; x++)
        for (var z = 0; z < 16; z++)
            world.SetBlock(new BlockPos(x, 199, z), Block.Herbe);
        return world;
    }

    [Fact]
    public void LesNumerosNeBougentPas()
    {
        Assert.Equal(210, (int)Block.Torche);
        Assert.Equal(232, (int)Block.PousseSombre);
        Assert.Equal("Enduit blanc de lune", Blocks.Get((Block)300).Name);
        Assert.Equal("Escalier d'enduit rose pétale", Blocks.Get((Block)467).Name);
        Assert.Equal(1150, Items.Seau);
        Assert.Equal(1187, Items.Pigment + Essentials.Colors - 1);
        for (var id = Essentials.FirstId; id < Essentials.EndId; id++)
            if (Blocks.IsKnown((ushort)id)) Assert.True(Items.IsKnown((int)Blocks.Get((Block)id).Item) || id == (int)Block.Sentier, Blocks.Get((Block)id).Name);
    }

    [Fact]
    public void ToutObjetNouveauAUneRecetteOuUneSource()
    {
        var made = Recipes.List.Select(r => r.Result).ToHashSet();
        foreach (var item in Items.List.Where(i => i.Id is >= 1150 and < 1250 && i.Id is not (Items.SeauEau or Items.SeauLave)))
            Assert.True(made.Contains(item.Id), item.Name);
        foreach (var block in Blocks.List.Where(b => Essentials.Is(b.Id) && b.Id == b.Item && b.Id != Block.Sentier && !Essentials.IsSapling(b.Id)))
            Assert.True(made.Contains((int)block.Id), block.Name);
    }

    [Fact]
    public void LeSeauRamasseEtVerse()
    {
        var world = Flat(out var at);
        Assert.True(world.Place(at, Block.Eau));
        Assert.True(world.Place(at, Block.Air));
        Assert.Equal(Block.Air, world.GetBlock(at));
        Assert.True(world.Place(at, Block.Lave));
        // Verser de l'eau sur la lave : la roche se forme.
        Assert.True(world.Place(at, Block.Basalte));
        Assert.False(world.Break(new BlockPos(8, 0, 8)));
    }

    [Fact]
    public void LeGateauSeMangePartParPart()
    {
        var world = Flat(out var at);
        Assert.True(world.Place(at, Block.Gateau));
        for (var i = 0; i < Essentials.Bites; i++) Assert.True(world.Place(at, Essentials.Bitten(world.GetBlock(at))));
        Assert.Equal(Block.Air, world.GetBlock(at));
        Assert.Equal([((int)Block.Gateau, 1)], Items.Drops(Block.Gateau, 0));
        Assert.Empty(Items.Drops((Block)((int)Block.Gateau + 1), 0));
    }

    [Fact]
    public void LaRoseeFaitMurirEtLeverLesArbres()
    {
        var world = Flat(out var at);
        var soil = at.Offset(0, -1, 0);
        Assert.True(world.Place(soil, Block.Labour));
        Assert.True(world.Place(at, Block.Pousse));
        Assert.NotNull(Growth.Fertilize(world, soil, new Random(1)));
        Assert.Equal(Block.BleMur, world.GetBlock(at));

        var tree = new BlockPos(3, 200, 3);
        Assert.False(world.Place(tree.Offset(0, 5, 0), Block.PousseArbre));
        Assert.True(world.Place(tree, Block.PousseArbre));
        Assert.NotEmpty(Growth.Tree(world, tree, new Random(1)));
        Assert.Equal(Block.Tronc, world.GetBlock(tree));
    }

    [Fact]
    public void UnArbreNePoussePasSousUnToit()
    {
        var world = Flat(out var at);
        Assert.True(world.Place(at, Block.PousseSombre));
        world.SetBlock(at.Offset(0, 2, 0), Block.Pierre);
        Assert.Empty(Growth.Tree(world, at, new Random(1)));
        Assert.Equal(Block.PousseSombre, world.GetBlock(at));
    }

    [Fact]
    public void LesBlocsTeintsSeTournent()
    {
        var stair = Essentials.PlasterStair(3);
        var turned = Essentials.Oriented(stair, -Math.PI / 2, true);
        Assert.Equal(Essentials.PlasterStair(3, 1, true), turned);
        Assert.Equal([((int)stair, 1)], Items.Drops(turned, Items.PiocheBois));
        Assert.Equal(Essentials.PlasterSlab(2, true), Essentials.Oriented(Essentials.PlasterSlab(2), 0, true));
    }

    [Fact]
    public void LeCadreNeGardeQuUnObjetEtLeTonneauBeaucoup()
    {
        var world = Flat(out var at);
        Assert.True(world.Place(at, Block.Cadre));
        Assert.Equal(4, world.Deposit(at, Items.Boussole, 5));
        Assert.Equal(1, world.Deposit(at, Items.Horloge, 1));
        Assert.False(world.Break(at));
        var barrel = at.Offset(1, 0, 0);
        Assert.True(world.Place(barrel, Block.Tonneau));
        Assert.Equal(0, world.Deposit(barrel, (int)Block.Pierre, 200));
        Assert.Equal([((int)Block.Tonneau, 1)], Items.Drops(Block.Tonneau, 0));
    }

    [Fact]
    public void LesArmuresSeCumulent()
    {
        var gear = Gear.Of([Items.CasqueEcaille, Items.PlastronEcaille, Items.JambieresEcaille, Items.CasqueCuir]);
        Assert.Equal(3, gear.Helmet);
        Assert.Equal(1 - 0.9 * 0.8 * 0.86, gear.Armor, 6);
    }
}

public class SignTests
{
    [Fact]
    public void LeTexteDUnPanneauSuitLeChunk()
    {
        var world = new World(1);
        var at = new BlockPos(3, 200, 4);
        Assert.True(world.Place(at, Block.PanneauEst));
        Assert.True(world.SetSign(at, "  Chez Aube\n" + new string('x', 200)));
        Assert.Equal(Signs.MaxLength - 2, world.SignAt(at)!.Length);
        world.SetSign(at, "Chez Aube");
        world.TryGet(at.Chunk, out var chunk);
        var copy = ChunkCodec.Decode(ChunkCodec.Encode(chunk));
        Assert.Equal("Chez Aube", copy.Signs[(3, 200, 4)]);
        // Le panneau cassé, son texte disparaît.
        world.Break(at);
        Assert.Empty(chunk.Signs);
        Assert.False(world.SetSign(at, "rien"));
    }

    [Fact]
    public void OnFerreQuandCaMord()
    {
        var fishing = new Fishing(new Random(3));
        fishing.Throw(false);
        Assert.Equal(0, fishing.Reel());
        fishing.Throw(false);
        var bit = false;
        for (var i = 0; i < 400 && !bit; i++) bit = fishing.Update(0.1);
        Assert.True(bit);
        Assert.NotEqual(0, fishing.Reel());
        Assert.False(fishing.Cast);
    }

    [Fact]
    public void LeSablierDitLHeure()
    {
        Assert.StartsWith("Sablier : 12 h 00 — la nuit dans", Instruments.Clock(0.5, 1200));
        Assert.Contains("l'aube", Instruments.Clock(0.0, 1200));
        Assert.Contains("près de ton lit", Instruments.Compass(1, 1, 0, true));
    }
}
