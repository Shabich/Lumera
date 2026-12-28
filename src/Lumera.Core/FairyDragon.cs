using System.Numerics;

namespace Lumera.Core;

/// <summary>La fée-dragon : longue et fine, voiles couleur de couchant, collerette, queue en spirale.</summary>
public static partial class Creatures
{
    private static CreatureModel FairyDragon()
    {
        const int Teal = 0x1F8C8E, Lagoon = 0x2FAE9C, Deep = 0x1C5482, Dark = 0x123A57, Belly = 0xD2EFB2, Seam = 0x93C78A,
            Orange = 0xFFA032, Coral = 0xF25462, Ember = 0xC8364E, Gold = 0xFFE66E, Horn = 0x6E4A62, HornTip = 0xC9A0A8,
            Claw = 0xF0DCC0, Iris = 0x8CFF5E, Pupil = 0x10201A;
        var tris = new List<Tri>();
        var pivots = new Dictionary<Limb, Vector3> { [Limb.Body] = V(0, 0.9f, 0) };

        // Dos sombre, flancs chatoyants, ventre en plaques.
        int Hide(float along, float height, int ring, int side)
        {
            if (height < -0.6f) return ring % 2 == 0 ? Belly : Seam;
            if (height > 0.7f) return (ring + side) % 5 == 0 ? Teal : Deep;
            var speck = Noise.Hash(80, ring, side, 0) % 7;
            return speck == 0 ? Lagoon : speck == 1 ? Shapes.Mix(Teal, Deep, 0.5f) : Teal;
        }
        void Tube(Limb limb, int sides, params Ring[] rings) => Shapes.Tube(tris, limb, rings, Hide, sides);
        void Spike(Limb limb, Vector3 from, Vector3 to, float r, int color, Vector3 bend = default, bool glow = false) =>
            Shapes.Spike(tris, limb, from, to, r, color, bend, glow);
        void Dot(Limb limb, float x, float y, float z, float size) =>
            Shapes.Blob(tris, limb, V(x, y, z), V(size * 0.5f, size, size), Gold, true);

        Tube(Limb.Body, 12, new(0, 0.99f, -0.54f, 0.1f, 0.14f), new(0, 0.96f, -0.38f, 0.19f, 0.23f), new(0, 0.93f, -0.14f, 0.2f, 0.22f),
            new(0, 0.91f, 0.12f, 0.15f, 0.17f), new(0, 0.92f, 0.36f, 0.16f, 0.18f), new(0, 0.93f, 0.56f, 0.11f, 0.12f));
        for (var i = 0; i < 6; i++)
        {
            var z = -0.36f + i * 0.16f;
            var y = i < 3 ? 1.17f - i * 0.025f : 1.07f;
            Spike(Limb.Body, V(0, y - 0.02f, z), V(0, y + 0.13f, z + 0.14f), 0.032f, i % 2 == 0 ? Orange : Coral);
        }
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 5; i++)
                Dot(Limb.Body, side * (0.185f - Math.Abs(i - 1) * 0.008f), 0.98f - i * 0.02f, -0.3f + i * 0.17f, 0.04f);

