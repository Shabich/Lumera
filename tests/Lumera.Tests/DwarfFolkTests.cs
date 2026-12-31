using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class CartTests
{
    private static (Dictionary<BlockPos, Block> Map, Func<BlockPos, Block?> At) Track(IEnumerable<(BlockPos, Block)> rails)
    {
        var map = rails.ToDictionary(r => r.Item1, r => r.Item2);
        return (map, p => map.TryGetValue(p, out var b) ? b : Block.Air);
    }

    [Fact]
    public void LeChariotRouleTourneEtSArreteAuBoutDeLaVoie()
    {
        // Vers l'est, puis un virage vers le nord, puis un butoir.
        var (_, at) = Track(
        [
            (new(0, 10, 0), Rails.Straight(1)), (new(1, 10, 0), Rails.Straight(1)), (new(2, 10, 0), Rails.Curve(3, 0)),
            (new(2, 10, -1), Rails.Straight(0)), (new(2, 10, -2), Rails.Stop(2)),
        ]);
        var carts = new Carts();
        var cart = carts.Place(at, new(0, 10, 0), -Math.PI / 2)!;
        Assert.Equal(1, cart.Way);
        Assert.True(carts.Board(cart.Id, 0));
        carts.Push(0, 1);
        for (var i = 0; i < 300; i++)
        {
            carts.Update(at, 1.0 / 60);
            var pose = CartMotion.Pose(at(cart.Cell)!.Value, cart.Cell, cart.Way, cart.T);
            // Jamais à côté de la voie.
            Assert.InRange(pose.X, 0, 3);
            Assert.InRange(pose.Z, -2, 1);
        }
        Assert.Equal(new BlockPos(2, 10, -1), cart.Cell);
        Assert.Equal(0, cart.Speed);
    }

    [Fact]
    public void EnPenteIlRedescend()
    {
        var (_, at) = Track(
        [
            (new(0, 10, 0), Rails.Straight(1)), (new(1, 10, 0), Rails.Slope(1)), (new(2, 11, 0), Rails.Straight(1)),
        ]);
        var cart = new Cart { Id = 1, Cell = new(1, 10, 0), Way = 1, T = 0.5 };
        for (var i = 0; i < 60; i++) CartMotion.Advance(at, cart, 1.0 / 60);
        // Parti sans élan vers le haut, il est revenu en bas, tourné vers l'ouest.
        Assert.Equal(new BlockPos(0, 10, 0), cart.Cell);
        Assert.Equal(3, cart.Way);
    }

    [Fact]
    public void UnSeulCavalierEtOnNeReprendQuUnChariotVide()
    {
        var (_, at) = Track([(new(0, 10, 0), Rails.Straight(1))]);
        var carts = new Carts();
        var cart = carts.Place(at, new(0, 10, 0), 0)!;
        Assert.Null(carts.Place(at, new(0, 10, 0), 0));
        Assert.True(carts.Board(cart.Id, 1));
        Assert.False(carts.Board(cart.Id, 2));
        Assert.False(carts.Remove(cart.Id));
        carts.Leave(1);
        Assert.True(carts.Remove(cart.Id));
        Assert.False(carts.Remove(cart.Id));
    }

    [Fact]
    public void LesChariotsDeLaCiteRestentSurLeursVoies()
    {
        var city = new TerrainGenerator(1, TerrainGenerator.DwarfRelief).NearestDwarfCity(1085, 762)!;
        var cells = city.Tracks.SelectMany(t => t.Cells).ToHashSet();
        var moved = new HashSet<(int, BlockPos)>();
        for (var time = 0.0; time < 200; time += 0.7)
            foreach (var (cart, rail) in CityCarts.All(city, time))
            {
                Assert.True(cart.Id < 0);
                Assert.Contains(cart.Cell, cells);
                Assert.True(Rails.IsTrack(rail));
                Assert.Contains(Rails.Ends(rail), e => e.Way == cart.Way);
                moved.Add((cart.Id, cart.Cell));
            }
        // Ils roulent vraiment.
        Assert.True(moved.Count > 200, $"{moved.Count}");
    }

    [Fact]
    public async Task UnInvitePoseMonteEtReprendSansRienDoubler()
    {
        var rail = new BlockPos(1, 300, 2);
        var host = new World(3);
        host.Place(rail, Rails.Straight(1));
        using var server = new HostSession(host, "Aube", "ABCD2345", IPAddress.Loopback, 0) { Carts = new Carts() };
        server.LocalMove(0.5, 300, 0.5, 0);
        using var client = await ClientSession.ConnectAsync("127.0.0.1", server.Port, "ABCD2345", "Brume");
        var seen = new Carts();
        client.Carts = seen;
        var given = 0;
        client.Received += (item, count, _, _) => { if (item == Items.Chariot) given += count; };
        var guest = new World(3);
        void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "délai dépassé " + client.Ended);
                server.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
        }
        Until(() => client.Welcome is not null);
        client.Attach(guest);
        client.LocalMove(0.5, 300, 0.5, 0);
        Until(() => guest.Peek(rail) is { } b && Rails.IsTrack(b));

        client.PlaceCart(rail, 0);
        Until(() => seen.All.Count == 1);
        var id = seen.All[0].Id;
        // Une deuxième pose au même endroit est refusée : l'objet revient.
        client.PlaceCart(rail, 0);
        Until(() => given == 1);
        client.BoardCart(id);
        Until(() => server.Carts!.Find(id)!.Rider == client.Me);
        client.LeaveCart();
        client.TakeCart(id);
        client.TakeCart(id);
        Until(() => seen.All.Count == 0 && given >= 2);
        for (var i = 0; i < 100; i++) { server.Poll(0.3); client.Poll(0.3); Thread.Sleep(2); }
        Assert.Equal(2, given);
        Assert.Empty(server.Carts!.All);
    }
}

