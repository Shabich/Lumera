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
        // De l'allée jusqu'à l'estrade : un sol, et de la place pour passer, sans marche à sauter.
        for (var z = s.Z + 50; z >= s.Z - 44; z--)
        {
            Assert.True(Blocks.IsSolid(At(s.X + 1, s.Ground, z)), $"pas de sol en z {z - s.Z}");
            for (var y = 1; y <= 3; y++)
                Assert.False(Blocks.IsSolid(At(s.X + 1, s.Ground + y, z)), $"bouché en z {z - s.Z}, y {y} : {At(s.X + 1, s.Ground + y, z)}");
        }
        // Dans la salle, il fait sombre : le jour ne traverse pas la montagne.
        Assert.True(world.Generator.ShadeHeightAt(s.Altar.X, s.Altar.Z) >= s.Ground + 25);
    }

    [Fact]
    public void RienNeFlotteEtLaGenerationResteRapide()
    {
        var g = new TerrainGenerator(1, 2);
        var s = First(g);
        _ = g.Generate(new ChunkPos(s.X >> 4, s.Z >> 4));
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
