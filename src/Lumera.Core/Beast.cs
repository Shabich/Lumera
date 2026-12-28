using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// L'atelier des grosses bêtes : on y assemble un corps à partir de tubes, de pointes et de voiles.
/// </summary>
internal sealed class Beast
{
    public readonly List<Tri> Tris = [];
    public readonly Dictionary<Limb, Vector3> Pivots = [];

    public static Vector3 P(float x, float y, float z) => new(x, y, z);

    /// <summary>Peau d'écailles : dos, flancs chinés, plaques sur le ventre.</summary>
    public static Skin Scales(int back, int flank, int shade, int belly, int seam, int salt = 0) => (_, height, ring, side) =>
    {
        if (height < -0.6f) return ring % 2 == 0 ? belly : seam;
        if (height > 0.7f) return (ring + side) % 4 == 0 ? Shapes.Mix(back, flank, 0.6f) : back;
        var speck = Noise.Hash(81 + salt, ring, side, 0) % 13;
        return speck == 0 ? shade : speck == 1 ? Shapes.Mix(flank, back, 0.45f) : flank;
    };

    public static Skin Plain(int color) => (_, _, _, _) => color;

    public void Pivot(Limb limb, float x, float y, float z) => Pivots[limb] = P(x, y, z);

    public void Tube(Limb limb, Skin skin, int sides, params Ring[] rings) => Shapes.Tube(Tris, limb, rings, skin, sides);

    public void Spike(Limb limb, Vector3 from, Vector3 to, float radius, int color, Vector3 bend = default, bool glow = false) =>
        Shapes.Spike(Tris, limb, from, to, radius, color, bend, glow);

    public void Blob(Limb limb, Vector3 at, Vector3 size, int color, bool glow = false) =>
        Shapes.Blob(Tris, limb, at, size, color, glow);

    /// <summary>Un œil de reptile de chaque côté : iris lumineux, pupille fendue, arcade.</summary>
    public void Eyes(float x, float y, float z, float size, int iris, int lid)
    {
        foreach (var side in (float[])[-1, 1])
        {
            Blob(Limb.Head, P(side * x, y, z), P(size * 0.5f, size * 0.75f, size), iris, true);
            Blob(Limb.Head, P(side * (x + size * 0.24f), y, z - size * 0.08f), P(size * 0.12f, size * 0.68f, size * 0.2f), 0x14101A);
            Spike(Limb.Head, P(side * x * 0.9f, y + size * 0.55f, z - size), P(side * x * 1.2f, y + size * 0.8f, z + size * 1.5f), size * 0.34f, lid);
        }
    }

    /// <summary>Une rangée d'épines qui suit les coupes d'un tube.</summary>
    public void Crest(Limb limb, IReadOnlyList<Ring> along, int count, float height, float radius, int color, float lean = 0.8f, float out_ = 0)
    {
        for (var i = 0; i < count; i++)
        {
            var x = (i + 0.5f) / count * (along.Count - 1);
            var k = Math.Min(along.Count - 2, (int)x);
            var at = Vector3.Lerp(along[k].At, along[k + 1].At, x - k);
            var h = float.Lerp(along[k].H, along[k + 1].H, x - k);
            var w = float.Lerp(along[k].W, along[k + 1].W, x - k);
            var tall = height * (1 - 0.45f * Math.Abs(i - (count - 1) / 2f) / count);
            var from = at + P(out_ * w, h * (out_ == 0 ? 0.85f : 0.65f), 0);
            Spike(limb, from, from + P(out_ * tall * 0.7f, tall, tall * lean), radius, color, P(0, 0, -tall * 0.18f));
        }
    }

    /// <summary>Une patte : du haut vers le sol, puis trois doigts griffus vers l'avant.</summary>
    public void Leg(Limb limb, Skin skin, int toe, int claw, float toeSize, params Ring[] rings)
    {
        Shapes.Tube(Tris, limb, rings, skin, 9);
        Pivots[limb] = rings[0].At;
        var paw = rings[^1].At;
        for (var i = -1; i <= 1; i++)
        {
            var tip = paw + P(i * toeSize * 1.1f, -paw.Y + toeSize * 0.45f, -toeSize * 2.1f);
            Shapes.Tube(Tris, limb, [new(paw.X, paw.Y - toeSize * 0.2f, paw.Z, toeSize * 0.8f), new(tip, toeSize * 0.42f, toeSize * 0.4f)], Plain(toe), 7, 2);
            Spike(limb, tip, tip + P(i * toeSize * 0.3f, -toeSize * 0.42f, -toeSize * 1.1f), toeSize * 0.32f, claw, P(0, toeSize * 0.2f, 0));
        }
        Spike(limb, paw + P(0, 0, toeSize * 0.6f), paw + P(0, -toeSize * 0.6f, toeSize * 1.8f), toeSize * 0.28f, claw);
    }

