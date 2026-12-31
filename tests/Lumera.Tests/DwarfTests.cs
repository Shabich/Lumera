using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

/// <summary>Une cité de la graine 1, chargée une fois pour tous les essais.</summary>
public sealed class DwarfPlace
{
    public readonly TerrainGenerator Generator = new(1, TerrainGenerator.DwarfRelief, new WorldOptions());
    public readonly DwarfCity City;
    public readonly Dictionary<ChunkPos, Chunk> Chunks;

    public DwarfPlace()
    {
        City = Generator.NearestDwarfCity(0, 0)!;
        var list = new List<ChunkPos>();
        for (var cz = (City.Z - 116) >> 4; cz <= (City.Z + 136) >> 4; cz++)
        for (var cx = (City.X - 118) >> 4; cx <= (City.X + 118) >> 4; cx++) list.Add(new(cx, cz));
        Chunks = list.Select(Generator.Generate).ToDictionary(c => c.Pos);
    }

    public Block? At(BlockPos p) => Chunks.TryGetValue(p.Chunk, out var c) ? c.Get(p.X & 15, p.Y, p.Z & 15) : null;
}

public sealed class DwarfTests(DwarfPlace place, ITestOutputHelper output) : IClassFixture<DwarfPlace>
{
    [Fact]
    public void LaCiteEstTrouvableMaisRare()
    {
        output.WriteLine($"Cité : {place.City.X}, {place.City.Floor}, {place.City.Z}, porte {place.City.Gate}");
        for (var seed = 1; seed <= 6; seed++)
        {
            var generator = new TerrainGenerator(seed, TerrainGenerator.DwarfRelief, new WorldOptions());
            var cities = 0;
            for (var j = -2; j < 2; j++)
            for (var i = -2; i < 2; i++)
                if (generator.DwarfCityIn(i, j) is not null) cities++;
            var near = generator.NearestDwarfCity(0, 0)!;
            output.WriteLine($"graine {seed} : {cities} cités sur 16 régions, la plus proche en {near.X}, {near.Z} (porte y {near.Ground})");
            Assert.InRange(cities, 3, 16);
            Assert.True(Math.Sqrt((double)near.X * near.X + (double)near.Z * near.Z) < 2600);
        }
    }

    [Fact]
    public void LesAnciensMondesNEnOntPas() =>
        Assert.Null(new TerrainGenerator(1, TerrainGenerator.FinishRelief, new WorldOptions()).NearestDwarfCity(0, 0));

