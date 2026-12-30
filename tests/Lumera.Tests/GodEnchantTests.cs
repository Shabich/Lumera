using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Les offrandes à Yshael, Oumé et Séïl, et l'effet de leurs six enchantements.</summary>
public sealed class GodEnchantTests
{
    private static int Packed(Enchantment e, int level) => Enchants.With(0, e, level);

    public static TheoryData<Enchantment, int> News => new()
    {
        { Enchantment.ButinGenereux, Items.EpeePierre }, { Enchantment.MainHeureuse, Items.HachePierre },
        { Enchantment.SeveDouce, Items.EpeeBois }, { Enchantment.LongSouffle, Items.TalismanCuir },
        { Enchantment.PasDuVent, Items.BottesCuir }, { Enchantment.GrandeVoile, Items.Cape },
    };

    [Theory]
    [MemberData(nameof(News))]
    public void TroisNiveauxDOffrandes(Enchantment e, int item)
    {
        var deity = Gods.Of(e);
        var bag = new Bag();
        bag.Slots[0] = new Stack(item, 1);
        for (var level = 1; level <= 3; level++)
        {
            Assert.NotNull(Enchants.Refusal(bag, 0, e));
            foreach (var offering in Enchants.Cost(deity.God, level)) bag.Add(offering.Accepts[0], offering.Count);
            if (level == 2)
            {
                Assert.Contains(deity.PeopleName, Enchants.Refusal(bag, 0, e)!);
                bag.Helped.Add(deity.People);
            }
            Assert.True(Enchants.Offer(bag, 0, e), Enchants.Refusal(bag, 0, e));
            Assert.Equal(level, Enchants.Level(bag.Slots[0]!.Enchant, e));
            // Toute l'offrande est partie.
            Assert.Single(bag.Slots, s => s is not null);
        }
        Assert.Contains(deity.Relic, Enchants.Cost(deity.God, 3)[0].Accepts);
        Assert.True(Enchants.IsValid(item, bag.Slots[0]!.Enchant));
        Assert.True(bag.Slots[0]!.Enchant <= ushort.MaxValue);
    }

    [Fact]
    public void ChaqueEnchantementASaDivinitéEtSonObjet()
    {
        Assert.Equal(Enchants.All.Count, Gods.All.Sum(g => g.Enchantments.Count));
        Assert.False(Enchants.Fits(Items.EpeeBois, Enchantment.MainHeureuse));
        Assert.False(Enchants.Fits(Items.Cape, God.Dorrun));
        Assert.True(Enchants.Fits(Items.Talisman, God.Oume));
        Assert.False(Enchants.Fits((int)Block.Pierre, God.Yshael));
    }

    [Fact]
    public void UnePileEnchantéeNeSeMélangePas()
    {
        var bag = new Bag();
        bag.Slots[0] = new Stack(Items.Talisman, 1, 0, Packed(Enchantment.LongSouffle, 2));
        bag.Add(Items.Talisman, 3);
        Assert.Equal(1, bag.Slots[0]!.Count);
        Assert.Equal(new Stack(Items.Talisman, 3), bag.Slots[1]);
        bag.Move(1, 0);
        Assert.Equal(Packed(Enchantment.LongSouffle, 2), bag.Slots[1]!.Enchant);
        Assert.Equal(1, bag.Slots[1]!.Count);
        // On n'enchante pas une pile entière d'un coup.
        foreach (var offering in Enchants.Cost(God.Oume, 1)) bag.Add(offering.Accepts[0], offering.Count);
        Assert.NotNull(Enchants.Refusal(bag, 0, Enchantment.LongSouffle));
    }

    [Fact]
    public void LeMeilleurEnchantementPossédéDeChaqueParureCompte()
    {
        var gear = Gear.Of(
        [
            new Stack(Items.CapeCarmine, 1),
            new Stack(Items.Cape, 1, 0, Packed(Enchantment.GrandeVoile, 2)),
            new Stack(Items.BottesCuir, 1, 0, Packed(Enchantment.PasDuVent, 3)),
            new Stack(Items.TalismanCuir, 1, 0, Packed(Enchantment.LongSouffle, 1)),
            null,
        ]);
        Assert.Equal((4, 1, 1), (gear.Cape, gear.Boots, gear.Talisman));
        Assert.Equal((2, 3, 1), (gear.Sail, gear.Leap, gear.Breath));
    }

    [Fact]
    public void LongSouffleFaitTenirPlusLongtempsSousLEau()
    {
        double Seconds(int level)
        {
            var v = new Vitals { Gear = new Gear(0, 0, 1) { Breath = level } };
            v.Refill();
            var t = 0.0;
            while (v.Air > 0) { v.Update(0.1, false, true); t += 0.1; }
            return t;
        }
        Assert.Equal(Vitals.Breath, Seconds(0), 0);
        Assert.Equal(Vitals.Breath * 2.5, Seconds(3), 0);
    }

    [Fact]
    public void SèveDouceRendUnPeuDeVieSansDépasserLeMaximum()
    {
        var v = new Vitals();
        v.Hurt(5);
        v.Heal(Enchants.Sap(Packed(Enchantment.SeveDouce, 2)));
        Assert.Equal(15.8, v.Health, 6);
        v.Heal(100);
        Assert.Equal(Vitals.Max, v.Health);
    }

