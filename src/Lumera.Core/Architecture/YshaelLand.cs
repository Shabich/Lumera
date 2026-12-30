namespace Lumera.Core;

/// <summary>
/// Le paysage autour de l'arbre d'Yshael : une clairière presque plate qui rejoint le relief en pente douce,
/// les neuf racines qui courent sur le terrain, l'allée de portiques et sa rangée de renards.
/// Tout se calcule à partir de la hauteur naturelle : même graine, même paysage partout.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int YshaelReach = 96, YshaelSouth = 104, YshaelPathFrom = 34, YshaelFlat = 36;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<Shrine, int[]> _yshaelPaths = new();

    /// <summary>De la jungle assez calme autour : on égalise le reste.</summary>
    private (int X, int Ground, int Z, double Score)? YshaelGround(int x, int z)
    {
        var centre = NaturalHeight(x, z);
        if (centre <= WorldConst.SeaLevel + 2 || centre > 236 || !IsJungle(x, z, centre)) return null;
        int sum = 0, low = centre, high = centre, count = 0;
        for (var dz = -32; dz <= 40; dz += 12)
        for (var dx = -32; dx <= 32; dx += 16)
        {
            var h = NaturalHeight(x + dx, z + dz);
            (sum, low, high, count) = (sum + h, Math.Min(low, h), Math.Max(high, h), count + 1);
            if (high - low > 18 || h <= WorldConst.SeaLevel || Canyon(x + dx, z + dz) > 0 || Lake(x + dx, z + dz) > 0.3 || Mist(x + dx, z + dz) > 0.3)
                return null;
        }
        var ground = Math.Max(WorldConst.SeaLevel + 3, (sum + count / 2) / count);
        return (x, ground, z, -(high - low));
    }

    /// <summary>Aucune île du ciel dans la couronne.</summary>
    private bool YshaelOpenSky(int x, int ground, int z)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(z - 90); cz <= Cell(z + 90); cz++)
        for (var cx = Cell(x - 90); cx <= Cell(x + 90); cx++)
            if (IslandIn(cx, cz) is { } i && i.Top - i.Depth - 10 < ground + YshaelDrawing.BeaconY &&
                Math.Abs(i.X - x) < i.Radius + 42 && Math.Abs(i.Z - z) < i.Radius + 42)
                return false;
        return true;
    }

    private int[] YshaelPath(Shrine s) => _yshaelPaths.GetOrAdd(s, key =>
    {
        var path = new int[YshaelSouth - YshaelPathFrom + 1];
        for (var i = 1; i < path.Length; i++)
        {
            var target = NaturalHeight(key.X, key.Z + YshaelPathFrom + i) - key.Ground;
            // Une marche tous les deux blocs au plus ; à la toute fin, on rejoint vite le sol.
            var may = i % 2 == 0 || i > path.Length - 14;
            path[i] = path[i - 1] + (may ? Math.Sign(target - path[i - 1]) : 0);
        }
        // Au bout, le chemin finit exactement sur le terrain.
        var end = NaturalHeight(key.X, key.Z + YshaelSouth) - key.Ground;
        for (var i = 0; i < 24; i++)
            path[^(i + 1)] = Math.Clamp(path[^(i + 1)], end - i, end + i);
        return path;
    });

    private int YshaelLand(Shrine s, int x, int z, int natural)
    {
        var rel = natural - s.Ground;
        var d = Math.Sqrt(x * x + z * z);
        // Un bord brouillé, pour que la clairière ne soit pas un rond parfait.
        if (d > YshaelFlat) d = Math.Max(YshaelFlat, d + (Noise.Value2(Seed + 330, s.X + x, s.Z + z, 11) - 32768) / 4500.0);
        var room = Math.Max(0, d - YshaelFlat) * 0.5 + Sq2(Math.Max(0, d - 70)) * 0.2;
        var land = Math.Clamp(rel, -(int)room, (int)room);

        if (z > YshaelPathFrom && z <= YshaelSouth)
        {
            var p = YshaelPath(s)[z - YshaelPathFrom];
            var side = Math.Max(0, Math.Abs(x) - 3);
            if (z <= YshaelSouth - 5 || side == 0) land = Math.Clamp(land, p - side, p + side);
        }
        return s.Ground + land;
    }

    private void DressYshael(Shrine s, Chunk chunk, int ox, int oz, int[] ground)
    {
        var g = s.Ground;
        var paving = Kit.Find(1, "Pavés").First;
        var mossy = Kit.Find(1, "Briques moussues").First;
        var stair = Kit.Find(1, "Escalier (pavés)").First;
        var pebbles = Kit.Find(1, "Galets").First;

        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z, lx = wx - s.X, lz = wz - s.Z, h = ground[z * 16 + x];
            var d = Math.Sqrt(lx * lx + lz * lz);
            var r = (int)(Noise.Hash(Seed + 331, wx, 0, wz) % 100);
            var path = lz >= YshaelPathFrom && lz <= YshaelSouth && Math.Abs(lx) <= 3;

            // Le tapis de mousse et de fougères de la clairière.
            if (d < 50 && !path)
            {
                if (Noise.Value2(Seed + 332, wx, wz, 9) > 36000 - (int)Math.Max(0, 30 - d) * 500) chunk.Set(x, h, z, Block.Mousse);
                if (r < 5) chunk.Set(x, h + 1, z, Block.Fougere);
                else if (r < 8) chunk.Set(x, h + 1, z, Block.HerbeHaute);
                else if (r < 9) chunk.Set(x, h + 1, z, Block.HerbeLueur);
                else if (r < 10) chunk.Set(x, h + 1, z, (Block)((int)pebbles + (r & 3)));
            }

            YshaelRoots(chunk, x, z, lx, lz, wx, wz, h);

            if (!path) continue;
            var profile = YshaelPath(s);
            var k = lz - YshaelPathFrom;
            var here = profile[k];
            if (h != g + here) continue;
            for (var y = h - 2; y < h; y++) chunk.Set(x, y, z, Block.Pierre);
            chunk.Set(x, h, z, Math.Abs(lx) == 3 ? Block.Mousse : r < 22 ? mossy : paving);
            for (var y = h + 1; y <= h + 3; y++) chunk.Set(x, y, z, Block.Air);
            var south = k + 1 < profile.Length ? profile[k + 1] : here;
            // La marche haute est du côté où le chemin monte.
            if (south == here + 1) chunk.Set(x, h + 1, z, (Block)((int)stair + 2));
            else if (k > 0 && profile[k - 1] == here + 1) chunk.Set(x, h + 1, z, stair);
        }

        YshaelAvenue(s, chunk, ox, oz, ground);
    }

    /// <summary>Les neuf maîtresses racines : elles partent du fût et plongent peu à peu dans le sol, quel qu'il soit.</summary>
    private void YshaelRoots(Chunk chunk, int x, int z, int lx, int lz, int wx, int wz, int h)
    {
        var height = 0.0;
        var reach = lx * lx + lz * lz;
        if (reach is < 14 * 14 or > 52 * 52) return;
        for (var i = 0; i < YshaelDrawing.Nine.Length; i++)
        {
            var (dx, dz) = YshaelDrawing.Nine[i];
            var along = lx * dx + lz * dz;
            var length = i is 0 or 8 ? 44 : i % 3 == 1 ? 50 : 38;
            if (along < 14 || along > length) continue;
            // La racine serpente.
            var wander = (Noise.Value2(Seed + 333 + i, (int)along, 0, 9) - 32768) / 8000.0 * Math.Min(1, (along - 16) / 10);
            var across = Math.Abs(lx * -dz + lz * dx - wander);
            var t = (along - 16) / (length - 16);
            var wide = 3.6 - 2.6 * Math.Max(0, t);
            if (across > wide) continue;
            var tall = (9.5 * Sq2(1 - Math.Max(0, t)) + 1) * Math.Sqrt(1 - Sq2(across / (wide + 0.3)));
            height = Math.Max(height, tall);
        }
        // Jamais dans le porche.
        if (lz > 14 && Math.Abs(lx) <= 4) return;
        var top = (int)Math.Round(height);
        if (top <= 0) return;
        for (var y = h - 2; y <= h + top; y++)
        {
            var vein = Noise.Value3(Seed + 334, wx, y, wz, 5);
            var moss = y == h + top && vein > 34000;
            chunk.Set(x, y, z, moss ? Block.Mousse : vein < 20000 ? Block.RacineAncienne : Block.TroncVoute);
        }
        chunk.Set(x, h + top + 1, z, Noise.Hash(Seed + 335, wx, 0, wz) % 9 == 0 ? Block.Fougere : Block.Air);
    }

    /// <summary>L'allée : neuf portiques rouges, des lanternes de pierre et des renards assis, posés sur le sol.</summary>
    private void YshaelAvenue(Shrine s, Chunk chunk, int ox, int oz, int[] ground)
    {
        var profile = YshaelPath(s);
        var post = Kit.Find(2, "Rondin").First;
        var roof = Kit.Find(2, "Dalle (tuiles)").First;
        var lamp = Kit.Find(2, "Lanterne suspendue").First;
        var plinth = Kit.Find(1, "Socle de colonne").First;
        var brazier = Kit.Find(2, "Brasero").First;

        void Set(int lx, int y, int lz, Block b)
        {
            int x = s.X + lx - ox, z = s.Z + lz - oz;
            if ((uint)x < 16 && (uint)z < 16) chunk.Set(x, y, z, b);
        }
        int Level(int lz) => s.Ground + profile[Math.Clamp(lz - YshaelPathFrom, 0, profile.Length - 1)];
        bool Touches(int lx0, int lx1, int lz0, int lz1) =>
            s.X + lx1 >= ox && s.X + lx0 < ox + 16 && s.Z + lz1 >= oz && s.Z + lz0 < oz + 16;

        for (var n = 0; n < 9; n++)
        {
            var lz = 40 + n * 6;
            if (!Touches(-6, 6, lz - 1, lz + 1)) continue;
            var y = Level(lz);
            foreach (var side in (int[])[-4, 4])
            {
                for (var k = -2; k <= 6; k++) Set(side, y + k, lz, post);
            }
            for (var x = -4; x <= 4; x++) Set(x, y + 5, lz, post);
            for (var x = -5; x <= 5; x++) Set(x, y + 7, lz, post);
            for (var x = -6; x <= 6; x++) Set(x, y + 8, lz, (Block)((int)roof + (Math.Abs(x) == 6 ? 1 : 0)));
            Set(0, y + 6, lz, post);
            Set(-3, y + 4, lz, lamp);
            Set(3, y + 4, lz, lamp);
        }

        foreach (var lz in (int[])[43, 67, 91])
        foreach (var side in (int[])[-7, 7])
        {
            if (!Touches(side - 3, side + 3, lz - 3, lz + 3)) continue;
            var y = Level(lz) + 1;
            // Le socle descend jusqu'au sol, même si le bord de l'allée est en pente.
            for (var k = y - 5; k < y; k++) Set(side, k, lz, Block.TroncVoute);
            YshaelDrawing.SmallFox((x, yy, z, b) => Set(x, yy, z, b), side, y, lz, side < 0 ? 1 : 3);
        }

        foreach (var lz in (int[])[55, 79, 103])
        foreach (var side in (int[])[-6, 6])
        {
            if (!Touches(side, side, lz, lz)) continue;
            var y = Level(lz);
            for (var k = y - 4; k <= y; k++) Set(side, k, lz, Block.Pierre);
            Set(side, y + 1, lz, plinth);
            Set(side, y + 2, lz, brazier);
        }
    }
}
