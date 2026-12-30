using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class HitTests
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

    private static Presence West(int id = 0) => new(id, 6.5, 300, 8.5, 0);

    /// <summary>Une bête à 8,5 ; 300 ; 8,5, après un premier pas du monde (sans joueur proche qui la ferait agir).</summary>
    private static (Wildlife Life, Creature Beast) With(World world, Species species)
    {
        var life = new Wildlife(new Random(1));
        var c = life.Add(species, 8.5, 300, 8.5);
        life.Update(world, [], false, 0);
        return (life, c);
    }

    private static void Settle(Wildlife life, World world)
    {
        for (var i = 0; i < 8; i++) life.Update(world, [West()], false, 1.0 / 30);
    }

    [Fact]
    public void UnCoupLaRepousseDuBonCoteEtEstNote()
    {
        var world = Meadow();
        var (life, hare) = With(world, Species.Pelotin);
        life.Interact(hare.Id, Wildlife.Strike(0), West(3));
        var blow = Assert.Single(life.TakeBlows());
        Assert.False(blow.Died);
        Assert.Equal(3, blow.By);
        Assert.True(blow.Dx > 0.99f);
        Settle(life, world);
        Assert.InRange(hare.X - 8.5, 0.5, 1.2);
    }

    [Fact]
    public void LeReculNeTraversePasUnMur()
    {
        var world = Meadow();
        for (var z = 6; z <= 11; z++)
        for (var y = 300; y <= 303; y++) world.SetBlock(new(9, y, z), Block.Pierre);
        var (life, hare) = With(world, Species.Pelotin);
        life.Interact(hare.Id, Wildlife.Strike(0), West());
        Settle(life, world);
        Assert.True(hare.X < 9);
    }

    [Fact]
    public void LeReculNeFaitPasTomberDUneIle()
    {
        var world = Meadow();
        for (var z = 0; z < 16; z++)
        for (var x = 9; x < 16; x++) world.SetBlock(new(x, 299, z), Block.Air);
        var (life, hare) = With(world, Species.Pelotin);
        life.Interact(hare.Id, Wildlife.Strike(0), West());
        Settle(life, world);
        Assert.Equal(300, hare.Y);
        Assert.True(hare.X < 9);
    }

    [Fact]
    public void MorteElleNePeutPlusEtreFrappeeEtNeLaisseSonButinQuUneFois()
    {
        var world = Meadow();
        var (life, bat) = With(world, Species.ChauveSouris);
        for (var i = 1; i < Wildlife.Health(Species.ChauveSouris); i++) life.Interact(bat.Id, Wildlife.Strike(0), West());
        var killed = life.Interact(bat.Id, Wildlife.Strike(0), West());
        Assert.NotNull(killed.Loot);
        Assert.True(life.TakeBlows()[^1].Died);
        Assert.DoesNotContain(bat, life.All);
        Assert.Null(life.Interact(bat.Id, Wildlife.Strike(0), West()).Loot);
        Assert.Empty(life.TakeBlows());
    }

    [Fact]
    public void ChaqueEspeceASonRecuSonCriEtSaChute()
    {
        foreach (var species in Enum.GetValues<Species>())
        {
            Assert.InRange(Hits.Reel(species), 0.05, 0.9);
            var family = Hits.Family(species);
            foreach (var death in (bool[])[false, true])
                Assert.Contains(Sounds.Cry(family, death), s => s != 0);
            var (half, _, top) = Wildlife.Hitbox(species);
            foreach (var fall in Enum.GetValues<Fall>())
            {
                var last = Hits.Pose(fall, Hits.DeathSeconds, 1, half, top);
                Assert.Equal(1, last.Fade, 3);
                // Elle reste bien visible avant de s'effacer.
                if (fall != Fall.Wisp) Assert.Equal(0, Hits.Pose(fall, 1.4, 1, half, top).Fade);
            }
        }
    }
}
