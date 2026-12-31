namespace Lumera.Core;

/// <summary>
/// Ce que l'on trouve sur et dans les grandes îles des mondes récents : un étang de lumière, des aiguilles de
/// cristal, des fleurs géantes ou un verger de lanternes, des géodes creusées dans la roche, des grappes sous l'île.
/// </summary>
public sealed partial class TerrainGenerator
{
    public enum SkyWonder { Etang, Cristaux, Corolles, Verger }

    /// <summary>La merveille d'une île, ou null : les villages, observatoires et nids gardent la leur.</summary>
    public SkyWonder? WonderOn(in Island island)
    {
        // Demandé pour chaque morceau de l'île : la réponse est gardée.
        if (_wonders.TryGetValue((island.X, island.Z), out var known)) return known;
        var found = FindWonder(island);
        _wonders[(island.X, island.Z)] = found;
        return found;
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), SkyWonder?> _wonders = new();

    private SkyWonder? FindWonder(in Island island)
    {
        if (!HasDecor || island.Radius < 15 || HasSkyVillage(island) || ObservatoryOn(island) is not null ||
            DragonNestOn(island) is not null) return null;
        int x = island.X, z = island.Z, radius = island.Radius;
        if (ShrinesAt(x, z).Any(a => a.Plan.Zone.Covers(x - a.Shrine.X, z - a.Shrine.Z, radius))) return null;
        // La terrasse d'un village aïran voisin couvrirait la merveille.
        for (var j = -1; j <= 1; j++)
        for (var i = -1; i <= 1; i++)
            if (VillageIn(VillageIndex(x) + i, VillageIndex(z) + j) is { People: People.Airan } v &&
                Math.Abs(v.X - x) < VillageRadius + radius && Math.Abs(v.Z - z) < VillageRadius + radius) return null;
        return (SkyWonder)((island.Seed >> 16) % 4);
    }

