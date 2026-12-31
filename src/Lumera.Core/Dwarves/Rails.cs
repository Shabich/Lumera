namespace Lumera.Core;

/// <summary>Un bout de rail : la direction (0 nord, 1 est, 2 sud, 3 ouest) et s'il est un bloc plus haut.</summary>
public readonly record struct RailEnd(int Way, int Rise);

/// <summary>
/// Les rails : droits, courbes, en pente, et le butoir. Un rail occupe une case et relie deux bouts.
/// Un rail en pente monte d'un bloc vers sa direction : le rail suivant est un bloc plus haut.
/// </summary>
public static class Rails
{
    /// <summary>630 et 631 droits, 632 à 635 courbes, 636 à 639 pentes, 640 à 643 butoirs.</summary>
    public const int FirstId = 630, EndId = 644;
    private const int CurveId = 632, SlopeId = 636, StopId = 640;

    private static readonly (int X, int Z)[] Ways = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    public static (int X, int Z) Step(int way) => Ways[way & 3];
    public static int Back(int way) => (way + 2) & 3;

    public static bool Is(Block b) => (int)b >= FirstId && (int)b < EndId;
    public static bool Is(Block? b) => b is { } x && Is(x);
    /// <summary>Une voie où l'on roule : tout sauf le butoir.</summary>
    public static bool IsTrack(Block b) => (int)b >= FirstId && (int)b < StopId;
    public static bool IsStop(Block b) => (int)b >= StopId && (int)b < EndId;
    public static bool IsSlope(Block b) => (int)b >= SlopeId && (int)b < StopId;
    public static bool IsCurve(Block b) => (int)b >= CurveId && (int)b < SlopeId;

    /// <summary>Le rail droit dans la direction donnée.</summary>
    public static Block Straight(int way) => (Block)(FirstId + (way & 1));
    /// <summary>La courbe qui relie ces deux directions perpendiculaires : nord-est, est-sud, sud-ouest, ouest-nord.</summary>
    public static Block Curve(int a, int b)
    {
        (a, b) = (a & 3, b & 3);
        return (Block)(CurveId + (((a + 1) & 3) == b ? a : b));
    }
    /// <summary>La pente qui monte vers cette direction.</summary>
    public static Block Slope(int up) => (Block)(SlopeId + (up & 3));
    /// <summary>Le butoir qui ferme la voie venant de cette direction.</summary>
    public static Block Stop(int from) => (Block)(StopId + (from & 3));

    /// <summary>Les deux bouts d'un rail (un seul pour un butoir ; aucun pour le reste).</summary>
    public static RailEnd[] Ends(Block b)
    {
        var i = (int)b;
        if (!Is(b)) return [];
        if (i < CurveId) return i == FirstId ? [new(0, 0), new(2, 0)] : [new(1, 0), new(3, 0)];
        if (i < SlopeId) return [new(i - CurveId, 0), new((i - CurveId + 1) & 3, 0)];
        if (i < StopId) return [new(i - SlopeId, 1), new(Back(i - SlopeId), 0)];
        return [new(i - StopId, 0)];
    }

    /// <summary>
    /// Le rail suivant quand on quitte celui de <paramref name="p"/> par la direction <paramref name="way"/> :
    /// sa case et la direction par laquelle on le quittera. Null : la voie s'arrête (ou c'est un butoir).
    /// </summary>
    public static (BlockPos At, int Way)? Next(Func<BlockPos, Block?> at, BlockPos p, int way)
    {
        if (at(p) is not { } here) return null;
        var from = Array.FindIndex(Ends(here), e => e.Way == way);
        if (from < 0) return null;
        var height = p.Y + Ends(here)[from].Rise;
        var (dx, dz) = Step(way);
        for (var y = height; y >= height - 1; y--)
        {
            var q = new BlockPos(p.X + dx, y, p.Z + dz);
            if (at(q) is not { } there || !Is(there)) continue;
            var ends = Ends(there);
            for (var i = 0; i < ends.Length; i++)
                if (ends[i].Way == Back(way) && y + ends[i].Rise == height)
                    return (q, ends.Length == 2 ? ends[1 - i].Way : -1);
        }
        return null;
    }

