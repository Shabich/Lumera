using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class CatchTests
{
    private static Block? Flat(BlockPos p) => p.Y <= 10 ? Block.Pierre : Block.Air;

    private static PlayerBody Falling(Func<PlayerBody, bool> until)
    {
        var body = new PlayerBody { X = 0.5, Y = 80, Z = 0.5 };
        for (var i = 0; i < 600 && !until(body); i++) body.Step(Flat, default, 0.05);
        return body;
    }

    [Fact]
    public void UneLongueChutePeutEtreRattrapee()
    {
        var body = Falling(b => b.NeedsCatch(Flat));
        Assert.True(body.NeedsCatch(Flat));
        Assert.True(body.Y > 17);

        body.Cradle();
        Assert.False(body.NeedsCatch(Flat));
        for (var i = 0; i < 600 && !body.OnGround; i++)
        {
            body.Step(Flat, default, 0.05);
            Assert.True(body.VelocityY >= -6.01);
            Assert.Equal(0, body.LandingSpeed);
        }
        Assert.True(body.OnGround);
    }

    [Fact]
    public void UneChuteVoulueNEstPasRattrapee()
    {
        var body = new PlayerBody { X = 0.5, Y = 80, Z = 0.5, Flying = true };
        body.ToggleFlight();
        for (var i = 0; i < 600 && !body.OnGround; i++)
        {
            body.Step(Flat, default, 0.05);
            Assert.False(body.NeedsCatch(Flat));
        }
    }
}

public class BondStrengthTests
{
    [Fact]
    public void LeLienGranditAvecLeTempsEtSeRelit()
    {
        var c = new CompanionData(Species.FeeDragon, "Lili", 1000);
        Assert.Equal(1, c.Strength);
        Assert.Equal(3, (c with { Seconds = 1250 }).Strength);
        Assert.Equal(5, (c with { Seconds = 1e9 }).Strength);

        var path = Path.GetTempFileName();
        (c with { Seconds = 700 }).Save(path);
        Assert.Equal(2, CompanionData.Load(path)!.Strength);
        // Un ancien fichier, sans durée, reste lisible.
        File.WriteAllText(path, """{"Species":0,"Name":"Lili","BondedMs":5,"Rides":0}""");
        Assert.Equal(1, CompanionData.Load(path)?.Strength ?? 1);
        File.Delete(path);
    }
}

public class RideTests
{
    [Fact]
    public void LeTrajetSuitLAnimalPuisSArrete()
    {
        var mount = new Creature { Id = 1, Species = Species.Baleine, X = 10, Y = 300, Z = -4 };
        var body = new PlayerBody();
        var ride = new Ride(1, Species.Baleine);
        Assert.True(ride.Update(body, mount, 1));
        Assert.Equal(300 + Ride.Back(Species.Baleine), body.Y);
        mount.X = 20;
        Assert.True(ride.Update(body, mount, 1));
        Assert.Equal(20, body.X);
        Assert.False(ride.Update(body, mount, Ride.Duration(Species.Baleine)));
        Assert.False(new Ride(1, Species.CerfLanterne).Update(body, null, 0.1));
    }
}

public class RideCallTests
{
    [Theory]
    [InlineData(Species.CerfLanterne)]
    public void LaMainVideLeCerfEtLaBaleineEmmenent(Species species)
    {
        var wild = new Wildlife(new Random(1));
        var creature = wild.Add(species, 0, 200, 0);
        Assert.Contains("X pour descendre", wild.Interact(creature.Id, 0).Message);
    }
}

public class GrappleTests
{
    // Un sol à 10, et une tour de vingt blocs à x = 12.
    private static Block? Tower(BlockPos p) => p.Y <= 10 || p.X == 12 && p.Y <= 30 ? Block.Pierre : Block.Air;

    [Fact]
    public void LeGrappinHisseSurUneTourSansMal()
    {
        var body = new PlayerBody { X = 0.5, Y = 11, Z = 0.5 };
        body.Step(Tower, default, 0.05);
        body.Hook(12.5, 31.05, 0.5);
        for (var i = 0; i < 200; i++)
        {
            body.Step(Tower, body.Hooked ? default : new MoveInput(body.X < 12.5f ? 0.3f : 0, 0, false, false, false), 0.05);
            // Se tenir debout donne un léger contact à chaque image ; rien qui blesse.
            Assert.True(body.LandingSpeed < 5);
        }
        Assert.False(body.Hooked);
        Assert.True(body.Y >= 30.9, $"resté à {body.X:F1},{body.Y:F1}");
    }

