using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class EssentialNetTests
{
    [Fact]
    public async Task PanneauxRoseeEtCadresAPlusieurs()
    {
        var sign = new BlockPos(0, 300, 2);
        var frame = new BlockPos(1, 300, 2);
        var soil = new BlockPos(2, 299, 2);
        var crop = soil.Offset(0, 1, 0);
        var host = new World(3);
        host.Place(sign, Block.Panneau);
        host.SetSign(sign, "Ici dort Aube");
        host.Place(frame, Block.Cadre);
        host.SetBlock(soil, Block.Labour);
        host.Place(crop, Block.Pousse);
        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0);
        server.LocalMove(0.5, 300, 0.5, 0);
        using var client = await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", "Brume");
        var guest = new World(3);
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
        client.LocalMove(0.5, 300, 0.5, 0);
        // Le chunk arrive avec le texte déjà écrit.
        Until(() => guest.SignAt(sign) == "Ici dort Aube");

        client.WriteSign(sign, "Chez nous");
        Until(() => host.SignAt(sign) == "Chez nous" && guest.SignAt(sign) == "Chez nous");

        client.Tend(crop);
        Until(() => host.GetBlock(crop) == Block.BleMur && guest.GetBlock(crop) == Block.BleMur);

        client.Deposit(frame, Items.Boussole, 1);
        Until(() => guest.ChestAt(frame)![0]?.Item == Items.Boussole);
        Assert.Equal(Items.Boussole, host.ChestAt(frame)![0]!.Item);
    }
}
