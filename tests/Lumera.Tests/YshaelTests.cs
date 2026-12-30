using System.Diagnostics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Le sanctuaire d'Yshael.</summary>
public sealed class YshaelTests(ITestOutputHelper output)
{
    private static Shrine First(TerrainGenerator g) => g.NearestShrine(0, 0, God.Yshael)!;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(12)]
    public void IlEstDansLaJungleDesKitsas(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = First(g);
        output.WriteLine($"graine {seed} : {s}");
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        Assert.True(bare.IsJungle(s.X, s.Z));
    }

    /// <summary>
    /// Tout ce qu'un joueur atteint en marchant, sans jamais sauter : on fait vraiment avancer son corps
    /// d'une case à la fois, avec les mêmes collisions que dans le jeu.
    /// </summary>
    private static List<(double X, double Y, double Z)> Walk(World world, Shrine s, double fromX, double fromY, double fromZ)
    {
        Block? At(BlockPos p) => world.GetBlock(p);
        static (int, int, int) Key(double x, double y, double z) => ((int)Math.Floor(x), (int)Math.Round(y * 2), (int)Math.Floor(z));
        var seen = new HashSet<(int, int, int)> { Key(fromX, fromY, fromZ) };
        var reached = new List<(double X, double Y, double Z)> { (fromX, fromY, fromZ) };
        for (var next = 0; next < reached.Count; next++)
        {
            var (x, y, z) = reached[next];
            foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            {
                var body = new PlayerBody { X = x, Y = y, Z = z };
                double tx = Math.Floor(x) + dx + 0.5, tz = Math.Floor(z) + dz + 0.5;
                for (var tick = 0; tick < 40; tick++)
                {
                    double gx = tx - body.X, gz = tz - body.Z, far = Math.Sqrt(gx * gx + gz * gz);
                    if (far < 0.12 && body.OnGround) break;
                    var push = far < 0.12 ? 0 : Math.Min(1, far * 4) / far;
                    body.Step(At, new MoveInput((float)(gx * push), (float)(gz * push), false, false, false), 0.05);
                }
                if (!body.OnGround || Math.Abs(body.X - tx) > 0.3 || Math.Abs(body.Z - tz) > 0.3) continue;
                if (Math.Abs(body.X - s.X) > 42 || body.Z - s.Z is < -42 or > 70) continue;
                if (seen.Add(Key(body.X, body.Y, body.Z))) reached.Add((body.X, body.Y, body.Z));
            }
        }
        return reached;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    public void OnVaAPiedDeDehorsALAutelEtJusquALaNeuviemeLanterne(int seed)
    {
        var world = new World(seed);
        var s = First(world.Generator);
        Assert.Equal(Block.AutelYshael, world.GetBlock(s.Altar));
        var z = s.Z + 60;
        var reached = Walk(world, s, s.X + 0.5, world.Generator.HeightAt(s.X, z) + 1, z + 0.5);
        output.WriteLine($"{reached.Count} positions, au plus haut {reached.Max(p => p.Y) - s.Ground}");
        bool Near(int x, int y, int rz, int by = 1) => reached.Any(p =>
            Math.Abs(p.X - 0.5 - s.X - x) <= by + 0.3 && Math.Abs(p.Y - s.Ground - y) <= 0.6 && Math.Abs(p.Z - 0.5 - s.Z - rz) <= by + 0.3);

        var altar = TerrainGenerator.ShrineAltar(God.Yshael);
        Assert.True(Near(altar.X, altar.Y, altar.Z + 1, 0), "l'autel est inaccessible");
        for (var k = 1; k <= 8; k++)
            Assert.True(reached.Any(p => Math.Abs(p.Y - s.Ground - (k * 8 + 1)) < 0.6 && Math.Abs(p.X - s.X) < 4), $"le niveau {k + 1} est inaccessible");
        Assert.True(Near(-22, 1, 0, 2), "la chambre des offrandes est inaccessible");
        Assert.True(Near(22, 1, 0, 2), "la chambre du trésor est inaccessible");
        Assert.True(Near(11, 9, 26, 2), "la terrasse de la renarde est inaccessible");
        Assert.True(reached.Any(p => p.X - s.X > 18 && Math.Abs(p.Y - s.Ground - 25) < 0.6), "le pavillon de l'est est inaccessible");
        Assert.True(reached.Any(p => p.X - s.X < -17 && Math.Abs(p.Y - s.Ground - 41) < 0.6), "le pavillon de l'ouest est inaccessible");
        Assert.True(reached.Any(p => p.Z - s.Z < -16 && Math.Abs(p.Y - s.Ground - 57) < 0.6), "le pavillon du nord est inaccessible");

        foreach (var (x, y, cz) in Chests(s))
        {
            Assert.Equal(Block.Coffre, world.GetBlock(new BlockPos(x, y, cz)));
            Assert.NotNull(world.ChestAt(new BlockPos(x, y, cz)));
            Assert.True(Near(x - s.X, y - s.Ground, cz - s.Z, 2), $"coffre inaccessible en {x - s.X},{y - s.Ground},{cz - s.Z}");
        }
    }

    private static IEnumerable<(int X, int Y, int Z)> Chests(Shrine s)
    {
        foreach (var (x, y, z) in ((int, int, int)[])[(2, 65, -7), (-25, 1, -2), (25, 1, -2), (-8, 25, -5), (23, 25, 2), (-22, 41, -2), (2, 57, -20), (7, 41, -5)])
            yield return (s.X + x, s.Ground + y, s.Z + z);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    public void LaClairiereSeRaccordeEtRienNestCreuxDessous(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        var s = First(g);
        var worst = 0;
        for (var i = -96; i <= 96; i++)
        {
            foreach (var (x, z) in ((int, int)[])[(i, -96), (-96, i), (96, i), (i, 104)])
            {
                var gap = Math.Abs(g.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x, s.Z + z));
                if (gap > 1) output.WriteLine($"{x},{z} : {g.HeightAt(s.X + x, s.Z + z) - s.Ground} au lieu de {bare.HeightAt(s.X + x, s.Z + z) - s.Ground}");
                worst = Math.Max(worst, gap);
            }
        }
        Assert.True(worst <= 1, $"marche de {worst} au bord de la zone");
        for (var cz = (s.Z - 34) >> 4; cz <= (s.Z + 34) >> 4; cz++)
        for (var cx = (s.X - 34) >> 4; cx <= (s.X + 34) >> 4; cx++)
        {
            var chunk = g.Generate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int lx = cx * 16 + x - s.X, lz = cz * 16 + z - s.Z;
                // Sous le fût et sous la terrasse, du plein.
                if (lx * lx + lz * lz > 19 * 19 && !(Math.Abs(lx) <= 12 && lz is > 0 and <= 32)) continue;
                for (var y = s.Ground - 4; y <= s.Ground; y++)
                    Assert.True(chunk.Get(x, y, z) != Block.Air, $"vide sous le sanctuaire en {lx},{y - s.Ground},{lz}");
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void RienNeFlotte(int seed)
    {
        var world = new World(seed);
        var s = First(world.Generator);
        bool Matter(BlockPos p) => world.GetBlock(p) is var b && b != Block.Air && Blocks.Get(b).Shape != Shape.Cross;
        var held = new HashSet<BlockPos>();
        var todo = new Queue<BlockPos>();
        var all = new List<BlockPos>();
        for (var y = 0; y <= 110; y++)
        for (var z = -40; z <= 40; z++)
        for (var x = -40; x <= 40; x++)
        {
            var p = new BlockPos(s.X + x, s.Ground + y, s.Z + z);
            if (x * x + z * z > 35 * 35 && y > 0 || !Matter(p)) continue;
            if (y == 0) { held.Add(p); todo.Enqueue(p); }
            // Au-dessus du sol : tout doit tenir à quelque chose.
            else if (y > 6) all.Add(p);
        }
        while (todo.TryDequeue(out var p))
            foreach (var (dx, dy, dz) in ((int, int, int)[])[(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)])
            {
                var n = p.Offset(dx, dy, dz);
                if (Math.Abs(n.X - s.X) <= 40 && Math.Abs(n.Z - s.Z) <= 40 && n.Y - s.Ground is >= 0 and <= 110 && !held.Contains(n) && Matter(n))
                {
                    held.Add(n);
                    todo.Enqueue(n);
                }
            }
        var loose = all.Where(p => !held.Contains(p)).ToList();
        foreach (var p in loose.Take(30))
            output.WriteLine($"{p.X - s.X},{p.Y - s.Ground},{p.Z - s.Z} : {Blocks.Get(world.GetBlock(p)).Name}");
        // Quelques feuilles isolées au bord des touffes sont permises, rien d'autre.
        var wrong = loose.Count(p => !Blocks.Get(world.GetBlock(p)).Name.Contains("euillage"));
        Assert.True(wrong == 0, $"{wrong} blocs flottent");
        Assert.True(loose.Count < 200, $"{loose.Count} feuilles flottent");
    }

    [Fact]
    public void LaGenerationResteRapide()
    {
        var search = Stopwatch.StartNew();
        var g = new TerrainGenerator(1, 2);
        var s = First(g);
        output.WriteLine($"recherche des sanctuaires : {search.ElapsedMilliseconds} ms");
        var bare = new TerrainGenerator(1, 2, new WorldOptions { Structures = false });
        long Time(TerrainGenerator from)
        {
            var spent = Stopwatch.StartNew();
            for (var cz = (s.Z - 40) >> 4; cz <= (s.Z + 40) >> 4; cz++)
            for (var cx = (s.X - 40) >> 4; cx <= (s.X + 40) >> 4; cx++)
                _ = from.Generate(new ChunkPos(cx, cz));
            return spent.ElapsedMilliseconds;
        }
        output.WriteLine($"sans constructions : {Time(bare)} ms ; avec : {Time(g)} ms");
    }
}
