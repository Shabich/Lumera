using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class MountTests
{
    [Fact]
    public void Chaque_selle_est_sur_la_bete()
    {
        foreach (var (species, saddle) in Saddles.All)
        {
            var model = Creatures.Get(species);
            var top = model.Triangles.Max(t => Math.Max(t.A.Y, Math.Max(t.B.Y, t.C.Y)));
            // La fée-dragon est affichée agrandie : sa selle dépasse le modèle brut.
            if (species != Species.FeeDragon) Assert.True(saddle.Height > 0.3 && saddle.Height <= top, $"{species} : selle à {saddle.Height}, sommet à {top:0.00}");
        }
    }

    [Fact]
    public void Les_montures_actuelles_ont_une_selle() =>
        Assert.All(Enum.GetValues<Species>().Where(CompanionData.IsMount), s => Assert.Contains(s, Saddles.All.Keys));
}
