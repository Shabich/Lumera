using System.Diagnostics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Le sanctuaire de Séïl.</summary>
public sealed class SeilTests(ITestOutputHelper output)
{
    private static Shrine First(TerrainGenerator g) => g.NearestShrine(0, 0, God.Seil)!;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void IlEstDansLeCielEtLaisseLeSolTranquille(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var s = First(g);
        Assert.True(s.Ground > 300);
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        Assert.Equal(bare.HeightAt(s.X, s.Z), g.HeightAt(s.X, s.Z));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OnMonteDuSolJusquÀLAutelEtPartoutSansSauter(int seed)
    {
        var world = new World(seed);
        var s = First(world.Generator);
        Assert.Equal(Block.AutelSeil, world.GetBlock(s.Altar));

        // Le départ : au pied de l'échelle du vent, sur la terre ferme.
        var z = s.Z + 58;
        var ground = world.Generator.HeightAt(s.X, z);
        var reached = Reach(world, s, (s.X, z, 2 * (ground + 1)));

        bool At(int dx, int dy, int dz) =>
            reached.Contains((s.X + dx, s.Z + dz, 2 * (s.Ground + dy))) || reached.Contains((s.X + dx, s.Z + dz, 2 * (s.Ground + dy) + 1));
        var places = new (string Name, int X, int Y, int Z)[]
        {
            ("le quai", 0, -2, 50), ("le parvis", 0, 1, 12), ("l'autel", 0, 2, -11), ("la galerie", -4, 6, -15),
            ("le toit", 10, 11, 0), ("la salle des plumes", -7, -7, -13), ("le jardin de l'île", 0, -16, 10),
            ("l'atelier", 37, 2, 22), ("le dortoir", 39, 6, -23), ("la bibliothèque", -39, 2, 24), ("le jardin des brises", -39, 6, -21),
            ("la tour du guetteur", -1, 16, -46),
        };
        var missing = places.Where(p => !At(p.X, p.Y, p.Z)).Select(p => p.Name).ToList();
        output.WriteLine($"graine {seed} : {s}, sol à {ground}, {reached.Count} cases atteintes, {world.Generator.HeightAt(s.X, s.Z)}");
        Assert.True(missing.Count == 0, $"graine {seed}, hors d'atteinte : {string.Join(", ", missing)}");
    }

    [Fact]
    public void LesChunksSeGénèrentVite()
    {
        var g = new TerrainGenerator(1, 2);
        var s = First(g);
        var bare = new TerrainGenerator(1, 2, new WorldOptions { Structures = false });
        g.Generate(new ChunkPos(s.X / 16, s.Z / 16)); // le dessin, une fois pour toutes
        double with = Time(g), without = Time(bare);
        output.WriteLine($"81 chunks : {with:0} ms avec, {without:0} ms sans constructions");
        Assert.True(with < without * 2.5 + 500, $"{with:0} ms contre {without:0} ms");

        double Time(TerrainGenerator generator)
        {
            var spent = Stopwatch.StartNew();
            for (var dz = -4; dz <= 4; dz++)
            for (var dx = -4; dx <= 4; dx++)
                generator.Generate(new ChunkPos((s.X >> 4) + dx, (s.Z >> 4) + dz));
            return spent.Elapsed.TotalMilliseconds;
        }
    }

    /// <summary>
    /// Tout ce qu'on atteint à pied : on marche de case en case en montant d'un demi-bloc au plus,
    /// et l'on grimpe aux lianes et aux échelles. Une place : sa colonne et la hauteur des pieds en demi-blocs.
    /// </summary>
    private static HashSet<(int X, int Z, int Half)> Reach(World world, Shrine s, (int X, int Z, int Half) from)
    {
        var boxes = new Dictionary<BlockPos, IReadOnlyList<Box>>();
        IReadOnlyList<Box> At(int x, int y, int z)
        {
            var p = new BlockPos(x, y, z);
            if (boxes.TryGetValue(p, out var found)) return found;
            var b = world.GetBlock(p);
            return boxes[p] = !Blocks.IsSolid(b) ? []
                : [.. Blocks.BoxesAt(b, (dx, dz) => world.GetBlock(new BlockPos(x + dx, y, z + dz)))
                    // Seul compte ce qui touche le corps, au milieu de la case.
                    .Where(q => q.X1 > 0.2f && q.X0 < 0.8f && q.Z1 > 0.2f && q.Z0 < 0.8f)];
        }
        bool Clear(int x, int z, int half)
        {
            double feet = half / 2.0, head = feet + 1.8;
            for (var y = (int)Math.Floor(feet); y <= (int)Math.Floor(head); y++)
                if (At(x, y, z).Any(q => y + q.Y1 > feet + 0.01 && y + q.Y0 < head)) return false;
            return true;
        }
        bool Held(int x, int z, int half)
        {
            var feet = half / 2.0;
            for (var y = (int)Math.Floor(feet) - 1; y <= (int)Math.Floor(feet); y++)
                if (At(x, y, z).Any(q => Math.Abs(y + q.Y1 - feet) < 0.07)) return true;
            return false;
        }
        bool Climbs(int x, int z, int half) => ((int[])[half / 2, half / 2 + 1]).Any(y =>
            world.GetBlock(new BlockPos(x, y, z)) is var b && (b == Block.Liane || Blocks.Get(b).Climbable));

        var seen = new HashSet<(int X, int Z, int Half)> { from };
        var todo = new Queue<(int X, int Z, int Half)>([from]);
        void Visit(int x, int z, int half)
        {
            if (Math.Abs(x - s.X) > 60 || z - s.Z is < -62 or > 66 || seen.Contains((x, z, half))) return;
            if (!Clear(x, z, half) || !Held(x, z, half) && !Climbs(x, z, half)) return;
            seen.Add((x, z, half));
            todo.Enqueue((x, z, half));
        }
        while (todo.TryDequeue(out var p))
        {
            foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            foreach (var step in (int[])[1, 0, -1, -2])
                Visit(p.X + dx, p.Z + dz, p.Half + step);
            if (Climbs(p.X, p.Z, p.Half))
                foreach (var step in (int[])[2, 1, -1, -2])
                    Visit(p.X, p.Z, p.Half + step);
        }
        return seen;
    }
}
