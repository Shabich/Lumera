namespace Lumera.Core;

public enum RareKind { ArbreMonde, Cimetiere, GolemMontagne }

/// <summary>
/// Les lieux rares : l'arbre-monde (unique), les cimetières de baleines célestes et les golems-montagnes
/// endormis, qu'on escalade et dont on peut rejoindre le cœur. Tout en nombres entiers.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int RareCell = 1024, RareReach = 64, WorldTreeReach = 100;

    public sealed record RarePlace(RareKind Kind, int X, int Ground, int Z);

    private RarePlace? _worldTree;

    /// <summary>Il n'y en a qu'un par monde, à environ 900 blocs de l'origine.</summary>
    public RarePlace WorldTree
    {
        get
        {
            if (_worldTree is { } known) return known;
            var first = (int)(Noise.Hash(Seed + 100, 0, 0, 0) % 16);
            // Il lui faut une vraie colline verte : on tourne autour de l'origine jusqu'à la trouver.
            for (var far = 900; far <= 4000; far += 64)
            for (var turn = 0; turn < 16; turn++)
            {
                var (cx, cz) = Compass[(first + turn) % 16];
                int x = cx * far / 100, z = cz * far / 100, h = HeightAt(x, z);
                // Le calcul donne toujours le même résultat : deux fils peuvent le refaire sans danger.
                if (h is > 196 and < 245 && Meadow(x, z, h)) return _worldTree = new(RareKind.ArbreMonde, x, h, z);
            }
            return _worldTree = new(RareKind.ArbreMonde, 900, HeightAt(900, 0), 0);
        }
    }

    /// <summary>De la prairie tout autour : ni canyon, ni brume, ni lac, ni jungle, ni ravin.</summary>
    private bool Meadow(int x, int z, int height)
    {
        for (var dz = -80; dz <= 80; dz += 40)
        for (var dx = -80; dx <= 80; dx += 40)
        {
            int px = x + dx, pz = z + dz, h = HeightAt(px, pz);
            if (h < height - 20 || h > height + 14 || h <= WorldConst.SeaLevel + 1 ||
                Canyon(px, pz) > 0.05 || Mist(px, pz) > 0.05 || Lake(px, pz) > 0.05 || IsJungle(px, pz)) return false;
        }
        return true;
    }

    /// <summary>Le cimetière ou le golem de cette case de 1024×1024, ou null.</summary>
    public RarePlace? RareIn(int rx, int rz)
    {
        if (!Options.Structures) return null;
        var r = Noise.Hash(Seed + 101, rx, 0, rz);
        var kind = r % 2 == 0 ? RareKind.Cimetiere : RareKind.GolemMontagne;
        // Plusieurs essais dans la case : il faut un terrain sec et pas trop haut.
        for (var i = 0; i < 8; i++)
        {
            var h = Noise.Hash(Seed + 102, rx, i, rz);
            var x = rx * RareCell + 96 + (int)(h % (RareCell - 192));
            var z = rz * RareCell + 96 + (int)((h >> 20) % (RareCell - 192));
            var ground = HeightAt(x, z);
            if (ground is <= 196 or >= 240 || IsLake(x, z) || Canyon(x, z) > 0.3 || Mist(x, z) > 0.3 || IsJungle(x, z) || IsJungle(x + 40, z) || IsJungle(x - 40, z)) continue;
            if (Math.Abs(x - WorldTree.X) < 200 && Math.Abs(z - WorldTree.Z) < 200) continue;
            return new(kind, x, ground, z);
        }
        return null;
    }

    private void PlaceRarePlaces(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)RareCell);
        bool Touches(RarePlace p)
        {
            var reach = p.Kind == RareKind.ArbreMonde ? WorldTreeReach : RareReach;
            return p.X + reach >= ox && p.X - reach <= ox + 15 && p.Z + reach >= oz && p.Z - reach <= oz + 15;
        }

        if (Touches(WorldTree)) BuildWorldTree(chunk, ox, oz, WorldTree);
        if (RareIn(Cell(ox), Cell(oz)) is { } place && Touches(place))
        {
            if (place.Kind == RareKind.Cimetiere) WhaleGraveyard(chunk, ox, oz, place);
            else SleepingGolem(chunk, ox, oz, place);
        }
    }

    /// <summary>Remplit un ellipsoïde ; le choix du bloc peut dépendre de la case (null : on ne touche pas).</summary>
    private static void Ellipsoid(Chunk chunk, int ox, int oz, int cx, int cy, int cz, int rx, int ry, int rz, Func<int, int, int, Block?> block)
    {
        long a = (long)rx * rx, b = (long)ry * ry, c = (long)rz * rz;
        for (var z = Math.Max(0, cz - rz - oz); z <= Math.Min(15, cz + rz - oz); z++)
        for (var x = Math.Max(0, cx - rx - ox); x <= Math.Min(15, cx + rx - ox); x++)
        for (var y = Math.Max(1, cy - ry); y <= Math.Min(WorldConst.Height - 1, cy + ry); y++)
        {
            long dx = x + ox - cx, dy = y - cy, dz = z + oz - cz;
            if (dx * dx * b * c + dy * dy * a * c + dz * dz * a * b > a * b * c) continue;
            if (block(x + ox, y, z + oz) is { } chosen) chunk.Set(x, y, z, chosen);
        }
    }

    /// <summary>
    /// L'arbre-monde : un tronc évasé et cannelé, des racines qui descendent toute la colline, des dizaines
    /// de branches et une couronne large faite de masses de feuilles à quatre étages.
    /// </summary>
    private void BuildWorldTree(Chunk chunk, int ox, int oz, RarePlace p)
    {
        const int Tall = 84, Ribs = 9;
        var g = p.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        bool Outside(double x, double z, double reach) => x + reach < ox || x - reach > ox + 15 || z + reach < oz || z - reach > oz + 15;

        // L'écorce en longues stries de trois tons ; de rares veines de lumière : le réseau de Lumera y affleure.
        Block Bark(int x, int y, int z)
        {
            if (Noise.Value3(Seed + 103, x * 3, y / 2, z * 3, 6) > 60500) return Block.ChapeauLueur;
            var stripe = Noise.Value3(Seed + 111, x * 5, y / 7, z * 5, 7);
            return stripe > 41000 ? Block.Tronc : stripe < 24000 ? Block.TroncSombre : Block.TroncVoute;
        }

        void Wood(double x, double y, double z, double radius, bool root = false)
        {
            if (Outside(x, z, radius + 1)) return;
            var r = Math.Max(1, (int)Math.Round(radius));
            Ellipsoid(chunk, ox, oz, (int)Math.Round(x), (int)Math.Round(y), (int)Math.Round(z), r, r, r,
                (bx, by, bz) => root && Noise.Value3(Seed + 112, bx, by, bz, 4) < 18000 ? Block.RacineAncienne : Bark(bx, by, bz));
        }

        // Le tronc : très évasé au pied, cannelé par les contreforts, légèrement vrillé, et qui s'ouvre en haut.
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            double dx = ox + x - p.X, dz = oz + z - p.Z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d > 34) continue;
            var angle = Math.Atan2(dz, dx);
            for (var h = -8; h <= Tall; h++)
            {
                var radius = h < 24 ? 10.5 + Math.Pow(24 - Math.Max(h, 0), 2) / 52.0
                    : Math.Max(7, 10.5 - (h - 24) / 14.0) + Math.Max(0, h - 70) / 3.0;
                var rib = Math.Pow(Math.Max(0, Math.Cos((angle - h * 0.008) * Ribs)), 2);
                radius *= 1 + rib * (h < 24 ? 0.14 + (24 - Math.Max(h, 0)) / 130.0 : 0.14) - 0.04;
                if (d <= radius) chunk.Set(x, g + h, z, Bark(ox + x, g + h, oz + z));
            }
        }

        // Les racines : elles quittent le tronc en contreforts, serpentent, se divisent et épousent le terrain.
        void Root(double angle, double from, double length, double thick, int seed)
        {
            for (var s = from; s <= length; s += 1.2)
            {
                var bend = angle + Math.Sin(s / 9.0 + seed) * 0.16 + Math.Sin(s / 4.0 + seed * 3) * 0.05;
                double x = p.X + Math.Cos(bend) * s, z = p.Z + Math.Sin(bend) * s;
                var t = thick * (1 - (s - from) / (length - from + 6));
                if (Outside(x, z, t + 2)) continue;
                var ground = HeightAt((int)Math.Round(x), (int)Math.Round(z));
                var top = Math.Max(ground + t * 0.4, g + 24 - (s - 10) * 0.9);
                Wood(x, top, z, t, root: true);
                // Rien ne flotte : sous la racine, un voile de bois jusqu'au sol.
                for (var y = top - t; y >= Math.Max(ground - 1, top - 26); y -= Math.Max(1, t * 0.8))
                    Wood(x, y, z, t * 0.6, root: true);
            }
        }
        for (var i = 0; i < Ribs; i++)
        {
            var angle = i * Math.Tau / Ribs;
            var length = 52 + Noise.Hash(Seed + 113, i, 0, 0) % 26;
            Root(angle, 9, length, 5, i);
            Root(angle + ((i & 1) == 0 ? 0.3 : -0.3), 30, length * 0.85, 2.6, i + 20);
        }

        // Une masse de feuilles : sombre dessous, claire dessus, au bord déchiqueté, avec lianes et lanternes.
        void Clump(int x, int y, int z, int radius, int thick)
        {
            if (Outside(x, z, radius + 1)) return;
            Ellipsoid(chunk, ox, oz, x, y, z, radius, thick, radius, (bx, by, bz) =>
            {
                double ex = bx - x, ey = (by - y) * (double)radius / thick, ez = bz - z;
                var edge = (ex * ex + ey * ey + ez * ez) / (radius * radius);
                var h = Noise.Hash(Seed + 104, bx, by, bz);
                if (edge > 0.68 && h % 4 == 0) return null;
                if (chunk.Get(bx - ox, by, bz - oz) is not (Block.Air or Block.FeuillageVoute or Block.Feuillage or Block.FeuillageClair)) return null;
                var light = by - y + (Noise.Value3(Seed + 114, bx, by, bz, 4) - 32768) / 9000.0;
                return light > thick * 0.45 ? Block.FeuillageClair : light > -thick * 0.2 ? Block.Feuillage : Block.FeuillageVoute;
            });
            for (var lz = Math.Max(oz, z - radius); lz <= Math.Min(oz + 15, z + radius); lz++)
            for (var lx = Math.Max(ox, x - radius); lx <= Math.Min(ox + 15, x + radius); lx++)
            {
                var h = Noise.Hash(Seed + 105, lx, y, lz);
                if (h % 29 != 0 || (lx - x) * (lx - x) + (lz - z) * (lz - z) > radius * radius * 2 / 3) continue;
                var length = 3 + (int)((h >> 8) % 11);
                for (var k = 0; k < length; k++) Set(lx, y - thick - k, lz, Block.Liane);
                if ((h >> 16) % 3 == 0) Set(lx, y - thick - length, lz, Block.LanternePendante);
            }
        }

        // La ramure : chaque masse est portée par une branche courbe partie du tronc.
        void Limb(int tx, int ty, int tz, int from, double thick)
        {
            double mx = p.X + (tx - p.X) * 0.55, my = g + from + (ty - g - from) * 0.8, mz = p.Z + (tz - p.Z) * 0.55;
            for (var k = 0; k <= 60; k++)
            {
                double t = k / 60.0, u = 1 - t;
                Wood(u * u * p.X + 2 * u * t * mx + t * t * tx, u * u * (g + from) + 2 * u * t * my + t * t * ty,
                    u * u * p.Z + 2 * u * t * mz + t * t * tz, thick * (1 - t * 0.75));
            }
        }
        // Quatre étages, du dôme au pourtour : (nombre, distance, hauteur, taille, départ sur le tronc).
        var clumps = new List<(int X, int Y, int Z, int R)>();
        foreach (var (count, out_, height, size, from, ring) in ((int, int, int, int, int, int)[])
                 [(1, 0, 121, 18, 80, 0), (7, 24, 115, 16, 76, 1), (12, 46, 105, 15, 68, 2), (17, 67, 92, 13, 58, 3), (10, 38, 84, 12, 56, 4)])
        {
            for (var i = 0; i < count; i++)
            {
                var h = Noise.Hash(Seed + 115, ring, i, 0);
                var angle = i * Math.Tau / count + ring * 0.7 + (h % 100) / 400.0;
                var far = out_ + (int)((h >> 8) % 7) - 3;
                var x = p.X + (int)Math.Round(Math.Cos(angle) * far);
                var z = p.Z + (int)Math.Round(Math.Sin(angle) * far);
                var y = g + height + (int)((h >> 16) % 9) - 4;
                var r = size + (int)((h >> 24) % 4) - 1;
                if (out_ > 0) Limb(x, y - 2, z, from, ring >= 2 ? 4.2 : 3);
                clumps.Add((x, y, z, r));
            }
        }
        foreach (var (x, y, z, r) in clumps)
        {
            Clump(x, y, z, r, Math.Max(4, r * 2 / 5));
            // Deux bouquets plus petits sur les bords : la silhouette se découpe.
            var h = Noise.Hash(Seed + 116, x, y, z);
            Clump(x + (int)(h % 17) - 8, y + 3 + (int)((h >> 5) % 4), z + (int)((h >> 9) % 17) - 8, r / 2 + 1, 3);
            Clump(x + (int)((h >> 14) % 23) - 11, y - 3, z + (int)((h >> 20) % 23) - 11, r / 2, 3);
        }

        // La salle du cœur, au pied : une entrée au sud, un autel de glyphes.
        Ellipsoid(chunk, ox, oz, p.X, g + 4, p.Z, 7, 5, 7, (x, y, z) => y <= g ? Block.MousseLueur : Block.Air);
        for (var z = p.Z; z <= p.Z + 30; z++)
        for (var x = p.X - 1; x <= p.X + 1; x++)
        for (var y = g + 1; y <= g + 4; y++)
            Set(x, y, z, Block.Air);
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            Set(p.X + dx, g, p.Z + dz, Block.Glyphe);
        for (var y = g + 1; y <= g + 3; y++) Set(p.X, y, p.Z, y == 3 + g ? Block.Cristal : Block.Glyphe);

        WorldTreeStairs(chunk, ox, oz, p);
        HeartSanctuary(chunk, ox, oz, p);
    }

    private void WhaleGraveyard(Chunk chunk, int ox, int oz, RarePlace p)
    {
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        // Trois squelettes immenses, couchés dans des directions différentes.
        foreach (var (dx, dz, ux, uz, size) in ((int, int, int, int, int)[])
                 [(-22, -8, 0, 1, 12), (14, -26, 1, 0, 9), (18, 16, 0, 1, 7)])
        {
            int cx = p.X + dx, cz = p.Z + dz;
            var g = HeightAt(cx, cz);
            int X(int along, int side) => cx + ux * along - uz * side;
            int Z(int along, int side) => cz + uz * along + ux * side;
            for (var along = -size * 2; along <= size * 2; along++)
            {
                Set(X(along, 0), g + 1, Z(along, 0), Block.OsFossile);
                if (along % 4 != 0) continue;
                // Une paire de côtes, en arche assez haute pour passer dessous.
                var half = size - Math.Abs(along) / 4;
                foreach (var s in (int[])[-1, 1])
                {
                    for (var y = 0; y <= half; y++)
                    {
                        var out_ = y < half / 2 ? half * 2 / 3 + y / 2 : half - (y - half / 2) / 2;
                        Set(X(along, s * out_), g + y + 1, Z(along, s * out_), Block.OsFossile);
                        Set(X(along, s * (out_ - 1)), g + y + 1, Z(along, s * (out_ - 1)), Block.OsFossile);
                    }
                    for (var k = 0; k <= half * 2 / 3; k++) Set(X(along, s * k), g + half + 1, Z(along, s * k), Block.OsFossile);
                }
            }
            // Le crâne, et le souffle resté là, pris en cristal.
            var front = size * 2 + 4;
            Ellipsoid(chunk, ox, oz, X(front, 0), g + 3, Z(front, 0), size / 2 + 1, size / 3 + 2, size / 2 + 1,
                (x, y, z) => Block.OsFossile);
            for (var y = 1; y <= 3; y++) Set(X(front + size / 2 + 3, 0), g + y, Z(front + size / 2 + 3, 0), Block.CristalAzur);
        }
        for (var i = 0; i < 40; i++)
        {
            var r = Noise.Hash(Seed + 106, p.X, i, p.Z);
            int x = p.X + (int)(r % 81) - 40, z = p.Z + (int)((r >> 8) % 81) - 40;
            var g = HeightAt(x, z);
            if ((r >> 16) % 3 == 0) Set(x, g + 1, z, Block.Cristal);
            else Set(x, g + 1, z, Block.FleurAzur);
        }
        WhaleMemorial(chunk, ox, oz, p);
    }

    private void SleepingGolem(Chunk chunk, int ox, int oz, RarePlace p)
    {
        var g = p.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        // Sa peau : pierre, plaques d'ardoise, et la mousse sur tout ce qui regarde le ciel.
        Block? Hide(int x, int y, int z)
        {
            var n = Noise.Value3(Seed + 107, x, y, z, 5);
            if (y > g + 9 && n > 30000) return n > 46000 ? Block.Feuillage : Block.Mousse;
            return n > 44000 ? Block.Ardoise : n < 16000 ? Block.PierreMoussue : Block.Pierre;
        }

        // Le corps couché, le dos, la tête posée au sud, les bras et les poings.
        Ellipsoid(chunk, ox, oz, p.X, g, p.Z - 6, 17, 15, 22, Hide);
        Ellipsoid(chunk, ox, oz, p.X, g + 8, p.Z - 14, 13, 13, 13, Hide);
        Ellipsoid(chunk, ox, oz, p.X, g + 4, p.Z + 24, 11, 12, 10, Hide);
        foreach (var s in (int[])[-1, 1])
        {
            Ellipsoid(chunk, ox, oz, p.X + s * 19, g + 3, p.Z - 2, 7, 8, 18, Hide);
            Ellipsoid(chunk, ox, oz, p.X + s * 17, g + 1, p.Z + 22, 8, 8, 9, Hide);
            // Les paupières closes, et l'arcade.
            for (var dx = 2; dx <= 6; dx++)
            {
                Set(p.X + s * dx, g + 8, p.Z + 34, Block.Glyphe);
                Set(p.X + s * dx, g + 10, p.Z + 34, Block.PierreSculptee);
                Set(p.X + s * dx, g + 9, p.Z + 34, Block.Ardoise);
            }
        }
        for (var y = g + 3; y <= g + 8; y++) Set(p.X, y, p.Z + 35, Block.PierreSculptee);
        // Le chemin du cœur : on entre par la bouche.
        for (var z = p.Z - 6; z <= p.Z + 35; z++)
        for (var x = p.X - 1; x <= p.X + 1; x++)
        {
            Set(x, g, z, Block.PierreSculptee);
            for (var y = g + 1; y <= g + 3; y++) Set(x, y, z, Block.Air);
            if ((z - p.Z) % 9 == 0 && x == p.X) Set(x, g, z, Block.Glyphe);
        }
        Ellipsoid(chunk, ox, oz, p.X, g + 5, p.Z - 8, 7, 6, 7, (x, y, z) => y <= g ? Block.PierreSculptee : Block.Air);
        // Le cœur qui bat lentement.
        Ellipsoid(chunk, ox, oz, p.X, g + 5, p.Z - 8, 2, 3, 2, (x, y, z) => Block.ChapeauLueur);
        for (var y = g + 1; y <= g + 2; y++) Set(p.X, y, p.Z - 8, Block.Glyphe);
        GolemShrine(chunk, ox, oz, p);
    }
}
