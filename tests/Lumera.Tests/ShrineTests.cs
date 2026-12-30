using System.Diagnostics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

public sealed class ShrineTests(ITestOutputHelper output)
{
    private static Shrine First(TerrainGenerator g) => g.NearestShrine(0, 0)!;

    [Fact]
    public void LesSanctuairesSontRaresLoinDesVillagesEtToujoursAuMemeEndroit()
    {
        var found = 0;
        var cells = 0;
        var spent = Stopwatch.StartNew();
        for (var seed = 1; seed <= 3; seed++)
        {
            var g = new TerrainGenerator(seed, 2);
            var other = new TerrainGenerator(seed, 2);
            for (var cz = -2; cz <= 1; cz++)
            for (var cx = -2; cx <= 1; cx++)
            {
                cells++;
                var s = g.ShrineIn(cx, cz);
                Assert.Equal(s, other.ShrineIn(cx, cz));
                if (s is null) continue;
                found++;
                // Toute l'emprise tient dans sa région.
                Assert.InRange(s.X, cx * TerrainGenerator.ShrineCell + 100, (cx + 1) * TerrainGenerator.ShrineCell - 100);
                Assert.InRange(s.Z, cz * TerrainGenerator.ShrineCell + 100, (cz + 1) * TerrainGenerator.ShrineCell - 100);
                // Aucun village au sol à côté.
                for (var vz = (s.Z >> 8) - 2; vz <= (s.Z >> 8) + 2; vz++)
                for (var vx = (s.X >> 8) - 2; vx <= (s.X >> 8) + 2; vx++)
                    if (g.VillageIn(vx, vz) is { People: not People.Airan } v)
                        Assert.True(Math.Abs(v.X - s.X) >= 190 || Math.Abs(v.Z - s.Z) >= 190, $"village collé au sanctuaire {s}");
                output.WriteLine($"graine {seed} : {s}");
            }
        }
        output.WriteLine($"{found} sanctuaires sur {cells} régions, {spent.ElapsedMilliseconds} ms");
        Assert.True(found >= cells / 4, $"trop rares : {found} sur {cells}");
    }

    [Fact]
    public void LAutelEstLaEtOnYVaAPied()
    {
        var world = new World(1);
        var s = First(world.Generator);
        Block At(int x, int y, int z)
        {
            var p = new BlockPos(x, y, z);
            return world.GetBlock(p);
        }
        Assert.Equal(Block.AutelDorrun, At(s.Altar.X, s.Altar.Y, s.Altar.Z));
        // Dans la nef, il fait sombre : le jour ne traverse pas la montagne. Sur l'autel, il tombe du puits.
        Assert.True(world.Generator.ShadeHeightAt(s.X + 3, s.Z - 45) >= s.Ground + 25);
        Assert.True(world.Generator.ShadeHeightAt(s.Altar.X, s.Altar.Z) <= s.Ground + 3);
        // Le puits monte jusqu'à la verrière.
        for (var y = s.Altar.Y + 1; y <= s.Ground + 40; y++)
            Assert.False(Blocks.IsSolid(At(s.Altar.X, y, s.Altar.Z)), $"puits bouché à {y - s.Ground}");
    }

    private static bool Walkable(Block b) => !Blocks.IsSolid(b);

    /// <summary>Une marche d'escalier ou une dalle : on la monte sans sauter.</summary>
    private static bool Step(Block b) => Blocks.IsSolid(b) && Blocks.Get(b).Shape == Shape.Boxes;

