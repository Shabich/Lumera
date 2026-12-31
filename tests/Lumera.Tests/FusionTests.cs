using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class FusionTests : IDisposable
{
    private const long Seed = 11;
    private const string Code = "ABCD2345";
    private static readonly string Id = Guid.NewGuid().ToString("N");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "lumera-fusion-" + Guid.NewGuid().ToString("N"));
    private long _now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 1_000_000;
    private readonly List<IDisposable> _open = [];

    public void Dispose()
    {
        foreach (var o in _open) o.Dispose();
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private World Copy(string name) =>
        new(Seed, WorldStorage.OpenOrCreate(Path.Combine(_root, "worlds", name), Seed, Id), () => _now);

    /// <summary>Modification faite « seul », puis sauvegardée, à une date donnée.</summary>
    private void Solo(World world, BlockPos p, Block block, long later)
    {
        _now += later;
        Assert.True(world.Place(p, block));
        world.Save();
    }

    private (HostSession, ClientSession) Meet(World host, World guest)
    {
        var server = new HostSession(host, "Aube", Code, IPAddress.Loopback, 0);
        server.LocalMove(0.5, 300, 0.5, 0);
        _open.Add(server);
        var client = ClientSession.ConnectAsync("127.0.0.1", server.Port, Code, "Brume").Result;
        _open.Add(client);
        Until(server, client, () => client.Welcome is not null);
        client.Attach(guest);
        return (server, client);
    }

    private static void Until(HostSession host, ClientSession client, Func<bool> done)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé : " + client.Ended);
            host.Poll(0.3);
            client.Poll(0.3);
            Thread.Sleep(2);
        }
    }

    [Fact]
    public void DeuxChunksDifferentsSontGardesDesDeuxCotes()
    {
        var host = Copy("hote");
        var guest = Copy("invite");
        var mine = new BlockPos(2, 300, 2);
        var theirs = new BlockPos(900, 300, -700); // loin : la fusion ne s'arrête pas au voisinage
        Solo(host, mine, Block.Planches, 10);
        Solo(guest, theirs, Block.Lanterne, 10);

        var (server, client) = Meet(host, guest);
        Until(server, client, () => guest.GetBlock(mine) == Block.Planches && host.GetBlock(theirs) == Block.Lanterne);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SurLeMemeChunkLePlusRecentGagne(bool guestIsNewer)
    {
        var host = Copy("hote");
        var guest = Copy("invite");
        var a = new BlockPos(2, 300, 2);
        var b = new BlockPos(3, 300, 2);
        if (guestIsNewer)
        {
            Solo(host, a, Block.Pierre, 10);
            Solo(guest, b, Block.Sable, 10);
        }
        else
        {
            Solo(guest, b, Block.Sable, 10);
            Solo(host, a, Block.Pierre, 10);
        }
        var winnerHas = guestIsNewer ? b : a;
        var loserHad = guestIsNewer ? a : b;

        var (server, client) = Meet(host, guest);
        Until(server, client, () =>
            host.GetBlock(winnerHas) != Block.Air && guest.GetBlock(winnerHas) != Block.Air &&
            host.GetBlock(loserHad) == Block.Air && guest.GetBlock(loserHad) == Block.Air);

        // La version remplacée reste dans la copie de secours.
        var name = guestIsNewer ? "hote" : "invite";
        Assert.NotEmpty(Directory.GetDirectories(Path.Combine(_root, "backups", name)));
    }

    [Fact]
    public void UneDateDansLeFuturNeGagnePas()
    {
        var host = Copy("hote");
        var guest = Copy("invite");
        var a = new BlockPos(2, 300, 2);
        var b = new BlockPos(3, 300, 2);
        Solo(host, a, Block.Pierre, 10);
        Solo(guest, b, Block.Sable, 100_000_000);

        var (server, client) = Meet(host, guest);
        Until(server, client, () => guest.GetBlock(a) == Block.Pierre);
        Assert.Equal(Block.Air, host.GetBlock(b));
    }

    [Fact]
    public void LaFusionEstGardeeSurLeDisqueDeLInvite()
    {
        var host = Copy("hote");
        var guest = Copy("invite");
        var p = new BlockPos(2, 300, 2);
        Solo(host, p, Block.Planches, 10);
        var (server, client) = Meet(host, guest);
        Until(server, client, () => guest.GetBlock(p) == Block.Planches);
        guest.Save();
        Assert.Equal(Block.Planches, Copy("invite").GetBlock(p));
    }

    [Fact]
    public void UneAutreGraineEstRefusee()
    {
        var (_, client) = Meet(Copy("hote"), new World(Seed + 1));
        Assert.Contains("graine", client.Ended);
    }

    [Fact]
    public void UnAncienMondeRecoitUnIdentifiantSansPerdreSesBlocs()
    {
        var dir = Path.Combine(_root, "worlds", "ancien");
        Directory.CreateDirectory(Path.Combine(dir, "chunks"));
        File.WriteAllText(Path.Combine(dir, "world.json"), """{"Format":1,"Seed":11,"GameVersion":"0.1.0"}""");
        var storage = WorldStorage.OpenOrCreate(dir, 999);
        Assert.Equal(11, storage.Meta.Seed);
        Assert.NotEmpty(storage.Meta.Id);
        Assert.Equal(storage.Meta.Id, WorldStorage.OpenOrCreate(dir, 999).Meta.Id);
    }

    [Fact]
    public void UnJoueurEmmureParLaFusionEstReplaceAuDessus()
    {
        var body = new PlayerBody { X = 0.5, Y = 10, Z = 0.5 };
        body.MoveToSafety(p => p.Y < 14 ? Block.Pierre : Block.Air, wasOnGround: true);
        Assert.Equal(14, body.Y);
    }
}
