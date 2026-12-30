using System.Diagnostics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Le sanctuaire d'Oumé.</summary>
public sealed class OumeTests(ITestOutputHelper output)
{
    private const int StatueZ = -46;

    private static (World World, Shrine S) Open(int seed)
    {
        var world = new World(seed);
        return (world, world.Generator.NearestShrine(0, 0, God.Oume)!);
    }

    private static Block At(World w, Shrine s, int x, int y, int z) => w.GetBlock(new BlockPos(s.X + x, s.Ground + y, s.Z + z));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(12)]
    public void IlEstSurUnLacAuRasDeLEau(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = g.NearestShrine(0, 0, God.Oume)!;
        output.WriteLine($"graine {seed} : {s}");
        Assert.Equal(WorldConst.SeaLevel + 1, s.Ground);
        // Le monument est posé sur un bassin profond, sans îlot qui le traverse.
        for (var z = -48; z <= 40; z += 4)
        for (var x = -28; x <= 28; x += 4)
            Assert.Equal(s.Ground - 15, g.HeightAt(s.X + x, s.Z + z));
    }

    /// <summary>Une marche d'escalier ou une dalle : on la monte sans sauter.</summary>
    private static bool Step(Block b) => Blocks.IsSolid(b) && Blocks.Get(b).Shape == Shape.Boxes;

    /// <summary>Tout ce qu'on atteint à pied, les pieds au sec, sans sauter.</summary>
    private static HashSet<(int X, int Y, int Z)> Reach(World world, Shrine s, (int X, int Y, int Z) from)
    {
        var cache = new Dictionary<(int, int, int), Block>();
        Block B(int x, int y, int z) => cache.TryGetValue((x, y, z), out var b) ? b : cache[(x, y, z)] = At(world, s, x, y, z);
        bool Passable(Block b) => (!Blocks.IsSolid(b) || Step(b)) && !Blocks.IsWater(b);
        var seen = new HashSet<(int X, int Y, int Z)> { from };
        var todo = new Queue<(int X, int Y, int Z)>([from]);
        while (todo.TryDequeue(out var p))
            foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            foreach (var dy in (int[])[1, 0, -1])
            {
                var n = (X: p.X + dx, Y: p.Y + dy, Z: p.Z + dz);
                if (Math.Abs(n.X) > 46 || n.Z is < -64 or > 66 || n.Y is < -12 or > 40 || seen.Contains(n)) continue;
                var below = B(n.X, n.Y - 1, n.Z);
                var here = B(n.X, n.Y, n.Z);
                if (!Blocks.IsSolid(below) && !Step(here)) continue;
                if (!Passable(here) || !Passable(B(n.X, n.Y + 1, n.Z))) continue;
                if (dy == 1 && !Step(below) && !Step(here) && !Step(B(p.X, p.Y, p.Z))) continue;
                seen.Add(n);
                todo.Enqueue(n);
            }
        return seen;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OnVaAPiedDeLAlleeALAutelEtDansToutesLesSalles(int seed)
    {
        var (world, s) = Open(seed);
        Assert.Equal(Block.AutelOume, At(world, s, 0, 2, 0));
        var reached = Reach(world, s, (1, 1, 62));
        bool Near(int x, int y, int z) => reached.Any(p => Math.Abs(p.X - x) <= 1 && Math.Abs(p.Y - y) <= 1 && Math.Abs(p.Z - z) <= 1);
        var places = new (string Name, int X, int Y, int Z)[]
        {
            ("l'autel", 0, 2, 2), ("le balcon", 0, 8, -15), ("la rotonde", 2, -9, 2), ("le dortoir", -13, -9, 0),
            ("l'herboristerie", 12, -9, 0), ("le bain", 0, -9, 10), ("la galerie de verre", 0, -9, -28),
            ("la crypte", 0, -9, StatueZ), ("la chapelle", 0, 1, StatueZ), ("la tour est", 25, 25, StatueZ + 4),
            ("la tour ouest", -25, 25, StatueZ + 4), ("la terrasse ouest", -30, 1, 4), ("la terrasse est", 30, 1, 4),
            ("les cloches", 31, 1, -20), ("la maison", -16, 1, 49),
        };
        var missing = places.Where(p => !Near(p.X, p.Y, p.Z)).Select(p => p.Name).ToList();
        Assert.True(missing.Count == 0, $"inaccessibles : {string.Join(", ", missing)}");
        foreach (var (x, y, z) in ((int, int, int)[])[(-15, -9, -4), (15, -9, -4), (4, -9, 15), (0, 8, 15), (0, -9, StatueZ - 6), (25, 25, StatueZ - 2), (-17, 1, 46)])
        {
            Assert.Equal(Block.Coffre, At(world, s, x, y, z));
            Assert.NotNull(world.ChestAt(new BlockPos(s.X + x, s.Ground + y, s.Z + z)));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    public void LesSallesSousLeLacRestentSeches(int seed)
    {
        var (world, s) = Open(seed);
        var air = 0;
        for (var y = -10; y <= -1; y++)
        for (var z = -55; z <= 20; z++)
        for (var x = -20; x <= 20; x++)
        {
            if (At(world, s, x, y, z) != Block.Air) continue;
            air++;
            foreach (var (dx, dy, dz) in ((int, int, int)[])[(1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0)])
                Assert.False(Blocks.IsWater(At(world, s, x + dx, y + dy, z + dz)), $"l'eau touche une salle en {x},{y},{z}");
        }
        Assert.True(air > 4000, $"salles trop petites : {air}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LesFenetresDonnentSurLeLac(int seed)
    {
        var (world, s) = Open(seed);
        // Derrière la vitre ouest, de l'eau libre et non un mur de fondations.
        for (var x = -23; x <= -20; x++)
        {
            var b = At(world, s, x, -6, 4);
            Assert.True(b == Block.Eau || Blocks.Get(b).Name.StartsWith("Verre", StringComparison.Ordinal), $"fenêtre bouchée en {x} : {b}");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void RienNeFlotteEtLeBassinSeRaccordeAuPaysage(int seed)
    {
        var (world, s) = Open(seed);
        // Sous la coupole, la Mère et les tours : du plein ou des salles jusqu'au fond, jamais d'eau prise dedans.
        foreach (var (cx, cz, r) in ((int, int, int)[])[(0, 0, 18), (0, StatueZ, 9), (25, StatueZ, 3), (-25, StatueZ, 3)])
            for (var z = -r; z <= r; z++)
            for (var x = -r; x <= r; x++)
            {
                if (x * x + z * z > r * r) continue;
                for (var y = -15; y <= -11; y++)
                {
                    var b = At(world, s, cx + x, y, cz + z);
                    if (cx == 0 && cz == 0 && Math.Abs(x) <= 6 && z is >= 11 and <= 15) continue;
                    Assert.True(Blocks.IsOpaque(b), $"vide sous l'ouvrage en {cx + x},{y},{cz + z} : {b}");
                }
            }
        var g = world.Generator;
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        var worst = 0;
        for (var i = -96; i <= 96; i++)
            foreach (var (x, z) in ((int, int)[])[(i, -116), (i, 124), (-96, i), (96, i)])
                worst = Math.Max(worst, Math.Abs(g.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x, s.Z + z)));
        Assert.True(worst <= 1, $"marche de {worst} au bord de la zone");
        // Aucune falaise neuve sur les berges.
        var step = 0;
        for (var z = -110; z <= 110; z++)
        for (var x = -92; x < 92; x++)
        {
            var here = Math.Abs(g.HeightAt(s.X + x, s.Z + z) - g.HeightAt(s.X + x + 1, s.Z + z));
            var was = Math.Abs(bare.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x + 1, s.Z + z));
            step = Math.Max(step, here - was);
        }
        Assert.True(step <= 3, $"paroi de {step}");
    }

    [Fact]
    public void LesChunksSeFabriquentVite()
    {
        var g = new TerrainGenerator(1, 2);
        var s = g.NearestShrine(0, 0, God.Oume)!;
        // Une première fois pour dessiner le plan, puis on mesure.
        g.Generate(new ChunkPos(s.X >> 4, s.Z >> 4));
        // Comparés à des chunks sans sanctuaire, chronométrés en alternance : la charge de la machine compte pour les deux.
        var plain = new TerrainGenerator(1, 2, new WorldOptions { Structures = false });
        var (spent, usual) = (new Stopwatch(), new Stopwatch());
        var count = 0;
        for (var cz = (s.Z - 64) >> 4; cz <= (s.Z + 64) >> 4; cz++)
        for (var cx = (s.X - 48) >> 4; cx <= (s.X + 48) >> 4; cx++, count++)
        {
            spent.Start();
            g.Generate(new ChunkPos(cx, cz));
            spent.Stop();
            usual.Start();
            plain.Generate(new ChunkPos(cx, cz));
            usual.Stop();
        }
        output.WriteLine($"{count} chunks en {spent.ElapsedMilliseconds} ms ({usual.ElapsedMilliseconds} ms sans constructions)");
        Assert.True(spent.ElapsedMilliseconds < usual.ElapsedMilliseconds * 4 + 500, $"{spent.ElapsedMilliseconds} ms contre {usual.ElapsedMilliseconds}");
    }
}
