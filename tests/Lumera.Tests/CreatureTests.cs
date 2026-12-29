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
    public void NourrirApprivoiseEtDeuxBienNourrisOntUnPetit()
    {
        var world = Meadow();
        long now = 1_000_000_000;
        var path = Path.Combine(Path.GetTempPath(), "lumera-farm-" + Guid.NewGuid().ToString("N"));
        var life = new Wildlife(new Random(4), new Livestock(path), () => now);
        var a = life.Add(Species.Pelotin, 8.5, 300, 8.5);
        var b = life.Add(Species.Pelotin, 10.5, 300, 8.5);
        Assert.False(life.Interact(a.Id, 0).Consumed);
        Assert.True(life.Interact(a.Id, Items.Ble).Consumed);
        Assert.Single(life.Farm.All);
        now += Wildlife.BreedMs + 1;
        life.Interact(a.Id, Items.Ble);
        life.Interact(b.Id, Items.Ble);
        Assert.Equal(2, life.Farm.All.Count);
        life.Interact(b.Id, Items.Ble);
        Assert.Equal(3, life.Farm.All.Count);

        // Le duvet repousse : une récolte, puis il faut attendre.
        now += Wildlife.DownMs;
        Assert.True(life.Interact(a.Id, 0).Count > 0);
        Assert.Equal(0, life.Interact(a.Id, 0).Count);

        // Rechargé depuis le fichier : les mêmes animaux, sans doublon après une fusion.
        var loaded = new Livestock(path);
        Assert.Equal(3, loaded.All.Count);
        loaded.Merge(life.Farm.All);
        Assert.Equal(3, loaded.All.Count);
        File.Delete(path);

        // Une nouvelle partie les fait réapparaître, sans les multiplier.
        var again = new Wildlife(new Random(5), loaded, () => now);
        Run(again, world, _ => new Presence(0, 8.5, 300, 12, 0), 10);
        Assert.Equal(3, again.All.Count(c => c.FarmId is not null));
    }

    [Fact]
    public void UnAnimalApprivoiseResteChezLui()
    {
        var world = Meadow();
        var life = new Wildlife(new Random(6));
        var c = life.Add(Species.Pelotin, 8.5, 300, 8.5);
        life.Interact(c.Id, Items.Ble);
        Run(life, world, _ => new Presence(0, 30, 300, 30, 0), 3000);
        Assert.True(Math.Abs(c.X - 8.5) < 8 && Math.Abs(c.Z - 8.5) < 8, $"{c.X} {c.Z}");
    }

    [Fact]
    public void TousLesMembresOntUnPivot()
    {
        foreach (var model in Creatures.Models)
        foreach (var limb in model.Triangles.Select(t => t.Limb).Distinct())
            Assert.True(model.Pivots.ContainsKey(limb), $"{model.Name} {limb}");
    }
}

public sealed class SeaLifeTests
{
    [Fact]
    public void LeRequinChasseEtLeCrabeResteAuFond()
    {
        var world = new World(1);
        for (var dz = -3; dz <= 3; dz++)
        for (var dx = -3; dx <= 3; dx++)
            world.GetBlock(new BlockPos(-185 + dx * 16, 1, -49 + dz * 16));
        var floor = world.Generator.HeightAt(-185, -49);
        var life = new Wildlife(new Random(2), clock: () => 5000);
        var diver = new Presence(1, -185, WorldConst.SeaLevel + 20, -49, 0);
        var seen = 0;
        var eaten = false;
        for (var i = 0; i < 3000; i++)
        {
            var fish = life.All.Count(c => c.Species == Species.Aiguillette);
            life.Update(world, [diver], false, 0.05);
            if (life.All.Count(c => c.Species == Species.Aiguillette) < fish) eaten = true;
            seen = Math.Max(seen, life.All.Count(c => c.Species == Species.Requin));
        }
        Assert.True(floor < WorldConst.SeaLevel - 6);
        Assert.Equal(1, seen);
        Assert.True(eaten, "le requin n'a rien attrapé");
        foreach (var crab in life.All.Where(c => c.Species == Species.Crabe))
            Assert.True(Blocks.IsOpaque(world.Peek(new BlockPos((int)Math.Floor(crab.X), (int)Math.Floor(crab.Y) - 1, (int)Math.Floor(crab.Z))) ?? Block.Air));
    }
}

public sealed class BestiaryTests
{
    public static TheoryData<Species> Beasts => new(Species.Mousseron, Species.RenardBraise, Species.HibouEcorce, Species.LievrePissenlit,
        Species.OursRuche, Species.CerfCerisier, Species.EcureuilPlaneur, Species.PapillonVitrail,
        Species.PanthereLiane, Species.ParesseuxJardin, Species.GrenouilleCloche, Species.ToucanLanterne, Species.SerpentPlumes, Species.GorilleMousse);

    [Theory]
    [MemberData(nameof(Beasts))]
    public void UneBeteDuBestiaireEstDessineeEtAnimee(Species species)
    {
        var model = Creatures.Get(species);
        Assert.Equal(species, model.Species);
        Assert.NotEqual("À faire.", model.Role);
        Assert.InRange(model.Triangles.Count, 500, 40_000);
        // Quelque chose bouge en marchant.
        Assert.Contains(model.Pivots.Keys, limb => Creatures.Pose(species, limb, Anim.Marche, 0.3) != default);
        // Au repos, rien ne s'enfonce dans le sol.
        Assert.All(model.Triangles, t => Assert.True(MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y)) > -0.03f, model.Name));
    }
}
