using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class ShipNetTests
{
    [Fact]
    public async Task UnInviteVoitLesNaviresAuMemeEndroitEtOuvreLeurCoffre()
    {
        var host = new World(1) { SailTime = 5000 };
        var ship = host.Generator.ShipsAround(0, 0, 14).First(s => s.Kind == ShipKind.Pirate);
        var box = ship.Strongbox;
        host.GetOrCreate(box.Chunk);

        // Près du coffre tel qu'il vogue, loin de l'endroit où son contenu est rangé.
        var (x, y, z) = host.ChestSpot(box);
        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0);
        server.LocalMove(x, y - 1, z, 0);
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
        // Sans attendre le premier message d'heure : sinon on tombe à l'eau en arrivant à bord.
        Assert.Equal(5000, guest.SailTime);
        client.LocalMove(x, y - 1, z, 0);
        Until(() => guest.SailTime == 5000);
        Assert.Equal(ship.PoseAt(host.SailTime), guest.Generator.ShipsAround(ship.X, ship.Z, 0).Single().PoseAt(guest.SailTime));

        guest.GetOrCreate(box.Chunk);
        // La première case garnie est la numéro 1 : le lunargent.
        client.Take(box, 1);
        Until(() => got.ContainsKey((int)Block.Lunargent) && host.ChestAt(box)![1] is null);
    }
}
