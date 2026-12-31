using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>Le jeu par Internet, avec un faux service en mémoire à la place d'Epic.</summary>
[Collection("chronometre")]
public sealed class OnlineTests
{
    private const long Seed = 5;

    /// <summary>Le faux « nuage » : les boîtes de réception et les salons de chacun.</summary>
    internal sealed class Cloud
    {
        public readonly Dictionary<string, FakeOnline> Players = [];
        public readonly Dictionary<string, OnlineLobby> Lobbies = [];
        public readonly HashSet<(string Lobby, string Player)> Joined = [];
        public readonly Dictionary<string, IReadOnlyDictionary<string, string>> Badges = [];
    }

    internal sealed class FakeOnline : IOnline
    {
        private readonly Cloud _cloud;
        private readonly Queue<(string, byte[])> _inbox = new();
        private string? _joined;
        public Func<string, bool>? Accepts { get; set; }
        /// <summary>Nombre d'envois encore acceptés (file d'envoi pleine ensuite).</summary>
        public int Room = int.MaxValue;
        public int Sent;

        public FakeOnline(Cloud cloud, string id) => (_cloud, UserId, cloud.Players[id]) = (cloud, id, this);

        public int MaxPacket => 100;
        public bool Ready => true;
        public string Status => "faux";
        public string UserId { get; }
        public event Action<string>? PeerLost;
        public void Lose(string peer) => PeerLost?.Invoke(peer);
        public void Tick() { }

        public bool Send(string peer, byte[] packet)
        {
            Assert.InRange(packet.Length, 1, MaxPacket);
            if (Room <= 0) return false;
            Room--;
            Sent++;
            if (_cloud.Players.TryGetValue(peer, out var other)) other._inbox.Enqueue((UserId, packet));
            return true;
        }

        public bool TryReceive(out string peer, out byte[] packet)
        {
            var found = _inbox.TryDequeue(out var next);
            (peer, packet) = found ? next : ("", []);
            return found;
        }

        public Task<bool> Publish(IReadOnlyDictionary<string, string> card)
        {
            // Les mêmes limites que le service réel.
            Assert.All(card, a => Assert.InRange(a.Value.Length, 0, 64));
            Assert.InRange(card.Count, 1, 64);
            _cloud.Lobbies[UserId] = new OnlineLobby("salon-" + UserId, UserId, new Dictionary<string, string>(card));
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<OnlineLobby>?> Find(IReadOnlyList<string> codes) => Task.FromResult<IReadOnlyList<OnlineLobby>?>(
            [.. _cloud.Lobbies.Values.Where(l => l.Owner != UserId && codes.Contains(l.Card["CODE"]))]);

        public Task<IReadOnlyList<OnlineLobby>?> FindTag(string tag) => Task.FromResult<IReadOnlyList<OnlineLobby>?>(
            [.. _cloud.Lobbies.Values.Where(l => l.Owner != UserId && l.Card.GetValueOrDefault("TAG") == tag)]);

        public Task<IReadOnlyList<OnlineLobby>?> FindRequests(string code) => Task.FromResult<IReadOnlyList<OnlineLobby>?>(
            [.. _cloud.Lobbies.Values.Where(l => l.Owner != UserId && l.Card.GetValueOrDefault("REQ" + code) == "1")]);

        public Task<string?> Join(OnlineLobby lobby, IReadOnlyDictionary<string, string> badge)
        {
            _joined = lobby.Id;
            _cloud.Joined.Add((lobby.Id, UserId));
            _cloud.Badges[UserId] = badge;
            return Task.FromResult<string?>(null);
        }

        public void Leave()
        {
            if (_joined is not null) _cloud.Joined.Remove((_joined, UserId));
            _joined = null;
        }

        public bool IsMember(string peer) => _cloud.Joined.Contains(("salon-" + UserId, peer));
        public IReadOnlyList<string> Guests => [.. _cloud.Joined.Where(j => j.Lobby == "salon-" + UserId).Select(j => j.Player)];
        public IReadOnlyDictionary<string, string> MemberBadge(string peer) =>
            _cloud.Badges.GetValueOrDefault(peer) ?? new Dictionary<string, string>();
        public void Kick(string peer) => _cloud.Joined.Remove(("salon-" + UserId, peer));
        public void Dispose() { }
    }

