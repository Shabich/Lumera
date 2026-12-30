using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class ShipTests
{
    private static List<Ship> Fleet(TerrainGenerator g) => g.ShipsAround(0, 0, 14).ToList();

    private static void Load(World world, Ship ship)
    {
        var near = ChunkPos.Of(ship.X, ship.Z);
        for (var cz = -4; cz <= 4; cz++)
        for (var cx = -4; cx <= 4; cx++) world.GetOrCreate(new ChunkPos(near.X + cx, near.Z + cz));
    }

    private static Presence Beside(World world, Ship ship)
    {
        var pose = ship.PoseAt(world.SailTime);
        return new Presence(0, pose.X, Ship.Deck + 1, pose.Z, 0);
    }

    [Fact]
    public void LesTroisSortesDeNaviresVoguentEnMer()
    {
        var fleet = Fleet(new World(1, null).Generator);
        foreach (var kind in Enum.GetValues<ShipKind>()) Assert.Contains(fleet, s => s.Kind == kind);
        Assert.All(fleet.Where(s => s.Kind == ShipKind.Pirate), s => Assert.True((long)s.X * s.X + (long)s.Z * s.Z >= 300 * 300));
    }

    [Fact]
    public void LaRouteEstLaMemePourTousEtSansSaut()
    {
        var ships = Fleet(new World(1, null).Generator);
        var again = Fleet(new World(1, null).Generator);
        Assert.Equal(ships, again);
        foreach (var ship in ships.Take(12))
        for (var t = 0.0; t < 400; t += 0.5)
        {
            var (a, b) = (ship.PoseAt(t), ship.PoseAt(t + 0.1));
            Assert.Equal(a, again.First(s => s == ship).PoseAt(t));
            Assert.InRange(Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)), 0.01, 0.5);
            Assert.InRange(Math.Abs(Math.IEEERemainder(b.Heading - a.Heading, Math.Tau)), 0, 0.05);
        }
    }

    [Fact]
    public void LaCoqueNeTraverseNiTerreNiRocher()
    {
        var world = new World(1, null);
        foreach (var ship in Fleet(world.Generator).Take(4))
        {
            Load(world, ship);
            var lap = Math.PI * (ship.RouteX + ship.RouteZ) / ship.Speed;
            for (var i = 0; i < 90; i++)
            {
                var pose = ship.PoseAt(lap * i / 90);
                for (var u = -ship.Half; u <= ship.Half + 4; u += 2)
                for (var v = -ship.Beam; v <= ship.Beam; v += 2)
                {
                    var (x, z) = pose.World(u + 0.5, v + 0.5);
                    int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z);
                    for (var y = Ship.Deck - 4; y <= WorldConst.SeaLevel; y++)
                        Assert.False(Blocks.IsSolid(world.GetBlock(new BlockPos(bx, y, bz))), $"{ship} fond {bx},{y},{bz}");
                    for (var y = Ship.Deck; y <= ShipHull.MaxY; y++)
                        Assert.Equal(Block.Air, world.GetBlock(new BlockPos(bx, y, bz)));
                }
            }
        }
    }

    [Fact]
    public void ChaqueNavireADesTrianglesPresDeSonCentre()
    {
        var fleet = Fleet(new World(1, null).Generator);
        foreach (var kind in Enum.GetValues<ShipKind>())
        {
            var ship = fleet.First(s => s.Kind == kind);
            var points = ShipHull.Of(ship).Meshes()
                .SelectMany(p => p.Solid.Positions.Select(q => (X: q.X + p.U, Y: q.Y + p.Y, Z: q.Z + p.V))).ToList();
            Assert.True(points.Count > 1000);
            Assert.All(points, q => Assert.True(q.X >= ShipHull.MinU && q.X <= ShipHull.MaxU + 2 && Math.Abs(q.Z) <= ShipHull.MaxV + 1 && q.Y > Ship.Deck - 6));
        }
    }

    [Fact]
    public void LEquipageResteSurLePontPendantLeVoyage()
    {
        var world = new World(1, null);
        foreach (var kind in new[] { ShipKind.Marchand, ShipKind.Peche })
        {
            var ship = Fleet(world.Generator).First(s => s.Kind == kind);
            Load(world, ship);
            var hull = ShipHull.Of(ship);
            Assert.All(ship.Crew, n =>
            {
                Assert.True(Blocks.IsSolid(hull.Get(n.X, n.Y, n.Z)), $"{kind} pont {n}");
                Assert.Equal(Block.Air, hull.Get(n.X, n.Y + 1, n.Z));
                Assert.Equal(Block.Air, hull.Get(n.X, n.Y + 2, n.Z));
            });
            var wildlife = new Wildlife(new Random(4));
            for (var i = 0; i < 300; i++)
            {
                wildlife.Update(world, [Beside(world, ship)], false, 0.1);
                world.SailTime += 0.1;
            }
            var crew = wildlife.All.Where(c => c.Aboard == ship).ToList();
            Assert.Equal(ship.Crew.Count, crew.Count);
            // Après la dernière image, le temps a encore avancé d'un dixième.
            var pose = ship.PoseAt(world.SailTime - 0.1);
            Assert.All(crew, c =>
            {
                var (u, v) = pose.Local(c.X, c.Z);
                Assert.True(Blocks.IsSolid(hull.Get((int)Math.Floor(u), Ship.Deck, (int)Math.Floor(v))));
                Assert.Equal(Ship.Deck + 1, c.Y);
            });
        }
    }

    [Fact]
    public void LePontEmporteCeluiQuiSyTient()
    {
        var world = new World(1, null);
        var ship = Fleet(world.Generator).First(s => s.Kind == ShipKind.Marchand);
        Load(world, ship);
        var deck = new ShipDeck();
        var body = new PlayerBody();
        var (x, z) = ship.PoseAt(0).World(3.5, 0.5);
        (body.X, body.Y, body.Z) = (x, Ship.Deck + 1.2, z);
        void Sail(int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                world.SailTime += 1.0 / 60;
                deck.Step(world, body, default, 1.0 / 60);
            }
        }
        // Le temps de retomber sur le pont.
        Sail(60);
        var (u0, v0) = ship.PoseAt(world.SailTime).Local(body.X, body.Z);
        Sail(1200);
        Assert.Equal(ship, deck.Aboard);
        var (u, v) = ship.PoseAt(world.SailTime).Local(body.X, body.Z);
        Assert.Equal(u0, u, 2);
        Assert.Equal(v0, v, 2);
        Assert.Equal(Ship.Deck + 1, body.Y, 2);
        Assert.True(Math.Abs(body.X - x) + Math.Abs(body.Z - z) > 10);
    }

    [Fact]
    public void LeCoffreDesEcumeursSeViseABordEtSuitLeNavire()
    {
        var world = new World(1, null);
        var ship = Fleet(world.Generator).First(s => s.Kind == ShipKind.Pirate);
        Load(world, ship);
        Assert.Contains(world.ChestAt(ship.Strongbox)!, s => s?.Item == Items.Rappel);
        world.SailTime = 50;
        var spot = world.ChestSpot(ship.Strongbox);
        var pose = ship.PoseAt(50);
        var (dx, dz) = pose.Turn(1, 0);
        var aim = world.AimAtShip(spot.X + dx * 1.5, spot.Y, spot.Z + dz * 1.5, new((float)-dx, 0, (float)-dz), 5);
        Assert.Equal(Block.Coffre, aim!.Value.Block);
        // La distance sert à ne rien toucher au-delà de la coque ; la caméra, elle, lit le bloc en ce point.
        Assert.InRange(aim.Value.Distance, 0.5f, 1.5f);
        Assert.Equal(Block.Coffre, world.PeekAt(spot.X, spot.Y, spot.Z));
    }

    [Fact]
    public void LesEcumeursGardentLeurPontEtNeReviennentPasUneFoisVaincus()
    {
        var world = new World(1, null);
        var ship = Fleet(world.Generator).First(s => s.Kind == ShipKind.Pirate);
        Load(world, ship);
        var wildlife = new Wildlife(new Random(5));
        var attacked = false;
        for (var i = 0; i < 150; i++)
        {
            var player = Beside(world, ship);
            wildlife.Update(world, [player], false, 0.1);
            world.SailTime += 0.1;
            attacked |= wildlife.All.Any(c => Wildlife.Assails(c, player.X, player.Y, player.Z, out _));
        }
        var pirates = wildlife.All.Where(c => Wildlife.IsPirate(c.Species)).ToList();
        Assert.Equal(4, pirates.Count);
        Assert.True(attacked);
        foreach (var pirate in pirates)
            for (var i = 0; i < 40; i++) wildlife.Interact(pirate.Id, Wildlife.Strike(0));
        for (var i = 0; i < 30; i++) wildlife.Update(world, [Beside(world, ship)], false, 0.1);
        Assert.DoesNotContain(wildlife.All, c => Wildlife.IsPirate(c.Species));
    }

    [Fact]
    public void LesEcumeursDuNavireVoisinNeBloquentPasLeButin()
    {
        var world = new World(1, null) { SailTime = 50 };
        var pirates = Fleet(world.Generator).Where(s => s.Kind == ShipKind.Pirate).Take(2).ToList();
        var pose = pirates[0].PoseAt(world.SailTime);
        Creature[] on = [new Creature { Id = 1, Species = Species.Ecumeur, X = pose.X, Y = Ship.Deck + 1, Z = pose.Z }];
        Assert.True(world.PiratesAboard(pirates[0], on));
        Assert.False(world.PiratesAboard(pirates[1], on));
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

    private static (World World, Ship Ship) Aboard(bool loaded = true)
    {
        var world = new World(1, null) { SailTime = 37 };
        var ship = Fleet(world.Generator).First(s => s.Kind == ShipKind.Marchand);
        if (loaded) Load(world, ship);
        return (world, ship);
    }

    private static PlayerBody OnDeck(World world, Ship ship, double u, double v)
    {
        var body = new PlayerBody();
        (body.X, body.Z) = ship.PoseAt(world.SailTime).World(u, v);
        body.Y = Ship.Deck + 1;
        return body;
    }

    private static void Sail(World world, ShipDeck deck, PlayerBody body, int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            world.SailTime += 1.0 / 60;
            deck.Step(world, body, default, 1.0 / 60);
        }
    }

    [Fact]
    public void AuRechargementLeNavireNeFilePasPendantQueLeMondeArrive()
    {
        var (world, ship) = Aboard(loaded: false);
        var deck = new ShipDeck();
        var body = OnDeck(world, ship, 3.5, 2.5);
        body.Cradle();
        // Cinq secondes sans aucun chunk, puis le monde arrive.
        Sail(world, deck, body, 300);
        Load(world, ship);
        Sail(world, deck, body, 120);
        var (u, v) = ship.PoseAt(world.SailTime).Local(body.X, body.Z);
        Assert.Equal(3.5, u, 1);
        Assert.Equal(2.5, v, 1);
        Assert.Equal(Ship.Deck + 1, body.Y, 2);
    }

    [Fact]
    public void UnReculContreLeChateauNeHissePasSurLeToit()
    {
        var (world, ship) = Aboard();
        var deck = new ShipDeck();
        // Contre la cloison avant de la cabine arrière, à côté de la porte.
        var body = OnDeck(world, ship, -ship.Half + 6.5, 2.5);
        Sail(world, deck, body, 60);
        for (var i = 0; i < 120; i++)
        {
            var (dx, dz) = ship.PoseAt(world.SailTime).Turn(-1, 0);
            body.Shove(world.PeekAfloat, dx * 0.05, dz * 0.05);
            Sail(world, deck, body, 1);
            Assert.Equal(Ship.Deck + 1, body.Y, 2);
        }
        var (u, _) = ship.PoseAt(world.SailTime).Local(body.X, body.Z);
        Assert.Equal(-ship.Half + 6.3, u, 1);
    }

    [Fact]
    public void UneMontureVolanteQuiQuitteLePontNEstPlusEmportee()
    {
        var (world, ship) = Aboard();
        var deck = new ShipDeck();
        var body = OnDeck(world, ship, 3.5, 2.5);
        Sail(world, deck, body, 60);
        body.Mount = Species.FeeDragon;
        for (var i = 0; i < 30; i++)
        {
            world.SailTime += 1.0 / 60;
            deck.Step(world, body, new MoveInput(0, 0, true, false, false), 1.0 / 60);
        }
        Assert.Null(deck.Aboard);
    }

    [Fact]
    public void LeCompagnonPoseSurLePontVoyageAvecLeNavire()
    {
        var (world, ship) = Aboard();
        var walker = new CompanionWalker(new Random(1));
        var (x, z) = ship.PoseAt(world.SailTime).World(3.5, 2.5);
        walker.Leave(Species.Drake, x, Ship.Deck + 1, z, 0);
        var since = world.SailTime;
        world.SailTime += 30;
        Assert.True(world.CarryAboard(walker.Body, since));
        var (u, v) = ship.PoseAt(world.SailTime).Local(walker.Body.X, walker.Body.Z);
        Assert.Equal(3.5, u, 6);
        Assert.Equal(2.5, v, 6);
    }
}
