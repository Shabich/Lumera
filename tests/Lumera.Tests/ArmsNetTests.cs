using System.Net;
using System.Numerics;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>Un tir et une posture d'invité, vus de l'hôte et des deux côtés.</summary>
[Collection("chronometre")]
public sealed class ArmsNetTests
{
    [Fact]
    public async Task A_guest_shoots_and_sees_the_arrow_the_host_flies()
    {
        using var host = new HostSession(new World(5), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        using var guest = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Ami");
            var life = new Wildlife(new Random(1));
        host.Fire = (v, weapon, aim, charge, enchant) => life.Fire(new Presence(v.Id, v.X, v.Y, v.Z, v.Held), weapon, aim, charge, enchant);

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
        guest.Shoot(Arms.Arc, -Vector3.UnitZ, 1, 0);
        Until(() => life.Shots.Count == 1);
        host.ShareShots(life.Shots);
        Until(() => guest.Shots.Count == 1);
        Assert.Equal(guest.Me, guest.Shots[0].Owner);
        Assert.Equal(Arms.Arc, guest.Shots[0].Weapon);
        guest.SetStance(2);
        Until(() => host.Others.Values.Single().Stance == 2);
    }
}
