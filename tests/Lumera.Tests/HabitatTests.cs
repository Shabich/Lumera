using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class HabitatTests
{
    [Fact]
    public void ToutLeBestiaireAUnPaysSaufLesBoss()
    {
        var missing = Enum.GetValues<Species>().Where(s => s > Species.Crabe && !Wildlife.Homes.ContainsKey(s));
        Assert.Equal([Species.Leviathan, Species.GolemMontagne, Species.GuivreCavernes, Species.HarpieOrage, Species.LeviathanNuages, Species.HydreRoseaux,
            // (Le golem-montagne a sa propre ronde, loin des villages.)
            // Les cauchemars apparaissent la nuit, sans pays à eux.
            Species.Songecreux, Species.Chuchoteur, Species.Pantin, Species.MangeReves, Species.BrameNuit, Species.MainRampante,
            // Les Écumeurs viennent de leurs navires.
            Species.Ecumeur, Species.CapitaineEcumeur,
            // Les Martelins habitent les Forgefonds, leur cité sous la terre.
            Species.Martelin,
            // Les légendaires attendent dans leur antre.
            Species.FeeDragonAncestrale, Species.DrakeAncestral, Species.BasilicAncestral, Species.OrqueAncestrale], missing);
    }

    [Fact]
    public void UnCadeauDemandeLaBonneOffrandePuisSeFaitAttendre()
    {
        var now = 0L;
        var life = new Wildlife(new Random(1), clock: () => now);
        var yeti = life.Add(Species.YetiDoux, 0, 200, 0);
        Assert.Equal(0, life.Interact(yeti.Id, 0).Count);
        var gift = life.Interact(yeti.Id, Items.Baie);
        Assert.True(gift.Consumed && gift.Count == 2 && gift.Item == (int)Block.Lunargent);
        var again = life.Interact(yeti.Id, Items.Baie);
        Assert.True(again.Count == 0 && again.Refund);
        now += Wildlife.DownMs;
        Assert.Equal(2, life.Interact(yeti.Id, Items.Baie).Count);
        // La tortue marine donne à la main vide, et ne prend rien.
        var turtle = life.Add(Species.TortueMarine, 0, 180, 0);
        Assert.True(life.Interact(turtle.Id, 0) is { Count: 1, Consumed: false });
        Assert.All(Wildlife.Gifts.Values, g => Assert.NotNull(Items.Get(g.Item).Name));
    }

    [Fact]
    public void DesCreaturesDuBestiaireApparaissentEtRestentHorsDeLaRoche()
    {
        var world = new World(1);
        for (var cz = -5; cz <= 5; cz++)
        for (var cx = -5; cx <= 5; cx++)
            world.GetBlock(new BlockPos(cx * 16, 1, cz * 16));
        var life = new Wildlife(new Random(4));
        var me = new Presence(0, 0, world.Generator.HeightAt(0, 0) + 1, 0, 0);
        for (var i = 0; i < 2400; i++) life.Update(world, [me], false, 0.05);
        var beasts = life.All.Where(c => Wildlife.Homes.ContainsKey(c.Species)).ToList();
        Assert.True(beasts.Select(c => c.Species).Distinct().Count() >= 3, string.Join(", ", beasts.Select(c => c.Species)));
        // Les bêtes des fonds, qui peuplent aussi les grandes profondeurs des mondes d'avant, ont leur propre compte.
        Assert.True(beasts.Count(c => Wildlife.Homes[c.Species].Land != Land.Abyss) <= Wildlife.BeastsPerPlayer + 4);
        Assert.All(beasts.Where(c => c.Species != Species.VerSables), c => Assert.False(Blocks.IsSolid(world.GetBlock(
            new BlockPos((int)Math.Floor(c.X), (int)Math.Floor(c.Y + 0.5), (int)Math.Floor(c.Z)))), $"{c.Species} dans la roche"));
    }
}
