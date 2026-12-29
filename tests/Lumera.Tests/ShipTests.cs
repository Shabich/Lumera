using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class ShipTests
{
    private static List<Ship> Fleet(TerrainGenerator g) => g.ShipsAround(0, 0, 14).ToList();

    [Fact]
    public void LesTroisSortesDeNaviresVoguentEnMer()
    {
        var g = new World(1, null).Generator;
        var fleet = Fleet(g);
        foreach (var kind in Enum.GetValues<ShipKind>()) Assert.Contains(fleet, s => s.Kind == kind);
        Assert.All(fleet, s => Assert.True(g.HeightAt(s.X, s.Z) < WorldConst.SeaLevel - 4));
        Assert.All(fleet, s => Assert.False(g.StackNear(s.X, s.Z)));
        Assert.All(fleet.Where(s => s.Kind == ShipKind.Pirate), s => Assert.True((long)s.X * s.X + (long)s.Z * s.Z >= 300 * 300));
    }

    [Fact]
    public void LEquipageATerreFermeSousLesPiedsEtDeLaPlace()
    {
        var world = new World(1, null);
        foreach (var kind in new[] { ShipKind.Marchand, ShipKind.Peche })
        {
            var ship = Fleet(world.Generator).First(s => s.Kind == kind);
            var near = ChunkPos.Of(ship.X, ship.Z);
            for (var cz = -2; cz <= 2; cz++)
            for (var cx = -2; cx <= 2; cx++) world.GetOrCreate(new ChunkPos(near.X + cx, near.Z + cz));
            Assert.All(ship.Crew, n =>
            {
                Assert.True(Blocks.IsSolid(world.GetBlock(new BlockPos(n.X, n.Y, n.Z))), $"{kind} pont {n}");
                Assert.Equal(Block.Air, world.GetBlock(new BlockPos(n.X, n.Y + 1, n.Z)));
                Assert.Equal(Block.Air, world.GetBlock(new BlockPos(n.X, n.Y + 2, n.Z)));
            });
            var wildlife = new Wildlife(new Random(4));
            var player = new Presence(0, ship.X + 0.5, Ship.Deck + 1, ship.Z + 0.5, 0);
            for (var i = 0; i < 60; i++) wildlife.Update(world, [player], false, 0.1);
            var crew = kind == ShipKind.Peche ? Species.Neli : Species.Kitsa;
            Assert.Equal(ship.Crew.Count, wildlife.All.Count(c => c.Species == crew && Math.Abs(c.X - ship.X) <= ship.Half && Math.Abs(c.Z - ship.Z) <= ship.Beam));
        }
    }

    [Fact]
    public void LesEcumeursGardentLeurPontEtNeReviennentPasUneFoisVaincus()
    {
        var world = new World(1, null);
        var ship = Fleet(world.Generator).First(s => s.Kind == ShipKind.Pirate);
        var near = ChunkPos.Of(ship.X, ship.Z);
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++) world.GetOrCreate(new ChunkPos(near.X + cx, near.Z + cz));
        var chest = new BlockPos(ship.X - ship.Half + 2, Ship.Deck + 1, ship.Z - 1);
        Assert.Equal(Block.Coffre, world.GetBlock(chest));
        Assert.Contains(world.ChestAt(chest)!, s => s?.Item == Items.Rappel);
        var wildlife = new Wildlife(new Random(5));
        var player = new Presence(0, ship.X + 0.5, Ship.Deck + 1, ship.Z + 0.5, 0);
        var attacked = false;
        for (var i = 0; i < 150; i++)
        {
            wildlife.Update(world, [player], false, 0.1);
            attacked |= wildlife.All.Any(c => Wildlife.Assails(c, player.X, player.Y, player.Z, out _));
        }
        var pirates = wildlife.All.Where(c => Wildlife.IsPirate(c.Species)).ToList();
        Assert.Equal(4, pirates.Count);
        Assert.True(attacked);
        Assert.All(pirates, c => Assert.True(world.Generator.ShipAt(c.X, c.Z) is not null && c.Y >= Ship.Deck));
        foreach (var pirate in pirates)
            for (var i = 0; i < 40; i++) wildlife.Interact(pirate.Id, Wildlife.Strike(0));
        wildlife.Update(world, [player], false, 0.1);
        Assert.DoesNotContain(wildlife.All, c => Wildlife.IsPirate(c.Species));
    }

    [Fact]
    public void LesEchangesABordNeDonnentQueDesObjetsConnus()
    {
        foreach (var kind in new[] { ShipKind.Marchand, ShipKind.Peche })
        foreach (var job in Enum.GetValues<Job>())
        {
            var offers = Ship.Offers(kind, job);
            Assert.NotEmpty(offers);
            Assert.All(offers, o => Assert.True(Items.IsKnown(o.Result) && o.Needs.All(n => Items.IsKnown(n.Item))));
        }
    }
}
