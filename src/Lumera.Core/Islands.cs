namespace Lumera.Core;

/// <summary>
/// Les îles flottantes : de hautes masses de roche découpée, coiffées d'une végétation qui déborde,
/// avec des racines qui pendent, des cascades, des éclats en orbite et des chapelets de rochers.
/// Tout est calculé en nombres entiers : le même monde partout.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int IslandCell = 80, IslandReach = 56;

    public readonly record struct Island(int X, int Z, int Top, int Radius, int Depth, uint Seed);

    public Island? IslandIn(int cx, int cz)
    {
        if (!Options.Islands) return null;
        var r = Noise.Hash(Seed + 9, cx, 0, cz);
        var x = cx * IslandCell + 16 + (int)(r % 48);
        var z = cz * IslandCell + 16 + (int)((r >> 6) % 48);
        // Les îles se rassemblent en archipels, avec de grands ciels libres entre eux.
        if (Noise.Value2(Seed + 10, x, z, 520) < 34000 || (r >> 12) % 100 >= 70) return null;
        var size = (int)((r >> 19) % 100);
        var radius = size < 50 ? 8 + size % 8 : size < 86 ? 16 + size % 9 : 27 + size % 8;
        var depth = radius + radius * (int)((r >> 4) % 100) / 100 + 8;
        // La pointe la plus basse reste au-dessus de 300 : le ciel commence au-dessus des montagnes.
        var top = Math.Max(345, 314 + depth) + (int)((r >> 13) % 40);
        return new Island(x, z, top, radius, depth, Noise.Hash(Seed + 11, cx, 1, cz));
    }

    private int IslandTopAt(in Island island, int wx, int wz) =>
        island.Top + Noise.Value2(Seed + 41, wx, wz, 16) * 7 / 65536 - 3;

    /// <summary>Cette case est-elle dans la roche de l'île ?</summary>
    public bool InIsland(in Island island, int wx, int y, int wz)
    {
        long dx = wx - island.X, dz = wz - island.Z, d2 = dx * dx + dz * dz;
        if (d2 > (long)island.Radius * island.Radius * 2) return false;
        var top = IslandTopAt(island, wx, wz);
        var d = top - y;
        if (d < 0 || d > island.Depth + 10) return false;

        // Le rayon à cette hauteur : épaules arrondies en haut, pointe déchiquetée en bas.
        long ratio = 100 - 78L * d * d / ((long)island.Depth * island.Depth);
        if (d < 3) ratio -= (3 - d) * 6;
        ratio += (Noise.Value3(Seed + 42, wx, y / 3, wz, 6) - 32768) / 850;
        ratio += (Noise.Value3(Seed + 43, wx, y, wz, 3) - 32768) / 4000;
        // Des aiguilles de roche prolongent certaines colonnes vers le bas.
        if (d > island.Depth * 2 / 3 && Noise.Hash(Seed + 44, wx / 2, 0, wz / 2) % 9 == 0) ratio += 16;
        if (ratio <= 0) return false;

        // Contour irrégulier, en centièmes de bloc.
        long radius = island.Radius * 100L;
        radius += radius * (Noise.Value2(Seed + 40, wx, wz, 11) - 32768) / 180000;
        var reach = radius * ratio;
        return d2 * 100_000_000L <= reach * reach;
    }

    private void PlaceIslands(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(oz - IslandReach - IslandCell); cz <= Cell(oz + 15 + IslandReach); cz++)
        for (var cx = Cell(ox - IslandReach - IslandCell); cx <= Cell(ox + 15 + IslandReach); cx++)
        {
            if (IslandIn(cx, cz) is not { } island) continue;
            if (Near(island.X, island.Z, ox, oz, IslandReach))
            {
                Rock(chunk, ox, oz, island);
                Satellites(chunk, ox, oz, island);
                Grove(chunk, ox, oz, island);
                SkyFlora(chunk, ox, oz, island);
                Ledges(chunk, ox, oz, island);
                Cascade(chunk, ox, oz, island);
            }
            if (IslandIn(cx + 1, cz) is { } east) Chain(chunk, ox, oz, island, east);
            if (IslandIn(cx, cz + 1) is { } south) Chain(chunk, ox, oz, island, south);
        }
    }

    private static bool Near(int x, int z, int ox, int oz, int reach) =>
        x + reach >= ox && x - reach <= ox + 15 && z + reach >= oz && z - reach <= oz + 15;

    /// <summary>La roche d'un îlot : strates, veines de pierre-plume et plaques de mousse.</summary>
    private Block Stone(int wx, int y, int wz)
    {
        // De grandes coulées de mousse, étirées vers le bas.
        if (Noise.Value3(Seed + 45, wx, y / 3, wz, 4) > 38000) return Block.Feuillage;
        var band = (y + Noise.Value2(Seed + 46, wx, wz, 23) / 8000) % 17;
        if (band is 0 or 1) return Block.Ardoise;
        if (Noise.Value3(Seed + 47, wx, y, wz, 4) > 53000) return Block.PierrePlume;
        if (y < 200 || Noise.Hash(Seed + 48, wx, y, wz) % 700 == 0) return Block.PierrePlume;
        return band == 9 ? Block.Pierre : Block.RocheCeleste;
    }

    private void Rock(Chunk chunk, int ox, int oz, in Island island)
    {
        var jungle = island.Seed % 2 == 0;
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            long dx = wx - island.X, dz = wz - island.Z;
            if (dx * dx + dz * dz > (long)island.Radius * island.Radius * 2) continue;
            var top = IslandTopAt(island, wx, wz);
            var depth = 0;
            var lowest = -1;
            for (var y = top; y >= top - island.Depth - 10; y--)
            {
                if (!InIsland(island, wx, y, wz))
                {
                    depth = 0;
                    continue;
                }
                var block = depth == 0 && y >= top - 2 ? (jungle ? Block.Mousse : Block.Herbe)
                    : depth < 3 && y >= top - 3 ? Block.Terre : Stone(wx, y, wz);
                chunk.Set(x, y, z, block);
                depth++;
                lowest = y;
            }
            if (lowest < 0) continue;

            // Sous chaque île, des racines et des lianes pendent dans le vide.
            var h = Noise.Hash(Seed + 49, wx, 2, wz);
            if (h % 5 == 0)
            {
                var length = 3 + (int)((h >> 8) % ((h >> 16) % 4 == 0 ? 26u : 10u));
                var vine = (h >> 20) % 3 == 0 ? Block.Liane : Block.Racines;
                for (var k = 1; k <= length; k++) Hang(chunk, x, lowest - k, z, vine);
                if ((h >> 24) % 7 == 0) Hang(chunk, x, lowest - length - 1, z, Block.LanternePendante);
            }
            else if (h % 97 == 1) chunk.Set(x, lowest, z, Block.Cristal);
            else if (h % 61 == 2)
                for (var k = 0; k <= (int)((h >> 9) % 3); k++) Hang(chunk, x, lowest - 1 - k, z, Block.CristalAzur);
        }
    }

    /// <summary>Un bloc de rocher irrégulier, mousseux dessus, avec des racines dessous.</summary>
    private void Boulder(Chunk chunk, int ox, int oz, int bx, int by, int bz, int size)
    {
        if (!Near(bx, bz, ox, oz, size + 1)) return;
        for (var dz = -size; dz <= size; dz++)
        for (var dx = -size; dx <= size; dx++)
        {
            int wx = bx + dx, wz = bz + dz, x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var lowest = int.MaxValue;
            var highest = int.MinValue;
            for (var dy = -size - 1; dy <= size; dy++)
            {
                var limit = size * size + (int)(Noise.Hash(Seed + 50, wx, by + dy, wz) % (uint)(size + 2)) - 1;
                if (dx * dx + dz * dz + dy * dy > limit) continue;
                chunk.Set(x, by + dy, z, Stone(wx, by + dy, wz));
                lowest = Math.Min(lowest, by + dy);
                highest = Math.Max(highest, by + dy);
            }
            if (highest == int.MinValue) continue;
            var h = Noise.Hash(Seed + 51, wx, by, wz);
            if (h % 3 != 0) chunk.Set(x, highest, z, Block.Mousse);
            if (h % 4 == 1) Hang(chunk, x, highest + 1, z, (h >> 8) % 2 == 0 ? Block.Fougere : Block.HerbeHaute);
            if (h % 6 != 2) continue;
            for (var k = 1; k <= 2 + (int)((h >> 12) % 7); k++) Hang(chunk, x, lowest - k, z, Block.Racines);
        }
    }

    // Seize directions, en centièmes : pas de sinus, pour un monde identique partout.
    private static readonly (int X, int Z)[] Compass =
    [
        (100, 0), (92, 38), (71, 71), (38, 92), (0, 100), (-38, 92), (-71, 71), (-92, 38),
        (-100, 0), (-92, -38), (-71, -71), (-38, -92), (0, -100), (38, -92), (71, -71), (92, -38),
    ];

    private void Satellites(Chunk chunk, int ox, int oz, in Island island)
    {
        var count = 3 + island.Radius / 4;
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 52, island.X, i, island.Z);
            var (cx, cz) = Compass[r % 16];
            var far = island.Radius * 115 / 100 + 3 + (int)((r >> 4) % 9);
            var y = island.Top + 4 - (int)((r >> 9) % (uint)(island.Depth + 8));
            Boulder(chunk, ox, oz, island.X + cx * far / 100, y, island.Z + cz * far / 100, 1 + (int)((r >> 17) % 7) / 2);
        }
    }

    /// <summary>Un chapelet de rochers reliés par des lianes, d'une île à sa voisine.</summary>
    private void Chain(Chunk chunk, int ox, int oz, in Island a, in Island b)
    {
        var h = Noise.Hash(Seed + 53, a.X + b.X, 0, a.Z + b.Z);
        int dx = b.X - a.X, dz = b.Z - a.Z;
        var length = Math.Max(Math.Abs(dx), Math.Abs(dz)) + Math.Min(Math.Abs(dx), Math.Abs(dz)) / 2;
        if (h % 2 != 0 || length > 110 || length == 0) return;
        int fromY = a.Top - a.Depth / 3, toY = b.Top - b.Depth / 3;
        for (var s = a.Radius + 3; s < length - b.Radius - 2; s += 5)
        {
            var sag = 14 * s * (length - s) / Math.Max(1, length * length / 4) / 2;
            var r = Noise.Hash(Seed + 54, a.X, s, a.Z);
            int x = a.X + dx * s / length + (int)(r % 3) - 1, z = a.Z + dz * s / length + (int)((r >> 4) % 3) - 1;
            Boulder(chunk, ox, oz, x, fromY + (toY - fromY) * s / length - sag, z, 1 + (int)((r >> 8) % 4) / 2);
        }
    }

    /// <summary>Les arbres et les buissons du sommet : ils débordent largement du bord.</summary>
    private void Grove(Chunk chunk, int ox, int oz, in Island island)
    {
        const int Step = 6;
        var leaves = ((island.Seed >> 4) % 3) switch { 0 => Block.FeuillageVoute, 1 => Block.Feuillage, _ => Block.FeuillageRose };
        var span = island.Radius / Step + 1;
        // Au cœur d'une île à merveille, la place reste libre pour elle.
        var open = WonderOn(island) is not null;
        for (var j = -span; j <= span; j++)
        for (var i = -span; i <= span; i++)
        {
            var r = Noise.Hash(Seed + 55, island.X + i, 3, island.Z + j);
            var tx = island.X + i * Step + (int)(r % 4) - 2;
            var tz = island.Z + j * Step + (int)((r >> 4) % 4) - 2;
            if (!Near(tx, tz, ox, oz, 6)) continue;
            long dx = tx - island.X, dz = tz - island.Z, d2 = dx * dx + dz * dz, r2 = (long)island.Radius * island.Radius;
            if (d2 > r2 * 11 / 10 || (r >> 8) % 8 == 0) continue;
            if (open && d2 < r2 * 7 / 10) continue;
            var ground = IslandTopAt(island, tx, tz);
            if (!InIsland(island, tx, ground - 3, tz)) continue;
            var kind = (r >> 24) % 5 == 0 ? Block.FeuillageVoute : leaves;

            // Au bord : des buissons qui retombent ; au milieu : de vrais arbres.
            if (d2 > r2 / 2)
            {
                Crown(chunk, tx - ox, ground, tz - oz, 2 + (int)((r >> 12) % 2), kind);
                continue;
            }
            var trunk = 3 + (int)((r >> 14) % (island.Radius >= 24 && d2 < r2 / 6 ? 11u : 5u));
            var width = 2 + trunk / 4 + (int)((r >> 20) % 2);
            Crown(chunk, tx - ox, ground + trunk, tz - oz, width, kind);
            Crown(chunk, tx - ox + 2, ground + trunk - 2, tz - oz - 1, width - 1, kind);
            var wood = kind == Block.FeuillageVoute ? Block.TroncVoute : Block.Tronc;
            for (var y = -1; y <= trunk; y++)
                Put(chunk, tx - ox, ground + y, tz - oz, wood);
        }
    }

    /// <summary>La flore qu'on ne trouve que là-haut, sur l'herbe du sommet restée libre.</summary>
    private void SkyFlora(Chunk chunk, int ox, int oz, in Island island)
    {
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            var top = IslandTopAt(island, wx, wz);
            if (chunk.Get(x, top, z) is not (Block.Herbe or Block.Mousse) || !InIsland(island, wx, top, wz) ||
                chunk.Get(x, top + 1, z) != Block.Air) continue;
            var r = Noise.Hash(Seed + 56, wx, 5, wz) % 100;
            // Les fleurs viennent en petites taches, l'herbe partout.
            if (r < 30 && Noise.Value2(Seed + 57, wx, wz, 7) > 40000) chunk.Set(x, top + 1, z, Block.FleurAzur);
            else if (r < 34) chunk.Set(x, top + 1, z, Block.HerbeNuage);
        }
    }

    /// <summary>Des touffes accrochées aux flancs, à toutes les hauteurs.</summary>
    private void Ledges(Chunk chunk, int ox, int oz, in Island island)
    {
        var count = island.Radius * 2;
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 58, island.X, i, island.Z);
            var (cx, cz) = Compass[r % 16];
            var (nx, nz) = Compass[(r % 16 + 1) % 16];
            var mix = (int)((r >> 4) % 4);
            int ux = cx + (nx - cx) * mix / 4, uz = cz + (nz - cz) * mix / 4;
            // Surtout près du sommet, plus rares vers la pointe.
            var down = (int)Math.Min((r >> 8) % (uint)island.Depth, (r >> 16) % (uint)island.Depth);
            var y = island.Top - 2 - down;
            // Le bord de la roche dans cette direction, à cette hauteur.
            var far = island.Radius * 13 / 10;
            while (far > 0 && !InIsland(island, island.X + ux * far / 100, y, island.Z + uz * far / 100)) far--;
            if (far == 0) continue;
            int wx = island.X + ux * far / 100, wz = island.Z + uz * far / 100;
            if (!Near(wx, wz, ox, oz, 3)) continue;
            Crown(chunk, wx - ox, y, wz - oz, 1 + (int)((r >> 24) % 2), (r >> 26) % 5 == 0 ? Block.FeuillageVoute : Block.Feuillage);
        }
    }

    /// <summary>Une boule de feuillage aplatie et dentelée, d'où pendent quelques lianes.</summary>
    private void Crown(Chunk chunk, int x, int y, int z, int radius, Block leaves)
    {
        for (var dz = -radius; dz <= radius; dz++)
        for (var dx = -radius; dx <= radius; dx++)
        {
            if ((uint)(x + dx) >= 16 || (uint)(z + dz) >= 16) continue;
            for (var dy = -radius / 2; dy <= radius * 2 / 3 + 1; dy++)
            {
                var limit = radius * radius + (int)(Noise.Hash(Seed + 56, x + dx, y + dy, z + dz) % 3) - 1;
                if (dx * dx + dz * dz + dy * dy * 3 > limit) continue;
                if (chunk.Get(x + dx, y + dy, z + dz) is Block.Air or Block.Racines or Block.Liane or
                    Block.Fougere or Block.HerbeHaute or Block.HerbeLueur)
                    chunk.Set(x + dx, y + dy, z + dz, leaves);
            }
            var h = Noise.Hash(Seed + 57, x + dx, y, z + dz);
            if (h % 9 != 0) continue;
            for (var k = 1; k <= 2 + (int)((h >> 8) % 6); k++) Hang(chunk, x + dx, y - radius / 2 - k, z + dz, Block.Liane);
        }
    }

    /// <summary>Sur les grandes îles, une source déborde et tombe dans le vide.</summary>
    private void Cascade(Chunk chunk, int ox, int oz, in Island island)
    {
        if (island.Radius < 16 || (island.Seed >> 8) % 3 == 0) return;
        var (cx, cz) = Compass[(island.Seed >> 12) % 16];
        // On marche du centre vers le bord jusqu'à sortir de la roche.
        var edge = island.Radius / 2;
        while (edge < island.Radius * 2 &&
               InIsland(island, island.X + cx * edge / 100, IslandTopAt(island, island.X + cx * edge / 100, island.Z + cz * edge / 100) - 3, island.Z + cz * edge / 100))
            edge++;

        // Le ruisseau, puis la chute.
        for (var s = edge - 9; s <= edge; s++)
        for (var side = 0; side < 2; side++)
        {
            int wx = island.X + cx * s / 100 - cz * side / 71, wz = island.Z + cz * s / 100 + cx * side / 71;
            int x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var surface = IslandTopAt(island, wx, wz);
            if (s < edge)
            {
                for (var y = surface + 4; y > surface; y--)
                    if (chunk.Get(x, y, z) is not (Block.Tronc or Block.TroncVoute)) chunk.Set(x, y, z, Block.Air);
                if (chunk.Get(x, surface, z) != Block.Air) chunk.Set(x, surface, z, Block.Eau);
                continue;
            }
            var fall = island.Depth + 24 + (int)(island.Seed % 20);
            for (var k = 0; k < fall; k++)
                if (chunk.Get(x, surface - k, z) is Block.Air or Block.Racines or Block.Liane)
                    chunk.Set(x, surface - k, z, Block.Eau);
        }
    }
}
