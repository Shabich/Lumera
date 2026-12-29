using System.Numerics;

namespace Lumera.Core;

/// <summary>Un triangle d'un modèle, dans le repère de la créature, avec sa couleur.</summary>
public readonly record struct Tri(Limb Limb, Vector3 A, Vector3 B, Vector3 C, int Color, bool Glow);

/// <summary>Ombre fixe d'une face, comme pour les blocs : dessus clair, côtés plus sombres, dessous sombre.</summary>
public static class Shading
{
    public static float Shade(Vector3 normal) =>
        MathF.Abs(normal.Y) > MathF.Abs(normal.X) && MathF.Abs(normal.Y) > MathF.Abs(normal.Z) ? (normal.Y > 0 ? 1f : 0.58f)
        : MathF.Abs(normal.Z) > MathF.Abs(normal.X) ? 0.86f : 0.73f;
}

/// <summary>La face d'un volume, dans son propre repère (le dessus reste le dessus même s'il penche).</summary>
public enum Face { Top, Bottom, Left, Right, Far, Near }

/// <summary>
/// Un pixel à peindre : la face, sa colonne et sa ligne, la taille de la face en pixels, et
/// l'avancée (0 à 1) le long du volume.
/// </summary>
public readonly record struct Pixel(Face Face, int X, int Y, int Columns, int Rows, float Along);

/// <summary>La couleur d'un pixel : une couleur, s'il luit. Une couleur négative laisse un trou.</summary>
public readonly record struct Paint(int Color, bool Glow = false)
{
    public static readonly Paint Empty = new(-1);
    public static implicit operator Paint(int color) => new(color);
}

/// <summary>
/// Un modèle fait de volumes droits (parfois penchés) sur lesquels on peint des textures en pixels,
/// et de voiles plates découpées pour les ailes.
/// </summary>
internal sealed class Model
{
    /// <summary>Le côté d'un pixel de texture : la même finesse que les blocs (32 par bloc).</summary>
    public const float Pixel = 1f / 32;

    /// <summary>Le côté d'un pixel pour ce modèle : plus gros pour les très grandes bêtes, qui auraient sinon trop de triangles.</summary>
    public float Dot = Pixel;

    public readonly List<Tri> Tris = [];
    public readonly Dictionary<Limb, Vector3> Pivots = [];

    /// <summary>Agrandit tout le modèle, pour les géants : leurs pixels grandissent avec eux.</summary>
    public void Scale(float by)
    {
        for (var i = 0; i < Tris.Count; i++) Tris[i] = Tris[i] with { A = Tris[i].A * by, B = Tris[i].B * by, C = Tris[i].C * by };
        foreach (var limb in Pivots.Keys.ToList()) Pivots[limb] *= by;
    }

    /// <summary>Un rectangle découpé en pixels, réunis par plages de même couleur.</summary>
    private void Grid(Limb limb, Vector3 origin, Vector3 right, Vector3 up, int columns, int rows, Func<int, int, Paint> paint)
    {
        var pixels = new Paint[columns, rows];
        for (var x = 0; x < columns; x++)
        for (var y = 0; y < rows; y++)
            pixels[x, y] = paint(x, y);

        for (var y = 0; y < rows; y++)
        for (var x = 0; x < columns; x++)
        {
            var here = pixels[x, y];
            if (here.Color < 0) continue;
            var w = 1;
            while (x + w < columns && pixels[x + w, y] == here) w++;
            var h = 1;
            while (y + h < rows && Enumerable.Range(x, w).All(k => pixels[k, y + h] == here)) h++;
            for (var i = x; i < x + w; i++)
            for (var j = y; j < y + h; j++)
                pixels[i, j] = Paint.Empty;

            Vector3 At(int i, int j) => origin + right * i + up * j;
            Tris.Add(new(limb, At(x, y), At(x + w, y), At(x + w, y + h), here.Color, here.Glow));
            Tris.Add(new(limb, At(x, y), At(x + w, y + h), At(x, y + h), here.Color, here.Glow));
        }
    }

