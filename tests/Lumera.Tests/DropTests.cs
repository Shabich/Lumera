using System.Diagnostics;
using System.Net;
using System.Numerics;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class DropTests
{
    private const int Pierre = (int)Block.Pierre;

    /// <summary>Un sol de pierre en plein ciel, à la hauteur 299.</summary>
    private static World Floor(WorldOptions? options = null, WorldStorage? storage = null)
    {
        var world = options is null && storage is null ? new World(3)
            : new World(3, storage ?? WorldStorage.OpenOrCreate(Temp(), 3, options: options));
        for (var x = -4; x <= 4; x++)
        for (var z = -4; z <= 4; z++)
            world.SetBlock(new BlockPos(x, 299, z), Block.Pierre);
        return world;
    }

    private static string Temp() => Path.Combine(Path.GetTempPath(), "lumera-drops-" + Guid.NewGuid().ToString("N"));

    private static void Run(DroppedItems drops, World world, double seconds)
    {
        for (var t = 0.0; t < seconds; t += 0.05) drops.Update(world.Peek, 0.05);
    }

    [Fact]
    public void TombeSePoseEtFlotte()
    {
        var world = Floor();
        var drops = new DroppedItems(new Random(1));
        var stone = drops.Spawn(new Stack(Pierre, 1), 0.5, 302, 0.5)!;
        Run(drops, world, 3);
        Assert.InRange(stone.Y, 300, 300.05);

        // Un bloc posé dessus : il remonte par-dessus.
        world.SetBlock(new BlockPos(0, 300, 0), Block.Pierre);
        Run(drops, world, 0.5);
        Assert.InRange(stone.Y, 301, 301.05);

        for (var y = 300; y <= 303; y++) world.SetBlock(new BlockPos(2, y, 2), Block.Eau);
        var floating = drops.Spawn(new Stack(Items.Baie, 1), 2.5, 300.1, 2.5)!;
        Run(drops, world, 6);
        Assert.InRange(floating.Y, 303.4, 304);
    }

    [Fact]
    public void FusionneDisparaitEtResteBorne()
    {
        var world = Floor();
        var drops = new DroppedItems(new Random(1));
        drops.Spawn(new Stack(Pierre, 10), 0.5, 300, 0.5);
        drops.Spawn(new Stack(Pierre, 20), 0.9, 300, 0.5);
        // Ni les outils usés, ni les piles trop pleines ne se mélangent.
        drops.Spawn(new Stack(Items.PiocheBois, 1, 3), 2.5, 300, 0.5);
        drops.Spawn(new Stack(Items.PiocheBois, 1, 3), 2.5, 300, 0.5);
        Run(drops, world, 1);
        Assert.Equal(3, drops.All.Count);
        Assert.Equal(30, drops.All.Single(d => d.Stack.Item == Pierre).Stack.Count);

        Run(drops, world, DroppedItems.LifeSeconds);
        Assert.Empty(drops.All);

        for (var i = 0; i < DroppedItems.Max + 40; i++) drops.Spawn(new Stack(Items.PiocheBois, 1), 0.5, 300, 0.5);
        Assert.Equal(DroppedItems.Max, drops.All.Count);
    }

    [Fact]
    public void RamasseApresUnDelaiEtLaisseCeQuiNeTientPas()
    {
        var world = Floor();
        var drops = new DroppedItems(new Random(1));
        var bag = new Bag();
        for (var i = 0; i < Bag.Size; i++) bag.Slots[i] = new Stack((int)Block.Terre, 64);
        bag.Slots[3] = new Stack(Pierre, 60);
        drops.Spawn(new Stack(Pierre, 10), 1.5, 300, 0.5);
        Assert.Empty(drops.Collect(bag, 0.5, 300, 0.5));
        Run(drops, world, 1);
        Assert.Empty(drops.Collect(bag, 4.5, 300, 0.5));
        Assert.Equal(4, drops.Collect(bag, 0.5, 300, 0.5).Single().Stack.Count);
        Assert.Equal(64, bag.Slots[3]!.Count);
        Assert.Equal(6, drops.All.Single().Stack.Count);
        Assert.Empty(drops.Collect(bag, 0.5, 300, 0.5));

        // Jeté : on ne le reprend pas tout de suite, il a le temps de s'éloigner.
        var thrown = drops.Throw(new Stack(Items.EpeePierre, 1, 7, 0), 0.5, 300, 0.5, new Vector3(0, 0, -1))!;
        Run(drops, world, 1);
        Assert.True(thrown.Delay > 0);
        Assert.False(DroppedItems.InReach(thrown, 0.5, 300, 0.5));
        Assert.Equal(7, thrown.Stack.Wear);
    }

    [Fact]
    public void CasserDonneLesObjetsAuSol()
    {
        var drops = new DroppedItems(new Random(1));
        var p = new BlockPos(0, 300, 0);
        drops.Spill(p, Block.Pierre, null, null, Items.PiocheBois, 2);
        Assert.Equal(2, drops.All.Single().Stack.Count);
        Assert.Equal(p.Chunk, drops.All[0].Origin);
        drops.RemoveOrigin(p.Chunk);
        Assert.Empty(drops.All);
        // Sans pioche, la pierre ne donne rien ; le cadre rend ce qu'il montrait, tel quel.
        drops.Spill(p, Block.Pierre, null, null, 0, 1);
        Assert.Empty(drops.All);
        drops.Spill(p, Block.Cadre, null, new Stack(Items.EpeePierre, 1, 5), 0, 1);
        Assert.Contains(drops.All, d => d.Stack == new Stack(Items.EpeePierre, 1, 5));
    }

    [Fact]
    public void GardesAvecLeMonde()
    {
        var folder = Temp();
        var storage = WorldStorage.OpenOrCreate(folder, 3);
        var drops = new DroppedItems(new Random(1));
        drops.Spawn(new Stack(Items.EpeeLunargent, 1, 12), 1.5, 300, 2.5);
        drops.Spawn(new Stack(Pierre, 7), 0.5, 300, 0.5, origin: new ChunkPos(0, 0));
        storage.SaveDrops(drops.Save());
        var again = new DroppedItems();
        again.Load(WorldStorage.OpenOrCreate(folder, 3).LoadDrops());
        Assert.Equal(drops.All.Select(d => (d.Stack, d.X, d.Origin)), again.All.Select(d => (d.Stack, d.X, d.Origin)));
        storage.SaveDrops([]);
        Assert.Empty(storage.LoadDrops());
        // Un fichier trafiqué : ce qui n'existe pas est écarté.
        again.Clear();
        again.Load([new DropState(999999, 5, 0, 0, 0, 0, 0, 0), new DropState(Pierre, 5000, 0, 0, double.NaN, 0, 0, 0), null]);
        Assert.Empty(again.All);
    }

    private sealed class Friend(ClientSession session) : IDisposable
    {
        public readonly ClientSession Session = session;
        public readonly World World = new(3);
        public readonly List<Stack> Got = [];
        public void Dispose() => Session.Dispose();
    }

    private static void Until(HostSession server, IEnumerable<Friend> friends, Func<bool> done)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "délai dépassé");
            server.Poll(0.3);
            foreach (var f in friends) f.Session.Poll(0.3);
            Thread.Sleep(2);
        }
    }

    private static async Task<Friend> Enter(HostSession server, List<Friend> all, string name)
    {
        var friend = new Friend(await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", name));
        all.Add(friend);
        Until(server, all, () => friend.Session.Welcome is not null);
        friend.Session.Attach(friend.World);
        friend.Session.Grabbed += (stack, _) => friend.Got.Add(stack);
        friend.Session.LocalMove(0.5, 300, 0.5, 0);
        Until(server, all, () => server.Others.Values.Any(o => o.Name == name && o.Y == 300));
        return friend;
    }

    [Fact]
    public async Task LHoteConfirmeLesMineraisDeLInvite()
    {
        var world = Floor();
        var block = new BlockPos(1, 300, 0);
        world.SetBlock(block, Block.AmbreBraise);
        using var server = new HostSession(world, "Aube", "ABCD2345", IPAddress.Loopback, 0) { Drops = new DroppedItems(new Random(1)) };
        server.LocalMove(20, 300, 20, 0);
        var friends = new List<Friend>();
        using var brume = await Enter(server, friends, "Brume");
        var mined = new List<(BlockPos, Block, int)>();
        brume.Session.Mined += (p, b, tool) => mined.Add((p, b, tool));
        Until(server, friends, () => brume.World.GetBlock(block) == Block.AmbreBraise);

        // Rejoué, le même coup ne compte pas deux fois.
        brume.Session.Harvest(block, Items.PiocheBois, false);
        brume.Session.Harvest(block, Items.PiocheBois, false);
        Until(server, friends, () => mined.Count > 0 && brume.World.GetBlock(block) == Block.Air);
        brume.Session.LocalMove(0.5, 301, 0.5, 0);
        Until(server, friends, () => server.Others.Values.Any(o => o.Y == 301));
        Assert.Equal((block, Block.AmbreBraise, Items.PiocheBois), Assert.Single(mined));
    }

    [Fact]
    public async Task APlusieursUnObjetNeVaQueDansUnSac()
    {
        var world = Floor();
        var block = new BlockPos(1, 300, 0);
        world.SetBlock(block, Block.Planches);
        var drops = new DroppedItems(new Random(1));
        using var server = new HostSession(world, "Aube", "ABCD2345", IPAddress.Loopback, 0) { Drops = drops };
        server.LocalMove(20, 300, 20, 0);
        var friends = new List<Friend>();
        using var brume = await Enter(server, friends, "Brume");
        using var cime = await Enter(server, friends, "Cime");
        Until(server, friends, () => brume.World.GetBlock(block) == Block.Planches);

        // Un invité casse : l'hôte fait tomber, une seule fois, même si le message est rejoué.
        brume.Session.Harvest(block, 0, false);
        brume.Session.Harvest(block, 0, false);
        Until(server, friends, () => cime.Session.Drops.Count == 1 && cime.World.GetBlock(block) == Block.Air);
        Assert.Equal(Block.Air, world.GetBlock(block));
        Assert.Equal(1, drops.All.Single().Stack.Count);

        // Les deux à côté demandent le même : un seul l'obtient.
        Run(drops, world, 1);
        var id = drops.All.Single().Id;
        brume.Session.Grab(id, 64);
        cime.Session.Grab(id, 64);
        Until(server, friends, () => brume.Got.Count + cime.Got.Count == 1 && cime.Session.Drops.Count == 0 && brume.Session.Drops.Count == 0);
        Assert.Empty(drops.All);
        Thread.Sleep(50);
        Until(server, friends, () => true);
        Assert.Equal(1, brume.Got.Count + cime.Got.Count);

        // Un invité jette : l'usure et l'enchantement suivent. Trop loin, on ne ramasse pas.
        var sword = new Stack(Items.EpeePierre, 1, 9);
        brume.Session.Throw(sword, new Vector3(1, 0, 0));
        Until(server, friends, () => cime.Session.Drops.Any(d => d.Stack == sword));
        cime.Session.LocalMove(30, 300, 30, 0);
        Run(drops, world, 3);
        cime.Session.Grab(drops.All.Single().Id, 1);
        // Parti sans prévenir : l'objet reste, et il n'est pas en double.
        brume.Session.Abandon();
        friends.Remove(brume);
        Until(server, friends, () => server.GuestCount == 1);
        Assert.Equal(sword, drops.All.Single().Stack);
    }

    [Fact]
    public async Task LeSuccesseurReprendLesObjetsEtEuxSeulement()
    {
        var world = Floor();
        var drops = new DroppedItems(new Random(1));
        var server = new HostSession(world, "Aube", "ABCD2345", IPAddress.Loopback, 0) { Drops = drops };
        server.LocalMove(20, 300, 20, 0);
        var friends = new List<Friend>();
        using var brume = await Enter(server, friends, "Brume");
        using var cime = await Enter(server, friends, "Cime");
        brume.Session.Announce(24901, "");
        Until(server, friends, () => server.HandsDrops && server.Plan().Next.Count >= 1);
        var successor = server.Plan().Next[0];

        drops.Spawn(new Stack(Items.EpeeLunargent, 1, 4), 1.5, 300, 0.5);
        Until(server, friends, () => brume.Session.Drops.Count == 1);
        // Ramassé juste avant le départ : le successeur ne doit pas le revoir.
        drops.Spawn(new Stack(Pierre, 3), 2.5, 300, 0.5);
        var bag = new Bag();
        Run(drops, world, 1);
        drops.Collect(bag, 3.5, 300, 0.5);
        server.Farewell();
        var watch = Stopwatch.StartNew();
        while (brume.Session.Ended is null || cime.Session.Ended is null)
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "délai dépassé");
            brume.Session.Poll(0.3);
            cime.Session.Poll(0.3);
            Thread.Sleep(2);
        }
        // L'ancien hôte ne les garde plus.
        Assert.Empty(drops.All);
        var heirs = friends.Where(f => f.Session.HandsDropsTo(successor.Key)).ToList();
        Assert.NotEmpty(heirs);
        var adopted = new DroppedItems();
        adopted.Adopt(heirs[0].Session.Drops);
        Assert.Equal(new Stack(Items.EpeeLunargent, 1, 4), adopted.All.Single().Stack);
        Assert.False(cime.Session.HandsDropsTo("un autre"));
        server.Dispose();
    }
}