    /// <summary>Une aile : bras, doigts et voiles tendues jusqu'au flanc.</summary>
    public void Wing(Limb limb, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector3[][] fingers, Vector3 flank,
        float thick, int bone, int boneShade, int claw, Func<float, float, int> sail)
    {
        Pivots[limb] = shoulder;
        Shapes.Tube(Tris, limb, [new(shoulder, thick, thick * 0.85f), new(elbow, thick * 0.62f, thick * 0.55f), new(wrist, thick * 0.5f, thick * 0.45f)],
            (_, height, ring, _) => height < 0 || ring % 3 == 0 ? boneShade : bone, 9);
        for (var i = 0; i < fingers.Length; i++)
        {
            var f = fingers[i];
            Shapes.Tube(Tris, limb, [new(f[0], thick * 0.38f, thick * 0.34f), new(f[1], thick * 0.26f, thick * 0.23f), new(f[2], thick * 0.07f, thick * 0.07f)],
                Plain(bone), 6);
            Spike(limb, f[2], f[2] + (f[2] - f[1]) * 0.1f + P(0, -thick * 0.3f, 0), thick * 0.16f, claw);
            if (i + 1 < fingers.Length) Shapes.Web(Tris, limb, f, fingers[i + 1], sail, 0.16f, 10, 8);
        }
        var mid = Vector3.Lerp(elbow, flank, 0.55f);
        Shapes.Web(Tris, limb, fingers[^1], [wrist, mid, flank], sail, 0.1f);
        Shapes.Web(Tris, limb, [shoulder, elbow, wrist], [shoulder, mid, flank], (t, u) => sail(t * 0.35f, u), 0.04f, 6, 4);
        var front = Vector3.Lerp(shoulder, wrist, 0.5f) + P(0, 0, -thick * 4);
        Shapes.Web(Tris, limb, [shoulder, front, wrist], [shoulder, elbow, wrist], (t, u) => sail(0.05f, u), 0, 6, 3);
        Spike(limb, wrist, wrist + P(Math.Sign(wrist.X) * thick, thick * 1.6f, -thick * 2.4f), thick * 0.5f, claw, P(0, thick * 0.4f, 0));
    }

    /// <summary>Un œil rond et doux : blanc éventuel, iris, deux reflets.</summary>
    public void SoftEye(Vector3 at, float side, float size, int iris, bool glow = false)
    {
        Blob(Limb.Head, at, P(size * 0.55f, size * 1.1f, size), iris, glow);
        Blob(Limb.Head, at + P(side * size * 0.22f, size * 0.22f, -size * 0.18f), P(size * 0.18f, size * 0.32f, size * 0.3f), 0xFFFFFF, true);
        Blob(Limb.Head, at + P(side * size * 0.24f, -size * 0.2f, size * 0.14f), P(size * 0.12f, size * 0.16f, size * 0.16f), 0xFFFFFF, true);
    }