    private void Cuboid(Limb limb, Vector3 center, Quaternion turn, Vector3 size, Func<Pixel, Paint> paint)
    {
        int Count(float length) => Math.Max(1, (int)MathF.Round(length / Dot));
        int nx = Count(size.X), ny = Count(size.Y), nz = Count(size.Z);
        var h = size / 2;

        void Side(Face face, Vector3 corner, Vector3 right, Vector3 up, int columns, int rows, Func<int, int, float> along) =>
            Grid(limb, center + Vector3.Transform(corner, turn), Vector3.Transform(right / columns, turn), Vector3.Transform(up / rows, turn),
                columns, rows, (x, y) => paint(new(face, x, y, columns, rows, along(x, y))));

        // Sur les côtés, la colonne avance le long du volume et la ligne monte.
        Side(Face.Left, new(-h.X, -h.Y, -h.Z), new(0, 0, size.Z), new(0, size.Y, 0), nz, ny, (x, _) => (x + 0.5f) / nz);
        Side(Face.Right, new(h.X, -h.Y, -h.Z), new(0, 0, size.Z), new(0, size.Y, 0), nz, ny, (x, _) => (x + 0.5f) / nz);
        // Dessus et dessous : la colonne avance, la ligne traverse.
        Side(Face.Top, new(-h.X, h.Y, -h.Z), new(0, 0, size.Z), new(size.X, 0, 0), nz, nx, (x, _) => (x + 0.5f) / nz);
        Side(Face.Bottom, new(-h.X, -h.Y, -h.Z), new(0, 0, size.Z), new(size.X, 0, 0), nz, nx, (x, _) => (x + 0.5f) / nz);
        Side(Face.Near, new(-h.X, -h.Y, -h.Z), new(size.X, 0, 0), new(0, size.Y, 0), nx, ny, (_, _) => 0);
        Side(Face.Far, new(-h.X, -h.Y, h.Z), new(size.X, 0, 0), new(0, size.Y, 0), nx, ny, (_, _) => 1);
    }

    public void Box(Limb limb, Vector3 center, Vector3 size, Func<Pixel, Paint> paint) =>
        Cuboid(limb, center, Quaternion.Identity, size, paint);

    /// <summary>
    /// Un volume allongé d'un point à un autre. La colonne 0 est au départ, et le « dessus » reste
    /// tourné vers le ciel (ou vers l'arrière quand le volume monte).
    /// </summary>
    public void Beam(Limb limb, Vector3 from, Vector3 to, float width, float height, Func<Pixel, Paint> paint)
    {
        var d = to - from;
        var length = d.Length();
        d /= length;
        var turn = Quaternion.CreateFromYawPitchRoll(MathF.Atan2(d.X, d.Z), -MathF.Asin(d.Y), 0);
        Cuboid(limb, (from + to) / 2, turn, new(width, height, length), paint);
    }

    /// <summary>
    /// Une voile plate : le plan est donné par son origine et deux directions, le contour par ses
    /// sommets dans ce plan. La peinture reçoit la position (en blocs) et la distance au bord.
    /// </summary>
    public void Sheet(Limb limb, Vector3 origin, Vector3 right, Vector3 up, Vector2[] outline, Func<Vector2, float, Paint> paint)
    {
        var min = new Vector2(outline.Min(p => p.X), outline.Min(p => p.Y));
        var max = new Vector2(outline.Max(p => p.X), outline.Max(p => p.Y));
        int columns = (int)MathF.Ceiling((max.X - min.X) / Dot), rows = (int)MathF.Ceiling((max.Y - min.Y) / Dot);

        Grid(limb, origin + right * min.X + up * min.Y, right * Dot, up * Dot, columns, rows, (x, y) =>
        {
            var p = min + new Vector2(x + 0.5f, y + 0.5f) * Dot;
            var inside = false;
            var edge = float.MaxValue;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                var t = Math.Clamp(Vector2.Dot(p - a, b - a) / Vector2.DistanceSquared(a, b), 0, 1);
                edge = MathF.Min(edge, Vector2.Distance(p, a + (b - a) * t));
            }
            return inside ? paint(p, edge) : Paint.Empty;
        });
    }
}
