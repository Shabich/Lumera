using Lumera.Core;

using Xunit;

namespace Lumera.Tests;

/// <summary>Les parures : quatre rangs par sorte, la meilleure seule compte, et chaque rang vaut mieux.</summary>
public class GearTests
{
    [Fact]
    public void ChaqueRangEstUnObjetFabricableAvecSonIcone()
    {
        var all = Gear.Families.SelectMany(f => f).ToList();
        Assert.All(Gear.Families, f => Assert.Equal(4, f.Count));
        Assert.Equal(12, all.Distinct().Count());
        Assert.All(all, id => Assert.Contains(Recipes.List, r => r.Result == id));
        Assert.Equal(12, all.Select(id => Items.Get(id).Icon).Distinct().Count());
        Assert.All(all, id => Assert.True((int)Items.Get(id).Icon < Kit.FirstTile));
        var pictures = all.Select(id => Picture(Items.Get(id).Icon)).ToList();
        Assert.Equal(12, pictures.Distinct().Count());
    }

    private static string Picture(Tile tile) => Convert.ToBase64String(Textures.Draw(tile).Color.Rgba);

    [Fact]
    public void LesAnciensObjetsGardentLeurNumeroEtLeurRang()
    {
        var old = Gear.Of([Items.Cape, Items.Bottes, Items.Talisman]);
        Assert.Equal((1014, 1024, 1019), (Items.Cape, Items.Bottes, Items.Talisman));
        Assert.Equal(new Gear(1, 3, 4), old);
        Assert.Equal(3.5, Gear.GlideSpeed(old.Cape));
        Assert.Equal(16, old.LightRadius);
        Assert.Equal(1, old.LavaWard);
    }

    [Fact]
    public void SeuleLaMeilleureCompte()
    {
        var gear = Gear.Of([Items.Cape, Items.CapeCristal, Items.CapeLunargent, Items.CapeCristal, Items.BottesCuir,
            Items.TalismanAmbre, Items.TalismanCuir]);
        Assert.Equal(new Gear(3, 1, 3), gear);
        Assert.Equal(12, gear.LightRadius);
        Assert.Equal(default, Gear.Of([(int)Block.Pierre]));
    }

    [Fact]
    public void LesBottesEtLaCapeSeMultiplient()
    {
        double[] boots = [0, 0.03, 0.06, 0.10, 0.15];
        for (var rank = 0; rank <= 4; rank++) Assert.Equal(boots[rank], new Gear(0, rank, 0).Armor, 6);
        Assert.Equal(1 - 0.75 * 0.85, new Gear(4, 4, 0).Armor, 6);
    }

    [Fact]
    public void ChaqueRangFaitMieuxQueLePrecedent()
    {
        for (var rank = 1; rank <= 4; rank++)
        {
            var (before, now) = (new Gear(rank - 1, rank - 1, rank - 1), new Gear(rank, rank, rank));
            Assert.True(now.Armor > before.Armor);
            if (rank > 1) Assert.True(Gear.GlideSpeed(rank) < Gear.GlideSpeed(rank - 1));
            Assert.True(now.LightRadius > before.LightRadius);
            Assert.Equal(rank == 4 ? 1 : 0, now.LavaWard);
        }
    }

    [Fact]
    public void LaCapeEtLesBottesAmortissentCoupsChutesEtVenin()
    {
        double Lost(Gear gear, Action<Vitals> blow)
        {
            var vitals = new Vitals { Gear = gear };
            blow(vitals);
            return Vitals.Max - vitals.Health;
        }
        var cape = new Gear(4, 0, 0);
        Assert.Equal(7.5, Lost(cape, v => v.Hurt(10)), 6);
        Assert.Equal(3, Lost(cape, v => v.Weaken(0, 4, 0)), 6);
        var boots = new Gear(0, 4, 0);
        Assert.Equal(8.5, Lost(boots, v => v.Hurt(10)), 6);
        Assert.Equal(Lost(default, v => v.Land(25)) * 0.85, Lost(boots, v => v.Land(25)), 6);
    }

    [Fact]
    public void SeulLeTalismanDeBraiseProtegeDeLaLave()
    {
        var other = new Vitals { Gear = new Gear(0, 0, 3) };
        other.Burn(10);
        Assert.Equal(10, other.Health);
        var safe = new Vitals { Gear = new Gear(0, 0, 4) };
        safe.Burn(10);
        Assert.Equal(Vitals.Max, safe.Health);
    }

    [Theory]
    [InlineData(1, 3.5)]
    [InlineData(4, 2)]
    public void LaCapePlaneSelonSonRang(int rank, double speed)
    {
        var body = new PlayerBody { X = 0.5, Y = 100, Z = 0.5, Cape = rank };
        for (var i = 0; i < 20; i++) body.Step(_ => Block.Air, new MoveInput(0, 0, true, false, false), 0.05);
        Assert.True(body.Gliding);
        Assert.Equal(-speed, body.VelocityY, 6);
    }
}
