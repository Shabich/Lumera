using System.Collections.Concurrent;

namespace Lumera.Core;

public enum WreckKind { Galion, Barque, GrandMat, Ciel, Nef }

/// <summary>Une épave posée au fond : Yaw, son cap ; son sol Floor.</summary>
public readonly record struct Wreck(WreckKind Kind, int X, int Floor, int Z, double Yaw, uint Seed)
{
    public const int Reach = 22;
}

/// <summary>
/// Les épaves. Chaque navire est décrit dans ses propres axes (le long, en travers, en hauteur) ; pour
/// chaque case du monde on revient à ces axes, et on demande ce qu'il y a là. Penchée ou de travers,
/// la coque n'a donc jamais de trous dus à la rotation. On n'y creuse jamais d'air : tout est noyé.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int WreckCell = 104;

    private readonly ConcurrentDictionary<(int, int), Wreck?> _wrecks = new();

    public Wreck? WreckIn(int cx, int cz) =>
        HasAbysses && Options.Structures ? _wrecks.GetOrAdd((cx, cz), key => FindWreck(key.Item1, key.Item2)) : null;

    /// <summary>
    /// Les épaves sont partout où il y a de l'eau : les abysses, la haute mer, les petits fonds, les
    /// rivages où un navire s'est échoué, et le fond des lacs (des barques).
    /// </summary>
    private Wreck? FindWreck(int cx, int cz)
    {
        if (Noise.Hash(Seed + 350, cx, 0, cz) % 100 >= 75) return null;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var r = Noise.Hash(Seed + 351, cx, attempt, cz);
            var x = cx * WreckCell + 24 + (int)((r >> 6) % (WreckCell - 48));
            var z = cz * WreckCell + 24 + (int)((r >> 16) % (WreckCell - 48));
            var center = HeightAt(x, z);
            // Au plus un banc de sable à fleur d'eau.
            if (center > WorldConst.SeaLevel + 1) continue;
            int low = center, high = center;
            foreach (var (dx, dz) in ((int, int)[])[(11, 0), (-11, 0), (0, 11), (0, -11), (7, 7), (-7, -7), (7, -7), (-7, 7)])
            {
                var h = HeightAt(x + dx, z + dz);
                (low, high) = (Math.Min(low, h), Math.Max(high, h));
            }
            var lake = Lake(x, z) > 0.4;
            var floor = (low + high) / 2;
            var depth = WorldConst.SeaLevel - floor;
            var pick = (int)((r >> 24) % 5);
            WreckKind kind;
            if (lake)
            {
                if (depth < 1 || high - low > 5) continue;
                kind = WreckKind.Barque;
            }
            else if (depth >= 13) kind = (WreckKind)pick;
            else if (depth >= 4)
                kind = pick switch { 0 or 1 => WreckKind.Barque, 2 => WreckKind.GrandMat, 3 => WreckKind.Galion, _ => WreckKind.Nef };
            else
            {
                // Échoué : il faut la mer tout près.
                if (WorldConst.SeaLevel - low < 3) continue;
                kind = pick < 3 ? WreckKind.Barque : WreckKind.Nef;
            }
            if (high - low > (depth >= 13 ? 7 : 9)) continue;
            // Le grand mât doit sortir de l'eau : il ne s'échoue pas trop profond.
            if (kind == WreckKind.GrandMat && depth > 30) kind = WreckKind.Galion;
            if (NearStation(x, z, 34) || NearGallery(x, z, 18) || NearStack(x, z, 10)) continue;
            if (InVillage(x, z) || NearShrine(x, z, 30) || NearRare(x, z, 30)) continue;
            var refuge = false;
            for (var j = CellOf(z - 26, RefugeCell); j <= CellOf(z + 26, RefugeCell) && !refuge; j++)
            for (var i = CellOf(x - 26, RefugeCell); i <= CellOf(x + 26, RefugeCell) && !refuge; i++)
                refuge = RefugeIn(i, j) is { } f && Math.Abs(f.X - x) < 26 && Math.Abs(f.Z - z) < 26;
            if (refuge) continue;
            if (RuinIn(CellOf(x, RuinCell), CellOf(z, RuinCell)) is { } ruin && Math.Abs(ruin.X - x) < 40 && Math.Abs(ruin.Z - z) < 40) continue;
            return new Wreck(kind, x, floor, z, (r >> 3) % 628 / 100.0, r);
        }
        return null;
    }

    /// <summary>Une épave qui monte jusqu'à la surface : les navires n'y passent pas.</summary>
    private bool TallWreckNear(int x, int z, int reach)
    {
        for (var j = CellOf(z - reach, WreckCell); j <= CellOf(z + reach, WreckCell); j++)
        for (var i = CellOf(x - reach, WreckCell); i <= CellOf(x + reach, WreckCell); i++)
            if (WreckIn(i, j) is { } w && (w.Kind == WreckKind.GrandMat || w.Floor > WorldConst.SeaLevel - 16) &&
                Math.Abs(w.X - x) <= reach && Math.Abs(w.Z - z) <= reach) return true;
        return false;
    }

    private bool NearWreck(int x, int z, int margin)
    {
        var reach = Wreck.Reach + margin;
        for (var j = CellOf(z - reach, WreckCell); j <= CellOf(z + reach, WreckCell); j++)
        for (var i = CellOf(x - reach, WreckCell); i <= CellOf(x + reach, WreckCell); i++)
            if (WreckIn(i, j) is { } w && (w.X - x) * (w.X - x) + (w.Z - z) * (w.Z - z) < (15 + margin) * (15 + margin)) return true;
        return false;
    }

    /// <summary>Un morceau de coque : où il est, comment il penche, et la tranche de navire qu'il garde.</summary>
    private readonly record struct Hulk(double X, double Y, double Z, double Yaw, double Roll, double Pitch, double From, double To,
        double Length, double Width, int Depth);

    private void PlaceWrecks(Chunk chunk, int ox, int oz)
    {
        if (!HasAbysses || !Options.Structures) return;
        for (var j = CellOf(oz - Wreck.Reach, WreckCell); j <= CellOf(oz + 15 + Wreck.Reach, WreckCell); j++)
        for (var i = CellOf(ox - Wreck.Reach, WreckCell); i <= CellOf(ox + 15 + Wreck.Reach, WreckCell); i++)
            if (WreckIn(i, j) is { } w && w.X + Wreck.Reach >= ox && w.X - Wreck.Reach <= ox + 15 && w.Z + Wreck.Reach >= oz && w.Z - Wreck.Reach <= oz + 15)
                Build(chunk, ox, oz, w);
    }

    private void Build(Chunk chunk, int ox, int oz, Wreck w)
    {
        double cos = Math.Cos(w.Yaw), sin = Math.Sin(w.Yaw);
        var tip = (w.Seed & 1) == 0 ? 1 : -1;
        double fx = w.X + 0.0, fz = w.Z + 0.0, fy = w.Floor;
        (int X, int Z) Spot(double u, double v) => ((int)Math.Round(fx + u * cos - v * sin), (int)Math.Round(fz + u * sin + v * cos));
        void At(int x, int y, int z, Block b)
        {
            if (y > 0) Put(chunk, x - ox, y, z - oz, b);
        }
        void Chest(double u, double v, int up, params (int, int)[] loot)
        {
            var (x, z) = Spot(u, v);
            var y = HeightAt(x, z) + up;
            At(x, y - 1, z, Block.BoisEpave);
            Treasure(chunk, ox, oz, x, y, z, loot);
        }
        // Une ligne de blocs : mâts, vergues, membrures tombées.
        void Line(double u0, double v0, double y0, double u1, double v1, double y1, Block b)
        {
            var steps = (int)(Math.Max(Math.Abs(u1 - u0), Math.Max(Math.Abs(v1 - v0), Math.Abs(y1 - y0))) * 1.6) + 1;
            for (var k = 0; k <= steps; k++)
            {
                var t = k / (double)steps;
                var (x, z) = Spot(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t);
                At(x, (int)Math.Round(y0 + (y1 - y0) * t), z, b);
            }
        }
        // Un mât debout, penché, sa vergue et ce qui reste de sa voile.
        void Mast(double u, double v, double y, int tall, double lean)
        {
            if (tall < 4) return;
            Line(u, v, y - 2, u, v + lean * tall, y + tall, Block.TroncSombre);
            var yard = y + tall - 2;
            var at = v + lean * (tall - 2);
            Line(u, at - 4, yard, u, at + 4, yard, Block.TroncSombre);
            for (var a = -3; a <= 3; a++)
            for (var k = 1; k <= Math.Min(6, tall - 3); k++)
                if (Noise.Hash(Seed + 356, w.X + a, k, w.Z + (int)u) % 5 > 1)
                {
                    var (x, z) = Spot(u, at + a - lean * k);
                    At(x, (int)Math.Round(yard) - k, z, Essentials.Wool(a % 3 == 0 ? 1 : 0));
                }
        }
        void Cargo(double u, double v, int count, int spread)
        {
            for (var k = 0; k < count; k++)
            {
                var h = Noise.Hash(Seed + 352, w.X + k, (int)u, w.Z + (int)v);
                var (x, z) = Spot(u + (int)(h % (spread * 2 + 1)) - spread, v + (int)((h >> 8) % (spread * 2 + 1)) - spread);
                var y = HeightAt(x, z) + 1;
                At(x, y, z, ((h >> 16) % 6) switch { 0 or 1 or 2 => Block.Tonneau, 3 => Block.BoisEpave, 4 => Block.Calcaire, _ => Block.Planches });
                if ((h >> 20) % 4 == 0) At(x, y + 1, z, Block.Tonneau);
            }
        }

        switch (w.Kind)
        {
            case WreckKind.Galion:
            {
                // Brisé en deux : la poupe a gardé son château, la proue a glissé de travers.
                Hull(chunk, ox, oz, w, new(fx - cos * 4, fy - 1, fz - sin * 4, w.Yaw, tip * 0.34, 0.08, -13, -0.5, 13, 5.2, 6));
                var (bx, bz) = Spot(5, tip * 3);
                Hull(chunk, ox, oz, w, new(bx, fy - 2, bz, w.Yaw + tip * 0.55, -tip * 0.62, -0.1, 0.5, 13, 13, 5.2, 6));
                // Les deux mâts : l'un tient encore, voile en lambeaux ; l'autre s'est couché.
                Mast(-7, -tip * 1, fy + 4, (int)Math.Min(13, WorldConst.SeaLevel - fy - 8), tip * 0.22);
                Mast(9, tip * 4, fy + 3, 5, -tip * 0.3);
                Line(-2, -tip * 3, fy + 2, 7, -tip * 14, fy + 1, Block.TroncSombre);
                Line(3, -tip * 8, fy + 2, 7, -tip * 10, fy + 1, Block.TroncSombre);
                Cargo(1, -tip * 2, 9, 4);
                Chest(-11, 0, 3, (Abysses.Doublon, 6), (Abysses.Perle, 2), ((int)Block.Lunargent, 2), (Items.Boussole, 1));
                Chest(2, -tip * 4, 1, (Abysses.Doublon, 2), ((int)Block.Verre, 6), (Items.Pain, 2));
                break;
            }
            case WreckKind.Barque:
            {
                // Retournée, quille en l'air ; sa prise s'est répandue à côté.
                Hull(chunk, ox, oz, w, new(fx, fy + 3, fz, w.Yaw, Math.PI - tip * 0.3, 0.05, -7, 7, 7, 3.2, 3));
                Line(1, tip * 4, fy + 1, 7, tip * 8, fy + 1, Block.TroncSombre);
                Cargo(-2, tip * 4, 5, 2);
                Chest(2, -tip * 5, 1, (Items.CanneAPeche, 1), (Items.Poisson, 3), (Abysses.Doublon, 2), ((int)Block.Coquillage, 2));
                break;
            }
            case WreckKind.GrandMat:
            {
                Hull(chunk, ox, oz, w, new(fx, fy, fz, w.Yaw, tip * 0.12, 0.04, -12, 12, 12, 4.8, 6));
                // Le grand mât crève la surface : on le voit de loin.
                var top = Math.Min(WorldConst.SeaLevel + 7, fy + 38);
                Line(1, 0, fy + 2, 1, 0, top, Block.TroncSombre);
                foreach (var (y, half) in ((int, int)[])[((int)top - 2, 3), ((int)top - 7, 5)])
                {
                    Line(1, -half, y, 1, half, y, Block.TroncSombre);
                    for (var v = -half + 1; v < half; v++)
                    for (var k = 1; k <= 3; k++)
                        if (Noise.Hash(Seed + 353, w.X + v, y - k, w.Z) % 3 != 0)
                        {
                            var (x, z) = Spot(1, v);
                            At(x, y - k, z, Essentials.Wool(v % 4 == 0 ? 10 : 0));
                        }
                }
                // Le nid-de-pie et sa lanterne éteinte.
                for (var u = -1; u <= 1; u++)
                for (var v = -1; v <= 1; v++)
                {
                    var (x, z) = Spot(1 + u, v);
                    At(x, (int)top + 1, z, Block.Planches);
                }
                var (lx, lz) = Spot(1, 0);
                At(lx, (int)top + 2, lz, Block.LanterneEteinte);
                Cargo(3, tip * 7, 6, 3);
                Chest(-9, 0, 3, (Abysses.Doublon, 4), (Items.LongueVue, 1), (Abysses.Perle, 1));
                break;
            }
            case WreckKind.Ciel:
            {
                // Un voilier aïran tombé des nuages : coque effilée, nageoires de toile, ballon crevé.
                Hull(chunk, ox, oz, w, new(fx, fy, fz, w.Yaw, tip * 0.28, -0.14, -14, 14, 14, 3.6, 4));
                foreach (var side in (int[])[-1, 1])
                    for (var k = 0; k <= 8; k++)
                    {
                        var lift = side == tip ? 4 + k * 0.45 : Math.Max(1, 3 - k * 0.3);
                        Line(-3, side * 3, fy + 3, -7 + k * 0.4, side * (4 + k), fy + lift, Block.TroncArgent);
                        if (k is > 1 and < 8 && k % 2 == 0) Line(-6 + k * 0.4, side * (3 + k), fy + lift, 1 - k * 0.3, side * (3 + k * 0.7), fy + lift - 1, Essentials.Wool(k % 4 == 0 ? 10 : 7));
                    }
                // Le ballon : une demi-coque de toile affaissée à côté, ses cerceaux à nu.
                var (cx, cz) = Spot(3, -tip * 11);
                var ground = HeightAt(cx, cz);
                for (var dz = -7; dz <= 7; dz++)
                for (var dx = -7; dx <= 7; dx++)
                for (var dy = 0; dy <= 6; dy++)
                {
                    var u = dx * cos + dz * sin;
                    var v = -dx * sin + dz * cos;
                    var d = Math.Sqrt(u * u / 49 + v * v / 20 + dy * dy / 30.0);
                    if (d is > 1 or < 0.8) continue;
                    var hoop = ((int)Math.Round(u) + 21) % 4 == 0;
                    if (!hoop && Noise.Value3(Seed + 354, cx + dx, dy, cz + dz, 3) > 33000) continue;
                    At(cx + dx, ground + 1 + dy, cz + dz, hoop ? Block.TroncArgent : Essentials.Wool((int)Math.Round(v) % 3 == 0 ? 7 : 0));
                }
                // Le cœur du navire luit encore.
                var (ex, ez) = Spot(-12, 0);
                At(ex, w.Floor + 3, ez, Block.CorailLueur);
                Chest(-2, -tip * 7, 1, (Items.Plume, 6), (Abysses.Doublon, 3), ((int)Block.Cristal, 2), (Abysses.Perle, 2));
                break;
            }
            default:
            {
                // Une grande nef marchande couchée sur le flanc, ses cales ouvertes.
                Hull(chunk, ox, oz, w, new(fx, fy - 1, fz, w.Yaw, tip * 1.15, 0, -13, 13, 13, 5.5, 7));
                Cargo(-3, tip * 8, 12, 4);
                Cargo(5, tip * 7, 7, 3);
                Line(2, tip * 6, fy + 1, -4, tip * 16, fy + 1, Block.TroncSombre);
                Chest(0, tip * 6, 1, ((int)Block.AmbreBraise, 4), (Abysses.Doublon, 5), (Items.Confiture, 2));
                Chest(6, tip * 9, 1, (Abysses.Perle, 1), ((int)Block.Lunargent, 1), ((int)Essentials.Wool(10), 8));
                break;
            }
        }
    }

    /// <summary>Dessine un morceau de coque en revenant, case par case, dans les axes du navire.</summary>
    private void Hull(Chunk chunk, int ox, int oz, Wreck w, Hulk h)
    {
        double cos = Math.Cos(h.Yaw), sin = Math.Sin(h.Yaw), rc = Math.Cos(h.Roll), rs = Math.Sin(h.Roll);
        // Le milieu autour duquel le navire roule.
        var pivot = h.Depth * 0.5;
        var reach = (int)h.Length + 3;
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            double dx = ox + x - h.X, dz = oz + z - h.Z;
            if (Math.Abs(dx) > reach + 6 || Math.Abs(dz) > reach + 6) continue;
            var u = dx * cos + dz * sin;
            var across = -dx * sin + dz * cos;
            if (u < h.From - 1 || u > h.To + 1) continue;
            var lowest = int.MaxValue;
            for (var y = (int)h.Y - 7; y <= (int)h.Y + h.Depth + 9; y++)
            {
                var up = y - h.Y - u * h.Pitch - pivot;
                var v = across * rc + up * rs;
                var local = -across * rs + up * rc + pivot;
                if (Ship(u, v, local) is not { } block || y >= WorldConst.Height) continue;
                chunk.Set(x, y, z, block);
                lowest = Math.Min(lowest, y);
            }
            // Le sable s'est amassé sous la coque : rien ne reste suspendu.
            if (lowest == int.MaxValue) continue;
            var ground = HeightAt(ox + x, oz + z);
            for (var y = ground + 1; y < lowest; y++) chunk.Set(x, y, z, Block.Sable);
        }

        Block? Ship(double u, double v, double y)
        {
            if (u < h.From || u > h.To || y < -0.6 || y > h.Depth + 4.6) return null;
            var t = u / h.Length;
            // La proue s'affine plus que la poupe.
            var half = h.Width * Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Abs(t), t > 0 ? 2.2 : 4) * (t > 0 ? 1 : 0.55)));
            var keel = h.Depth * 0.45 * Math.Pow(Math.Abs(t), 4);
            var bilge = half * Math.Sqrt(Math.Clamp((y - keel + 0.9) / (h.Depth - keel), 0, 1));
            var side = Math.Abs(v);
            var castle = t < -0.55;
            var rail = castle ? h.Depth + 4.0 : h.Depth + 1.0;
            if (side > (y > h.Depth ? half : bilge) + 0.3 || y < keel - 0.6 || y > rail + 0.4 || half < 0.6) return null;
            var seed = Noise.Value3(Seed + 355, w.X + (int)Math.Round(u), (int)Math.Round(y), w.Z + (int)Math.Round(v), 4);
            var rib = ((int)Math.Round(u) + 60) % 3 == 0;
            // La quille et l'étrave.
            if (side < 0.6 && y < keel + 0.6) return Block.TroncSombre;
            var skin = side > (y > h.Depth ? half : bilge) - 1.1 || y < keel + 0.9;
            if (skin)
            {
                if (seed > 43000) return rib ? Block.TroncSombre : null;
                if (y > h.Depth)
                {
                    // Le bastingage, et les fenêtres du château.
                    if (!castle) return rib ? Block.TroncSombre : null;
                    if ((int)Math.Round(y) == h.Depth + 2 && ((int)Math.Round(u) & 1) == 0) return Block.VerreDesFonds;
                }
                // Des sabords ouverts, et des préceintes claires et sombres qui soulignent les flancs.
                if (h.Depth > 4 && (int)Math.Round(y) == h.Depth - 2 && ((int)Math.Round(u) + 60) % 5 == 2) return null;
                if (Math.Abs(y - h.Depth) < 0.5) return Block.TroncSombre;
                return ((int)Math.Round(y) - h.Depth + 60) % 3 == 0 ? Block.Planches : Block.BoisEpave;
            }
            var deck = Math.Abs(y - h.Depth) < 0.5 || castle && Math.Abs(y - rail) < 0.5 || Math.Abs(y - h.Depth * 0.5) < 0.5 && h.Depth > 4 && seed < 26000;
            // Le pont est percé, et l'écoutille reste ouverte.
            if (!deck || seed > 40000 || Math.Abs(u) < 2.5 && side < 1.6 && !castle) return null;
            return Block.Planches;
        }
    }
}