        // Cou en col de cygne et tête effilée.
        pivots[Limb.Head] = V(0, 1.02f, -0.46f);
        Tube(Limb.Head, 10, new(0, 0.99f, -0.44f, 0.16f, 0.19f), new(0, 1.14f, -0.62f, 0.125f, 0.14f), new(0, 1.34f, -0.67f, 0.102f, 0.11f),
            new(0, 1.54f, -0.68f, 0.092f, 0.098f), new(0, 1.7f, -0.77f, 0.11f, 0.11f));
        Tube(Limb.Head, 10, new(0, 1.72f, -0.73f, 0.09f, 0.095f), new(0, 1.75f, -0.87f, 0.16f, 0.15f), new(0, 1.735f, -1.0f, 0.13f, 0.115f),
            new(0, 1.695f, -1.13f, 0.078f, 0.07f), new(0, 1.685f, -1.25f, 0.062f, 0.054f), new(0, 1.69f, -1.3f, 0.015f, 0.015f));
        Shapes.Tube(tris, Limb.Head, [new(0, 1.66f, -0.84f, 0.075f, 0.045f), new(0, 1.61f, -1.04f, 0.052f, 0.028f), new(0, 1.605f, -1.21f, 0.022f, 0.016f)],
            (_, height, ring, _) => height < 0 ? Belly : Teal, 8);
        foreach (var side in (float[])[-1, 1])
        {
            Shapes.Blob(tris, Limb.Head, V(side * 0.14f, 1.79f, -0.93f), V(0.05f, 0.08f, 0.105f), Iris, true);
            Shapes.Blob(tris, Limb.Head, V(side * 0.168f, 1.79f, -0.94f), V(0.012f, 0.072f, 0.022f), Pupil);
            // Arcade, narine, crocs.
            Spike(Limb.Head, V(side * 0.09f, 1.835f, -1.02f), V(side * 0.15f, 1.87f, -0.76f), 0.03f, Deep);
            Dot(Limb.Head, side * 0.045f, 1.715f, -1.265f, 0.02f);
            Spike(Limb.Head, V(side * 0.045f, 1.665f, -1.17f), V(side * 0.048f, 1.6f, -1.165f), 0.012f, Claw);
            // Grandes cornes couchées, et une paire plus petite.
            Spike(Limb.Head, V(side * 0.07f, 1.83f, -0.84f), V(side * 0.15f, 2.1f, -0.34f), 0.045f, Horn, V(0, 0.07f, -0.02f));
            Spike(Limb.Head, V(side * 0.15f, 2.1f, -0.34f), V(side * 0.165f, 2.12f, -0.24f), 0.012f, HornTip);
            Spike(Limb.Head, V(side * 0.1f, 1.76f, -0.82f), V(side * 0.22f, 1.86f, -0.54f), 0.03f, Horn, V(0, 0.03f, 0));
            Spike(Limb.Head, V(side * 0.03f, 1.74f, -1.2f), V(side * 0.05f, 1.83f, -1.13f), 0.018f, Horn);

            // La collerette : une voile sur ses baleines.
            var root = V(side * 0.08f, 1.68f, -0.8f);
            Vector3[] ribs =
                [V(side * 0.27f, 2.0f, -0.6f), V(side * 0.37f, 1.8f, -0.45f), V(side * 0.36f, 1.56f, -0.47f), V(side * 0.24f, 1.36f, -0.56f), V(side * 0.09f, 1.27f, -0.64f)];
            for (var i = 0; i < ribs.Length; i++)
            {
                Spike(Limb.Head, root, ribs[i], 0.018f, Ember);
                if (i + 1 < ribs.Length)
                    Shapes.Web(tris, Limb.Head, [root, ribs[i]], [root, ribs[i + 1]],
                        (t, _) => t > 0.82f ? Coral : Shapes.Mix(Gold, Orange, t * 1.4f), 0.2f, 5, 4);
            }
        }
        for (var i = 0; i < 5; i++)
            Spike(Limb.Head, V(0, 1.13f + i * 0.13f, -0.53f - i * 0.028f), V(0, 1.22f + i * 0.13f, -0.41f - i * 0.03f), 0.026f, i % 2 == 0 ? Coral : Orange);

        // La queue descend puis s'enroule.
        pivots[Limb.Tail] = V(0, 0.92f, 0.5f);
        Ring[] tail =
        [
            new(0, 0.93f, 0.46f, 0.12f), new(0, 0.82f, 0.74f, 0.1f), new(0, 0.68f, 1.0f, 0.082f), new(0, 0.62f, 1.28f, 0.07f),
            new(0, 0.71f, 1.55f, 0.06f), new(0, 0.93f, 1.7f, 0.05f), new(0, 1.18f, 1.64f, 0.042f), new(0, 1.28f, 1.45f, 0.035f),
            new(0, 1.18f, 1.28f, 0.029f), new(0, 1.01f, 1.3f, 0.023f), new(0, 0.96f, 1.43f, 0.016f), new(0, 1.04f, 1.51f, 0.006f),
        ];
        Tube(Limb.Tail, 10, tail);
        for (var i = 1; i < 9; i++)
        {
            var r = tail[i];
            foreach (var side in (float[])[-1, 1]) Dot(Limb.Tail, side * r.W * 0.98f, r.At.Y, r.At.Z, 0.038f - i * 0.002f);
        }
        for (var i = 1; i < 5; i++)
            Spike(Limb.Tail, tail[i].At + V(0, tail[i].H * 0.8f, 0), tail[i].At + V(0, tail[i].H + 0.1f, 0.12f), 0.022f, i % 2 == 0 ? Orange : Coral);

