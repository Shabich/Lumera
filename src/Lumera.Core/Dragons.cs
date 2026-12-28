using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le dragon carmin, légendaire : une couronne de cornes d'ivoire, un poitrail de braise, des ailes
/// immenses. Dessiné à la taille d'un drake puis agrandi.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel GreatDragon()
    {
        const int Red = 0xB4222E, Bright = 0xD8483A, Back = 0x7A1420, Night = 0x46090F, Ink = 0x22050A, Belly = 0xE8A05E, Cream = 0xFFD08A,
            Seam = 0xBE6E44, Horn = 0x2A1A20, HornRing = 0x4A323A, Ivory = 0xEADCC0, IvoryShade = 0xC4B090, Fire = 0xFFB648, Flame = 0xFF7A2A,
            Spark = 0xFFF0B0, Membrane = 0x8E1624;
        var m = new Model();
        var pelt = new Pelt(Red, Bright, Back, Night, Belly, Cream, Seam, Horn, Fire, Flame);
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static Func<Pixel, Paint> Ember() => px => new Paint((px.X + px.Y * 2) % 7 == 0 ? Spark : (px.X + px.Y) % 3 == 0 ? Flame : Fire, true);

        // Une corne en plusieurs tronçons, annelée, à la pointe d'ivoire.
        void HornChain(Limb limb, float wide, params Vector3[] points)
        {
            for (var i = 0; i + 1 < points.Length; i++)
            {
                var last = i == points.Length - 2;
                var thick = wide * (1 - i * 0.24f);
                m.Beam(limb, points[i], points[i + 1], thick, thick, last
                    ? Pelt.Solid(Ivory, IvoryShade, 61)
                    : px => px.X % 3 == 0 ? HornRing : Horn);
            }
        }
        void Spine_(Limb limb, Vector3 root, float height, float width) =>
            m.Flap(limb, root, root + P(0, height, height * 0.75f), Vector3.UnitZ, width,
                (t, _, edge) => t > 0.72f ? Ivory : edge < 0.02f ? HornRing : Horn);

        // ---------- Un poitrail énorme, des écailles lourdes ----------
        m.Pivots[Limb.Body] = P(0, 1.1f, 0);
        m.Beam(Limb.Body, P(0, 1.24f, -0.68f), P(0, 1.14f, -0.14f), 0.76f, 0.74f, pelt.Hide(1));
        m.Beam(Limb.Body, P(0, 1.12f, -0.2f), P(0, 1.08f, 0.34f), 0.58f, 0.56f, pelt.Hide(2));
        m.Beam(Limb.Body, P(0, 1.08f, 0.26f), P(0, 1.09f, 0.8f), 0.64f, 0.6f, pelt.Hide(3));
        for (var i = 0; i < 4; i++)
            m.Beam(Limb.Body, P(0, 0.93f + i * 0.13f, -0.7f - i * 0.004f), P(0, 0.95f + i * 0.13f, -0.64f), 0.4f - i * 0.06f, 0.07f, Ember());
        for (var i = 0; i < 6; i++)
            Spine_(Limb.Body, P(0, i < 2 ? 1.56f - i * 0.04f : 1.36f, -0.52f + i * 0.23f), 0.32f - Math.Abs(i - 1) * 0.028f, 0.16f);
        foreach (var side in (float[])[-1, 1])
        {
            // Des plaques d'armure aux épaules.
            m.Beam(Limb.Body, P(side * 0.37f, 1.52f, -0.62f), P(side * 0.34f, 1.42f, -0.2f), 0.16f, 0.2f,
                px => px.Face == Face.Top && px.X % 4 == 0 ? Flame : (px.X + px.Y) % 5 == 0 ? HornRing : Horn);
            Spine_(Limb.Body, P(side * 0.4f, 1.56f, -0.44f), 0.24f, 0.13f);
        }

        // ---------- Le cou et la tête couronnée ----------
        Vector3[] neck = [P(0, 1.34f, -0.56f), P(0, 1.68f, -0.82f), P(0, 2.02f, -0.9f), P(0, 2.34f, -0.98f)];
        float[] girth = [0.38f, 0.31f, 0.26f];
        m.Neck(neck, girth, pelt);
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            foreach (var t in (float[])[0.2f, 0.7f])
            {
                var root = Vector3.Lerp(neck[i], neck[i + 1], t) + back * girth[i] * 0.5f;
                m.Flap(Spine.NeckJoints[i], root, root + Vector3.Normalize(back + d * 0.8f) * (0.26f - i * 0.02f), d, 0.13f,
                    (u, _, _) => u > 0.7f ? Ivory : Horn);
            }
        }
        m.Beam(Limb.Skull, P(0, 2.37f, -0.92f), P(0, 2.35f, -1.36f), 0.42f, 0.36f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X, y = px.Y;
                if (x is >= 8 and <= 10 && y is >= 6 and <= 7)
                    return x == 10 && y == 7 ? new(0xFFFFFF, true) : x == 9 ? (Paint)Ink : new(y == 6 ? Flame : Fire, true);
                if (y == 8 && x is >= 6 and <= 11) return Horn;
                if ((y == 5 && x is >= 8 and <= 10) || (x is 7 or 11 && y is 6 or 7)) return Ink;
                if (y < 4) return Pelt.Scales(x, y, Bright, Belly, Red);
                return Pelt.Scales(x, y, Red, Bright, Back);
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Horn : Pelt.Scales(px.X, px.Y, Back, Red, Night);
            if (px.Face == Face.Bottom) return Belly;
            return Pelt.Scales(px.X, px.Y, Red, Bright, Back);
        });
        m.Beam(Limb.Skull, P(0, 2.31f, -1.32f), P(0, 2.29f, -1.74f), 0.29f, 0.22f, px => px.Face switch
        {
            Face.Left or Face.Right => px.Y == 0 ? Ink : Pelt.Scales(px.X, px.Y, Red, Bright, Back),
            Face.Top => px.X == px.Columns - 3 && px.Y is 1 or 2 or 6 or 7 ? Ink : px.Y == px.Rows / 2 ? Horn : Pelt.Scales(px.X, px.Y, Red, Bright, Back),
            Face.Far => px.Y >= px.Rows - 3 && px.X is 2 or 6 ? Flame : px.Y == 0 ? Ink : Back,
            _ => Belly,
        });
        m.Beam(Limb.Skull, P(0, 2.13f, -1.02f), P(0, 2.1f, -1.66f), 0.26f, 0.11f, px => px.Face switch
        {
            Face.Top => new Paint((px.X + px.Y) % 3 == 0 ? Fire : Flame, true),
            Face.Bottom => px.X % 3 == 2 ? Seam : Belly,
            _ => px.Y == px.Rows - 1 ? Bright : Back,
        });
        HornChain(Limb.Skull, 0.075f, P(0, 2.45f, -1.64f), P(0, 2.62f, -1.6f), P(0, 2.74f, -1.48f));
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Skull, P(side * 0.19f, 2.53f, -1.36f), P(side * 0.23f, 2.57f, -1.02f), 0.12f, 0.085f, Pelt.Solid(Back, Night, 2));
            HornChain(Limb.Skull, 0.14f, P(side * 0.13f, 2.52f, -1.06f), P(side * 0.26f, 2.74f, -0.82f), P(side * 0.34f, 2.86f, -0.56f), P(side * 0.36f, 2.9f, -0.28f));
            HornChain(Limb.Skull, 0.095f, P(side * 0.2f, 2.42f, -1.02f), P(side * 0.4f, 2.54f, -0.82f), P(side * 0.52f, 2.62f, -0.6f));
            HornChain(Limb.Skull, 0.07f, P(side * 0.2f, 2.28f, -1.06f), P(side * 0.42f, 2.26f, -0.86f), P(side * 0.54f, 2.3f, -0.7f));
            m.Flap(Limb.Skull, P(side * 0.18f, 2.3f, -0.98f), P(side * 0.56f, 2.06f, -0.6f), Vector3.UnitY, 0.34f,
                (t, s, edge) => edge < 0.03f ? Night : MathF.Abs(MathF.IEEERemainder(s, 0.085f)) < 0.014f ? Horn : Pelt.Tone(Membrane, 1 + t * 0.5f));
        }

        // ---------- La queue en fer de lance ----------
        Vector3[] tail =
        [
            P(0, 1.08f, 0.76f), P(0, 0.93f, 1.08f), P(0, 0.77f, 1.38f), P(0, 0.68f, 1.72f), P(0, 0.74f, 2.04f), P(0, 0.95f, 2.26f),
            P(0, 1.24f, 2.26f), P(0, 1.42f, 2.06f), P(0, 1.38f, 1.83f), P(0, 1.2f, 1.77f), P(0, 1.08f, 1.9f), P(0, 1.16f, 2.01f),
        ];
        float[] thick = [0.46f, 0.39f, 0.33f, 0.27f, 0.22f, 0.18f, 0.15f, 0.125f, 0.1f, 0.085f, 0.07f];
        m.Tail(tail, thick, pelt);
        for (var i = 0; i < 9; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var root = Vector3.Lerp(tail[i], tail[i + 1], 0.5f) + up * thick[i] * 0.45f;
            m.Flap(Spine.TailJoint(i), root, root + Vector3.Normalize(up + d * 0.7f) * (0.28f - i * 0.022f), d, 0.14f - i * 0.009f,
                (t, _, _) => t > 0.7f ? Ivory : Horn);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        m.Flap(last, end, end + P(0, 0.34f, 0.42f), P(0, 0.78f, -0.63f), 0.34f, (t, s, edge) => edge < 0.03f ? Ivory : MathF.Abs(s) < 0.025f ? new Paint(Fire, true) : Night);
        foreach (var side in (float[])[-1, 1])
            m.Flap(last, end, end + P(side * 0.3f, 0.04f, 0.24f), P(-0.6f, 0, side * 0.8f), 0.16f, (_, _, edge) => edge < 0.025f ? Ivory : Night);

        // ---------- Les ailes immenses ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var shoulder = P(side * 0.32f, 1.5f, -0.34f);
            m.Pivots[limb] = shoulder;
            Vector2 elbow = new(0.92f, -0.06f), wrist = new(1.55f, -0.72f);
            Vector2[] tips = [new(3.55f, -0.86f), new(3.38f, 0.12f), new(2.74f, 0.96f), new(1.66f, 1.34f)];
            Vector3 At(Vector2 v, float y = 1.58f) => P(side * v.X, y, v.Y);
            m.Beam(limb, shoulder, At(elbow), 0.2f, 0.18f, pelt.Limbs(5));
            m.Beam(limb, At(elbow), At(wrist), 0.16f, 0.14f, pelt.Limbs(6));
            foreach (var tip in tips)
            {
                var knuckle = Vector2.Lerp(wrist, tip, 0.52f);
                m.Beam(limb, At(wrist), At(knuckle), 0.095f, 0.09f, px => px.X % 5 == 0 ? Night : Back);
                m.Beam(limb, At(knuckle), At(tip), 0.055f, 0.055f, px => px.Along > 0.85f ? Ivory : px.X % 5 == 0 ? Night : Red);
            }
            HornChain(limb, 0.09f, At(wrist, 1.62f), At(new(1.68f, -1.02f), 1.68f), At(new(1.82f, -1.12f), 1.6f));
            m.Sheet(limb, P(0, 1.56f, 0), P(side, 0, 0), Vector3.UnitZ,
                [wrist, tips[0], new(2.86f, -0.26f), tips[1], new(2.46f, 0.3f), tips[2], new(1.9f, 0.7f), tips[3], new(1.1f, 0.78f), new(0.6f, 0.62f), new(0.3f, 0.66f), new(0.32f, -0.34f), elbow],
                (p, edge) =>
                {
                    if (edge < 0.05f) return Night;
                    var from = p - wrist;
                    var r = from.Length();
                    // Des veines de braise entre les doigts.
                    for (var i = 0; i + 1 < tips.Length; i++)
                    {
                        var vein = Vector2.Normalize(Vector2.Lerp(tips[i], tips[i + 1], 0.5f) - wrist);
                        var along = Vector2.Dot(from, vein);
                        if (along > 0.4f && along < 1.6f && MathF.Abs(from.X * vein.Y - from.Y * vein.X) < 0.022f) return new(Flame, true);
                    }
                    var mottle = Pelt.Grain((int)(p.X * 16), (int)(p.Y * 16), 62, 6) == 0;
                    return r < 0.6f ? Bright : r < 1.15f ? mottle ? Bright : Red : r < 1.7f ? mottle ? Red : Membrane : mottle ? Membrane : Back;
                });
        }

        // ---------- Quatre pattes de colosse ----------
        m.Legs(GreatDesign, 0.33f, 0.5f, 1.55f, pelt, Ivory, IvoryShade);
        m.Scale(GreatSize);

        return new(Species.Dragon, "Dragon carmin",
            "Créature légendaire des Pics de Brume. Posé, il accepte un ragoût et laisse une écaille.", 3f, 12f, m.Pivots) { Triangles = m.Tris };
    }
}
