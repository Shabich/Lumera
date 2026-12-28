using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le basilic : massif et bas sur pattes, couronné de cristaux, aux cornes de bélier en nacre et à la
/// grande collerette. Des volumes droits, des textures en pixels, des voiles découpées.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Basilisk()
    {
        const int Deep = 0x2A2670, Violet = 0x4E46A8, Lilac = 0x7A6AD0, Night = 0x1C1848, Ink = 0x100C30,
            Belly = 0xF0C8E4, Cream = 0xFCE4F4, Seam = 0xC89CCC, Magenta = 0xD8489C, Rose = 0xFF8CB8, Gold = 0xFFD86A,
            Ice = 0x8AF4FF, IceDeep = 0x44B4E0, Pink = 0xFF9CE8, PinkDeep = 0xD060C0, Pearl = 0xF4ECFF, PearlRing = 0xC8B4E8;
        var m = new Model();
        var pelt = new Pelt(Violet, Lilac, Deep, Night, Belly, Cream, Seam, Magenta, Pink, Ice);
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // Un cristal : un prisme qui luit, sa pointe claire, et deux éclats à ses pieds.
        void Crystal(Limb limb, Vector3 from, Vector3 to, float r, bool ice)
        {
            int main = ice ? Ice : Pink, shade = ice ? IceDeep : PinkDeep;
            Func<Pixel, Paint> Facet(bool tip) => px =>
                new(tip || px.Face == Face.Top ? Shapes.Mix(main, 0xFFFFFF, 0.45f) : px.Face == Face.Bottom ? shade
                    : (px.X + px.Y) % 5 == 0 ? 0xFFFFFF : px.Y == 0 ? shade : main, true);
            var span = to - from;
            var mid = from + span * 0.68f;
            m.Beam(limb, from, mid, r * 2, r * 2, Facet(false));
            m.Beam(limb, mid, from + span * 0.86f, r * 1.3f, r * 1.3f, Facet(false));
            m.Beam(limb, from + span * 0.86f, to, r * 0.65f, r * 0.65f, Facet(true));
            var side = Vector3.Normalize(Vector3.Cross(span, P(0, 0, 1)));
            foreach (var s in (float[])[-1, 1])
                m.Beam(limb, from, from + span * 0.42f + side * s * r * 2.2f, r, r, Facet(false));
        }

        // ---------- Un corps énorme, plus haut aux épaules ----------
        m.Pivots[Limb.Body] = P(0, 0.9f, 0);
        m.Beam(Limb.Body, P(0, 1.14f, -0.76f), P(0, 1.08f, -0.2f), 0.92f, 0.82f, pelt.Hide(1));
        m.Beam(Limb.Body, P(0, 1.01f, -0.28f), P(0, 0.93f, 0.34f), 0.76f, 0.66f, pelt.Hide(2));
        m.Beam(Limb.Body, P(0, 0.9f, 0.26f), P(0, 0.9f, 0.76f), 0.66f, 0.56f, pelt.Hide(3));
        // Des cailloux de pierre incrustés le long des flancs.
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 4; i++)
                m.Box(Limb.Body, P(side * (0.47f - i * 0.04f), 1.3f - i * 0.1f, -0.62f + i * 0.36f), P(0.08f, 0.14f, 0.18f),
                    px => (px.X + px.Y) % 4 == 0 ? Lilac : Pelt.Grain(px.X, px.Y, 8, 3) == 0 ? Night : Deep);
        for (var i = 0; i < 5; i++)
        {
            var z = -0.6f + i * 0.3f;
            var top = i == 0 ? 1.52f : i == 1 ? 1.46f : i == 2 ? 1.28f : 1.15f;
            var tall = 0.56f - MathF.Abs(i - 1) * 0.07f;
            Crystal(Limb.Body, P(0, top - 0.08f, z), P(0, top + tall, z + tall * 0.42f), 0.09f - i * 0.006f, i % 2 == 0);
            foreach (var side in (float[])[-1, 1])
                Crystal(Limb.Body, P(side * (0.36f - i * 0.025f), top - 0.16f, z + 0.1f),
                    P(side * (0.66f - i * 0.04f), top - 0.16f + tall * 0.55f, z + 0.3f), 0.052f, i % 2 != 0);
        }

        // ---------- La tête : large, sous une arcade de pierre ----------
        m.Pivots[Limb.Head] = P(0, 1.02f, -0.72f);
        m.Beam(Limb.Head, P(0, 1.08f, -0.66f), P(0, 1.06f, -1.06f), 0.56f, 0.5f, pelt.Hide(4));
        m.Beam(Limb.Head, P(0, 1.08f, -0.98f), P(0, 1.06f, -1.42f), 0.66f, 0.46f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X, y = px.Y;
                if (x is >= 8 and <= 9 && y is >= 7 and <= 9)
                {
                    if (x == 9 && y == 9) return new(0xFFFFFF, true);
                    return x == 9 ? (Paint)Ink : new(y == 7 ? IceDeep : Ice, true);
                }
                if (y == 10 && x is >= 6 and <= 11) return Lilac;
                if ((y == 6 && x is >= 8 and <= 9) || (x is 7 or 10 && y is >= 7 and <= 9)) return Ink;
                if (y < 4) return Pelt.Scales(x, y, Lilac, Belly, Violet);
                return Pelt.Scales(x, y, Violet, Lilac, Deep);
            }
            if (px.Face == Face.Top) return Math.Abs(px.Y - px.Rows / 2) <= 1 && px.X % 3 == 0 ? Magenta : Pelt.Scales(px.X, px.Y, Deep, Violet, Night);
            if (px.Face == Face.Bottom) return px.X % 3 == 0 ? Cream : Belly;
            return Pelt.Scales(px.X, px.Y, Violet, Lilac, Deep);
        });
        m.Beam(Limb.Head, P(0, 1.0f, -1.38f), P(0, 0.97f, -1.72f), 0.46f, 0.27f, px => px.Face switch
        {
            Face.Left or Face.Right => px.Y == 0 ? Ink : Pelt.Scales(px.X, px.Y, Violet, Lilac, Deep),
            Face.Top => px.X == px.Columns - 3 && px.Y is 3 or 4 or 10 or 11 ? Ink : px.Y == px.Rows / 2 ? Magenta : Pelt.Scales(px.X, px.Y, Violet, Lilac, Deep),
            Face.Far => px.Y == 0 ? Ink : px.Y == px.Rows - 3 && px.X is 3 or 4 or 10 or 11 ? Ink : Violet,
            _ => Belly,
        });
        m.Beam(Limb.Head, P(0, 0.79f, -0.94f), P(0, 0.76f, -1.64f), 0.48f, 0.15f, px => px.Face switch
        {
            Face.Top => 0x6A2050,
            Face.Bottom => px.X % 3 == 2 ? Seam : Belly,
            _ => px.Y == px.Rows - 1 ? Lilac : Deep,
        });
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, P(side * 0.29f, 1.3f, -1.42f), P(side * 0.34f, 1.34f, -1.06f), 0.15f, 0.11f, Pelt.Solid(Deep, Night, 2));
            // Cornes de bélier enroulées, couleur de nacre.
            Vector3[] horn =
            [
                P(side * 0.22f, 1.3f, -1.04f), P(side * 0.48f, 1.55f, -0.9f), P(side * 0.7f, 1.5f, -0.74f),
                P(side * 0.8f, 1.24f, -0.76f), P(side * 0.75f, 1.06f, -0.95f), P(side * 0.66f, 1.12f, -1.14f),
            ];
            float[] wide = [0.18f, 0.15f, 0.12f, 0.085f, 0.05f];
            for (var i = 0; i < wide.Length; i++)
                m.Beam(Limb.Head, horn[i], horn[i + 1], wide[i], wide[i], px => px.X % 3 == 0 ? PearlRing : Pearl);
            // La grande collerette à baleines.
            var root = new Vector2(0, 0);
            m.Sheet(Limb.Head, P(side * 0.27f, 1.0f, -0.86f), Vector3.Normalize(P(side * 0.86f, 0, 0.5f)), Vector3.UnitY,
                [new(0, 0.3f), new(0.3f, 0.78f), new(0.44f, 0.52f), new(0.76f, 0.46f), new(0.62f, 0.18f), new(0.84f, -0.06f),
                 new(0.6f, -0.2f), new(0.66f, -0.52f), new(0.38f, -0.44f), new(0.24f, -0.68f), new(0, -0.3f)],
                (p, edge) =>
                {
                    var from = p - root;
                    var angle = MathF.Atan2(from.Y, from.X);
                    var r = from.Length();
                    if (MathF.Abs(MathF.IEEERemainder(angle - 0.1f, 0.5f)) * r < 0.022f) return Deep;
                    if (edge < 0.04f) return new(Ice, true);
                    if (edge < 0.09f) return Magenta;
                    if (Vector2.Distance(p, new(0.45f, 0.14f)) < 0.07f) return new(Gold, true);
                    if (Vector2.Distance(p, new(0.45f, 0.14f)) < 0.11f) return Magenta;
                    return r < 0.3f ? Gold : r < 0.52f ? Rose : Magenta;
                });
            // De longues moustaches de pierre rose.
            m.Beam(Limb.Head, P(side * 0.2f, 0.95f, -1.66f), P(side * 0.46f, 0.8f, -1.72f), 0.045f, 0.045f, Pelt.Solid(Rose, Magenta));
            m.Beam(Limb.Head, P(side * 0.46f, 0.8f, -1.72f), P(side * 0.58f, 0.54f, -1.56f), 0.03f, 0.03f, Pelt.Solid(Rose, Magenta));
        }
        Crystal(Limb.Head, P(0, 1.24f, -1.24f), P(0, 1.68f, -1.36f), 0.072f, false);
        m.Box(Limb.Head, P(0, 1.31f, -1.4f), P(0.13f, 0.07f, 0.13f), _ => new Paint(Ice, true));

        // ---------- La queue, terminée par une massue de cristaux ----------
        Vector3[] tail =
        [
            P(0, 0.9f, 0.7f), P(0, 0.79f, 0.95f), P(0, 0.69f, 1.19f), P(0, 0.59f, 1.43f), P(0, 0.53f, 1.67f), P(0, 0.51f, 1.89f),
            P(0, 0.52f, 2.09f), P(0, 0.56f, 2.27f), P(0, 0.62f, 2.43f),
        ];
        float[] thick = [0.5f, 0.42f, 0.35f, 0.29f, 0.24f, 0.2f, 0.17f, 0.15f];
        m.Tail(tail, thick, pelt);
        for (var i = 0; i < 7; i++)
        {
            var from = Vector3.Lerp(tail[i], tail[i + 1], 0.5f) + P(0, thick[i] * 0.4f, 0);
            Crystal(Spine.TailJoint(i), from, from + P(0, 0.3f - i * 0.022f, 0.17f), 0.055f - i * 0.003f, i % 2 != 0);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        foreach (var (x, y, z, ice) in ((float, float, float, bool)[])
                 [(0.36f, 0.14f, 0.14f, true), (-0.36f, 0.14f, 0.14f, false), (0, 0.5f, 0.2f, true), (0.22f, 0.36f, 0.3f, false), (-0.22f, 0.36f, 0.3f, true), (0, 0.06f, 0.44f, false)])
            Crystal(last, end, end + P(x, y, z), 0.075f, ice);

        // ---------- Quatre grosses pattes écartées ----------
        var rig = BasiliskRig;
        m.Legs(rig, 0.46f, 0.66f, 1.6f, pelt, Pearl, PearlRing);
        foreach (var side in (float[])[-1, 1])
            Crystal(side < 0 ? Limb.LegFL : Limb.LegFR, P(side * 0.72f, rig.Elbow.Y, rig.Elbow.X), P(side * 1.0f, rig.Elbow.Y + 0.28f, rig.Elbow.X + 0.22f), 0.055f, true);

        return new(Species.Basilic, "Basilic",
            "Compagnon massif couronné de cristaux : pétrifie les rôdeurs. Aime le ragoût des profondeurs.",
            1f, 6f, m.Pivots, []) { Shapes = m.Tris };
    }
}
