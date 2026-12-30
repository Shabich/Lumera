using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class FairyColorTests
{
    [Fact]
    public void LesPropositionsNOntNiRougeNiJauneNiOrange()
    {
        for (var i = 0; i < FairyPalette.Proposals.Count; i++)
        foreach (var color in Creatures.FairyProposal(i).Triangles.Select(t => t.Color).Distinct())
        {
            var (hue, saturation) = HueSaturation(color);
            Assert.True(saturation < 0.08 || hue is > 75 and < 335, $"{FairyPalette.Proposals[i].Name} : {color:X6} (teinte {hue:0})");
        }
    }

    [Fact]
    public void LesPropositionsNeChangentQueLesCouleurs()
    {
        var shape = Creatures.Get(Species.FeeDragon);
        for (var i = 0; i < FairyPalette.Proposals.Count; i++)
        {
            var model = Creatures.FairyProposal(i);
            Assert.Equal(shape.Pivots, model.Pivots);
            // Les plages de même couleur peuvent se découper autrement : on compare la surface de chaque membre.
            foreach (var limb in shape.Triangles.Select(t => t.Limb).Distinct())
                Assert.Equal(Area(shape, limb), Area(model, limb), 0.01);
        }
    }

    private static double Area(CreatureModel model, Limb limb) => model.Triangles.Where(t => t.Limb == limb)
        .Sum(t => (double)System.Numerics.Vector3.Cross(t.B - t.A, t.C - t.A).Length() / 2);

    private static (double Hue, double Saturation) HueSaturation(int rgb)
    {
        double r = rgb >> 16 & 255, g = rgb >> 8 & 255, b = rgb & 255;
        var max = Math.Max(r, Math.Max(g, b));
        var spread = max - Math.Min(r, Math.Min(g, b));
        if (spread == 0) return (0, 0);
        var sixth = max == r ? (g - b) / spread : max == g ? (b - r) / spread + 2 : (r - g) / spread + 4;
        return ((sixth * 60 + 360) % 360, spread / max);
    }
}
