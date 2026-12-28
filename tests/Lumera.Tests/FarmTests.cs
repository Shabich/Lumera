using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class FarmTests
{
    private static readonly BlockPos Soil = new(3, 300, 3);
    private static readonly BlockPos Above = new(3, 301, 3);

    [Fact]
    public void LabourerSemerArroserRecolter()
    {
        long now = 1000;
        var world = new World(1, utcNowMs: () => now);
        world.Place(Soil, Block.Terre);
        Assert.False(world.Place(Above, Block.Pousse)); // il faut labourer d'abord
        Assert.True(world.Place(Soil, Block.Labour));
        Assert.True(world.Place(Soil, Block.LabourHumide));
        Assert.True(world.Place(Above, Block.Pousse));

        var farming = new Farming(new Random(1));
        farming.Watch(Above);
        var date = world.GetOrCreate(Soil.Chunk).ModifiedUtcMs;
        now = 999_999;
        for (var i = 0; i < 500 && world.GetBlock(Above) != Block.BleMur; i++) farming.Tick(world);
        Assert.Equal(Block.BleMur, world.GetBlock(Above));
        // Pousser n'est pas une modification.
        Assert.Equal(date, world.GetOrCreate(Soil.Chunk).ModifiedUtcMs);
        Assert.Contains((Items.Ble, 1), Items.Drops(Block.BleMur, 0));
    }

    [Fact]
    public void LesReglesRefusentLesChangementsAbsurdes()
    {
        Assert.False(Rules.Allowed(Block.Pierre, Block.Lunargent, Block.Pierre));
        Assert.False(Rules.Allowed(Block.Air, Block.CoeurDuMonde, Block.Pierre));
        Assert.False(Rules.Allowed(Block.Air, Block.BleMur, Block.Labour));
        Assert.False(Rules.Allowed(Block.CoeurDuMonde, Block.Air, Block.Air));
        Assert.True(Rules.Allowed(Block.PorteFermee, Block.PorteOuverte, Block.Terre));
    }

    [Fact]
    public void LaFaimDescendEtLaGaletteNourrit()
    {
        var vitals = new Vitals();
        Assert.False(vitals.Eat(Items.Galette)); // pas faim
        vitals.Update(900, running: false, headUnderwater: false);
        var before = vitals.Food;
        Assert.True(vitals.Eat(Items.Galette));
        Assert.True(vitals.Food > before);
    }

    [Fact]
    public void LaFaimSeuleNeTuePasMaisLaChuteEtLaNoyadeSi()
    {
        var hungry = new Vitals();
        for (var i = 0; i < 4000; i++) hungry.Update(1, true, false);
        Assert.False(hungry.Dead);
        var falling = new Vitals();
        falling.Land(50);
        Assert.True(falling.Dead);
        var diving = new Vitals();
        for (var i = 0; i < 60; i++) diving.Update(1, false, true);
        Assert.True(diving.Dead);
    }
}
