namespace Lumera.Core;

/// <summary>
/// Les canyons des mondes récents : des parois en gradins à pic, des buttes sur les plateaux, des ponts de roche
/// d'un bord à l'autre, des palmiers au bord de l'eau et de grands cierges fleuris.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int SpanCell = 52, OasisCell = 8, CandleCell = 19;

    /// <summary>L'écart à la ligne de la gorge ; un bord déchiqueté en haut, lisse au fond pour la rivière.</summary>
    private int GorgeAt(int x, int z) => Math.Abs(Noise.Fractal2(Seed + 26, x, z, 170, 2) - 32768);

    private int CarveTiers(int x, int z, int height, double strength)
    {
        // Le plateau, en terrasses franches.
        var plateau = height + (int)(strength * 28);
        plateau -= (int)(strength * (((plateau % 7) + 7) % 7) * 0.9);
        // Des buttes à sommet plat, loin des gorges.
        var gorge = GorgeAt(x, z);
        if (gorge > 6500)
        {
            var butte = Noise.Fractal2(Seed + 320, x, z, 44, 2) + (Noise.Value2(Seed + 321, x, z, 6) - 32768) / 40;
            if (butte > 44500) plateau += (int)(strength * (butte > 47500 ? 19 : 10));
        }
        // Les gradins : trois parois à pic séparées par des replats, au lieu d'une pente.
        var ragged = gorge > 2300 ? gorge + (Noise.Value2(Seed + 322, x, z, 11) - 32768) / 34 + (Noise.Value2(Seed + 323, x, z, 4) - 32768) / 110 : gorge;
        var cut = Math.Clamp((4300 - ragged) / 2000.0, 0, 1);
        var step = cut >= 0.85 ? 1.0 : cut >= 0.55 ? 0.68 : cut >= 0.22 ? 0.34 : 0;
        return plateau + (int)((WorldConst.SeaLevel + 3 - plateau) * step * strength);
    }

    /// <summary>Un pont de roche : son centre, son sens, ses deux portées et la hauteur du tablier.</summary>
    private readonly record struct Bridge(int X, int Z, bool AlongX, int Back, int Front, int Deck, int Floor);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Bridge?> _bridges = new();

    private Bridge? BridgeIn(int cx, int cz) =>
        _bridges.TryGetValue((cx, cz), out var known) ? known : _bridges.GetOrAdd((cx, cz), SearchBridge(cx, cz));

    private Bridge? SearchBridge(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 324, cx, 0, cz);
        // On cherche le fond d'une gorge dans la case.
        for (var i = 0; i < 24; i++)
        {
            var h = Noise.Hash(Seed + 325, cx, i, cz);
            var x = cx * SpanCell + (int)(h % SpanCell);
            var z = cz * SpanCell + (int)((h >> 20) % SpanCell);
            if (Canyon(x, z) < 0.99 || GorgeAt(x, z) > 900) continue;
            var floor = HeightAt(x, z);
            if (floor > WorldConst.SeaLevel + 6) continue;
            // La traversée la plus courte, est-ouest ou nord-sud.
            Bridge? best = null;
            foreach (var alongX in new[] { (r & 1) == 0, (r & 1) != 0 })
            {
                (int Far, int Rim) Reach(int way)
                {
                    for (var far = 2; far <= 26; far++)
                    {
                        var rim = HeightAt(x + (alongX ? way * far : 0), z + (alongX ? 0 : way * far));
                        if (rim >= floor + 16) return (far, rim);
                    }
                    return (0, 0);
                }
                var (back, a) = Reach(-1);
                var (front, b) = Reach(1);
                if (back == 0 || front == 0 || back + front < 10) continue;
                if (best is null || back + front < best.Value.Back + best.Value.Front)
                    best = new(x, z, alongX, back, front, Math.Min(a, b) - 1, floor);
            }
            if (best is not null) return Built(x, z) ? null : best;
        }
        return null;
    }

    private void PlaceCanyonWonders(Chunk chunk, int ox, int oz)
    {
        if (Canyon(ox + 8, oz + 8) <= 0) return;
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);

        for (var cz = Cell(oz - 30, SpanCell); cz <= Cell(oz + 45, SpanCell); cz++)
        for (var cx = Cell(ox - 30, SpanCell); cx <= Cell(ox + 45, SpanCell); cx++)
            if (BridgeIn(cx, cz) is { } bridge) StoneBridge(chunk, ox, oz, bridge);

        // L'oasis du fond : des palmiers sur les berges.
        for (var cz = Cell(oz - TreeReach, OasisCell); cz <= Cell(oz + 15 + TreeReach, OasisCell); cz++)
        for (var cx = Cell(ox - TreeReach, OasisCell); cx <= Cell(ox + 15 + TreeReach, OasisCell); cx++)
        {
            var r = Noise.Hash(Seed + 326, cx, 0, cz);
            if (r % 100 >= 34) continue;
            var x = cx * OasisCell + 1 + (int)((r >> 8) % 6);
            var z = cz * OasisCell + 1 + (int)((r >> 16) % 6);
            var ground = HeightAt(x, z);
            if (WashAt(x, z, ground) != Wash.Bank || Built(x, z)) continue;
            var kind = (r >> 40) % 4 == 0 ? TreeKind.Buisson : TreeKind.Palmier;
            new TreeBuilder(chunk, ox, oz, new TreeSpot(kind, x, ground, z, kind == TreeKind.Buisson ? 2 : 6 + (int)((r >> 24) % 7),
                Noise.Hash(Seed + 327, x, 0, z))).Build();
        }

        // Sur les plateaux : des cierges à plusieurs branches, coiffés d'une fleur.
        for (var cz = Cell(oz - 3, CandleCell); cz <= Cell(oz + 18, CandleCell); cz++)
        for (var cx = Cell(ox - 3, CandleCell); cx <= Cell(ox + 18, CandleCell); cx++)
        {
            var r = Noise.Hash(Seed + 328, cx, 0, cz);
            if (r % 100 >= 45) continue;
            var x = cx * CandleCell + 3 + (int)((r >> 8) % 13);
            var z = cz * CandleCell + 3 + (int)((r >> 16) % 13);
            var ground = HeightAt(x, z);
            if (!IsCanyon(x, z) || ground < WorldConst.SeaLevel + 14 || Built(x, z) ||
                Math.Abs(HeightAt(x + 2, z) - ground) > 1 || Math.Abs(HeightAt(x - 2, z) - ground) > 1) continue;
            Candle(chunk, x - ox, ground, z - oz, r);
        }
    }

    private static void Candle(Chunk chunk, int x, int ground, int z, ulong r)
    {
        var tall = 5 + (int)((r >> 24) % 7);
        void Set(int dx, int y, int dz, Block b) => Put(chunk, x + dx, y, z + dz, b);
        for (var y = 0; y <= tall; y++) Set(0, ground + y, 0, Block.FeuillageVoute);
        Set(0, ground + tall + 1, 0, Block.FeuillageRose);
        var (ax, az) = (r >> 32) % 2 == 0 ? (1, 0) : (0, 1);
        foreach (var way in (int[])[-1, 1])
        {
            var at = 2 + (int)((r >> (way > 0 ? 40 : 48)) % (uint)(tall - 3));
            var up = 2 + (int)((r >> (way > 0 ? 44 : 52)) % 3);
            Set(way * ax, ground + at, way * az, Block.FeuillageVoute);
            for (var y = 0; y <= up; y++) Set(2 * way * ax, ground + at + y, 2 * way * az, Block.FeuillageVoute);
            Set(2 * way * ax, ground + at + up + 1, 2 * way * az, Block.FeuillageRose);
        }
    }

    /// <summary>Le tablier, épais aux deux bouts et mince au milieu, avec des racines qui pendent.</summary>
    private void StoneBridge(Chunk chunk, int ox, int oz, in Bridge b)
    {
        var length = b.Back + b.Front;
        for (var s = -2; s <= length + 2; s++)
        for (var side = -2; side <= 2; side++)
        {
            var along = s - b.Back;
            int wx = b.X + (b.AlongX ? along : side), wz = b.Z + (b.AlongX ? side : along);
            int x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var h = Noise.Hash(Seed + 329, wx, 0, wz);
            // Bords irréguliers.
            if (Math.Abs(side) == 2 && h % 3 == 0) continue;
            var middle = Math.Clamp(1 - Math.Abs(2.0 * s - length) / Math.Max(1, length), 0, 1);
            var rise = (int)Math.Round(2 * middle);
            var thick = 2 + (int)Math.Round((1 - middle) * (1 - middle) * 6) - (Math.Abs(side) == 2 ? 1 : 0);
            var top = b.Deck + rise;
            for (var y = top - thick; y <= top; y++) chunk.Set(x, y, z, CliffStone(Land.Canyon, y, side));
            if (h % 7 < 3) chunk.Set(x, top, z, Block.Mousse);
            if (chunk.Get(x, top + 1, z) == Block.Air)
                if ((h >> 8) % 100 < 12) chunk.Set(x, top + 1, z, Block.HerbeHaute);
                else if (Math.Abs(side) == 2 && (h >> 8) % 100 < 22) chunk.Set(x, top + 1, z, Decor(2, "Rocher", (int)(h >> 20) & 3));
            if ((h >> 16) % 100 < 22)
                for (var k = 1; k <= 2 + (int)((h >> 24) % 8); k++) Hang(chunk, x, top - thick - k, z, Block.Racines);
            if ((h >> 32) % 90 == 0)
            {
                Hang(chunk, x, top - thick - 1, z, Block.Racines);
                Hang(chunk, x, top - thick - 2, z, Block.LanternePendante);
            }
        }
    }
}
