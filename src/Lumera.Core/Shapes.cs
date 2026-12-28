using System.Numerics;

namespace Lumera.Core;

/// <summary>Un triangle d'un modèle, dans le repère de la créature, avec sa couleur.</summary>
public readonly record struct Tri(Limb Limb, Vector3 A, Vector3 B, Vector3 C, int Color, bool Glow);

/// <summary>La couleur d'un endroit d'une forme : avancée (0 à 1), hauteur sur le tour (-1 ventre, 1 dos), anneau, côté.</summary>
public delegate int Skin(float along, float height, int ring, int side);

/// <summary>Une coupe d'un tube : son centre, sa demi-largeur et sa demi-hauteur.</summary>
public readonly record struct Ring(Vector3 At, float W, float H)
{
    public Ring(float x, float y, float z, float w, float h) : this(new Vector3(x, y, z), w, h) { }
    public Ring(float x, float y, float z, float r) : this(new Vector3(x, y, z), r, r) { }
}

/// <summary>
/// Les formes qui ne sont pas des pavés : corps et cous courbes et effilés, pointes, membranes tendues.
/// Tout finit en triangles, que le jeu et la galerie dessinent de la même façon.
/// </summary>
public static class Shapes
{
    private static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
        0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

    /// <summary>Un tube lisse qui passe par les coupes données, fermé aux deux bouts.</summary>
    public static void Tube(List<Tri> into, Limb limb, IReadOnlyList<Ring> keys, Skin skin, int sides = 10, int steps = 4, bool glow = false)
    {
        var rings = new List<Ring>();
        for (var i = 0; i + 1 < keys.Count; i++)
        for (var s = 0; s < steps; s++)
        {
            var t = s / (float)steps;
            rings.Add(new(Spline(keys[Math.Max(0, i - 1)].At, keys[i].At, keys[i + 1].At, keys[Math.Min(keys.Count - 1, i + 2)].At, t),
                float.Lerp(keys[i].W, keys[i + 1].W, t), float.Lerp(keys[i].H, keys[i + 1].H, t)));
        }
        rings.Add(keys[^1]);

        var points = new Vector3[rings.Count, sides];
        var right = Vector3.UnitX;
        for (var i = 0; i < rings.Count; i++)
        {
            var forward = Vector3.Normalize(rings[Math.Min(rings.Count - 1, i + 1)].At - rings[Math.Max(0, i - 1)].At);
            // La largeur reste horizontale ; on garde la précédente quand le tube monte à la verticale.
            var side = Vector3.Cross(Vector3.UnitY, forward);
            if (side.Length() > 0.2f)
            {
                side = Vector3.Normalize(side);
                right = Vector3.Dot(side, right) < 0 ? -side : side;
            }
            else right = Vector3.Normalize(right - forward * Vector3.Dot(right, forward));
            var up = Vector3.Normalize(Vector3.Cross(forward, right));
            if (up.Y < 0 && Math.Abs(up.Y) > 0.3f) up = -up;
            for (var k = 0; k < sides; k++)
            {
                var a = (k + 0.5f) / sides * MathF.Tau;
                points[i, k] = rings[i].At + right * (MathF.Cos(a) * rings[i].W) + up * (MathF.Sin(a) * rings[i].H);
            }
        }

        var last = rings.Count - 1;
        for (var i = 0; i < last; i++)
        for (var k = 0; k < sides; k++)
        {
            var color = skin(i / (float)last, MathF.Sin((k + 1f) / sides * MathF.Tau), i / Math.Max(1, steps / 2), k);
            var n = (k + 1) % sides;
            into.Add(new(limb, points[i, k], points[i, n], points[i + 1, n], color, glow));
            into.Add(new(limb, points[i, k], points[i + 1, n], points[i + 1, k], color, glow));
        }
        for (var k = 0; k < sides; k++)
        {
            var n = (k + 1) % sides;
            var height = MathF.Sin((k + 1f) / sides * MathF.Tau);
            into.Add(new(limb, rings[0].At, points[0, n], points[0, k], skin(0, height, 0, k), glow));
            into.Add(new(limb, rings[last].At, points[last, k], points[last, n], skin(1, height, 0, k), glow));
        }
    }

