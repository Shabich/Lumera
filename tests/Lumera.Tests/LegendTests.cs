using System.Numerics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Les quatre légendaires : leur taille, leur dos, leur antre, leur combat, leur capture et leur monte.</summary>
public sealed class LegendTests(ITestOutputHelper output) : IDisposable
{
    private const long Seed = 2026;
    private const int Ground = 300;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lumera-legendes-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    public static IEnumerable<object[]> All =>
        new[] { Species.FeeDragonAncestrale, Species.DrakeAncestral, Species.BasilicAncestral, Species.OrqueAncestrale }.Select(s => new object[] { s });

    private static Creature Beast(Species s, float wake = 0) =>
        new() { Id = 7, Species = s, X = 0, Y = Ground, Z = 0, Anim = wake > 0 ? Anim.Repos : Anim.Sommeil, Wake = wake };

    private static Block? Flat(BlockPos p) => p.Y < Ground ? Block.Pierre : Block.Air;

    private static void Frame(GiantDeck deck, PlayerBody body, Creature beast, MoveInput input)
    {
        deck.Carry(body, [beast], Flat);
        body.Step(Flat, input, 1 / 60.0);
        deck.Settle(body, [beast], Flat);
    }

    private static void Walk(GiantDeck deck, PlayerBody body, Creature beast, double x, double z, int frames = 900)
    {
        for (var i = 0; i < frames; i++)
        {
            double dx = beast.X + x - body.X, dz = beast.Z + z - body.Z, length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 0.3) return;
            Frame(deck, body, beast, new MoveInput((float)(dx / length), (float)(dz / length), false, false, false));
        }
    }

    [Theory, MemberData(nameof(All))]
    public void EllesSontImmensesDessineesEtAnimees(Species species)
    {
        var model = Creatures.Get(species);
        Assert.Equal(species, model.Species);
        var points = model.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
        var size = points.Aggregate(Vector3.Max) - points.Aggregate(Vector3.Min);
        output.WriteLine($"{model.Name} : {model.Triangles.Count} triangles, {size}");
        Assert.InRange(model.Triangles.Count, 3_000, 80_000);
        // Quatre à cinq fois le basilic, en longueur.
        var basilisk = Creatures.Get(Species.Basilic).Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
        var small = basilisk.Aggregate(Vector3.Max) - basilisk.Aggregate(Vector3.Min);
        Assert.InRange(size.Z / small.Z, 4f, 6.2f);
        foreach (var limb in model.Triangles.Select(t => t.Limb).Distinct())
            Assert.True(model.Pivots.ContainsKey(limb), $"{model.Name} {limb}");
        Assert.True(CreatureSheet.Of(species).Health > 100);
        // Le réveil se suit en trois temps.
        Assert.Equal(1, Creatures.EyesOpen(0.3f));
        Assert.Equal(0, Creatures.Risen(0.3f));
        Assert.True(Creatures.LegendLift(species, Anim.Repos, 0, 1) > Creatures.LegendLift(species, Anim.Sommeil, 0, 0) + 1);
    }

    [Theory, MemberData(nameof(All))]
    public void EndormieOnMonteParLaQueueEtOnSePromeneSurSonDos(Species species)
    {
        var beast = Beast(species);
        var time = 0.0;
        var deck = new GiantDeck { Time = _ => time };
        var body = new PlayerBody { X = 0, Y = Ground, Z = 17 };
        foreach (var z in new[] { 14.0, 11, 8, 5, LegendSeats.Strike, LegendSeats.Link, LegendSeats.Pilot })
        {
            Walk(deck, body, beast, 0, z);
            Assert.True(Math.Abs(body.Z - z) < 0.8, $"{species} : bloqué en {body.X:0.0} {body.Y - Ground:0.0} {body.Z:0.0}, vers {z}");
            time += 0.7;
        }
        var top = Creatures.LegendBack - Creatures.LegendDrop(species);
        Assert.InRange(body.Y - Ground, top - 0.3, top + 0.3);
        Assert.Equal(beast.Id, deck.Riding);
        Assert.False(GiantDeck.Inside(new((float)body.X, (float)body.Y - Ground + 0.05f, (float)body.Z), time, species, Anim.Sommeil));
    }

    [Theory, MemberData(nameof(All))]
    public void ElleSeRedresseSansEjecterPuisSeRecouche(Species species)
    {
        var beast = Beast(species);
        var time = 0.0;
        var deck = new GiantDeck { Time = _ => time };
        var top = Creatures.LegendBack - Creatures.LegendDrop(species);
        var places = new[] { LegendSeats.Pilot, LegendSeats.Link, LegendSeats.Strike, -1.5f }
            .Select(z => new PlayerBody { X = 0.8, Y = Ground + top + 0.3, Z = z }).ToArray();
        var decks = places.Select(_ => new GiantDeck { Time = _ => time }).ToArray();
        var last = places.Select(p => p.Y).ToArray();
        for (var i = 0; i < 60 * 20; i++)
        {
            time = i / 60.0;
            beast.Wake = Math.Clamp(i < 60 * 10 ? (i - 60) / 360f : 1 - (i - 600) / 300f, 0, 1);
            beast.Anim = beast.Wake > 0 ? Anim.Repos : Anim.Sommeil;
            for (var k = 0; k < places.Length; k++)
            {
                Frame(decks[k], places[k], beast, default);
                if (i > 45)
                {
                    Assert.Equal(beast.Id, decks[k].Riding);
                    Assert.True(Math.Abs(places[k].Y - last[k]) < 0.25, $"{species} : saut de {places[k].Y - last[k]:0.00} à {time:0.0} s");
                    Assert.True(Math.Abs(places[k].X - 0.8) < 1.5, $"{species} : poussé en {places[k].X:0.00}");
                }
                last[k] = places[k].Y;
            }
        }
    }

    private World Open() => new(Seed, WorldStorage.OpenOrCreate(Path.Combine(_folder, Guid.NewGuid().ToString("N")), Seed, newRelief: TerrainGenerator.LairRelief));

    private (World World, Lair Lair) At(Species species)
    {
        var world = Open();
        var lair = world.Generator.LegendLairs.Single(l => l.Boss == species);
        var around = new List<ChunkPos>();
        for (var j = -5; j <= 5; j++)
        for (var i = -5; i <= 5; i++) around.Add(new ChunkPos((lair.X >> 4) + i, (lair.Z >> 4) + j));
        foreach (var chunk in around.AsParallel().Select(world.Generator.Generate).ToList()) world.Insert(chunk);
        return (world, lair);
    }

    [Theory]
    [InlineData(1), InlineData(42), InlineData(2026), InlineData(123456)]
    public void ChaqueMondeAQuatreAntresLegendaires(long seed)
    {
        var generator = new TerrainGenerator(seed, TerrainGenerator.LairRelief);
        var lairs = generator.LegendLairs;
        Assert.Equal(All.Select(a => (Species)a[0]), lairs.Select(l => l.Boss));
        foreach (var l in lairs) output.WriteLine($"{seed} {l.Name} {l.X};{l.Ground};{l.Z}");
        Assert.Empty(new TerrainGenerator(seed, TerrainGenerator.LairRelief - 1).LegendLairs);
    }

    private static Presence Near(Lair lair, int id, double dx, double dy, double dz, float yaw = 0)
    {
        var (x, y, z) = Wildlife.LegendRest(lair);
        return new Presence(id, x + dx, y + dy, z + dz, 0, yaw);
    }

    [Theory, MemberData(nameof(All))]
    public void OnNeLaReveillePasSansArmeEtVaincueElleSeCapture(Species species)
    {
        var (world, lair) = At(species);
        var clock = 1000L;
        var quorum = (Online: 1, Members: 3);
        var life = new Wildlife(new Random(4), clock: () => clock) { Quorum = () => quorum };
        var onBack = Near(lair, 0, 0, Creatures.LegendBack - Creatures.LegendDrop(species), 0);
        for (var i = 0; i < 100; i++) life.Update(world, [onBack], false, 0.1);
        var beast = Assert.Single(life.All, c => c.Species == species);
        Assert.Equal(Anim.Sommeil, beast.Anim);
        Assert.Equal(0, beast.Wake);
        // La main et la pioche ne la défient pas.
        life.Interact(beast.Id, Wildlife.Strike(0), onBack);
        life.Interact(beast.Id, Wildlife.Strike(Items.PiochePierre), onBack);
        Assert.Equal(1, beast.Vigor);
        // Un coup d'épée, si : elle s'éveille puis se bat.
        var fighter = Near(lair, 0, 12, 0, 0);
        life.Interact(beast.Id, Wildlife.Strike(Items.EpeeLunargent), fighter);
        var seen = new HashSet<Anim>();
        for (var i = 0; i < 700; i++)
        {
            life.Update(world, [fighter], false, 0.1);
            seen.Add(beast.Anim);
        }
        Assert.Equal(1, beast.Wake);
        Assert.Contains(Anim.Fuite, seen);
        for (var i = 0; i < 2000 && beast.Legend == LegendState.Intact; i++) life.Interact(beast.Id, Wildlife.Strike(Items.EpeeLunargent), fighter);
        Assert.Equal(LegendState.Defeated, beast.Legend);
        for (var i = 0; i < 300; i++) life.Update(world, [fighter], false, 0.1);
        Assert.Contains(beast, life.All);
        Assert.Equal(Anim.Sommeil, beast.Anim);

        // Un joueur sur trois membres : pas assez. Deux sur trois : elle appartient au monde.
        Assert.Contains("la moitié", life.Interact(beast.Id, 0, fighter).Message);
        Assert.Equal(LegendState.Defeated, life.Legends.State(species));
        quorum = (2, 3);
        life.Interact(beast.Id, 0, fighter);
        Assert.Equal(LegendState.Captured, life.Legends.State(species));
    }

    [Theory, MemberData(nameof(All))]
    public void CaptureeIlFautEtreDeuxASesPlacesPourLaMonter(Species species)
    {
        var (world, lair) = At(species);
        var clock = 1000L;
        var life = new Wildlife(new Random(4), clock: () => clock);
        var (x, y, z) = Wildlife.LegendRest(lair);
        life.Legends.Put(new(species, LegendState.Captured, x, y, z, 0, 1));
        var alone = Near(lair, 0, 0, Creatures.LegendBack - Creatures.LegendDrop(species), LegendSeats.Pilot);
        for (var i = 0; i < 100; i++) life.Update(world, [alone], false, 0.1);
        var beast = Assert.Single(life.All, c => c.Species == species);
        Assert.Equal(0, beast.Wake);

        // Deux à leur place : elle s'éveille et avance là où regarde le pilote (qui monte avec elle).
        for (var i = 0; i < 110; i++)
        {
            double cos = Math.Cos(beast.Yaw), sin = Math.Sin(beast.Yaw);
            var top = beast.Y + Creatures.LegendBack + Creatures.LegendLift(species, Anim.Repos, 0, beast.Wake);
            Presence Seat(int id, float at) => new(id, beast.X + at * sin, top, beast.Z + at * cos, 0, 0.4f);
            life.Update(world, [Seat(0, LegendSeats.Pilot), Seat(1, LegendSeats.Link)], false, 0.1);
        }
        Assert.Equal(1, beast.Wake);
        Assert.True(Math.Abs(beast.X - x) + Math.Abs(beast.Z - z) > 4, $"{species} n'a pas bougé");
        // Seul de nouveau : elle se pose et se rendort, et le monde retient où.
        for (var i = 0; i < 1500; i++) life.Update(world, [Near(lair, 0, 30, 4, 0)], false, 0.1);
        Assert.Equal(0, beast.Wake);
        Assert.Equal(Anim.Sommeil, beast.Anim);
        var record = life.Legends.Find(species)!;
        Assert.Equal((beast.X, beast.Z), (record.X, record.Z));
    }

    [Fact]
    public void LaFusionNeFaitNiDoublonNiRetourEnArriere()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var mine = new LegendBook();
        var theirs = new LegendBook();
        mine.Put(new(Species.DrakeAncestral, LegendState.Captured, 10, 200, 10, 0, now - 5000));
        theirs.Put(new(Species.DrakeAncestral, LegendState.Defeated, 50, 200, 50, 0, now));
        theirs.Put(new(Species.OrqueAncestrale, LegendState.Defeated, 1, 190, 1, 0, now));
        mine.Merge(theirs.All);
        theirs.Merge(mine.All);
        Assert.Equal(2, mine.All.Count);
        Assert.Equal(mine.All.OrderBy(r => r.Species), theirs.All.OrderBy(r => r.Species));
        Assert.Equal(LegendState.Captured, mine.State(Species.DrakeAncestral));
        Assert.Equal(10, mine.Find(Species.DrakeAncestral)!.X);

        var path = Path.Combine(_folder, "legendes.json");
        Directory.CreateDirectory(_folder);
        var saved = new LegendBook(path);
        saved.Merge(mine.All);
        Assert.Equal(mine.All.Count, new LegendBook(path).All.Count);

        // Le message du réseau les redonne à l'identique.
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        Lumera.Core.Net.Protocol.WriteLegends(writer, mine.All);
        stream.Position = 0;
        Assert.Equal(mine.All, Lumera.Core.Net.Protocol.ReadLegends(new BinaryReader(stream)));
    }

    [Fact]
    public void PlusDeLaMoitie()
    {
        Assert.True(Wildlife.Enough(1, 1));
        Assert.False(Wildlife.Enough(1, 2));
        Assert.True(Wildlife.Enough(2, 3));
        Assert.False(Wildlife.Enough(2, 4));
    }

    [Theory]
    [InlineData(Species.FeeDragonAncestrale)]
    [InlineData(Species.DrakeAncestral)]
    [InlineData(Species.BasilicAncestral)]
    [InlineData(Species.OrqueAncestrale)]
    public void PrisDansUneLegendaireAuSolOnEnSort(Species species)
    {
        var w = new Creature { Id = 1, Species = species, Anim = Anim.Sommeil, X = 0.5, Y = 10, Z = 0.5 };
        Block? Ground(BlockPos p) => p.Y < 10 ? Block.Pierre : Block.Air;
        var deck = new GiantDeck();
        foreach (var z in (double[])[-3, 0, 1.5, 3.9])
        {
            var body = new PlayerBody { X = w.X, Y = w.Y, Z = w.Z + z };
            for (var i = 0; i < 10; i++) deck.Settle(body, [w], Ground);
            Assert.False(GiantDeck.Inside(new((float)(body.X - w.X), (float)(body.Y - w.Y), (float)(body.Z - w.Z)), 0, species, Anim.Sommeil),
                $"encore dedans à z = {z}");
        }
    }
}
