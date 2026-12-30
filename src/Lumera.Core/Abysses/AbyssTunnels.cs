using System.Collections.Concurrent;

namespace Lumera.Core;

/// <summary>Une station des fonds : le grand dôme d'air et sa tour d'accès, au sol Floor.</summary>
public readonly record struct SeaStation(int X, int Floor, int Z, uint Seed)
{
    public const int Radius = 9, Rise = 8, ShaftOffset = 12;
    public int ShaftX => X + ShaftOffset;
}

/// <summary>Un refuge : une petite cloche d'air où l'on entre par son voile.</summary>
public readonly record struct SeaRefuge(int X, int Floor, int Z, uint Seed);

/// <summary>
/// Les galeries d'air. Tout est bâti de la même façon : on dit quelles cases sont à l'intérieur, et toute
/// case voisine d'une case intérieure devient paroi. Rien ne peut donc fuir, même aux raccords.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int StationCell = 208, RefugeCell = 88;

    private readonly ConcurrentDictionary<(int, int), SeaStation?> _stations = new();
    private readonly ConcurrentDictionary<(int, int), SeaRefuge?> _refuges = new();
    private readonly ConcurrentDictionary<(int, int, bool), Gallery?> _galleries = new();

    /// <summary>Une galerie : ses points tous les blocs, avec la hauteur de son sol.</summary>
    public sealed record Gallery((int X, int Floor, int Z)[] Path, int MinX, int MaxX, int MinZ, int MaxZ);

    private bool DeepEnough(int x, int z, int depth) => HeightAt(x, z) <= WorldConst.SeaLevel - depth && Lake(x, z) < 0.2;

    public SeaStation? StationIn(int cx, int cz) =>
        HasAbysses && Options.Structures ? _stations.GetOrAdd((cx, cz), key => FindStation(key.Item1, key.Item2)) : null;

    private SeaStation? FindStation(int cx, int cz)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var r = Noise.Hash(Seed + 320, cx, attempt, cz);
            var x = cx * StationCell + 30 + (int)((r >> 6) % (StationCell - 60));
            var z = cz * StationCell + 30 + (int)((r >> 17) % (StationCell - 60));
            if (!DeepEnough(x, z, AbyssDepth + 2)) continue;
            var floor = 0;
            var low = WorldConst.Height;
            var fits = true;
            for (var dz = -12; dz <= 12 && fits; dz += 3)
            for (var dx = -12; dx <= 18 && fits; dx += 3)
            {
                if (dx * dx + dz * dz > 144 && (dx < 9 || Math.Abs(dz) > 6)) continue;
                var h = HeightAt(x + dx, z + dz);
                fits = h <= WorldConst.SeaLevel - AbyssDepth + 4;
                floor = Math.Max(floor, h + 1);
                low = Math.Min(low, h + 1);
            }
            // Sur un fond assez égal : un dôme perché sur un haut socle aurait l'air d'un donjon.
            if (!fits || floor - low > 7 || floor + SeaStation.Rise + 3 > WorldConst.SeaLevel || Lake(x, z) > 0.2 || NearStack(x, z, 14)) continue;
            return new SeaStation(x, floor, z, r);
        }
        return null;
    }

    public SeaRefuge? RefugeIn(int cx, int cz)
    {
        if (!HasAbysses || !Options.Structures) return null;
        return _refuges.GetOrAdd((cx, cz), key =>
        {
            var r = Noise.Hash(Seed + 321, key.Item1, 0, key.Item2);
            if (r % 100 >= 55) return null;
            var x = key.Item1 * RefugeCell + 14 + (int)((r >> 7) % (RefugeCell - 28));
            var z = key.Item2 * RefugeCell + 14 + (int)((r >> 17) % (RefugeCell - 28));
            if (!DeepEnough(x, z, AbyssDepth)) return null;
            var floor = 0;
            for (var dz = -5; dz <= 5; dz++)
            for (var dx = -5; dx <= 6; dx++)
                floor = Math.Max(floor, HeightAt(x + dx, z + dz) + 1);
            if (floor + 7 > WorldConst.SeaLevel || floor - HeightAt(x, z) > 4) return null;
            return NearStation(x, z, 24) || NearGallery(x, z, 10) || NearStack(x, z, 8) ? null : new SeaRefuge(x, floor, z, r);
        });
    }

    /// <summary>La galerie qui part de la station de cette case vers l'est (ou le sud), ou null.</summary>
    public Gallery? GalleryIn(int cx, int cz, bool east) =>
        HasAbysses && Options.Structures ? _galleries.GetOrAdd((cx, cz, east), key => FindGallery(key.Item1, key.Item2, key.Item3)) : null;

    private Gallery? FindGallery(int cx, int cz, bool east)
    {
        if (StationIn(cx, cz) is not { } a || StationIn(east ? cx + 1 : cx, east ? cz : cz + 1) is not { } b) return null;
        return Route(a, b, east) ?? Route(a, b, !east);
    }

    /// <summary>Deux branches droites ; le sol suit le fond sans marche de plus d'un bloc tous les deux pas.</summary>
    private Gallery? Route(SeaStation a, SeaStation b, bool xFirst)
    {
        var points = new List<(int X, int Z)> { (a.X, a.Z) };
        var (x, z) = (a.X, a.Z);
        void Walk(bool alongX)
        {
            while (alongX ? x != b.X : z != b.Z)
            {
                if (alongX) x += Math.Sign(b.X - x); else z += Math.Sign(b.Z - z);
                points.Add((x, z));
            }
        }
        Walk(xFirst);
        Walk(!xFirst);

        var n = points.Count;
        var floor = new double[n];
        for (var i = 0; i < n; i++)
        {
            var (px, pz) = points[i];
            var high = 0;
            if (Math.Abs(px - a.X) + Math.Abs(pz - a.Z) <= SeaStation.Radius) high = a.Floor;
            else if (Math.Abs(px - b.X) + Math.Abs(pz - b.Z) <= SeaStation.Radius) high = b.Floor;
            else
            {
                if (Lake(px, pz) > 0.2) return null;
                for (var dz = -2; dz <= 2; dz += 2)
                for (var dx = -2; dx <= 2; dx += 2)
                    high = Math.Max(high, HeightAt(px + dx, pz + dz) + 1);
                if (high > WorldConst.SeaLevel - 22) return null;
            }
            floor[i] = high;
        }
        for (var i = 1; i < n; i++) floor[i] = Math.Max(floor[i], floor[i - 1] - 0.5);
        for (var i = n - 2; i >= 0; i--) floor[i] = Math.Max(floor[i], floor[i + 1] - 0.5);
        if ((int)floor[0] != a.Floor || (int)floor[n - 1] != b.Floor) return null;

        var path = new (int X, int Floor, int Z)[n];
        for (var i = 0; i < n; i++)
        {
            if (floor[i] + 5 >= WorldConst.SeaLevel) return null;
            path[i] = (points[i].X, (int)floor[i], points[i].Z);
        }
        return new(path, Math.Min(a.X, b.X) - 3, Math.Max(a.X, b.X) + 3, Math.Min(a.Z, b.Z) - 3, Math.Max(a.Z, b.Z) + 3);
    }

    private static int CellOf(int a, int size) => (int)Math.Floor(a / (double)size);

    private bool NearStation(int x, int z, int reach)
    {
        for (var j = CellOf(z - reach - 20, StationCell); j <= CellOf(z + reach + 20, StationCell); j++)
        for (var i = CellOf(x - reach - 20, StationCell); i <= CellOf(x + reach + 20, StationCell); i++)
            if (StationIn(i, j) is { } s && Math.Abs(z - s.Z) <= reach && x - s.X >= -reach && x - s.ShaftX <= reach) return true;
        return false;
    }

    private IEnumerable<Gallery> GalleriesNear(int x0, int z0, int x1, int z1)
    {
        // Une galerie peut partir d'une case à l'ouest ou au nord.
        for (var j = CellOf(z0, StationCell) - 1; j <= CellOf(z1, StationCell); j++)
        for (var i = CellOf(x0, StationCell) - 1; i <= CellOf(x1, StationCell); i++)
            foreach (var east in (bool[])[true, false])
                if (GalleryIn(i, j, east) is { } g && g.MaxX >= x0 && g.MinX <= x1 && g.MaxZ >= z0 && g.MinZ <= z1)
                    yield return g;
    }

    private bool NearGallery(int x, int z, int reach)
    {
        foreach (var g in GalleriesNear(x - reach, z - reach, x + reach, z + reach))
            foreach (var p in g.Path)
                if (Math.Abs(p.X - x) <= reach && Math.Abs(p.Z - z) <= reach) return true;
        return false;
    }

    /// <summary>Vrai là où une construction des fonds prendra la place : ni varech, ni coquille, ni épave.</summary>
    public bool AbyssReserved(int x, int z, int margin)
    {
        if (!HasAbysses || !Options.Structures) return false;
        if (NearStation(x, z, 13 + margin) || NearGallery(x, z, 3 + margin) || NearStack(x, z, margin)) return true;
        for (var j = CellOf(z - margin - 8, RefugeCell); j <= CellOf(z + margin + 8, RefugeCell); j++)
        for (var i = CellOf(x - margin - 8, RefugeCell); i <= CellOf(x + margin + 8, RefugeCell); i++)
            if (RefugeIn(i, j) is { } f && Math.Abs(f.X - x) <= 7 + margin && Math.Abs(f.Z - z) <= 7 + margin) return true;
        foreach (var (dx, dz) in ((int, int)[])[(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)])
            if (RuinIn(CellOf(x, RuinCell) + dx, CellOf(z, RuinCell) + dz) is { Kind: RuinKind.CiteEngloutie } city &&
                Math.Abs(city.X - x) <= 20 + margin && Math.Abs(city.Z - z) <= 20 + margin) return true;
        return NearWreck(x, z, margin);
    }

    // ---------- Le dessin ----------

    private enum Hall : byte { Dome, Gallery, Shaft, Refuge }

    /// <summary>Un morceau d'intérieur sur une colonne : de Y0 à Y1.</summary>
    private readonly record struct Span(short Y0, short Y1, Hall Hall, short Along, sbyte Side, int Floor);

    private void PlaceAirWorks(Chunk chunk, int ox, int oz)
    {
        if (!HasAbysses || !Options.Structures) return;
        // Les colonnes du chunk et leur bordure d'une case.
        List<Span>?[] spans = null!;
        void Add(int wx, int wz, int y0, int y1, Hall hall, int along, int side, int floor)
        {
            int i = wx - ox + 1, k = wz - oz + 1;
            if ((uint)i >= 18 || (uint)k >= 18 || y1 < y0) return;
            spans ??= new List<Span>?[18 * 18];
            (spans[k * 18 + i] ??= []).Add(new((short)y0, (short)y1, hall, (short)along, (sbyte)side, floor));
        }
        // Un dôme : une demi-boule un peu aplatie posée sur son sol.
        void Dome(int x, int floor, int z, double radius, double rise, Hall hall)
        {
            var r = (int)radius;
            for (var dz = -r; dz <= r; dz++)
            for (var dx = -r; dx <= r; dx++)
            {
                var d = (dx * dx + dz * dz) / (radius * radius);
                if (d >= 1) continue;
                Add(x + dx, z + dz, floor + 1, floor + (int)(rise * Math.Sqrt(1 - d)), hall, Math.Abs(dx), dz == 0 ? 0 : Math.Sign(dz), floor);
            }
        }

        var stations = new List<SeaStation>();
        for (var j = CellOf(oz - 24, StationCell); j <= CellOf(oz + 24, StationCell); j++)
        for (var i = CellOf(ox - 24, StationCell); i <= CellOf(ox + 24, StationCell); i++)
            if (StationIn(i, j) is { } s && s.ShaftX + 9 >= ox && s.X - 12 <= ox + 15 && s.Z + 12 >= oz && s.Z - 12 <= oz + 15)
                stations.Add(s);

        foreach (var s in stations)
        {
            Dome(s.X, s.Floor, s.Z, 8.6, SeaStation.Rise - 0.5, Hall.Dome);
            // Le couloir vers la tour, puis le puits jusqu'au-dessus des vagues.
            for (var u = 6; u <= SeaStation.ShaftOffset; u++)
            for (var v = -1; v <= 1; v++)
                Add(s.X + u, s.Z + v, s.Floor + 1, s.Floor + (v == 0 ? 3 : 2), Hall.Gallery, u, v, s.Floor);
            for (var dz = -2; dz <= 2; dz++)
            for (var dx = -2; dx <= 2; dx++)
                if (dx * dx + dz * dz <= 5) Add(s.ShaftX + dx, s.Z + dz, s.Floor + 1, WorldConst.SeaLevel + 6, Hall.Shaft, dx, dz, s.Floor);
        }

        foreach (var g in GalleriesNear(ox - 3, oz - 3, ox + 18, oz + 18))
            for (var i = 0; i < g.Path.Length; i++)
            {
                var (px, floor, pz) = g.Path[i];
                if (px < ox - 3 || px > ox + 18 || pz < oz - 3 || pz > oz + 18) continue;
                for (var dz = -1; dz <= 1; dz++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    // Trois de large, la voûte plus basse sur les bords.
                    var (before, after) = (g.Path[Math.Max(0, i - 1)], g.Path[Math.Min(g.Path.Length - 1, i + 1)]);
                    var alongX = Math.Abs(after.X - before.X) >= Math.Abs(after.Z - before.Z);
                    var side = alongX ? dz : dx;
                    Add(px + dx, pz + dz, floor + 1, floor + (side == 0 ? 4 : 3), Hall.Gallery, i, side, floor);
                }
            }

        var refuges = new List<SeaRefuge>();
        for (var j = CellOf(oz - 8, RefugeCell); j <= CellOf(oz + 23, RefugeCell); j++)
        for (var i = CellOf(ox - 8, RefugeCell); i <= CellOf(ox + 23, RefugeCell); i++)
            if (RefugeIn(i, j) is { } f && f.X + 7 >= ox && f.X - 7 <= ox + 15 && f.Z + 7 >= oz && f.Z - 7 <= oz + 15)
            {
                refuges.Add(f);
                Dome(f.X, f.Floor, f.Z, 4.7, 4.6, Hall.Refuge);
            }

        if (spans is null) return;

        Span? Inside(int i, int k, int y)
        {
            if (spans[k * 18 + i] is not { } list) return null;
            foreach (var s in list)
                if (y >= s.Y0 && y <= s.Y1) return s;
            return null;
        }

        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int low = int.MaxValue, high = 0;
            foreach (var (di, dk) in ((int, int)[])[(1, 1), (0, 1), (2, 1), (1, 0), (1, 2)])
                if (spans[(z + dk) * 18 + x + di] is { } list)
                    foreach (var s in list)
                        (low, high) = (Math.Min(low, s.Y0), Math.Max(high, s.Y1));
            if (high == 0) continue;
            var ground = HeightAt(ox + x, oz + z);
            for (var y = low - 1; y <= high + 1; y++)
            {
                if (Inside(x + 1, z + 1, y) is not null) { chunk.Set(x, y, z, Block.Air); continue; }
                var near = Inside(x, z + 1, y) ?? Inside(x + 2, z + 1, y) ?? Inside(x + 1, z, y) ?? Inside(x + 1, z + 2, y)
                    ?? Inside(x + 1, z + 1, y - 1) ?? Inside(x + 1, z + 1, y + 1);
                if (near is { } n) chunk.Set(x, y, z, Wall(n, ox + x, y, oz + z));
            }
            // Le socle : la paroi basse ne reste jamais en porte-à-faux sur les creux.
            var floorSpan = spans[(z + 1) * 18 + x + 1]?.MinBy(s => s.Y0);
            if (floorSpan is { } base0)
                for (var y = ground + 1; y < base0.Floor; y++)
                    if ((x + ox & 3) == 0 && (z + oz & 3) == 0 || base0.Floor - ground <= 3 || base0.Hall != Hall.Gallery) chunk.Set(x, y, z, Block.BriqueAbysse);
        }

        foreach (var s in stations) FurnishStation(chunk, ox, oz, s);
        foreach (var f in refuges) FurnishRefuge(chunk, ox, oz, f);
    }

    private static Block Wall(Span s, int x, int y, int z)
    {
        var floor = y <= s.Floor;
        switch (s.Hall)
        {
            case Hall.Dome:
            {
                if (floor) return (Math.Abs(s.Along) % 6 == 4 && s.Side == 0) ? Block.LampeNacre : (x + z & 1) == 0 && s.Along % 3 == 0 ? Block.BriqueAbysse : Block.PaveNacre;
                if (y == s.Floor + 1) return Block.BriqueAbysse;
                var rib = s.Side == 0 || s.Along == 0 || y == s.Floor + 5;
                return rib ? Block.Nacre : Block.VerreDesFonds;
            }
            case Hall.Gallery:
                if (floor) return s.Side != 0 ? Block.PaveNacre : s.Along % 9 == 4 ? Block.LampeNacre : Block.BriqueAbysse;
                return s.Along % 6 == 0 ? Block.Nacre : Block.VerreDesFonds;
            case Hall.Shaft:
                if (floor) return Block.BriqueAbysse;
                if (y > WorldConst.SeaLevel + 6) return Block.Nacre;
                if (y > WorldConst.SeaLevel) return Block.Nacre;
                return (y - s.Floor) % 6 is 3 or 4 ? Block.VerreDesFonds : Block.BriqueAbysse;
            default:
                if (floor) return (x + z & 3) == 0 ? Block.BriqueAbysse : Block.PaveNacre;
                if (y == s.Floor + 1) return Block.Nacre;
                return s.Side == 0 || s.Along == 0 ? Block.NacreRose : Block.VerreDesFonds;
        }
    }

    private void FurnishStation(Chunk chunk, int ox, int oz, SeaStation s)
    {
        void At(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        int f = s.Floor, sea = WorldConst.SeaLevel;
        // Au centre, la fontaine de lumière.
        foreach (var (dx, dz) in ((int, int)[])[(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)]) At(s.X + dx, f + 1, s.Z + dz, Block.Nacre);
        At(s.X, f + 2, s.Z, Block.LampeNacre);
        // Le coin du repos, l'établi et le four.
        At(s.X - 5, f + 1, s.Z - 4, Block.Lit);
        At(s.X - 4, f + 1, s.Z - 4, Block.Lit);
        At(s.X - 4, f + 1, s.Z + 4, Block.Etabli);
        At(s.X - 5, f + 1, s.Z + 4, Block.Four);
        At(s.X - 3, f + 1, s.Z + 5, Block.Tonneau);
        At(s.X + 3, f + 1, s.Z + 5, Block.Table);
        At(s.X + 4, f + 1, s.Z + 5, Block.Chaise);
        Treasure(chunk, ox, oz, s.X + 3, f + 1, s.Z - 5, (Abysses.Conque, 1), (Items.Pain, 4), ((int)Block.Torche, 8), ((int)Block.VoileDAir, 2), (Abysses.Perle, 2));
        // Deux sorties vers le large, au nord et à l'ouest : on traverse le voile.
        for (var k = 0; k <= 1; k++)
        {
            for (var v = -1; v <= 1; v++) { At(s.X + v, f + 1 + k, s.Z - 9, Block.VoileDAir); At(s.X - 9, f + 1 + k, s.Z + v, Block.VoileDAir); }
        }
        for (var v = -1; v <= 1; v++)
        {
            At(s.X + v, f + 3, s.Z - 9, Block.Nacre);
            At(s.X - 9, f + 3, s.Z + v, Block.Nacre);
        }
        // Des anneaux de nacre ceinturent la tour, avec une lampe à chaque point cardinal.
        for (var y = f + 12; y < sea - 2; y += 9)
            for (var dz = -4; dz <= 4; dz++)
            for (var dx = -4; dx <= 4; dx++)
                if (dx * dx + dz * dz is > 12 and <= 18) At(s.ShaftX + dx, y, s.Z + dz, dx == 0 || dz == 0 ? Block.LampeNacre : Block.Nacre);
        // L'échelle de la tour, contre la paroi nord du puits, et un palier de temps en temps.
        var ladder = Kit.Find(0, "Échelle").First;
        for (var y = f + 1; y <= sea; y++) At(s.ShaftX, y, s.Z - 2, ladder);
        for (var y = f + 8; y < sea - 3; y += 8)
        {
            At(s.ShaftX - 2, y, s.Z, Block.LampeNacre);
            At(s.ShaftX + 2, y, s.Z, Block.LampeNacre);
        }
        // Le palier du haut : un plancher à fleur d'eau, percé pour l'échelle, et le quai tout autour.
        for (var dz = -7; dz <= 7; dz++)
        for (var dx = -7; dx <= 7; dx++)
        {
            var d = dx * dx + dz * dz;
            if (d <= 5) { if (dx != 0 || dz != -2) At(s.ShaftX + dx, sea, s.Z + dz, Block.PaveNacre); }
            else if (d is > 12 and <= 40) At(s.ShaftX + dx, sea, s.Z + dz, d > 30 ? Block.BriqueAbysse : Block.BoisEpave);
        }
        At(s.ShaftX, sea, s.Z - 2, ladder);
        // La porte sur le quai, et trois fenêtres.
        for (var y = sea + 1; y <= sea + 2; y++)
        {
            At(s.ShaftX + 3, y, s.Z, Block.Air);
            At(s.ShaftX + 2, y, s.Z, Block.Air);
        }
        foreach (var (dx, dz) in ((int, int)[])[(-3, 0), (0, 3), (0, -3)])
            for (var y = sea + 3; y <= sea + 4; y++) At(s.ShaftX + dx, y, s.Z + dz, Block.VerreDesFonds);
        // La lanterne du phare, pour la retrouver de loin.
        for (var dz = -3; dz <= 3; dz++)
        for (var dx = -3; dx <= 3; dx++)
            if (dx * dx + dz * dz is > 5 and <= 13) At(s.ShaftX + dx, sea + 7, s.Z + dz, Block.BriqueAbysse);
        for (var y = sea + 8; y <= sea + 10; y++)
        {
            foreach (var (dx, dz) in ((int, int)[])[(2, 2), (-2, 2), (2, -2), (-2, -2)]) At(s.ShaftX + dx, y, s.Z + dz, Block.Nacre);
            At(s.ShaftX, y, s.Z, y == sea + 8 ? Block.BriqueAbysse : Block.LampeNacre);
        }
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            At(s.ShaftX + dx, sea + 11, s.Z + dz, Block.BriqueAbysse);
        At(s.ShaftX, sea + 12, s.Z, Block.Nacre);
        At(s.ShaftX, sea + 13, s.Z, Block.Nacre);
        At(s.ShaftX, sea + 14, s.Z, Block.LampeNacre);
    }

    private void FurnishRefuge(Chunk chunk, int ox, int oz, SeaRefuge f)
    {
        void At(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        for (var y = f.Floor + 1; y <= f.Floor + 2; y++)
        for (var v = -1; v <= 1; v++)
            At(f.X + 5, y, f.Z + v, Block.VoileDAir);
        for (var v = -1; v <= 1; v++) At(f.X + 5, f.Floor + 3, f.Z + v, Block.NacreRose);
        At(f.X, f.Floor + 5, f.Z, Block.LampeNacre);
        At(f.X - 3, f.Floor + 1, f.Z, Block.Tonneau);
        Treasure(chunk, ox, oz, f.X - 2, f.Floor + 1, f.Z - 2, (Items.Pain, 2), (Abysses.Perle, 1 + (int)(f.Seed % 2)), (Abysses.Doublon, 1 + (int)(f.Seed % 3)));
    }
}
