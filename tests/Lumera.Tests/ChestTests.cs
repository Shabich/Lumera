using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class ChestTests
{
    private static readonly BlockPos Chest = new(1, 300, 1);

    [Fact]
    public void LeContenuDUnCoffreSurvitALaSauvegarde()
    {
        var world = new World(1);
        world.Place(Chest, Block.Coffre);
        Assert.Equal(0, world.Deposit(Chest, (int)Block.Pierre, 100));
        var copy = ChunkCodec.Decode(ChunkCodec.Encode(world.GetOrCreate(Chest.Chunk)));
        var slots = copy.Chests[(1, 300, 1)];
        Assert.Equal(64, slots[0]!.Count);
        Assert.Equal(36, slots[1]!.Count);
    }

    [Fact]
    public void UnCoffrePleinNeSeCassePas()
    {
        var world = new World(1);
        world.Place(Chest, Block.Coffre);
        world.Deposit(Chest, (int)Block.Pierre, 1);
        Assert.False(world.Break(Chest));
        world.Withdraw(Chest, 0);
        Assert.True(world.Break(Chest));
    }

    [Fact]
    public async Task DeuxJoueursNePeuventPasPrendreLaMemePile()
    {
        var host = new World(3);
        host.Place(Chest, Block.Coffre);
        host.Deposit(Chest, (int)Block.Planches, 10);
        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0);
        server.LocalMove(0.5, 300, 0.5, 0);
        using var client = await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", "Brume");
        var guest = new World(3);
        var got = 0;
        client.Received += (_, n, _, _) => got += n;
        void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé " + client.Ended);
                server.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
        }
        Until(() => client.Welcome is not null);
        client.Attach(guest);
        client.LocalMove(0.5, 300, 0.5, 0);
        Until(() => guest.GetBlock(Chest) == Block.Coffre);

        client.Take(Chest, 0);
        client.Take(Chest, 0);
        client.Deposit(Chest, (int)Block.Terre, 5);
        Until(() => guest.ChestAt(Chest)!.Any(s => s?.Item == (int)Block.Terre));
        Assert.Equal(10, got);
        Assert.Equal(1, host.ChestAt(Chest)!.Count(s => s is not null));
    }

    [Fact]
    public void LeJoueurMonteUnEscalierSansSauter()
    {
        // Sol à la hauteur 10, puis une dalle, puis un bloc plein plus loin.
        Func<BlockPos, Block?> ground = p =>
            p.Y < 10 ? Block.Pierre : p.Y == 10 && p.X == 2 ? Block.Dalle : p.Y == 10 && p.X >= 3 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 10.01, Z = 0.5 };
        for (var i = 0; i < 120; i++) body.Step(ground, new MoveInput(1, 0, false, false, false), 1.0 / 60);
        Assert.True(body.X > 3, $"x={body.X} y={body.Y}");
        Assert.InRange(body.Y, 11, 11.01);
    }
}