    /// <summary>Des mèches de pelage semées autour d'un point, couchées vers l'arrière.</summary>
    public void Tufts(Limb limb, Vector3 center, Vector3 radius, int count, float length, int color, int other, int salt)
    {
        for (var i = 0; i < count; i++)
        {
            // Une spirale régulière couvre tout l'ellipsoïde sans hasard visible.
            var y = 1 - 2 * (i + 0.5f) / count;
            var r = MathF.Sqrt(1 - y * y);
            var a = i * 2.39996f + salt;
            var dir = P(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            var from = center + dir * radius * 0.86f;
            var to = center + dir * (radius + P(length, length, length) * 0.55f) + P(0, -length * 0.25f, length * 0.7f);
            // Les mèches sont nombreuses : peu de facettes suffisent.
            Shapes.Spike(Tris, limb, from, to, length * 0.42f, i % 3 == 0 ? other : color, sides: 4, steps: 1);
        }
    }

    /// <summary>Un duvet en petites boules, pour ce qui doit rester tout doux.</summary>
    public void Puffs(Limb limb, Vector3 center, Vector3 radius, int count, float size, int color, int other)
    {
        for (var i = 0; i < count; i++)
        {
            var y = 1 - 2 * (i + 0.5f) / count;
            var r = MathF.Sqrt(1 - y * y);
            var a = i * 2.39996f;
            var at = center + P(MathF.Cos(a) * r, y, MathF.Sin(a) * r) * radius;
            var s = size * (i % 2 == 0 ? 1 : 0.78f);
            Blob(limb, at, P(s, s, s), i % 3 == 0 ? other : color);
        }
    }

    /// <summary>Une patte d'animal à sabot.</summary>
    public void HoofLeg(Limb limb, Skin skin, int hoof, float width, params Ring[] rings)
    {
        Shapes.Tube(Tris, limb, rings, skin, 9);
        Pivots[limb] = rings[0].At;
        var foot = rings[^1].At;
        Tube(limb, Plain(hoof), 9, new(foot.X, foot.Y + width * 0.5f, foot.Z, width * 0.85f), new(foot.X, 0.004f, foot.Z - width * 0.2f, width * 1.2f, width * 1.3f));
    }

    /// <summary>Une oreille : un cornet pointu et son intérieur.</summary>
    public void Ear(Vector3 root, Vector3 tip, float width, int outside, int inside)
    {
        var middle = Vector3.Lerp(root, tip, 0.45f);
        Tube(Limb.Head, Plain(outside), 8, new(root, width * 0.7f, width * 0.4f), new(middle, width, width * 0.4f), new(tip, 0.004f, 0.004f));
        Tube(Limb.Head, Plain(inside), 6, new(root + P(0, 0, -width * 0.36f), width * 0.3f, width * 0.15f),
            new(middle + P(0, 0, -width * 0.36f), width * 0.55f, width * 0.15f), new(Vector3.Lerp(middle, tip, 0.7f) + P(0, 0, -width * 0.2f), 0.003f, 0.003f));
    }

    /// <summary>Une voile en éventail : des baleines partant d'un même point et la peau festonnée entre elles.</summary>
    public void Fan(Limb limb, Vector3 root, IReadOnlyList<Vector3> ribs, float thick, int bone, Func<float, float, int> paint,
        int dot = 0, float scallop = 0.2f)
    {
        for (var i = 0; i < ribs.Count; i++)
        {
            Shapes.Spike(Tris, limb, root, ribs[i] + (ribs[i] - root) * 0.06f, thick, bone, sides: 5);
            if (i + 1 >= ribs.Count) continue;
            Shapes.Web(Tris, limb, [root, ribs[i]], [root, ribs[i + 1]], paint, scallop, 7, 5);
            // Un point lumineux près du bord de chaque voile.
            if (dot == 0) continue;
            var at = Vector3.Lerp(root, Vector3.Lerp(ribs[i], ribs[i + 1], 0.5f), 0.68f);
            var normal = Vector3.Normalize(Vector3.Cross(ribs[i] - root, ribs[i + 1] - root));
            var size = thick * 2.6f;
            foreach (var side in (float[])[-1, 1])
                Blob(limb, at + normal * (side * thick * 0.25f), P(size, size, size) - Vector3.Abs(normal) * size * 0.75f, dot, true);
        }
    }

    /// <summary>Une nageoire ou une crête qui court le long d'une échine, tendue entre des épines.</summary>
    public void Sail(Limb limb, IReadOnlyList<(Vector3 Foot, Vector3 Top)> spines, float thick, int bone, Func<float, float, int> paint)
    {
        for (var i = 0; i < spines.Count; i++)
        {
            var (foot, top) = spines[i];
            // Seule la pointe dépasse : une baleine entière assombrirait toute la voile.
            Spike(limb, Vector3.Lerp(foot, top, 0.86f), top + (top - foot) * 0.14f, thick, bone);
            if (i + 1 >= spines.Count) continue;
            var next = spines[i + 1];
            Shapes.Web(Tris, limb, [foot, Vector3.Lerp(foot, top, 0.95f)], [next.Foot, Vector3.Lerp(next.Foot, next.Top, 0.95f)],
                (t, u) => paint(t, u), 0, 6, 4);
        }
    }

    /// <summary>Des lucioles alignées sur les flancs d'un tube.</summary>
    public void Dots(Limb limb, IReadOnlyList<Ring> along, int count, float size, int color, float height = 0.15f)
    {
        for (var i = 0; i < count; i++)
        {
            var x = (i + 0.5f) / count * (along.Count - 1);
            var k = Math.Min(along.Count - 2, (int)x);
            var at = Vector3.Lerp(along[k].At, along[k + 1].At, x - k);
            var w = float.Lerp(along[k].W, along[k + 1].W, x - k);
            var h = float.Lerp(along[k].H, along[k + 1].H, x - k);
            var s = size * (i % 2 == 0 ? 1 : 0.7f);
            foreach (var side in (float[])[-1, 1])
                Blob(limb, at + P(side * w * 0.96f, h * (height + (i % 2) * 0.22f), 0), P(s * 0.5f, s, s), color, true);
        }
    }

    public void Scale(float by)
    {
        for (var i = 0; i < Tris.Count; i++) Tris[i] = Tris[i] with { A = Tris[i].A * by, B = Tris[i].B * by, C = Tris[i].C * by };
        foreach (var limb in Pivots.Keys.ToList()) Pivots[limb] *= by;
    }

    public CreatureModel Model(Species species, string name, string role, float walk, float run) =>
        new(species, name, role, walk, run, Pivots, []) { Shapes = Tris };
}
