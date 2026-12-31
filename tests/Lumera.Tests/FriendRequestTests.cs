using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;
using Cloud = Lumera.Tests.OnlineTests.Cloud;
using FakeOnline = Lumera.Tests.OnlineTests.FakeOnline;

namespace Lumera.Tests;

/// <summary>Les demandes d'ami, les invitations et la limite de joueurs, avec le faux service en ligne.</summary>
[Collection("chronometre")]
public sealed class FriendRequestTests : IDisposable
{
    private readonly Cloud _cloud = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "lumera-demandes-" + Guid.NewGuid().ToString("N"));

    public FriendRequestTests() => Directory.CreateDirectory(_folder);
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed record Player(OnlineFriends Friends, Identity Identity, string Net);

    private Player New(string name, Identity? identity = null, bool saved = false)
    {
        identity ??= Identity.Create();
        var friends = new OnlineFriends(new FakeOnline(_cloud, "net-" + name), identity,
            saved ? Path.Combine(_folder, name + ".json") : null) { MyName = name };
        return new Player(friends, identity, "net-" + name);
    }

    private static void Turn(params Player[] all)
    {
        for (var i = 0; i < 4; i++)
            foreach (var p in all)
            {
                p.Friends.Refresh();
                p.Friends.Tick(30);
            }
    }

    /// <summary>Le joueur ferme le jeu : son salon disparaît.</summary>
    private void Offline(Player p) => _cloud.Lobbies.Remove(p.Net);

    [Fact]
    public void OnNEstAmisQuApresAcceptationDesDeuxCotes()
    {
        var (alice, bob) = (New("Alice"), New("Bob"));
        var asked = new List<FriendRequest>();
        var accepted = 0;
        bob.Friends.Requested += asked.Add;
        alice.Friends.Accepted += _ => accepted++;
        Assert.Null(alice.Friends.Request(bob.Friends.MyCode));
        Assert.NotNull(alice.Friends.Request(bob.Friends.MyCode));
        Turn(alice, bob);

        Assert.Equal((alice.Friends.MyCode, "Alice"), (Assert.Single(asked).Code, asked[0].Name));
        Assert.Single(alice.Friends.Pending);
        // Rien n'est accordé avant la réponse, d'un côté comme de l'autre.
        Assert.False(alice.Friends.IsFriend(bob.Identity.PublicKey));
        Assert.False(bob.Friends.IsFriend(alice.Identity.PublicKey));

        Assert.Null(bob.Friends.Accept(alice.Friends.MyCode));
        Turn(bob, alice);
        Assert.True(alice.Friends.IsFriend(bob.Identity.PublicKey));
        Assert.True(bob.Friends.IsFriend(alice.Identity.PublicKey));
        Assert.Empty(alice.Friends.Pending);
        Assert.Empty(bob.Friends.Incoming);
        Assert.Equal(1, accepted);
        // La demande et la réponse ne restent pas sur les fiches.
        Turn(alice, bob);
        Assert.DoesNotContain(_cloud.Lobbies.Values.SelectMany(l => l.Card.Keys), k => k.StartsWith("REQ") || k.StartsWith("YES"));
    }

    [Fact]
    public void LaDemandeAttendQueLAutreSoitEnLigne()
    {
        using var id = Identity.Create();
        var alice = New("Alice", saved: true);
        Assert.Null(alice.Friends.RequestLater("Bob", OnlineFriends.TagOf(id.PublicKey)));
        Turn(alice);
        Assert.Equal("", Assert.Single(alice.Friends.Pending).Code);
        // Alice relance le jeu : sa demande est toujours là. Bob arrive ensuite.
        alice = New("Alice", alice.Identity, saved: true);
        Assert.Single(alice.Friends.Pending);
        var bob = New("Bob", id);
        Turn(bob, alice, bob);
        Assert.Equal(bob.Friends.MyCode, Assert.Single(alice.Friends.Pending).Code);
        Assert.Single(bob.Friends.Incoming);
    }

    [Fact]
    public void LaReponseArriveMemeSiLesDeuxNeSeCroisentPasTout()
    {
        var (alice, bob) = (New("Alice", saved: true), New("Bob", saved: true));
        alice.Friends.Request(bob.Friends.MyCode);
        Turn(alice, bob);
        Offline(alice);
        Assert.Null(bob.Friends.Accept(alice.Friends.MyCode));
        Offline(bob);
        // Plus tard, les deux relancent le jeu.
        alice = New("Alice", alice.Identity, saved: true);
        bob = New("Bob", bob.Identity, saved: true);
        Turn(alice, bob, alice);
        Assert.True(alice.Friends.IsFriend(bob.Identity.PublicKey));
    }

    [Fact]
    public void UnRefusRetireLaDemandeEtOnNeLaRevoitPas()
    {
        var (alice, bob) = (New("Alice"), New("Bob"));
        var refused = 0;
        alice.Friends.Refused += _ => refused++;
        alice.Friends.Request(bob.Friends.MyCode);
        Turn(alice, bob);
        bob.Friends.Refuse(alice.Friends.MyCode);
        Turn(bob, alice, bob);
        Assert.Equal(1, refused);
        Assert.Empty(alice.Friends.Pending);
        Assert.Empty(alice.Friends.All);
        Assert.False(bob.Friends.IsFriend(alice.Identity.PublicKey));
        // Elle insiste : rien ne s'affiche, on lui redit non.
        alice.Friends.Request(bob.Friends.MyCode);
        Turn(alice, bob, alice);
        Assert.Empty(bob.Friends.Incoming);
        Assert.Empty(alice.Friends.Pending);
        // Bob change d'avis et la demande à son tour.
        Assert.Null(bob.Friends.Request(alice.Friends.MyCode));
        Turn(bob, alice);
        Assert.Single(alice.Friends.Incoming);
    }

    [Fact]
    public void RetirerUnAmiLeRetireDesDeuxCotes()
    {
        var (alice, bob) = (New("Alice"), New("Bob"));
        alice.Friends.Request(bob.Friends.MyCode);
        bob.Friends.Request(alice.Friends.MyCode);
        // Deux demandes croisées valent un oui.
        Turn(alice, bob, alice);
        Assert.Single(alice.Friends.All);
        Assert.Single(bob.Friends.All);
        alice.Friends.Remove(bob.Friends.MyCode);
        Turn(alice, bob);
        Assert.Empty(bob.Friends.All);
        Assert.False(bob.Friends.IsFriend(alice.Identity.PublicKey));
        // Et l'on peut redevenir amis.
        Assert.Null(alice.Friends.Request(bob.Friends.MyCode));
        Turn(alice, bob);
        Assert.Null(bob.Friends.Accept(alice.Friends.MyCode));
        Turn(bob, alice, bob);
        Assert.Single(alice.Friends.All);
        Assert.Single(bob.Friends.All);
    }

    [Fact]
    public void AnnulerUneDemandeLaFaitDisparaitre()
    {
        var (alice, bob) = (New("Alice"), New("Bob"));
        alice.Friends.Request(bob.Friends.MyCode);
        Turn(alice, bob);
        alice.Friends.Cancel(alice.Friends.Pending[0]);
        // La fiche n'est republiée qu'après un instant.
        Turn(alice, bob);
        Assert.Empty(bob.Friends.Incoming);
        Assert.NotNull(bob.Friends.Accept(alice.Friends.MyCode));
    }

    [Fact]
    public void LesDemandesRecuesSontBorneesEtVerifiees()
    {
        var bob = New("Bob");
        var crowd = Enumerable.Range(0, 30).Select(i => New("P" + i)).ToArray();
        foreach (var p in crowd) Assert.Null(p.Friends.Request(bob.Friends.MyCode));
        Turn(crowd);
        // Une fiche qui se fait passer pour un autre, et une fiche sans signature.
        var forged = new Dictionary<string, string>(_cloud.Lobbies["net-P0"].Card) { ["NAME"] = "Faux" };
        _cloud.Lobbies["voleur"] = new OnlineLobby("salon-voleur", "voleur", forged);
        _cloud.Lobbies["muet"] = new OnlineLobby("salon-muet", "muet",
            new Dictionary<string, string> { ["CODE"] = "ABCDEFGHJKMN", ["REQ" + bob.Friends.MyCode] = "1" });
        var announced = 0;
        bob.Friends.Requested += _ => announced++;
        Turn(bob);
        Assert.Equal(OnlineFriends.MaxIncoming, bob.Friends.Incoming.Count);
        Assert.Equal(OnlineFriends.MaxIncoming, announced);
        Assert.DoesNotContain(bob.Friends.Incoming, r => r.Name == "Faux" || r.Code == "ABCDEFGHJKMN");
        Assert.Empty(bob.Friends.All);
        // Et les nôtres aussi sont bornées (la fiche d'un salon n'a que 64 cases).
        var busy = New("Zoe");
        foreach (var p in crowd.Take(OnlineFriends.MaxPending)) Assert.Null(busy.Friends.Request(p.Friends.MyCode));
        Assert.NotNull(busy.Friends.Request(crowd[20].Friends.MyCode));
        Assert.InRange(busy.Friends.Card("z").Count, 1, 64);
    }

    [Fact]
    public void LInvitationSIgnoreEtRevientAvecUneNouvelle()
    {
        var (alice, bob) = (New("Alice"), New("Bob"));
        alice.Friends.Request(bob.Friends.MyCode);
        bob.Friends.Request(alice.Friends.MyCode);
        Turn(alice, bob, alice);
        var seen = Assert.Single(bob.Friends.All);
        alice.Friends.Open = true;
        alice.Friends.Invite(bob.Friends.MyCode);
        Turn(alice, bob);
        Assert.True(seen is { InvitesMe: true, Ignored: false, InGame: true });
        bob.Friends.Ignore(seen.Code);
        Turn(alice, bob);
        Assert.True(seen.Ignored);
        alice.Friends.Open = false;
        Turn(alice, bob);
        Assert.False(seen.Ignored);
        alice.Friends.InGame = true;
        Turn(alice, bob);
        Assert.True(seen is { Playing: false, InGame: true });
    }

    [Fact]
    public void LaPartieSArreteAHuitJoueurs()
    {
        using var host = new HostSession(new World(5), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        host.Trusted = _ => true;
        var net = new FakeOnline(_cloud, "h");
        host.Listen(new PeerHub(net, _ => true, Protocol.MaxFromGuest));
        var guests = new List<ClientSession>();
        ClientSession Join()
        {
            var id = guests.Count;
            var link = PeerHub.Connect(new FakeOnline(_cloud, "g" + id), "h", Protocol.MaxMessage);
            var guest = ClientSession.Over(link, "", "Invité " + id, Identity.Create());
            guests.Add(guest);
            for (var i = 0; i < 2000 && guest.Welcome is null && guest.Ended is null; i++)
            {
                host.Poll(0.3);
                foreach (var g in guests) g.Poll(0.3);
                Thread.Sleep(1);
            }
            return guest;
        }
        for (var i = 0; i < Protocol.MaxPlayers - 1; i++) Assert.Null(Join().Ended);
        Assert.Equal(7, host.GuestCount);
        var ninth = Join();
        Assert.Contains("complète (8 joueurs)", ninth.Ended);
        Assert.Equal(7, host.GuestCount);
        foreach (var guest in guests) guest.Dispose();
    }
}
