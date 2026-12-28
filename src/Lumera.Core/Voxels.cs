using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Tout est cubique dans Lumera : les formes dessinées pour les créatures ne servent que de gabarit.
/// On les remplit de petits cubes, membre par membre, et on ne garde que les faces visibles.
/// Deux faces voisines de même couleur sont réunies en un seul rectangle.
/// </summary>
public static class Voxels
{
    public static IReadOnlyList<Tri> Build(IEnumerable<Tri> shapes, float size)
    {
        var result = new List<Tri>();
        foreach (var limb in shapes.GroupBy(t => t.Limb)) Build(result, limb.Key, limb, size);
        return result;
    }

    private static void Build(List<Tri> into, Limb limb, IEnumerable<Tri> shapes, float size)
    {
        // Les cubes traversés par la surface. La dernière forme dessinée l'emporte : les détails restent visibles.
        var cells = new Dictionary<(int X, int Y, int Z), (int Color, bool Glow)>();
        foreach (var t in shapes)
        {
            var longest = MathF.Max((t.B - t.A).Length(), MathF.Max((t.C - t.A).Length(), (t.C - t.B).Length()));
            var steps = Math.Max(1, (int)MathF.Ceiling(longest / (size * 0.45f)));
            for (var i = 0; i <= steps; i++)
            for (var j = 0; j <= steps - i; j++)
            {
                var p = t.A + (t.B - t.A) * (i / (float)steps) + (t.C - t.A) * (j / (float)steps);
                cells[((int)MathF.Floor(p.X / size), Math.Max(0, (int)MathF.Floor(p.Y / size)), (int)MathF.Floor(p.Z / size))] = (t.Color, t.Glow);
            }
        }
        if (cells.Count == 0) return;

        int[] min = [cells.Keys.Min(c => c.X) - 1, cells.Keys.Min(c => c.Y) - 1, cells.Keys.Min(c => c.Z) - 1];
        int[] max = [cells.Keys.Max(c => c.X) + 1, cells.Keys.Max(c => c.Y) + 1, cells.Keys.Max(c => c.Z) + 1];

        // Le vide qui communique avec l'extérieur : seules les faces qui le touchent se voient.
        var outside = new HashSet<(int X, int Y, int Z)> { (min[0], min[1], min[2]) };
        var open = new Stack<(int X, int Y, int Z)>(outside);
        while (open.TryPop(out var c))
            foreach (var (dx, dy, dz) in ((int, int, int)[])[(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)])
            {
                var n = (X: c.X + dx, Y: c.Y + dy, Z: c.Z + dz);
                if (n.X >= min[0] && n.X <= max[0] && n.Y >= min[1] && n.Y <= max[1] && n.Z >= min[2] && n.Z <= max[2] &&
                    !cells.ContainsKey(n) && outside.Add(n))
                    open.Push(n);
            }

        var at = new int[3];
        for (var axis = 0; axis < 3; axis++)
        foreach (var direction in (int[])[-1, 1])
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            var width = max[u] - min[u] + 1;
            var height = max[v] - min[v] + 1;
            var slice = new (int Color, bool Glow)?[width, height];
            for (var depth = min[axis]; depth <= max[axis]; depth++)
            {
                for (var i = 0; i < width; i++)
                for (var j = 0; j < height; j++)
                {
                    (at[axis], at[u], at[v]) = (depth, min[u] + i, min[v] + j);
                    var here = (at[0], at[1], at[2]);
                    at[axis] += direction;
                    slice[i, j] = cells.TryGetValue(here, out var cell) && outside.Contains((at[0], at[1], at[2])) ? cell : null;
                }

                for (var j = 0; j < height; j++)
                for (var i = 0; i < width; i++)
                {
                    if (slice[i, j] is not { } face) continue;
                    var w = 1;
                    while (i + w < width && slice[i + w, j] == face) w++;
                    var h = 1;
                    while (j + h < height && Enumerable.Range(i, w).All(k => slice[k, j + h] == face)) h++;
                    for (var x = i; x < i + w; x++)
                    for (var y = j; y < j + h; y++)
                        slice[x, y] = null;

                    Vector3 Corner(int du, int dv)
                    {
                        var p = new float[3];
                        p[axis] = (depth + (direction > 0 ? 1 : 0)) * size;
                        p[u] = (min[u] + i + du) * size;
                        p[v] = (min[v] + j + dv) * size;
                        return new(p[0], p[1], p[2]);
                    }
                    // L'ordre des sommets donne une normale tournée vers l'extérieur.
                    Vector3 a = Corner(0, 0), b = Corner(direction > 0 ? w : 0, direction > 0 ? 0 : h),
                        c2 = Corner(w, h), d = Corner(direction > 0 ? 0 : w, direction > 0 ? h : 0);
                    into.Add(new(limb, a, b, c2, face.Color, face.Glow));
                    into.Add(new(limb, a, c2, d, face.Color, face.Glow));
                }
            }
        }
    }

    /// <summary>Ombre fixe d'une face, comme pour les blocs : dessus clair, côtés plus sombres, dessous sombre.</summary>
    public static float Shade(Vector3 normal) =>
        MathF.Abs(normal.Y) > MathF.Abs(normal.X) && MathF.Abs(normal.Y) > MathF.Abs(normal.Z) ? (normal.Y > 0 ? 1f : 0.58f)
        : MathF.Abs(normal.Z) > MathF.Abs(normal.X) ? 0.86f : 0.73f;
}
