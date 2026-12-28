using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le dragon des lagons : un serpent des mers au col de cygne, aux voiles de corail, aux nageoires
/// larges comme des ailes et aux longues moustaches à perles.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Orca()
    {
        const int Lagoon = 0x1E9CB4, Foam = 0x5AD4C8, Abyss = 0x143C7A, Night = 0x0E2450, Ink = 0x08162E, Belly = 0xE8F8E4,
            Cream = 0xFAFFF0, Seam = 0xAEE0D0, Coral = 0xFF7A86, Peach = 0xFFC08A, Violet = 0x9A62D8, Pearl = 0xFFF2D8,
            Glow = 0x9CFFF0, Gold = 0xFFD860;
        var m = new Model();
        var pelt = new Pelt(Lagoon, Foam, Abyss, Night, Belly, Cream, Seam, Coral, Glow, Pearl);
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // Une voile à baleines : un liseré, des rayons clairs, un dégradé depuis sa racine.
        void Veil(Limb limb, Vector3 origin, Vector3 right, Vector3 up, Vector2 root, Vector2[] outline, Vector2[] rays, int near, int mid, int far) =>
            m.Sheet(limb, origin, right, up, outline, (p, edge) =>
            {
                var from = p - root;
                foreach (var ray in rays)
                {
                    var d = Vector2.Normalize(ray - root);
                    var along = Vector2.Dot(from, d);
                    if (along > 0 && along < Vector2.Distance(ray, root) && MathF.Abs(from.X * d.Y - from.Y * d.X) < 0.019f) return Pearl;
                }
                if (edge < 0.035f) return new(Glow, true);
                if (edge < 0.08f) return far;
                var r = from.Length() + (Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 9, 5) - 2) * 0.02f;
                return r < 0.26f ? near : r < 0.5f ? mid : far;
            });

        // ---------- Le corps en fuseau ----------
        m.Pivots[Limb.Body] = P(0, 0.7f, 0);
        m.Beam(Limb.Body, P(0, 0.74f, -0.72f), P(0, 0.71f, -0.3f), 0.56f, 0.56f, pelt.Hide(1));
        m.Beam(Limb.Body, P(0, 0.7f, -0.36f), P(0, 0.68f, 0.26f), 0.6f, 0.58f, pelt.Hide(2));
        m.Beam(Limb.Body, P(0, 0.68f, 0.2f), P(0, 0.67f, 0.68f), 0.46f, 0.46f, pelt.Hide(3));
        // Le grand voile du dos, ouvert derrière la selle.
        Vector2[] tips = [new(0.2f, 1.62f), new(0.54f, 1.66f), new(0.86f, 1.52f), new(1.08f, 1.26f)];
        Veil(Limb.Body, P(0, 0, 0), Vector3.UnitZ, Vector3.UnitY, new(0.14f, 0.92f),
            [new(-0.02f, 0.94f), tips[0], new(0.3f, 1.36f), tips[1], new(0.6f, 1.34f), tips[2], new(0.82f, 1.18f), tips[3], new(0.78f, 0.88f)],
            tips, Peach, Coral, Violet);
        // De petites nageoires près de la queue.
        foreach (var side in (float[])[-1, 1])
            Veil(Limb.Body, P(side * 0.22f, 0.56f, 0.34f), Vector3.Normalize(P(side, -0.25f, 0)), Vector3.UnitZ, new(0, 0),
                [new(0, -0.1f), new(0.46f, 0.18f), new(0.34f, 0.32f), new(0.42f, 0.54f), new(0.16f, 0.5f), new(0, 0.16f)],
                [new(0.46f, 0.18f), new(0.42f, 0.54f)], Foam, Lagoon, Violet);

        // ---------- Le col de cygne ----------
        Vector3[] neck = [P(0, 0.82f, -0.64f), P(0, 1.14f, -0.92f), P(0, 1.48f, -0.96f), P(0, 1.82f, -1.04f)];
        float[] girth = [0.3f, 0.235f, 0.2f];
        m.Neck(neck, girth, pelt);
        // Une crinière de voiles le long du cou.
        for (var i = 0; i < 3; i++)
        {
            var d = neck[i + 1] - neck[i];
            var length = d.Length();
            d /= length;
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            var h = 0.34f - i * 0.04f;
            Vector2[] ends = [new(length * 0.55f, h), new(length * 1.12f, h * 0.9f)];
            Veil(Spine.NeckJoints[i], neck[i] + back * girth[i] * 0.45f, d, back, new(0, 0),
                [new(-0.02f, 0), ends[0], new(length * 0.62f, h * 0.5f), ends[1], new(length * 0.98f, 0)], ends, Peach, Coral, Violet);
        }

        // ---------- La tête couronnée ----------
        m.Beam(Limb.Skull, P(0, 1.86f, -0.98f), P(0, 1.85f, -1.34f), 0.32f, 0.29f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X, y = px.Y;
                if (x is 7 or 8 && y is 4 or 5)
                {
                    if (x == 8 && y == 5) return new(0xFFFFFF, true);
                    return x == 8 ? (Paint)Ink : new(y == 4 ? 0xE8A820 : Gold, true);
                }
                if (y == 6 && x is >= 5 and <= 9) return Ink;
                if ((y == 3 && x is 7 or 8) || (x is 6 or 9 && y is 4 or 5)) return Night;
                if (y < 3) return Pelt.Scales(x, y, Foam, Belly, Lagoon);
                return Pelt.Scales(x, y, Lagoon, Foam, Abyss);
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Coral : Pelt.Scales(px.X, px.Y, Abyss, Lagoon, Night);
            if (px.Face == Face.Bottom) return Belly;
            return Pelt.Scales(px.X, px.Y, Lagoon, Foam, Abyss);
        });
        m.Beam(Limb.Skull, P(0, 1.815f, -1.31f), P(0, 1.8f, -1.66f), 0.2f, 0.15f, px => px.Face switch
        {
            Face.Left or Face.Right => px.Y == 0 ? Night : Pelt.Scales(px.X, px.Y, Lagoon, Foam, Abyss),
            Face.Top => px.X == px.Columns - 2 && px.Y is 1 or 4 ? Ink : px.Y == px.Rows / 2 ? Coral : Pelt.Scales(px.X, px.Y, Lagoon, Foam, Abyss),
            Face.Far => px.Y == 0 ? Night : Lagoon,
            _ => Belly,
        });
        m.Beam(Limb.Skull, P(0, 1.7f, -1.16f), P(0, 1.695f, -1.6f), 0.17f, 0.07f,
            px => px.Face == Face.Top ? 0x8A2A5A : px.Face == Face.Bottom ? (px.X % 3 == 2 ? Seam : Belly) : Foam);
        m.Box(Limb.Skull, P(0, 2.02f, -1.22f), P(0.1f, 0.08f, 0.12f), px => new Paint(px.Face == Face.Top ? 0xFFFFFF : Pearl, true));
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Skull, P(side * 0.14f, 2.0f, -1.34f), P(side * 0.17f, 2.03f, -1.08f), 0.08f, 0.055f, Pelt.Solid(Abyss, Night, 2));
            // Des cornes de corail nacré.
            Vector3 a = P(side * 0.09f, 1.98f, -1.1f), b = P(side * 0.2f, 2.22f, -0.96f), c = P(side * 0.3f, 2.34f, -0.72f);
            Func<Pixel, Paint> Reef = px => px.X % 3 == 0 ? Peach : Coral;
            m.Beam(Limb.Skull, a, b, 0.078f, 0.078f, px => px.X % 4 == 0 ? Peach : Pearl);
            m.Beam(Limb.Skull, b, c, 0.052f, 0.052f, Reef);
            m.Beam(Limb.Skull, c, P(side * 0.34f, 2.46f, -0.56f), 0.032f, 0.032f, Pelt.Solid(Pearl, Peach));
            m.Beam(Limb.Skull, b, P(side * 0.36f, 2.4f, -1.04f), 0.036f, 0.036f, Reef);
            m.Beam(Limb.Skull, c, P(side * 0.34f, 2.58f, -0.72f), 0.028f, 0.028f, Reef);
            // Les ouïes en éventail.
            Veil(Limb.Skull, P(side * 0.14f, 1.84f, -1.04f), Vector3.Normalize(P(side * 0.7f, 0, 0.72f)), Vector3.UnitY, new(0, 0),
                [new(0, 0.14f), new(0.22f, 0.44f), new(0.3f, 0.24f), new(0.52f, 0.14f), new(0.34f, 0.0f), new(0.48f, -0.24f), new(0.24f, -0.2f), new(0.16f, -0.42f), new(0, -0.14f)],
                [new(0.22f, 0.44f), new(0.52f, 0.14f), new(0.48f, -0.24f), new(0.16f, -0.42f)], Peach, Coral, Violet);
            // De longues moustaches qui finissent par une perle.
            Vector3 w0 = P(side * 0.09f, 1.79f, -1.6f), w1 = P(side * 0.34f, 1.7f, -1.7f), w2 = P(side * 0.52f, 1.46f, -1.5f), w3 = P(side * 0.56f, 1.3f, -1.22f);
            m.Beam(Limb.Skull, w0, w1, 0.034f, 0.034f, Pelt.Solid(Peach, Coral));
            m.Beam(Limb.Skull, w1, w2, 0.028f, 0.028f, Pelt.Solid(Peach, Coral));
            m.Beam(Limb.Skull, w2, w3, 0.022f, 0.022f, Pelt.Solid(Peach, Coral));
            m.Box(Limb.Skull, w3, P(0.08f, 0.08f, 0.08f), _ => new Paint(Glow, true));
        }

        // ---------- La longue queue qui ondule, et son grand voile ----------
        Vector3[] tail =
        [
            P(0, 0.67f, 0.62f), P(0, 0.64f, 0.86f), P(0, 0.6f, 1.1f), P(0, 0.56f, 1.34f), P(0, 0.56f, 1.58f), P(0, 0.6f, 1.8f),
            P(0, 0.68f, 2.0f), P(0, 0.78f, 2.18f), P(0, 0.9f, 2.33f), P(0, 1.02f, 2.46f),
        ];
        float[] thick = [0.4f, 0.34f, 0.29f, 0.245f, 0.205f, 0.17f, 0.14f, 0.11f, 0.085f];
        m.Tail(tail, thick, pelt);
        for (var i = 0; i < 8; i++)
        {
            var d = tail[i + 1] - tail[i];
            var length = d.Length();
            d /= length;
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var h = 0.22f - i * 0.016f;
            Veil(Spine.TailJoint(i), tail[i] + up * thick[i] * 0.45f, d, up, new(0, 0),
                [new(-0.02f, 0), new(length * 1.2f, h), new(length * 0.95f, 0)], [new(length * 1.2f, h)], Coral, Coral, Violet);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        Vector2[] fan = [new(0.16f, 0.78f), new(0.5f, 0.62f), new(0.72f, 0.24f), new(0.66f, -0.2f), new(0.4f, -0.46f)];
        Veil(last, end, Vector3.UnitZ, Vector3.UnitY, new(0, 0),
            [new(-0.08f, 0.04f), fan[0], new(0.3f, 0.46f), fan[1], new(0.48f, 0.22f), fan[2], new(0.44f, 0), fan[3], new(0.32f, -0.18f), fan[4], new(-0.06f, -0.04f)],
            fan, Peach, Coral, Violet);
        foreach (var side in (float[])[-1, 1])
            Veil(last, end, Vector3.Normalize(P(side, 0, 0)), Vector3.UnitZ, new(0, 0),
                [new(0, -0.08f), new(0.56f, 0.2f), new(0.34f, 0.28f), new(0.44f, 0.6f), new(0, 0.12f)],
                [new(0.56f, 0.2f), new(0.44f, 0.6f)], Foam, Lagoon, Violet);

        // ---------- Les nageoires, larges comme des ailes ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var shoulder = P(side * 0.27f, 0.64f, -0.42f);
            m.Pivots[limb] = shoulder;
            var wrist = new Vector2(0.52f, -0.42f);
            Vector2[] points = [new(1.56f, -0.5f), new(1.4f, -0.02f), new(1.06f, 0.34f), new(0.62f, 0.46f)];
            Vector3 At(Vector2 v) => P(side * (0.27f + v.X), 0.65f, -0.42f + v.Y);
            m.Beam(limb, shoulder, At(wrist), 0.14f, 0.11f, pelt.Limbs(5));
            foreach (var point in points)
                m.Beam(limb, At(wrist), At(Vector2.Lerp(wrist, point, 0.9f)), 0.045f, 0.04f, px => px.X % 4 == 0 ? Abyss : Lagoon);
            Veil(limb, P(side * 0.27f, 0.64f, -0.42f), Vector3.Normalize(P(side, 0, 0)), Vector3.UnitZ, wrist,
                [new(0, -0.1f), new(0.5f, -0.5f), points[0], new(1.2f, -0.26f), points[1], new(0.98f, 0.0f), points[2], new(0.66f, 0.16f), points[3], new(0, 0.3f)],
                points, Foam, Lagoon, Violet);
        }

        return new(Species.Orque, "Dragon des lagons",
            "Grand serpent des mers aux voiles de corail, doux avec qui l'apprivoise : nage vite et partage son air. Aime le nectar.",
            1.6f, 11f, m.Pivots, []) { Shapes = m.Tris };
    }
}
