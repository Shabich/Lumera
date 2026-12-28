using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le drake des parois : un grimpeur trapu à la crête de feuilles dorées, aux bois d'écorce et aux
/// voiles de plané. Des volumes droits, des textures en pixels, des feuilles découpées.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Drake()
    {
        const int Jade = 0x2C9A62, Leaf = 0x6CC55A, Deep = 0x1C6C50, Night = 0x104034, Ink = 0x08261E,
            Belly = 0xF2EBB0, Cream = 0xFFF8D0, Seam = 0xC9C478, Gold = 0xFFD24A, Amber = 0xF5922E, Rust = 0xC4562E,
            Bark = 0x7A4A32, BarkLight = 0xA06A42, Wood = 0xF2DCA8, Claw = 0xF6E8C4, Iris = 0xFFC42E, Glow = 0xC8FF7A;
        var m = new Model();
        var pelt = new Pelt(Jade, Leaf, Deep, Night, Belly, Cream, Seam, Gold, Glow, 0xE8FF9A);
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // ---------- Les feuilles : nervure, veines, liseré roux ----------
        // Une feuille va de sa tige à sa pointe dans le plan donné par deux directions.
        void Blade(Limb limb, Vector3 root, Vector3 along, Vector3 across, float length, float width, bool green = false)
        {
            Vector2[] outline =
            [
                new(0, -width * 0.12f), new(length * 0.18f, -width * 0.42f), new(length * 0.34f, -width * 0.3f), new(length * 0.52f, -width * 0.5f),
                new(length * 0.66f, -width * 0.28f), new(length, 0), new(length * 0.7f, width * 0.3f), new(length * 0.54f, width * 0.5f),
                new(length * 0.36f, width * 0.32f), new(length * 0.2f, width * 0.44f), new(0, width * 0.12f),
            ];
            along = Vector3.Normalize(along);
            // La largeur est toujours d'équerre avec la tige.
            across = Vector3.Normalize(across - along * Vector3.Dot(across, along));
            m.Sheet(limb, root, along, across, outline, (p, edge) =>
            {
                if (MathF.Abs(p.Y) < 0.019f) return green ? Night : p.X > length * 0.55f && p.X < length * 0.8f ? Amber : Rust;
                if (edge < 0.033f) return green ? Night : Rust;
                // Les veines partent de la nervure vers la pointe.
                if (MathF.Abs(MathF.IEEERemainder(p.X - MathF.Abs(p.Y) * 0.9f, 0.13f)) < 0.017f) return green ? Jade : Amber;
                var t = p.X / length;
                if (green) return t < 0.35f ? Deep : t < 0.7f ? Jade : Leaf;
                return t < 0.25f ? Leaf : t < 0.62f ? Gold : Shapes.Mix(Gold, Amber, (t - 0.62f) * 2.6f);
            });
        }

        // ---------- Corps : un poitrail large, une taille, des hanches ----------
        m.Pivots[Limb.Body] = P(0, 0.9f, 0);
        m.Beam(Limb.Body, P(0, 1.02f, -0.52f), P(0, 0.95f, -0.05f), 0.5f, 0.48f, pelt.Hide(1));
        m.Beam(Limb.Body, P(0, 0.94f, -0.1f), P(0, 0.91f, 0.3f), 0.375f, 0.375f, pelt.Hide(2));
        m.Beam(Limb.Body, P(0, 0.91f, 0.24f), P(0, 0.94f, 0.62f), 0.44f, 0.42f, pelt.Hide(3));
        // Des plaques d'écorce aux épaules et aux hanches.
        foreach (var side in (float[])[-1, 1])
        {
            Func<Pixel, Paint> Plate(int salt) => px => (px.X + px.Y * 2) % 7 == 0 ? BarkLight : Pelt.Grain(px.X / 2, px.Y, salt, 4) == 0 ? Night : Bark;
            m.Beam(Limb.Body, P(side * 0.25f, 1.16f, -0.46f), P(side * 0.24f, 1.08f, -0.14f), 0.11f, 0.16f, Plate(2));
            m.Beam(Limb.Body, P(side * 0.215f, 1.08f, 0.3f), P(side * 0.205f, 1.08f, 0.56f), 0.1f, 0.13f, Plate(3));
        }

        // ---------- La crête de feuilles sur le dos ----------
        for (var i = 0; i < 5; i++)
        {
            var z = -0.36f + i * 0.22f;
            var tall = 0.5f - MathF.Abs(i - 1) * 0.065f;
            var lean = Vector3.Normalize(P(0, 0.78f, 0.62f));
            Blade(Limb.Body, P(0, i < 2 ? 1.18f - i * 0.04f : 1.07f, z), lean, Vector3.Cross(Vector3.UnitX, lean), tall, tall * 0.62f);
        }

        // ---------- Les voiles de plané : de grandes feuilles sur les flancs ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = P(side * 0.24f, 1.04f, -0.2f);
            m.Pivots[limb] = root;
            foreach (var (tip, width) in ((Vector3, float)[])
                     [(P(side * 1.28f, 1.04f, -0.46f), 0.4f), (P(side * 1.34f, 1.035f, 0.06f), 0.46f), (P(side * 0.98f, 1.03f, 0.52f), 0.4f)])
            {
                var along = tip - root;
                var length = along.Length();
                var across = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, along));
                Blade(limb, root, along, across, length, width);
                m.Beam(limb, root, root + along * 0.62f, 0.042f, 0.042f, Pelt.Solid(Bark, BarkLight, 4));
            }
        }

        // ---------- Cou et tête ----------
        Vector3[] neck = [P(0, 1.06f, -0.44f), P(0, 1.25f, -0.66f), P(0, 1.47f, -0.73f), P(0, 1.69f, -0.81f)];
        float[] girth = [0.27f, 0.225f, 0.19f];
        m.Neck(neck, girth, pelt);
        m.Beam(Limb.Skull, P(0, 1.725f, -0.76f), P(0, 1.705f, -1.1f), 0.31f, 0.27f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X, y = px.Y;
                if (x is 6 or 7 && y is 4 or 5)
                {
                    if (x == 7 && y == 5) return new(0xFFFFFF, true);
                    return x == 7 ? (Paint)Ink : new(y == 4 ? 0xE89A10 : Iris, true);
                }
                if (y == 6 && x is >= 4 and <= 8) return Ink;
                if ((y == 3 && x is 6 or 7) || (x is 5 or 8 && y is 4 or 5)) return Night;
                if (y < 3) return Pelt.Scales(x, y, Leaf, Belly, Jade);
                return Pelt.Scales(x, y, Jade, Leaf, Deep);
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Gold : Pelt.Scales(px.X, px.Y, Deep, Jade, Night);
            if (px.Face == Face.Bottom) return Belly;
            return Pelt.Scales(px.X, px.Y, Jade, Leaf, Deep);
        });
        // Un museau court et un bec de corne.
        m.Beam(Limb.Skull, P(0, 1.675f, -1.07f), P(0, 1.65f, -1.34f), 0.22f, 0.16f, px => px.Face switch
        {
            Face.Left or Face.Right => px.Y == 0 ? Night : px.X >= px.Columns - 3 ? Wood : Pelt.Scales(px.X, px.Y, Jade, Leaf, Deep),
            Face.Top => px.X >= px.Columns - 3 ? Wood : px.X == px.Columns - 4 && px.Y is 1 or 5 ? Ink : px.Y == px.Rows / 2 ? Gold : Pelt.Scales(px.X, px.Y, Jade, Leaf, Deep),
            Face.Far => px.Y == 0 ? Night : Wood,
            _ => Belly,
        });
        m.Beam(Limb.Skull, P(0, 1.55f, -0.93f), P(0, 1.545f, -1.29f), 0.185f, 0.07f,
            px => px.Face == Face.Top ? 0x8A2E3A : px.Face == Face.Bottom ? (px.X % 3 == 2 ? Seam : Belly) : Leaf);
        m.Box(Limb.Skull, P(0, 1.875f, -0.99f), P(0.08f, 0.05f, 0.1f), _ => new Paint(Glow, true));
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Skull, P(side * 0.135f, 1.855f, -1.1f), P(side * 0.165f, 1.89f, -0.84f), 0.08f, 0.06f, Pelt.Solid(Deep, Night, 2));
            // Des bois recourbés comme des branches, avec leurs jeunes feuilles.
            Func<Pixel, Paint> Trunk = px => px.X % 4 == 0 || Pelt.Grain(px.X, px.Y, 6, 6) == 0 ? BarkLight : Bark;
            Vector3 a = P(side * 0.09f, 1.83f, -0.86f), b = P(side * 0.19f, 2.04f, -0.7f), c = P(side * 0.27f, 2.19f, -0.48f), d = P(side * 0.3f, 2.34f, -0.34f);
            m.Beam(Limb.Skull, a, b, 0.082f, 0.082f, Trunk);
            m.Beam(Limb.Skull, b, c, 0.058f, 0.058f, Trunk);
            m.Beam(Limb.Skull, c, d, 0.036f, 0.036f, Pelt.Solid(Wood, Claw));
            m.Beam(Limb.Skull, b, P(side * 0.36f, 2.22f, -0.76f), 0.04f, 0.04f, Trunk);
            Blade(Limb.Skull, P(side * 0.36f, 2.21f, -0.76f), P(side * 0.6f, 0.8f, 0.1f), P(0, 0, 1), 0.2f, 0.14f, true);
            Blade(Limb.Skull, c, P(side, 0.45f, 0.35f), P(0, 0.4f, -1), 0.19f, 0.13f, true);
            // Les joues portent trois feuilles en collerette.
            var cheek = P(side * 0.15f, 1.68f, -0.84f);
            Blade(Limb.Skull, cheek, P(side * 0.55f, 0.55f, 0.62f), P(0, 0.75f, -0.66f), 0.42f, 0.22f);
            Blade(Limb.Skull, cheek, P(side * 0.62f, 0, 0.78f), Vector3.UnitY, 0.46f, 0.24f);
            Blade(Limb.Skull, cheek, P(side * 0.5f, -0.55f, 0.66f), P(0, 0.77f, 0.64f), 0.36f, 0.2f);
        }
        // Une collerette de petites feuilles le long du cou.
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            var root = Vector3.Lerp(neck[i], neck[i + 1], 0.45f) + back * girth[i] * 0.45f;
            var lean = Vector3.Normalize(back + d * 0.7f);
            Blade(Spine.NeckJoints[i], root, lean, Vector3.Cross(Vector3.UnitX, lean), 0.25f - i * 0.02f, 0.16f);
        }

        // ---------- La queue, terminée par un bouquet ----------
        Vector3[] tail =
        [
            P(0, 0.95f, 0.56f), P(0, 0.83f, 0.82f), P(0, 0.69f, 1.06f), P(0, 0.62f, 1.33f), P(0, 0.69f, 1.58f), P(0, 0.88f, 1.73f),
            P(0, 1.12f, 1.71f), P(0, 1.26f, 1.54f), P(0, 1.21f, 1.35f), P(0, 1.06f, 1.31f), P(0, 0.97f, 1.42f), P(0, 1.04f, 1.5f),
        ];
        float[] thick = [0.3f, 0.25f, 0.21f, 0.175f, 0.145f, 0.12f, 0.1f, 0.085f, 0.072f, 0.06f, 0.05f];
        m.Tail(tail, thick, pelt);
        for (var i = 1; i < 8; i += 2)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var lean = Vector3.Normalize(up + d * 0.6f);
            Blade(Spine.TailJoint(i), tail[i] + up * thick[i] * 0.45f, lean, Vector3.Cross(Vector3.UnitX, lean), 0.27f - i * 0.018f, 0.17f - i * 0.01f);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        foreach (var side in (float[])[-1, 0, 1])
            Blade(last, end, P(side * 0.55f, 0.75f - MathF.Abs(side) * 0.3f, 0.55f), P(1 - MathF.Abs(side) * 0.6f, -side * 0.6f, 0), 0.42f, 0.24f);

        // ---------- Quatre pattes articulées, aux griffes de grimpeur ----------
        foreach (var (limbs, side) in ((Limb[], float)[])
                 [([Limb.LegFL, Limb.KneeFL, Limb.PawFL, Limb.LegBL, Limb.KneeBL, Limb.PawBL], -1),
                  ([Limb.LegFR, Limb.KneeFR, Limb.PawFR, Limb.LegBR, Limb.KneeBR, Limb.PawBR], 1)])
        {
            var rig = DrakeRig;
            for (var pair = 0; pair < 2; pair++)
            {
                var (top, knee, ankle) = pair == 0 ? (rig.Shoulder, rig.Elbow, rig.Wrist) : (rig.Hip, rig.Knee, rig.Ankle);
                Limb upper = limbs[pair * 3], lower = limbs[pair * 3 + 1], paw = limbs[pair * 3 + 2];
                var x = side * 0.3f;
                Vector3 At(Vector2 v) => P(x, v.Y, v.X);
                m.Pivots[upper] = P(side * 0.21f, top.Y, top.X);
                m.Pivots[lower] = At(knee);
                m.Pivots[paw] = At(ankle);
                var fat = pair == 0 ? 1f : 1.12f;
                m.Beam(upper, P(side * 0.22f, top.Y + 0.06f, top.X), At(Vector2.Lerp(top, knee, 1.08f)), 0.16f * fat, 0.21f * fat, pelt.Limbs(pair + 1));
                m.Beam(lower, At(Vector2.Lerp(knee, ankle, -0.1f)), At(Vector2.Lerp(knee, ankle, 1.06f)), 0.11f * fat, 0.125f * fat, pelt.Limbs(pair + 3));
                var heel = ankle.X - 0.04f;
                m.Beam(paw, At(ankle + new Vector2(0, 0.03f)), P(x, 0.07f, heel - 0.05f), 0.092f, 0.092f, Pelt.Solid(Deep, Night, 3));
                m.Box(paw, P(x, 0.05f, heel - 0.08f), P(0.17f, 0.1f, 0.18f), Pelt.Solid(Night, Ink, 4));
                for (var toe = -1; toe <= 1; toe++)
                    m.Beam(paw, P(x + toe * 0.058f, 0.06f, heel - 0.15f), P(x + toe * 0.075f, 0.014f, heel - 0.28f), 0.042f, 0.042f, Pelt.Solid(Claw, Wood));
                // Une petite feuille au coude et au genou.
                Blade(upper, At(knee), P(side * 0.5f, 0.3f, pair == 0 ? 0.8f : -0.5f), P(0, 1, 0), 0.22f, 0.13f, true);
            }
        }

        return new(Species.Drake, "Drake des parois",
            "Compagnon à crête de feuilles : grimpe les falaises et plane sur ses voiles. Aime la galette de lune.",
            1.3f, 10f, m.Pivots, []) { Shapes = m.Tris };
    }
}
