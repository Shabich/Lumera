namespace Lumera.Core;

/// <summary>
/// Le paysage autour d'un sanctuaire. La montagne n'est pas un objet posé : c'est le terrain lui-même
/// qui monte, puis redescend vers le relief du monde. Le parvis est entaillé en terrasses ou porté par
/// un remblai, et l'allée suit la pente. Tout se calcule à partir de la hauteur naturelle : même graine,
/// même paysage sur toutes les machines.
/// </summary>
public sealed partial class TerrainGenerator
{
    /// <summary>Au-delà, le terrain n'est plus touché.</summary>
    private const int LandX = 112, LandNorth = -132, LandSouth = 138;
    private const int PathFrom = DorrunPlan.MaxZ, PathHalf = 3;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<Shrine, int[]> _paths = new();

    /// <summary>La hauteur de l'allée (au-dessus du dallage), du parvis jusqu'au terrain.</summary>
    private int[] PathOf(Shrine s) => _paths.GetOrAdd(s, key =>
    {
        var path = new int[LandSouth - PathFrom + 1];
        for (var i = 1; i < path.Length; i++)
        {
            var target = NaturalHeight(key.X, key.Z + PathFrom + i) - key.Ground;
            // Une marche tous les deux blocs au plus ; à la toute fin, on rejoint vite le sol.
            var may = i % 2 == 0 || i > path.Length - 20;
            path[i] = path[i - 1] + (may ? Math.Sign(target - path[i - 1]) : 0);
        }
        return path;
    });

    /// <summary>La demi-largeur du sol aplani devant la niche.</summary>
    private static int CourtHalf(int z) => z <= -8 ? 43 : z <= 8 ? 50 : z <= 30 ? 38 : 38 - (z - 30) * 2 / 3;

    /// <summary>La hauteur du sol après le sanctuaire ; <paramref name="x"/> et <paramref name="z"/> sont relatifs à lui.</summary>
    private int ShrineLand(Shrine s, int x, int z, int natural)
    {
        var rel = natural - s.Ground;
        var a = Math.Abs(x);

        // La distance au parvis, un peu brouillée pour que les bords ne soient pas des droites.
        double ox = Math.Max(0, a - CourtHalf(Math.Clamp(z, -16, PathFrom))), oz = Math.Max(0, Math.Max(z - PathFrom, -16 - z));
        var d = Math.Sqrt(ox * ox + oz * oz);
        if (d > 0) d = Math.Max(0, d + (Noise.Value2(Seed + 310, s.X + x, s.Z + z, 9) - 32768) / 6000.0 * Math.Min(1, d / 5));

        // En creusant, des terrasses de six de haut ; en remblai, des ressauts de trois.
        var land = rel > 0 ? Math.Min(rel, (int)((d + 1) / 6) * 6 + (d >= 1 ? 1 : 0))
            : Math.Max(rel, -(int)((d + 1) / 3) * 3);

        var massif = Massif(s, x, z);
        if (massif > 0)
        {
            var sunk = Math.Min(0, land) * Math.Max(0, 1 - massif / 30.0);
            land = Math.Max(land, (int)(massif + sunk));
        }

        if (z > PathFrom)
        {
            var p = PathOf(s)[Math.Min(z, LandSouth) - PathFrom];
            var side = Math.Max(0, a - PathHalf);
            // Les derniers blocs de la zone s'effacent dans le relief.
            if (z <= LandSouth - 6 || side == 0) land = Math.Clamp(land, p - side, p + side);
        }
        return s.Ground + land;
    }