    /// <summary>
    /// La forme que prend un rail posé ici : il se raccorde aux rails voisins (droit, courbe ou pente),
    /// sinon il suit le regard.
    /// </summary>
    public static Block Placed(Func<BlockPos, Block?> at, BlockPos p, double yaw)
    {
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        var look = Math.Abs(fx) > Math.Abs(fz) ? fx > 0 ? 1 : 3 : fz > 0 ? 2 : 0;
        var links = new List<(int Way, int Rise, bool Points)>();
        for (var way = 0; way < 4; way++)
        {
            var (dx, dz) = Step(way);
            for (var dy = 1; dy >= -1; dy--)
            {
                var q = new BlockPos(p.X + dx, p.Y + dy, p.Z + dz);
                if (at(q) is not { } there || !IsTrack(there)) continue;
                var points = Ends(there).Any(e => e.Way == Back(way) && q.Y + e.Rise == p.Y + Math.Max(0, dy));
                // Un voisin qui a un bout libre peut se tourner vers nous.
                if (points || Ends(there).Any(e => !Linked(at, q, e))) links.Add((way, Math.Max(0, dy), points));
                break;
            }
        }
        // D'abord ceux qui nous visent déjà, puis dans le sens du regard.
        var chosen = links.OrderByDescending(l => l.Points).ThenByDescending(l => (l.Way & 1) == (look & 1)).Take(2).ToList();
        if (chosen.Count == 0) return Straight(look);
        var rising = chosen.FindIndex(l => l.Rise > 0);
        if (chosen.Count == 2 && (chosen[0].Way ^ chosen[1].Way) != 2) return Curve(chosen[0].Way, chosen[1].Way);
        return rising >= 0 ? Slope(chosen[rising].Way) : Straight(chosen[0].Way);
    }

    private static bool Linked(Func<BlockPos, Block?> at, BlockPos p, RailEnd end)
    {
        var (dx, dz) = Step(end.Way);
        for (var y = p.Y + end.Rise; y >= p.Y + end.Rise - 1; y--)
            if (at(new(p.X + dx, y, p.Z + dz)) is { } there && Is(there) &&
                Ends(there).Any(e => e.Way == Back(end.Way) && y + e.Rise == p.Y + end.Rise))
                return true;
        return false;
    }

    /// <summary>
    /// Après la pose en <paramref name="p"/>, les voisins qui doivent se tourner vers le nouveau rail,
    /// avec leur nouvelle forme.
    /// </summary>
    public static IEnumerable<(BlockPos At, Block Block)> Reshaped(Func<BlockPos, Block?> at, BlockPos p)
    {
        if (at(p) is not { } placed || !IsTrack(placed)) yield break;
        foreach (var end in Ends(placed))
        {
            var (dx, dz) = Step(end.Way);
            for (var y = p.Y + end.Rise; y >= p.Y + end.Rise - 1; y--)
            {
                var q = new BlockPos(p.X + dx, y, p.Z + dz);
                if (at(q) is not { } there || !IsTrack(there)) continue;
                var toward = Back(end.Way);
                var rise = p.Y + end.Rise - y;
                var ends = Ends(there);
                if (ends.Any(e => e.Way == toward && e.Rise == rise)) break;
                // On garde son autre raccord, s'il en a un.
                var keep = ends.Where(e => e.Way != toward && Linked(at, q, e)).ToArray();
                if (keep.Length >= 2) break;
                var block = keep.Length == 0 ? rise > 0 ? Slope(toward) : Straight(toward)
                    : (keep[0].Way ^ toward) == 2 ? rise > 0 ? Slope(toward) : keep[0].Rise > 0 ? Slope(keep[0].Way) : Straight(toward)
                    : rise == 0 && keep[0].Rise == 0 ? Curve(keep[0].Way, toward) : (Block?)null;
                if (block is { } b && b != there) yield return (q, b);
                break;
            }
        }
    }

    // ----- Les formes : des traverses de bois (texture 1) et deux barres de fer. -----

    private static Box Px(float x0, float y0, float z0, float x1, float y1, float z1, int tile = -1) =>
        new(x0 / 16f, y0 / 16f, z0 / 16f, x1 / 16f, y1 / 16f, z1 / 16f, tile);

