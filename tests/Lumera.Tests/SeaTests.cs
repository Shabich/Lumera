using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class SeaTests
{
    [Fact]
    public void ArracherUnePlanteMarineLaisseDeLEau()
    {
        var world = new World(1);
        var at = new BlockPos(3, 100, 3);
        world.SetBlock(at, Block.Eau);
        Assert.True(world.SetBlock(at, Block.Algue));
        Assert.True(world.SetBlock(at, Block.Air));
        Assert.Equal(Block.Eau, world.GetBlock(at));
    }

    [Fact]
    public void LaVieDesMersNeSePoseQueDansLEau()
    {
        Assert.True(Rules.Allowed(Block.Eau, Block.CorailRose, Block.Sable));
        Assert.False(Rules.Allowed(Block.Air, Block.CorailRose, Block.Sable));
        Assert.True(Rules.Allowed(Block.Algue, Block.Planches, Block.Sable));
    }

    [Fact]
    public void LesFondsMarinsSontHabitesEtNeCreventPasLaSurface()
    {
        var generator = new TerrainGenerator(1);
        var found = 0;
        for (var cz = -12; cz <= 12; cz++)
        for (var cx = -12; cx <= 12; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            for (var y = 90; y <= WorldConst.SeaLevel + 1; y++)
            {
                if (!Blocks.IsAquatic(chunk.Get(x, y, z))) continue;
                found++;
                Assert.True(y < WorldConst.SeaLevel, $"plante marine à l'air libre en {cx * 16 + x},{y},{cz * 16 + z}");
            }
        }
        Assert.True(found > 200, $"seulement {found} plantes marines");
    }
}

public sealed class RuinTests
{
    [Fact]
    public void ChaqueSorteDeRuineExisteEtSeConstruit()
    {
        var generator = new TerrainGenerator(1);
        var found = new Dictionary<RuinKind, TerrainGenerator.Ruin>();
        for (var cz = -40; cz <= 40 && found.Count < 3; cz++)
        for (var cx = -40; cx <= 40; cx++)
            if (generator.RuinIn(cx, cz) is { } ruin) found.TryAdd(ruin.Kind, ruin);
        for (var cz = -20; cz <= 20; cz++)
        for (var cx = -20; cx <= 20; cx++)
            if (generator.IslandIn(cx, cz) is { } island && generator.ObservatoryOn(island) is { } ruin)
                found.TryAdd(ruin.Kind, ruin);
        Assert.Equal(4, found.Count);
        foreach (var ruin in found.Values)
        {
            var chunk = generator.Generate(new BlockPos(ruin.X, 0, ruin.Z).Chunk);
            var stones = 0;
            for (var y = 1; y < WorldConst.Height; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (chunk.Get(x, y, z) is var b && (b == Block.Glyphe || Blocks.Get(b).Family?.Key == "Veilleurs")) stones++;
            Assert.True(stones > 10, $"{ruin.Kind} en {ruin.X},{ruin.Ground},{ruin.Z} : {stones} pierres");
        }
    }
}

public sealed class ShoalTests
{
    [Fact]
    public void UnBancApparaitEnMerEtResteDansLEau()
    {
        var world = new World(1);
        var generator = world.Generator;
        var (sx, sz) = (from x in Enumerable.Range(-60, 121)
                        from z in Enumerable.Range(-60, 121)
                        where generator.HeightAt(x * 8, z * 8) < WorldConst.SeaLevel - 10
                        orderby x * x + z * z
                        select (x * 8, z * 8)).First();
        for (var cz = -4; cz <= 4; cz++)
        for (var cx = -4; cx <= 4; cx++)
            world.GetBlock(new BlockPos(sx + cx * 16, 1, sz + cz * 16));
        var life = new Wildlife(new Random(5));
        var diver = new Presence(0, sx, WorldConst.SeaLevel, sz, 0);
        for (var i = 0; i < 1200; i++) life.Update(world, [diver], false, 0.05);
        var shoal = life.All.Where(c => c.Species == Species.Etincelle).ToList();
        Assert.NotEmpty(shoal);
        Assert.All(shoal, c => Assert.True(Blocks.IsWater(world.GetBlock(
            new BlockPos((int)Math.Floor(c.X), (int)Math.Floor(c.Y), (int)Math.Floor(c.Z))))));
    }
}

public sealed class GrottoTests
{
    [Fact]
    public void LesGrandesGrottesOntLeursDecors()
    {
        var generator = new TerrainGenerator(1);
        foreach (var (kind, block) in new[] { (TerrainGenerator.Grotto.Champignons, Block.ChapeauLueur),
            (TerrainGenerator.Grotto.Racines, Block.RacineAncienne), (TerrainGenerator.Grotto.Fossiles, Block.OsFossile) })
        {
            var chunks = from cz in Enumerable.Range(-80, 161)
                         from cx in Enumerable.Range(-80, 161)
                         let x = cx * 16 + 8
                         let z = cz * 16 + 8
                         where generator.GrottoAt(x, z) == kind && generator.CavernAt(x, z) is var (floor, room) &&
                               floor > TerrainGenerator.LavaLevel && room >= 10 && floor + room < generator.HeightAt(x, z) - 14
                         select new ChunkPos(cx, cz);
            var found = chunks.Take(25).Any(pos =>
            {
                var chunk = generator.Generate(pos);
                return Enumerable.Range(1, 180).Any(y => Enumerable.Range(0, 256).Any(i => chunk.Get(i % 16, y, i / 16) == block));
            });
            Assert.True(found, kind.ToString());
        }
    }
}

public sealed class SkyTests
{
    [Fact]
    public void LesIlesOntLeurFloreEtLeursCristaux()
    {
        var generator = new TerrainGenerator(1);
        var island = (from cz in Enumerable.Range(-20, 41)
                      from cx in Enumerable.Range(-20, 41)
                      let i = generator.IslandIn(cx, cz)
                      where i is { Radius: >= 27 }
                      select i!.Value).First();
        var found = new HashSet<Block>();
        for (var cz = (island.Z - island.Radius) >> 4; cz <= (island.Z + island.Radius) >> 4; cz++)
        for (var cx = (island.X - island.Radius) >> 4; cx <= (island.X + island.Radius) >> 4; cx++)
        {
            var chunk = generator.Generate(new ChunkPos(cx, cz));
            for (var y = 300; y < WorldConst.Height; y++)
            for (var i = 0; i < 256; i++) found.Add(chunk.Get(i % 16, y, i / 16));
        }
        Assert.Contains(Block.HerbeNuage, found);
        Assert.Contains(Block.FleurAzur, found);
        Assert.Contains(Block.CristalAzur, found);
    }
}

public sealed class OruneTests
{
    [Fact]
    public void LesGeantsOntUnVillageEtSInstallent()
    {
        var world = new World(1);
        var village = (from z in Enumerable.Range(-12, 25)
                       from x in Enumerable.Range(-12, 25)
                       let v = world.Generator.VillageIn(x, z)
                       where v?.People == People.Orune
                       select v).First();
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++)
            world.GetBlock(new BlockPos(village.X + cx * 16, 1, village.Z + cz * 16));
        var wild = new Wildlife(new Random(3));
        for (var i = 0; i < 100; i++) wild.Update(world, [new Presence(0, village.X, village.Ground + 2, village.Z, 0)], false, 0.05);
        Assert.Equal(4, wild.All.Count(c => c.Species == Species.Orune));
        Assert.All(Enum.GetValues<Job>(), job => Assert.NotEmpty(Village.Offers(job, People.Orune)));
        // La porte de la halle du nord : trois cases de large, six de haut, ouverte.
        for (var y = 1; y <= 6; y++) Assert.Equal(Block.Air, world.GetBlock(new BlockPos(village.X, village.Ground + y, village.Z - 9)));
    }
}

