using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>Les parures portées : leur numéro, leur forme et leur passage entre amis.</summary>
[Collection("chronometre")]
public sealed class WardrobeTests
{
    [Fact]
    public void Each_outfit_fits_in_its_code()
    {
        foreach (var (_, worn) in Outfits.Sets) Assert.Equal(worn, Worn.From(worn.Code));
        var best = Worn.Of(Gear.Of([Items.CasqueEcaille, Items.CapeCarmine, Items.BottesCuir]));
        Assert.Equal(new Worn(3, 0, 0, 1, 4, 0), Worn.From(best.Code));
        // Un numéro fantaisiste est ramené dans les rangs connus.
        var wild = Worn.From(-1);
        Assert.Equal(new Worn(3, 3, 3, 4, 4, 4), wild);
    }

    [Fact]
    public void Every_piece_changes_the_model_and_the_cape_flies()
    {
        var bare = Creatures.Get(Species.Veilleur).Triangles.Count;
        foreach (var item in Gear.Families.Concat(Gear.Armors).SelectMany(f => f))
        {
            var model = Creatures.Dressed(0, Worn.Of(Gear.Of([item])));
            Assert.NotEqual(bare, model.Triangles.Count);
            Assert.All(model.Triangles, t => Assert.True(float.IsFinite(t.A.LengthSquared() + t.B.LengthSquared() + t.C.LengthSquared())));
            Assert.All(model.Triangles.Select(t => t.Limb).Distinct(), limb => Assert.True(model.Pivots.ContainsKey(limb)));
        }
        Assert.True(Creatures.Pose(Species.Veilleur, Limb.Tail, Anim.Fuite, 0).Pitch < Creatures.Pose(Species.Veilleur, Limb.Tail, Anim.Repos, 0).Pitch - 0.4f);
    }

    [Fact]
    public async Task Friends_see_what_each_one_wears()
    {
        using var host = new HostSession(new World(5), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        var mine = Outfits.Sets[0].Worn.Code;
        var theirs = Outfits.Sets[3].Worn.Code;
        host.SetWorn(mine);
        using var guest = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Ami");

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
        // Ce que l'hôte portait déjà à l'arrivée.
        Until(() => guest.Others.TryGetValue(0, out var h) && h.Worn == mine);
        guest.SetWorn(theirs);
        Until(() => host.Others.Values.Single().Worn == theirs);
        host.SetWorn(0);
        Until(() => guest.Others[0].Worn == 0);
    }
}
