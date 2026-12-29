using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Les bugs trouvés en relisant le jeu.</summary>
public class ReviewTests
{
    [Fact]
    public void La_resonance_ne_date_pas_le_terrain()
    {
        var w = new World(1, utcNowMs: () => 5_000);
        w.SetBlock(new BlockPos(0, 200, 0), Resonance.Of(Echo.Veilleuse, 0));
        var chunk = w.GetOrCreate(new ChunkPos(0, 0));
        chunk.ModifiedUtcMs = 1_000;
        Assert.NotEmpty(Resonance.Tick(w, [(0.5, 200, 0.5)], [], night: true));
        Assert.Equal(1_000, chunk.ModifiedUtcMs);
    }

    [Fact]
    public void Le_contenu_dun_coffre_recu_est_a_enregistrer()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        var w = new World(1, WorldStorage.OpenOrCreate(dir, 1));
        var at = new BlockPos(0, 200, 0);
        w.SetBlock(at, Block.Coffre);
        w.Save();
        var content = new Stack?[Chunk.ChestSlots];
        content[0] = new Stack(Items.Baie, 3);
        Assert.Equal(0, w.UnsavedCount);
        w.ReceiveChest(at, content, 0);
        Assert.Equal(1, w.UnsavedCount);
        Assert.Equal(3, w.ChestAt(at)![0]!.Count);
        Directory.Delete(dir, recursive: true);
    }

    [Fact]
    public void Ce_qui_na_pas_de_place_attend_puis_rentre()
    {
        var bag = new Bag();
        for (var i = 0; i < Bag.Size; i++) bag.Slots[i] = new Stack((int)Block.Terre, 64);
        bag.Keep(Items.Baie, 5);
        Assert.False(bag.Reclaim());
        bag.Slots[0] = null;
        Assert.True(bag.Reclaim());
        Assert.Equal(5, bag.Count(Items.Baie));
        Assert.Empty(bag.Overflow);
    }

    [Theory]
    [InlineData(Species.FeeDragon)]
    [InlineData(Species.Drake)]
    [InlineData(Species.Orque)]
    [InlineData(Species.Basilic)]
    public void Une_monture_prend_sa_nourriture_au_lieu_quon_la_mange(Species species) =>
        Assert.True(Wildlife.Takes(species, CompanionData.FavoriteFood(species)));

    [Fact]
    public void Un_fichier_danimaux_abime_nempeche_pas_douvrir()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, "");
        Assert.Empty(new Livestock(path).All);
        File.Delete(path);
        File.Delete(path + ".abime");
    }
}
