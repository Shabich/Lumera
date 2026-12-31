using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;
using Cloud = Lumera.Tests.OnlineTests.Cloud;
using FakeOnline = Lumera.Tests.OnlineTests.FakeOnline;

namespace Lumera.Tests;

/// <summary>Les tests chronométrés tournent seuls : sur une petite machine, la génération des mondes des autres les affame.</summary>
[CollectionDefinition("chronometre", DisableParallelization = true)]
public sealed class Chronometre;

/// <summary>La relève : plusieurs joueurs dans le même programme, chacun sa copie, sur la boucle locale.</summary>
[Collection("chronometre")]
public sealed class TakeoverTests : IDisposable
{
    private const long Seed = 21;
    private const string Code = "ABCD2345";
    private static readonly BlockPos Chest = new(3, 300, 3);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "lumera-releve-" + Guid.NewGuid().ToString("N"));
    private readonly string _id = Guid.NewGuid().ToString("N");
    private readonly List<Player> _players = [];

    public void Dispose()
    {
        foreach (var p in _players) p.Kill();
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    /// <summary>Un joueur et ce que le jeu ferait à chaque image.</summary>
    private sealed class Player
    {
        public required string Name { get; init; }
        public required World World { get; set; }
        public required NetPaths Net { get; set; }
        public Identity Identity { get; } = Identity.Create();
        public Relay Relay { get; set; } = null!;
        public Bag Bag { get; } = new();
        public List<string> Notices { get; } = [];
        public FakeOnline? Service;
        public OnlineFriends? Friends;
        public DoorKeeper? Door;
        public bool Gone, Asleep;
        private HostSession? _listening;

        public Session? Session => Relay.Session;
        public HostSession? Host => Gone ? null : Session as HostSession;
        public ClientSession? Guest => Gone ? null : Session as ClientSession;

        /// <summary>Branche le sac comme le fait le jeu.</summary>
        public void Wire(Session session)
        {
            session.ChunkReplaced += Bag.Revert;
            session.ChunkShared += Bag.Share;
            session.Overruled += Bag.Overrule;
            session.Received += (i, n, w, e) => Bag.Add(i, n, w, e);
        }

        public void Step()
        {
            if (Gone || Asleep) return;
            if (Friends is not null)
            {
                Friends.Open = Session is HostSession;
                Friends.Extra = Relay.Card;
                Friends.Tick(30);
                if (Host is { } host && host != _listening)
                {
                    _listening = host;
                    Door!.Allowed = key => host.Members.Contains(key);
                    host.Listen(new PeerHub(Service!, Door.Admits, Protocol.MaxFromGuest));
                }
            }
            Session?.Poll(0.3);
            Relay.Update();
        }

        /// <summary>Le programme s'arrête net : ni au revoir, ni sauvegarde.</summary>
        public void Kill()
        {
            if (Gone) return;
            Gone = true;
            (Session as HostSession)?.Abandon();
            (Session as ClientSession)?.Abandon();
        }

        /// <summary>Il quitte le jeu normalement.</summary>
        public void Quit()
        {
            World.Save();
            Relay.Dispose();
            Gone = true;
        }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private World Copy(string name) => new(Seed, WorldStorage.OpenOrCreate(Path.Combine(_root, "worlds", name), Seed, _id));

    private LinkRules _link = new();

    /// <summary>Toute liaison est jugée mauvaise, très vite : de quoi voir l'hôte passer la main.</summary>
    private static readonly LinkRules Failing = new()
    {
        PingSeconds = 0.05, Bad = -1, Good = -2, BadSeconds = 1, Warmup = 1, NoticeSeconds = 0.3,
    };

    private Player New(string name, Cloud? cloud = null)
    {
        var player = new Player
        {
            Name = name,
            World = Copy(name),
            Net = new NetPaths(IPAddress.Loopback, FreePort())
            {
                // Large : sur une machine lente, un successeur trop vite jugé absent se fait doubler par le suivant.
                Turn = TimeSpan.FromSeconds(8), OnlineTurn = TimeSpan.FromSeconds(8),
                Watch = TimeSpan.FromMilliseconds(100), OnlineWatch = TimeSpan.FromMilliseconds(100),
                Link = _link,
            },
        };
        if (cloud is not null)
        {
            player.Service = new FakeOnline(cloud, "net-" + name);
            player.Friends = new OnlineFriends(player.Service, player.Identity) { MyName = name };
            player.Door = new DoorKeeper(player.Service);
            player.Net.Online = player.Service;
            player.Net.Badge = () => player.Friends.Badge(player.Service.UserId);
        }
        Attach(player);
        _players.Add(player);
        return player;
    }

    private void Attach(Player player)
    {
        var folder = player.World.Storage!.Folder;
        player.Relay = new Relay(player.World, player.Identity, player.Name, 0, new Members(Path.Combine(folder, "members.json")),
            player.Net, Path.Combine(folder, "releve.json"));
        player.Relay.Switched += player.Wire;
        player.Relay.Notice += player.Notices.Add;
        player.Relay.SplitStarted += player.Bag.StartSplit;
    }

    private Player Host(string name = "Aube", Cloud? cloud = null)
    {
        var player = New(name, cloud);
        var host = new HostSession(player.World, name, Code, IPAddress.Loopback, player.Net.Port, player.Identity, player.Relay.Members);
        host.LocalMove(0.5, 300, 0.5, 0);
        player.Wire(host);
        player.Relay.Start(host);
        return player;
    }

    private Player Join(Player host, string name)
    {
        var player = New(name);
        var client = ClientSession.ConnectAsync("127.0.0.1", host.Host!.Port, Code, name, player.Identity).Result;
        return Enter(player, client);
    }

    private Player JoinOnline(Player host, string name, Cloud cloud)
    {
        var player = New(name, cloud);
        host.Host!.Members.Add(player.Identity.PublicKey, name);
        cloud.Joined.Add(("salon-" + host.Service!.UserId, player.Service!.UserId));
        cloud.Badges[player.Service.UserId] = player.Friends!.Badge(player.Service.UserId);
        var link = PeerHub.Connect(player.Service, host.Service.UserId, Protocol.MaxMessage, player.Service.Leave);
        return Enter(player, ClientSession.Over(link, "", name, player.Identity));
    }

    private Player Enter(Player player, ClientSession client)
    {
        player.Relay.Members.Add(player.Identity.PublicKey, player.Name);
        Until(() => client.Welcome is not null, () => { Step(); client.Poll(0.3); });
        player.Wire(client);
        client.Attach(player.World);
        player.Relay.Members.Merge(client.Welcome!.Members);
        player.Relay.Start(client);
        Until(() => Ready(player));
        return player;
    }

    /// <summary>L'invité a la liste de relève, et il y figure.</summary>
    private static bool Ready(Player p) => p.Guest?.Plan?.Next.Any(n => n.Key == p.Identity.PublicKey) == true;

    private void Step()
    {
        foreach (var p in _players.ToArray()) p.Step();
    }

    private void Until(Func<bool> done, Action? step = null, int seconds = 120)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(seconds), "délai dépassé : " + string.Join(" | ", _players.Select(p =>
                $"{p.Name} {(p.Gone ? "parti" : p.Session?.GetType().Name)} {p.Guest?.Ended} {p.Relay.Lost} mig={p.Relay.Migrating} [{string.Join(" / ", p.Notices)}] plan={string.Join(",", p.Guest?.Plan?.Next.Select(n => n.Name) ?? [])}")));
            (step ?? Step)();
            Thread.Sleep(2);
        }
    }

    private void For(double seconds)
    {
        var watch = Stopwatch.StartNew();
        Until(() => watch.Elapsed.TotalSeconds >= seconds);
    }

    /// <summary>Un seul hôte, et tous les autres chez lui.</summary>
    private static bool Settled(Player host, params Player[] guests) =>
        host.Host is { } open && open.GuestCount == guests.Length && !host.Relay.Migrating &&
        guests.All(g => g.Guest is { Ended: null, Welcome: not null } && !g.Relay.Migrating && g.Guest.Welcome!.HostName == host.Name);

    private void Everyone(Player host, params Player[] guests)
    {
        Until(() => Settled(host, guests));
        For(0.5);
        Assert.True(Settled(host, guests));
        Assert.Equal(1, _players.Count(p => p.Host is not null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LHotePartLePlusAncienPrendLaSuite(bool clean)
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        var order = Order(b, c);
        (b, c) = (order[0], order[1]);
        if (clean) a.Quit();
        else a.Kill();
        Everyone(b, c);
        Assert.Equal(1, b.Host!.Epoch);
        Assert.Contains("C'est toi qui héberges maintenant.", b.Notices);
        // La partie reprise reste fermée aux inconnus, même avec l'ancien code.
        using var stranger = Identity.Create();
        using var intruder = ClientSession.ConnectAsync("127.0.0.1", b.Host!.Port, Code, "Ombre", stranger).Result;
        Until(() => intruder.Ended is not null, () => { Step(); intruder.Poll(0.3); });
        // Refusé : selon la machine, la raison arrive ou la liaison se ferme avant elle.
        Assert.Null(intruder.Welcome);
        // La partie marche : ce que pose l'un arrive chez l'autre.
        var p = new BlockPos(2, 300, 2);
        Assert.True(b.World.Place(p, Block.Planches));
        b.Host.LocalEdit(p, Block.Planches);
        Until(() => c.World.Peek(p) == Block.Planches);
    }

    [Fact]
    public void LHoteEtLeSuccesseurTombentEnsemble()
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        var d = Join(a, "Dune");
        var order = Order(b, c, d);
        (b, c, d) = (order[0], order[1], order[2]);
        a.Kill();
        b.Kill();
        Everyone(c, d);
    }

    [Fact]
    public void UnSuccesseurQuiNePeutPasOuvrirPasseSonTour()
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        var d = Join(a, "Dune");
        var order = Order(b, c, d);
        (b, c, d) = (order[0], order[1], order[2]);
        // Son port est pris par un autre programme.
        var taken = new TcpListener(IPAddress.Loopback, b.Net.Port);
        taken.Start();
        try
        {
            a.Quit();
            Until(() => c.Host is { GuestCount: >= 1 } && d.Guest is { Ended: null, Welcome: not null });
            Assert.Null(b.Host);
        }
        finally { taken.Stop(); }
    }

    [Fact]
    public void AHuitPuisDeuxRelevesDeSuite()
    {
        var a = Host();
        var others = Enumerable.Range(1, 7).Select(i => Join(a, "J" + i)).ToArray();
        others = Order(others);
        a.Kill();
        Everyone(others[0], others[1..]);
        Until(() => others[1..].All(p => p.Guest!.Plan is { Epoch: 1, Next.Count: 6 }));
        // L'ordre est celui de leur arrivée chez le nouvel hôte : le même pour tous.
        var next = others.Single(p => p.Identity.PublicKey == others[0].Host!.Plan().Next[0].Key);
        others[0].Quit();
        Everyone(next, others[1..].Where(p => p != next).ToArray());
        Assert.Equal(2, next.Host!.Epoch);
    }

    [Fact]
    public void UneCoupureBreveRamenneChezLeMemeHote()
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        Until(() => c.Guest!.Plan!.Next.Count == 2);
        var before = b.Guest;
        before!.Abandon();
        // La liaison tombe sans que l'invité l'ait voulu : il se croit coupé.
        Until(() => a.Host!.GuestCount == 1);
        b.Kill();
        Assert.Equal(1, a.Host!.GuestCount);
        Assert.Single(a.Host.Missing);
        Everyone(a, c);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LAncienHoteQuiRouvreSonMondeRejointLeSuccesseurEtFusionne(bool clean)
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        Until(() => c.Guest!.Plan!.Next.Count == 2);
        // Quitté proprement, ou planté sans avoir rien pu écrire en partant.
        if (clean) a.Quit();
        else a.Kill();
        Everyone(b, c);

        // Il construit seul dans son coin, puis le jeu découvre que la partie continue.
        var alone = new BlockPos(900, 300, -700);
        a.World = Copy("Aube");
        Assert.True(a.World.Place(alone, Block.Lanterne));
        a.World.Save();
        a.Gone = false;
        // Il ne cherche la partie que douze veilles de temps : au dixième de seconde des tests, une machine
        // lente n'a pas le temps de la trouver.
        a.Net = new NetPaths(IPAddress.Loopback, a.Net.Port)
        {
            Turn = a.Net.Turn, OnlineTurn = a.Net.OnlineTurn, Link = a.Net.Link,
            Watch = TimeSpan.FromSeconds(1), OnlineWatch = a.Net.OnlineWatch,
        };
        Attach(a);
        Everyone(b, c, a);
        Until(() => b.World.GetBlock(alone) == Block.Lanterne && c.World.GetBlock(alone) == Block.Lanterne);
    }

    private static int Stone => (int)Block.Pierre;

    private static int InChest(World world) => world.ChestAt(Chest)?.Where(s => s?.Item == Stone).Sum(s => s!.Count) ?? 0;

    private static void TakeAsHost(Player p)
    {
        var stack = p.World.Withdraw(Chest, 0)!;
        p.Bag.Add(stack.Item, stack.Count);
        p.Host!.LocalChest(Chest);
        // Ce que le jeu note tant que la séparation est possible.
        if (p.Relay.Provisional) p.Bag.NoteSplit(Chest.Chunk, stack.Item, stack.Count);
    }

    private (Player A, Player B, Player C) WithChest()
    {
        var a = Host();
        Assert.True(a.World.Place(Chest, Block.Coffre));
        a.World.Deposit(Chest, Stone, 10);
        a.Host!.LocalEdit(Chest, Block.Coffre);
        a.Host.LocalChest(Chest);
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        Until(() => c.Guest!.Plan!.Next.Count == 2 && InChest(b.World) == 10 && InChest(c.World) == 10);
        return (a, b, c);
    }

    [Fact]
    public void DeuxPartiesSeparéesSeRejoignentSansDoublerLesObjets()
    {
        var (a, b, c) = WithChest();
        // L'ordinateur de l'hôte se met en veille : il ne répond plus, sans rien fermer pour les autres.
        a.Asleep = true;
        b.Guest!.Abandon();
        c.Guest!.Abandon();
        var lost = b.Guest;
        Assert.NotNull(lost);
        // Les deux invités découvrent la coupure et la partie continue chez Brume.
        Until(() => b.Host is { GuestCount: 1 });
        // Au réveil, l'ancien hôte prend les pierres chez lui ; Brume prend les mêmes chez elle.
        a.Asleep = false;
        Until(() => a.Host is { GuestCount: 0, Missing.Count: > 0 }, a.Step);
        Thread.Sleep(20);
        TakeAsHost(a);
        // Les chunks sont datés à la milliseconde : deux gestes réels ne tombent pas sur la même.
        Thread.Sleep(5);
        TakeAsHost(b);
        Everyone(b, c, a);
        Until(() => a.Bag.Count(Stone) == 0);
        Assert.Equal(10, a.Bag.Count(Stone) + b.Bag.Count(Stone) + c.Bag.Count(Stone) + InChest(b.World));
        Until(() => InChest(a.World) == 0 && InChest(c.World) == 0);
    }

    [Fact]
    public void UnRangementSansReponseRevientAuSacSansDoublon()
    {
        var (a, b, c) = WithChest();
        b.Bag.Add(Stone, 5);
        var guest = b.Guest!;
        guest.LocalMove(3, 300, 3, 0);
        Until(() => a.Host!.Others.Values.Any(o => Math.Abs(o.X - 3) < 0.1));
        // Il range ses pierres à l'instant où l'hôte disparaît.
        b.Bag.Remove(Stone, 5);
        a.Kill();
        guest.Deposit(Chest, Stone, 5);
        Everyone(b, c);
        Assert.Equal(5, b.Bag.Count(Stone));
        Assert.Equal(10, InChest(b.World));
    }

    [Fact]
    public void LeCoffreEtLesObjetsArriventEnsemble()
    {
        var (a, b, _) = WithChest();
        var guest = b.Guest!;
        guest.LocalMove(3, 300, 3, 0);
        Until(() => a.Host!.Others.Values.Any(o => Math.Abs(o.X - 3) < 0.1));
        var seen = -1;
        guest.Withdrawn += (_, _) => seen = InChest(b.World);
        guest.Take(Chest, 0);
        Until(() => b.Bag.Count(Stone) == 10);
        Assert.Equal(0, seen);
    }

    [Fact]
    public void UnExpulseNeChercheNiNeReprendLaPartie()
    {
        var a = Host();
        var b = Join(a, "Brume");
        var c = Join(a, "Cime");
        Until(() => c.Guest!.Plan!.Next.Count == 2);
        a.Host!.Expel(b.Identity.PublicKey);
        Until(() => b.Relay.Lost is not null);
        Assert.Contains("retiré", b.Relay.Lost);
        Assert.False(b.Relay.Migrating);
        Assert.Empty(a.Host.Missing);
        Until(() => c.Guest!.Plan!.Next.Count == 1 && !c.Relay.Members.Contains(b.Identity.PublicKey));
        a.Quit();
        Everyone(c);
    }

    [Fact]
    public void UneVieilleAdresseQuiNousRamenneANousMemesNeCompteePas()
    {
        // Tous sur la même machine : l'ancienne adresse de l'hôte devient celle du successeur.
        var a = Host();
        var b = New("Brume");
        var successor = new Player
        {
            Name = "Cime", World = b.World,
            Net = new NetPaths(IPAddress.Loopback, a.Host!.Port) { Turn = b.Net.Turn, Watch = b.Net.Watch },
        };
        _players.Remove(b);
        Attach(successor);
        _players.Add(successor);
        Enter(successor, ClientSession.ConnectAsync("127.0.0.1", a.Host.Port, Code, "Cime", successor.Identity).Result);
        a.Kill();
        Until(() => successor.Host is not null);
        For(2);
        Assert.NotNull(successor.Host);
        Assert.DoesNotContain(successor.Notices, n => n.Contains("se rejoignent"));
    }

    [Fact]
    public void UnInviteQuiQuitteNEstPasCherche()
    {
        var a = Host();
        var b = Join(a, "Brume");
        b.Quit();
        Until(() => a.Host!.GuestCount == 0);
        Assert.Empty(a.Host!.Missing);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UneLiaisonDurablementMauvaiseFaitPasserLaMainSansRienPerdre(bool internet)
    {
        _link = Failing;
        var cloud = internet ? new Cloud() : null;
        var a = Host("Aube", cloud);
        var b = internet ? JoinOnline(a, "Brume", cloud!) : Join(a, "Brume");
        var c = internet ? JoinOnline(a, "Cime", cloud!) : Join(a, "Cime");
        Assert.True(a.World.Place(Chest, Block.Coffre));
        a.World.Deposit(Chest, Stone, 10);
        a.Host!.LocalEdit(Chest, Block.Coffre);
        a.Host.LocalChest(Chest);
        // Loin de tous : ce chunk doit quand même arriver chez le successeur avant le relais.
        var far = new BlockPos(900, 300, -700);
        Assert.True(a.World.Place(far, Block.Lanterne));
        a.Host.LocalEdit(far, Block.Lanterne);

        Until(() => a.Guest is { Ended: null, Welcome: not null } && !a.Relay.Migrating &&
            // Sur une machine lente, un invité peut héberger un court instant avant de rejoindre le bon :
            // on attend qu'il ne reste qu'un hôte, avec les deux autres chez lui.
            new[] { b, c }.Count(p => p.Host is not null) == 1 && new[] { b, c }.Any(p => p.Host is { GuestCount: 2 }));
        var next = b.Host is not null ? b : c;
        Everyone(next, a, next == b ? c : b);
        Assert.Equal(1, next.Host!.Epoch);
        Assert.Equal(10, InChest(next.World));
        Assert.Equal(Block.Lanterne, next.World.GetBlock(far));
        Assert.Contains(a.Notices, n => n.Contains("prend le relais"));
        // Le nouvel hôte ne repasse pas la main aussitôt, même si tout reste lent.
        For(3);
        Assert.NotNull(next.Host);
        Assert.Empty(next.Host!.Missing);
    }

    [Fact]
    public void AvecUnSeulInviteOuDeBonnesLiaisonsLHoteReste()
    {
        _link = Failing;
        var a = Host();
        var b = Join(a, "Brume");
        For(3);
        Assert.NotNull(a.Host);
        a.Host!.Rules = Failing with { Bad = 5, Good = 4 };
        var c = Join(a, "Cime");
        For(3);
        Assert.True(Settled(a, b, c));
    }

    /// <summary>Tous ont la même liste : on renvoie ces joueurs dans l'ordre de la relève.</summary>
    private Player[] Order(params Player[] guests)
    {
        Until(() => guests.All(g => g.Guest!.Plan!.Next.Count == guests.Length) &&
            guests.Select(g => string.Join(",", g.Guest!.Plan!.Next.Select(n => n.Key))).Distinct().Count() == 1);
        return guests[0].Guest!.Plan!.Next.Select(n => guests.Single(g => g.Identity.PublicKey == n.Key)).ToArray();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ParInternetAussiLaPartieContinue(bool clean)
    {
        var cloud = new Cloud();
        var a = Host("Aube", cloud);
        var b = JoinOnline(a, "Brume", cloud);
        var c = JoinOnline(a, "Cime", cloud);
        var order = Order(b, c);
        Assert.All(c.Guest!.Plan!.Next, p => Assert.Empty(p.Address));
        if (clean) a.Quit();
        else
        {
            a.Gone = true;
            b.Service!.Lose(a.Service!.UserId);
            c.Service!.Lose(a.Service.UserId);
        }
        Everyone(order[0], order[1]);
    }

    [Fact]
    public void ParInternetDeuxPartiesSeSontOuvertesEtSeRetrouvent()
    {
        var cloud = new Cloud();
        var a = Host("Aube", cloud);
        var b = JoinOnline(a, "Brume", cloud);
        var c = JoinOnline(a, "Cime", cloud);
        var order = Order(b, c);
        a.Asleep = true;
        b.Service!.Lose(a.Service!.UserId);
        c.Service!.Lose(a.Service.UserId);
        Until(() => Settled(order[0], order[1]));
        a.Service.Lose(b.Service.UserId);
        a.Service.Lose(c.Service.UserId);
        a.Asleep = false;
        Everyone(order[0], order[1], a);
    }
}