    // Un sol plat à la hauteur 10, et rien au-dessus.
    private static Block? Flat(BlockPos p) => p.Y < 10 ? Block.Pierre : Block.Air;

    private static double Highest(int leap)
    {
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5, Leap = leap };
        body.Step(Flat, default, 0.02);
        body.Step(Flat, default, 0.02);
        var top = body.Y;
        for (var i = 0; i < 200; i++)
        {
            body.Step(Flat, new MoveInput(0, 0, i == 0, false, false), 0.01);
            top = Math.Max(top, body.Y);
            Assert.True(body.LandingSpeed <= 15, "un saut ne doit pas faire mal");
        }
        return top - 10;
    }

    [Fact]
    public void PasDuVentFaitSauterPlusHaut()
    {
        Assert.InRange(Highest(0), 1.1, 1.4);
        Assert.InRange(Highest(1), 1.6, 2.0);
        Assert.InRange(Highest(2), 2.1, 2.5);
        Assert.InRange(Highest(3), 2.5, 3.0);
    }

    /// <summary>Chute de 200 blocs en planant au début seulement ; renvoie le temps plané et le choc.</summary>
    private static (double Glided, double Shock) Fall(int sail)
    {
        var body = new PlayerBody { X = 0.5, Y = 210, Z = 0.5, Cape = 1, Sail = sail };
        double glided = 0, shock = 0;
        for (var i = 0; i < 4000 && !body.OnGround; i++)
        {
            body.Step(Flat, new MoveInput(0, 0, true, false, false), 0.02);
            if (body.Gliding) glided += 0.02;
            shock = Math.Max(shock, body.LandingSpeed);
        }
        Assert.True(body.OnGround);
        return (glided, shock);
    }

    [Fact]
    public void GrandeVoilePlanePlusLongtempsEtLAtterrissageNeFaitPlusMal()
    {
        var (plain, hard) = Fall(0);
        var (long_, soft) = Fall(3);
        Assert.Equal(Gear.GlideTime(1), plain, 0);
        Assert.Equal(Gear.GlideTime(1) * 2.5, long_, 0);
        Assert.True(hard > 30, $"sans enchantement, la chute fait mal ({hard})");
        Assert.Equal(0, soft);
    }

    [Fact]
    public void MainHeureuseDoubleParfoisAvecLeBonOutil()
    {
        var lucky = Packed(Enchantment.MainHeureuse, 3);
        Assert.True(Enchants.Doubles(lucky, Items.PiochePierre, Block.Pierre, 0.44));
        Assert.False(Enchants.Doubles(lucky, Items.PiochePierre, Block.Pierre, 0.46));
        Assert.False(Enchants.Doubles(lucky, Items.PiochePierre, Block.Terre, 0));
        Assert.True(Enchants.Doubles(lucky, Items.HachePierre, Block.Tronc, 0));
        Assert.False(Enchants.Doubles(0, Items.PiochePierre, Block.Pierre, 0));
    }

    [Fact]
    public void UnBlocPoséNEstPasUnBlocDOrigine()
    {
        var world = new World(1);
        var ground = world.Generator.HeightAt(40, 40);
        var p = new BlockPos(40, ground - 8, 40);
        var natural = new Pristine(world.Generator);
        Assert.True(natural.Is(p, world.GetBlock(p)));
        Assert.False(natural.Is(new BlockPos(40, ground + 30, 40), Block.Lunargent));
    }

    [Fact]
    public void ButinGénéreuxLaissePlusDObjets()
    {
        int Total(int looting)
        {
            var dice = new Random(5);
            return Enumerable.Range(0, 500).Sum(_ => Wildlife.Roll(Species.CerfLanterne, dice, looting).Sum(l => l.Count));
        }
        Assert.True(Total(3) > Total(1));
        Assert.True(Total(1) > Total(0));
        Assert.True(Total(3) > Total(0) * 1.6);
        // Le niveau voyage avec le coup, sans changer l'objet tenu.
        Assert.Equal(Wildlife.Strike(Items.EpeePierre), Wildlife.Strike(Items.EpeePierre, 0));
        Assert.True(Wildlife.Strike(Items.EpeePierre, 3) < Wildlife.Strike(Items.EpeePierre));
    }

    [Fact]
    public void LeCoupPorteLeButinJusquÀLaCréature()
    {
        int Total(int looting)
        {
            var wildlife = new Wildlife(new Random(2));
            var total = 0;
            for (var n = 0; n < 60; n++)
            {
                var deer = wildlife.Add(Species.CerfLanterne, 0, 200, 0);
                Interaction result = default;
                for (var i = 0; i < 200 && result.Loot is null; i++)
                    result = wildlife.Interact(deer.Id, Wildlife.Strike(Items.EpeePierre, looting));
                total += result.Loot!.Sum(l => l.Count);
            }
            return total;
        }
        Assert.True(Total(3) > Total(0) * 1.5);
    }
}
