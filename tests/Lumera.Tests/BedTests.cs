using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class BedTests : IDisposable
{
    private const long Seed = 7;
    private const double Night = 0.8, Day = 0.35;

    private readonly List<ClientSession> _clients = [];
    private HostSession? _host;
    private World _hostWorld = new(Seed);

    public void Dispose()
    {
        foreach (var c in _clients) c.Dispose();
        _host?.Dispose();
    }

    private HostSession Host(WorldOptions? options = null)
    {
        if (options is not null)
            _hostWorld = new World(Seed, WorldStorage.OpenOrCreate(
                Path.Combine(Path.GetTempPath(), "lumera-beds-" + Guid.NewGuid().ToString("N")), Seed, options: options));
        _host = new HostSession(_hostWorld, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        _host.LocalMove(0.5, 300, 0.5, 0);
        _host.Drops = new DroppedItems(new Random(1));
        return _host;
    }

    private void Until(Func<bool> done, double time = Night)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(12), "délai dépassé");
            _host!.Poll(time);
            foreach (var c in _clients) c.Poll(time);
            Thread.Sleep(2);
        }
    }

    private async Task<(ClientSession, World)> Join()
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host!.Port, "ABCD2345", "Invité" + _clients.Count);
        _clients.Add(client);
        Until(() => client.Welcome is not null);
        var w = client.Welcome!;
        var world = w.Options is { } options
            ? new World(Seed, WorldStorage.OpenOrCreate(
                Path.Combine(Path.GetTempPath(), "lumera-beds-" + Guid.NewGuid().ToString("N")), Seed, options: options))
            : new World(Seed);
        client.Attach(world);
        Assert.Null(client.Ended);
        Until(() => client.Others.ContainsKey(0));
        client.LocalMove(0.5, 300, 0.5, 0);
        Until(() => _host!.Others.Values.All(o => o.Y == 300));
        return (client, world);
    }

    /// <summary>Un lit entier chez l'hôte, la tête au nord.</summary>
    private BlockPos Bed(int x)
    {
        var foot = new BlockPos(x, 300, 0);
        Assert.True(_hostWorld.Place(foot, Beds.Foot(0)));
        Assert.True(_hostWorld.Place(foot.Offset(0, 0, -1), Beds.Head(0)));
        return foot;
    }

    [Fact]
    public void UnLitTientSurDeuxBlocsDansLesQuatreSens()
    {
        var world = new World(Seed);
        for (var facing = 0; facing < 4; facing++)
        {
            var foot = new BlockPos(facing * 4, 300, 0);
            var (x, z) = Beds.Toward(Beds.Foot(facing));
            var head = foot.Offset(x, 0, z);
            // La tête seule est refusée.
            Assert.False(world.Place(head, Beds.Head(facing)));
            Assert.True(world.Place(foot, Beds.Foot(facing)));
            Assert.Null(Beds.FootOf(world.Peek, foot));
            Assert.True(world.Place(head, Beds.Head(facing)));
            Assert.Equal(foot, Beds.FootOf(world.Peek, foot));
            Assert.Equal(foot, Beds.FootOf(world.Peek, head));
            Assert.Equal(head, Beds.Partner(world.Peek, foot, Beds.Foot(facing)));
            // Chaque moitié rend le lit ; l'autre part sans rien donner.
            foreach (var part in (Block[])[Beds.Foot(facing), Beds.Head(facing)])
            {
                Assert.Equal([((int)Block.Lit, 1)], Items.Drops(part, 0));
                Assert.All(Blocks.BoxesOf(part), b => Assert.InRange(b.X0 + b.X1 + b.Z0 + b.Z1, 0, 4));
                Assert.Equal(Block.Lit, Blocks.Get(part).Item);
            }
        }
        // Les yeux vers le nord, l'est, le sud, l'ouest : la tête part devant soi.
        Assert.Equal(0, Beds.FacingOf(0));
        Assert.Equal(3, Beds.FacingOf(MathF.PI / 2));
        Assert.Equal(2, Beds.FacingOf(MathF.PI));
        Assert.Equal(1, Beds.FacingOf(-MathF.PI / 2));
    }

    [Fact]
    public void LAncienLitResteUnLit()
    {
        var world = new World(Seed);
        var at = new BlockPos(0, 300, 0);
        Assert.True(world.Place(at, Block.Lit));
        Assert.Equal(at, Beds.FootOf(world.Peek, at));
        Assert.Null(Beds.Partner(world.Peek, at, Block.Lit));
    }

    [Fact]
    public void LesMondesDAvantGardentLeSacEtUnSacTombeEnEntier()
    {
        Assert.False(new WorldOptions().DropOnDeath);
        Assert.False(System.Text.Json.JsonSerializer.Deserialize<WorldOptions>("{\"Mode\":0}")!.DropOnDeath);

        var bag = new Bag();
        bag.Slots[0] = new Stack((int)Block.Pierre, 64);
        bag.Slots[35] = new Stack(Items.PiocheBois, 1, 5);
        var drops = new DroppedItems(new Random(1));
        drops.Scatter(bag.Empty(), 0.5, 300, 0.5);
        Assert.All(bag.Slots, Assert.Null);
        Assert.Equal([new Stack((int)Block.Pierre, 64), new Stack(Items.PiocheBois, 1, 5)], drops.All.Select(d => d.Stack));
    }

    [Fact]
    public async Task LeMatinVientQuandToutLeMondeEstCouche()
    {
        var host = Host();
        var (mine, theirs) = (Bed(0), Bed(2));
        var (client, _) = await Join();
        var said = new List<string>();
        var mornings = 0;
        client.Notice += said.Add;
        host.Slept += () => mornings++;
        Until(() => true);

        host.Lie(mine);
        Until(() => client.Others[0].Bed == mine && said.Contains(Beds.Status(1, 2)));
        Assert.Equal(0, mornings);

        // Le même lit est refusé.
        client.Lie(mine);
        Until(() => client.SelfBed is null);

        client.Lie(theirs);
        Until(() => host.Others.Values.Single().Bed == theirs && said.Contains(Beds.Status(2, 2)));
        // Il se relève avant la fin : pas de matin.
        client.Lie(null);
        Until(() => host.Others.Values.Single().Bed is null);
        var watch = Stopwatch.StartNew();
        Until(() => watch.ElapsedMilliseconds > HostSession.SleepMs + 300);
        Assert.Equal(0, mornings);

        client.Lie(theirs);
        Until(() => mornings == 1);
        Until(() => client.SelfBed is null && client.Others[0].Bed is null);
        Assert.Null(host.SelfBed);
    }

    [Fact]
    public async Task OnNeDortNiLeJourNiDeLoinNiDansUnLitCasse()
    {
        var host = Host();
        var (near, far) = (Bed(0), Bed(40));
        var (client, _) = await Join();
        client.Lie(far);
        Until(() => client.SelfBed is null);

        host.Poll(Day);
        host.Lie(near);
        Assert.Null(host.SelfBed);
        client.Lie(near);
        Until(() => client.SelfBed is null, Day);

        client.Lie(near);
        Until(() => host.Others.Values.Single().Bed == near);
        _hostWorld.Break(near.Offset(0, 0, -1));
        Until(() => client.SelfBed is null && host.Others.Values.Single().Bed is null);
    }

    [Fact]
    public async Task CasserUneMoitieRetireLAutreEtNeDonneQuUnLit()
    {
        var host = Host();
        var foot = Bed(0);
        var head = foot.Offset(0, 0, -1);
        var (client, world) = await Join();
        host.LocalEdit(foot, Beds.Foot(0));
        host.LocalEdit(head, Beds.Head(0));
        Until(() => world.Peek(head) == Beds.Head(0));
        world.Place(head, Block.Air);
        client.Harvest(head, 0, false);
        Until(() => world.Peek(foot) == Block.Air);
        Assert.Equal(Block.Air, _hostWorld.GetBlock(foot));
        Assert.Equal(new Stack((int)Block.Lit, 1), Assert.Single(host.Drops!.All).Stack);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeSacDUnInviteNeTombeQueDansUnMondeQuiLeVeut(bool dropOnDeath)
    {
        var host = Host(new WorldOptions(DropOnDeath: dropOnDeath));
        var (client, _) = await Join();
        client.Spill([new Stack((int)Block.Pierre, 3), new Stack(Items.PiocheBois, 1, 2)]);
        // Un message qui suit prouve que le sac a été lu.
        var bed = Bed(0);
        client.Lie(bed);
        Until(() => host.Others.Values.SingleOrDefault()?.Bed == bed);
        Assert.Equal(dropOnDeath ? 2 : 0, host.Drops!.All.Count);
        if (dropOnDeath) Assert.All(host.Drops.All, d => Assert.InRange(d.X, -0.6, 1.6));
    }
}