        // Deux pattes arrière : à l'avant, ce sont les ailes qui portent.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            var x = side * 0.22f;
            Ring[] leg = [new(side * 0.13f, 0.93f, 0.34f, 0.125f), new(x * 1.15f, 0.6f, 0.17f, 0.07f), new(x, 0.3f, 0.45f, 0.038f), new(x, 0.06f, 0.33f, 0.05f)];
            Shapes.Tube(tris, limb, leg, (along, height, ring, _) => along > 0.72f ? Dark : height > 0.5f ? Deep : ring % 3 == 0 ? Lagoon : Teal, 9);
            pivots[limb] = leg[0].At;
            var paw = leg[^1].At;
            for (var toe = -1; toe <= 1; toe++)
            {
                var tip = paw + V(toe * 0.065f, -0.035f, -0.13f);
                Shapes.Tube(tris, limb, [new(paw.X, paw.Y - 0.015f, paw.Z, 0.032f, 0.03f), new(tip, 0.019f, 0.017f)], (_, _, _, _) => Dark, 6, 2);
                Spike(limb, tip, tip + V(toe * 0.015f, -0.022f, -0.06f), 0.015f, Claw);
            }
        }

        // Ailes repliées : le poignet touche terre et les longs doigts remontent le long du dos.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            Vector3 P(float x, float y, float z) => V(x * side, y, z);
            var shoulder = P(0.14f, 1.08f, -0.24f);
            var elbow = P(0.42f, 0.82f, 0.04f);
            var wrist = P(0.33f, 0.1f, -0.44f);
            pivots[limb] = shoulder;
            Shapes.Tube(tris, limb, [new(shoulder, 0.085f, 0.085f), new(elbow, 0.052f, 0.052f), new(wrist, 0.042f, 0.042f)],
                (along, _, ring, _) => along > 0.75f ? Dark : ring % 3 == 0 ? Deep : Teal, 9);
            for (var toe = -1; toe <= 1; toe++)
            {
                var tip = wrist + P(toe * 0.06f, -0.065f, -0.12f);
                Shapes.Tube(tris, limb, [new(wrist, 0.03f, 0.03f), new(tip, 0.018f, 0.016f)], (_, _, _, _) => Dark, 6, 2);
                Spike(limb, tip, tip + P(toe * 0.015f, -0.02f, -0.065f), 0.016f, Claw);
            }
            Vector3[][] folded =
            [
                [wrist, P(0.44f, 0.86f, -0.16f), P(0.36f, 1.66f, 0.62f)],
                [wrist, P(0.45f, 0.74f, -0.02f), P(0.38f, 1.42f, 0.86f)],
                [wrist, P(0.44f, 0.6f, 0.06f), P(0.36f, 1.14f, 0.98f)],
                [wrist, P(0.4f, 0.46f, 0.06f), P(0.3f, 0.82f, 0.9f)],
            ];
            for (var i = 0; i < folded.Length; i++)
            {
                Shapes.Tube(tris, limb, [new(folded[i][0], 0.03f, 0.03f), new(folded[i][1], 0.022f, 0.022f), new(folded[i][2], 0.006f, 0.006f)],
                    (_, _, _, _) => i == 0 ? Deep : Teal, 6);
                Spike(limb, folded[i][2], folded[i][2] + P(-0.01f, 0.07f, 0.05f), 0.012f, HornTip);
                if (i + 1 >= folded.Length) continue;
                // La voile plissée entre deux doigts.
                Shapes.Web(tris, limb, folded[i], folded[i + 1], (t, u) => t > 0.9f ? Ember : Math.Abs(u - 0.5f) < 0.15f && t < 0.6f ? Gold
                    : Shapes.Mix(Orange, Coral, (t - 0.25f) * 1.6f), 0.1f);
                foreach (var t in (float[])[0.3f, 0.65f])
                    Shapes.Blob(tris, limb, Vector3.Lerp(Vector3.Lerp(folded[i][1], folded[i][2], t), Vector3.Lerp(folded[i + 1][1], folded[i + 1][2], t), 0.5f)
                        + P(0.012f, 0, 0), V(0.016f, 0.05f, 0.05f), Gold, true);
            }
            Shapes.Web(tris, limb, folded[3], [wrist, P(0.24f, 0.62f, 0.06f), P(0.15f, 0.92f, 0.36f)], (_, _) => Teal, 0.06f, 6, 4);
            Shapes.Web(tris, limb, [shoulder, elbow, wrist], [shoulder, P(0.22f, 0.7f, -0.2f), wrist], (_, _) => Lagoon, 0, 6, 3);
            Spike(limb, wrist, wrist + P(0.11f, 0.03f, -0.07f), 0.028f, Horn);
        }

        // Les ailes : bras, quatre doigts, et des voiles qui passent du soleil au corail.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 P(float x, float y, float z) => V(x * side, y, z);
            var shoulder = P(0.14f, 1.1f, -0.22f);
            var elbow = P(0.62f, 1.22f, -0.08f);
            var wrist = P(1.08f, 1.18f, -0.6f);
            pivots[limb] = shoulder;
            Shapes.Tube(tris, limb, [new(shoulder, 0.075f, 0.065f), new(elbow, 0.045f, 0.04f), new(wrist, 0.038f, 0.034f)],
                (_, height, ring, _) => height < 0 ? Teal : ring % 3 == 0 ? Deep : Dark, 8);
            Vector3[][] fingers =
            [
                [wrist, P(1.9f, 1.22f, -0.82f), P(2.75f, 1.17f, -0.72f)],
                [wrist, P(1.8f, 1.2f, -0.3f), P(2.55f, 1.13f, 0.08f)],
                [wrist, P(1.55f, 1.18f, 0.06f), P(2.02f, 1.1f, 0.74f)],
                [wrist, P(1.1f, 1.16f, 0.16f), P(1.22f, 1.08f, 1.02f)],
            ];
            int Sail(float t, float u)
            {
                if (t < 0.14f) return Teal;
                if (t > 0.9f) return Ember;
                // Une veine claire au milieu de chaque voile.
                if (Math.Abs(u - 0.5f) < 0.08f && t < 0.62f) return Gold;
                return Shapes.Mix(Orange, Coral, (t - 0.2f) * 1.5f);
            }
            for (var i = 0; i < fingers.Length; i++)
            {
                Shapes.Tube(tris, limb, [new(fingers[i][0], 0.03f, 0.028f), new(fingers[i][1], 0.02f, 0.018f), new(fingers[i][2], 0.006f, 0.006f)],
                    (_, _, _, _) => i == 0 ? Deep : Teal, 6);
                Spike(limb, fingers[i][2], fingers[i][2] + (fingers[i][2] - fingers[i][1]) * 0.09f + V(0, -0.02f, 0), 0.012f, HornTip);
                if (i + 1 >= fingers.Length) continue;
                Shapes.Web(tris, limb, fingers[i], fingers[i + 1], Sail);
                // Lucioles semées entre les doigts.
                foreach (var (t, u, size) in ((float, float, float)[])[(0.7f, 0.32f, 0.06f), (0.78f, 0.66f, 0.045f), (0.55f, 0.74f, 0.035f)])
                {
                    var a = Vector3.Lerp(fingers[i][1], fingers[i][2], t * 2 - 1);
                    var b = Vector3.Lerp(fingers[i + 1][1], fingers[i + 1][2], t * 2 - 1);
                    var at = Vector3.Lerp(a, b, u);
                    Shapes.Blob(tris, limb, at + V(0, 0.008f, 0), V(size, 0.02f, size), Gold, true);
                }
            }
            // La voile qui rejoint le flanc, puis le bord d'attaque.
            Shapes.Web(tris, limb, fingers[3], [wrist, P(0.5f, 1.08f, 0.1f), P(0.14f, 0.98f, 0.46f)], (t, u) => u > 0.72f ? Teal : Sail(t, u * 0.5f), 0.1f);
            Shapes.Web(tris, limb, [shoulder, elbow, wrist], [shoulder, P(0.3f, 1.05f, 0.18f), P(0.14f, 0.98f, 0.46f)],
                (t, _) => t < 0.5f ? Teal : Lagoon, 0.05f, 6, 4);
            Shapes.Web(tris, limb, [shoulder, P(0.55f, 1.16f, -0.5f), wrist], [shoulder, elbow, wrist], (_, _) => Deep, 0, 6, 3);
            Spike(limb, wrist, wrist + P(0.04f, 0.1f, -0.18f), 0.035f, Horn, V(0, 0.03f, 0));
        }

        return new(Species.FeeDragon, "Fée-dragon",
            "Vouivre fine et vive : elle marche sur ses ailes repliées et les déploie pour voler. Aime les baies-lanternes.", 1.4f, 14f, pivots, [])
        { Shapes = tris };
    }
}
