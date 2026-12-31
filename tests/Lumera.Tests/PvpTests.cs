using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public class PvpTests
{
    [Fact]
    public void LArmeLeDosEtLePavoisComptent()
    {
        var hand = Pvp.Damage(0, false, false);
        Assert.True(hand > 0 && Pvp.Damage(Arms.Masse, false, false) > hand);
        Assert.Equal(Pvp.Damage(Arms.Dague, false, false) * 3, Pvp.Damage(Arms.Dague, true, false), 6);
        Assert.Equal(Pvp.Damage(Arms.Masse, false, false) * (1 - Arms.ShieldBlock), Pvp.Damage(Arms.Masse, false, true), 6);
        // Même l'arme la plus forte ne met personne à terre en deux coups.
        Assert.All(Arms.All, a => Assert.True(Pvp.Damage(a.Item, false, false) * 2 < Vitals.Max));
    }

    [Fact]
    public void LeDosEstDerriere()
    {
        // Cap 0 : on regarde vers -Z.
        Assert.True(Pvp.Behind(0, 0, 0, 0, 3));
        Assert.False(Pvp.Behind(0, 0, 0, 0, -3));
    }

    [Fact]
    public void LesCoupsPassentParLHoteDansLesDeuxSens()
    {
        using var host = new HostSession(new World(5), "Aube", "ABCD2345", IPAddress.Loopback, 0);
        var connect = ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Brume");
        connect.Wait();
        using var guest = connect.Result;
        void Until(Func<bool> done)
        {
            for (var i = 0; i < 500 && !done(); i++)
            {
                host.Poll(0.3);
                guest.Poll(0.3);
                Thread.Sleep(10);
            }
            Assert.True(done());
        }
        Until(() => guest.Welcome is not null);
        guest.Attach(new World(5));
        Until(() => host.Others.Count == 1);
        var taken = new List<(int By, int Held)>();
        var given = new List<(int By, int Held)>();
        var seen = new List<int>();
        host.Struck += (by, held, _, _) => taken.Add((by, held));
        guest.Struck += (by, held, _, _) => given.Add((by, held));
        guest.Swung += seen.Add;
        host.LocalMove(0, 200, 0, 0);
        guest.LocalMove(2, 200, 0, 0);
        Until(() => Math.Abs(host.Others.Values.Single().X - 2) < 0.01);

        guest.Strike(0, Arms.Masse);
        Until(() => taken.Count == 1);
        Assert.Equal((guest.Me, Arms.Masse), taken[0]);

        host.Swing();
        host.Strike(guest.Me, 0);
        Until(() => given.Count == 1 && seen.Count == 1);
        Assert.Equal((0, 0), given[0]);

        // De trop loin, l'hôte ne transmet rien : le coup suivant, de près, est le seul reçu.
        guest.LocalMove(80, 200, 0, 0);
        Until(() => host.Others.Values.Single().X > 70);
        Thread.Sleep(1000);
        guest.Strike(0, Arms.Dague);
        guest.LocalMove(2, 200, 0, 0);
        Until(() => host.Others.Values.Single().X < 3);
        guest.Strike(0, Arms.Faux);
        Until(() => taken.Count == 2);
        Assert.Equal(Arms.Faux, taken[1].Held);
    }
}
