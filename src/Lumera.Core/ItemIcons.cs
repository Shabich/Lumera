using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Les icônes en volume des pièces qui se portent : la pièce seule, sans personne dedans, vue de
/// trois quarts comme les blocs. Elles sont calculées ici, sans carte graphique : toujours pareilles,
/// dans le jeu comme dans la galerie.
/// </summary>
public static class ItemIcons
{
    /// <summary>Le côté d'une icône : deux fois celui d'une texture, pour garder les détails.</summary>
    public const int Side = 64;
    private const int Samples = 4, Big = Side * Samples, Margin = 2;
    private const int Outline = 0x0C0E1C;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, byte[]> Known = new();

    /// <summary>Les objets qui ont une pièce en volume.</summary>
    public static readonly IReadOnlyList<int> Items = [.. Gear.Armors.Concat(Gear.Families).SelectMany(f => f)];

    public static bool Has(int item) => Items.Contains(item);

    /// <summary>L'image RVBA de l'objet, de <see cref="Side"/> pixels de côté.</summary>
    public static byte[] Rgba(int item) => Known.GetOrAdd(item, Draw);

    /// <summary>D'où l'on regarde : l'angle depuis la face (la cape se voit de dos) et la plongée, en degrés.</summary>
    public static (float Yaw, float Pitch) View(int item) =>
        Gear.Capes.Contains(item) ? (152, 14)
        : Gear.Talismans.Contains(item) ? (14, 10)
        : Gear.Bootses.Contains(item) ? (52, 24)
        : Gear.Helmets.Contains(item) ? (32, 16)
        : (30, 20);

    private static byte[] Draw(int item)
    {
        var tris = Creatures.Piece(item);
        var (yaw, pitch) = View(item);
        (yaw, pitch) = (yaw * MathF.PI / 180, pitch * MathF.PI / 180);
        // Vers l'œil (la face d'un modèle regarde vers -Z), puis la droite et le haut de l'image.
        var eye = new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch));
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, eye));
        var up = Vector3.Cross(eye, right);
        Vector3 Flat(Vector3 p) => new(Vector3.Dot(p, right), -Vector3.Dot(p, up), Vector3.Dot(p, eye));

        var flat = tris.Select(t => (A: Flat(t.A), B: Flat(t.B), C: Flat(t.C), Color: Shaded(t, eye))).ToList();
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var t in flat)
            foreach (var p in (Vector3[])[t.A, t.B, t.C])
                (min, max) = (Vector2.Min(min, new(p.X, p.Y)), Vector2.Max(max, new(p.X, p.Y)));
        var scale = (Big - 2 * Margin * Samples) / MathF.Max(max.X - min.X, max.Y - min.Y);
        var shift = new Vector2(Big / 2f) - (min + max) / 2 * scale;

        var color = new int[Big * Big];
        var depth = new float[Big * Big];
        Array.Fill(depth, float.MinValue);
        foreach (var (a3, b3, c3, rgb) in flat)
        {
            Vector2 a = new Vector2(a3.X, a3.Y) * scale + shift, b = new Vector2(b3.X, b3.Y) * scale + shift, c = new Vector2(c3.X, c3.Y) * scale + shift;
            var area = Cross(b - a, c - a);
            if (MathF.Abs(area) < 1e-6f) continue;
            int x0 = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Math.Min(Big - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)));
            int y0 = Math.Max(0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), y1 = Math.Min(Big - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
            for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float u = Cross(b - p, c - p) / area, v = Cross(c - p, a - p) / area, w = 1 - u - v;
                if (u < -1e-4f || v < -1e-4f || w < -1e-4f) continue;
                var near = u * a3.Z + v * b3.Z + w * c3.Z;
                var i = y * Big + x;
                if (near <= depth[i]) continue;
                (depth[i], color[i]) = (near, rgb);
            }
        }

        // Réduction : chaque pixel est la moyenne de ses points, sa transparence la part couverte.
        var image = new byte[Side * Side * 4];
        for (var y = 0; y < Side; y++)
        for (var x = 0; x < Side; x++)
        {
            int r = 0, g = 0, b = 0, n = 0;
            for (var j = 0; j < Samples; j++)
            for (var k = 0; k < Samples; k++)
            {
                var i = (y * Samples + j) * Big + x * Samples + k;
                if (depth[i] == float.MinValue) continue;
                (r, g, b, n) = (r + (color[i] >> 16 & 255), g + (color[i] >> 8 & 255), b + (color[i] & 255), n + 1);
            }
            if (n > 0) Put(image, x, y, r / n << 16 | g / n << 8 | b / n, n * 255 / (Samples * Samples));
        }

        // Un liseré sombre détache la pièce de la case, claire ou foncée.
        var solid = new bool[Side * Side];
        for (var i = 0; i < solid.Length; i++) solid[i] = image[i * 4 + 3] >= 128;
        for (var y = 0; y < Side; y++)
        for (var x = 0; x < Side; x++)
        {
            var i = y * Side + x;
            if (solid[i]) continue;
            if (!(x > 0 && solid[i - 1] || x < Side - 1 && solid[i + 1] || y > 0 && solid[i - Side] || y < Side - 1 && solid[i + Side])) continue;
            Put(image, x, y, Outline, 215);
        }
        return image;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static void Put(byte[] image, int x, int y, int rgb, int alpha)
    {
        var i = (y * Side + x) * 4;
        (image[i], image[i + 1], image[i + 2], image[i + 3]) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)alpha);
    }

    /// <summary>La couleur d'un triangle, avec l'ombre fixe de sa face : dessus clair, côté plus sombre.</summary>
    public static int Shaded(Tri t, Vector3 eye)
    {
        if (t.Glow) return t.Color;
        var normal = Vector3.Cross(t.B - t.A, t.C - t.A);
        if (Vector3.Dot(normal, eye) < 0) normal = -normal;
        float x = MathF.Abs(normal.X), y = MathF.Abs(normal.Y), z = MathF.Abs(normal.Z);
        var shade = y > x && y > z ? (normal.Y > 0 ? 1.08f : 0.55f) : z > x ? 0.94f : 0.7f;
        int Part(int shift) => Math.Min(255, (int)((t.Color >> shift & 255) * shade));
        return Part(16) << 16 | Part(8) << 8 | Part(0);
    }
}
