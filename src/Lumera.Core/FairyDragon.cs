using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// La fée-dragon : une vouivre fine au long cou, à la collerette orange et aux grandes ailes à ocelles.
/// Des volumes droits, des textures en pixels, des voiles découpées.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel FairyDragon()
    {
        const int Teal = 0x1E8C8C, Lagoon = 0x35AE9E, Deep = 0x1A5A80, Night = 0x123C5C, Ink = 0x0C2438,
            Belly = 0xD6F0B4, Cream = 0xF0FAD0, Seam = 0x8CC490,
            Gold = 0xFFD658, Orange = 0xFF9A30, Flame = 0xF46A34, Coral = 0xE84660, Ember = 0xA8264A,
            Spot = 0xFFF0A0, Horn = 0x5C3A58, HornRing = 0x7E5470, HornTip = 0xD8B4A8, Claw = 0xF2DEC0,
            Iris = 0x8CFF4A, Pupil = 0x0A1A10, White = 0xFFFFFF;
        var m = new Model();
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static int Grain(int x, int y, int salt, int of) => (int)(Noise.Hash(120 + salt, x, y, 0) % (uint)of);

        // Des écailles imbriquées : une lèvre claire, une ombre dessous, une rangée sur deux décalée.
        int Scales(int x, int y, int main, int light, int shade)
        {
            var row = y / 2;
            var at = (x + row % 2 * 2) % 4;
            if (y % 2 == 1) return at is 1 or 2 ? light : main;
            return at == 0 ? shade : Grain(x / 4, row, 1, 6) == 0 ? shade : main;
        }

        static int Tone(int rgb, float by) =>
            Math.Min(255, (int)((rgb >> 16 & 255) * by)) << 16 | Math.Min(255, (int)((rgb >> 8 & 255) * by)) << 8 | Math.Min(255, (int)((rgb & 255) * by));

        // La peau du corps, du cou et de la queue : dos sombre, flancs, ventre en plaques, lucioles.
        Func<Pixel, Paint> Hide(int salt, bool lights = true) => px =>
        {
            switch (px.Face)
            {
                case Face.Bottom:
                    return px.X % 3 == 2 ? Seam : px.X % 3 == 0 ? Cream : Belly;
                case Face.Top:
                    var middle = Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1;
                    if (middle) return px.X % 3 == 0 ? Coral : Night;
                    return Scales(px.X, px.Y, Deep, Teal, Night);
                case Face.Left or Face.Right:
                    var low = (px.Y + 0.5f) / px.Rows;
                    if (low < 0.16f) return px.X % 3 == 2 ? Seam : Belly;
                    if (low < 0.3f) return (px.X + px.Y) % 2 == 0 ? Seam : Lagoon;
                    if (low > 0.82f) return Scales(px.X, px.Y, Deep, Teal, Night);
                    if (lights && px.Y == (int)(px.Rows * 0.56f) && (px.X + salt) % 4 == 1) return new(Spot, true);
                    if (lights && px.Y == (int)(px.Rows * 0.56f) - 1 && (px.X + salt) % 4 == 3) return new(Gold, true);
                    return Scales(px.X + salt, px.Y, Teal, Lagoon, Deep);
                default:
                    return Scales(px.X, px.Y, Teal, Lagoon, Deep);
            }
        };
        Func<Pixel, Paint> Solid(int main, int shade, int salt = 0) => px => Grain(px.X, px.Y + (int)px.Face * 17, salt, 5) == 0 ? shade : main;

        // ---------- Corps ----------
        m.Pivots[Limb.Body] = P(0, 0.93f, 0);
        m.Beam(Limb.Body, P(0, 0.99f, -0.52f), P(0, 0.93f, -0.08f), 0.43f, 0.47f, Hide(1));
        m.Beam(Limb.Body, P(0, 0.93f, -0.13f), P(0, 0.92f, 0.28f), 0.3f, 0.33f, Hide(2));
        m.Beam(Limb.Body, P(0, 0.92f, 0.22f), P(0, 0.95f, 0.55f), 0.345f, 0.37f, Hide(3));

        // ---------- Cou en S et tête : trois articulations, puis le crâne ----------
        Vector3[] neck = [P(0, 1.0f, -0.42f), P(0, 1.24f, -0.64f), P(0, 1.52f, -0.72f), P(0, 1.78f, -0.8f)];
        float[] girth = [0.235f, 0.2f, 0.17f];
        Limb[] joints = [Limb.Head, Limb.Neck2, Limb.Neck3];
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            m.Pivots[joints[i]] = neck[i];
            m.Beam(joints[i], neck[i] - d * 0.045f, neck[i + 1] + d * 0.045f, girth[i], girth[i] * 1.1f, Hide(4 + i, i < 2));
        }
        m.Pivots[Limb.Skull] = neck[3];

        // Le crâne porte les yeux ; le museau les narines, la gueule et les crocs.
        m.Beam(Limb.Skull, P(0, 1.815f, -0.76f), P(0, 1.8f, -1.07f), 0.27f, 0.25f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                int x = px.X, y = px.Y;
                if (x is 6 or 7 && y is 3 or 4)
                {
                    if (x == 7 && y == 4) return new(White, true);
                    return x == 7 ? (Paint)Pupil : new(y == 3 ? 0x3FC43A : Iris, true);
                }
                if (y == 5 && x is >= 4 and <= 8) return Ink;
                if ((y == 2 && x is 6 or 7) || (x is 5 or 8 && y is 3 or 4)) return Night;
                if (y < 2) return Scales(x, y, Lagoon, Belly, Teal);
                return Scales(x, y, Teal, Lagoon, Deep);
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 || (px.X % 3 == 0 && Math.Abs(px.Y - px.Rows / 2) == 2) ? Coral : Scales(px.X, px.Y, Deep, Teal, Night);
            if (px.Face == Face.Bottom) return Belly;
            return Scales(px.X, px.Y, Teal, Lagoon, Deep);
        });
        m.Beam(Limb.Skull, P(0, 1.775f, -1.04f), P(0, 1.755f, -1.36f), 0.17f, 0.135f, px =>
        {
            switch (px.Face)
            {
                case Face.Left or Face.Right:
                    if (px.Y == 0) return Night;
                    return Scales(px.X, px.Y, Teal, Lagoon, Deep);
                case Face.Top:
                    if (px.X == px.Columns - 2 && px.Y is 1 or 3) return Ink;
                    return px.Y == px.Rows / 2 && px.X < px.Columns - 3 ? Coral : Scales(px.X, px.Y, Teal, Lagoon, Deep);
                case Face.Far:
                    return px.Y == px.Rows - 2 && px.X is 1 or 3 ? Ink : px.Y == 0 ? Night : Teal;
                default:
                    return Belly;
            }
        });
        m.Beam(Limb.Skull, P(0, 1.665f, -0.92f), P(0, 1.655f, -1.31f), 0.145f, 0.062f,
            px => px.Face == Face.Top ? 0x8A2C48 : px.Face == Face.Bottom ? (px.X % 3 == 2 ? Seam : Belly)
                : Lagoon);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Skull, P(side * 0.115f, 1.915f, -1.06f), P(side * 0.14f, 1.945f, -0.82f), 0.07f, 0.055f, Solid(Deep, Night, 2));
            // Deux grandes cornes annelées et deux petites.
            Func<Pixel, Paint> Ringed(int tip) => px => px.Face is Face.Near or Face.Far ? tip : px.X % 3 == 0 ? HornRing : Horn;
            m.Beam(Limb.Skull, P(side * 0.075f, 1.9f, -0.86f), P(side * 0.135f, 2.045f, -0.62f), 0.075f, 0.075f, Ringed(Horn));
            m.Beam(Limb.Skull, P(side * 0.13f, 2.035f, -0.64f), P(side * 0.175f, 2.13f, -0.42f), 0.055f, 0.055f, Ringed(Horn));
            m.Beam(Limb.Skull, P(side * 0.172f, 2.125f, -0.44f), P(side * 0.19f, 2.165f, -0.28f), 0.032f, 0.032f, Solid(HornTip, Claw));
            m.Beam(Limb.Skull, P(side * 0.12f, 1.8f, -0.82f), P(side * 0.235f, 1.865f, -0.6f), 0.048f, 0.048f, Ringed(HornTip));

            // La collerette : un éventail à baleines et ocelles.
            var root = new Vector2(0.01f, 0.02f);
            m.Sheet(Limb.Skull, P(side * 0.115f, 1.66f, -0.83f), Vector3.Normalize(P(side * 0.62f, 0, 0.78f)), Vector3.UnitY,
                [new(0, 0.2f), new(0.1f, 0.44f), new(0.19f, 0.3f), new(0.36f, 0.38f), new(0.33f, 0.19f), new(0.46f, 0.08f), new(0.31f, 0.0f),
                 new(0.37f, -0.2f), new(0.2f, -0.15f), new(0.13f, -0.33f), new(0.06f, -0.16f), new(0, -0.1f)],
                (p, edge) =>
                {
                    var from = p - root;
                    var angle = MathF.Atan2(from.Y, from.X);
                    var eye = Vector2.Distance(p, new(0.22f, 0.12f));
                    if (eye < 0.028f) return Ember;
                    if (eye < 0.062f) return new(Spot, true);
                    if (MathF.Abs(MathF.IEEERemainder(angle - 0.18f, 0.55f)) * from.Length() < 0.019f) return Ember;
                    if (edge < 0.035f) return 0xFF6A6E;
                    var r = from.Length();
                    return r < 0.15f ? 0xFFF08A : r < 0.3f ? Gold : Orange;
                });
        }

        // ---------- Crête d'épines, du front à la queue ----------
        void Crest(Limb limb, Vector3 from, Vector3 to, float height)
        {
            var along = to - from;
            var length = along.Length();
            along /= length;
            var up = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX));
            if (up.Y < 0 && MathF.Abs(up.Y) > 0.3f || MathF.Abs(up.Y) <= 0.3f && up.Z < 0) up = -up;
            var teeth = Math.Max(1, (int)MathF.Round(length / 0.11f));
            var outline = new List<Vector2> { new(0, -0.03f) };
            for (var i = 0; i < teeth; i++)
            {
                var step = length / teeth;
                outline.Add(new(i * step, 0.02f));
                outline.Add(new((i + 1.05f) * step, height * (1 - 0.2f * (i % 2))));
                outline.Add(new((i + 0.85f) * step, 0.02f));
            }
            outline.Add(new(length, -0.03f));
            m.Sheet(limb, from, along, up, [.. outline], (p, edge) => p.Y > height * 0.62f ? Ember : p.Y > height * 0.3f ? Coral : Orange);
        }
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            Crest(joints[i], neck[i] + back * girth[i] * 0.52f, neck[i + 1] + back * girth[i] * 0.52f, 0.11f);
        }
        Crest(Limb.Body, P(0, 1.2f, -0.44f), P(0, 1.13f, -0.08f), 0.13f);
        Crest(Limb.Body, P(0, 1.085f, -0.06f), P(0, 1.085f, 0.26f), 0.11f);
        Crest(Limb.Body, P(0, 1.11f, 0.26f), P(0, 1.13f, 0.52f), 0.1f);

        // ---------- La queue qui s'enroule ----------
        Vector3[] tail =
        [
            P(0, 0.94f, 0.5f), P(0, 0.83f, 0.77f), P(0, 0.7f, 1.02f), P(0, 0.63f, 1.3f), P(0, 0.7f, 1.56f), P(0, 0.9f, 1.72f),
            P(0, 1.15f, 1.7f), P(0, 1.29f, 1.52f), P(0, 1.24f, 1.32f), P(0, 1.08f, 1.28f), P(0, 0.98f, 1.4f), P(0, 1.06f, 1.49f),
        ];
        float[] thick = [0.25f, 0.21f, 0.178f, 0.15f, 0.128f, 0.11f, 0.095f, 0.08f, 0.066f, 0.052f, 0.04f];
        // Les trois premiers tronçons vont ensemble ; chacun des suivants a son articulation.
        Limb Joint(int i) => i < 3 ? Limb.Tail : Limb.Tail2 + (i - 3);
        for (var i = 0; i < thick.Length; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            if (i == 0 || i >= 3) m.Pivots[Joint(i)] = tail[i];
            m.Beam(Joint(i), tail[i] - d * thick[i] * 0.3f, tail[i + 1] + d * thick[i] * 0.3f, thick[i], thick[i], Hide(9 + i));
        }
        for (var i = 0; i < 6; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            Crest(Joint(i), tail[i] + up * thick[i] * 0.48f, tail[i + 1] + up * thick[i] * 0.48f, 0.1f - i * 0.012f);
        }

        // ---------- Pattes arrière ----------
        Func<Pixel, Paint> Limbs(int salt) => px =>
            px.Face is Face.Left or Face.Right && px.Y == px.Rows / 2 && (px.X + salt) % 5 == 2 ? new Paint(Gold, true)
            : px.Along > 0.75f ? Scales(px.X, px.Y, Deep, Teal, Night) : Scales(px.X + salt, px.Y, Teal, Lagoon, Deep);
        // Trois tronçons articulés : cuisse, jambe, pied.
        foreach (var (thigh, shin, paw, side) in ((Limb, Limb, Limb, float)[])
                 [(Limb.LegBL, Limb.KneeBL, Limb.PawBL, -1), (Limb.LegBR, Limb.KneeBR, Limb.PawBR, 1)])
        {
            Vector3 At(Vector2 v) => P(side * 0.23f, v.Y, v.X);
            m.Pivots[thigh] = P(side * 0.14f, Hip.Y, Hip.X);
            m.Pivots[shin] = At(Knee);
            m.Pivots[paw] = At(Ankle);
            m.Beam(thigh, P(side * 0.17f, 1.0f, 0.38f), P(side * 0.23f, 0.57f, 0.145f), 0.14f, 0.19f, Limbs(1));
            m.Beam(shin, P(side * 0.23f, 0.62f, 0.17f), P(side * 0.23f, 0.28f, 0.47f), 0.092f, 0.11f, Limbs(2));
            m.Beam(paw, P(side * 0.23f, 0.33f, 0.455f), P(side * 0.23f, 0.05f, 0.32f), 0.072f, 0.078f, Solid(Deep, Night, 3));
            m.Box(paw, P(side * 0.23f, 0.045f, 0.27f), P(0.135f, 0.09f, 0.16f), Solid(Night, Ink, 4));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(paw, P(side * 0.23f + toe * 0.047f, 0.05f, 0.21f), P(side * 0.23f + toe * 0.062f, 0.012f, 0.1f), 0.032f, 0.032f, Solid(Claw, HornTip));
        }

        // ---------- La peau des ailes ----------
        // Un soleil couchant depuis le poignet, des veines, des ocelles et un liseré sombre.
        Paint Sail(Vector2 p, float edge, Vector2 wrist, (Vector2 At, float R)[] eyes, Vector2[] tips, float reach = 1)
        {
            foreach (var (at, r) in eyes)
            {
                var d = Vector2.Distance(p, at);
                if (d < r * 0.34f) return new(Spot, true);
                if (d < r * 0.66f) return Ember;
                if (d < r) return new(Spot, true);
                if (d < r * 1.3f) return Ember;
            }
            if (edge < 0.04f) return Ember;
            if (edge < 0.085f) return Coral;
            // Deux veines entre chaque paire de doigts.
            var from = p - wrist;
            for (var i = 0; i + 1 < tips.Length; i++)
            {
                var vein = Vector2.Normalize(Vector2.Lerp(tips[i], tips[i + 1], 0.5f) - wrist);
                var along = Vector2.Dot(from, vein);
                if (along > 0.22f && along < from.Length() && MathF.Abs(from.X * vein.Y - from.Y * vein.X) < 0.022f && along * reach < 0.95f) return Gold;
            }
            var r2 = from.Length() * reach + (Grain((int)(p.X * 32), (int)(p.Y * 32), 5, 7) - 3) * 0.018f;
            return r2 < 0.3f ? Gold : r2 < 0.62f ? Orange : r2 < 1.0f ? Flame : r2 < 1.35f ? Coral : Ember;
        }
        Func<Pixel, Paint> Bone(int main, int shade) => px => px.X % 4 == 0 ? shade : px.Face == Face.Top ? Lagoon : main;

        // Ailes repliées : elles servent de pattes avant, le poignet posé à terre.
        foreach (var (arm, fore, limb, side) in ((Limb, Limb, Limb, float)[])
                 [(Limb.LegFL, Limb.KneeFL, Limb.PawFL, -1), (Limb.LegFR, Limb.KneeFR, Limb.PawFR, 1)])
        {
            var shoulder = P(side * 0.17f, Shoulder.Y, Shoulder.X);
            var elbow = P(side * 0.37f, Elbow.Y, Elbow.X);
            var wrist = P(side * 0.34f, Wrist.Y, Wrist.X);
            m.Pivots[arm] = shoulder;
            m.Pivots[fore] = elbow;
            m.Pivots[limb] = wrist;
            m.Beam(arm, shoulder, elbow, 0.12f, 0.12f, Limbs(3));
            m.Beam(fore, elbow, wrist, 0.092f, 0.092f, Limbs(4));
            // La main, les longs doigts et la voile pivotent autour du poignet.
            m.Box(limb, P(side * 0.34f, 0.05f, -0.49f), P(0.12f, 0.1f, 0.14f), Solid(Night, Ink, 6));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, P(side * 0.34f + toe * 0.045f, 0.055f, -0.54f), P(side * 0.34f + toe * 0.062f, 0.012f, -0.66f), 0.032f, 0.032f, Solid(Claw, HornTip));
            m.Beam(limb, P(side * 0.37f, 0.12f, -0.47f), P(side * 0.45f, 0.16f, -0.55f), 0.035f, 0.035f, Solid(Claw, HornTip));

            // Les longs doigts remontent le long du dos ; la peau plissée pend entre eux.
            float x = side * 0.385f;
            Vector2 W = new(-0.45f, 0.12f);
            // Tout ce qui part du poignet est agrandi d'un même facteur.
            Vector2 Big(float z, float y) => W + (new Vector2(z, y) - W) * 1.32f;
            Vector2 T1 = Big(0.56f, 1.7f), T2 = Big(0.9f, 1.42f), T3 = Big(1.04f, 1.04f);
            foreach (var tip in (Vector2[])[T1, T2, T3])
            {
                var knuckle = Vector2.Lerp(W, tip, 0.5f) + new Vector2(-0.06f, 0.08f);
                m.Beam(limb, wrist, P(x, knuckle.Y, knuckle.X), 0.048f, 0.048f, Bone(Deep, Night));
                m.Beam(limb, P(x, knuckle.Y, knuckle.X), P(x, tip.Y, tip.X), 0.03f, 0.03f, Bone(Teal, Deep));
            }
            (Vector2, float)[] eyes = [(Big(0.42f, 1.08f), 0.095f), (Big(0.62f, 0.86f), 0.072f)];
            m.Sheet(limb, P(side * 0.378f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
                [W, Big(-0.1f, 0.98f), T1, Big(0.6f, 1.34f), T2, Big(0.75f, 1.08f), T3, Big(0.68f, 0.82f), Big(0.5f, 0.68f), Big(0.1f, 0.6f), Big(-0.22f, 0.5f)],
                (p, edge) =>
                {
                    var paint = Sail(p, edge, W, eyes, [T1, T2, T3, Big(0.4f, 0.55f)], 0.42f);
                    return paint.Glow ? paint : Shapes.Mix(Tone(paint.Color, 1.3f), Gold, 0.08f);
                });
        }

        // Ailes déployées pour le vol.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 At(Vector2 v, float y = 1.13f) => P(side * v.X, y, v.Y);
            Vector2 S = new(0.14f, -0.24f);
            Vector2 Big(float x, float z) => S + (new Vector2(x, z) - S) * 1.5f;
            Vector2 E = Big(0.64f, -0.12f), W = Big(1.12f, -0.62f),
                T1 = Big(2.75f, -0.8f), T2 = Big(2.6f, 0.12f), T3 = Big(2.12f, 0.86f), T4 = Big(1.25f, 1.12f);
            m.Pivots[limb] = At(S, 1.1f);
            m.Beam(limb, At(S, 1.1f), At(E), 0.11f, 0.1f, Limbs(5));
            m.Beam(limb, At(E), At(W), 0.085f, 0.08f, Limbs(6));
            foreach (var tip in (Vector2[])[T1, T2, T3, T4])
            {
                var knuckle = Vector2.Lerp(W, tip, 0.52f);
                m.Beam(limb, At(W), At(knuckle), 0.052f, 0.05f, Bone(Deep, Night));
                m.Beam(limb, At(knuckle), At(tip), 0.032f, 0.032f, Bone(Teal, Deep));
            }
            m.Beam(limb, At(W), At(Big(1.2f, -0.86f), 1.16f), 0.045f, 0.045f, Solid(Claw, HornTip));
            (Vector2, float)[] eyes =
                [(Big(1.98f, -0.32f), 0.19f), (Big(1.8f, 0.24f), 0.16f), (Big(1.36f, 0.55f), 0.135f), (Big(2.3f, -0.56f), 0.095f)];
            Vector3 flat = P(side, 0, 0);
            m.Sheet(limb, P(0, 1.12f, 0), flat, Vector3.UnitZ,
                [W, T1, Big(2.2f, -0.34f), T2, Big(1.92f, 0.22f), T3, Big(1.42f, 0.56f), T4, Big(0.86f, 0.62f), Big(0.5f, 0.42f), Big(0.14f, 0.5f), S, E],
                (p, edge) =>
                {
                    // Près du corps, la membrane reste bleu-vert ; au-delà, elle s'embrase.
                    var inner = (p.X + p.Y * 0.45f) / 1.45f;
                    if (inner < 0.86f)
                        return edge < 0.05f ? Deep : Grain((int)(p.X * 32) / 2, (int)(p.Y * 32) / 2, 7, 9) == 0 ? Spot
                            : inner < 0.5f ? Night : inner < 0.68f ? Deep : Teal;
                    return Sail(p, edge, W, eyes, [T1, T2, T3, T4], 0.68f);
                });
        }

        return new(Species.FeeDragon, "Fée-dragon",
            "Vouivre fine et vive : elle marche sur ses ailes repliées et les déploie pour voler. Aime les baies-lanternes.",
            1.4f, 14f, m.Pivots, []) { Shapes = m.Tris };
    }
}
