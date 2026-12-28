using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

public sealed class JungleTests(ITestOutputHelper output)
{
    [Fact]
    public void LaJungleExisteAvecSesArbresColossaux()
    {
        var generator = new TerrainGenerator(1);
        var spawn = generator.FindSpawn();
        var tree = Enumerable.Range(0, 40).SelectMany(r =>
                from cz in Enumerable.Range(-r, 2 * r + 1)
                from cx in Enumerable.Range(-r, 2 * r + 1)
                select generator.GiantTreeIn(cx, cz))
            .FirstOrDefault(t => t is not null);
        Assert.NotNull(tree);
        var t = tree.Value;
        output.WriteLine($"arbre en {t.X} {t.Ground} {t.Z}, hauteur {t.Height} ; départ {spawn.X} {spawn.Z}");

        Block At(int x, int y, int z) => generator.Generate(new BlockPos(x, y, z).Chunk).Get(x & 15, y, z & 15);
        Assert.Equal(Block.TroncVoute, At(t.X, t.Ground + 5, t.Z));
        Assert.Equal(Block.FeuillageVoute, At(t.X - 6, t.Ground + t.Height, t.Z));
        // La liane continue mène du sol jusqu'au-dessus de la couronne.
        for (var y = t.Ground + 1; y <= t.Ground + t.Height + 1; y++) Assert.Equal(Block.Liane, At(t.X + 2, y, t.Z));
    }

    [Fact]
    public void OnEscaladeUneLiane()
    {
        Func<BlockPos, Block?> blocks = p => p.Y < 10 ? Block.Pierre : p is { X: 0, Z: 0, Y: < 30 } ? Block.Liane : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
        for (var i = 0; i < 240; i++) body.Step(blocks, new MoveInput(0, 0, true, false, false), 1.0 / 60);
        Assert.True(body.Y > 20, $"{body.Y}");
    }

    [Fact]
    public void LaCapeFaitPlaner()
    {
        Func<BlockPos, Block?> blocks = p => p.Y < 10 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 60, Z = 0.5, Cape = true };
        for (var i = 0; i < 1200 && !body.OnGround; i++)
        {
            body.Step(blocks, new MoveInput(0, 0, true, false, false), 1.0 / 60);
            Assert.True(body.VelocityY >= -3.6 || body.OnGround);
        }
        Assert.True(body.OnGround);
        Assert.True(body.LandingSpeed < 15);
    }

    [Fact]
    public void LeBalancinEchangeUneBaieContreDuNectar()
    {
        var now = 1_000_000L;
        var wild = new Wildlife(new Random(1), clock: () => now);
        var c = wild.Add(Species.Balancin, 0, 0, 0);
        Assert.False(wild.Interact(c.Id, Items.Ble).Consumed);
        var gift = wild.Interact(c.Id, Items.Baie);
        Assert.Equal((true, Items.Nectar, 1), (gift.Consumed, gift.Item, gift.Count));
        Assert.False(wild.Interact(c.Id, Items.Baie).Consumed);
    }
}
