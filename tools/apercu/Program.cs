// Dessine des créatures en PNG, sans ouvrir le jeu : quatre vues au repos, et les animations.
// Usage : dotnet run --project tools/apercu -- <dossier> Espece [Espece...]
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using Lumera.Core;

// « --fiches » : la fiche de chaque créature du bestiaire, pour CREATURES.md.
if (args[0] == "--fiches")
{
    var number = 0;
    foreach (var s in Enum.GetValues<Species>().Where(s => s > Species.Crabe))
        Console.WriteLine($"| {++number} | {Creatures.Get(s).Name} | {Creatures.Get(s).Role} | {Creatures.Get(s).Triangles.Count} |");
    return;
}
var folder = args[0];
Directory.CreateDirectory(folder);
const int Cell = 420;
foreach (var name in args.Skip(1))
{
    var m = Creatures.Get(Enum.Parse<Species>(name));
    // Quatre vues au repos, puis marche, vol, fuite et sommeil de trois quarts.
    (Anim Anim, float Time, float Yaw, float Pitch)[] shots =
    [
        (Anim.Repos, 0, 0.65f, 0.3f), (Anim.Repos, 0, MathF.PI / 2, 0.05f), (Anim.Repos, 0, 0, 0.1f), (Anim.Repos, 0, 2.5f, 0.6f),
        (Anim.Marche, 0.3f, MathF.PI / 2, 0.15f), (Anim.Vol, 0.2f, 0.65f, 0.4f), (Anim.Fuite, 0.15f, MathF.PI / 2, 0.15f), (Anim.Sommeil, 0, 0.65f, 0.35f),
    ];
    var frames = shots.Select(s => Posed(m, s.Anim, s.Time)).ToArray();
    // La même échelle partout, pour comparer les poses.
    var all = frames.SelectMany(f => f.SelectMany(t => new[] { t.A, t.B, t.C })).ToArray();
    var min = all.Aggregate(Vector3.Min);
    var max = all.Aggregate(Vector3.Max);
    var center = (min + max) / 2;
    var scale = Cell * 0.94f / MathF.Max(0.1f, (max - min).Length() * 0.82f);
    var image = new byte[Cell * 4 * Cell * 2 * 3];
    var depth = new float[Cell * 4 * Cell * 2];
    Array.Fill(depth, float.MaxValue);
    for (var i = 0; i < image.Length; i += 3) (image[i], image[i + 1], image[i + 2]) = (38, 44, 66);
    for (var s = 0; s < shots.Length; s++)
    {
        // La créature regarde vers -Z : la caméra est devant elle quand Yaw vaut 0.
        var view = Matrix4x4.CreateRotationY(MathF.PI + shots[s].Yaw) * Matrix4x4.CreateRotationX(shots[s].Pitch);
        foreach (var t in frames[s])
        {
            var shade = t.Glow ? 1f : Shading.Shade(Vector3.Cross(t.B - t.A, t.C - t.A));
            Vector3 P(Vector3 v)
            {
                var p = Vector3.Transform(v - center, view);
                return new(s % 4 * Cell + Cell / 2f + p.X * scale, s / 4 * Cell + Cell / 2f - p.Y * scale, -p.Z);
            }
            Fill(P(t.A), P(t.B), P(t.C), t.Color, shade, s % 4 * Cell, s / 4 * Cell);
        }
    }
    File.WriteAllBytes(Path.Combine(folder, name + ".png"), Encode(image, Cell * 4, Cell * 2));
    Console.WriteLine($"{name}: {m.Triangles.Count} triangles, taille {max - min}");

    void Fill(Vector3 a, Vector3 b, Vector3 c, int color, float shade, int left, int top)
    {
        var area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (MathF.Abs(area) < 1e-6f) return;
        int x0 = Math.Max(left, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), x1 = Math.Min(left + Cell - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1);
        int y0 = Math.Max(top, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), y1 = Math.Min(top + Cell - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1);
        for (var y = y0; y <= y1; y++)
        for (var x = x0; x <= x1; x++)
        {
            float px = x + 0.5f, py = y + 0.5f;
            var u = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / area;
            var v = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / area;
            var w = 1 - u - v;
            if (u < -0.001f || v < -0.001f || w < -0.001f) continue;
            var z = u * a.Z + v * b.Z + w * c.Z;
            var at = y * Cell * 4 + x;
            if (z >= depth[at]) continue;
            depth[at] = z;
            for (var k = 0; k < 3; k++) image[at * 3 + k] = (byte)Math.Min(255, ((color >> (16 - 8 * k)) & 255) * shade);
        }
    }
}

// Applique les pivots et les poses, comme le jeu (rotations Y, puis X, puis Z).
static Tri[] Posed(CreatureModel m, Anim anim, float time)
{
    var lift = new Vector3(0, Creatures.Lift(m.Species, anim, time), 0);
    bool Seen(Limb limb) => Creatures.Visible(m.Species, limb, anim) && (Creatures.Parent(limb) is not { } p || Seen(p));
    Vector3 Move(Vector3 v, Limb limb)
    {
        var pose = Creatures.Pose(m.Species, limb, anim, time);
        var turn = Matrix4x4.CreateRotationZ(pose.Roll) * Matrix4x4.CreateRotationX(pose.Pitch) * Matrix4x4.CreateRotationY(pose.Yaw);
        var local = Vector3.Transform(v - m.Pivots[limb], turn) + m.Pivots[limb];
        return Creatures.Parent(limb) is { } parent ? Move(local, parent) : local;
    }
    return m.Triangles.Where(t => Seen(t.Limb))
        .Select(t => t with { A = Move(t.A, t.Limb) + lift, B = Move(t.B, t.Limb) + lift, C = Move(t.C, t.Limb) + lift }).ToArray();
}

static byte[] Encode(byte[] rgb, int width, int height)
{
    var header = new byte[13];
    BinaryPrimitives.WriteInt32BigEndian(header, width);
    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
    (header[8], header[9]) = (8, 2);
    var body = new MemoryStream();
    using (var z = new ZLibStream(body, CompressionLevel.Fastest, leaveOpen: true))
        for (var y = 0; y < height; y++) { z.WriteByte(0); z.Write(rgb, y * width * 3, width * 3); }
    var png = new MemoryStream();
    png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    void Chunk(string type, byte[] data)
    {
        var all = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        var four = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(four, data.Length);
        png.Write(four);
        png.Write(all);
        var crc = 0xFFFFFFFFu;
        foreach (var b in all)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
        }
        BinaryPrimitives.WriteUInt32BigEndian(four, ~crc);
        png.Write(four);
    }
    Chunk("IHDR", header);
    Chunk("IDAT", body.ToArray());
    Chunk("IEND", []);
    return png.ToArray();
}