    private static Box[] Turn(Box[] boxes, int turns)
    {
        for (var t = 0; t < turns; t++)
            boxes = [.. boxes.Select(b => new Box(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile))];
        return boxes;
    }

    private static readonly Box[] StraightShape =
    [
        Px(1, 0, 1, 15, 1, 4, 1), Px(1, 0, 7, 15, 1, 10, 1), Px(1, 0, 13, 15, 1, 16, 1),
        Px(3, 1, 0, 5, 3, 16), Px(11, 1, 0, 13, 3, 16),
    ];

    /// <summary>La courbe nord-est : un quart de rond autour du coin nord-est, en petits pavés.</summary>
    private static Box[] CurveShape()
    {
        var boxes = new List<Box>();
        foreach (var radius in (float[])[4, 12])
            for (var i = 0; i <= 8; i++)
            {
                var a = i / 8.0 * Math.PI / 2;
                float x = 16 - radius * (float)Math.Cos(a), z = radius * (float)Math.Sin(a);
                boxes.Add(Px(Math.Clamp(x - 1.2f, 0, 14), 1, Math.Clamp(z - 1.2f, 0, 14), Math.Clamp(x + 1.2f, 2, 16), 3, Math.Clamp(z + 1.2f, 2, 16)));
            }
        boxes.Add(Px(7, 0, 0, 16, 1, 3, 1));
        boxes.Add(Px(13, 0, 7, 16, 1, 16, 1));
        boxes.Add(Px(5, 0, 6, 9, 1, 10, 1));
        boxes.Add(Px(7, 0, 8, 11, 1, 12, 1));
        return [.. boxes];
    }

    /// <summary>La pente vers le nord : des marches fines qui montent d'une case.</summary>
    private static Box[] SlopeShape()
    {
        var boxes = new List<Box>();
        for (var i = 0; i < 8; i++)
        {
            float z = 14 - i * 2, y = i * 2;
            var top = Math.Min(16, y + 3);
            if (i % 2 == 0) boxes.Add(Px(1, y, Math.Max(0, z - 1), 15, y + 1.5f, z + 2, 1));
            boxes.Add(Px(3, y + 1, z, 5, top, z + 2));
            boxes.Add(Px(11, y + 1, z, 13, top, z + 2));
        }
        return [.. boxes];
    }

    // Le butoir, contre la voie qui vient du nord : deux montants et un gros madrier.
    private static readonly Box[] StopShape =
    [
        Px(3, 1, 0, 5, 3, 9), Px(11, 1, 0, 13, 3, 9), Px(1, 0, 2, 15, 1, 5, 1),
        Px(2, 0, 9, 5, 11, 13, 1), Px(11, 0, 9, 14, 11, 13, 1), Px(0, 7, 7, 16, 11, 10, 1), Px(3, 8, 6, 5, 10, 7), Px(11, 8, 6, 13, 10, 7),
    ];

    internal static IEnumerable<BlockInfo> Build()
    {
        static BlockInfo Make(int id, string name, string role, Box[] boxes, Block item) =>
            new((Block)id, name, role, Shape.Boxes, false, false, true, Tile.FerForge, Tile.FerForge, Tile.FerForge)
            {
                Shapes = boxes, Item = item, Extra = [Tile.BoisEtai],
            };

        const string Role = "Une voie pour les chariots : elle se raccorde toute seule, tourne et monte.";
        yield return Make(FirstId, "Rail", Role, StraightShape, Block.Rail);
        yield return Make(FirstId + 1, "Rail", Role, Turn(StraightShape, 1), Block.Rail);
        for (var t = 0; t < 4; t++) yield return Make(CurveId + t, "Rail", Role, Turn(CurveShape(), t), Block.Rail);
        for (var t = 0; t < 4; t++) yield return Make(SlopeId + t, "Rail", Role, Turn(SlopeShape(), t), Block.Rail);
        for (var t = 0; t < 4; t++) yield return Make(StopId + t, "Butoir", "Le bout de la voie : le chariot s'y arrête.", Turn(StopShape, t), Block.Butoir);
    }
}