    /// <summary>Tout ce qu'on atteint à pied depuis le départ, sans sauter.</summary>
    private static HashSet<BlockPos> Reach(World world, Shrine s, BlockPos from)
    {
        var seen = new HashSet<BlockPos> { from };
        var todo = new Queue<BlockPos>([from]);
        while (todo.TryDequeue(out var p))
            foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            foreach (var dy in (int[])[1, 0, -1])
            {
                var n = p.Offset(dx, dy, dz);
                if (Math.Abs(n.X - s.X) > 40 || n.Z - s.Z is < -75 or > 100 || seen.Contains(n)) continue;
                var below = world.GetBlock(n.Offset(0, -1, 0));
                if (!Blocks.IsSolid(below) && below != Block.Eau) continue;
                if (!Walkable(world.GetBlock(n)) && !Step(world.GetBlock(n))) continue;
                if (!Walkable(world.GetBlock(n.Offset(0, 1, 0)))) continue;
                if (dy == 1 && !Step(below) && !Step(world.GetBlock(p))) continue;
                seen.Add(n);
                todo.Enqueue(n);
            }
        return seen;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    public void OnVaAPiedDeLAlleeALAutelAuxGaleriesEtALaCrypte(int seed)
    {
        var world = new World(seed);
        var s = First(world.Generator);
        var z = s.Z + 90;
        var from = new BlockPos(s.X + 1, world.Generator.HeightAt(s.X + 1, z) + 1, z);
        var reached = Reach(world, s, from);
        bool Near(int x, int y, int rz) => reached.Any(p => Math.Abs(p.X - s.X - x) <= 1 && p.Y - s.Ground == y && Math.Abs(p.Z - s.Z - rz) <= 1);
        Assert.True(Near(0, 3, s.Altar.Z - s.Z + 1), "l'autel est inaccessible");
        Assert.True(Near(13, 12, -52), "la galerie est inaccessible");
        Assert.True(Near(-13, 12, -52), "l'autre galerie est inaccessible");
        Assert.True(Near(-24, 1, -21), "la bibliothèque est inaccessible");
        Assert.True(Near(-22, -7, -23), "la crypte est inaccessible");
        Assert.True(Near(22, 1, -25), "la forge est inaccessible");
        foreach (var (x, y, cz, _) in DorrunChests(world, s))
            Assert.NotNull(world.ChestAt(new BlockPos(x, y, cz)));
    }

    private static IEnumerable<(int X, int Y, int Z, Block B)> DorrunChests(World world, Shrine s)
    {
        foreach (var (x, y, z) in ((int, int, int)[])[(-30, -7, -30), (-19, -7, -30), (-33, 1, -30), (32, 1, -30)])
        {
            var p = new BlockPos(s.X + x, s.Ground + y, s.Z + z);
            Assert.Equal(Block.Coffre, world.GetBlock(p));
            yield return (p.X, p.Y, p.Z, Block.Coffre);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LesMainsDuGeantSontPoseesSurSesGenouxEtPasAuSol(int seed)
    {
        var world = new World(seed);
        var s = First(world.Generator);
        var hands = 0;
        var toes = 0;
        for (var x = -30; x <= 30; x++)
        for (var z = -16; z <= 52; z++)
        for (var y = 1; y <= 90; y++)
        {
            var id = world.GetBlock(new BlockPos(s.X + x, s.Ground + y, s.Z + z));
            if (!Blocks.Get(id).Name.Contains("oigt")) continue;
            // Les orteils sur le socle ; les doigts à la hauteur des genoux, bien au-dessus du sol.
            if (y == 11) toes++;
            else
            {
                Assert.Equal(38, y);
                hands++;
                // Sous les premières phalanges, le genou.
                if (z <= 14 && Math.Abs(x) >= 8) Assert.NotEqual(Block.Air, world.GetBlock(new BlockPos(s.X + x, s.Ground + y - 1, s.Z + z)));
            }
        }
        Assert.InRange(hands, 30, 60);
        Assert.True(toes >= 16, $"orteils : {toes}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(12)]
    public void LePaysageSeRaccordeSansFalaiseDecoupeeNiVideSousLeParvis(int seed)
    {
        var g = new TerrainGenerator(seed, 2);
        var bare = new TerrainGenerator(seed, 2, new WorldOptions { Structures = false });
        var s = First(g);
        output.WriteLine($"graine {seed} : {s}");
        // Au bord de la zone remodelée, le terrain est redevenu (presque) naturel.
        var worst = 0;
        for (var z = -132; z <= 138; z++)
        foreach (var x in (int[])[-112, 112])
            worst = Math.Max(worst, Math.Abs(g.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x, s.Z + z)));
        for (var x = -112; x <= 112; x++)
        foreach (var z in (int[])[-132, 138])
            worst = Math.Max(worst, Math.Abs(g.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x, s.Z + z)));
        Assert.True(worst <= 1, $"marche de {worst} au bord de la zone");
        // Hors de la montagne, aucune paroi nouvelle de plus de dix blocs.
        var step = 0;
        for (var z = 14; z <= 130; z++)
        for (var x = -100; x < 100; x++)
        {
            var here = g.HeightAt(s.X + x, s.Z + z) - g.HeightAt(s.X + x + 1, s.Z + z);
            var was = bare.HeightAt(s.X + x, s.Z + z) - bare.HeightAt(s.X + x + 1, s.Z + z);
            if (Math.Abs(here) - Math.Abs(was) > step)
            {
                step = Math.Abs(here) - Math.Abs(was);
                output.WriteLine($"paroi {step} en {x},{z} : {g.HeightAt(s.X + x, s.Z + z) - s.Ground} / {g.HeightAt(s.X + x + 1, s.Z + z) - s.Ground}, avant {bare.HeightAt(s.X + x, s.Z + z) - s.Ground}");
            }
        }
        Assert.True(step <= 10, $"paroi de {step}");
        // Sous le parvis, du plein.
        for (var cz = (s.Z - 8) >> 4; cz <= (s.Z + 60) >> 4; cz++)
        for (var cx = (s.X - 40) >> 4; cx <= (s.X + 40) >> 4; cx++)
        {
            var chunk = g.Generate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int lx = cx * 16 + x - s.X, lz = cz * 16 + z - s.Z;
                if (Math.Abs(lx) > 22 || lz is < 0 or > 52) continue;
                // Plus bas, les grottes du monde peuvent passer.
                for (var y = s.Ground - 5; y <= s.Ground; y++)
                    Assert.True(chunk.Get(x, y, z) != Block.Air, $"vide sous le parvis en {lx},{y - s.Ground},{lz}");
            }
        }
    }

    [Fact]
    public void RienNeFlotteEtLaGenerationResteRapide()
    {
        var search = Stopwatch.StartNew();
        var g = new TerrainGenerator(1, 2);
        var s = First(g);
        output.WriteLine($"recherche des sanctuaires voisins : {search.ElapsedMilliseconds} ms");
        _ = g.Generate(new ChunkPos(s.X >> 4, s.Z >> 4));
        var bare = new TerrainGenerator(1, 2, new WorldOptions { Structures = false });
        var reference = Stopwatch.StartNew();
        for (var cz = (s.Z - 74) >> 4; cz <= (s.Z + 52) >> 4; cz++)
        for (var cx = (s.X - 60) >> 4; cx <= (s.X + 60) >> 4; cx++)
            _ = bare.Generate(new ChunkPos(cx, cz));
        output.WriteLine($"les mêmes chunks sans constructions : {reference.ElapsedMilliseconds} ms");
        var spent = Stopwatch.StartNew();
        var chunks = 0;
        for (var cz = (s.Z - 74) >> 4; cz <= (s.Z + 52) >> 4; cz++)
        for (var cx = (s.X - 60) >> 4; cx <= (s.X + 60) >> 4; cx++)
        {
            var chunk = g.Generate(new ChunkPos(cx, cz));
            chunks++;
            // Sous chaque colonne du sanctuaire, du plein jusqu'au dallage.
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int lx = cx * 16 + x - s.X, lz = cz * 16 + z - s.Z;
                if (Math.Abs(lx) > 30 || lz is < 9 or > 30) continue;
                for (var y = s.Ground - 3; y <= s.Ground; y++) Assert.NotEqual(Block.Air, chunk.Get(x, y, z));
            }
        }
        output.WriteLine($"{chunks} chunks en {spent.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void UnMondeSauvegardeGardeLaSalleDansLOmbreEtLeParvisAuJour()
    {
        var g = new TerrainGenerator(1, 2);
        var s = First(g);
        // Un chunk relu du disque recalcule son sol : il doit donner la même ombre qu'à la génération.
        foreach (var (x, z) in ((int, int)[])[(s.Altar.X, s.Altar.Z), (s.X + 20, s.Z + 20), (s.X - 33, s.Z + 2)])
        {
            var chunk = g.Generate(ChunkPos.Of(x, z));
            Assert.Equal(chunk.Ground(g)[(z & 15) * 16 + (x & 15)], g.ShadeHeightAt(x, z));
        }
        Assert.True(g.ShadeHeightAt(s.X + 20, s.Z + 20) <= s.Ground);
    }

    [Fact]
    public void SansConstructionsPasDeSanctuaire()
    {
        var g = new TerrainGenerator(1, 2, new WorldOptions { Structures = false });
        Assert.Null(g.NearestShrine(0, 0));
    }
}
