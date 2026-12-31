using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>La cité cachée de la graine 1, chargée une fois pour tous les essais.</summary>
public sealed class HiddenPlace
{
    public readonly TerrainGenerator Generator = new(1, TerrainGenerator.DeepDwarfRelief, new WorldOptions());
    public readonly DwarfCity City;
    public readonly Dictionary<ChunkPos, Chunk> Chunks;
    public readonly DwarfSociety Society;

    public HiddenPlace()
    {
        City = Generator.NearestDwarfCity(0, 0)!;
        Society = DwarfSociety.Of(City);
        var list = new List<ChunkPos>();
        for (var cz = (City.Z - 160) >> 4; cz <= (City.Z + 200) >> 4; cz++)
        for (var cx = (City.X - 160) >> 4; cx <= (City.X + 160) >> 4; cx++) list.Add(new(cx, cz));
        Chunks = list.AsParallel().Select(Generator.Generate).ToDictionary(c => c.Pos);
    }

    public Block? At(BlockPos p) => Chunks.TryGetValue(p.Chunk, out var c) ? c.Get(p.X & 15, p.Y, p.Z & 15) : null;
    public BlockPos World((int X, int Y, int Z) c) => new(City.X + c.X, c.Y, City.Z + c.Z);
}

public sealed class HiddenCityTests(HiddenPlace place, ITestOutputHelper output) : IClassFixture<HiddenPlace>
{
    private DwarfCity City => place.City;
    private DwarfSociety Society => place.Society;

