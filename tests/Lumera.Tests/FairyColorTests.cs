using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class FairyColorTests
{
    [Fact]
    public void AucuneRobeNARougeNiJauneNiOrange()
    {
        for (var i = 0; i < FairyPalette.All.Count; i++)
        foreach (var color in Creatures.Get(Species.FeeDragon, i).Triangles.Select(t => t.Color).Distinct())
        {
            var (hue, saturation) = HueSaturation(color);
            Assert.True(saturation < 0.08 || hue is > 75 and < 335, $"{FairyPalette.All[i].Name} : {color:X6} (teinte {hue:0})");
        }
    }

    [Fact]
    public void LesRobesNeChangentQueLesCouleurs()
    {
        var shape = Creatures.Get(Species.FeeDragon);
        for (var i = 0; i < FairyPalette.All.Count; i++)
        {
            var model = Creatures.Get(Species.FeeDragon, i);
            Assert.Equal(shape.Pivots, model.Pivots);
            // Les plages de même couleur peuvent se découper autrement : on compare la surface de chaque membre.
            foreach (var limb in shape.Triangles.Select(t => t.Limb).Distinct())
                Assert.Equal(Area(shape, limb), Area(model, limb), 0.01);
        }
    }

    [Fact]
    public void ChaqueFeeDragonGardeSaRobe()
    {
        Assert.Equal(8, Creatures.Variants(Species.FeeDragon));
        Assert.Equal(Enumerable.Range(0, 8), Enumerable.Range(16, 8).Select(id => Creatures.LookOf(Species.FeeDragon, id)));
        // Le compagnon d'avant les robes : toujours la même, même renommé.
        var old = new CompanionData(Species.FeeDragon, "Sylphe", 1_790_000_000_123);
        Assert.Equal(old.Look, (old with { Name = "Brume" }).Look);
        var path = Path.GetTempFileName();
        try
        {
            (old with { Variant = 5 }).Save(path);
            Assert.Equal(5, CompanionData.Load(path)!.Look);
            File.WriteAllText(path, """{"Species":3,"Name":"Sylphe","BondedMs":1790000000123}""");
            Assert.Equal(old.Look, CompanionData.Load(path)!.Look);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void LaRobeVoyageAvecLaMonture()
    {
        var sent = new Lumera.Core.Net.Mounting(Species.FeeDragon, null, 1, 2, 3, 0, Anim.Vol, 6);
        using var memory = new MemoryStream();
        sent.Write(new BinaryWriter(memory));
        memory.Position = 0;
        Assert.Equal(sent, Lumera.Core.Net.Mounting.Read(new BinaryReader(memory)));
    }

    [Fact]
    public void SaPoussiereSuitSaRobe()
    {
        var menace = Wildlife.Ripostes[Species.FeeDragon];
        for (var id = 0; id < 8; id++)
            Assert.Equal(FairyPalette.All[id].Colors.Spot,
                Wildlife.ShotColor(new Creature { Id = id, Species = Species.FeeDragon }, menace));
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
