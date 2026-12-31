using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class TreasureNetTests
{
    [Fact]
    public async Task UnInvitePrendLeTresorDUneMine()
    {
        var host = new World(1);
        TerrainGenerator.DeepPlace? mine = null;
        for (var cz = -12; cz <= 12 && mine is null; cz++)
        for (var cx = -12; cx <= 12 && mine is null; cx++)
            if (host.Generator.DeepIn(cx, cz) is { Kind: DeepKind.Mine } p) mine = p;
        var m = mine!.Value;
        var chest = new BlockPos(m.X, m.Floor + 1, m.Z + 20);
        host.Create(chest.Chunk);
        Assert.Equal(Block.Coffre, host.GetBlock(chest));

        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0);
        double x = chest.X + 0.5, y = chest.Y, z = chest.Z - 1.5;
        server.LocalMove(x, y, z, 0);
        using var client = await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", "Brume");
        var guest = new World(1);
        var got = new Dictionary<int, int>();
        client.Received += (item, n, _, _) => got[item] = got.GetValueOrDefault(item) + n;
        void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "délai dépassé " + client.Ended);
                server.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
        }
        Until(() => client.Welcome is not null);
        client.Attach(guest);
        client.LocalMove(x, y, z, 0);
        // L'invité fabrique lui-même la mine, comme en jeu.
        guest.Create(chest.Chunk);

        // La première case garnie du coffre est la numéro 1 : la pioche.
        client.Take(chest, 1);
        Until(() => got.ContainsKey(Items.PiochePierre) && guest.ChestAt(chest)![1] is null);
        Assert.Null(host.ChestAt(chest)![1]);
        Assert.Equal((int)Block.Lunargent, guest.ChestAt(chest)![3]!.Item);
    }
}