public sealed class AiranTests
{
    [Fact]
    public void LePeupleDuCielHabiteDesIles()
    {
        var world = new World(1);
        var village = (from z in Enumerable.Range(-12, 25)
                       from x in Enumerable.Range(-12, 25)
                       let v = world.Generator.VillageIn(x, z)
                       where v?.People == People.Airan
                       select v).First();
        Assert.True(village.Ground > 300);
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++)
            world.GetBlock(new BlockPos(village.X + cx * 16, 1, village.Z + cz * 16));
        var wild = new Wildlife(new Random(3));
        for (var i = 0; i < 100; i++) wild.Update(world, [new Presence(0, village.X, village.Ground + 2, village.Z, 0)], false, 0.05);
        Assert.Equal(4, wild.All.Count(c => c.Species == Species.Airan));
        Assert.All(Enum.GetValues<Job>(), job => Assert.NotEmpty(Village.Offers(job, People.Airan)));
    }
}

public sealed class RarePlaceTests
{
    [Fact]
    public void LesRacinesDeLArbreMondeSEnfoncentSousLeSol()
    {
        var generator = new TerrainGenerator(1);
        var p = generator.WorldTree;
        var wood = new[] { Block.Tronc, Block.TroncSombre, Block.TroncVoute, Block.RacineAncienne };
        var buried = 0;
        for (var cz = -3; cz <= 3; cz++)
        for (var cx = -3; cx <= 3; cx++)
        {
            var chunk = generator.Generate(new ChunkPos((p.X >> 4) + cx, (p.Z >> 4) + cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                int wx = (((p.X >> 4) + cx) << 4) + x, wz = (((p.Z >> 4) + cz) << 4) + z;
                // Loin du tronc, pour ne compter que les racines.
                if ((wx - p.X) * (wx - p.X) + (wz - p.Z) * (wz - p.Z) < 22 * 22) continue;
                if (wood.Contains(chunk.Get(x, generator.HeightAt(wx, wz) - 4, z))) buried++;
            }
        }
        Assert.True(buried > 200, $"{buried} blocs de racine à 4 blocs sous terre");
    }

    [Fact]
    public void LArbreMondeLeCimetiereEtLeGolemSeConstruisent()
    {
        var generator = new TerrainGenerator(1);
        var places = new List<TerrainGenerator.RarePlace> { generator.WorldTree };
        foreach (var kind in new[] { RareKind.Cimetiere, RareKind.GolemMontagne })
            places.Add((from z in Enumerable.Range(-4, 9)
                        from x in Enumerable.Range(-4, 9)
                        let p = generator.RareIn(x, z)
                        where p?.Kind == kind
                        select p).First());
        foreach (var p in places)
        {
            var blocks = new HashSet<Block>();
            for (var dz = -2; dz <= 2; dz++)
            for (var dx = -2; dx <= 2; dx++)
            {
                var chunk = generator.Generate(new ChunkPos((p.X >> 4) + dx, (p.Z >> 4) + dz));
                for (var y = 190; y < 340; y++)
                for (var i = 0; i < 256; i++) blocks.Add(chunk.Get(i % 16, y, i / 16));
            }
            Assert.Contains(p.Kind == RareKind.Cimetiere ? Block.OsFossile : Block.Glyphe, blocks);
        }
    }
}
