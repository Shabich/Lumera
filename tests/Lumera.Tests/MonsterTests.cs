using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class MonsterTests
{
    private static World Floor(WorldOptions? options = null)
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

    [Fact]
    public void UnScorpionSApprocheEtAttaque()
    {
        var world = Floor();
        var wildlife = new Wildlife(new Random(1));
        var scorpion = wildlife.Add(Species.ScorpionAmbre, 6.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        for (var i = 0; i < 100; i++) wildlife.Update(world, [player], false, 0.1);
        Assert.Equal(Anim.Curieux, scorpion.Anim);
        Assert.InRange(scorpion.X, 0.0, 2.2);
    }

    [Fact]
    public void OnVaincUnMonstreMaisPasUnPacifique()
    {
        var wildlife = new Wildlife(new Random(1));
        var bat = wildlife.Add(Species.ChauveSouris, 0, 200, 0);
        var deer = wildlife.Add(Species.CerfCerisier, 0, 200, 0);
        Assert.Equal(0, wildlife.Interact(bat.Id, Wildlife.Strike(0)).Count);
        Assert.Equal(1, wildlife.Interact(bat.Id, Wildlife.Strike(0)).Count);
        for (var i = 0; i < 20; i++) wildlife.Interact(deer.Id, Wildlife.Strike(Items.HachePierre));
        Assert.Equal([deer], wildlife.All);
    }
}
