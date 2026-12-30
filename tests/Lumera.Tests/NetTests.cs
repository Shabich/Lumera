using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

public sealed class NetTests : IDisposable
{
    private const long Seed = 5;
    private readonly World _hostWorld = new(Seed);
    private readonly HostSession _host;
    private readonly List<ClientSession> _clients = [];

    public NetTests()
    {
        _host = new HostSession(_hostWorld, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        _host.LocalMove(0.5, 300, 0.5, 0);
    }

    public void Dispose()
    {
        foreach (var c in _clients) c.Dispose();
        _host.Dispose();
    }

    private void Until(Func<bool> done)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé");
            _host.Poll(0.3);
            foreach (var c in _clients) c.Poll(0.3);
            Thread.Sleep(2);
        }
    }

    private async Task<(ClientSession, World)> Join(string code = "ABCD2345")
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, code, "Invité");
        _clients.Add(client);
        var world = new World(Seed);
        Until(() => client.Welcome is not null || client.Ended is not null);
        if (client.Ended is null) client.Attach(world);
        if (client.Ended is null) Until(() => client.Others.ContainsKey(0));
        return (client, world);
    }

    [Fact]
    public async Task LAmiVoitCoulerLeauDeLHote()
    {
        var (client, world) = await Join();
        var flowed = 0;
        client.Flowed += _ => flowed++;
        var source = new BlockPos(2, 300, 2);
        var below = source.Offset(0, -1, 0);
        _hostWorld.SetBlock(below, Block.Pierre);
        _host.LocalEdit(below, Block.Pierre);
        Until(() => world.Peek(below) == Block.Pierre);
        _hostWorld.SetBlock(source, Block.Eau);
        for (var i = 0; i < 20; i++)
            foreach (var p in _hostWorld.Fluids.Tick(0.3))
                _host.ShareFlow(p);
        var beside = source.Offset(1, 0, 0);
        Until(() => Fluids.IsWaterFlow(world.Peek(beside)));
        Assert.True(flowed > 0);
        // L'invité ne calcule rien lui-même.
        Assert.Equal(_hostWorld.GetBlock(beside), world.GetBlock(beside));
    }

    [Fact]
    public async Task LAmiRecoitLesReglagesDuMondeEtGenereLeMemePaysage()
    {
        var folder = Directory.CreateTempSubdirectory("lumera-reglages-reseau").FullName;
        try
        {
            var options = new WorldOptions(GameMode.Creatif, ReliefStyle.Plat, Islands: false);
            var world = new World(Seed, WorldStorage.OpenOrCreate(folder, Seed, options: options));
            using var host = new HostSession(world, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
            using var client = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Invité");
            var watch = Stopwatch.StartNew();
            while (client.Welcome is null && client.Ended is null && watch.Elapsed < TimeSpan.FromSeconds(10))
            {
                host.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
            Assert.Null(client.Ended);
            Assert.Equal(options, client.Welcome!.Options);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public async Task UnMauvaisCodeEstRefuse()
    {
        var (client, _) = await Join("ZZZZ9999");
        Assert.Contains("Code", client.Ended);
        Assert.Equal(0, _host.GuestCount);
    }

    [Fact]
    public async Task UnAmiDejaAjouteRevientSansCodeEtUnAmiRetireNon()
    {
        using var me = Identity.Create();
        async Task<ClientSession> Enter(string code)
        {
            var c = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, code, "Brume", me);
            _clients.Add(c);
            Until(() => c.Welcome is not null || c.Ended is not null);
            return c;
        }
        var first = await Enter("ABCD2345");
        Assert.Null(first.Ended);
        first.Dispose();
        Until(() => _host.GuestCount == 0);

        var again = await Enter("");
        Assert.Null(again.Ended);
        again.Attach(new World(Seed));
        _host.Expel(me.PublicKey);
        Until(() => again.Ended is not null);

        var refused = await Enter("");
        Assert.Contains("Code", refused.Ended);
    }

    [Fact]
    public async Task LInviteVoitLesAnimauxDeLHote()
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, "ABCD2345", "Brume");
        _clients.Add(client);
        Until(() => client.Welcome is not null);
        client.Attach(new World(Seed));
        client.Held = Items.Ble;
        client.LocalMove(0, 300, 0, 0);
        Until(() => _host.Others.Values.Any(v => v.Held == Items.Ble));
        var deer = new Creature { Id = 5, Species = Species.CerfLanterne, X = 3, Y = 300, Z = 4, Anim = Anim.Marche };
        _host.ShareCreatures([deer]);
        Until(() => client.Wild.Count == 1);
        Assert.Equal((5, Species.CerfLanterne, 3.0, Anim.Marche),
            (client.Wild[0].Id, client.Wild[0].Species, client.Wild[0].X, client.Wild[0].Anim));
    }

    [Fact]
    public async Task LInviteApprendLeCoupEtOublieLaMorte()
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, "ABCD2345", "Brume");
        _clients.Add(client);
        Until(() => client.Welcome is not null);
        client.Attach(new World(Seed));
        client.LocalMove(0, 300, 0, 0);
        Until(() => _host.Others.Count == 1 && _host.Others.Values.First().Y == 300);
        // Une bête qui riposte se dessine chez l'invité sans couper la liaison.
        var golem = new Creature { Id = 9, Species = Species.Golem, X = 3, Y = 300, Z = 4, Anim = Anim.Riposte };
        _host.ShareCreatures([golem]);
        Until(() => client.Wild.Count == 1);
        var blow = new Blow(9, Species.Golem, 3, 300, 4, 1, 0.5f, -0.5f, true, false, 0);
        _host.ShareBlows([blow]);
        Until(() => client.Blows.Count == 1);
        Assert.Equal(blow, client.Blows[0]);
        Assert.Empty(client.Wild);
        Assert.Null(client.Ended);
    }

    [Fact]
    public async Task LInviteRecupereSonBleSiLAnimalNEnVeutPasEtPartageLElevage()
    {
        _host.Farm = new Livestock();
        _host.Interact = (_, _, _) => new Interaction(false, 0, 0, "Non.", true);
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, "ABCD2345", "Brume");
        _clients.Add(client);
        var given = new List<(int, int)>();
        string? said = null;
        client.Received += (item, count, _, _) => given.Add((item, count));
        client.Notice += text => said = text;
        client.Farm = new Livestock();
        client.Farm.Put(new FarmAnimal("a1", Species.Pelotin, 1, 300, 1, 0, 0, 0, 0, 10));
        Until(() => client.Welcome is not null);
        client.Attach(new World(Seed));
        client.SendFarm();
        Until(() => _host.Farm.All.Count == 1);
        client.Interact(1, Items.Ble);
        Until(() => given.Count == 1 && said == "Non.");
        Assert.Equal((Items.Ble, 1), given[0]);
    }

    [Fact]
    public async Task ChacunVoitLaMontureEtLeCompagnonDeLAutre()
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, "ABCD2345", "Brume");
        _clients.Add(client);
        Until(() => client.Welcome is not null);
        client.Attach(new World(Seed));
        var riding = new Mounting(Species.Drake, null, 0, 0, 0, 0, Anim.Repos);
        client.Mounting = riding;
        client.LocalMove(1, 300, 1, 0);
        Until(() => _host.Others.Values.Any(v => v.Mounting == riding));
        _host.Mounting = new Mounting(null, Species.FeeDragon, 4, 300, 5, 1, Anim.Sommeil);
        _host.LocalMove(0, 300, 0, 0);
        Until(() => client.Others.Values.Any(v => v.Mounting == _host.Mounting));
    }

    [Fact]
    public async Task LInviteRecoitLaGraineEtCeQuiAEteConstruit()
    {
        var p = new BlockPos(2, 300, 2);
        _hostWorld.Place(p, Block.Lanterne);
        _host.LocalEdit(p, Block.Lanterne); // avant l'arrivée de l'invité
        var (client, world) = await Join();
        Assert.Equal(Seed, client.Welcome!.Seed);
        client.LocalMove(0.5, 300, 0.5, 0);
        Until(() => world.GetBlock(p) == Block.Lanterne);
    }

    [Fact]
    public async Task UnChunkEnregistreMaisPasChargeArriveChezLInvite()
    {
        var folder = Directory.CreateTempSubdirectory("lumera-pas-charge").FullName;
        try
        {
            var p = new BlockPos(2, 300, 2);
            var before = new World(Seed, WorldStorage.OpenOrCreate(folder, Seed, newRelief: 1));
            before.Place(p, Block.Lanterne);
            before.Unload(p.Chunk); // écriture en arrière-plan : la relecture doit déjà la voir
            Assert.Equal(Block.Lanterne, before.GetBlock(p));
            before.Save();

            var world = new World(Seed, WorldStorage.OpenOrCreate(folder, Seed));
            using var host = new HostSession(world, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
            using var client = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Brume");
            var guest = new World(Seed);
            var attached = false;
            var watch = Stopwatch.StartNew();
            while (guest.Peek(p) != Block.Lanterne)
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé " + client.Ended);
                host.Poll(0.3);
                client.Poll(0.3);
                if (!attached && client.Welcome is not null)
                {
                    client.Attach(guest);
                    attached = true;
                }
                Thread.Sleep(2);
            }
            Assert.False(world.TryGet(p.Chunk, out _)); // l'hôte n'a pas eu besoin de le charger
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public async Task LesModificationsVontDansLesDeuxSens()
    {
        var (client, world) = await Join();
        client.LocalMove(0.5, 300, 0.5, 0);
        var mine = new BlockPos(1, 301, 1);
        world.Place(mine, Block.Planches);
        client.LocalEdit(mine, Block.Planches);
        Until(() => _hostWorld.GetBlock(mine) == Block.Planches);

        var theirs = new BlockPos(2, 301, 1);
        _hostWorld.Place(theirs, Block.Pierre);
        _host.LocalEdit(theirs, Block.Pierre);
        Until(() => world.GetBlock(theirs) == Block.Pierre);
    }

    [Theory]
    [InlineData(500, 300, Block.Planches)]   // hors de portée
    [InlineData(1, 301, Block.CoeurDuMonde)] // bloc interdit
    public async Task UneDemandeInterditeEstAnnulee(int x, int y, Block block)
    {
        var (client, world) = await Join();
        client.LocalMove(0.5, 300, 0.5, 0);
        var p = new BlockPos(x, y, 0);
        world.Place(p, block);
        client.LocalEdit(p, block);
        Until(() => world.GetBlock(p) == Block.Air);
        Assert.Equal(Block.Air, _hostWorld.GetBlock(p));
    }

    [Fact]
    public async Task LInviteEstPrevenuQuandUnAmiAEtePlusRapide()
    {
        var (client, world) = await Join();
        client.LocalMove(0.5, 300, 0.5, 0);
        var p = new BlockPos(1, 301, 0);
        var refused = new List<BlockPos>();
        client.Refused += refused.Add;
        // Les deux cassent le même bloc : chez l'hôte il n'y a déjà plus rien.
        world.SetBlock(p, Block.Planches);
        world.Place(p, Block.Air);
        client.LocalEdit(p, Block.Air);
        Until(() => refused.Contains(p));
        var gestures = new Gestures();
        gestures.Note(p, (int)Block.Planches, 1, 0);
        Assert.Equal(((int)Block.Planches, 1), Assert.Single(gestures.Refuse(p, 1)));
        Assert.Empty(gestures.Refuse(p, 1));
    }

    [Fact]
    public async Task LaNuitPasseQuandToutLeMondeEstCouche()
    {
        var (client, _) = await Join();
        var mornings = 0;
        _host.Slept += () => mornings++;
        _host.Poll(0.8); // il fait nuit
        _host.LieDown();
        Assert.Equal(0, mornings);
        client.Interact(-1, Wildlife.BedGesture);
        var watch = Stopwatch.StartNew();
        while (mornings == 0)
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé");
            _host.Poll(0.8);
            client.Poll(0.8);
            Thread.Sleep(2);
        }
        Assert.Equal(1, mornings);
    }

    [Fact]
    public async Task DesOctetsAbsurdesCoupentLaLiaisonSansPlanterLHote()
    {
        using var intruder = new TcpClient();
        await intruder.ConnectAsync(IPAddress.Loopback, _host.Port);
        await intruder.GetStream().WriteAsync(new byte[] { 255, 255, 255, 127, 9, 9 });
        for (var i = 0; i < 50; i++) { _host.Poll(0.3); Thread.Sleep(2); }
        var (client, _) = await Join();
        Assert.Null(client.Ended);
    }
}