public sealed class BarterTests
{
    private static readonly Ware Coal = Barter.Wares(DwarfGoods.Minerais)[0];

    [Fact]
    public void LePrixDemandeConclutEtUneOffreRaisonnableAmeneUneContreOffre()
    {
        var barter = new Barter();
        var asked = barter.Asked(0, DwarfGoods.Minerais, Coal, Items.Cuir, 0, 0);
        Assert.Equal(Verdict.Conclu, barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, asked, 0, 0).Verdict);
        var counter = barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, (int)Math.Ceiling(asked * 0.65), 0, 0);
        Assert.Equal(Verdict.ContreOffre, counter.Verdict);
        Assert.InRange(counter.Count, (int)Math.Ceiling(asked * 0.65), asked + 1);
        // La contre-offre acceptée conclut.
        Assert.Equal(Verdict.Conclu, barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, counter.Count, 0, 0).Verdict);
    }

    [Fact]
    public void AForceDInsulterLeMarchandBoude()
    {
        var barter = new Barter();
        Answer last = default;
        for (var i = 0; i < 4; i++) last = barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, 0, 0, 0);
        Assert.Equal(Verdict.Boude, last.Verdict);
        Assert.Equal(Verdict.Boude, barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, 99, 0, 10).Verdict);
        Assert.Equal(Verdict.Conclu, barter.Offer(0, DwarfGoods.Minerais, Coal, Items.Cuir, 99, 0, 600).Verdict);
    }

    [Fact]
    public void LesBellesPiecesDemandentDeLaRenommee()
    {
        var barter = new Barter();
        var pick = Barter.Wares(DwarfGoods.Outils).Single(w => w.Item == Items.PiocheRunique);
        Assert.Equal(Verdict.Refus, barter.Offer(0, DwarfGoods.Outils, pick, (int)Block.FilonOr, 60, 0, 0).Verdict);
        Assert.Equal(Verdict.Conclu, barter.Offer(0, DwarfGoods.Outils, pick, (int)Block.FilonOr, 60, 15, 0).Verdict);
    }

    [Fact]
    public void ChaqueArticleSePaieEtExiste()
    {
        var barter = new Barter();
        foreach (var goods in (DwarfGoods[])[DwarfGoods.Minerais, DwarfGoods.Outils, DwarfGoods.Lampes, DwarfGoods.Vivres])
        foreach (var ware in Barter.Wares(goods))
        {
            Assert.True(Items.IsKnown(ware.Item));
            foreach (var pay in Barter.Payments(goods, ware.Item))
            {
                Assert.True(Items.IsKnown(pay));
                Assert.InRange(barter.Asked(0, goods, ware, pay, 0, 123), 1, 999);
            }
        }
    }

    [Fact]
    public void LaRenommeeSeGardeAvecLeSac()
    {
        var bag = new Bag { Renown = 7 };
        var other = new Bag();
        other.Load(bag.Save());
        Assert.Equal(7, other.Renown);
    }
}

public sealed class DwarfFolkTests
{
    private static readonly TerrainGenerator Terrain = new(1, TerrainGenerator.DwarfRelief);

    [Fact]
    public void LaCiteSePeupleSansDepasserLeNombrePrevuEtOnNePeutPasLesFrapper()
    {
        var folder = Path.Combine(Path.GetTempPath(), "lumera-nains-" + Guid.NewGuid().ToString("N"));
        var world = new World(1, WorldStorage.OpenOrCreate(folder, 1));
        var city = world.Generator.NearestDwarfCity(1085, 762)!;
        for (var cx = -5; cx <= 5; cx++)
        for (var cz = -5; cz <= 5; cz++)
            world.GetOrCreate(new(ChunkPos.Of(city.X, city.Z).X + cx, ChunkPos.Of(city.X, city.Z).Z + cz));
        var life = new Wildlife(new Random(1));
        var visitor = new Presence(0, city.X - 14, city.Floor + 1, city.Z - 6, 0);
        for (var i = 0; i < 900; i++) life.Update(world, [visitor], false, 1.0 / 30);
        var dwarves = life.All.Where(c => c.Species == Species.Martelin).ToList();
        Assert.InRange(dwarves.Count, 6, Wildlife.MaxDwarvesNear);
        // Il y a au moins un marchand, et son numéro dit ce qu'il vend.
        Assert.Contains(dwarves, d => Martelins.GoodsOf(Creatures.LookOf(Species.Martelin, d.Id)) != DwarfGoods.Aucun);
        Assert.All(dwarves, d => Assert.False(Wildlife.CanBeStruck(d)));
        var one = dwarves[0];
        life.Interact(one.Id, Wildlife.Strike(Items.EpeeLunargent), visitor);
        Assert.Contains(one, life.All);
        Directory.Delete(folder, true);
    }

    [Fact]
    public void TreizeApparencesDifferentes()
    {
        var seen = new HashSet<string>();
        for (var look = 0; look < Martelins.Looks; look++)
        {
            var model = Creatures.Get(Species.Martelin, look);
            Assert.True(model.Triangles.Count > 100);
            Assert.True(seen.Add(string.Join(",", model.Triangles.Select(t => t.Color).Distinct().Order()) + model.Triangles.Count));
        }
    }

    [Fact]
    public void LeCoupDePiochePorteUneFoisParGeste()
    {
        var struck = 0;
        for (var i = 0; i < 1300; i++)
            if (Martelins.Struck(i * 0.01, (i + 1) * 0.01)) struck++;
        Assert.Equal(10, struck);
    }
}