    /// <summary>La montagne qui abrite le géant : des épaules, des pics et une crête qui se fond derrière.</summary>
    private double Massif(Shrine s, int x, int z)
    {
        var a = Math.Abs(x);
        // La niche et la façade restent libres.
        if (z >= -16 && a <= 43) return 0;
        var h = 0.0;
        var u = a / 82.0;
        if (u < 1) h = 84 * (1 - u * u * u);
        if (z < -40) h *= Math.Sqrt(Math.Max(0, 1 - Sq2((-40 - z) / 68.0)));
        // Devant, une falaise par paliers de chaque côté de l'arche.
        var front = -9 + Math.Max(0, a - 50) * 6 / 5;
        h *= Ease((front + 6 - z) / 18.0);
        // Les deux épaules qui encadrent le parvis, arrondies jusqu'au sol.
        // Leur contour est tordu et leurs flancs ont des vires, où la forêt s'accroche.
        double bendA = a + (Noise.Value2(Seed + 316, s.X + x, s.Z + z, 13) - 32768) / 3200.0,
            bendZ = z + (Noise.Value2(Seed + 317, s.X + x, s.Z + z, 13) - 32768) / 2600.0;
        var out_ = Sq2((bendA - 60) / 28.0) + Sq2((bendZ + 10) / 40.0);
        if (out_ < 1)
        {
            var spur = 50 * (1 - out_) * Ease((a - 43) / 11.0 + 0.3);
            h = Math.Max(h, spur * 0.6 + Math.Floor(spur / 8) * 8 * 0.4);
        }
        foreach (var (px, pz, tall, wide) in ((int, int, int, int)[])[(-29, -36, 104, 25), (27, -46, 96, 24), (-4, -52, 90, 26), (44, -30, 80, 18), (-48, -42, 76, 20), (-60, -70, 46, 22), (58, -62, 52, 22)])
        {
            var d = Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)) / wide;
            if (d < 1 && z < -8) h = Math.Max(h, tall * (1 - d * d * 0.55 - d * 0.2) * Ease((-8 - z) / 10.0 + (a < 44 ? 1 : 0)) * Ease((1 - d) * 4));
        }
        if (h <= 0) return 0;
        int wx = s.X + x, wz = s.Z + z;
        var rough = (Noise.Value2(Seed + 311, wx, wz, 17) - 32768) / 2600.0 + (Noise.Value2(Seed + 312, wx, wz, 6) - 32768) / 8000.0
            // Des arêtes et des couloirs qui descendent la pente.
            - Math.Abs(Noise.Value2(Seed + 313, wx, wz, 11) - 32768) / 3400.0 + 3;
        return Math.Clamp(h + rough * Math.Min(1, h / 16), 0, 106);
    }

    private static double Sq2(double v) => v * v;

    /// <summary>De 0 à 1, sans cassure aux deux bouts.</summary>
    private static double Ease(double v) => v <= 0 ? 0 : v >= 1 ? 1 : v * v * (3 - 2 * v);

    /// <summary>
    /// L'habillage du terrain remodelé : la roche à nu sur les pentes, des murs de soutènement autour du parvis,
    /// la neige en haut, des éboulis et des lianes au pied des falaises, les marches de l'allée.
    /// </summary>
    private void DressShrineLand(Chunk chunk, int ox, int oz, int[] ground)
    {
        if (ShrineIn(ShrineIndex(ox), ShrineIndex(oz)) is not { } s) return;
        if (ox + 15 < s.X - LandX || ox > s.X + LandX || oz + 15 < s.Z + LandNorth || oz > s.Z + LandSouth) return;
        var g = s.Ground;
        Span<int> around = stackalloc int[18 * 18];
        for (var z = -1; z <= 16; z++)
        for (var x = -1; x <= 16; x++)
            around[(z + 1) * 18 + x + 1] = (uint)x < 16 && (uint)z < 16 ? ground[z * 16 + x] : HeightAt(ox + x, oz + z);

        var snow = Kit.Find(7, "Pierre brute").First;
        var wall = Kit.Find(8, "Grandes dalles").First;
        var frieze = Kit.Find(2, "Frise").First;
        var scree = Kit.Find(3, "Rocher").First;
        var pebbles = Kit.Find(3, "Galets").First;

        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z, lx = wx - s.X, lz = wz - s.Z, h = ground[z * 16 + x];
            if (Math.Abs(lx) > LandX || lz < LandNorth || lz > LandSouth) continue;
            var natural = NaturalHeight(wx, wz);
            var i = (z + 1) * 18 + x + 1;
            int low = Math.Min(Math.Min(around[i - 1], around[i + 1]), Math.Min(around[i - 18], around[i + 18]));
            int high = Math.Max(Math.Max(around[i - 1], around[i + 1]), Math.Max(around[i - 18], around[i + 18]));
            int drop = h - low, rise = high - h;
            var r = (int)(Noise.Hash(Seed + 314, wx, 0, wz) % 100);
            var path = lz > PathFrom && Math.Abs(lx) <= PathHalf;

            if (h != natural)
            {
                var court = Math.Abs(lx) <= CourtHalf(Math.Clamp(lz, -16, PathFrom)) + 9 && lz is > -10 and < PathFrom + 9;
                var rocky = drop >= 3 || h - g > 46 && drop >= 2;
                var snowy = h - g > 68 + Noise.Value2(Seed + 315, wx, wz, 8) / 5000;
                if (rocky)
                {
                    var masonry = court && h - g is > 0 and <= 13 && h < natural;
                    for (var y = Math.Max(1, h - drop - 2); y <= h; y++)
                        chunk.Set(x, y, z, masonry ? (y == h ? frieze : wall) : DorrunPlan.Rock(lx, y - g, lz));
                }
                if (snowy)
                {
                    chunk.Set(x, h, z, snow);
                    if (r < 50) chunk.Set(x, h - 1, z, snow);
                }
                else if (!rocky && h - g > 40 && r < 40)
                    chunk.Set(x, h, z, r < 14 ? Block.Mousse : DorrunPlan.Rock(lx, h - g, lz));
                if (rocky || snowy) chunk.Set(x, h + 1, z, Block.Air);
                // Les rebords verdissent par touffes.
                else if (r < 14) chunk.Set(x, h + 1, z, r < 9 ? Block.HerbeHaute : Block.Fougere);
            }

            // Au pied des parois : des éboulis, des rochers et la mousse.
            if (rise >= 4 && !path && lz > -20)
            {
                if (r % 10 < 3)
                {
                    chunk.Set(x, h + 1, z, r % 10 == 0 ? (Block)((int)scree + (r & 3)) : (Block)((int)pebbles + (r & 3)));
                    if (r % 20 == 0) chunk.Set(x, h, z, Block.PierreMoussue);
                }
                // Des lianes pendent le long de la paroi.
                else if (r % 10 == 3 && h - g < 40)
                    for (var y = h + 1 + r % 3; y <= Math.Min(high, h + 3 + r % 7); y++)
                        chunk.Set(x, y, z, Block.Liane);
            }

            if (!path) continue;
            // L'allée : des pavés, et une marche à chaque changement de hauteur.
            var profile = PathOf(s);
            int k = Math.Min(lz, LandSouth) - PathFrom, here = profile[k];
            if (h != g + here) continue;
            for (var y = h - 2; y < h; y++) chunk.Set(x, y, z, Block.Pierre);
            chunk.Set(x, h, z, Math.Abs(lx) == PathHalf ? frieze : (Block)((int)Kit.Find(3, r < 20 ? "Briques moussues" : "Pavés").First));
            chunk.Set(x, h + 1, z, Block.Air);
            chunk.Set(x, h + 2, z, Block.Air);
            var south = k + 1 < profile.Length ? profile[k + 1] : here;
            var stair = Kit.Find(3, "Escalier (pavés)").First;
            // La marche haute est du côté où le chemin monte.
            if (south == here + 1) chunk.Set(x, h + 1, z, (Block)((int)stair + 2));
            else if (profile[k - 1] == here + 1) chunk.Set(x, h + 1, z, stair);
        }

        // Des bornes et des lanternes le long de l'allée.
        foreach (var lz in (int[])[60, 72, 84, 96, 108])
        foreach (var lx in (int[])[-PathHalf - 1, PathHalf + 1])
        {
            int x = s.X + lx - ox, z = s.Z + lz - oz;
            if ((uint)x >= 16 || (uint)z >= 16) continue;
            var h = ground[z * 16 + x];
            chunk.Set(x, h + 1, z, Kit.Find(8, "Socle de colonne").First);
            chunk.Set(x, h + 2, z, Kit.Find(2, "Brasero").First);
        }
    }

    /// <summary>Là où aucun arbre ne pousse : le parvis, l'allée, le sommet et le puits de lumière.</summary>
    private bool ShrineKeepsClear(int x, int z)
    {
        if (ShrineIn(ShrineIndex(x), ShrineIndex(z)) is not { } s) return false;
        int lx = Math.Abs(x - s.X), lz = z - s.Z;
        return lx <= 50 && lz is >= -24 and <= 64 || lx <= 9 && lz > 0 && lz <= LandSouth
            || lx <= 10 && Math.Abs(lz - DorrunPlan.SummitZ) <= 10 || lx <= 5 && Math.Abs(lz + 63) <= 5;
    }

    /// <summary>Sur la montagne d'un sanctuaire : 0 ailleurs, 1 en pente douce, 2 en paroi.</summary>
    private int ShrineSlope(int x, int z, int ground)
    {
        if (ShrineIn(ShrineIndex(x), ShrineIndex(z)) is not { } s || Math.Abs(x - s.X) > LandX || z - s.Z < LandNorth || z - s.Z > LandSouth)
            return 0;
        var steep = Math.Max(Math.Max(Math.Abs(HeightAt(x + 2, z) - ground), Math.Abs(HeightAt(x - 2, z) - ground)),
            Math.Max(Math.Abs(HeightAt(x, z + 2) - ground), Math.Abs(HeightAt(x, z - 2) - ground)));
        return steep > 6 ? 2 : 1;
    }
}
