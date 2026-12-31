using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class BondMarkTests
{
    [Fact]
    public void Chaque_monture_porte_des_motifs_qui_s_etendent_avec_le_lien()
    {
        var missing = new List<string>();
        foreach (var species in Saddles.All.Keys)
        {
            var model = Creatures.Get(species);
            Assert.Empty(BondMarks.OnMount(model, 0));
            var sizes = Enumerable.Range(1, 5).Select(level => BondMarks.OnMount(model, level).Count).ToList();
            if (sizes[0] == 0 || sizes.Zip(sizes.Skip(1)).Any(p => p.Second <= p.First))
                missing.Add($"{species} : {string.Join(", ", sizes)}");
            var colors = BondMarks.OnMount(model, 5).Select(m => m.Color).ToHashSet();
            Assert.Contains(BondMarks.Turquoise, colors);
            Assert.Contains(BondMarks.Violet, colors);
            Assert.Contains(BondMarks.SpeciesColor(species), colors);
        }
        Assert.Empty(missing);
    }

    [Fact]
    public void Les_bras_du_veilleur_portent_les_memes_couleurs()
    {
        var rider = Creatures.Get(Species.Veilleur);
        var sizes = Enumerable.Range(1, 5).Select(level => BondMarks.OnArm(Species.Drake, level).Count).ToList();
        for (var i = 1; i < sizes.Count; i++) Assert.True(sizes[i] > sizes[i - 1]);
        Assert.Contains(BondMarks.OnArm(Species.Drake, 5), m => m.Color == BondMarks.SpeciesColor(Species.Drake));
        Assert.All(BondMarks.OnArm(Species.Drake, 5), m =>
            Assert.True(m.Along is >= 0 and < BondMarks.ArmSlices && m.Across is >= 0 and < BondMarks.ArmColumns && m.Face is >= 0 and < 4));
        Assert.Empty(BondMarks.OnArm(Species.Drake, 0));
        Assert.NotEmpty(BondMarks.OnRider(rider, Species.Drake, 1));
    }

    [Fact]
    public void Discrets_le_jour_visibles_la_nuit_avec_un_eclair_au_debut()
    {
        Assert.Equal(0, BondMarks.Opacity(0, 0, 100));
        for (var level = 1; level <= 5; level++)
            Assert.True(BondMarks.Opacity(level, 0, 100) > 2 * BondMarks.Opacity(level, 1, 100));
        Assert.True(BondMarks.Opacity(5, 1, 100) > BondMarks.Opacity(1, 1, 100));
        Assert.Equal(1, BondMarks.Opacity(1, 1, 0), 3);
        Assert.Equal(0, BondMarks.Flash(BondMarks.FlashSeconds));
    }
}