    /// <summary>Corne, griffe ou épine : d'une base ronde à une pointe, éventuellement courbée.</summary>
    public static void Spike(List<Tri> into, Limb limb, Vector3 from, Vector3 to, float radius, int color, Vector3 bend = default, bool glow = false, int sides = 6, int steps = 3)
    {
        var middle = Vector3.Lerp(from, to, 0.5f) + bend;
        Tube(into, limb, [new(from, radius, radius), new(middle, radius * 0.6f, radius * 0.6f), new(to, 0.002f, 0.002f)],
            (_, _, _, _) => color, sides: sides, steps: steps, glow: glow);
    }

    /// <summary>Une boule un peu aplatie (œil, joyau, point lumineux).</summary>
    public static void Blob(List<Tri> into, Limb limb, Vector3 at, Vector3 size, int color, bool glow = false)
    {
        var x = new Vector3(size.X / 2, 0, 0);
        Tube(into, limb,
            [
                new(at - x, 0.002f, 0.002f), new(at - x * 0.7f, size.Z * 0.36f, size.Y * 0.36f), new(at, size.Z / 2, size.Y / 2),
                new(at + x * 0.7f, size.Z * 0.36f, size.Y * 0.36f), new(at + x, 0.002f, 0.002f),
            ], (_, _, _, _) => color, sides: 8, steps: 1, glow: glow);
    }

    /// <summary>Le point d'une ligne brisée à la fraction t de ses sommets.</summary>
    private static Vector3 At(IReadOnlyList<Vector3> line, float t)
    {
        var x = t * (line.Count - 1);
        var i = Math.Min(line.Count - 2, (int)x);
        return Vector3.Lerp(line[i], line[i + 1], x - i);
    }

    /// <summary>
    /// Une membrane tendue entre deux os partant d'un même endroit, au bord festonné.
    /// La couleur dépend de l'éloignement (0 à la racine, 1 au bord) et de la place entre les os.
    /// </summary>
    public static void Web(List<Tri> into, Limb limb, IReadOnlyList<Vector3> first, IReadOnlyList<Vector3> second,
        Func<float, float, int> paint, float scallop = 0.14f, int along = 9, int across = 7)
    {
        Vector3 Point(int i, int j)
        {
            float t = i / (float)along, u = j / (float)across;
            var p = Vector3.Lerp(At(first, t), At(second, t), u);
            return Vector3.Lerp(p, first[0], scallop * MathF.Sin(MathF.PI * u) * t * t);
        }

        for (var i = 0; i < along; i++)
        for (var j = 0; j < across; j++)
        {
            var color = paint((i + 0.5f) / along, (j + 0.5f) / across);
            into.Add(new(limb, Point(i, j), Point(i + 1, j), Point(i + 1, j + 1), color, false));
            into.Add(new(limb, Point(i, j), Point(i + 1, j + 1), Point(i, j + 1), color, false));
        }
    }

    /// <summary>Mélange de deux couleurs 0xRRVVBB.</summary>
    public static int Mix(int a, int b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        int C(int shift) => (int)float.Lerp((a >> shift) & 255, (b >> shift) & 255, t) << shift;
        return C(16) | C(8) | C(0);
    }

    /// <summary>Les six faces d'un pavé, en triangles.</summary>
    public static void Box(List<Tri> into, ModelPart p)
    {
        var turn = Quaternion.CreateFromYawPitchRoll(p.Tilt.Y, p.Tilt.X, p.Tilt.Z);
        var h = p.Size / 2;
        Vector3 Corner(int i) => p.Center + Vector3.Transform(
            new Vector3((i & 1) == 0 ? -h.X : h.X, (i & 2) == 0 ? -h.Y : h.Y, (i & 4) == 0 ? -h.Z : h.Z), turn);
        foreach (var (a, b, c, d) in ((int, int, int, int)[])
                 [(0, 4, 6, 2), (1, 3, 7, 5), (0, 1, 5, 4), (2, 6, 7, 3), (0, 2, 3, 1), (4, 5, 7, 6)])
        {
            into.Add(new(p.Limb, Corner(a), Corner(b), Corner(c), p.Color, p.Glow));
            into.Add(new(p.Limb, Corner(a), Corner(c), Corner(d), p.Color, p.Glow));
        }
    }
}
