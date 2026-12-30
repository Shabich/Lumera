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
        Assert.Equal(4, Gear.GlideTime(old.Cape));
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
            Assert.True(Gear.GlideTime(rank) > Gear.GlideTime(rank - 1));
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
    [InlineData(1, 4)]
    [InlineData(2, 8)]
    [InlineData(3, 15)]
    [InlineData(4, 30)]
    public void LaCapePlaneUnMomentPuisOnTombe(int rank, double seconds)
    {
        var body = new PlayerBody { X = 0.5, Y = 200, Z = 0.5, Cape = rank };
        var hold = new MoveInput(0, 0, true, false, false);
        void Fly(double time) { for (var t = 0.0; t < time; t += 0.05) body.Step(_ => Block.Air, hold, 0.05); }

        Fly(seconds - 0.5);
        Assert.True(body.Gliding);
        Assert.Equal(-Gear.GlideSpeed, body.VelocityY, 6);
        Assert.InRange(body.GlideLeft, 0.001, 0.2);
        Fly(2);
        Assert.False(body.Gliding);
        Assert.Equal(0, body.GlideLeft);
        Assert.True(body.VelocityY < -15);
    }

    [Fact]
    public void LeSolRendToutLeVolPlane()
    {
        var floor = 0;
        Block? World(BlockPos p) => p.Y < floor ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 40, Z = 0.5, Cape = 1 };
        for (var i = 0; i < 40; i++) body.Step(World, new MoveInput(0, 0, true, false, false), 0.05);
        Assert.True(body.GlideLeft < 1);
        floor = (int)Math.Floor(body.Y);
        for (var i = 0; i < 100; i++) body.Step(World, default, 0.05);
        Assert.True(body.OnGround);
        Assert.Equal(1, body.GlideLeft);
    }

    private static Block? Meadow(BlockPos p) => p.Y < 10 ? Block.Pierre : Block.Air;
    private static readonly MoveInput Run = new(1, 0, false, true, false);
    private static readonly MoveInput Walk = new(1, 0, false, false, false);

    private static void Go(PlayerBody body, MoveInput input, double time)
    {
        for (var i = 0; i < (int)Math.Round(time / 0.05); i++) body.Step(Meadow, input, 0.05);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(1, 14)]
    [InlineData(2, 22)]
    [InlineData(3, 32)]
    [InlineData(4, 45)]
    public void LesBottesFontCourirPlusLongtemps(int rank, double seconds)
    {
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5, Boots = rank };
        Go(body, Run, seconds - 0.5);
        Assert.True(body.Running);
        Assert.InRange(body.Stamina, 0.001, 0.1);
        Go(body, Run, 1);
        Assert.False(body.Running);
    }

    [Fact]
    public void EssouffleOnMarchePuisOnRecourtQuandIlEnEstAssezRevenu()
    {
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
        Go(body, Run, 8.1);
        var x = body.X;
        Go(body, Run, 1);
        Assert.Equal(4.3, body.X - x, 1);
        Assert.False(body.Running);
        Go(body, Run, 1);
        Assert.True(body.Running);
        Assert.True(body.Stamina > 0.2);
    }

    [Fact]
    public void LEnduranceRevientPlusViteALArret()
    {
        PlayerBody Tired()
        {
            var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
            Go(body, Run, 8.1);
            return body;
        }
        var (still, walking) = (Tired(), Tired());
        Go(still, default, 1.5);
        Go(walking, Walk, 1.5);
        Assert.True(still.Stamina > walking.Stamina);
        Go(still, default, Gear.RestStill);
        Assert.Equal(1, still.Stamina);
    }

    [Fact]
    public void NiEnSelleNiEnVolNiDansLEauNiEnCreatifOnNeSeFatigue()
    {
        PlayerBody[] bodies =
        [
            new() { Mount = Species.Drake }, new() { Flying = true }, new() { Tireless = true },
        ];
        foreach (var body in bodies)
        {
            (body.X, body.Y, body.Z) = (0.5, 10, 0.5);
            Go(body, Run, 20);
            Assert.Equal(1, body.Stamina);
        }
        var swimmer = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
        for (var i = 0; i < 400; i++) swimmer.Step(p => p.Y < 10 ? Block.Pierre : Block.Eau, Run, 0.05);
        Assert.Equal(1, swimmer.Stamina);
    }
}