    [Fact]
    public void LaGenerationResteRapide()
    {
        var before = new TerrainGenerator(1, TerrainGenerator.FinishRelief, new WorldOptions());
        // Chunk par chunk, le meilleur de trois essais : la mesure tient sur une machine chargée.
        double Time(TerrainGenerator g) => place.Chunks.Keys.Sum(pos => Enumerable.Range(0, 3).Min(_ =>
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            g.Generate(pos);
            return watch.Elapsed.TotalMilliseconds;
        })) / place.Chunks.Count;
        var (without, with) = (Time(before), Time(place.Generator));
        output.WriteLine($"{without:F1} ms par chunk sans la cité, {with:F1} ms avec");
        // Comparé au même terrain sans la cité : la mesure tient aussi sur une machine chargée.
        Assert.True(with < without * 1.5 + 6, $"{without:F1} ms sans, {with:F1} ms avec");
    }

    [Fact]
    public void LesChunksSontLesMemesDUneFoisSurLAutre()
    {
        var again = new TerrainGenerator(1, TerrainGenerator.DwarfRelief, new WorldOptions());
        foreach (var pos in place.Chunks.Keys.Where((_, i) => i % 17 == 0))
        {
            var chunk = again.Generate(pos);
            for (var y = 0; y < 320; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                Assert.Equal(place.Chunks[pos].Get(x, y, z), chunk.Get(x, y, z));
        }
    }

    [Fact]
    public void LesVoiesSontDesCircuitsContinusQuOnPeutSuivre()
    {
        Assert.Equal(5, place.City.Tracks.Count);
        var all = new HashSet<BlockPos>();
        foreach (var track in place.City.Tracks)
        {
            foreach (var cell in track.Cells)
            {
                Assert.True(all.Add(cell), $"{track.Name} : voie croisée en {cell}");
                Assert.True(Rails.IsTrack(place.At(cell)!.Value), $"{track.Name} : pas de rail en {cell}, mais {place.At(cell)}");
                Assert.True(Blocks.IsSolid(place.At(cell.Offset(0, -1, 0))!.Value), $"{track.Name} : rail sans appui en {cell}");
                Assert.False(Blocks.IsSolid(place.At(cell.Offset(0, 1, 0))!.Value), $"{track.Name} : voie encombrée en {cell}");
            }
            // En suivant les rails eux-mêmes, on fait le tour et on revient.
            var (at, next) = (track.Cells[0], track.Cells[1]);
            var way = Enumerable.Range(0, 4).Single(w => Rails.Next(place.At, at, w)?.At == next);
            for (var i = 0; i < track.Cells.Count; i++)
            {
                var step = Rails.Next(place.At, at, way);
                Assert.True(step is not null, $"{track.Name} : la voie s'arrête en {at}");
                (at, way) = step.Value;
                Assert.Equal(track.Cells[(i + 1) % track.Cells.Count], at);
            }
        }
    }

    [Fact]
    public void ChaqueLieuOffreUnePlaceDebout()
    {
        Assert.True(place.City.Of(DwarfSpotKind.Mine).Count() >= 14);
        Assert.Equal(8, place.City.Of(DwarfSpotKind.Etal).Count());
        Assert.True(place.City.Of(DwarfSpotKind.Maison).Count() >= 15);
        var bad = new List<string>();
        foreach (var spot in place.City.Spots)
        {
            var below = place.At(spot.Stand.Offset(0, -1, 0))!.Value;
            if (!Blocks.IsSolid(below)) bad.Add($"{spot.Kind} {spot.Stand} : rien sous les pieds ({below})");
            for (var h = 0; h < 2; h++)
                if (place.At(spot.Stand.Offset(0, h, 0)) is { } b && Blocks.IsSolid(b)) bad.Add($"{spot.Kind} {spot.Stand}+{h} : pris par {b}");
            if (spot.Kind == DwarfSpotKind.Mine && place.At(spot.Target) is var ore &&
                ore is not (Block.Houille or Block.FilonCuivre or Block.FilonOr or Block.Lunargent or Block.Cristal))
                bad.Add($"{spot.Kind} {spot.Target} : pas de veine mais {ore}");
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [Fact]
    public void LesGaleriesSontLargesEtEtayees()
    {
        var props = 0;
        foreach (var track in place.City.Tracks)
            for (var i = 1; i < track.Cells.Count - 1; i++)
            {
                var (before, cell, after) = (track.Cells[i - 1], track.Cells[i], track.Cells[i + 1]);
                // En ligne droite et de plain-pied : un bloc libre (ou un étai) de chaque côté du rail.
                if (before.Y != cell.Y || after.Y != cell.Y || before.X != after.X && before.Z != after.Z) continue;
                var (sx, sz) = before.X == after.X ? (1, 0) : (0, 1);
                foreach (var side in (int[])[-1, 1])
                {
                    var b = place.At(cell.Offset(sx * side, 1, sz * side))!.Value;
                    Assert.True(!Blocks.IsOpaque(b), $"{track.Name} : voie serrée en {cell}, {b}");
                }
                if (place.At(cell.Offset(sx * 2, 0, sz * 2)) == Block.EtaiMine) props++;
            }
        Assert.True(props > 20, $"{props} étais seulement");
    }

    /// <summary>De la porte à la grand-place, à pied et sans sauter : on descend bien jusqu'en bas.</summary>
    [Fact]
    public void LEscalierMeneDeLaPorteALaCite()
    {
        var start = place.City.Gate;
        var seen = new HashSet<BlockPos> { start };
        var queue = new Queue<BlockPos>([start]);
        var goal = new BlockPos(place.City.X, place.City.Floor + 1, place.City.Z + 20);
        bool Free(BlockPos p) => place.At(p) is { } b && !Blocks.IsSolid(b) && b != Block.Lave;
        // Une case où l'on tient : deux cases libres sur un appui ; une dalle porte aussi (on est dessus).
        bool Stand(BlockPos p) => Free(p.Offset(0, 1, 0)) && (Free(p) && place.At(p.Offset(0, -1, 0)) is { } under && Blocks.IsSolid(under)
            || place.At(p) is { } slab && Blocks.Get(slab).Shapes is [{ Y1: <= 0.5f }] && Free(p.Offset(0, 2, 0)));
        while (queue.TryDequeue(out var p))
            foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            for (var dy = 1; dy >= -1; dy--)
            {
                var q = p.Offset(dx, dy, dz);
                if (!seen.Contains(q) && Stand(q)) { seen.Add(q); queue.Enqueue(q); }
            }
        output.WriteLine($"le plus bas atteint : {seen.Min(p => p.Y)}, près de {seen.MinBy(p => p.Y)}");
        Assert.Contains(goal, seen);
    }
}
public sealed class RailPlacementTests
{
    private readonly Dictionary<BlockPos, Block> _blocks = [];
    private Block? At(BlockPos p) => _blocks.GetValueOrDefault(p, p.Y < 10 ? Block.Pierre : Block.Air);

    private void Lay(int x, int y, int z, double yaw)
    {
        var p = new BlockPos(x, y, z);
        _blocks[p] = Rails.Placed(At, p, yaw);
        foreach (var (at, block) in Rails.Reshaped(At, p).ToList()) _blocks[at] = block;
    }

    [Fact]
    public void UnRailSeulSuitLeRegard()
    {
        Lay(0, 10, 0, 0);
        Assert.Equal(Block.Rail, At(new(0, 10, 0)));
        Lay(5, 10, 0, Math.PI / 2);
        Assert.Equal(Block.RailEO, At(new(5, 10, 0)));
    }

    [Fact]
    public void LesRailsTournentEtMontent()
    {
        // Vers le nord, puis vers l'est : le coin devient une courbe.
        Lay(0, 10, 2, 0);
        Lay(0, 10, 1, 0);
        Lay(0, 10, 0, 0);
        Lay(1, 10, 0, -Math.PI / 2);
        Assert.Equal(Block.RailES, At(new(0, 10, 0)));
        // Un rail posé une marche plus haut : le précédent se met en pente.
        _blocks[new(2, 10, 0)] = Block.Pierre;
        Lay(2, 11, 0, -Math.PI / 2);
        Assert.Equal(Block.PenteEst, At(new(1, 10, 0)));
        Assert.Equal(new BlockPos(2, 11, 0), Rails.Next(At, new(1, 10, 0), 1)!.Value.At);
    }

    [Fact]
    public void ChaqueRailARaisonDeSesBouts()
    {
        foreach (var block in Enum.GetValues<Block>().Where(Rails.IsTrack))
        {
            Assert.Equal(2, Rails.Ends(block).Length);
            Assert.Equal(Block.Rail, Blocks.Get(block).Item);
        }
        for (var a = 0; a < 4; a++)
        {
            var curve = Rails.Curve(a, (a + 1) % 4);
            Assert.Equal(curve, Rails.Curve((a + 1) % 4, a));
            Assert.Equal([a, (a + 1) % 4], Rails.Ends(curve).Select(e => e.Way));
        }
    }
}
