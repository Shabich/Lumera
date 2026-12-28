using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class CreatureTests
{
    /// <summary>Un grand pré plat à la hauteur 300.</summary>
    private static World Meadow()
    {
        var world = new World(1);
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++)
        {
            var chunk = world.GetOrCreate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++) chunk.Set(x, 299, z, Block.Herbe);
        }
        return world;
    }

    private static void Run(Wildlife life, World world, Func<int, Presence> player, int frames, bool night = false)
    {
        for (var i = 0; i < frames; i++) life.Update(world, [player(i)], night, 1.0 / 30);
    }

    [Fact]
    public void LeCerfFuitQuiCourtVersLui()
    {
        var world = Meadow();
        var life = new Wildlife(new Random(1));
        var deer = life.Add(Species.CerfLanterne, 8.5, 300, 8.5);
        // Le joueur arrive du sud à 7,5 blocs par seconde.
        Run(life, world, i => new Presence(0, 8.5, 300, 24 - i * 0.25, 0), 40);
        Assert.Equal(Anim.Fuite, deer.Anim);
        Assert.True(deer.Z < 8.5);
    }

    [Fact]
    public void LePelotinSuitLeBle()
    {
        var world = Meadow();
        var life = new Wildlife(new Random(2));
        var pelotin = life.Add(Species.Pelotin, 8.5, 300, 8.5);
        Run(life, world, _ => new Presence(0, 16.5, 300, 8.5, Items.Ble), 300);
        Assert.InRange(16.5 - pelotin.X, 1, 2.5);
        Assert.Equal(Anim.Curieux, pelotin.Anim);
    }

    [Fact]
    public void LesAnimauxEvitentLEauEtNeTombentPasDeHaut()
    {
        var world = Meadow();
        // Un îlot de 3×3 entouré de vide et d'eau.
        for (var z = 4; z <= 14; z++)
        for (var x = 4; x <= 14; x++)
            if (x is < 8 or > 10 || z is < 8 or > 10) world.SetBlock(new(x, 299, z), x < 9 ? Block.Eau : Block.Air);
        var life = new Wildlife(new Random(3));
        var c = life.Add(Species.Pelotin, 9.5, 300, 9.5);
        Run(life, world, _ => new Presence(0, 30, 300, 30, 0), 1800);
        Assert.InRange(c.X, 8, 11);
        Assert.InRange(c.Z, 8, 11);
        Assert.Equal(300, c.Y);
    }

    [Fact]
    public void TousLesMembresOntUnPivot()
    {
        foreach (var model in Creatures.Models)
        foreach (var part in model.Parts)
            Assert.True(model.Pivots.ContainsKey(part.Limb), $"{model.Name} {part.Limb}");
    }
}