    /// <summary>Colonne par colonne : comparé au même monde sans cité, rien ne change à moins de 20 blocs du sol.</summary>
    [Fact]
    public void RienNeSeVoitEnSurface()
    {
        var bare = new TerrainGenerator(1, TerrainGenerator.DeepDwarfRelief, new WorldOptions()) { WithoutDwarves = true };
        var (top, thinnest, changed) = (0, int.MaxValue, 0);
        foreach (var (pos, chunk) in place.Chunks)
        {
            var before = bare.Generate(pos);
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                var ground = place.Generator.HeightAt(pos.X * 16 + x, pos.Z * 16 + z);
                Assert.Equal(bare.HeightAt(pos.X * 16 + x, pos.Z * 16 + z), ground);
                for (var y = 0; y < WorldConst.Height; y++)
                {
                    if (chunk.Get(x, y, z) == before.Get(x, y, z)) continue;
                    changed++;
                    top = Math.Max(top, y);
                    thinnest = Math.Min(thinnest, ground - y);
                }
            }
        }
        output.WriteLine($"cité {City.X}, {City.Z} ; {changed} blocs changés, le plus haut à y = {top}, au moins {thinnest} blocs sous le sol");
        Assert.True(changed > 100_000);
        Assert.True(top <= 120, $"le plus haut bloc changé : {top}");
        Assert.True(thinnest >= 18, $"à {thinnest} blocs du sol seulement");
    }

    [Fact]
    public void LesAnciensReliefsGardentLeurPorte()
    {
        var old = new TerrainGenerator(1, TerrainGenerator.DwarfRelief).NearestDwarfCity(0, 0)!;
        Assert.False(old.Deep);
        Assert.True(City.Deep);
        Assert.Equal(4, City.Burrows.Count);
    }

    [Fact]
    public void LaMemeGraineDonneLaMemeCiteEtLesMemesGens()
    {
        var again = new TerrainGenerator(1, TerrainGenerator.DeepDwarfRelief, new WorldOptions()).NearestDwarfCity(0, 0)!;
        Assert.Equal((City.X, City.Z), (again.X, again.Z));
        for (var i = 0; i < City.Burrows.Count; i++) Assert.Equal(City.Burrows[i], again.Burrows[i]);
        var other = new DwarfSociety(again);
        for (var i = 0; i < DwarfSociety.Count; i++)
        {
            Assert.Equal(Society.Citizens[i], other.Citizens[i]);
            Assert.Equal(Society.At(i, 4321.5), other.At(i, 4321.5));
        }
    }

    [Fact]
    public void LesRuesSontPraticables()
    {
        var bad = new List<string>();
        bool Free(BlockPos p) => place.At(p) is { } b && !Blocks.IsSolid(b) && b != Block.Lave;
        foreach (var cell in Society.Streets.Cells)
        {
            var p = place.World(cell);
            if (!Free(p) || !Free(p.Offset(0, 1, 0))) bad.Add($"{cell} : encombré par {place.At(p)} / {place.At(p.Offset(0, 1, 0))}");
            else if (place.At(p.Offset(0, -1, 0)) is not { } under || !Blocks.IsSolid(under) && !Rails.Is(under)) bad.Add($"{cell} : rien sous les pieds");
        }
        foreach (var (a, b) in Society.Streets.Edges)
            if (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z) != 1 || Math.Abs(a.Y - b.Y) > 1) bad.Add($"{a} → {b} : pas voisines");
        output.WriteLine($"{Society.Streets.Cells.Count} cases de rue, {bad.Count} défauts");
        Assert.True(bad.Count == 0, string.Join("\n", bad.Take(60)));
    }

    /// <summary>Chaque boyau se suit à pied, d'une galerie de la cité jusqu'à sa sortie, sans monter de plus d'un bloc.</summary>
    [Fact]
    public void LesBoyauxSontOuvertsDUnBoutALAutre()
    {
        foreach (var path in City.Burrows)
        {
            for (var i = 0; i < path.Count; i++)
            {
                for (var h = 0; h < 2; h++)
                    Assert.True(place.At(path[i].Offset(0, h, 0)) is { } b && !Blocks.IsSolid(b), $"boyau bouché en {path[i]} + {h} : {place.At(path[i].Offset(0, h, 0))}");
                if (i > 0) Assert.True(Math.Abs(path[i].Y - path[i - 1].Y) <= 1 && Math.Abs(path[i].X - path[i - 1].X) <= 2 && Math.Abs(path[i].Z - path[i - 1].Z) <= 2, $"saut de {path[i - 1]} à {path[i]}");
            }
            output.WriteLine($"repère {path[^30].X},{path[^30].Y},{path[^30].Z} vers {path[^24].X},{path[^24].Z}");
            output.WriteLine($"boyau : {path[0]} → {path[^1]}, {path.Count} cases, caverne à la sortie : {place.Generator.CavernAt(path[^1].X, path[^1].Z) is not null}");
        }
    }

    [Fact]
    public void ChacunAUnNomUnMetierUnLitEtUnCheminJusquAuTravail()
    {
        Assert.Equal(DwarfSociety.Count, Society.Citizens.Count);
        Assert.Equal(DwarfSociety.Count, Society.Citizens.Select(c => c.Name).Distinct().Count());
        Assert.Equal(DwarfSociety.Count, Society.Citizens.Select(c => c.Bed).Distinct().Count());
        foreach (var role in Enum.GetValues<DwarfRole>()) Assert.Contains(Society.Citizens, c => c.Role == role);
        var longest = 0.0;
        foreach (var c in Society.Citizens)
        {
            Assert.Equal(Block.Lit, Blocks.Get(place.At(new(City.X + c.Bed.X, DwarfStreets.Walk, City.Z + c.Bed.Z))!.Value).Item);
            for (long day = 0; day < 4; day++)
                for (var moment = 0; moment < 4; moment++)
                {
                    var from = moment == 0 ? Society.Place(c, 3, day - 1) : Society.Place(c, moment - 1, day);
                    var seconds = (Society.Streets.Route(from, Society.Place(c, moment, day)).Length - 1) / DwarfSociety.Speed + 9;
                    var length = (moment == 3 ? DwarfSociety.Day : DwarfSociety.Starts[moment + 1]) - DwarfSociety.Starts[moment];
                    longest = Math.Max(longest, seconds);
                    Assert.True(seconds < length - 20, $"{c.Name} ({c.Role}) : {seconds:F0} s de trajet pour un moment de {length} s");
                }
        }
        output.WriteLine($"le plus long trajet : {longest:F0} s");
    }

    [Fact]
    public void LaCiteNeDortJamaisToutEntiere()
    {
        for (var time = 0.0; time < DwarfSociety.Day * 2; time += 13)
        {
            var moments = Society.Citizens.Select(c => DwarfSociety.Moment(DwarfSociety.Hour(c.Team, time))).ToList();
            Assert.Contains(0, moments);
            Assert.True(moments.Count(m => m == 3) <= DwarfSociety.TeamSize);
        }
    }

    /// <summary>On avance d'un quart de seconde : personne ne saute d'un endroit à un autre.</summary>
    [Fact]
    public void ChacunMarcheSansSauter()
    {
        foreach (var c in Society.Citizens.Where(c => c.Index % 4 == 0))
        {
            var last = Society.At(c.Index, 0);
            for (var time = 0.25; time < DwarfSociety.Day * 1.5; time += 0.25)
            {
                var now = Society.At(c.Index, time);
                var moved = Math.Sqrt((now.X - last.X) * (now.X - last.X) + (now.Z - last.Z) * (now.Z - last.Z));
                Assert.True(moved <= DwarfSociety.Speed * 0.25 + 1.5,
                    $"{c.Name} ({c.Role}) saute de {moved:F1} blocs à {time} s : {last} → {now}");
                last = now;
            }
        }
    }

    [Fact]
    public void LeMineraiPasseDuFrontDeTailleALaForgePuisALEtal()
    {
        var events = Society.Events(0, DwarfSociety.Day * 2).ToList();
        var ore = events.First(e => e.Kind == DwarfEventKind.Minerai);
        var forge = events.First(e => e.Kind == DwarfEventKind.Forge && e.Time > ore.Time);
        var stall = events.First(e => e.Kind == DwarfEventKind.Etal && e.Time > forge.Time);
        output.WriteLine($"minerai à {ore.Time:F0} s, forge à {forge.Time:F0} s, étal à {stall.Time:F0} s ; {events.Count} charges en deux jours");
        // Juste après chaque dépôt, le porteur est bien là où il dit, et il n'a plus rien une fois rentré.
        var miner = Society.At(ore.Citizen, ore.Time - 1);
        Assert.Equal((int)Block.TasMinerai, miner.Carrying);
        var drop = Society.Citizens[ore.Citizen].Drop;
        Assert.True(Math.Abs(miner.X - City.X - drop.X) < 6 && Math.Abs(miner.Z - City.Z - drop.Z) < 6);
        var wagon = Society.At(forge.Citizen, forge.Time + 1);
        Assert.Equal(DwarfDeed.Depose, wagon.Deed);
        Assert.True(Math.Abs(wagon.X - City.X - HiddenPlan.ForgeStore.X) < 2);
        var porter = Society.At(stall.Citizen, stall.Time + 1);
        Assert.Equal(DwarfDeed.Depose, porter.Deed);
        Assert.NotEqual(0, porter.Carrying);
        foreach (var goods in (DwarfGoods[])[DwarfGoods.Minerais, DwarfGoods.Outils, DwarfGoods.Lampes, DwarfGoods.Vivres])
        {
            var stocks = Enumerable.Range(0, 200).Select(i => Society.Stock(goods, 2000 + i * 12)).ToList();
            output.WriteLine($"{goods} : réserve de {stocks.Min()} à {stocks.Max()}");
            Assert.True(stocks.Max() > stocks.Min(), "la réserve doit monter et descendre");
            Assert.True(stocks.Max() > 0);
        }
    }

    /// <summary>Le wagonnier charge quand un chariot est arrêté devant lui.</summary>
    [Fact]
    public void LeWagonnierChargeAuChariot()
    {
        var porter = Society.Citizens.First(c => c.Role == DwarfRole.Wagonnier);
        var seen = 0;
        for (var time = 200.0; time < 600; time += 0.5)
        {
            if (Society.At(porter.Index, time).Deed != DwarfDeed.Charge) continue;
            seen++;
            Assert.Contains(Enumerable.Range(0, CityCarts.CountFor(City.Tracks[porter.Line])),
                k => CityCarts.At(City, porter.Line, k, time).Cart is { Speed: 0 } cart && cart.Cell == place.World(porter.Post));
        }
        Assert.True(seen > 10, $"{seen} fois seulement");
    }

    [Fact]
    public void LaSocieteNeCouteRien()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 100; i++)
            for (var c = 0; c < DwarfSociety.Count; c++) Society.At(c, 1000 + i * 2.5);
        var all = watch.Elapsed.TotalMilliseconds / 100;
        watch.Restart();
        for (var i = 0; i < 20; i++) Society.Stock(DwarfGoods.Outils, 5000 + i * 7);
        var stock = watch.Elapsed.TotalMilliseconds / 20;
        output.WriteLine($"toute la cité ({DwarfSociety.Count} Martelins) : {all:F3} ms ; une réserve de boutique : {stock:F2} ms");
        Assert.True(all < 4, $"{all:F2} ms");
        Assert.True(stock < 12, $"{stock:F2} ms");
    }

    [Fact]
    public void PresDUnJoueurLesHabitantsSontMontresEnNombreLimiteEtSeFachent()
    {
        var folder = Path.Combine(Path.GetTempPath(), "lumera-nains-" + Guid.NewGuid().ToString("N"));
        try
        {
            var world = new World(1, WorldStorage.OpenOrCreate(folder, 1));
            var city = world.Generator.NearestDwarfCity(0, 0)!;
            Assert.True(city.Deep);
            for (var cz = -4; cz <= 4; cz++)
            for (var cx = -5; cx <= 5; cx++) world.GetOrCreate(new ChunkPos((city.X >> 4) + cx, (city.Z >> 4) + cz));
            var life = new Wildlife(new Random(5));
            List<Presence> players = [new(0, city.X + 3.5, city.Floor + 1, city.Z + 20.5, 0)];
            var watch = new System.Diagnostics.Stopwatch();
            var moved = new Dictionary<int, (double X, double Z)>();
            var walked = new HashSet<int>();
            for (var step = 0; step < 600; step++)
            {
                world.SailTime = 500 + step * 0.1;
                if (step >= 100) watch.Start();
                life.Update(world, players, false, 0.1);
                watch.Stop();
                foreach (var c in life.All.Where(c => c.Species == Species.Martelin))
                {
                    if (moved.TryGetValue(c.Id, out var was) && Math.Abs(c.X - was.X) + Math.Abs(c.Z - was.Z) > 0.05) walked.Add(c.Id);
                    moved[c.Id] = (c.X, c.Z);
                }
            }
            var dwarves = life.All.Where(c => c.Species == Species.Martelin).ToList();
            output.WriteLine($"{dwarves.Count} montrés, {walked.Count} ont marché ; {watch.Elapsed.TotalMilliseconds / 500:F3} ms par image (après la mise en route) pour toute la vie du monde");
            Assert.InRange(dwarves.Count, 8, Wildlife.MaxDwarvesNear);
            Assert.True(walked.Count >= 4);
            foreach (var d in dwarves)
            {
                var citizen = Wildlife.CitizenOf(d.Id);
                Assert.InRange(citizen, 0, DwarfSociety.Count - 1);
                Assert.Equal(DwarfSociety.Of(city).Citizens[citizen].Look, Creatures.LookOf(Species.Martelin, d.Id));
            }
            var near = dwarves[0];
            var at = new BlockPos((int)Math.Floor(near.X) + 1, (int)near.Y, (int)Math.Floor(near.Z));
            Assert.False(life.Upset(world, at, Block.Pierre));
            Assert.True(life.Upset(world, at, Block.PierreForgee));
            life.Update(world, players, false, 0.1);
            Assert.Equal(Anim.Riposte, near.Anim);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Fact]
    public void LaBoutiqueNeVendQueCeQuiAEteLivre()
    {
        var barter = new Barter();
        var ware = Barter.Wares(DwarfGoods.Minerais)[0];
        Assert.Equal(Verdict.Refus, barter.Offer(1, DwarfGoods.Minerais, ware, Items.Cuir, 99, 0, 100, 0).Verdict);
        Assert.Equal(2, barter.Left(1, DwarfGoods.Minerais, 2, 100));
        barter.Sold(1, DwarfGoods.Minerais, ware, 100);
        Assert.Equal(1, barter.Left(1, DwarfGoods.Minerais, 2, 101));
        Assert.Equal(2, barter.Left(1, DwarfGoods.Minerais, 2, 100 + DwarfSociety.StockWindow));
        Assert.True(barter.Asked(2, DwarfGoods.Minerais, ware, Items.Cuir, 0, 0, 1) >= barter.Asked(2, DwarfGoods.Minerais, ware, Items.Cuir, 0, 0, 9));
    }

    [Fact]
    public void LesBullesSontCourtesEtEnFrancais()
    {
        var said = new HashSet<string>();
        for (var time = 0.0; time < DwarfSociety.Day; time += 2.3)
            for (var i = 0; i < DwarfSociety.Count; i += 3)
                if (DwarfTalk.Line(Society, i, Society.At(i, time), time, false, false) is { } line) said.Add(line);
        output.WriteLine($"{said.Count} phrases différentes entendues en une journée");
        Assert.True(said.Count > 30);
        Assert.All(said, l => Assert.InRange(l.Length, 1, 48));
    }

    /// <summary>La chance d'un mineur : des galeries tirées au hasard au fond, hors de tout repère.</summary>
    [Fact]
    public void UnMineurAUneVraieChanceDeTomberDessus()
    {
        var (cities, cells) = (0, 0);
        for (var seed = 1; seed <= 4; seed++)
        {
            var generator = new TerrainGenerator(seed, TerrainGenerator.DeepDwarfRelief, new WorldOptions());
            for (var j = -2; j < 2; j++)
            for (var i = -2; i < 2; i++, cells++)
                if (generator.DwarfCityIn(i, j) is not null) cities++;
        }
        // Une galerie de 200 blocs, au hasard dans la région, entre y = 55 et 70.
        var random = new Random(3);
        var air = new HashSet<(int, int)>();
        foreach (var (pos, chunk) in place.Chunks)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (chunk.Get(x, HiddenPlan.Floor + 2, z) == Block.Air && chunk.Get(x, HiddenPlan.Floor, z) != Block.Air)
                    air.Add((pos.X * 16 + x - City.X, pos.Z * 16 + z - City.Z));
        var (hit, tries) = (0, 4000);
        for (var t = 0; t < tries; t++)
        {
            double x = random.Next(HiddenPlan.Cell) - HiddenPlan.Cell / 2, z = random.Next(HiddenPlan.Cell) - HiddenPlan.Cell / 2;
            var a = random.Next(4) * Math.PI / 2;
            if (Enumerable.Range(0, 200).Any(k => air.Contains(((int)(x + Math.Cos(a) * k), (int)(z + Math.Sin(a) * k))))) hit++;
        }
        var share = hit / (double)tries;
        var frequency = cities / (double)cells;
        output.WriteLine($"{cities} cités sur {cells} régions de 640 blocs ; une galerie de 200 blocs au fond en traverse une {share * frequency:P0} du temps");
        Assert.True(frequency > 0.6);
        Assert.True(share * frequency > 0.15);
    }
}