    private static void Until(Func<bool> done, Action step)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé");
            step();
            Thread.Sleep(1);
        }
    }

    private sealed class Game : IDisposable
    {
        public readonly Cloud Cloud = new();
        public readonly FakeOnline HostNet, GuestNet;
        public readonly World World = new(Seed), Copy = new(Seed);
        public readonly HostSession Host;
        public ClientSession? Guest;
        public readonly Identity Friend = Identity.Create();

        public Game()
        {
            (HostNet, GuestNet) = (new(Cloud, "h"), new(Cloud, "g"));
            Host = new HostSession(World, "Hôte", "ABCD2345", IPAddress.Loopback, 0);
            Host.LocalMove(0.5, 300, 0.5, 0);
            Host.Listen(new PeerHub(HostNet, HostNet.IsMember, Protocol.MaxFromGuest));
            Host.Trusted = key => key == Friend.PublicKey;
            Cloud.Joined.Add(("salon-h", "g"));
        }

        public void Step()
        {
            Host.Poll(0.3);
            Guest?.Poll(0.3);
        }

        public ClientSession Join(string code = "ABCD2345", Identity? identity = null, Action? closed = null)
        {
            Guest = ClientSession.Over(PeerHub.Connect(GuestNet, "h", Protocol.MaxMessage, closed), code, "Invité", identity ?? Friend);
            Until(() => Guest.Welcome is not null || Guest.Ended is not null, Step);
            if (Guest.Ended is null) Guest.Attach(Copy);
            if (Guest.Ended is null) Until(() => Guest.Others.ContainsKey(0), Step);
            return Guest;
        }

        public void Dispose()
        {
            Guest?.Dispose();
            Host.Dispose();
        }
    }

    [Fact]
    public void LaPartiePasseParDesPetitsPaquets()
    {
        using var game = new Game();
        var guest = game.Join();
        Assert.Null(guest.Ended);
        Assert.Equal(1, game.Host.GuestCount);
        // Un chunk entier fait bien plus qu'un paquet.
        var block = new BlockPos(3, 300, 3);
        game.World.SetBlock(block, Block.Pierre);
        game.Host.LocalEdit(block, Block.Pierre);
        Until(() => game.Copy.Peek(block) == Block.Pierre, game.Step);
        var said = new List<ChatLine>();
        game.Host.Chatted += said.Add;
        guest.Say("bonjour");
        Until(() => said.Count > 0, game.Step);
    }

    [Fact]
    public void UneFileDEnvoiPleineNePerdRien()
    {
        using var game = new Game();
        var guest = game.Join();
        game.HostNet.Room = 0;
        var block = new BlockPos(3, 300, 3);
        game.World.SetBlock(block, Block.Pierre);
        game.Host.LocalEdit(block, Block.Pierre);
        for (var i = 0; i < 5; i++) game.Step();
        Assert.NotEqual(Block.Pierre, game.Copy.Peek(block));
        Until(() => game.Copy.Peek(block) == Block.Pierre, () =>
        {
            game.HostNet.Room = 1;
            game.Step();
        });
        Assert.Null(guest.Ended);
    }

    [Fact]
    public void ParInternetLeCodeNeSuffitPas()
    {
        using var game = new Game();
        using var stranger = Identity.Create();
        var closed = false;
        // Il a le bon code, mais n'est ni membre du monde ni ami.
        var guest = game.Join(identity: stranger, closed: () => closed = true);
        Assert.Contains("ajoute", guest.Ended);
        Assert.Equal(0, game.Host.GuestCount);
        Assert.False(game.Host.Members.Contains(stranger.PublicKey));
        guest.Dispose();
        Assert.True(closed);
    }

    [Fact]
    public void UnMembreDuMondeEntreParInternetSansEtreAmi()
    {
        using var game = new Game();
        using var member = Identity.Create();
        game.Host.Members.Add(member.PublicKey, "Ancien");
        Assert.Null(game.Join(code: "", identity: member).Ended);
    }

    [Fact]
    public void UnAmiEntreSansCodeEtDevientMembre()
    {
        using var game = new Game();
        Assert.Null(game.Join(code: "").Ended);
        Assert.True(game.Host.Members.Contains(game.Friend.PublicKey));
    }

    [Fact]
    public void LeGardienNeLaisseDansLeSalonQueLesAutorises()
    {
        var cloud = new Cloud();
        var host = new FakeOnline(cloud, "h");
        var friend = Friends(cloud, "a", "Ami", out var friendId);
        var stranger = Friends(cloud, "x", "Inconnu", out _);
        var door = new DoorKeeper(host) { Allowed = key => key == friendId.PublicKey };
        var lobby = new OnlineLobby("salon-h", "h", new Dictionary<string, string>());
        cloud.Players["a"].Join(lobby, friend.Badge("a"));
        cloud.Players["x"].Join(lobby, stranger.Badge("x"));
        // Sans insigne, et avec l'insigne d'un ami recopié depuis son compte.
        cloud.Joined.Add(("salon-h", "muet"));
        cloud.Joined.Add(("salon-h", "voleur"));
        cloud.Badges["voleur"] = friend.Badge("a");

        Assert.True(host.Accepts!("a"));
        Assert.False(host.Accepts("x"));
        Assert.False(host.Accepts("muet"));
        Assert.False(host.Accepts("voleur"));
        Assert.False(host.Accepts("absent"));

        door.Tick(DoorKeeper.Grace / 2);
        Assert.Equal(4, host.Guests.Count);
        door.Tick(DoorKeeper.Grace);
        Assert.Equal(["a"], host.Guests);

        // Partie fermée : plus personne.
        door.Allowed = null;
        Assert.False(host.Accepts("a"));
        door.Tick(DoorKeeper.Grace + 1);
        Assert.Empty(host.Guests);
    }

    [Fact]
    public void OnRepereLAmiQuiTientNotreMonde()
    {
        var cloud = new Cloud();
        var host = Friends(cloud, "a", "Hôte", out _);
        var me = Friends(cloud, "b", "Moi", out _);
        Assert.Null(me.Add(host.MyCode));
        host.Open = true;
        host.Extra = () => new() { ["W"] = Claim.Tag("monde").ToString() };
        Until(() => me.HostingWorld("monde") is not null, () =>
        {
            host.Tick(30);
            me.Tick(30);
        });
        Assert.Null(me.HostingWorld("un autre"));
        Assert.Null(me.HostingWorld(""));
    }

    [Fact]
    public void UnInconnuHorsDuSalonNEstPasEcoute()
    {
        using var game = new Game();
        game.Cloud.Joined.Clear();
        using var link = PeerHub.Connect(game.GuestNet, "h", Protocol.MaxMessage);
        for (var i = 0; i < 20; i++)
        {
            game.Step();
            Assert.False(link.TryReceive(out _));
        }
        // Dès qu'il apparaît dans le salon, il est accueilli.
        game.Cloud.Joined.Add(("salon-h", "g"));
        Until(() => link.TryReceive(out _), game.Step);
    }

    [Fact]
    public void LInviteQuiPartLibereSaPlaceEtPeutRevenir()
    {
        using var game = new Game();
        game.Join().Dispose();
        Until(() => game.Host.GuestCount == 0, () => game.Host.Poll(0.3));
        game.Guest = null;
        Assert.Null(game.Join(code: "").Ended);
        game.HostNet.Lose("g");
        Until(() => game.Host.GuestCount == 0, () => game.Host.Poll(0.3));
    }

    [Fact]
    public void UnMessageTropGrandCoupeLaLiaison()
    {
        var cloud = new Cloud();
        var (host, guest) = (new FakeOnline(cloud, "h"), new FakeOnline(cloud, "g"));
        using var hub = new PeerHub(host, _ => true, 50);
        using var link = PeerHub.Connect(guest, "h", 1000);
        Assert.True(hub.TryAccept(out var accepted));
        link.Send(Protocol.Build(Msg.Say, w => w.Write(new string('a', 500))));
        hub.TryAccept(out _);
        Assert.False(accepted.TryReceive(out _));
        Assert.True(accepted.Closed);
    }

    private static OnlineFriends Friends(Cloud cloud, string id, string name, out Identity identity, string? path = null)
    {
        identity = Identity.Create();
        return new OnlineFriends(new FakeOnline(cloud, id), identity, path) { MyName = name };
    }

    private static void Turn(params OnlineFriends[] all)
    {
        for (var i = 0; i < 3; i++)
            foreach (var f in all)
            {
                f.Refresh();
                f.Tick(30);
            }
    }

    [Fact]
    public void OnVoitSesAmisEtLeursInvitations()
    {
        var cloud = new Cloud();
        var alice = Friends(cloud, "a", "Alice", out var aliceId);
        var bob = Friends(cloud, "b", "Bob", out _);
        Assert.Null(alice.Add(OnlineFriends.Pretty(bob.MyCode).ToLowerInvariant()));
        Assert.Null(bob.Add(alice.MyCode));
        Assert.NotNull(bob.Add(alice.MyCode));
        Assert.NotNull(bob.Add(bob.MyCode));
        Assert.NotNull(bob.Add("abc"));

        var invitations = 0;
        bob.Invited += _ => invitations++;
        Turn(alice, bob);
        var seen = Assert.Single(bob.All);
        Assert.True(seen.Online);
        Assert.False(seen.Playing);
        Assert.Equal("Alice", seen.Name);

        alice.Open = true;
        alice.Invite(bob.MyCode);
        Turn(alice, bob);
        Assert.True(seen.Playing);
        Assert.True(seen.InvitesMe);
        Assert.Equal(1, invitations);
        Assert.True(alice.IsFriend(aliceId.PublicKey) is false);

        alice.Open = false;
        Turn(alice, bob);
        Assert.False(seen.InvitesMe);
        Assert.False(alice.IsInvited(bob.MyCode));
    }

    [Fact]
    public void BeaucoupDAmisSontTousCherches()
    {
        var cloud = new Cloud();
        var me = Friends(cloud, "moi", "Moi", out _);
        var others = Enumerable.Range(0, 11).Select(i => Friends(cloud, "p" + i, "P" + i, out _)).ToArray();
        foreach (var o in others) Assert.Null(me.Add(o.MyCode));
        Turn([.. others, me]);
        for (var i = 0; i < 5; i++) me.Tick(1);
        Assert.All(me.All, f => Assert.True(f.Online));
    }

    [Fact]
    public void NulNePeutSeFairePasserPourUnAmi()
    {
        var cloud = new Cloud();
        var alice = Friends(cloud, "a", "Alice", out _);
        var mallory = Friends(cloud, "m", "Mallory", out _);
        Turn(alice, mallory);
        var real = cloud.Lobbies["a"];
        Assert.True(OnlineFriends.Genuine(real, alice.MyCode));
        // La fiche recopiée par un autre compte : la signature ne correspond plus.
        Assert.False(OnlineFriends.Genuine(real with { Owner = "m" }, alice.MyCode));
        // Sa propre fiche, avec le code d'Alice : la clé ne donne pas ce code.
        var forged = new Dictionary<string, string>(cloud.Lobbies["m"].Card) { ["CODE"] = alice.MyCode };
        Assert.False(OnlineFriends.Genuine(cloud.Lobbies["m"] with { Card = forged }, alice.MyCode));
    }

    [Fact]
    public void LaListeDAmisEstGardee()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lumera-amis-{Guid.NewGuid():N}.json");
        try
        {
            var cloud = new Cloud();
            var first = Friends(cloud, "a", "A", out var identity, path);
            var other = Friends(cloud, "b", "B", out var friend);
            Assert.False(File.Exists(path));
            first.Remember();
            Assert.True(File.Exists(path));
            first.Add(other.MyCode);
            var again = new OnlineFriends(new FakeOnline(cloud, "c"), identity, path);
            Assert.Equal(other.MyCode, Assert.Single(again.All).Code);
            Assert.True(again.IsFriend(friend.PublicKey));
            again.Remove(other.MyCode);
            Assert.False(again.IsFriend(friend.PublicKey));
        }
        finally { File.Delete(path); File.Delete(path.Replace(".json", "-demandes.json")); }
    }

    [Fact]
    public void OnTrouveUnAmiParSonPseudoEtSonTagSansRienLuiAccorder()
    {
        var cloud = new Cloud();
        using Identity mine = Identity.Create(), theirs = Identity.Create(), liar = Identity.Create();
        var me = new OnlineFriends(new FakeOnline(cloud, "moi"), mine) { MyName = "Aube" };
        var alex = new OnlineFriends(new FakeOnline(cloud, "alex"), theirs) { MyName = "Alex" };
        alex.Tick(30);
        Assert.Equal(OnlineFriends.TagOf(theirs.PublicKey), alex.MyTag);
        Assert.Matches("^Alex#[0-9]{6}$", alex.MyHandle);
        // Un autre affiche le même pseudo et le même tag : sa clé dit autre chose, il est écarté.
        var other = new FakeOnline(cloud, "faux");
        var card = new OnlineFriends(other, liar) { MyName = "Alex" }.Card("faux");
        card["TAG"] = alex.MyTag;
        other.Publish(card);

        var (name, tag) = OnlineFriends.ParseHandle($" alex #{alex.MyTag} ")!.Value;
        var found = me.Lookup(name, tag).Result!;
        var player = Assert.Single(found);
        Assert.Equal((alex.MyCode, "Alex"), (player.Code, player.Name));
        Assert.Empty(me.All);
        Assert.False(me.IsFriend(theirs.PublicKey));
        Assert.Empty(me.Lookup("Autre", tag).Result!);
    }

    [Theory]
    [InlineData("Alex")]
    [InlineData("#482913")]
    [InlineData("Alex#4829")]
    [InlineData("Alex#48291a")]
    public void UneSaisieIncompleteNEstPasCherchee(string text) => Assert.Null(OnlineFriends.ParseHandle(text));

}
