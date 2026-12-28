using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le drake des parois : un lézard de roche ocre, bas et massif, cuirassé de dalles, à la corne de nez,
/// aux veines de lave et à la queue relevée. Ses membranes ne se déploient que pour planer.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel Drake()
    {
        const int Orange = 0xD2702A, Ochre = 0xEE9A45, Clay = 0xA4481F, Umber = 0x5C2A1A, Ink = 0x2A120C,
            Sand = 0xF0D4A0, Cream = 0xFFEDC8, Seam = 0xC49A68, Bone = 0xF6E2B8, BoneDark = 0xC8A878,
            Stone = 0xB8603A, StoneLight = 0xD88A58, StoneDark = 0x7A3A26, Lava = 0xFFC93A, Ember = 0xFF7A1A, Claw = 0x3A2420;
        var m = new Model();
        var pelt = new Pelt(Orange, Ochre, Clay, Umber, Sand, Cream, Seam, Ember, Lava, Ember) { Glows = false };
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // La pierre : des blocs joints en quinconce, arêtes claires, et de rares fissures où couve la lave.
        Func<Pixel, Paint> Rock(int salt) => px =>
        {
            var y = px.Y + (int)px.Face * 2;
            var row = y / 4;
            var x = px.X + row % 2 * 3;
            if (x % 7 == 0 || y % 4 == 0)
                return Pelt.Grain(x / 3, y, salt, 23) == 0 ? new Paint(Lava, true) : (Paint)StoneDark;
            if (y % 4 == 3) return StoneLight;
            return Pelt.Grain(x / 7, row, salt + 1, 3) == 0 ? Orange : Stone;
        };
        var horn = Pelt.Solid(Bone, BoneDark, 7);

        // Une pointe de roche en deux tronçons, claire au bout.
        void Spike(Limb limb, Vector3 root, Vector3 tip, float girth, int salt)
        {
            var mid = Vector3.Lerp(root, tip, 0.55f);
            m.Beam(limb, root, mid, girth, girth * 1.15f, Rock(salt));
            m.Beam(limb, Vector3.Lerp(root, tip, 0.45f), tip, girth * 0.5f, girth * 0.55f, horn);
        }

        // ---------- Corps : bas, large des épaules ----------
        m.Pivots[Limb.Body] = P(0, 0.85f, 0);
        m.Beam(Limb.Body, P(0, 0.93f, -0.58f), P(0, 0.9f, -0.08f), 0.68f, 0.6f, pelt.Hide(1));
        m.Beam(Limb.Body, P(0, 0.86f, -0.14f), P(0, 0.85f, 0.3f), 0.56f, 0.5f, pelt.Hide(2));
        m.Beam(Limb.Body, P(0, 0.86f, 0.24f), P(0, 0.88f, 0.66f), 0.6f, 0.54f, pelt.Hide(3));
        // Le poitrail pâle, en plaques.
        m.Beam(Limb.Body, P(0, 0.7f, -0.68f), P(0, 0.68f, -0.24f), 0.44f, 0.2f,
            px => px.Face == Face.Top ? Orange : (px.X + px.Y * 2) % 4 == 0 ? Seam : px.Y % 2 == 0 ? Cream : Sand);
        // Les dalles de l'échine, qui se chevauchent comme des tuiles.
        for (var i = 0; i < 6; i++)
        {
            var z = -0.54f + i * 0.215f;
            var top = 1.2f - MathF.Abs(i - 1) * 0.022f - (i is 3 or 4 ? 0.05f : 0);
            var wide = 0.42f - i * 0.022f;
            m.Beam(Limb.Body, P(0, top, z), P(0, top + 0.09f, z + 0.25f), wide, 0.12f, Rock(10 + i));
            Spike(Limb.Body, P(0, top + 0.03f, z + 0.09f), P(0, top + 0.3f - i * 0.018f, z + 0.27f), 0.13f - i * 0.008f, 20 + i);
        }
        // Deux rangées de pointes et les blocs d'épaules et de hanches.
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, P(side * 0.29f, 1.12f, -0.56f), P(side * 0.31f, 1.13f, -0.16f), 0.2f, 0.19f, Rock(30));
            Spike(Limb.Body, P(side * 0.3f, 1.18f, -0.42f), P(side * 0.48f, 1.38f, -0.24f), 0.13f, 31);
            Spike(Limb.Body, P(side * 0.31f, 1.12f, -0.24f), P(side * 0.5f, 1.24f, -0.04f), 0.1f, 32);
            m.Beam(Limb.Body, P(side * 0.25f, 1.06f, 0.26f), P(side * 0.26f, 1.07f, 0.64f), 0.17f, 0.17f, Rock(33));
            Spike(Limb.Body, P(side * 0.26f, 1.11f, 0.42f), P(side * 0.4f, 1.27f, 0.6f), 0.1f, 34);
        }

        // ---------- Les membranes de plané, repliées (cachées) au sol ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = P(side * 0.3f, 1.02f, -0.3f);
            m.Pivots[limb] = root;
            m.Sheet(limb, root, P(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.04f), new(0.62f, -0.2f), new(1.34f, -0.1f), new(1.02f, 0.14f), new(1.14f, 0.42f), new(0.7f, 0.46f), new(0.66f, 0.72f), new(0.3f, 0.66f), new(0, 0.62f)],
                (p, edge) =>
                {
                    if (edge < 0.035f) return Umber;
                    var angle = MathF.Atan2(p.Y + 0.02f, p.X + 0.02f);
                    if (MathF.Abs(MathF.IEEERemainder(angle, 0.38f)) * p.Length() < 0.022f) return Clay;
                    var r = p.Length();
                    return r < 0.45f ? Orange : r < 0.9f ? Ochre : Lava;
                });
            m.Beam(limb, root, root + P(side * 0.66f, 0, -0.18f), 0.09f, 0.08f, Rock(40));
            m.Beam(limb, root + P(side * 0.6f, 0, -0.17f), root + P(side * 1.32f, 0, -0.09f), 0.055f, 0.05f, horn);
        }

        // ---------- Un cou court et épais, porté en avant ----------
        Vector3[] neck = [P(0, 0.98f, -0.5f), P(0, 1.08f, -0.74f), P(0, 1.16f, -0.92f), P(0, 1.2f, -1.08f)];
        float[] girth = [0.45f, 0.38f, 0.33f];
        m.Neck(neck, girth, pelt);
        for (var i = 0; i < 3; i++)
        {
            var at = Vector3.Lerp(neck[i], neck[i + 1], 0.4f) + P(0, girth[i] * 0.5f, 0);
            Spike(Spine.NeckJoints[i], at, at + P(0, 0.19f - i * 0.025f, 0.15f), 0.11f - i * 0.012f, 50 + i);
        }

        // ---------- La tête : front bas, lourde mâchoire, corne sur le nez ----------
        m.Beam(Limb.Skull, P(0, 1.21f, -1.03f), P(0, 1.18f, -1.38f), 0.4f, 0.3f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                if (Gaze(px) is { } eye) return eye;
                return px.Y < 2 ? Sand : Pelt.Scales(px.X, px.Y, Orange, Ochre, Clay);
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Umber : Pelt.Scales(px.X, px.Y, Clay, Orange, Umber);
            return px.Face == Face.Bottom ? Sand : Pelt.Scales(px.X, px.Y, Orange, Ochre, Clay);
        });
        // Le museau, la gueule fermée et ses crocs d'en bas.
        m.Beam(Limb.Skull, P(0, 1.16f, -1.35f), P(0, 1.11f, -1.64f), 0.3f, 0.22f, px => px.Face switch
        {
            Face.Left or Face.Right => px.Y == 0 ? Ink : px.Y == 1 && px.X % 3 == 0 ? Cream : Pelt.Scales(px.X, px.Y, Orange, Ochre, Clay),
            Face.Top => px.X == px.Columns - 2 && (px.Y == 1 || px.Y == px.Rows - 2) ? Ink : Pelt.Scales(px.X, px.Y, Orange, Ochre, Clay),
            Face.Far => px.Y == 0 ? Ink : px.Y == 1 && px.X % 2 == 0 ? Cream : Clay,
            _ => Sand,
        });
        m.Beam(Limb.Skull, P(0, 1.01f, -1.08f), P(0, 0.995f, -1.58f), 0.27f, 0.1f,
            px => px.Face == Face.Bottom ? (px.X % 3 == 2 ? Seam : Sand) : px.Face == Face.Top ? 0x6A2418 : px.Y == 0 ? Seam : Sand);
        Vector3[] nose = [P(0, 1.22f, -1.52f), P(0, 1.37f, -1.66f), P(0, 1.56f, -1.69f)];
        m.Beam(Limb.Skull, nose[0], nose[1], 0.12f, 0.13f, horn);
        m.Beam(Limb.Skull, nose[1] - P(0, 0.03f, -0.02f), nose[2], 0.065f, 0.07f, _ => Cream);
        foreach (var side in (float[])[-1, 1])
        {
            // Arcades de pierre, cornes couchées vers l'arrière et barbe de cailloux.
            m.Beam(Limb.Skull, P(side * 0.17f, 1.34f, -1.34f), P(side * 0.2f, 1.39f, -1.08f), 0.12f, 0.09f, Rock(60));
            m.Beam(Limb.Skull, P(side * 0.16f, 1.36f, -1.1f), P(side * 0.28f, 1.47f, -0.88f), 0.1f, 0.1f, horn);
            m.Beam(Limb.Skull, P(side * 0.27f, 1.46f, -0.9f), P(side * 0.33f, 1.6f, -0.72f), 0.055f, 0.055f, _ => Cream);
            Spike(Limb.Skull, P(side * 0.19f, 1.16f, -1.12f), P(side * 0.4f, 1.13f, -0.9f), 0.11f, 61);
            Spike(Limb.Skull, P(side * 0.17f, 1.05f, -1.16f), P(side * 0.3f, 0.94f, -0.98f), 0.08f, 62);
        }

        // ---------- La queue : épaisse, relevée au bout, coiffée d'une masse de roche ----------
        Vector3[] tail =
        [
            P(0, 0.88f, 0.6f), P(0, 0.76f, 0.9f), P(0, 0.64f, 1.18f), P(0, 0.56f, 1.46f), P(0, 0.54f, 1.74f),
            P(0, 0.6f, 2.0f), P(0, 0.74f, 2.2f), P(0, 0.93f, 2.32f), P(0, 1.13f, 2.33f),
        ];
        float[] thick = [0.46f, 0.39f, 0.32f, 0.26f, 0.21f, 0.17f, 0.14f, 0.12f];
        m.Tail(tail, thick, pelt);
        for (var i = 0; i < 7; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0 || (MathF.Abs(up.Y) < 0.2f && up.Z > 0)) up = -up;
            var root = Vector3.Lerp(tail[i], tail[i + 1], 0.35f) + up * thick[i] * 0.45f;
            Spike(Spine.TailJoint(i), root, root + up * (0.2f - i * 0.016f) + d * 0.14f, 0.12f - i * 0.009f, 70 + i);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        m.Box(last, end + P(0, 0.07f, 0), P(0.24f, 0.22f, 0.22f), Rock(80));
        foreach (var (x, y, z) in ((float, float, float)[])[(0.24f, 0.07f, 0), (-0.24f, 0.07f, 0), (0, 0.34f, 0), (0, 0.12f, 0.22f)])
            Spike(last, end + P(x * 0.3f, 0.07f + y * 0.2f, z * 0.3f), end + P(x, y, z), 0.11f, 81);

        // ---------- Quatre pattes trapues et écartées ----------
        var rig = DrakeRig;
        m.Legs(rig, 0.31f, 0.45f, 1.55f, pelt, Claw, Ink);
        foreach (var side in (float[])[-1, 1])
        {
            var arm = side < 0 ? Limb.LegFL : Limb.LegFR;
            var thigh = side < 0 ? Limb.LegBL : Limb.LegBR;
            m.Beam(arm, P(side * 0.4f, rig.Shoulder.Y + 0.02f, rig.Shoulder.X - 0.02f), P(side * 0.5f, rig.Elbow.Y + 0.06f, rig.Elbow.X), 0.2f, 0.24f, Rock(90));
            Spike(arm, P(side * 0.5f, rig.Elbow.Y, rig.Elbow.X), P(side * 0.66f, rig.Elbow.Y + 0.14f, rig.Elbow.X + 0.2f), 0.1f, 91);
            m.Beam(thigh, P(side * 0.4f, rig.Hip.Y + 0.02f, rig.Hip.X), P(side * 0.5f, rig.Knee.Y + 0.08f, rig.Knee.X), 0.22f, 0.28f, Rock(92));
        }

        return new(Species.Drake, "Drake des parois",
            "Compagnon de roche ocre : grimpe les falaises et plane sur ses membranes. Aime la galette de lune.",
            1.3f, 10f, m.Pivots) { Triangles = m.Tris };

        // Un œil de braise enfoncé sous l'arcade, près du bout du crâne.
        static Paint? Gaze(Pixel px)
        {
            var u = px.X - (px.Columns - 6);
            var v = px.Y - (px.Rows - 4);
            if (v == 1 && u is >= -1 and <= 3 || v == 0 && u is -1 or 3 || v == -1 && u is >= 0 and <= 2) return Ink;
            if (v != 0 || u is < 0 or > 2) return null;
            return u == 2 ? new Paint(0xFFFFFF, true) : u == 1 ? (Paint)Ink : new Paint(Lava, true);
        }
    }
}