    private void PlaceSkyWonders(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(oz - IslandReach - IslandCell); cz <= Cell(oz + 15 + IslandReach); cz++)
        for (var cx = Cell(ox - IslandReach - IslandCell); cx <= Cell(ox + 15 + IslandReach); cx++)
        {
            if (IslandIn(cx, cz) is not { } island || !Near(island.X, island.Z, ox, oz, IslandReach)) continue;
            if (WonderOn(island) is not { } wonder) continue;
            switch (wonder)
            {
                case SkyWonder.Etang: SkyPond(chunk, ox, oz, island); break;
                case SkyWonder.Cristaux: CrystalGarden(chunk, ox, oz, island); break;
                case SkyWonder.Corolles:
                    if (HasFinish) BrightBlooms(chunk, ox, oz, island);
                    else GiantBlooms(chunk, ox, oz, island);
                    break;
                default: Orchard(chunk, ox, oz, island); break;
            }
            if (island.Radius >= 22) Geode(chunk, ox, oz, island);
            Pods(chunk, ox, oz, island);
        }
    }

    /// <summary>Dégage le ciel au-dessus d'une colonne du sommet et rend sa hauteur ; null hors de l'île.</summary>
    private int? Clearing(Chunk chunk, int ox, int oz, in Island island, int wx, int wz)
    {
        int x = wx - ox, z = wz - oz;
        if ((uint)x >= 16 || (uint)z >= 16) return null;
        var top = IslandTopAt(island, wx, wz);
        if (!InIsland(island, wx, top - 2, wz)) return null;
        // Les arbres du sommet laissent la place (jusqu'à leurs cimes les plus hautes).
        for (var y = top + 1; y < Math.Min(WorldConst.Height, top + 24); y++) chunk.Set(x, y, z, Block.Air);
        return top;
    }

    /// <summary>La hauteur d'eau d'un étang : la plus basse du pourtour, pour qu'il ne déborde pas.</summary>
    private int PondLevel(in Island island, int x, int z, int radius)
    {
        var level = IslandTopAt(island, x, z);
        foreach (var (cx, cz) in Compass) level = Math.Min(level, IslandTopAt(island, x + cx * (radius + 1) / 100, z + cz * (radius + 1) / 100));
        return level;
    }

    private void SkyPond(Chunk chunk, int ox, int oz, in Island island)
    {
        var radius = Math.Min(9, island.Radius / 2);
        var level = PondLevel(island, island.X, island.Z, radius);
        for (var dz = -radius - 2; dz <= radius + 2; dz++)
        for (var dx = -radius - 2; dx <= radius + 2; dx++)
        {
            int wx = island.X + dx, wz = island.Z + dz;
            var h = Noise.Hash(Seed + 350, wx, 0, wz);
            var d = dx * dx + dz * dz + (int)(h % 5) - 2;
            if (d > (radius + 2) * (radius + 2) || Clearing(chunk, ox, oz, island, wx, wz) is not { } top) continue;
            int x = wx - ox, z = wz - oz;
            if (d <= radius * radius)
            {
                var deep = d < radius * radius / 3 ? 3 : d < radius * radius * 2 / 3 ? 2 : 1;
                for (var y = level + 1; y <= top; y++) chunk.Set(x, y, z, Block.Air);
                for (var y = level; y > level - deep; y--) chunk.Set(x, y, z, Block.Eau);
                chunk.Set(x, level - deep, z, (h >> 8) % 9 == 0 ? Block.Lueur : (h >> 8) % 4 == 0 ? Block.CristalAzur : Block.PierrePlume);
                chunk.Set(x, level - deep - 1, z, Block.RocheCeleste);
                if ((h >> 16) % 100 < 14 && d > 6) chunk.Set(x, level + 1, z, Block.Nenuphar);
                continue;
            }
            // La margelle : pierres claires, mousse et fleurs.
            for (var y = level - 2; y <= Math.Max(level, top); y++)
                if (y >= top - 2) chunk.Set(x, y, z, y == Math.Max(level, top) ? (h >> 24) % 3 == 0 ? Decor(SkyKit, "Pierre brute") : Block.Mousse : Block.Terre);
            var green = (h >> 32) % 100;
            var at = Math.Max(level, top) + 1;
            if (green < 16) chunk.Set(x, at, z, Block.Roseau);
            else if (green < 26) chunk.Set(x, at, z, Block.FleurAzur);
            else if (green < 32) chunk.Set(x, at, z, Decor(SkyKit, "Parterre"));
            else if (green < 34) chunk.Set(x, at, z, Block.ChampignonPhare);
        }
        // Au centre, une source suspendue : un rocher flottant d'où l'eau retombe.
        var high = level + 9;
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
        for (var dy = -3; dy <= 1; dy++)
        {
            if (dx * dx + dz * dz + dy * dy * (dy < 0 ? 1 : 3) > 5) continue;
            Put(chunk, island.X + dx - ox, high + dy, island.Z + dz - oz, dy == 1 ? Block.Mousse : Stone(island.X + dx, high + dy, island.Z + dz));
        }
        for (var y = high - 3; y > level; y--) Put(chunk, island.X - ox, y, island.Z - oz, Block.Eau);
        Put(chunk, island.X - ox, high + 2, island.Z - oz, Block.CristalAzur);
    }

    private void CrystalGarden(Chunk chunk, int ox, int oz, in Island island)
    {
        var count = 7 + island.Radius / 4;
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 351, island.X, i, island.Z);
            var (cx, cz) = Compass[r % 16];
            var far = i == 0 ? 0 : (int)((r >> 4) % (uint)(island.Radius * 2 / 3));
            int bx = island.X + cx * far / 100, bz = island.Z + cz * far / 100;
            var tall = i == 0 ? 14 : 3 + (int)((r >> 16) % 7);
            var (lx, lz) = Compass[(r >> 24) % 16];
            var crystal = (r >> 32) % 3 == 0 ? Block.Cristal : Block.CristalAzur;
            var width = i == 0 ? 2 : tall > 6 ? 1 : 0;
            for (var dz = -width - 1; dz <= width + 1; dz++)
            for (var dx = -width - 1; dx <= width + 1; dx++)
            {
                if (Math.Abs(dx) + Math.Abs(dz) > width + 1 || Clearing(chunk, ox, oz, island, bx + dx, bz + dz) is not { } top) continue;
                chunk.Set(bx + dx - ox, top, bz + dz - oz, Block.PierrePlume);
                if (Math.Abs(dx) + Math.Abs(dz) == width + 1 && Noise.Hash(Seed + 352, bx + dx, i, bz + dz) % 2 == 0)
                    chunk.Set(bx + dx - ox, top + 1, bz + dz - oz, Decor(SkyKit, "Grappe de cristaux", dx & 3));
            }
            var ground = IslandTopAt(island, bx, bz);
            for (var y = 0; y <= tall; y++)
            {
                // La pointe penche et s'affine.
                int px = bx + lx * y / 420, pz = bz + lz * y / 420;
                var w = y > tall * 2 / 3 ? 0 : width;
                for (var dz = -w; dz <= w; dz++)
                for (var dx = -w; dx <= w; dx++)
                    if (Math.Abs(dx) + Math.Abs(dz) <= w && InIsland(island, bx, ground - 2, bz))
                        Put(chunk, px + dx - ox, ground + 1 + y, pz + dz - oz, y == tall || Math.Abs(dx) + Math.Abs(dz) == w && w > 0 ? crystal : Block.PierrePlume);
            }
        }
    }

    private void GiantBlooms(Chunk chunk, int ox, int oz, in Island island)
    {
        var count = 3 + island.Radius / 10;
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 353, island.X, i, island.Z);
            var (cx, cz) = Compass[(i * 16 / count + (int)(r % 3)) % 16];
            var far = i == 0 ? 0 : island.Radius * (35 + (int)((r >> 4) % 30)) / 100;
            int bx = island.X + cx * far / 100, bz = island.Z + cz * far / 100;
            var tall = i == 0 ? 12 : 4 + (int)((r >> 16) % 6);
            var wide = i == 0 ? 6 : 3 + (int)((r >> 24) % 2);
            var ground = IslandTopAt(island, bx, bz);
            if (!InIsland(island, bx, ground - 2, bz)) continue;
            for (var dz = -wide; dz <= wide; dz++)
            for (var dx = -wide; dx <= wide; dx++)
                if (dx * dx + dz * dz <= wide * wide) Clearing(chunk, ox, oz, island, bx + dx, bz + dz);
            void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
            var (lx, lz) = Compass[(r >> 32) % 16];
            int hx = bx, hz = bz;
            for (var y = 1; y <= tall; y++)
            {
                hx = bx + lx * y * y / (tall * 45);
                hz = bz + lz * y * y / (tall * 45);
                Set(hx, ground + y, hz, Block.TroncVoute);
                if (y == tall / 2)
                    foreach (var way in (int[])[-1, 1])
                        for (var k = 1; k <= wide / 2 + 1; k++) Set(hx + way * k, ground + y + k / 2, hz, Block.FeuillageVoute);
            }
            var head = ground + tall + 1;
            var petal = (r >> 40) % 3 == 0 ? Block.FeuillageClair : Block.FeuillageRose;
            for (var dz = -wide; dz <= wide; dz++)
            for (var dx = -wide; dx <= wide; dx++)
            {
                var d = Math.Sqrt(dx * dx + dz * dz);
                // Huit pétales : la coupe est plus longue sur les axes et les diagonales.
                var lobe = dx == 0 || dz == 0 || Math.Abs(dx) == Math.Abs(dz) || Math.Abs(dx) == 1 || Math.Abs(dz) == 1;
                if (d > wide - (lobe ? 0 : 1.6) + 0.3) continue;
                var y = head + (int)(d * d / (wide * 1.6));
                Set(hx + dx, y, hz + dz, d < 1.2 ? Block.Lueur : petal);
                if (d < wide * 0.55) Set(hx + dx, y - 1, hz + dz, Block.FeuillageVoute);
            }
            Set(hx, head + 1, hz, Block.Lueur);
            foreach (var (dx, dz) in ((int, int)[])[(2, 0), (-2, 0), (0, 2), (0, -2)])
            {
                Set(hx + dx, head + 1, hz + dz, Block.FeuillageDore);
                Set(hx + dx, head + 2, hz + dz, Block.LanternePendante);
            }
        }
    }

    private void Orchard(Chunk chunk, int ox, int oz, in Island island)
    {
        const int Step = 7;
        var span = island.Radius / Step;
        for (var j = -span; j <= span; j++)
        for (var i = -span; i <= span; i++)
        {
            var r = Noise.Hash(Seed + 354, island.X + i, 0, island.Z + j);
            int tx = island.X + i * Step, tz = island.Z + j * Step;
            if (i * i + j * j > span * span) continue;
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
            {
                if (Clearing(chunk, ox, oz, island, tx + dx, tz + dz) is not { } top) continue;
                // Entre les arbres, des allées dallées et des parterres.
                var h = Noise.Hash(Seed + 355, tx + dx, 0, tz + dz);
                int x = tx + dx - ox, z = tz + dz - oz;
                if (dx == 3 || dz == 3) { if (h % 5 != 0) chunk.Set(x, top, z, Decor(SkyKit, "Pavés")); }
                else if (h % 100 < 30) chunk.Set(x, top + 1, z, (h >> 8) % 2 == 0 ? Block.FleurAzur : Decor(SkyKit, "Parterre"));
                else if (h % 100 < 45) chunk.Set(x, top + 1, z, Block.HerbeNuage);
            }
            var ground = IslandTopAt(island, tx, tz);
            if (!InIsland(island, tx, ground - 2, tz)) continue;
            var trunk = 3 + (int)(r % 3);
            var leaves = (r >> 8) % 3 == 0 ? Block.FeuillageRose : (r >> 8) % 3 == 1 ? Block.FeuillageDore : Block.FeuillageClair;
            Crown(chunk, tx - ox, ground + trunk + 1, tz - oz, 3, leaves);
            for (var y = 1; y <= trunk; y++) Put(chunk, tx - ox, ground + y, tz - oz, Block.TroncArgent);
            // Des fruits de lumière sous la couronne.
            foreach (var (dx, dz) in ((int, int)[])[(2, 0), (-2, 1), (0, -2), (1, 2)])
                if ((Noise.Hash(Seed + 356, tx + dx, 1, tz + dz) & 1) == 0)
                    for (var y = ground + trunk; y > ground + 2; y--)
                        if ((uint)(tx + dx - ox) < 16 && (uint)(tz + dz - oz) < 16 && chunk.Get(tx + dx - ox, y, tz + dz - oz) == Block.Air &&
                            chunk.Get(tx + dx - ox, y + 1, tz + dz - oz) == leaves)
                        {
                            chunk.Set(tx + dx - ox, y, tz + dz - oz, Block.LanternePendante);
                            break;
                        }
        }
    }

    /// <summary>Une salle ovale dans la roche, ouverte sur le ciel par une galerie : cristaux, mousse et lumière.</summary>
    private void Geode(Chunk chunk, int ox, int oz, in Island island)
    {
        int rx = island.Radius / 2, ry = 5;
        var cy = island.Top - 13;
        var (gx, gz) = Compass[(island.Seed >> 20) % 16];
        for (var dz = -rx; dz <= rx; dz++)
        for (var dx = -rx; dx <= rx; dx++)
        {
            int wx = island.X + dx, wz = island.Z + dz, x = wx - ox, z = wz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            for (var dy = -ry; dy <= ry; dy++)
            {
                var d = (dx * dx + dz * dz) * 100 / (rx * rx) + dy * dy * 100 / (ry * ry) + (int)(Noise.Value3(Seed + 357, wx, cy + dy, wz, 4) / 1500) - 21;
                if (d > 100 || !InIsland(island, wx, cy + dy, wz)) continue;
                var h = Noise.Hash(Seed + 358, wx, cy + dy, wz);
                // La coque : de l'azur serti dans la roche. Le reste est vide.
                chunk.Set(x, cy + dy, z, d > 72 ? h % 5 == 0 ? Block.CristalAzur : h % 11 == 1 ? Block.Cristal : Block.PierrePlume
                    : dy == -ry + 2 ? Block.Mousse : dy < -ry + 2 ? Block.PierrePlume : Block.Air);
            }
            if (chunk.Get(x, cy - ry + 2, z) != Block.Mousse || chunk.Get(x, cy - ry + 3, z) != Block.Air) continue;
            var p = Noise.Hash(Seed + 359, wx, 1, wz) % 100;
            if (p < 10) chunk.Set(x, cy - ry + 3, z, Decor(SkyKit, "Grappe de cristaux", (int)(p & 3)));
            else if (p < 18) chunk.Set(x, cy - ry + 3, z, Block.ChampignonPhare);
            else if (p < 28) chunk.Set(x, cy - ry + 3, z, Block.FleurAzur);
        }
        // La galerie d'entrée, jusqu'au flanc.
        for (var far = rx - 2; far <= island.Radius * 2; far++)
        {
            int wx = island.X + gx * far / 100, wz = island.Z + gz * far / 100;
            var inside = InIsland(island, wx, cy - 1, wz);
            for (var side = -1; side <= 1; side++)
            for (var y = cy - ry + 3; y <= cy + 1; y++)
                Put(chunk, wx + (Math.Abs(gz) > Math.Abs(gx) ? side : 0) - ox, y, wz + (Math.Abs(gz) > Math.Abs(gx) ? 0 : side) - oz, Block.Air);
            if (far % 5 == 0 && inside) Put(chunk, wx - ox, cy + 1, wz - oz, Block.LanternePendante);
            if (!inside && far > rx) break;
        }
        Put(chunk, island.X - ox, cy + ry - 2, island.Z - oz, Block.Lueur);
    }

    /// <summary>Sous l'île : de grosses gousses de lumière au bout de longues tiges.</summary>
    private void Pods(Chunk chunk, int ox, int oz, in Island island)
    {
        for (var i = 0; i < island.Radius / 3; i++)
        {
            var r = Noise.Hash(Seed + 360, island.X, i, island.Z);
            var (cx, cz) = Compass[r % 16];
            var far = (int)((r >> 4) % (uint)(island.Radius * 2 / 3));
            int wx = island.X + cx * far / 100, wz = island.Z + cz * far / 100;
            if (!Near(wx, wz, ox, oz, 2)) continue;
            // Le dessous de la roche à cet endroit.
            var y = island.Top - island.Depth - 10;
            while (y < island.Top - 6 && !InIsland(island, wx, y, wz)) y++;
            if (y >= island.Top - 6) continue;
            var length = 4 + (int)((r >> 16) % 12);
            for (var k = 1; k <= length; k++) Put(chunk, wx - ox, y - k, wz - oz, Block.Racines);
            var at = y - length - 2;
            for (var dz = -1; dz <= 1; dz++)
            for (var dx = -1; dx <= 1; dx++)
            for (var dy = -1; dy <= 1; dy++)
                if (Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz) <= 2)
                    Put(chunk, wx + dx - ox, at + dy, wz + dz - oz, dx == 0 && dz == 0 ? Block.Lueur : Block.FeuillageVoute);
            Put(chunk, wx - ox, at - 2, wz - oz, Block.LanternePendante);
        }
    }
}
