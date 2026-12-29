using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Canyons.</summary>
public static partial class Creatures
{
    private static CreatureModel[] AmberBeasts() => [LezardCristalModel(), ScorpionAmbreModel(), VautourVoileModel(), BelierRocModel(), VerSablesModel(), FennecEchoModel()];

    // ---------- Outils communs aux bêtes des canyons ----------

    /// <summary>Un cristal : un fût, puis deux pointes de plus en plus fines. Il luit.</summary>
    private static void GemAmber(Model m, Limb limb, Vector3 root, Vector3 tip, float width, int main, int light)
    {
        Func<Pixel, Paint> facet = px => new Paint(
            px.Face == Face.Top || (px.X + px.Y) % 7 == 0 ? light
            : px.Face == Face.Right ? Pelt.Tone(main, 0.78f) : px.Face == Face.Left ? main : Pelt.Mix(main, light, 0.35f), true);
        m.Beam(limb, root, Vector3.Lerp(root, tip, 0.66f), width, width, facet);
        m.Beam(limb, Vector3.Lerp(root, tip, 0.6f), Vector3.Lerp(root, tip, 0.86f), width * 0.62f, width * 0.62f, facet);
        m.Beam(limb, Vector3.Lerp(root, tip, 0.82f), tip, width * 0.28f, width * 0.28f, _ => new Paint(light, true));
    }

    /// <summary>Un petit œil de profil : iris, pupille, reflet et trait de paupière (le museau vers les grandes colonnes).</summary>
    private static Paint? EyeAmber(Pixel px, int x, int y, int iris, int lid)
    {
        if (px.Face is not (Face.Left or Face.Right)) return null;
        int u = px.X - x, v = px.Y - y;
        if (v == 2 && u is >= 0 and <= 2 || v == 1 && u == -1) return lid;
        if (v is not (0 or 1) || u is < 0 or > 2) return null;
        return u == 2 && v == 1 ? new Paint(0xFFFFFF, true) : u == 1 ? (Paint)0x14101E : new Paint(iris, true);
    }

    // ---------- Lézard-cristal ----------

    private static CreatureModel LezardCristalModel()
    {
        const int Teal = 0x1F7F8C, Lagoon = 0x3FB6A8, Deep = 0x175066, Night = 0x102E44, Belly = 0xE8E0B0, Seam = 0xB8A878,
            Rose = 0xFF5FA8, Blush = 0xFFC0E0, Violet = 0x9B6CFF, Lilac = 0xD8C4FF, Claw = 0xF4E4C8;
        var m = new Model();
        var pelt = new Pelt(Teal, Lagoon, Deep, Night, Belly, 0xF6F0CC, Seam, Rose, Blush, Lilac);

        m.Pivots[Limb.Body] = At(0, 0.32f, 0);
        m.Beam(Limb.Body, At(0, 0.34f, -0.4f), At(0, 0.33f, 0.04f), 0.44f, 0.27f, pelt.Hide(1));
        m.Beam(Limb.Body, At(0, 0.325f, -0.02f), At(0, 0.3f, 0.42f), 0.38f, 0.23f, pelt.Hide(2));
        // Des écailles en plaques sur les flancs.
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 4; i++)
                m.Flap(Limb.Body, At(side * 0.2f, 0.38f - i * 0.008f, -0.28f + i * 0.18f), At(side * 0.34f, 0.3f, -0.16f + i * 0.18f), Vector3.UnitZ, 0.13f,
                    (t, _, edge) => edge < 0.025f ? Lagoon : t > 0.6f ? Rose : Deep);

        // La grappe de cristaux du dos : un grand au milieu, les autres en éventail.
        (float X, float Z, float Tall, float Lean, float Wide, bool Violet)[] shards =
        [
            (0, -0.26f, 0.34f, 0.06f, 0.1f, false), (0.1f, -0.14f, 0.24f, 0.16f, 0.075f, true), (-0.1f, -0.1f, 0.28f, -0.17f, 0.08f, true),
            (0, -0.02f, 0.5f, 0.02f, 0.14f, false), (0.11f, 0.11f, 0.3f, 0.19f, 0.09f, false), (-0.1f, 0.14f, 0.25f, -0.15f, 0.075f, false),
            (0, 0.2f, 0.34f, -0.02f, 0.1f, true), (0.05f, 0.33f, 0.2f, 0.08f, 0.065f, false),
        ];
        foreach (var (x, z, tall, lean, wide, violet) in shards)
            GemAmber(m, Limb.Body, At(x, 0.4f, z), At(x + lean, 0.43f + tall, z + tall * 0.42f), wide, violet ? Violet : Rose, violet ? Lilac : Blush);

        // La tête en coin, sa collerette et ses deux cornes de cristal.
        m.Pivots[Limb.Head] = At(0, 0.36f, -0.4f);
        m.Beam(Limb.Head, At(0, 0.37f, -0.36f), At(0, 0.41f, -0.64f), 0.34f, 0.21f, px =>
            EyeAmber(px, 4, 3, 0xFFC840, Night)
            ?? (px.Face == Face.Top ? (px.Y == px.Rows / 2 && px.X % 3 != 2 ? Rose : Pelt.Scales(px.X, px.Y, Deep, Teal, Night))
                : px.Face == Face.Bottom ? Belly : px.Y < 2 ? Belly : Pelt.Scales(px.X, px.Y, Teal, Lagoon, Deep)));
        m.Beam(Limb.Head, At(0, 0.395f, -0.61f), At(0, 0.37f, -0.81f), 0.2f, 0.11f, px =>
            px.Face == Face.Top && px.X == px.Columns - 2 && (px.Y == 1 || px.Y == px.Rows - 2) ? Night
            : px.Face is Face.Left or Face.Right && px.Y == 0 ? Night : px.Face == Face.Bottom ? Belly : Pelt.Scales(px.X, px.Y, Teal, Lagoon, Deep));
        m.Beam(Limb.Head, At(0, 0.3f, -0.46f), At(0, 0.3f, -0.77f), 0.17f, 0.055f, px => px.Face == Face.Top ? 0x8A2C58 : px.Face == Face.Bottom ? Belly : Seam);
        foreach (var side in (float[])[-1, 1])
        {
            GemAmber(m, Limb.Head, At(side * 0.1f, 0.46f, -0.5f), At(side * 0.22f, 0.66f, -0.32f), 0.06f, Violet, Lilac);
            m.Sheet(Limb.Head, At(side * 0.14f, 0.36f, -0.42f), Vector3.Normalize(At(side * 0.8f, 0, 0.6f)), Vector3.UnitY,
                [new(0, -0.13f), new(0.13f, -0.24f), new(0.17f, -0.1f), new(0.35f, -0.12f), new(0.27f, 0.03f), new(0.43f, 0.16f), new(0.23f, 0.15f), new(0.26f, 0.33f), new(0, 0.13f)],
                (p, edge) => edge < 0.022f ? new Paint(Blush, true) : MathF.Abs(MathF.IEEERemainder(MathF.Atan2(p.Y, p.X + 0.02f), 0.5f)) * p.Length() < 0.016f ? (Paint)Violet : Rose);
        }