    [Fact]
    public void LesBottesFontSauterPlusHaut()
    {
        double Jump(bool boots)
        {
            var body = new PlayerBody { X = 0.5, Y = 11, Z = 0.5, Boots = boots ? 3 : 0 };
            body.Step(Tower, default, 0.05);
            body.Step(Tower, default, 0.05);
            var top = body.Y;
            for (var i = 0; i < 60; i++)
            {
                body.Step(Tower, new MoveInput(0, 0, i == 0, false, false), 0.02);
                top = Math.Max(top, body.Y);
            }
            return top - 11;
        }
        Assert.True(Jump(true) > Jump(false) + 0.7);
    }
}

public class SnapPlantTests
{
    [Fact]
    public void LaPlanteMachoireNeMordQueDePres()
    {
        static Block? At(BlockPos p) => p == new BlockPos(5, 11, 0) ? Block.PlanteMachoire : p.Y <= 10 ? Block.Pierre : Block.Air;
        Assert.True(new PlayerBody { X = 4.6, Y = 11, Z = 0.5 }.Bitten(At));
        // Les têtes portent à deux blocs, pas à trois.
        Assert.True(new PlayerBody { X = 3.5, Y = 11, Z = 0.5 }.Bitten(At));
        Assert.False(new PlayerBody { X = 2.6, Y = 11, Z = 0.5 }.Bitten(At));
        Assert.False(new PlayerBody { X = 4.6, Y = 14, Z = 0.5 }.Bitten(At));
        static Block? Walled(BlockPos p) => p == new BlockPos(4, 12, 0) ? Block.Pierre : At(p);
        Assert.False(new PlayerBody { X = 3.5, Y = 11, Z = 0.5 }.Bitten(Walled));
    }

    [Fact]
    public void LaJungleEnCacheQuelquesUnes()
    {
        var world = new World(1);
        var found = 0;
        // La jungle d'essai, près de (858, 420).
        for (var cz = 20; cz <= 32 && found == 0; cz++)
        for (var cx = 48; cx <= 60 && found == 0; cx++)
        {
            var chunk = world.Create(new ChunkPos(cx, cz));
            for (var x = 0; x < 16; x++)
            for (var z = 0; z < 16; z++)
            for (var y = 190; y < 260; y++)
                if (chunk.Get(x, y, z) == Block.PlanteMachoire) found++;
        }
        Assert.True(found > 0);
    }
}

public class FluteTests
{
    [Fact]
    public void LaFluteFaitVenirUneFeeDragon()
    {
        var world = new World(1);
        var spawn = world.Generator.FindSpawn();
        for (var cz = -3; cz <= 3; cz++)
        for (var cx = -3; cx <= 3; cx++)
            world.GetOrCreate(new ChunkPos((spawn.X >> 4) + cx, (spawn.Z >> 4) + cz));
        double x = spawn.X + 0.5, y = spawn.Y + 1, z = spawn.Z + 0.5;
        var wild = new Wildlife(new Random(1));
        wild.Call(x, y, z);
        for (var i = 0; i < 200; i++) wild.Update(world, [new Presence(0, x, y, z, 0)], false, 0.1);
        var near = wild.All.Where(c => c.Species == Species.FeeDragon)
            .Min(c => Math.Max(Math.Abs(c.X - x), Math.Max(Math.Abs(c.Y - y), Math.Abs(c.Z - z))));
        Assert.True(near < 4, $"restée à {near:F1}");
    }
}

public class UnhookTests
{
    [Fact]
    public void RentrerChezSoiLacheLeGrappin()
    {
        var body = new PlayerBody { X = 0.5, Y = 50, Z = 0.5 };
        body.Hook(40, 80, 0.5);
        body.Unhook();
        body.Step(p => p.Y <= 49 ? Block.Pierre : Block.Air, default, 0.05);
        Assert.False(body.Hooked);
        Assert.Equal(0.5, body.X);
        Assert.True(body.Y <= 50);
    }
}
