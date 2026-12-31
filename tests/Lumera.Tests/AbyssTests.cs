using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

public sealed class AbyssTests(ITestOutputHelper output)
{
    private static TerrainGenerator Sea(long seed) => new(seed, TerrainGenerator.SeaRelief, new WorldOptions());

    private static IEnumerable<T> Spiral<T>(Func<int, int, T?> at, int rings) where T : struct
    {
        for (var r = 0; r <= rings; r++)
        for (var z = -r; z <= r; z++)
        for (var x = -r; x <= r; x++)
            if (Math.Max(Math.Abs(x), Math.Abs(z)) == r && at(x, z) is { } found) yield return found;
    }

    private static Dictionary<(int, int), Chunk> Around(TerrainGenerator g, IEnumerable<(int X, int Z)> points, int reach)
    {
        var chunks = new Dictionary<(int, int), Chunk>();
        foreach (var (x, z) in points)
            for (var cz = (z - reach) >> 4; cz <= (z + reach) >> 4; cz++)
            for (var cx = (x - reach) >> 4; cx <= (x + reach) >> 4; cx++)
                if (!chunks.ContainsKey((cx, cz))) chunks[(cx, cz)] = g.Generate(new ChunkPos(cx, cz));
        return chunks;
    }

    /// <summary>Les cases d'air sous la mer qui touchent de l'eau : au premier changement voisin, elles fuiraient.</summary>
    private static List<string> Leaks(Dictionary<(int, int), Chunk> chunks, int x0, int z0, int x1, int z1)
    {
        Block? At(int x, int y, int z) => chunks.TryGetValue((x >> 4, z >> 4), out var c) ? c.Get(x & 15, y, z & 15) : null;
        var leaks = new List<string>();
        for (var x = x0; x <= x1; x++)
        for (var z = z0; z <= z1; z++)
        for (var y = WorldConst.SeaLevel - 100; y <= WorldConst.SeaLevel; y++)
        {
            if (At(x, y, z) != Block.Air) continue;
            foreach (var (dx, dy, dz) in ((int, int, int)[])[(1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, -1, 0), (0, 1, 0)])
                if (Blocks.IsWater(At(x + dx, y + dy, z + dz))) { leaks.Add($"{x},{y},{z}"); break; }
        }
        return leaks;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(2026)]
    public void LesStationsEtLeursGaleriesSontAuSec(long seed)
    {
        var g = Sea(seed);
        var cells = Spiral<(int X, int Z)>((x, z) => g.StationIn(x, z) is null ? null : (x, z), 12).ToList();
        Assert.NotEmpty(cells);
        var galleries = cells.SelectMany(c => new[] { g.GalleryIn(c.X, c.Z, true), g.GalleryIn(c.X, c.Z, false) }).Where(p => p is not null).Take(2).ToList();
        var station = g.StationIn(cells[0].X, cells[0].Z)!.Value;
        output.WriteLine($"graine {seed} : {cells.Count} stations, première {station.X},{station.Floor},{station.Z} ; galeries {string.Join(" ; ", galleries.Select(p => $"{p!.Path.Length} blocs de {p.Path[0].X},{p.Path[0].Z}"))}");

        var chunks = Around(g, [(station.X, station.Z)], 40);
        var leaks = Leaks(chunks, station.X - 14, station.Z - 14, station.ShaftX + 10, station.Z + 14);
        Assert.True(leaks.Count == 0, $"{leaks.Count} fuites : {string.Join(" ; ", leaks.Take(12))} (station {station.X},{station.Floor},{station.Z})");
        // Le dôme est bien vide et le puits monte au-dessus des vagues.
        var core = chunks[(station.X >> 4, station.Z >> 4)];
        output.WriteLine(string.Join(", ", Enumerable.Range(-1, 12).Select(k => $"{k}:{core.Get(station.X & 15, station.Floor + k, station.Z & 15)}")));
        Assert.Equal(Block.Air, core.Get(station.X & 15, station.Floor + 4, station.Z & 15));
        foreach (var gallery in galleries)
        {
            var path = gallery!.Path;
            var points = path.Where((_, i) => i % 6 == 0 || i == path.Length - 1).Select(p => (p.X, p.Z)).ToList();
            var along = Around(g, points, 14);
            foreach (var (x, z) in points)
            {
                var drip = Leaks(along, x - 5, z - 5, x + 5, z + 5);
                Assert.True(drip.Count == 0, $"{drip.Count} fuites en galerie : {string.Join(" ; ", drip.Take(12))}");
            }
            // On peut la parcourir : à chaque pas, deux cases libres, et jamais plus d'une marche.
            for (var i = 12; i < path.Length - 12; i += 6)
            {
                var p = path[i];
                Assert.Equal(Block.Air, along[(p.X >> 4, p.Z >> 4)].Get(p.X & 15, p.Floor + 2, p.Z & 15));
            }
            Assert.All(path.Zip(path.Skip(1)), s => Assert.InRange(Math.Abs(s.First.Floor - s.Second.Floor), 0, 1));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void RefugesEpavesEtContreesExistent(long seed)
    {
        var g = Sea(seed);
        var refuge = Spiral<SeaRefuge>(g.RefugeIn, 40).First();
        var chunks = Around(g, [(refuge.X, refuge.Z)], 16);
        Assert.Empty(Leaks(chunks, refuge.X - 8, refuge.Z - 8, refuge.X + 8, refuge.Z + 8));
        var wrecks = Spiral<Wreck>(g.WreckIn, 30).ToList();
        foreach (var kind in Enum.GetValues<WreckKind>())
        {
            var w = wrecks.First(x => x.Kind == kind);
            var built = Around(g, [(w.X, w.Z)], 24);
            var planks = built.Values.Sum(c => Count(c, Block.BoisEpave));
            output.WriteLine($"graine {seed} : {kind} en {w.X},{w.Floor},{w.Z}, {planks} planches");
            Assert.True(planks > 40, $"{kind} : {planks}");
            Assert.Contains(built.Values, c => c.Chests.Count > 0);
        }
        var zones = new Dictionary<SeaZone, (int X, int Z, int Count)>();
        for (var z = -2400; z <= 2400; z += 24)
        for (var x = -2400; x <= 2400; x += 24)
        {
            var zone = g.SeaZoneAt(x, z);
            zones[zone] = zones.TryGetValue(zone, out var z0) ? (z0.X, z0.Z, z0.Count + 1) : (x, z, 1);
        }
        foreach (var (zone, at) in zones) output.WriteLine($"graine {seed} : {zone} {at.Count} fois, ex. {at.X},{at.Z}");
        Assert.Equal(Enum.GetValues<SeaZone>().Length, zones.Count);

        static int Count(Chunk c, Block b)
        {
            var n = 0;
            for (var y = 90; y < 215; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (c.Get(x, y, z) == b) n++;
            return n;
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(42)]
    [InlineData(2026)]
    public void LesAbyssesSontProfondesEtPasTropLoin(long seed)
    {
        var g = Sea(seed);
        var spawn = g.FindSpawn();
        int near = int.MaxValue, sea = 0, abyss = 0, deepest = 0;
        for (var z = -2400; z <= 2400; z += 32)
        for (var x = -2400; x <= 2400; x += 32)
        {
            var depth = WorldConst.SeaLevel - g.HeightAt(spawn.X + x, spawn.Z + z);
            if (depth >= 3) sea++;
            if (g.SeaZoneAt(spawn.X + x, spawn.Z + z) == SeaZone.Aucune) continue;
            Assert.True(depth >= TerrainGenerator.AbyssDepth);
            abyss++;
            deepest = Math.Max(deepest, depth);
            near = Math.Min(near, (int)Math.Sqrt(x * x + z * z));
        }
        var station = Spiral<SeaStation>(g.StationIn, 14).FirstOrDefault();
        output.WriteLine($"graine {seed} : abysses à {near} blocs, {abyss} points sur {sea} de mer, jusqu'à {deepest} de fond ; station {station.X},{station.Floor},{station.Z}");
        Assert.InRange(near, 0, 1600);
        Assert.True(abyss * 5 > sea, "les abysses sont trop rares dans la mer");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void DesEpavesAussiDansLesPetitsFonds(long seed)
    {
        var wrecks = Spiral<Wreck>(Sea(seed).WreckIn, 25).ToList();
        var shallow = wrecks.Count(w => WorldConst.SeaLevel - w.Floor < 13);
        var deep = wrecks.Count(w => WorldConst.SeaLevel - w.Floor >= TerrainGenerator.AbyssDepth);
        var mid = wrecks.Count - shallow - deep;
        output.WriteLine($"graine {seed} : {wrecks.Count} épaves ({shallow} petits fonds, {mid} haute mer, {deep} abysses)");
        Assert.True(shallow > 0 && mid > 0 && deep > 0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void LesAbyssesSePeuplentDansLEau(long seed)
    {
        var folder = Directory.CreateTempSubdirectory("lumera-abysses-").FullName;
        try
        {
            var world = new World(seed, WorldStorage.OpenOrCreate(folder, seed));
            Assert.True(world.Generator.Relief >= TerrainGenerator.SeaRelief);
            var s = Spiral<SeaStation>(world.Generator.StationIn, 14).First();
            for (var cz = -5; cz <= 5; cz++)
            for (var cx = -5; cx <= 5; cx++)
                world.GetBlock(new BlockPos(s.X + cx * 16, 1, s.Z + cz * 16));
            var life = new Wildlife(new Random(4));
            var me = new Presence(0, s.X, s.Floor + 1, s.Z, 0);
            for (var i = 0; i < 2400; i++) life.Update(world, [me], false, 0.05);
            var deep = life.All.Where(c => Wildlife.Homes.TryGetValue(c.Species, out var h) && h.Land == Land.Abyss).ToList();
            output.WriteLine($"graine {seed} : {string.Join(", ", deep.Select(c => c.Species))}");
            Assert.True(deep.Select(c => c.Species).Distinct().Count() >= 3);
            // Une bête qui franchit une marche a un instant les pieds dedans : enfouie, ce serait les pieds et le corps.
            bool Rock(Creature c, double up) => Blocks.IsSolid(world.GetBlock(
                new BlockPos((int)Math.Floor(c.X), (int)Math.Floor(c.Y + up), (int)Math.Floor(c.Z))));
            Assert.All(deep, c => Assert.False(Rock(c, 0.5) && Rock(c, 1.5), $"{c.Species} dans la roche"));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void LaGaleriePeutRebatirChaqueConstructionDesFonds()
    {
        var g = Sea(1);
        var sites = g.MonumentSites(-1600, -1600, 1600, 1600).Where(m => m.Kind >= MonumentKind.StationAbysses)
            .GroupBy(m => m.Kind).Select(k => k.First()).ToList();
        Assert.Equal(7, sites.Count);
        Assert.All(sites, m =>
        {
            var blocks = g.Blueprint(m);
            output.WriteLine($"{m.Kind} : {blocks.Count} blocs");
            Assert.True(blocks.Count > 60, $"{m.Kind} : {blocks.Count} blocs");
        });
    }

    [Fact]
    public void LesMondesDAvantNOntNiAbyssesNiMerCreusee()
    {
        var before = new TerrainGenerator(1, TerrainGenerator.OreRelief, new WorldOptions());
        for (var cx = -3; cx <= 3; cx++)
        {
            var chunk = before.Generate(new ChunkPos(cx * 7, cx * 3));
            for (var y = 0; y < WorldConst.SeaLevel + 20; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                Assert.False(Abysses.Is(chunk.Get(x, y, z)));
        }
        Assert.Null(before.StationIn(0, 0));
        Assert.Equal(SeaZone.Aucune, before.SeaZoneAt(500, 500));
    }

    [Fact]
    public void LaGenerationEstDeterminee()
    {
        var a = Sea(7);
        var station = Spiral<SeaStation>(a.StationIn, 12).First();
        var pos = new ChunkPos(station.X >> 4, station.Z >> 4);
        var first = a.Generate(pos);
        var again = Sea(7).Generate(pos);
        for (var y = 0; y < 260; y++)
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
            Assert.Equal(first.Get(x, y, z), again.Get(x, y, z));
    }

    [Fact]
    public void LaConqueAllongeLeSouffle()
    {
        var vitals = new Vitals { Gear = Gear.Of([Abysses.GrandeConque]) };
        Assert.Equal(Vitals.Breath * 8, vitals.MaxAir);
        Assert.Contains(Recipes.List, r => r.Result == Abysses.Conque);
    }
}
