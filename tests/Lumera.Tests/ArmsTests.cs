using System.Numerics;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ArmsTests
{
    private static World Floor()
    {
        var world = new World(1);
        for (var x = -20; x <= 20; x++)
        for (var z = -20; z <= 20; z++)
        {
            world.SetBlock(new BlockPos(x, 150, z), Block.Pierre);
            for (var y = 151; y < 157; y++) world.SetBlock(new BlockPos(x, y, z), Block.Air);
        }
        return world;
    }

    private static Presence Me(double x = 0.5, double z = 0.5, int held = 0) => new(0, x, 151, z, held);

    private static void Run(Wildlife life, World world, double seconds, params Presence[] players)
    {
        for (var t = 0.0; t < seconds; t += 0.05) life.StepShots(world, players, 0.05);
    }

    [Fact]
    public void Every_weapon_is_an_item_with_icon_recipe_and_wear()
    {
        foreach (var arm in Arms.All)
        {
            var item = Items.Get(arm.Item);
            Assert.InRange(item.Id, 1100, 1149);
            Assert.True((int)item.Icon < Kit.FirstTile);
            Assert.Contains(Recipes.List, r => r.Result == arm.Item);
            Assert.Contains(Textures.Draw(item.Icon).Color.Rgba.Where((_, i) => i % 4 == 3), a => a > 0);
            if (arm.Ammo != 0)
            {
                Assert.True(Items.IsKnown(arm.Ammo));
                Assert.Contains(Recipes.List, r => r.Result == arm.Ammo);
            }
            if (item.Tool != ToolKind.None) Assert.True(Durability.MaxUses(arm.Item) > 0, item.Name);
        }
    }

    [Fact]
    public void Sword_enchantments_go_where_they_make_sense()
    {
        Assert.True(Enchants.Fits(Arms.Masse, Enchantment.ButinGenereux));
        Assert.True(Enchants.Fits(Arms.Faux, Enchantment.SeveDouce));
        Assert.True(Enchants.Fits(Arms.Arc, Enchantment.ButinGenereux));
        Assert.False(Enchants.Fits(Arms.Arc, Enchantment.SeveDouce));
        Assert.True(Enchants.Fits(Arms.Pavois, Enchantment.Endurance));
        Assert.False(Enchants.Fits(Arms.Pavois, Enchantment.ButinGenereux));
        Assert.False(Enchants.Fits(Arms.Fleche, Enchantment.Endurance));
    }

    [Fact]
    public void An_arrow_flies_falls_wounds_and_can_be_picked_up()
    {
        var world = Floor();
        var life = new Wildlife(new Random(1));
        var ox = life.Add(Species.CerfLanterne, 0.5, 151, -7.5);
        Assert.True(life.Fire(Me(), Arms.Arc, new Vector3(0, -0.02f, -1), 1));
        Run(life, world, 1, Me());
        Assert.Contains(life.TakeBlows(), b => b.Id == ox.Id && b.Dz < 0 && b.By == -1);

        // Sans rien viser : elle se plante au sol, puis se ramasse en passant dessus.
        var far = new Wildlife(new Random(1));
        Assert.True(far.Fire(Me(), Arms.Arc, new Vector3(1, 0, 0), 0.3));
        Run(far, world, 3, Me());
        var arrow = Assert.Single(far.Shots);
        Assert.True(arrow.Stuck);
        Assert.InRange(arrow.Y, 150.5, 151.3);
        Run(far, world, 0.2, Me(arrow.X, arrow.Z));
        Assert.Empty(far.Shots);
        Assert.Contains(far.TakeGains(), g => g.Result.Item == Arms.Fleche && g.Result.Count == 1);
    }

    [Fact]
    public void A_weak_or_repeated_shot_is_refused()
    {
        var life = new Wildlife(new Random(1));
        Assert.False(life.Fire(Me(), Arms.Arc, -Vector3.UnitZ, 0.05));
        Assert.False(life.Fire(Me(), Items.EpeeBois, -Vector3.UnitZ, 1));
        Assert.False(life.Fire(Me(), Arms.Arc, Vector3.Zero, 1));
        Assert.True(life.Fire(Me(), Arms.Arc, -Vector3.UnitZ, 1));
        Assert.False(life.Fire(Me(), Arms.Arc, -Vector3.UnitZ, 1));
    }

    [Theory]
    [InlineData(Arms.Harpon)]
    [InlineData(Arms.Volant)]
    public void Harpoon_and_disc_come_back_and_only_one_flies(int weapon)
    {
        var world = Floor();
        var life = new Wildlife(new Random(1));
        Assert.True(life.Fire(Me(), weapon, -Vector3.UnitZ, 1));
        Run(life, world, 0.4, Me());
        Assert.False(life.Fire(Me(), weapon, -Vector3.UnitZ, 1));
        Run(life, world, 5, Me());
        Assert.Empty(life.Shots);
    }

    [Fact]
    public void A_harpoon_thrown_into_the_void_comes_back_quickly()
    {
        var world = Floor();
        var life = new Wildlife(new Random(1));
        Assert.True(life.Fire(Me(), Arms.Harpon, new Vector3(0, 0.5f, -1), 1));
        Run(life, world, 3, Me());
        Assert.Empty(life.Shots);
    }

    [Fact]
    public void A_dart_puts_to_sleep_and_a_blow_wakes()
    {
        var world = Floor();
        var life = new Wildlife(new Random(1));
        var wolf = life.Add(Species.LoupGivre, 0.5, 151, -4.5);
        Assert.True(life.Fire(Me(), Arms.Sarbacane, new Vector3(0, -0.12f, -1), 1));
        Run(life, world, 0.5, Me());
        Assert.True(wolf.Asleep);
        life.Interact(wolf.Id, Wildlife.Strike(0), Me());
        Assert.False(wolf.Asleep);
    }

    [Fact]
    public void The_maul_hits_around_and_the_scythe_sweeps_monsters_only()
    {
        foreach (var weapon in new[] { Arms.Masse, Arms.Faux })
        {
            var life = new Wildlife(new Random(1));
            var near = life.Add(Species.Colosse, 0.5, 151, -3);
            var beside = life.Add(Species.Colosse, 1.8, 151, -3);
            var sheep = life.Add(Species.Pelotin, -0.8, 151, -3);
            life.Interact(near.Id, Wildlife.Strike(weapon), Me(held: weapon));
            var hit = life.TakeBlows().Select(b => b.Id).ToList();
            Assert.Contains(near.Id, hit);
            Assert.Contains(beside.Id, hit);
            Assert.DoesNotContain(sheep.Id, hit);
        }
    }

    [Fact]
    public void The_dagger_is_three_times_stronger_from_behind()
    {
        // Cap 0 : la créature regarde vers -Z ; venir de +Z, c'est venir dans son dos.
        int Blows(double fromZ)
        {
            var life = new Wildlife(new Random(1));
            var c = life.Add(Species.CerfLanterne, 0, 151, 0);
            var n = 0;
            while (life.All.Contains(c))
            {
                c.Yaw = 0;
                life.Interact(c.Id, Wildlife.Strike(Arms.Dague), Me(0, c.Z + fromZ, Arms.Dague));
                n++;
            }
            return n;
        }
        Assert.True(Blows(2) < Blows(-2));
    }

    [Fact]
    public void The_whip_pulls_and_the_maul_throws_far()
    {
        double Moved(int weapon)
        {
            var world = Floor();
            var life = new Wildlife(new Random(1));
            var c = life.Add(Species.Colosse, 0.5, 151, -5.5);
            life.Update(world, [Me()], false, 0.001);
            var before = c.Z;
            life.Interact(c.Id, Wildlife.Strike(weapon), Me(held: weapon));
            var blow = life.TakeBlows()[0];
            Assert.Equal(c.Id, blow.Id);
            for (var i = 0; i < 10; i++) life.Update(world, [Me()], false, 0.03);
            return c.Z - before;
        }
        Assert.True(Moved(Arms.Fouet) > 0.1, "le fouet tire vers le joueur");
        Assert.True(Moved(Arms.Masse) < -0.1, "la masse repousse");
    }

    [Fact]
    public void The_shield_only_stops_what_comes_from_the_front()
    {
        Assert.True(Arms.Faces(0, 0, 0, 0, -3));
        Assert.False(Arms.Faces(0, 0, 0, 0, 3));
        var scorpion = Wildlife.Monsters[Species.ScorpionAmbre];
        var blocked = Arms.Shielded(scorpion);
        Assert.Equal(scorpion.Damage * 0.25, blocked.Damage, 6);
        Assert.Equal(0, blocked.Venom);
    }
}