        // Pattes écartées : un bras qui part sur le côté, un avant-bras qui descend, trois doigts.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float z = front ? -0.25f : 0.27f, reach = front ? -0.09f : 0.09f;
            var shoulder = At(side * 0.18f, 0.31f, z);
            var elbow = At(side * 0.41f, 0.29f, z + reach);
            var hand = At(side * 0.45f, 0.06f, z + reach - 0.03f);
            m.Pivots[limb] = shoulder;
            m.Beam(limb, shoulder, At(side * 0.44f, 0.285f, z + reach * 1.05f), 0.13f, 0.12f, pelt.Limbs(1));
            m.Beam(limb, elbow, hand, 0.095f, 0.095f, pelt.Limbs(2));
            m.Box(limb, At(hand.X, 0.035f, hand.Z - 0.025f), At(0.13f, 0.07f, 0.12f), Pelt.Solid(Deep, Night, 3));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(hand.X + toe * 0.04f, 0.035f, hand.Z - 0.06f), At(hand.X + toe * 0.08f, 0.012f, hand.Z - 0.17f), 0.028f, 0.026f, _ => Claw);
            GemAmber(m, limb, elbow + At(-side * 0.02f, 0.03f, 0), elbow + At(side * 0.07f, 0.17f, 0.07f), 0.055f, Rose, Blush);
        }

        // La queue : quatre tronçons, terminée par une gerbe de cristal.
        Vector3[] tail = [At(0, 0.3f, 0.4f), At(0, 0.25f, 0.66f), At(0, 0.19f, 0.9f), At(0, 0.19f, 1.12f), At(0, 0.26f, 1.3f)];
        float[] thick = [0.23f, 0.17f, 0.12f, 0.08f];
        for (var i = 0; i < 4; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            m.Pivots[limb] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            m.Beam(limb, tail[i] - d * 0.03f, tail[i + 1] + d * 0.03f, thick[i], thick[i] * 0.9f, pelt.Hide(5 + i));
            var mid = Vector3.Lerp(tail[i], tail[i + 1], 0.45f);
            GemAmber(m, limb, mid + At(0, thick[i] * 0.3f, 0), mid + At(0, thick[i] * 0.3f + 0.16f - i * 0.025f, 0.11f), 0.065f - i * 0.009f, i % 2 == 0 ? Rose : Violet, i % 2 == 0 ? Blush : Lilac);
        }
        foreach (var (x, y) in ((float, float)[])[(0, 0.52f), (-0.14f, 0.35f), (0.14f, 0.35f)])
            GemAmber(m, Limb.Tail4, tail[4] - At(0, 0, 0.03f), At(x, y, 1.46f), 0.07f, Rose, Blush);

        return new(Species.LezardCristal, "Lézard-cristal",
            "Se chauffe sur les rebords des Canyons d'Ambre. La nuit, ses cristaux éclairent les gorges et trahissent les filons.", 0.9f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.17f,
            Moves = (limb, anim, f) =>
            {
                var moving = anim is Anim.Marche or Anim.Fuite or Anim.Vol;
                var rate = anim == Anim.Marche ? 6f : 13f;
                if (limb is >= Limb.LegFL and <= Limb.LegBR)
                {
                    var side = limb is Limb.LegFL or Limb.LegBL ? -1f : 1f;
                    var phase = limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI;
                    if (anim == Anim.Sommeil) return new(0, side * (limb <= Limb.LegFR ? 0.5f : -0.5f), side * 0.55f);
                    if (!moving) return default(LimbPose);
                    return new(0, side * MathF.Sin(f * rate + phase) * 0.4f, side * MathF.Max(0, MathF.Cos(f * rate + phase)) * 0.3f);
                }
                if (limb == Limb.Head && anim == Anim.Sommeil) return new(-0.08f + MathF.Sin(f * 1.2f) * 0.02f, 0.3f);
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail4 ? limb - Limb.Tail2 + 1 : -1;
                if (k < 0) return null;
                if (anim == Anim.Sommeil) return new(0, 0.42f);
                return new(0, MathF.Sin(f * (moving ? rate : 1.6f) - k * 0.9f) * (moving ? 0.22f : 0.1f));
            },
        };
    }

    // ---------- Scorpion d'ambre ----------

    private static CreatureModel ScorpionAmbreModel()
    {
        const int Shell = 0x4A1E3C, Dark = 0x2C1028, Plum = 0x6E2E54, Amber = 0xFF9C1C, Honey = 0xFFD050, Ember = 0xD8561A, Pale = 0xFFF2B0, Teal = 0x38E8D0;
        var m = new Model();
        // La carapace : des plaques sombres bordées d'or, avec des fenêtres d'ambre.
        Func<Pixel, Paint> Armor(int salt, bool window = true) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 3 == 0 ? Ember : Plum;
            if (px.Face == Face.Top)
            {
                var off = Math.Abs(px.Y - (px.Rows - 1) / 2f);
                if (window && off < px.Rows * 0.22f && px.X > 1 && px.X < px.Columns - 2) return new(off < 1.2f ? Honey : Amber, true);
                return px.X >= px.Columns - 2 ? Ember : Pelt.Grain(px.X, px.Y, salt, 5) == 0 ? Plum : Shell;
            }
            if (px.Face is Face.Left or Face.Right)
            {
                if (px.Y == 0) return Ember;
                if (px.Y == px.Rows / 2 && px.X % 4 == 1) return new(Honey, true);
                return px.Y >= px.Rows - 2 ? Plum : Pelt.Grain(px.X, px.Y, salt + 1, 5) == 0 ? Dark : Shell;
            }
            return Pelt.Grain(px.X, px.Y, salt + 2, 4) == 0 ? Plum : Dark;
        };
        Func<Pixel, Paint> Joint(int salt) => px => px.Along > 0.82f ? Ember : px.Face == Face.Top ? Plum : Pelt.Grain(px.X, px.Y, salt, 4) == 0 ? Dark : Shell;
        Func<Pixel, Paint> Glass = px => new Paint(px.Y == px.Rows - 2 && px.X is >= 1 and <= 3 ? Pale
            : (px.X + px.Y * 2) % 9 == 0 ? Honey : px.Y < px.Rows / 3 ? Ember : Amber, true);

        m.Pivots[Limb.Body] = At(0, 0.4f, 0);
        m.Beam(Limb.Body, At(0, 0.42f, -0.48f), At(0, 0.44f, -0.06f), 0.56f, 0.22f, Armor(1, false));
        m.Beam(Limb.Body, At(0, 0.43f, -0.5f), At(0, 0.51f, -0.16f), 0.38f, 0.14f, Armor(2, false));
        // Quatre anneaux d'abdomen qui se chevauchent.
        for (var i = 0; i < 4; i++)
        {
            float z = -0.08f + i * 0.17f, w = 0.62f - i * 0.075f;
            m.Beam(Limb.Body, At(0, 0.44f + i * 0.012f, z), At(0, 0.49f + i * 0.012f, z + 0.2f), w, 0.23f - i * 0.012f, Armor(3 + i));
            foreach (var side in (float[])[-1, 1])
                m.Flap(Limb.Body, At(side * w * 0.46f, 0.52f + i * 0.012f, z + 0.08f), At(side * (w * 0.5f + 0.13f), 0.6f, z + 0.2f), Vector3.UnitZ, 0.09f,
                    (t, _, _) => t > 0.55f ? Honey : Ember);
        }
        // La face : les yeux (petits, en amande), des mandibules et une couronne d'ambre.
        m.Box(Limb.Body, At(0, 0.42f, -0.5f), At(0.36f, 0.17f, 0.07f), px =>
        {
            if (px.Face != Face.Near) return Dark;
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (px.Y == 4 && x is >= 1 and <= 3) return Ember;
            if (px.Y is 2 or 3 && x is >= 1 and <= 3) return x == 2 && px.Y == 3 ? new Paint(0xFFFFFF, true) : new Paint(x == 3 ? 0x14101E : Teal, x != 3);
            return Shell;
        });
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(side * 0.07f, 0.37f, -0.5f), At(side * 0.09f, 0.29f, -0.63f), 0.075f, 0.065f, Joint(9));
            m.Beam(Limb.Body, At(side * 0.09f, 0.3f, -0.62f), At(side * 0.025f, 0.24f, -0.68f), 0.035f, 0.035f, _ => Pale);
            GemAmber(m, Limb.Body, At(side * 0.14f, 0.55f, -0.34f), At(side * 0.24f, 0.74f, -0.24f), 0.065f, Amber, Pale);
        }
        GemAmber(m, Limb.Body, At(0, 0.56f, -0.28f), At(0, 0.8f, -0.14f), 0.085f, Amber, Pale);

        // Huit pattes en arceaux, réunies deux par deux en diagonale.
        foreach (var side in (float[])[-1, 1])
        for (var i = 0; i < 4; i++)
        {
            var limb = (i % 2 == 0 ? Limb.LegFL : Limb.LegBL) + (side < 0 ? 0 : 1);
            var z = -0.34f + i * 0.18f;
            var spread = (i - 1.4f) * 0.13f;
            m.Pivots[limb] = At(side * 0.22f, 0.4f, i % 2 == 0 ? -0.16f : 0.02f);
            var root = At(side * 0.22f, 0.4f, z);
            var knee = At(side * 0.55f, 0.57f - i % 2 * 0.012f, z + spread * 0.6f);
            var shin = At(side * 0.74f, 0.23f, z + spread);
            var foot = At(side * 0.8f, 0.012f, z + spread * 1.25f);
            m.Beam(limb, root, knee, 0.09f, 0.085f, Joint(11 + i));
            m.Beam(limb, knee, shin, 0.068f, 0.068f, Joint(15 + i));
            m.Beam(limb, shin, foot, 0.042f, 0.042f, px => px.Along > 0.55f ? Honey : Dark);
            m.Box(limb, knee, At(0.11f, 0.11f, 0.1f), px => px.Face == Face.Top ? new Paint(Amber, true) : Plum);
        }

        // Les deux pinces : énormes, à fenêtres d'ambre.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var shoulder = At(side * 0.22f, 0.4f, -0.4f);
            var elbow = At(side * 0.55f, 0.46f, -0.52f);
            var wrist = At(side * 0.53f, 0.42f, -0.76f);
            m.Pivots[limb] = shoulder;
            m.Beam(limb, shoulder, elbow, 0.11f, 0.11f, Joint(20));
            m.Beam(limb, elbow, wrist, 0.13f, 0.13f, Joint(21));
            m.Beam(limb, wrist + At(0, 0, 0.04f), At(side * 0.52f, 0.43f, -1.02f), 0.34f, 0.22f, Armor(22));
            // Le doigt extérieur, long et courbe, et le doigt intérieur.
            m.Beam(limb, At(side * 0.61f, 0.43f, -0.98f), At(side * 0.65f, 0.44f, -1.2f), 0.11f, 0.12f, Joint(23));
            m.Beam(limb, At(side * 0.65f, 0.44f, -1.18f), At(side * 0.52f, 0.43f, -1.36f), 0.065f, 0.075f, px => px.Along > 0.5f ? new Paint(Honey, true) : Ember);
            m.Beam(limb, At(side * 0.44f, 0.415f, -0.98f), At(side * 0.39f, 0.41f, -1.14f), 0.085f, 0.09f, Joint(24));
            m.Beam(limb, At(side * 0.39f, 0.41f, -1.12f), At(side * 0.47f, 0.42f, -1.27f), 0.048f, 0.055f, px => px.Along > 0.5f ? new Paint(Honey, true) : Ember);
        }

        // La queue : cinq anneaux qui se recourbent au-dessus du dos, jusqu'à la lanterne d'ambre.
        Vector3[] tail = [At(0, 0.5f, 0.6f), At(0, 0.68f, 0.86f), At(0, 0.98f, 0.97f), At(0, 1.3f, 0.88f), At(0, 1.5f, 0.64f), At(0, 1.52f, 0.36f)];
        for (var i = 0; i < 5; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            m.Pivots[limb] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var thick = 0.21f - i * 0.018f;
            m.Beam(limb, tail[i] - d * 0.02f, tail[i] + (tail[i + 1] - tail[i]) * 0.82f, thick, thick, Armor(30 + i));
            m.Beam(limb, tail[i] + (tail[i + 1] - tail[i]) * 0.72f, tail[i + 1] + d * 0.03f, thick * 0.66f, thick * 0.66f, _ => new Paint(Amber, true));
            var mid = Vector3.Lerp(tail[i], tail[i + 1], 0.4f);
            var out_ = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (out_.Y + out_.Z < 0) out_ = -out_;
            m.Flap(limb, mid + out_ * thick * 0.4f, mid + out_ * (thick * 0.5f + 0.15f) + d * 0.08f, d, 0.11f, (t, _, _) => t > 0.55f ? Honey : Ember);
        }
        // La lanterne : une goutte d'ambre où dort une luciole, puis le dard.
        m.Beam(Limb.Tail5, At(0, 1.53f, 0.43f), At(0, 1.46f, 0.1f), 0.25f, 0.25f, Glass);
        m.Beam(Limb.Tail5, At(0, 1.515f, 0.36f), At(0, 1.475f, 0.17f), 0.29f, 0.17f, Glass);
        m.Box(Limb.Tail5, At(0, 1.61f, 0.27f), At(0.09f, 0.06f, 0.1f), _ => Shell);
        m.Beam(Limb.Tail5, At(0, 1.46f, 0.13f), At(0, 1.33f, -0.03f), 0.11f, 0.11f, Joint(36));
        m.Beam(Limb.Tail5, At(0, 1.35f, -0.01f), At(0, 1.14f, -0.07f), 0.055f, 0.055f, px => px.Along > 0.6f ? new Paint(Pale, true) : Ember);

        return new(Species.ScorpionAmbre, "Scorpion d'ambre",
            "Rôde au pied des arches des Canyons d'Ambre. Susceptible : sa lanterne s'embrase avant qu'il pique. Il garde les veines d'ambre de braise.", 0.7f, 3.8f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.2f,
            Moves = (limb, anim, f) =>
            {
                var moving = anim is Anim.Marche or Anim.Fuite or Anim.Vol;
                var rate = anim == Anim.Marche ? 8f : 15f;
                var side = limb is Limb.LegFL or Limb.LegBL or Limb.ArmL ? -1f : 1f;
                if (limb is >= Limb.LegFL and <= Limb.LegBR)
                {
                    var phase = limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI;
                    if (anim == Anim.Sommeil) return new(0, 0, side * 0.33f);
                    if (!moving) return default(LimbPose);
                    return new(0, side * MathF.Sin(f * rate + phase) * 0.13f, side * MathF.Max(0, MathF.Cos(f * rate + phase)) * 0.17f);
                }
                if (limb is Limb.ArmL or Limb.ArmR)
                    return anim switch
                    {
                        Anim.Sommeil => new(0, side * 0.25f),
                        Anim.Curieux => new(0.25f + MathF.Sin(f * 4 + side) * 0.18f, side * MathF.Sin(f * 2) * 0.15f),
                        _ => new(MathF.Sin(f * (moving ? rate : 1.5f) + side) * (moving ? 0.08f : 0.04f), side * MathF.Sin(f * 1.1f) * 0.07f),
                    };
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail5 ? limb - Limb.Tail2 + 1 : -1;
                if (k < 0) return null;
                // Couché, la queue se déroule vers l'arrière ; dressé, elle frappe.
                if (anim == Anim.Sommeil) return new(k == 0 ? -0.55f : k == 1 ? -0.15f : 0.06f, k == 0 ? 0.5f : 0.22f);
                if (anim == Anim.Curieux) return new(MathF.Max(0, MathF.Sin(f * 3)) * -0.09f, MathF.Sin(f * 2 - k * 0.5f) * 0.05f);
                return new(MathF.Sin(f * (moving ? rate * 0.5f : 1.6f) - k * 0.7f) * 0.04f, MathF.Sin(f * 1.1f - k * 0.5f) * 0.07f);
            },
        };
    }

    // ---------- Vautour-voile ----------

    private static CreatureModel VautourVoileModel()
    {
        const int Plume = 0x34245E, Night = 0x201440, Violet = 0x5A3E96, Cream = 0xF6EAD0, Sand = 0xD8C4A0, Rose = 0xF0508C, Wine = 0x9A2464,
            Coral = 0xFF8A6A, Teal = 0x38E8D0, Gold = 0xFFC440, Bronze = 0xB0762C, Skin = 0x2AA6A0, SkinDark = 0x1A6E78;
        var m = new Model();
        Func<Pixel, Paint> Feathers(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Pelt.Grain(px.X, px.Y, salt, 4) == 0 ? Sand : Violet;
            var row = px.Y / 3;
            var at = (px.X + row % 2 * 2) % 4;
            if (px.Y % 3 == 0) return at is 1 or 2 ? Violet : Night;
            return at == 0 ? Night : Plume;
        };
        // La toile d'une voile : de larges bandes, des coutures, un ourlet qui luit.
        Paint Canvas_(Vector2 p, float edge, float band)
        {
            if (edge < 0.04f) return new(Teal, true);
            if (edge < 0.075f) return Night;
            var k = (int)MathF.Floor(band / 0.17f);
            var color = (k % 4) switch { 0 => Rose, 1 => Coral, 2 => Rose, _ => Cream };
            if (band - k * 0.17f < 0.03f) color = Wine;
            return Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 41, 11) == 0 ? Pelt.Tone(color, 0.88f) : color;
        }

        m.Pivots[Limb.Body] = At(0, 0.8f, 0);
        m.Beam(Limb.Body, At(0, 0.92f, -0.28f), At(0, 0.76f, 0.16f), 0.4f, 0.4f, Feathers(42));
        m.Beam(Limb.Body, At(0, 0.79f, 0.08f), At(0, 0.68f, 0.38f), 0.27f, 0.26f, Feathers(43));
        // La collerette blanche.
        for (var i = 0; i < 12; i++)
        {
            var a = i * MathF.Tau / 12 + 0.26f;
            var around = new Vector3(MathF.Cos(a), MathF.Sin(a), 0);
            var root = At(0, 0.97f, -0.3f) + around * 0.11f;
            m.Tuft(Limb.Body, root, root + around * 0.19f + At(0, 0, 0.14f), Vector3.Cross(around, Vector3.UnitZ), 0.14f, Sand, Cream);
        }
        // La queue en trois voiles.
        m.Pivots[Limb.Tail] = At(0, 0.69f, 0.34f);
        foreach (var x in (float[])[-1, 0, 1])
            m.Flap(Limb.Tail, At(x * 0.06f, 0.69f - Math.Abs(x) * 0.02f, 0.3f), At(x * 0.34f, 0.5f, 0.92f - Math.Abs(x) * 0.08f), Vector3.UnitX, 0.24f,
                (t, s, edge) => edge < 0.022f ? new Paint(Teal, true) : MathF.Abs(s) < 0.016f ? Night : t < 0.45f ? Plume : t < 0.62f ? Cream : Rose);

        // Cou nu et turquoise, tête à bec crochu, crête en éventail.
        m.Pivots[Limb.Head] = At(0, 0.98f, -0.3f);
        Func<Pixel, Paint> neck = px => px.X % 4 == 3 ? SkinDark : Skin;
        m.Beam(Limb.Head, At(0, 0.93f, -0.24f), At(0, 1.12f, -0.52f), 0.14f, 0.15f, neck);
        m.Beam(Limb.Head, At(0, 1.09f, -0.5f), At(0, 1.37f, -0.5f), 0.115f, 0.12f, neck);
        m.Beam(Limb.Head, At(0, 1.41f, -0.42f), At(0, 1.39f, -0.68f), 0.21f, 0.2f, px =>
            EyeAmber(px, 4, 2, Gold, Night)
            ?? (px.Face == Face.Top ? (px.Y == px.Rows / 2 ? Rose : Skin)
                : px.Face is Face.Left or Face.Right && px.X >= 3 && px.Y is >= 1 and <= 5 ? Cream : px.Y == 0 ? SkinDark : Skin));
        m.Beam(Limb.Head, At(0, 1.385f, -0.66f), At(0, 1.355f, -0.86f), 0.12f, 0.12f, px =>
            px.Face is Face.Left or Face.Right && px.Y == 0 ? Bronze : px.Face == Face.Top && px.X == 1 ? Night : Gold);
        m.Beam(Limb.Head, At(0, 1.37f, -0.84f), At(0, 1.24f, -0.9f), 0.08f, 0.075f, px => px.Along > 0.55f ? Night : Bronze);
        m.Beam(Limb.Head, At(0, 1.3f, -0.64f), At(0, 1.29f, -0.8f), 0.08f, 0.04f, _ => Bronze);
        for (var i = 0; i < 4; i++)
        {
            var i2 = i;
            m.Flap(Limb.Head, At(0, 1.48f - i * 0.02f, -0.56f + i * 0.05f), At(0, 1.76f - i * 0.1f, -0.44f + i * 0.11f), At(0, -0.4f, 1), 0.085f,
                (t, _, edge) => t > 0.72f ? new Paint(i2 % 2 == 0 ? Teal : Gold, true) : edge < 0.02f ? Wine : Rose);
        }

        // Les pattes : cuisses emplumées, tarses dorés, serres.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            var x = side * 0.15f;
            m.Pivots[limb] = At(x, 0.66f, 0.06f);
            m.Beam(limb, At(x, 0.72f, 0.04f), At(x, 0.42f, 0.14f), 0.14f, 0.16f, Feathers(44));
            m.Tuft(limb, At(x + side * 0.072f, 0.54f, 0.08f), At(x + side * 0.09f, 0.31f, 0.18f), Vector3.UnitZ, 0.13f, Plume, Violet);
            m.Beam(limb, At(x, 0.45f, 0.14f), At(x, 0.06f, 0.01f), 0.06f, 0.06f, px => px.X % 3 == 0 ? Bronze : Gold);
            m.Box(limb, At(x, 0.04f, 0), At(0.09f, 0.07f, 0.09f), _ => Gold);
            foreach (var (dx, dz) in ((float, float)[])[(-0.09f, -0.14f), (0, -0.17f), (0.09f, -0.14f), (0, 0.13f)])
            {
                m.Beam(limb, At(x, 0.04f, 0), At(x + dx * 0.8f, 0.028f, dz * 0.8f), 0.036f, 0.034f, _ => Gold);
                m.Beam(limb, At(x + dx * 0.72f, 0.028f, dz * 0.72f), At(x + dx * 1.15f, 0.006f, dz * 1.15f), 0.022f, 0.022f, _ => Night);
            }
        }

        // Ailes pliées : une voile ferlée le long du flanc, son mât pointé vers l'arrière.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var shoulder = At(side * 0.21f, 1.0f, -0.2f);
            var elbow = At(side * 0.34f, 1.22f, 0.0f);
            var tip = At(side * 0.3f, 1.34f, 0.72f);
            m.Pivots[limb] = shoulder;
            m.Beam(limb, shoulder, elbow, 0.09f, 0.09f, Feathers(45));
            m.Beam(limb, elbow, tip, 0.055f, 0.055f, px => px.X % 5 == 0 ? Gold : Bronze);
            m.Box(limb, elbow, At(0.11f, 0.11f, 0.11f), _ => new Paint(Teal, true));
            m.Sheet(limb, At(side * 0.265f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.26f, 0.94f), new(0.0f, 1.22f), new(0.72f, 1.34f), new(0.56f, 1.08f), new(0.86f, 0.9f), new(0.55f, 0.84f), new(0.72f, 0.56f), new(0.36f, 0.66f), new(0.26f, 0.5f), new(0.05f, 0.7f), new(-0.2f, 0.74f)],
                (p, edge) => Canvas_(p, edge, Vector2.Distance(p, new(0.0f, 1.3f))));
            m.Flap(limb, At(side * 0.29f, 1.06f, -0.2f), At(side * 0.3f, 0.86f, 0.3f), At(0, 1, 0.4f), 0.24f,
                (t, s, edge) => edge < 0.022f ? Violet : MathF.Abs(s) < 0.016f ? Cream : Plume);
        }

        // Ailes déployées : un mât en bord d'attaque, des vergues, et la voile tendue entre elles.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 On(Vector2 v, float y) => At(side * v.X, y, v.Y);
            Vector2 S = new(0.16f, -0.14f), E = new(0.82f, -0.42f), T = new(2.15f, -0.2f),
                A = new(1.82f, 0.62f), B = new(1.2f, 0.82f), C = new(0.56f, 0.7f);
            m.Pivots[limb] = On(S, 0.95f);
            m.Beam(limb, On(S, 0.95f), On(E, 1.02f), 0.11f, 0.1f, Feathers(46));
            m.Beam(limb, On(E, 1.02f), On(T, 1.0f), 0.065f, 0.065f, px => px.X % 6 == 0 ? Gold : Bronze);
            m.Box(limb, On(E, 1.02f), At(0.13f, 0.13f, 0.13f), _ => new Paint(Teal, true));
            m.Box(limb, On(T, 1.0f), At(0.09f, 0.09f, 0.09f), _ => new Paint(Gold, true));
            foreach (var end in (Vector2[])[A, B, C])
                m.Beam(limb, On(E, 1.0f), On(end, 0.985f), 0.034f, 0.034f, px => px.X % 6 == 0 ? Gold : Bronze);
            m.Sheet(limb, At(0, 0.98f, 0), At(side, 0, 0), Vector3.UnitZ,
                [S, E, T, new(1.82f, 0.22f), A, new(1.48f, 0.5f), B, new(0.86f, 0.55f), C, new(0.4f, 0.38f), new(0.12f, 0.42f)],
                (p, edge) => Canvas_(p, edge, Vector2.Distance(p, E)));
            // Des rémiges au bout de la voile.
            for (var i = 0; i < 4; i++)
                m.Flap(limb, On(new(1.86f + i * 0.09f, -0.24f + i * 0.02f), 1.005f + i * 0.003f), On(new(2.34f + i * 0.04f, 0.16f - i * 0.13f), 1.005f + i * 0.003f), At(side * 0.6f, 0, -1), 0.1f,
                    (t, _, edge) => t > 0.75f ? new Paint(Teal, true) : edge < 0.02f ? Violet : Plume);
        }

        return new(Species.VautourVoile, "Vautour-voile",
            "Plane entre les gorges des Canyons d'Ambre, porté par l'air chaud. Là où il tournoie, un souvenir attend souvent d'être retrouvé.", 0.8f, 7f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.36f,
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => anim is Anim.Vol or Anim.Fuite,
                Limb.ArmL or Limb.ArmR => anim is not (Anim.Vol or Anim.Fuite),
                _ => true,
            },
            Bob = (anim, f) => anim is Anim.Vol or Anim.Fuite ? MathF.Sin(f * 2.6f) * 0.08f : null,
            Moves = (limb, anim, f) =>
            {
                var flying = anim is Anim.Vol or Anim.Fuite;
                var side = limb is Limb.LegBL or Limb.ArmL or Limb.WingL ? -1f : 1f;
                switch (limb)
                {
                    case Limb.WingL or Limb.WingR:
                        return new(0, 0, side * (0.14f + MathF.Sin(f * (anim == Anim.Fuite ? 6 : 2.6f)) * (anim == Anim.Fuite ? 0.45f : 0.28f)));
                    case Limb.ArmL or Limb.ArmR:
                        return anim == Anim.Curieux ? new(0, 0, side * MathF.Max(0, MathF.Sin(f * 2.5f)) * 0.22f) : default(LimbPose);
                    case Limb.LegBL or Limb.LegBR:
                        return flying ? new(-1.0f, 0) : anim == Anim.Sommeil ? new(1.25f, 0) : anim == Anim.Marche ? new(MathF.Sin(f * 6) * 0.45f * side, 0) : default(LimbPose);
                    case Limb.Head:
                        return flying ? new(-0.75f, 0) : anim == Anim.Sommeil ? new(-0.9f, 0.35f) : null;
                    case Limb.Tail:
                        return new(flying ? 0.3f + MathF.Sin(f * 2.6f - 1) * 0.1f : anim == Anim.Sommeil ? 0.3f : MathF.Sin(f * 1.7f) * 0.05f, 0);
                    default:
                        return null;
                }
            },
        };
    }

    // ---------- Bélier-roc ----------

    private static Rig RamRigAmber => new(new(-0.3f, 0.76f), new(-0.23f, 0.45f), new(-0.32f, 0.16f), new(0.34f, 0.74f), new(0.23f, 0.47f), new(0.43f, 0.27f), 0.8f);

    private static CreatureModel BelierRocModel()
    {
        const int Stone = 0x6C6488, StoneLight = 0x948CB0, StoneDark = 0x463E62, Crack = 0x2C2644, Wool = 0xF0D8B0, WoolShade = 0xC8A47C,
            Rust = 0xC0582C, Ember = 0xFF7A20, Gold = 0xFFC848, Horn = 0xE8C078, HornDark = 0x9C6A3C, Hoof = 0x2A2036, Moss = 0x3FB6A8;
        var m = new Model();
        var fur = Craft.Fur(Wool, 0xFFF0D0, WoolShade, 0xFFF0D0, 51);
        // La roche : des blocs fendus, des veines de braise qui courent.
        Func<Pixel, Paint> Rock(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return StoneDark;
            var vein = (px.X * 2 + Pelt.Grain(px.X / 3, 0, salt, 5) * 3 + salt) % 17;
            if (px.Face is Face.Left or Face.Right or Face.Top && Math.Abs(px.Y - (vein % Math.Max(1, px.Rows))) == 0 && (px.X + salt) % 11 < 5) return new(Ember, true);
            var g = Pelt.Grain(px.X / 3 + (int)px.Face * 13, px.Y / 3, salt + 1, 7);
            if (px.Face == Face.Top) return g == 0 ? Stone : StoneLight;
            if (px.Y >= px.Rows - 2) return StoneLight;
            return g == 0 ? StoneDark : g == 1 ? StoneLight : g == 2 && px.X % 3 == 0 ? Crack : Stone;
        };
        var legs = new Pelt(Stone, StoneLight, StoneDark, Crack, WoolShade, Wool, StoneDark, Rust, Ember, Gold);

        m.Pivots[Limb.Body] = At(0, 0.8f, 0);
        m.Beam(Limb.Body, At(0, 0.82f, -0.4f), At(0, 0.8f, 0.05f), 0.52f, 0.46f, fur);
        m.Beam(Limb.Body, At(0, 0.79f, -0.02f), At(0, 0.8f, 0.5f), 0.44f, 0.4f, fur);
        // La cuirasse : des dalles penchées qui montent en bosse sur les épaules.
        m.Beam(Limb.Body, At(0, 1.06f, -0.38f), At(0, 1.13f, -0.08f), 0.6f, 0.2f, Rock(1));
        m.Beam(Limb.Body, At(0, 1.12f, -0.14f), At(0, 1.02f, 0.18f), 0.5f, 0.19f, Rock(2));
        m.Beam(Limb.Body, At(0, 1.02f, 0.13f), At(0, 0.98f, 0.5f), 0.47f, 0.17f, Rock(3));
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(side * 0.28f, 1.02f, -0.36f), At(side * 0.34f, 0.86f, -0.04f), 0.14f, 0.24f, Rock(4));
            m.Beam(Limb.Body, At(side * 0.24f, 0.96f, 0.18f), At(side * 0.26f, 0.9f, 0.5f), 0.11f, 0.2f, Rock(5));
            for (var i = 0; i < 5; i++)
                m.Tuft(Limb.Body, At(side * (i < 3 ? 0.265f : 0.225f), 0.72f, -0.32f + i * 0.18f), At(side * (i < 3 ? 0.31f : 0.26f), 0.46f - i % 2 * 0.05f, -0.24f + i * 0.19f), Vector3.UnitZ, 0.17f, WoolShade, Wool);
            GemAmber(m, Limb.Body, At(side * 0.14f, 1.14f, -0.22f), At(side * 0.27f, 1.34f, -0.1f), 0.085f, Ember, Gold);
            GemAmber(m, Limb.Body, At(side * 0.1f, 1.05f, 0.24f), At(side * 0.17f, 1.2f, 0.37f), 0.06f, Ember, Gold);
        }
        GemAmber(m, Limb.Body, At(0, 1.18f, -0.1f), At(0, 1.48f, 0.06f), 0.11f, Ember, Gold);
        // Un peu de mousse-lueur dans les creux de la pierre.
        foreach (var (x, y, z) in ((float, float, float)[])[(-0.16f, 1.19f, -0.3f), (0.18f, 1.14f, 0.04f), (-0.12f, 1.1f, 0.36f)])
            for (var i = -1; i <= 1; i++)
                m.Tuft(Limb.Body, At(x + i * 0.04f, y - 0.03f, z), At(x + i * 0.09f, y + 0.09f - Math.Abs(i) * 0.03f, z + 0.05f), Vector3.UnitX, 0.07f, Moss, 0x9CF0D8, true);

        // La tête, basse et lourde, coiffée d'un casque de pierre.
        m.Pivots[Limb.Head] = At(0, 0.94f, -0.4f);
        m.Beam(Limb.Head, At(0, 0.88f, -0.34f), At(0, 1.06f, -0.6f), 0.28f, 0.28f, fur);
        m.Beam(Limb.Head, At(0, 1.13f, -0.52f), At(0, 1.06f, -0.82f), 0.28f, 0.27f, px =>
            EyeAmber(px, 5, 3, Gold, Crack) ?? (px.Face == Face.Top ? Rock(6)(px) : fur(px)));
        m.Beam(Limb.Head, At(0, 1.04f, -0.8f), At(0, 0.97f, -0.98f), 0.19f, 0.17f, px =>
            px.Face == Face.Far ? px.Y >= px.Rows - 3 && px.X is 1 or 4 ? Crack : WoolShade
            : px.Face is Face.Left or Face.Right && px.Y == 1 ? Hoof : Craft.Fur(WoolShade, Wool, HornDark, Wool, 52)(px));
        m.Beam(Limb.Head, At(0, 1.27f, -0.54f), At(0, 1.17f, -0.86f), 0.24f, 0.09f, Rock(7));
        GemAmber(m, Limb.Head, At(0, 1.27f, -0.68f), At(0, 1.46f, -0.76f), 0.07f, Ember, Gold);
        m.Tuft(Limb.Head, At(0, 0.93f, -0.84f), At(0, 0.68f, -0.72f), Vector3.UnitZ, 0.14f, WoolShade, Wool);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.13f, 1.08f, -0.56f), At(side * 0.36f, 0.92f, -0.6f), Vector3.UnitZ, 0.12f,
                (_, _, edge) => edge < 0.025f ? WoolShade : Rust);
            // Les grandes cornes s'enroulent en colimaçon, annelées, la pointe en braise.
            var previous = Vector3.Zero;
            for (var i = 0; i <= 11; i++)
            {
                var a = (105 - i * 32) * MathF.PI / 180;
                var r = 0.3f - i * 0.014f;
                var next = At(side * (0.15f + i * 0.028f), 1.08f + MathF.Sin(a) * r, -0.5f + MathF.Cos(a) * r);
                if (i > 0)
                {
                    var thick = 0.19f - i * 0.0135f;
                    var tip = i >= 10;
                    var d = Vector3.Normalize(next - previous);
                    m.Beam(Limb.Head, previous - d * 0.02f, next + d * 0.02f, thick, thick,
                        px => tip ? new Paint(px.Face == Face.Top ? Gold : Ember, true) : px.X % 3 == 0 ? HornDark : px.Face == Face.Top ? 0xF8DCA0 : Horn);
                }
                previous = next;
            }
        }

        m.Pivots[Limb.Tail] = At(0, 0.9f, 0.48f);
        m.Beam(Limb.Tail, At(0, 0.9f, 0.47f), At(0, 0.98f, 0.62f), 0.13f, 0.12f, fur);
        foreach (var x in (float[])[-0.09f, 0, 0.09f])
            m.Tuft(Limb.Tail, At(0, 0.96f, 0.58f), At(x * 1.7f, 0.9f + (x == 0 ? 0.17f : 0.02f), 0.8f), Vector3.UnitX, 0.13f, WoolShade, Wool);

        m.Legs(RamRigAmber, 0.2f, 0.21f, 1.12f, legs, Hoof, Hoof, true);
        // Des jambières de pierre sur les cuisses.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var top = front ? RamRigAmber.Shoulder : RamRigAmber.Hip;
            var knee = front ? RamRigAmber.Elbow : RamRigAmber.Knee;
            var from = Vector2.Lerp(top, knee, 0.05f);
            var to = Vector2.Lerp(top, knee, 0.62f);
            m.Beam(limb, At(side * 0.28f, from.Y, from.X), At(side * 0.285f, to.Y, to.X), 0.12f, 0.2f, Rock(8));
        }

        return new(Species.BelierRoc, "Bélier-roc",
            "Grimpe les corniches des Canyons d'Ambre. Paisible tant qu'on ne le bouscule pas ; ses cornes fendent la roche et mettent l'ambre à nu.", 0.8f, 5f, m.Pivots)
        {
            Triangles = m.Tris,
            Legs = RamRigAmber,
            SleepLift = -0.48f,
            Moves = (limb, anim, f) =>
            {
                if (limb == Limb.Head && anim == Anim.Sommeil) return new(-0.3f + MathF.Sin(f * 1.2f) * 0.02f, 0.25f);
                if (anim is not (Anim.Fuite or Anim.Vol)) return null;
                // Un galop court et lourd : les genoux plient quand la patte revient.
                if (limb is >= Limb.LegFL and <= Limb.LegBR) return new(MathF.Sin(f * 10 + (limb <= Limb.LegFR ? 0 : 2.2f)) * 0.5f, 0);
                if (limb is >= Limb.KneeFL and <= Limb.KneeBR)
                {
                    var front = limb <= Limb.KneeFR;
                    return new((front ? -0.8f : 0.6f) * MathF.Max(0, MathF.Cos(f * 10 + (front ? 0 : 2.2f))), 0);
                }
                return limb == Limb.Head ? new(-0.2f, 0) : null;
            },
        };
    }

    // ---------- Ver des sables ----------

    /// <summary>Le jeu du ver, toutes les quatre secondes : dressé, il plonge, attend, puis jaillit plus haut que sa place.</summary>
    private static float Surgit(float f)
    {
        var t = f % 4;
        static float Doux(float x) => x * x * (3 - 2 * x);
        if (t < 1.6f) return 0;
        if (t < 2.2f) return -1.9f * Doux((t - 1.6f) / 0.6f);
        if (t < 3.1f) return -1.9f;
        if (t < 3.4f) return -1.9f + 2.35f * Doux((t - 3.1f) / 0.3f);
        return 0.45f * (1 - Doux((t - 3.4f) / 0.6f));
    }

    private static CreatureModel VerSablesModel()
    {
        const int Hide = 0xE88C74, HideLight = 0xF8B898, Groove = 0x7C2458, Plate = 0xA8366C, PlateDark = 0x6A1C52, Belly = 0xF8E4C0,
            Teal = 0x38E8D0, Pale = 0xC8FFF4, Sand = 0xD89048, SandLight = 0xF0B468, SandDark = 0xA86434, Tooth = 0xFFF4DC, Throat = 0x8A1C68;
        var m = new Model();
        Func<Pixel, Paint> Ring(int salt) => px =>
        {
            // L'avant du ver est crème et annelé ; son dos porte des écussons magenta.
            if (px.Face == Face.Bottom) return px.X % 3 == 0 ? HideLight : Belly;
            if (px.Face == Face.Top) return px.Y is 0 || px.Y == px.Rows - 1 ? HideLight : (px.X + px.Y) % 5 == 0 ? PlateDark : Plate;
            if (px.Face is Face.Left or Face.Right)
            {
                if (px.Y < px.Rows * 0.24f) return Belly;
                if (px.Y == px.Rows / 2 && px.X == px.Columns / 2) return new(Teal, true);
                if (px.Y >= px.Rows - 3) return Plate;
            }
            var g = Pelt.Grain(px.X / 2 + (int)px.Face * 11, px.Y / 2, salt, 6);
            return g == 0 ? HideLight : g == 1 ? Pelt.Tone(Hide, 0.86f) : Hide;
        };
        Func<Pixel, Paint> Fold = px => px.Face == Face.Bottom ? HideLight : (px.X + px.Y) % 4 == 0 ? PlateDark : Groove;
        Func<Pixel, Paint> Dune(int salt) => px =>
        {
            var g = Pelt.Grain(px.X + (int)px.Face * 7, px.Y, salt, 7);
            return g == 0 ? SandDark : px.Face == Face.Top || g == 1 ? SandLight : Sand;
        };

        // Un tronçon : trois anneaux séparés par des plis, et de petites nageoires de sable.
        void Segment(Limb limb, Vector3 from, Vector3 to, float thick, int salt)
        {
            var d = Vector3.Normalize(to - from);
            var length = Vector3.Distance(from, to);
            m.Beam(limb, from - d * 0.08f, to + d * 0.06f, thick * 0.74f, thick * 0.72f, Fold);
            for (var i = 0; i < 3; i++)
            {
                var a = from + d * (length * i / 3 + 0.02f);
                var b = from + d * (length * (i + 1) / 3 - 0.035f);
                var w = thick * (1 - i * 0.035f);
                m.Beam(limb, a, b, w, w * 0.96f, Ring(salt + i));
            }
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z + back.Y < 0) back = -back;
            var mid = Vector3.Lerp(from, to, 0.5f);
            m.Flap(limb, mid + back * thick * 0.42f, mid + back * (thick * 0.5f + 0.26f) - d * 0.14f, d, 0.27f,
                (t, s, edge) => edge < 0.024f ? new Paint(Teal, true) : MathF.Abs(MathF.IEEERemainder(s, 0.07f)) < 0.012f ? (Paint)PlateDark : Plate);
            foreach (var side in (float[])[-1, 1])
                m.Flap(limb, mid + At(side * thick * 0.42f, 0, 0), mid + At(side * (thick * 0.5f + 0.2f), 0, 0) - d * 0.18f, d, 0.2f,
                    (t, s, edge) => edge < 0.024f ? new Paint(Teal, true) : t < 0.35f ? Groove : Plate);
        }

        // ---------- Le sable qu'il soulève ----------
        m.Pivots[Limb.Body] = At(0, 0, 0.1f);
        for (var i = 0; i < 11; i++)
        {
            var a = i * MathF.Tau / 11;
            var r = 0.56f + i % 3 * 0.07f;
            var at = At(MathF.Cos(a) * r, 0, 0.1f + MathF.Sin(a) * r);
            var out_ = At(MathF.Cos(a), 0, MathF.Sin(a));
            m.Beam(Limb.Body, at - out_ * 0.16f + At(0, 0.11f + i % 4 * 0.012f, 0), at + out_ * 0.2f + At(0, 0.02f, 0), 0.27f + i % 2 * 0.07f, 0.1f + i % 3 * 0.025f, Dune(61 + i));
            if (i % 3 == 0)
                m.Box(Limb.Body, at + At(0, 0.14f, 0), At(0.14f, 0.12f, 0.14f), px => px.Face == Face.Top ? 0xC06848 : px.Y == 1 ? 0x70283C : 0x964040);
            if (i % 4 == 1) GemAmber(m, Limb.Body, at + At(0, 0.08f, 0), at + out_ * 0.14f + At(0, 0.36f, 0), 0.07f, 0xFF9C1C, 0xFFF2B0);
        }

        // ---------- Le corps dressé, en quatre articulations ----------
        Vector3[] spine = [At(0, -0.06f, 0.12f), At(0, 0.52f, 0.34f), At(0, 1.12f, 0.3f), At(0, 1.6f, 0.02f), At(0, 1.82f, -0.42f)];
        Limb[] joints = [Limb.Head, Limb.Neck2, Limb.Neck3, Limb.Skull];
        float[] girth = [0.56f, 0.52f, 0.48f, 0.45f];
        for (var i = 0; i < 4; i++)
        {
            m.Pivots[joints[i]] = spine[i];
            Segment(joints[i], spine[i], spine[i + 1], girth[i], 70 + i * 3);
        }

        // ---------- La gueule : une fleur à quatre mâchoires ----------
        var neck = spine[4];
        var look = Vector3.Normalize(At(0, -0.18f, -1));
        var rise = Vector3.Normalize(Vector3.Cross(look, -Vector3.UnitX));
        if (rise.Y < 0) rise = -rise;
        var right = Vector3.UnitX;
        Vector3 Mouth(float x, float y, float z) => neck + right * x + rise * y + look * z;

        m.Beam(Limb.Skull, Mouth(0, 0, -0.02f), Mouth(0, 0, 0.14f), 0.52f, 0.52f, px =>
        {
            if (px.Face == Face.Far)
            {
                // Le gosier : des cercles qui s'enfoncent jusqu'à la lueur.
                var d = MathF.Max(MathF.Abs(px.X - (px.Columns - 1) / 2f), MathF.Abs(px.Y - (px.Rows - 1) / 2f));
                return d < 2 ? new Paint(Pale, true) : d < 4 ? new Paint(Teal, true) : d < 5 ? Throat : d < 6 ? new Paint(0xE8489C, true) : d < 7.5f ? Throat : PlateDark;
            }
            return px.Along > 0.6f ? Groove : Ring(90)(px);
        });
        // Une couronne de dents autour du gosier.
        for (var i = 0; i < 8; i++)
        {
            var a = i * MathF.Tau / 8 + 0.39f;
            var at = Mouth(MathF.Cos(a) * 0.19f, MathF.Sin(a) * 0.19f, 0.12f);
            m.Beam(Limb.Skull, at, at + look * 0.14f - right * MathF.Cos(a) * 0.07f - rise * MathF.Sin(a) * 0.07f, 0.035f, 0.035f, _ => Tooth);
        }
        foreach (var (dx, dy) in ((float, float)[])[(0, 1), (0, -1), (-1, 0), (1, 0)])
        {
            var out_ = right * dx + rise * dy;
            var side = right * dy - rise * dx;
            var root = neck + look * 0.08f + out_ * 0.21f;
            var elbow = neck + look * 0.32f + out_ * 0.43f;
            var tip = neck + look * 0.54f + out_ * 0.36f;
            m.Beam(Limb.Skull, root, elbow, 0.19f, 0.15f, Ring(93));
            m.Beam(Limb.Skull, elbow - look * 0.03f, tip, 0.11f, 0.095f, px => px.Along > 0.7f ? Tooth : Plate);
            m.Flap(Limb.Skull, root - out_ * 0.1f, tip - out_ * 0.1f, side, 0.3f,
                (t, s, edge) => edge < 0.025f ? Tooth : MathF.Abs(s) < 0.02f || MathF.Abs(MathF.IEEERemainder(MathF.Abs(s) - t * 0.2f, 0.09f)) < 0.011f ? new Paint(Teal, true) : Throat);
            for (var i = 0; i < 3; i++)
            {
                var at = Vector3.Lerp(root, elbow, 0.35f + i * 0.3f) - out_ * 0.07f;
                m.Beam(Limb.Skull, at, at - out_ * 0.11f + look * 0.04f, 0.035f, 0.035f, _ => Tooth);
            }
        }
        // Trois petits yeux de chaque côté, et deux antennes qui sentent les pas.
        foreach (var x in (float[])[-1, 1])
        {
            for (var i = 0; i < 3; i++)
            {
                var back = i * 0.11f;
                m.Box(Limb.Skull, Mouth(x * 0.262f, 0.12f - i * 0.008f, 0.04f - back), At(0.02f, 0.075f, 0.075f), px =>
                    px.Y == 1 ? (px.X == 1 ? new Paint(0xFFFFFF, true) : new Paint(0xFFC840, true)) : px.Y == 0 ? new Paint(0xFF9C1C, true) : 0x2C1030);
            }
            var a = Mouth(x * 0.18f, 0.22f, -0.04f);
            var b = Mouth(x * 0.42f, 0.5f, -0.16f);
            var c = Mouth(x * 0.56f, 0.56f, -0.42f);
            m.Beam(Limb.Skull, a, b, 0.045f, 0.045f, _ => Plate);
            m.Beam(Limb.Skull, b, c, 0.032f, 0.032f, _ => Plate);
            m.Box(Limb.Skull, c, At(0.09f, 0.09f, 0.09f), _ => new Paint(Teal, true));
        }

        // ---------- La queue qui ressort du sable ----------
        Vector3[] tail = [At(0, -0.14f, 0.82f), At(0, 0.42f, 1.08f), At(0, 0.46f, 1.44f), At(0, -0.1f, 1.74f)];
        m.Pivots[Limb.Tail] = tail[0];
        for (var i = 0; i < 3; i++) Segment(Limb.Tail, tail[i], tail[i + 1], 0.34f - i * 0.025f, 80 + i * 3);

        return new(Species.VerSables, "Ver des sables",
            "Dort sous le sable des Canyons d'Ambre et surgit quand on marche trop fort. En replongeant, il retourne la terre et remonte de l'ambre.", 1.2f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            // Il s'enfonce pour dormir, plonge pour fuir et ondule pour avancer.
            Bob = (anim, f) => anim switch
            {
                // Caché : seuls le haut de son dos et ses antennes dépassent du sable.
                Anim.Sommeil => -1.55f + MathF.Sin(f * 1.2f) * 0.02f,
                Anim.Curieux => Surgit(f),
                Anim.Fuite or Anim.Vol => -0.08f + MathF.Sin(f * 7) * 0.05f,
                Anim.Marche => -MathF.Abs(MathF.Sin(f * 4)) * 0.05f,
                _ => 0f,
            },
            Moves = (limb, anim, f) =>
            {
                var k = limb switch { Limb.Head => 0, Limb.Neck2 => 1, Limb.Neck3 => 2, Limb.Skull => 3, _ => -1 };
                if (limb == Limb.Tail) return new(anim == Anim.Sommeil ? 0 : MathF.Sin(f * (anim == Anim.Fuite ? 8 : 2) + 2) * 0.09f, MathF.Sin(f * 1.3f) * 0.07f);
                if (limb == Limb.Body) return default(LimbPose);
                if (k < 0) return null;
                return anim switch
                {
                    Anim.Sommeil => new((k switch { 0 => -0.3f, 1 => -0.5f, 2 => -0.55f, _ => -0.1f }) + MathF.Sin(f * 1.2f) * 0.015f, k == 1 ? 0.3f : 0.12f),
                    Anim.Marche => new(MathF.Sin(f * 4 - k * 1.2f) * 0.13f - (k == 0 ? 0.12f : 0), MathF.Sin(f * 2 - k) * 0.08f),
                    Anim.Fuite or Anim.Vol => new(k < 2 ? -0.3f : -0.12f, MathF.Sin(f * 7 - k) * 0.12f),
                    Anim.Curieux => new(MathF.Sin(f * 2.4f - k) * 0.08f - (k == 3 ? 0.12f : 0), MathF.Sin(f * 1.6f - k * 0.5f) * 0.18f),
                    _ => new(MathF.Sin(f * 1.4f - k * 0.9f) * 0.055f, MathF.Sin(f * 0.8f - k * 0.6f) * 0.13f),
                };
            },
        };
    }

    // ---------- Fennec-écho ----------

    private static CreatureModel FennecEchoModel()
    {
        const int Coat = 0xF2C084, Light = 0xFFDCA8, Shade = 0xD0905C, Cream = 0xFFF4E0, Plum = 0x6A2E62, Night = 0x3C1840,
            Rose = 0xF4749C, Teal = 0x38E8D0, Pale = 0xC8FFF4, Violet = 0x9B6CFF;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Shade, Cream, 91);

        m.Pivots[Limb.Body] = At(0, 0.34f, 0);
        m.Beam(Limb.Body, At(0, 0.37f, -0.2f), At(0, 0.34f, 0.06f), 0.24f, 0.23f, fur);
        m.Beam(Limb.Body, At(0, 0.335f, 0.02f), At(0, 0.345f, 0.28f), 0.2f, 0.2f, px =>
            px.Face == Face.Top && px.Y == px.Rows / 2 && px.X % 3 == 0 ? new Paint(Teal, true) : fur(px));
        foreach (var x in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(x * 0.07f, 0.43f - Math.Abs(x) * 0.03f, -0.21f), At(x * 0.11f, 0.2f, -0.29f), Vector3.UnitX, 0.14f, Light, Cream);
        // Des ondes peintes sur les hanches.
        foreach (var side in (float[])[-1, 1])
            m.Sheet(Limb.Body, At(side * 0.112f, 0.34f, 0.17f), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.09f, -0.07f), new(0.08f, -0.07f), new(0.1f, 0.05f), new(-0.04f, 0.08f)],
                (p, edge) => MathF.Abs(MathF.IEEERemainder(Vector2.Distance(p, new(-0.09f, -0.07f)), 0.07f)) < 0.014f ? new Paint(Teal, true) : Coat);

        // La tête : large aux joues, fine au museau.
        m.Pivots[Limb.Head] = At(0, 0.45f, -0.18f);
        m.Beam(Limb.Head, At(0, 0.38f, -0.16f), At(0, 0.51f, -0.25f), 0.14f, 0.15f, fur);
        m.Box(Limb.Head, At(0, 0.57f, -0.29f), At(0.31f, 0.23f, 0.21f), px =>
        {
            if (px.Face == Face.Near)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (Craft.Gaze(px, 1, 3, Teal, Night) is { } eye) return eye;
                if (px.Y is 0 or 1 || px.Y == 2 && x > 2) return Cream;
                if (x >= px.Columns / 2 - 1 && px.Y >= px.Rows - 3) return Plum;
            }
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1) return Plum;
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.525f, -0.385f), At(0, 0.505f, -0.5f), 0.11f, 0.08f, px =>
            px.Face == Face.Far && px.Y >= 1 ? Night : px.Face == Face.Top ? Light : Cream);
        foreach (var side in (float[])[-1, 1])
        {
            // Les joues en mèches et les moustaches.
            m.Tuft(Limb.Head, At(side * 0.14f, 0.53f, -0.3f), At(side * 0.27f, 0.47f, -0.24f), Vector3.UnitY, 0.11f, Light, Cream);
            for (var i = 0; i < 2; i++)
                m.Beam(Limb.Head, At(side * 0.05f, 0.51f - i * 0.02f, -0.45f), At(side * 0.21f, 0.53f - i * 0.07f, -0.42f), 0.009f, 0.009f, _ => Plum);

            // Les immenses oreilles : un pavillon à ondes concentriques qui luisent.
            var out_ = Vector3.Normalize(At(side * 0.66f, 0.75f, 0.16f));
            var wide = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, out_)) * -side;
            var root = At(side * 0.09f, 0.65f, -0.24f);
            var turned = Vector3.Normalize(wide + Vector3.UnitZ * 0.6f);
            turned = Vector3.Normalize(turned - out_ * Vector3.Dot(turned, out_));
            m.Sheet(Limb.Head, root, out_, turned,
                [new(-0.02f, -0.06f), new(0.12f, -0.14f), new(0.34f, -0.17f), new(0.54f, -0.1f), new(0.68f, 0.02f), new(0.5f, 0.11f), new(0.28f, 0.18f), new(0.1f, 0.15f), new(-0.02f, 0.06f)],
                (p, edge) =>
                {
                    if (edge < 0.024f) return Night;
                    if (edge < 0.055f) return Coat;
                    var r = Vector2.Distance(p, new(0.04f, 0));
                    if (r < 0.08f) return Cream;
                    if (MathF.Abs(MathF.IEEERemainder(r - 0.16f, 0.13f)) < 0.019f) return new(r > 0.38f ? Violet : Teal, true);
                    return p.X > 0.54f ? Plum : Rose;
                });
            // Le dos de l'oreille : une nervure et une houppe.
            var behind = Vector3.Normalize(Vector3.Cross(turned, out_)) * 0.022f;
            if (behind.Z < 0) behind = -behind;
            m.Beam(Limb.Head, root + behind, root + out_ * 0.6f + behind, 0.035f, 0.03f, px => px.Along > 0.7f ? Plum : Shade);
            m.Tuft(Limb.Head, root + out_ * 0.64f, root + out_ * 0.82f + At(side * 0.02f, -0.01f, 0.04f), turned, 0.09f, Plum, Teal);
            m.Box(Limb.Head, root + At(side * 0.015f, -0.005f, 0), At(0.09f, 0.075f, 0.075f), fur);
        }
        // Une perle d'écho au front.
        m.Box(Limb.Head, At(0, 0.65f, -0.397f), At(0.045f, 0.055f, 0.02f), px => new Paint(px.Y == px.Rows - 1 ? Pale : Teal, true));

        // De fines pattes aux chaussettes prune.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.1f, z = front ? -0.14f : 0.2f;
            m.Pivots[limb] = At(x, 0.3f, z);
            m.Beam(limb, At(x, 0.34f, z), At(x, 0.17f, z + (front ? 0 : 0.05f)), 0.08f, 0.1f, fur);
            m.Beam(limb, At(x, 0.19f, z + (front ? 0 : 0.05f)), At(x, 0.04f, z - 0.01f), 0.052f, 0.052f, px => px.Along > 0.35f ? Plum : Coat);
            m.Box(limb, At(x, 0.028f, z - 0.035f), At(0.075f, 0.056f, 0.11f), px => px.Face == Face.Near && px.X == 1 ? Cream : Night);
        }

        // La grande queue en panache, et ses anneaux d'écho.
        m.Pivots[Limb.Tail] = At(0, 0.38f, 0.26f);
        m.Pivots[Limb.Tail2] = At(0, 0.49f, 0.56f);
        m.Beam(Limb.Tail, At(0, 0.37f, 0.25f), At(0, 0.42f, 0.42f), 0.12f, 0.12f, fur);
        m.Beam(Limb.Tail, At(0, 0.41f, 0.39f), At(0, 0.51f, 0.6f), 0.21f, 0.2f, fur);
        m.Beam(Limb.Tail2, At(0, 0.48f, 0.55f), At(0, 0.65f, 0.72f), 0.185f, 0.18f, px => px.Along > 0.55f ? Plum : fur(px));
        m.Beam(Limb.Tail2, At(0, 0.63f, 0.7f), At(0, 0.75f, 0.79f), 0.11f, 0.11f, px => px.Along > 0.5f ? new Paint(Teal, true) : Plum);
        foreach (var (x, y) in ((float, float)[])[(0, 0.94f), (-0.11f, 0.82f), (0.11f, 0.82f)])
            m.Tuft(Limb.Tail2, At(x * 0.2f, 0.68f, 0.74f), At(x, y, 0.89f), Vector3.UnitX, 0.12f, Plum, Teal);
        foreach (var side in (float[])[-1, 1])
            m.Tuft(Limb.Tail, At(side * 0.09f, 0.45f, 0.44f), At(side * 0.18f, 0.42f, 0.66f), Vector3.UnitY, 0.12f, Coat, Light);

        return new(Species.FennecEcho, "Fennec-écho",
            "Petit veilleur des sables des Canyons d'Ambre. Ses oreilles entendent sous la roche : il dresse la queue près d'une grotte ou d'un souvenir enfoui.", 1.1f, 6f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.19f,
            Moves = (limb, anim, f) => limb switch
            {
                Limb.Head when anim == Anim.Sommeil => new(-0.35f + MathF.Sin(f * 1.2f) * 0.02f, 0.45f),
                // Couché, il s'enroule dans son panache.
                Limb.Tail when anim == Anim.Sommeil => new(0.3f, 0.9f),
                Limb.Tail2 => anim == Anim.Sommeil ? new(0.3f, 1.0f)
                    : new(anim == Anim.Curieux ? 0.25f + MathF.Sin(f * 5) * 0.15f : MathF.Sin(f * 2.2f - 1) * 0.12f, MathF.Sin(f * 2.4f - 1) * 0.18f),
                _ => null,
            },
        };
    }
}
