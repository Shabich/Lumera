using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class LootTests
{
    private static World Flat()
    {
        var world = new World(1, null);
        for (var z = -20; z <= 20; z++)
        for (var x = -20; x <= 20; x++)
        {
            world.GetOrCreate(ChunkPos.Of(x, z));
            world.Place(new(x, 300, z), Block.Pierre);
        }
        return world;
    }

    private static Interaction Kill(Wildlife wildlife, Creature c)
    {
        for (var i = 0; i < Wildlife.Health(c.Species) * 2; i++)
        {
            var result = wildlife.Interact(c.Id, Wildlife.Strike(0));
            if (result.Loot is not null) return result;
        }
        throw new Xunit.Sdk.XunitException($"{c.Species} ne meurt pas");
    }

    [Fact]
    public void ChaqueEspecePeutMourir()
    {
        var wildlife = new Wildlife(new Random(1));
        // Les légendaires ne meurent pas : vaincues, elles se rendorment (voir LegendTests).
                foreach (var species in Enum.GetValues<Species>().Where(s => s != Species.Martelin && !Creatures.IsLegend(s)))
        {
            var c = wildlife.Add(species, 0, 200, 0);
            var result = Kill(wildlife, c);
            Assert.DoesNotContain(c, wildlife.All);
            Assert.Contains("est vaincu", result.Message);
        }
    }

    [Fact]
    public void ChaqueEspeceAUneTableDeButinValable()
    {
        foreach (var species in Enum.GetValues<Species>())
        {
            Assert.True(Wildlife.Health(species) > 0, $"{species} sans vie");
            Assert.NotEmpty(Wildlife.Table(species));
            foreach (var loot in Wildlife.Table(species))
            {
                Assert.True(Items.IsKnown(loot.Item), $"{species} : objet {loot.Item}");
                Assert.InRange(loot.Chance, 0.01, 1);
                Assert.InRange(loot.Min, 1, loot.Max);
                Assert.InRange(loot.Max, 1, 32);
            }
            Assert.All(Wildlife.Roll(species, new Random(3)), l => Assert.InRange(l.Count, 1, 64));
        }
        Assert.DoesNotContain(Wildlife.Preys.Keys, Wildlife.IsMonster);
    }

    [Fact]
    public void LeButinEstTireAuSort()
    {
        Assert.Equal(Wildlife.Roll(Species.OursRuche, new Random(7)), Wildlife.Roll(Species.OursRuche, new Random(7)));
        var dice = new Random(1);
        var rolls = Enumerable.Range(0, 200).Select(_ => Wildlife.Roll(Species.CerfLanterne, dice)).ToList();
        Assert.Contains(rolls, r => r.Any(l => l.Item == Items.ViandeCrue));
        Assert.Contains(rolls, r => r.All(l => l.Item != Items.ViandeCrue));
        Assert.True(rolls.SelectMany(r => r).Where(l => l.Item == Items.ViandeCrue).Select(l => l.Count).Distinct().Count() > 1);
    }

    [Fact]
    public void LesCompagnonsSontProteges()
    {
        var wildlife = new Wildlife(new Random(1));
        var walker = new CompanionWalker(new Random(1));
        Assert.False(Wildlife.CanBeStruck(walker.Body));
        Assert.Null(wildlife.Interact(walker.Body.Id, Wildlife.Strike(0)).Loot);

        // Le cerf qui porte quelqu'un ne se frappe pas.
        var deer = wildlife.Add(Species.CerfLanterne, 0, 200, 0);
        wildlife.Interact(deer.Id, 0);
        Assert.False(Wildlife.CanBeStruck(deer));
        for (var i = 0; i < 40; i++) Assert.Null(wildlife.Interact(deer.Id, Wildlife.Strike(Items.HachePierre)).Loot);
        Assert.Contains(deer, wildlife.All);
    }

    [Fact]
    public void UnHabitantFrappeSEnfuit()
    {
        var world = Flat();
        var wildlife = new Wildlife(new Random(1));
        var neli = wildlife.Add(Species.Neli, 2.5, 301, 0.5);
        wildlife.Interact(neli.Id, Wildlife.Strike(0));
        for (var i = 0; i < 20; i++) wildlife.Update(world, [new Presence(0, 0.5, 301, 0.5, 0)], false, 0.1);
        Assert.True(neli.X > 3.5, $"encore là : {neli.X}");
    }

    [Fact]
    public void UnPelotinTueNeRevientPas()
    {
        var now = 1_000_000L;
        var wildlife = new Wildlife(new Random(1), clock: () => now);
        var pelotin = wildlife.Add(Species.Pelotin, 8.5, 300, 8.5);
        wildlife.Interact(pelotin.Id, Items.Ble);
        var copy = new Livestock();
        copy.Merge(wildlife.Farm.All);
        now += 1000;
        Kill(wildlife, pelotin);
        Assert.Empty(wildlife.Farm.Alive);
        // Une copie restée en retard ne le ressuscite pas.
        wildlife.Farm.Merge(copy.All);
        Assert.Empty(wildlife.Farm.Alive);
        // Et le souvenir se transmet.
        copy.Merge(wildlife.Farm.All);
        Assert.Empty(copy.Alive);
    }

    [Fact]
    public void LaViandeSeCuitEtSeMange()
    {
        Assert.Contains(Recipes.List, r => r.Station == Station.Furnace && r.Result == Items.ViandeCuite);
        var vitals = new Vitals();
        vitals.Load(new VitalsState(20, 5));
        Assert.True(vitals.Eat(Items.ViandeCrue));
        Assert.True(vitals.Eat(Items.ViandeCuite));
        Assert.Equal(15, vitals.Food);
    }
}
