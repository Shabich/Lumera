using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Grottes et nuit.</summary>
public static partial class Creatures
{
    private static CreatureModel[] NightBeasts() => [ChauveSourisModel(), TaupeGeodeModel(), AraigneeTisseuseModel(), FeuFolletModel(), TortueMontagneModel()];

    private static Func<Pixel, Paint> NightGlow(int color) => _ => new Paint(color, true);
    private static Func<Pixel, Paint> NightFlat(int color) => _ => color;
    private static float Pick(int i, params float[] values) => values[i];

    // ==================== Chauve-souris velours ====================

    private static CreatureModel ChauveSourisModel()
    {
        const int Velvet = 0x8E3F9E, Light = 0xB962C2, Deep = 0x5A2874, Ink = 0x2A1040, Cream = 0xFFE2EE, Rose = 0xFF8FC0,
            Cyan = 0x6FFFF0, Gold = 0xFFD45A, Claw = 0xF4E0D0;
        var m = new Model();
        var fur = Craft.Fur(Velvet, Light, Deep, Cream, 201, 0.34f);

        m.Pivots[Limb.Body] = At(0, 0.34f, 0);
        m.Beam(Limb.Body, At(0, 0.45f, -0.13f), At(0, 0.27f, 0.17f), 0.29f, 0.29f, fur);
        m.Beam(Limb.Body, At(0, 0.33f, 0.05f), At(0, 0.22f, 0.24f), 0.21f, 0.21f, fur);
        // Le plastron et la collerette, comme un col de duvet.
        foreach (var x in (float[])[-0.11f, 0, 0.11f])
            m.Tuft(Limb.Body, At(x * 0.8f, 0.47f, -0.2f), At(x * 1.5f, 0.24f - (x == 0 ? 0.04f : 0), -0.24f), Vector3.UnitX, 0.16f, Cream, 0xFFF6FA);
        foreach (var side in (float[])[-1, 1])
        {
            m.Tuft(Limb.Body, At(side * 0.13f, 0.46f, -0.1f), At(side * 0.32f, 0.42f, 0.04f), Vector3.UnitY, 0.15f, Light, Cream);
            m.Tuft(Limb.Body, At(side * 0.11f, 0.38f, -0.12f), At(side * 0.26f, 0.27f, -0.02f), Vector3.UnitY, 0.12f, Velvet, Light);
        }

        // ---------- La tête ----------
        m.Pivots[Limb.Head] = At(0, 0.47f, -0.11f);
        m.Box(Limb.Head, At(0, 0.575f, -0.185f), At(0.34f, 0.29f, 0.26f), px =>
        {
            if (px.Face == Face.Near)
            {
                if (Craft.Gaze(px, 1, 4, Gold, Ink) is { } eye) return eye;
                var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
                if (middle < 1 && px.Y >= 6) return px.Y % 2 == 0 ? new Paint(Cyan, true) : Cream;
                if (px.Y <= 2 || px.Y == 3 && middle > 2) return Cream;
                return Pelt.Grain(px.X, px.Y / 2, 203, 6) == 0 ? Light : Velvet;
            }
            return fur(px);
        });
        // Le petit museau, la feuille du nez et les deux quenottes.
        m.Box(Limb.Head, At(0, 0.52f, -0.34f), At(0.13f, 0.09f, 0.07f), px =>
            px.Face == Face.Near ? px.Y == 0 ? Ink : px.X == 1 || px.X == px.Columns - 2 ? Deep : Rose : Rose);
        m.Flap(Limb.Head, At(0, 0.555f, -0.378f), At(0, 0.675f, -0.392f), Vector3.UnitX, 0.075f,
            (t, s, edge) => edge < 0.016f ? Rose : Cream);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.035f, 0.455f, -0.355f), At(0.022f, 0.045f, 0.022f), NightFlat(0xFFFFFF));
            // De grandes oreilles en feuille, au bout qui luit.
            m.Flap(Limb.Head, At(side * 0.11f, 0.68f, -0.16f), At(side * 0.39f, 1.09f, -0.09f), At(0.8f, -side * 0.4f, side * 0.55f), 0.29f, (t, s, edge) =>
                t > 0.8f ? new Paint(Cyan, true)
                : edge < 0.03f ? Deep
                : MathF.Abs(s) < 0.016f || MathF.Abs(MathF.Abs(s) - t * 0.11f + 0.025f) < 0.013f && t < 0.66f ? Cream
                : edge < 0.065f ? Velvet : Rose);
            m.Flap(Limb.Head, At(side * 0.15f, 0.55f, -0.17f), At(side * 0.31f, 0.49f, -0.12f), Vector3.UnitY, 0.11f,
                (t, s, edge) => t > 0.62f ? Cream : Light);
        }

        // ---------- La queue et son voile ----------
        m.Pivots[Limb.Tail] = At(0, 0.25f, 0.2f);
        m.Beam(Limb.Tail, At(0, 0.25f, 0.19f), At(0, 0.17f, 0.46f), 0.045f, 0.045f, NightFlat(Deep));
        m.Flap(Limb.Tail, At(0, 0.235f, 0.2f), At(0, 0.15f, 0.55f), Vector3.UnitX, 0.34f, (t, s, edge) =>
            edge < 0.022f ? new Paint(Cyan, true) : t > 0.5f ? Rose : Deep);
        m.Box(Limb.Tail, At(0, 0.17f, 0.475f), At(0.07f, 0.07f, 0.07f), NightGlow(Cyan));

        // ---------- Les pieds ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            m.Pivots[limb] = At(side * 0.09f, 0.26f, 0.08f);
            m.Beam(limb, At(side * 0.09f, 0.28f, 0.09f), At(side * 0.11f, 0.05f, 0.04f), 0.07f, 0.07f, fur);
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(side * 0.11f + toe * 0.028f, 0.042f, 0.04f), At(side * 0.11f + toe * 0.042f, 0.012f, -0.09f), 0.022f, 0.022f, NightFlat(Claw));
        }

        // La peau des ailes : prune près du corps, rose au large, veines et constellations qui luisent.
        static Paint Membrane(Vector2 p, float edge, Vector2 hand, Vector2[] tips)
        {
            if (edge < 0.022f) return new(0xFF9AD8, true);
            var from = p - hand;
            foreach (var tip in tips)
            {
                var d = Vector2.Normalize(tip - hand);
                if (Vector2.Dot(from, d) > 0 && MathF.Abs(from.X * d.Y - from.Y * d.X) < 0.028f) return 0x5A2874;
            }
            int cx = (int)MathF.Floor(p.X / 0.0625f), cy = (int)MathF.Floor(p.Y / 0.0625f);
            var star = Pelt.Grain(cx, cy, 207, 19);
            if (star == 0 && edge > 0.05f) return new(0x6FFFF0, true);
            if (star == 1 && edge > 0.05f) return new(0xFFF0A8, true);
            var r = from.Length() + (Pelt.Grain(cx, cy, 209, 5) - 2) * 0.02f;
            return r < 0.2f ? 0x6A2C8A : r < 0.38f ? 0x8A38A8 : r < 0.54f ? 0xB448B0 : r < 0.68f ? 0xE066AE : 0xFF92B0;
        }

        // ---------- Les ailes repliées, comme une cape ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var shoulder = At(side * 0.14f, 0.43f, -0.04f);
            var elbow = At(side * 0.29f, 0.62f, 0.19f);
            var wrist = At(side * 0.29f, 0.09f, -0.15f);
            m.Pivots[limb] = shoulder;
            m.Beam(limb, shoulder, elbow, 0.065f, 0.065f, fur);
            m.Beam(limb, elbow, wrist, 0.048f, 0.048f, NightFlat(Light));
            m.Box(limb, wrist, At(0.07f, 0.07f, 0.08f), NightFlat(Deep));
            m.Beam(limb, wrist, At(side * 0.31f, 0.015f, -0.28f), 0.026f, 0.026f, NightFlat(Claw));
            Vector2 hand = new(-0.15f, 0.09f);
            Vector2[] tips = [new(0.2f, 0.62f), new(0.5f, 0.46f), new(0.52f, 0.14f), new(0.29f, 0.02f)];
            m.Sheet(limb, At(side * 0.285f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
                [hand, tips[0], tips[1], new(0.37f, 0.34f), tips[2], new(0.33f, 0.16f), tips[3], new(0.1f, 0.12f)],
                (p, edge) => Membrane(p, edge, hand, tips));
        }

        // ---------- Les ailes déployées ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 P(Vector2 v) => At(side * v.X, 0.43f, v.Y);
            Vector2 S = new(0.12f, -0.07f), E = new(0.46f, -0.22f), W = new(0.76f, -0.32f),
                T1 = new(1.5f, -0.16f), T2 = new(1.34f, 0.3f), T3 = new(0.94f, 0.5f), T4 = new(0.48f, 0.46f);
            m.Pivots[limb] = At(side * 0.13f, 0.43f, -0.04f);
            m.Beam(limb, At(side * 0.11f, 0.43f, -0.05f), P(E), 0.075f, 0.065f, fur);
            m.Beam(limb, P(E), P(W), 0.06f, 0.052f, NightFlat(Light));
            foreach (var tip in (Vector2[])[T1, T2, T3]) m.Beam(limb, P(W), P(tip), 0.028f, 0.028f, NightFlat(Light));
            m.Box(limb, P(W), At(0.085f, 0.075f, 0.085f), NightFlat(Deep));
            m.Beam(limb, P(W), P(W + new Vector2(0.05f, -0.14f)), 0.03f, 0.03f, NightFlat(Claw));
            m.Sheet(limb, At(0, 0.43f, 0), At(side, 0, 0), Vector3.UnitZ,
                [S, E, W, T1, new(1.17f, -0.01f), T2, new(0.98f, 0.21f), T3, new(0.68f, 0.3f), T4, new(0.28f, 0.27f), new(0.1f, 0.3f)],
                (p, edge) => Membrane(p, edge, W, [T1, T2, T3, T4]));
        }

        static bool Flying(Anim a) => a is Anim.Vol or Anim.Fuite or Anim.Marche;
        return new(Species.ChauveSouris, "Chauve-souris velours",
            "Douce boule de velours des grottes. Elle mange les moucherons de cristal ; son cri fait tinter les filons cachés.", 2.2f, 6f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.04f,
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => Flying(anim),
                Limb.ArmL or Limb.ArmR => !Flying(anim),
                _ => true,
            },
            Bob = (anim, f) => Flying(anim) ? 0.55f + MathF.Sin(f * (anim == Anim.Fuite ? 15 : 10) + 1.5f) * 0.07f : null,
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.WingL or Limb.ArmL or Limb.LegBL ? -1 : 1;
                var beat = anim == Anim.Fuite ? 15f : 10f;
                return limb switch
                {
                    Limb.WingL or Limb.WingR => new LimbPose(0, side * -0.1f, side * (0.12f + MathF.Sin(f * beat) * 0.55f)),
                    Limb.ArmL or Limb.ArmR => new LimbPose(0, 0, anim == Anim.Sommeil ? -side * 0.1f : 0),
                    Limb.LegBL or Limb.LegBR => new LimbPose(Flying(anim) ? -0.9f : 0, 0),
                    Limb.Head when anim == Anim.Sommeil => new LimbPose(-0.42f + MathF.Sin(f * 1.2f) * 0.02f, 0),
                    Limb.Head when Flying(anim) => new LimbPose(0.05f, 0),
                    Limb.Head when anim == Anim.Curieux => new LimbPose(0.08f, MathF.Sin(f * 1.6f) * 0.15f, MathF.Sin(f * 2.2f) * 0.3f),
                    Limb.Tail when anim == Anim.Sommeil => new LimbPose(0.1f, 0),
                    _ => null,
                };
            },
        };
    }

    // ==================== Taupe-géode ====================

    private static CreatureModel TaupeGeodeModel()
    {
        const int Coat = 0xB86E5C, Light = 0xDA9478, Dark = 0x7E4448, Belly = 0xF6DCC0, Pink = 0xFF9CAE, PinkDark = 0xC85C7C,
            Claw = 0xFFF0D8, ClawTip = 0xD8AE90, Ink = 0x2A1428, Stone = 0x74708C, StoneDark = 0x514C6A, StoneLight = 0x9C98B4,
            Agate = 0xF2ECFF, Lilac = 0xC49CFF, Violet = 0x8A4CE0, Cyan = 0x52F4E0, Ice = 0xD4FFF8, Magenta = 0xFF62D8;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Belly, 211, 0.3f);

        // ---------- Le corps trapu ----------
        m.Pivots[Limb.Body] = At(0, 0.35f, 0);
        m.Beam(Limb.Body, At(0, 0.36f, -0.34f), At(0, 0.39f, 0.4f), 0.62f, 0.44f, fur);
        m.Box(Limb.Body, At(0, 0.33f, 0.05f), At(0.7f, 0.3f, 0.5f), fur);
        m.Beam(Limb.Body, At(0, 0.36f, 0.36f), At(0, 0.33f, 0.52f), 0.46f, 0.34f, fur);
        foreach (var side in (float[])[-1, 1])
        for (var i = 0; i < 3; i++)
            m.Tuft(Limb.Body, At(side * 0.36f, 0.32f, -0.12f + i * 0.2f), At(side * 0.42f, 0.14f, 0.0f + i * 0.2f), Vector3.UnitZ, 0.17f, Coat, Light);

        // ---------- La géode : une croûte de pierre ouverte sur des cristaux ----------
        Func<Pixel, Paint> rock = px =>
        {
            var n = Pelt.Grain(px.X / 2 + (int)px.Face * 13, px.Y / 2, 213, 11);
            if (n == 0 && px.Face is not Face.Bottom) return new Paint(Pelt.Grain(px.X / 2, px.Y / 2, 214, 2) == 0 ? Cyan : Magenta, true);
            return n < 4 ? StoneDark : n < 6 ? StoneLight : Stone;
        };
        // La tranche d'agate : des bandes concentriques.
        Func<Pixel, Paint> agate = px =>
        {
            if (px.Face != Face.Top) return rock(px);
            var ring = Math.Min(Math.Min(px.X, px.Columns - 1 - px.X), Math.Min(px.Y, px.Rows - 1 - px.Y));
            return ring == 0 ? Agate : ring == 1 ? new Paint(Lilac, true) : Violet;
        };
        m.Box(Limb.Body, At(0, 0.615f, 0.13f), At(0.66f, 0.13f, 0.62f), rock);
        m.Box(Limb.Body, At(0, 0.685f, 0.13f), At(0.5f, 0.04f, 0.46f), px =>
            Pelt.Grain(px.X / 2, px.Y / 2, 217, 4) == 0 ? new Paint(Lilac, true) : new Paint(0x4C2490, false));
        // Le bord, en quatre blocs de pierre de hauteurs différentes.
        m.Box(Limb.Body, At(0, 0.73f, -0.165f), At(0.6f, 0.13f, 0.11f), agate);
        m.Box(Limb.Body, At(0, 0.76f, 0.43f), At(0.62f, 0.19f, 0.11f), agate);
        m.Box(Limb.Body, At(-0.295f, 0.775f, 0.13f), At(0.11f, 0.2f, 0.5f), agate);
        m.Box(Limb.Body, At(0.295f, 0.745f, 0.13f), At(0.11f, 0.15f, 0.5f), agate);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(side * 0.34f, 0.72f, -0.08f), At(side * 0.41f, 0.48f, -0.04f), 0.15f, 0.1f, rock);
            m.Beam(Limb.Body, At(side * 0.35f, 0.74f, 0.29f), At(side * 0.44f, 0.46f, 0.33f), 0.19f, 0.1f, rock);
        }
        m.Beam(Limb.Body, At(0, 0.75f, 0.47f), At(0, 0.5f, 0.57f), 0.34f, 0.1f, rock);

        // Un cristal : un fût et une pointe plus claire.
        void Crystal(float x, float z, Vector3 to, float size, int color, int light)
        {
            var from = At(x, 0.66f, z);
            var shoulder = Vector3.Lerp(from, to, 0.72f);
            Func<Pixel, Paint> shaft = px => new(px.Face is Face.Left ? light : px.Y == 0 || px.Face == Face.Bottom ? Pelt.Tone(color, 0.7f)
                : (px.X + px.Y) % 7 == 0 ? light : color, true);
            m.Beam(Limb.Body, from, shoulder, size, size, shaft);
            m.Beam(Limb.Body, shoulder, Vector3.Lerp(from, to, 0.89f), size * 0.68f, size * 0.68f, NightGlow(light));
            m.Beam(Limb.Body, Vector3.Lerp(from, to, 0.89f), to, size * 0.32f, size * 0.32f, NightGlow(0xFFFFFF));
        }
        Crystal(0, 0.14f, At(0.02f, 1.3f, 0.22f), 0.15f, Cyan, Ice);
        Crystal(-0.11f, 0.02f, At(-0.34f, 1.1f, -0.12f), 0.11f, Magenta, 0xFFC4F0);
        Crystal(0.12f, 0.04f, At(0.32f, 1.06f, -0.06f), 0.1f, Lilac, Agate);
        Crystal(-0.12f, 0.28f, At(-0.3f, 1.14f, 0.42f), 0.12f, Lilac, Agate);
        Crystal(0.13f, 0.27f, At(0.36f, 1.16f, 0.4f), 0.11f, Magenta, 0xFFC4F0);
        Crystal(0.02f, 0.32f, At(0.04f, 1.04f, 0.62f), 0.09f, Cyan, Ice);
        Crystal(-0.17f, 0.15f, At(-0.46f, 0.98f, 0.14f), 0.07f, Cyan, Ice);
        Crystal(0.18f, 0.16f, At(0.47f, 0.94f, 0.2f), 0.07f, Cyan, Ice);
        Crystal(0.0f, -0.04f, At(-0.02f, 0.94f, -0.18f), 0.07f, Lilac, Agate);

        // ---------- La tête, le museau en étoile ----------
        m.Pivots[Limb.Head] = At(0, 0.36f, -0.34f);
        m.Box(Limb.Head, At(0, 0.36f, -0.49f), At(0.45f, 0.35f, 0.3f), px =>
        {
            if (px.Face == Face.Near)
            {
                if (Craft.Gaze(px, 1, 6, 0x48E8D8, Ink) is { } eye) return eye;
                if (px.Y <= 3) return Belly;
                return Pelt.Grain(px.X, px.Y / 2, 219, 6) == 0 ? Light : Coat;
            }
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.32f, -0.62f), At(0, 0.29f, -0.77f), 0.21f, 0.15f, px =>
            px.Face == Face.Bottom ? Belly : px.Face == Face.Top && px.X % 2 == 0 ? Light : Belly);
        m.Box(Limb.Head, At(0, 0.29f, -0.8f), At(0.11f, 0.1f, 0.07f), NightFlat(PinkDark));
        for (var i = 0; i < 8; i++)
        {
            var a = MathF.Tau * i / 8 + 0.01f;
            var out_ = At(MathF.Cos(a), MathF.Sin(a), 0);
            var root = At(0, 0.29f, -0.818f - i * 0.0015f);
            m.Flap(Limb.Head, root, root + out_ * (i % 2 == 0 ? 0.14f : 0.115f) + At(0, 0, -0.04f), Vector3.Cross(out_, Vector3.UnitZ), 0.055f,
                (t, s, edge) => t > 0.66f ? new Paint(0xFFD0E0, true) : Pink);
        }
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.225f, 0.53f, -0.42f), At(0.09f, 0.1f, 0.06f), px => px.Face == Face.Near && px.X > 0 && px.Y > 0 && px.X < px.Columns - 1 && px.Y < px.Rows - 1 ? Pink : Dark);
            // Des joues ébouriffées et des moustaches.
            m.Tuft(Limb.Head, At(side * 0.21f, 0.32f, -0.52f), At(side * 0.4f, 0.24f, -0.42f), Vector3.UnitY, 0.16f, Light, Belly);
            foreach (var y in (float[])[0.31f, 0.26f])
                m.Beam(Limb.Head, At(side * 0.09f, y, -0.69f), At(side * 0.36f, y + (y - 0.29f) * 2.4f, -0.66f), 0.012f, 0.012f, NightFlat(Claw));
        }
        // Un petit éclat de cristal pousse sur son front.
        m.Beam(Limb.Head, At(0, 0.52f, -0.53f), At(0, 0.67f, -0.58f), 0.06f, 0.06f, NightGlow(Cyan));
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Head, At(side * 0.05f, 0.52f, -0.52f), At(side * 0.12f, 0.61f, -0.53f), 0.038f, 0.038f, NightGlow(Magenta));

        // ---------- La queue ----------
        m.Pivots[Limb.Tail] = At(0, 0.32f, 0.5f);
        m.Beam(Limb.Tail, At(0, 0.32f, 0.5f), At(0, 0.27f, 0.74f), 0.12f, 0.11f, px => px.X % 2 == 0 ? Pink : PinkDark);
        m.Tuft(Limb.Tail, At(0, 0.27f, 0.72f), At(0, 0.36f, 0.96f), Vector3.UnitX, 0.18f, Light, Belly);
        m.Tuft(Limb.Tail, At(0, 0.27f, 0.72f), At(0, 0.34f, 0.95f), Vector3.UnitY, 0.15f, Light, Belly);

        // ---------- Les pattes : des pelles devant, plus petites derrière ----------
        foreach (var limb in FourLegs)
        {
            var (_, side, front) = Foot(limb);
            var z = front ? -0.3f : 0.3f;
            var x = side * (front ? 0.37f : 0.3f);
            var w = front ? 0.2f : 0.16f;
            m.Pivots[limb] = At(side * 0.28f, 0.27f, z);
            m.Beam(limb, At(side * 0.28f, 0.3f, z), At(x, 0.08f, z - 0.03f), 0.15f, 0.16f, fur);
            m.Box(limb, At(x, 0.047f, z - 0.07f), At(w, 0.085f, 0.18f), px => px.Face == Face.Top && px.X % 2 == 0 ? PinkDark : Pink);
            for (var toe = 0; toe < 4; toe++)
            {
                var tx = x + (toe - 1.5f) * w * 0.25f;
                var root = At(tx, 0.05f, z - 0.15f);
                var mid = At(tx + (toe - 1.5f) * 0.016f, 0.05f, z - (front ? 0.26f : 0.21f));
                m.Beam(limb, root, mid, 0.038f, 0.045f, NightFlat(Claw));
                m.Beam(limb, mid, mid + At((toe - 1.5f) * 0.006f, -0.038f, front ? -0.06f : -0.035f), 0.026f, 0.028f, NightFlat(ClawTip));
            }
        }

        return new(Species.TaupeGeode, "Taupe-géode",
            "Elle creuse les Profondeurs et porte sa géode sur le dos. Apporte-lui des racines : elle montre les veines de cristal.", 0.9f, 3f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.11f,
            Moves = (limb, anim, f) =>
            {
                if (limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)
                {
                    var (_, side, front) = Foot(limb);
                    if (anim == Anim.Sommeil) return new LimbPose(front ? 0.95f : -0.95f, 0);
                    // Curieuse, elle gratte le sol d'une patte puis de l'autre.
                    if (anim == Anim.Curieux && front) return new LimbPose(MathF.Max(0, MathF.Sin(f * 7 + (side < 0 ? 0 : MathF.PI))) * 0.7f, 0);
                    return null;
                }
                return limb == Limb.Head && anim == Anim.Sommeil ? new LimbPose(-0.16f + MathF.Sin(f * 1.2f) * 0.02f, 0) : null;
            },
        };
    }

    // ==================== Araignée tisse-lumière ====================

    private static CreatureModel AraigneeTisseuseModel()
    {
        const int Pearl = 0xF4ECFF, Shade = 0xD2C0F0, Plum = 0x6A3C8C, Night = 0x3E2260, Rose = 0xFF86C4, Cyan = 0x5CFFEA,
            Gold = 0xFFD66A, Silk = 0xC8FFF6, Ink = 0x281448;
        var m = new Model();
        Func<Pixel, Paint> down = Craft.Fur(Pearl, 0xFFFFFF, Shade, Shade, 221, 0.2f);

        // ---------- Le corps : un petit corselet et un abdomen en lanterne ----------
        m.Pivots[Limb.Body] = At(0, 0.42f, 0);
        m.Box(Limb.Body, At(0, 0.42f, -0.14f), At(0.34f, 0.22f, 0.34f), px =>
            px.Face == Face.Top && Math.Abs(px.X - px.Columns / 2) + Math.Abs(px.Y - px.Rows / 2) is 3 ? new Paint(Cyan, true) : down(px));
        m.Box(Limb.Body, At(0, 0.46f, 0.07f), At(0.16f, 0.14f, 0.16f), NightFlat(Plum));

        // Une rosace sur le dos, des pétales roses et des perles de lumière sur les flancs.
        Func<Pixel, Paint> jewel = px =>
        {
            float u = px.X - (px.Columns - 1) / 2f, v = px.Y - (px.Rows - 1) / 2f;
            if (px.Face == Face.Top)
            {
                var r = MathF.Sqrt(u * u + v * v);
                var petal = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(v, u), MathF.Tau / 8));
                if (r < 1.6f) return new(Gold, true);
                if (r < 5.2f && petal * r < 0.75f) return new(Cyan, true);
                if (r is > 5.2f and < 6.6f) return Rose;
                if (r is > 7.6f and < 8.5f) return new(Cyan, true);
                return Pearl;
            }
            if (px.Face == Face.Bottom) return Shade;
            // Un grand ocelle sur chaque flanc, comme la fée-dragon.
            if (px.Face is Face.Left or Face.Right && px.Rows > 10)
            {
                var eye = MathF.Sqrt(u * u + (px.Y - px.Rows * 0.68f) * (px.Y - px.Rows * 0.68f));
                if (eye < 1.2f) return new(Gold, true);
                if (eye < 2.3f) return Night;
                if (eye < 3.2f) return new(Cyan, true);
            }
            // Une frise en dents douces, rose au-dessus, nacre au-dessous.
            var wave = (int)MathF.Abs((px.X + 2) % 8 - 4) / 2;
            var line = px.Rows / 2 + wave - 1;
            if (px.Y == line) return new(Cyan, true);
            if (px.Y == line - 1) return Plum;
            if (px.Y > line) return (px.X % 4 == 0 && px.Y == line + 2) ? new Paint(Gold, true) : Rose;
            return Pelt.Grain(px.X / 2, px.Y / 2, 223, 5) == 0 ? Shade : Pearl;
        };
        m.Box(Limb.Body, At(0, 0.63f, 0.38f), At(0.56f, 0.46f, 0.5f), jewel);
        m.Box(Limb.Body, At(0, 0.61f, 0.38f), At(0.68f, 0.3f, 0.4f), jewel);
        m.Box(Limb.Body, At(0, 0.9f, 0.38f), At(0.4f, 0.09f, 0.36f), jewel);
        m.Box(Limb.Body, At(0, 0.62f, 0.66f), At(0.34f, 0.28f, 0.08f), jewel);
        // Une couronne de duvet à la jointure.
        foreach (var x in (float[])[-0.19f, -0.07f, 0.07f, 0.19f])
            m.Tuft(Limb.Body, At(x, 0.73f, 0.13f), At(x * 1.5f, 0.93f - MathF.Abs(x) * 0.3f, 0.0f), Vector3.UnitX, 0.14f, Pearl, 0xFFFFFF);

        // ---------- La toile en éventail, comme une traîne de paon ----------
        m.Pivots[Limb.Tail] = At(0, 0.6f, 0.66f);
        m.Box(Limb.Tail, At(0, 0.6f, 0.69f), At(0.1f, 0.1f, 0.08f), NightGlow(Silk));
        var up = Vector3.Normalize(At(0, 0.86f, 0.5f));
        Vector2 hub = new(0, 0.02f);
        const int Spokes = 7;
        var rim = new List<Vector2> { new(-0.05f, -0.02f) };
        for (var i = 0; i < Spokes; i++)
        {
            var a = MathF.PI * (0.06f + 0.88f * (Spokes - 1 - i) / (Spokes - 1));
            rim.Add(new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.82f);
            if (i == Spokes - 1) break;
            var between = a - MathF.PI * 0.88f / (Spokes - 1) / 2;
            rim.Add(new Vector2(MathF.Cos(between), MathF.Sin(between)) * 0.69f);
        }
        rim.Add(new(0.05f, -0.02f));
        // La liste part de la gauche et finit à droite.
        m.Sheet(Limb.Tail, At(0, 0.6f, 0.71f), Vector3.UnitX, up, [.. rim], (p, edge) =>
        {
            var from = p - hub;
            var r = from.Length();
            var step = MathF.PI * 0.88f / (Spokes - 1);
            var a = MathF.Atan2(from.Y, from.X) - MathF.PI * 0.06f;
            var off = MathF.Abs(MathF.IEEERemainder(a, step));
            if (off * r < 0.018f) return new(Silk, true);
            // Les anneaux s'affaissent entre deux rayons.
            var sag = r + 0.06f * MathF.Sin(off / step * MathF.PI);
            for (var k = 1; k <= 4; k++)
                if (MathF.Abs(sag - k * 0.175f) < 0.018f)
                    return new(k % 2 == 0 ? 0xFF9AE0 : Cyan, true);
            return Paint.Empty;
        });
        // Des gouttes de rosée prises dans la toile.
        for (var i = 0; i < Spokes; i++)
        {
            var a = MathF.PI * (0.06f + 0.88f * i / (Spokes - 1));
            var d = At(MathF.Cos(a), 0, 0) + up * MathF.Sin(a);
            m.Box(Limb.Tail, At(0, 0.6f, 0.71f) + d * 0.81f, At(0.06f, 0.06f, 0.06f), NightGlow(i % 2 == 0 ? Gold : Rose));
        }

        // ---------- La tête ----------
        m.Pivots[Limb.Head] = At(0, 0.42f, -0.28f);
        m.Box(Limb.Head, At(0, 0.455f, -0.4f), At(0.42f, 0.33f, 0.22f), px =>
        {
            if (px.Face == Face.Near)
            {
                if (Craft.Gaze(px, 2, 4, 0x36D8FF, Ink) is { } eye) return eye;
                // Quatre petits yeux-bijoux sur le front.
                var u = Math.Min(px.X, px.Columns - 1 - px.X);
                if (px.Y == px.Rows - 2 && u == 2) return new(Rose, true);
                if (px.Y == px.Rows - 1 - 1 && u == 4) return new(Gold, true);
                if (px.Y == 1 && u is 2 or 3) return Rose;
                return Pearl;
            }
            return down(px);
        });
        foreach (var side in (float[])[-1, 1])
        {
            // Les palpes en pompons et les petits crochets.
            m.Beam(Limb.Head, At(side * 0.14f, 0.34f, -0.49f), At(side * 0.18f, 0.24f, -0.6f), 0.07f, 0.07f, NightFlat(Plum));
            m.Box(Limb.Head, At(side * 0.18f, 0.24f, -0.61f), At(0.11f, 0.11f, 0.1f), down);
            m.Beam(Limb.Head, At(side * 0.05f, 0.32f, -0.48f), At(side * 0.04f, 0.21f, -0.52f), 0.05f, 0.05f, NightFlat(Night));
            // Deux antennes de plume au bout lumineux.
            m.Flap(Limb.Head, At(side * 0.1f, 0.61f, -0.43f), At(side * 0.3f, 0.9f, -0.57f), At(1, -side * 0.6f, 0), 0.11f,
                (t, s, edge) => t > 0.7f ? new Paint(Cyan, true) : MathF.Abs(s) < 0.016f ? Plum : Rose);
        }
        // Le fil qu'elle tient entre ses palpes.
        m.Beam(Limb.Head, At(-0.18f, 0.22f, -0.665f), At(0.18f, 0.22f, -0.665f), 0.016f, 0.016f, NightGlow(Silk));
        m.Box(Limb.Head, At(0, 0.19f, -0.665f), At(0.06f, 0.06f, 0.06f), NightGlow(Gold));

        // ---------- Huit pattes : de devant à derrière, avant, bras, aile, arrière ----------
        Limb[][] sides = [[Limb.LegFL, Limb.ArmL, Limb.WingL, Limb.LegBL], [Limb.LegFR, Limb.ArmR, Limb.WingR, Limb.LegBR]];
        var order = new Dictionary<Limb, (int Index, float Side)>();
        for (var s = 0; s < 2; s++)
        for (var i = 0; i < 4; i++)
        {
            var side = s == 0 ? -1f : 1f;
            var limb = sides[s][i];
            order[limb] = (i, side);
            var hip = At(side * 0.15f, 0.39f, Pick(i, -0.25f, -0.15f, -0.05f, 0.03f));
            var knee = At(side * Pick(i, 0.4f, 0.55f, 0.56f, 0.44f), Pick(i, 0.74f, 0.68f, 0.66f, 0.68f), Pick(i, -0.55f, -0.27f, 0.07f, 0.36f));
            var ankle = At(side * Pick(i, 0.55f, 0.79f, 0.81f, 0.62f), 0.3f, Pick(i, -0.76f, -0.37f, 0.18f, 0.6f));
            var foot = At(side * Pick(i, 0.6f, 0.87f, 0.9f, 0.7f), 0.02f, Pick(i, -0.85f, -0.41f, 0.23f, 0.72f));
            m.Pivots[limb] = hip;
            Func<Pixel, Paint> striped = px => px.X % 6 == 4 ? new Paint(Cyan, true) : px.X % 6 is 3 or 5 ? Night : Plum;
            m.Beam(limb, hip, knee, 0.085f, 0.085f, striped);
            m.Box(limb, knee, At(0.11f, 0.11f, 0.11f), down);
            m.Beam(limb, knee, ankle, 0.062f, 0.062f, striped);
            m.Box(limb, ankle, At(0.082f, 0.075f, 0.082f), NightFlat(Rose));
            m.Beam(limb, ankle, foot, 0.042f, 0.042f, NightFlat(Pearl));
            m.Box(limb, foot + At(0, 0.008f, 0), At(0.058f, 0.05f, 0.058f), NightGlow(Cyan));
        }

        return new(Species.AraigneeTisseuse, "Araignée tisse-lumière",
            "Douce tisseuse des grottes. Ses toiles éclairent les passages ; offre-lui une fleur et elle te laisse un fil de soie.", 1.2f, 4f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.17f,
            Moves = (limb, anim, f) =>
            {
                if (order.TryGetValue(limb, out var leg))
                {
                    var (i, side) = leg;
                    switch (anim)
                    {
                        case Anim.Marche or Anim.Fuite:
                            // Quatre pattes avancent pendant que les quatre autres portent.
                            var phase = f * (anim == Anim.Fuite ? 17 : MathF.Tau * 1.5f) + ((i + (side > 0 ? 1 : 0)) % 2) * MathF.PI;
                            return new LimbPose(0, side * MathF.Sin(phase) * 0.22f, side * MathF.Max(0, MathF.Cos(phase)) * 0.22f);
                        case Anim.Sommeil:
                            return new LimbPose(0, 0, side * 0.27f);
                        case Anim.Curieux when i == 0:
                            // Elle lève les pattes avant et fait signe.
                            return new LimbPose(0.45f + MathF.Sin(f * 5 + side) * 0.22f, 0, 0);
                        default:
                            return default(LimbPose);
                    }
                }
                return limb switch
                {
                    Limb.Tail => new LimbPose(anim == Anim.Sommeil ? -0.75f : anim == Anim.Fuite ? -0.5f : MathF.Sin(f * 1.57f) * 0.05f, 0),
                    Limb.Head when anim == Anim.Sommeil => new LimbPose(-0.12f, 0),
                    _ => null,
                };
            },
        };
    }

    // ==================== Feu-follet ====================

    private static CreatureModel FeuFolletModel()
    {
        const int Heart = 0xFFFBE0, Butter = 0xFFE88A, Mint = 0x9CFFD8, Cyan = 0x38E8D0, Blue = 0x4AA8FF, Violet = 0x9B6CFF;
        var m = new Model();

        // Une langue de flamme : claire au cœur, turquoise puis violette à la pointe, et toute en lumière.
        void Flame(Limb limb, Vector3 root, Vector3 tip, Vector3 across, float width, int warmth = 0)
        {
            var along = tip - root;
            var length = along.Length();
            along /= length;
            across = Vector3.Normalize(across - along * Vector3.Dot(across, along));
            float w = width / 2, l = length;
            // Une pointe qui ondule, avec une petite mèche sur le côté.
            Vector2[] outline =
            [
                new(0, -w * 0.55f), new(l * 0.25f, -w), new(l * 0.52f, -w * 0.5f), new(l * 0.78f, -w * 0.45f), new(l, w * 0.25f),
                new(l * 0.72f, w * 0.12f), new(l * 0.56f, w * 0.38f), new(l * 0.7f, w * 0.95f), new(l * 0.36f, w * 0.85f), new(0, w * 0.55f),
            ];
            m.Sheet(limb, root, along, across, outline, (p, edge) =>
            {
                var t = p.X / l + (MathF.Abs(p.Y) / w) * 0.2f - warmth * 0.12f;
                if (edge < 0.02f) return new(t > 0.55f ? Violet : Blue, true);
                return new(t < 0.28f ? Butter : t < 0.46f ? Mint : t < 0.7f ? Cyan : t < 0.9f ? Blue : Violet, true);
            });
        }
        // Une flamme épaisse : deux voiles croisées.
        void Cross(Limb limb, Vector3 root, Vector3 tip, float width, int warmth = 0)
        {
            Flame(limb, root, tip, Vector3.UnitX, width, warmth);
            Flame(limb, root, tip, Vector3.UnitZ + Vector3.UnitY * 0.02f, width * 0.86f, warmth);
        }

        // ---------- Le cœur : une goutte de lumière, large en bas, sans visage ----------
        m.Pivots[Limb.Body] = At(0, 0.45f, 0);
        m.Box(Limb.Body, At(0, 0.45f, 0), At(0.4f, 0.28f, 0.3f), px =>
        {
            var ring = Math.Min(Math.Min(px.X, px.Columns - 1 - px.X), Math.Min(px.Y, px.Rows - 1 - px.Y));
            return new(ring == 0 ? Mint : ring == 1 ? Butter : Heart, true);
        });
        m.Box(Limb.Body, At(0, 0.63f, 0.01f), At(0.3f, 0.09f, 0.25f), px => new(px.Y == 0 ? Heart : Butter, true));
        m.Box(Limb.Body, At(0, 0.71f, 0.02f), At(0.18f, 0.08f, 0.18f), NightGlow(Butter));
        m.Box(Limb.Body, At(0, 0.27f, 0.01f), At(0.3f, 0.09f, 0.23f), NightGlow(Mint));
        m.Box(Limb.Body, At(0, 0.2f, 0.02f), At(0.17f, 0.06f, 0.16f), NightGlow(Cyan));
        // La grande flamme qui l'enveloppe, comme une capuche, et sa jumelle en arrière.
        Paint Hood(Vector2 p, float edge)
        {
            var r = Vector2.Distance(p * new Vector2(1, 0.8f), new Vector2(0, 0.34f));
            if (edge < 0.03f) return new(Violet, true);
            if (edge < 0.065f) return new(Blue, true);
            return new(r < 0.24f ? Mint : r < 0.36f ? Cyan : Blue, true);
        }
        m.Sheet(Limb.Body, At(0, 0, 0.153f), Vector3.UnitX, Vector3.UnitY,
            [new(-0.1f, 0.16f), new(-0.27f, 0.3f), new(-0.3f, 0.5f), new(-0.42f, 0.72f), new(-0.21f, 0.66f), new(-0.2f, 0.84f), new(-0.06f, 0.82f),
             new(0.08f, 1.12f), new(0.11f, 0.84f), new(0.24f, 0.92f), new(0.22f, 0.66f), new(0.38f, 0.66f), new(0.29f, 0.46f), new(0.27f, 0.28f), new(0.1f, 0.16f)], Hood);
        m.Sheet(Limb.Body, At(0.002f, 0, 0.11f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0.18f), new(0.14f, 0.28f), new(0.18f, 0.46f), new(0.36f, 0.62f), new(0.15f, 0.62f), new(0.22f, 0.86f), new(0.06f, 0.74f), new(0, 0.86f)],
            Hood);

        // ---------- La houppe de flammes ----------
        m.Pivots[Limb.Head] = At(0, 0.66f, 0.02f);
        Cross(Limb.Head, At(0, 0.73f, 0.01f), At(0.05f, 1.2f, 0.12f), 0.24f, 1);
        Flame(Limb.Head, At(-0.07f, 0.69f, -0.02f), At(-0.23f, 0.99f, 0.05f), At(1, 0.4f, 0), 0.15f, 1);
        Flame(Limb.Head, At(0.07f, 0.69f, -0.03f), At(0.2f, 0.93f, 0.02f), At(-1, 0.4f, 0), 0.14f, 1);
        Flame(Limb.Head, At(0, 0.7f, -0.09f), At(-0.04f, 0.93f, -0.15f), Vector3.UnitX, 0.12f, 2);

        // ---------- Deux petites mains et deux collerettes ----------
        foreach (var (arm, wing, side) in ((Limb, Limb, float)[])[(Limb.ArmL, Limb.WingL, -1), (Limb.ArmR, Limb.WingR, 1)])
        {
            m.Pivots[arm] = At(side * 0.2f, 0.38f, -0.05f);
            m.Beam(arm, At(side * 0.2f, 0.38f, -0.06f), At(side * 0.33f, 0.31f, -0.16f), 0.075f, 0.075f, NightGlow(Mint));
            m.Box(arm, At(side * 0.345f, 0.3f, -0.17f), At(0.1f, 0.1f, 0.1f), NightGlow(Butter));
            Flame(arm, At(side * 0.33f, 0.31f, -0.14f), At(side * 0.46f, 0.47f, -0.02f), At(0, 1, 0.2f), 0.11f);

            m.Pivots[wing] = At(side * 0.2f, 0.48f, 0.05f);
            Flame(wing, At(side * 0.24f, 0.48f, 0.08f), At(side * 0.56f, 0.72f, 0.24f), At(-side * 0.6f, 1, 0), 0.19f);
            Flame(wing, At(side * 0.22f, 0.4f, 0.1f), At(side * 0.54f, 0.42f, 0.3f), At(0, 1, 0), 0.14f);
        }

        // ---------- La traîne, en trois tronçons qui ondulent ----------
        Vector3[] tail = [At(0, 0.26f, 0.03f), At(0, 0.12f, 0.19f), At(0, 0.08f, 0.39f), At(0, 0.16f, 0.6f)];
        m.Pivots[Limb.Tail] = tail[0];
        m.Pivots[Limb.Tail2] = tail[1];
        m.Pivots[Limb.Tail3] = tail[2];
        Limb[] parts = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        for (var i = 0; i < 3; i++)
        {
            var thick = 0.17f - i * 0.05f;
            m.Beam(parts[i], tail[i], tail[i + 1], thick, thick, NightGlow(i == 0 ? Mint : i == 1 ? Cyan : Blue));
            foreach (var side in (float[])[-1, 1])
                Flame(parts[i], tail[i], tail[i] + At(side * (0.2f - i * 0.03f), -0.02f, 0.2f), At(1, 0, -side), 0.13f - i * 0.025f, -1 - i);
        }
        Flame(Limb.Tail3, tail[3], At(0, 0.4f, 0.8f), Vector3.UnitY, 0.13f, -3);

        // ---------- Les braises qui tournent autour de lui ----------
        Limb[] embers = [Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR];
        for (var i = 0; i < 4; i++)
        {
            var a = MathF.Tau * i / 4 + 0.6f;
            var at = At(MathF.Cos(a) * 0.6f, Pick(i, 0.3f, 0.68f, 0.44f, 0.86f), MathF.Sin(a) * 0.6f);
            m.Pivots[embers[i]] = At(0, at.Y, 0);
            m.Box(embers[i], at, At(0.075f, 0.075f, 0.075f), NightGlow(i % 2 == 0 ? Butter : Violet));
            Flame(embers[i], at + At(0, 0.02f, 0), at + At(0, 0.17f, 0), At(-MathF.Sin(a), 0, MathF.Cos(a)), 0.08f, i % 2 == 0 ? 1 : -2);
        }

        return new(Species.FeuFollet, "Feu-follet",
            "Petite flamme curieuse qui ne brûle pas. Elle éclaire les grottes et mène parfois vers un souvenir oublié.", 1.4f, 5f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => anim == Anim.Sommeil ? -0.02f + MathF.Sin(f * 1.57f) * 0.015f
                : (anim is Anim.Vol or Anim.Fuite ? 0.7f : 0.4f) + MathF.Sin(f * MathF.PI) * 0.09f,
            Moves = (limb, anim, f) =>
            {
                var fast = anim is Anim.Fuite or Anim.Vol;
                var side = limb is Limb.ArmL or Limb.WingL ? -1 : 1;
                switch (limb)
                {
                    case Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR:
                        return new LimbPose(0, f * MathF.PI / 2 * (anim == Anim.Sommeil ? 1 : fast ? 4 : 2));
                    case Limb.Head:
                        // La houppe vacille, et se couche quand il file.
                        return new LimbPose((fast ? 0.5f : anim == Anim.Sommeil ? 0.25f : 0) - MathF.Abs(MathF.Sin(f * 5)) * 0.09f, 0, MathF.Sin(f * 7) * 0.08f);
                    case Limb.Tail or Limb.Tail2 or Limb.Tail3:
                        var k = limb == Limb.Tail ? 0 : limb == Limb.Tail2 ? 1 : 2;
                        if (anim == Anim.Sommeil) return new LimbPose(k == 0 ? -0.05f : 0.02f, k == 0 ? 0.3f : 0.75f);
                        return new LimbPose((fast && k == 0 ? -0.2f : 0) + MathF.Sin(f * 4 - k) * 0.12f, MathF.Sin(f * (fast ? 9 : 3) - k * 1.1f) * 0.25f);
                    case Limb.WingL or Limb.WingR:
                        return new LimbPose(0, side * (fast ? -0.5f : 0), side * (anim == Anim.Sommeil ? -0.45f : MathF.Sin(f * (fast ? 12 : 4)) * 0.2f));
                    case Limb.ArmL or Limb.ArmR:
                        return anim == Anim.Curieux ? new LimbPose(0.3f + MathF.Sin(f * 6 + side) * 0.35f, 0)
                            : new LimbPose(fast ? -0.6f : MathF.Sin(f * 2 + side) * 0.15f, 0);
                    default:
                        return null;
                }
            },
        };
    }

    // ==================== Tortue-montagne ====================

    private static CreatureModel TortueMontagneModel()
    {
        const int Skin = 0x6FA878, SkinLight = 0x9CCC8C, SkinDark = 0x467A66, Belly = 0xE4DCA8, Shell = 0x2F7270, ShellLight = 0x479A8A,
            ShellDark = 0x204E5C, Seam = 0x7CFFD8, Rock = 0x9088A8, RockLight = 0xB4AECA, RockDark = 0x686088, Moss = 0x6CC46C,
            Leaf = 0x3FA87C, LeafLight = 0x68D09C, Bloom = 0xF698DC, Bark = 0x8A5A48, Water = 0x58D8F8, Foam = 0xE4FCFF,
            Violet = 0xB07CFF, Gold = 0xFFD866, Ink = 0x14182A, Claw = 0xF0E4C4;
        var m = new Model();
        // On dessine au quart, puis on agrandit : huit pixels de texture par bloc.
        const float K = 0.25f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z) * K;
        void Block(Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, Func<Pixel, Paint> paint) =>
            m.Box(limb, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), paint);
        void Bar(Limb limb, Vector3 from, Vector3 to, float width, float height, Func<Pixel, Paint> paint) =>
            m.Beam(limb, from * K, to * K, width * K, height * K, paint);
        // Ce qu'on ne traverse pas : la carapace, la montagne, la tête, la queue et les pattes (en blocs).
        var solids = new List<GiantDeck.Solid>();
        void Hard(Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, Func<Pixel, Paint> paint)
        {
            Block(limb, x0, x1, y0, y1, z0, z1, paint);
            solids.Add(new(limb, new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Quaternion.Identity, new((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2)));
        }
        void HardBar(Limb limb, Vector3 from, Vector3 to, float width, float height, Func<Pixel, Paint> paint)
        {
            Bar(limb, from, to, width, height, paint);
            // Le même tour que « Beam ».
            var d = Vector3.Normalize(to - from);
            solids.Add(new(limb, (from + to) / 2, Quaternion.CreateFromYawPitchRoll(MathF.Atan2(d.X, d.Z), -MathF.Asin(d.Y), 0),
                new(width / 2, height / 2, (to - from).Length() / 2)));
        }

        // La peau ridée, en gros grains.
        Func<Pixel, Paint> Hide(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Belly;
            var n = Pelt.Grain(px.X / 3, (px.Y + px.X / 5) / 3, salt, 8);
            return (px.Y + Pelt.Grain(px.X / 4, 0, salt, 3)) % 6 == 0 ? SkinDark : n == 0 ? SkinLight : n == 1 ? SkinDark : Skin;
        };
        // Les grandes écailles de la carapace, avec des joints qui luisent.
        Func<Pixel, Paint> Plates(int salt, int size) => px =>
        {
            if (px.Face == Face.Bottom) return ShellDark;
            var row = px.Y / size;
            var x = px.X + row % 2 * size / 2;
            int u = x % size, v = px.Y % size;
            if (u == 0 || v == 0) return Pelt.Grain(x / size, row, salt, 3) == 0 ? new Paint(Seam, true) : ShellDark;
            var ring = Math.Min(Math.Min(u - 1, size - 1 - u), Math.Min(v - 1, size - 1 - v));
            return ring == 0 ? ShellLight : ring >= size / 2 - 2 ? Pelt.Tone(ShellLight, 1.15f) : Shell;
        };
        // La pierre en strates, coiffée de mousse.
        Func<Pixel, Paint> Stone(int salt) => px =>
        {
            var n = Pelt.Grain(px.X / 3, px.Y / 2, salt, 9);
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 5, px.Y / 5, salt + 1, 3) > 0 ? (n < 2 ? Leaf : Moss) : RockLight;
            if (px.Y >= px.Rows - 1 - Pelt.Grain(px.X / 2, 0, salt + 2, 4)) return Moss;
            if ((px.Y + Pelt.Grain(px.X / 7, 1, salt, 3)) % 7 == 0) return RockDark;
            return n == 0 ? RockLight : n == 1 ? RockDark : Rock;
        };

        // ---------- La carapace ----------
        m.Pivots[Limb.Body] = V(0, 4, 0);
        Hard(Limb.Body, -4.2f, 4.2f, 2.7f, 3.6f, -5.2f, 5.2f, px => px.Face == Face.Bottom ? px.X % 10 == 0 || px.Y % 14 == 0 ? SkinDark : Belly : px.Y % 4 == 0 ? SkinDark : Belly);
        // Le bord festonné : une ceinture et des plaques tout autour.
        Func<Pixel, Paint> rimPaint = px => px.Y == 0 ? new Paint(Seam, true) : px.X % 8 == 0 ? ShellDark : px.Face == Face.Top ? ShellLight : Shell;
        Hard(Limb.Body, -5.4f, 5.4f, 3.45f, 4.4f, -5.9f, 5.9f, rimPaint);
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 6; i++)
            {
                var z = -5.1f + i * 2.04f;
                Hard(Limb.Body, side * 5.6f - 0.4f, side * 5.6f + 0.4f, 3.2f, 4.25f, z - 0.85f, z + 0.85f, Plates(231, 7));
                // Des lianes et des lanternes qui pendent du bord.
                if (i % 2 == 0)
                {
                    m.Flap(Limb.Body, V(side * 5.85f, 3.3f, z), V(side * 6.0f, 1.7f - i % 4 * 0.2f, z + 0.3f), Vector3.UnitZ, 0.7f * K,
                        (t, s, edge) => MathF.Abs(s) < 0.02f ? Leaf : edge < 0.03f ? LeafLight : Moss);
                    Block(Limb.Body, side * 6.0f - 0.22f, side * 6.0f + 0.22f, 1.5f - i % 4 * 0.2f, 2.0f - i % 4 * 0.2f, z + 0.1f, z + 0.54f, NightGlow(Gold));
                }
            }
            for (var i = 0; i < 4; i++)
                Hard(Limb.Body, side * 1.3f + i % 2 * side * 2.1f - 0.9f, side * 1.3f + i % 2 * side * 2.1f + 0.9f, 3.25f, 4.2f,
                    i < 2 ? -6.35f : 5.55f, i < 2 ? -5.55f : 6.35f, Plates(233, 7));
        }
        Hard(Limb.Body, -5.0f, 5.0f, 4.3f, 5.5f, -5.4f, 5.4f, Plates(235, 14));
        Hard(Limb.Body, -4.2f, 4.2f, 5.4f, 6.5f, -4.6f, 4.6f, Plates(237, 13));
        Hard(Limb.Body, -3.35f, 3.35f, 6.4f, 7.2f, -3.8f, 3.8f, Plates(239, 11));

        // ---------- La montagne ----------
        Hard(Limb.Body, -2.9f, 2.7f, 7.1f, 8.4f, -2.8f, 3.2f, Stone(241));
        Hard(Limb.Body, -2.5f, 1.5f, 8.3f, 9.8f, -2.2f, 2.3f, Stone(243));
        Hard(Limb.Body, -2.1f, 0.6f, 9.7f, 11.1f, -1.3f, 1.8f, Stone(245));
        HardBar(Limb.Body, new(-1.0f, 10.9f, 0.3f), new(-1.35f, 12.4f, 0.7f), 1.5f, 1.5f, Stone(247));
        Bar(Limb.Body, new(-1.3f, 12.2f, 0.65f), new(-1.5f, 13.1f, 0.9f), 0.8f, 0.8f, Stone(249));
        // Des aiguilles de roche penchées.
        Bar(Limb.Body, new(0.6f, 8.2f, 2.2f), new(1.5f, 10.7f, 2.9f), 1.1f, 1.1f, Stone(251));
        Bar(Limb.Body, new(-2.0f, 8.2f, -1.4f), new(-2.9f, 10.2f, -2.1f), 0.9f, 0.9f, Stone(253));
        // Des rochers tombés sur les écailles.
        foreach (var (x, y, z, size) in ((float, float, float, float)[])
                 [(3.6f, 6.6f, 2.6f, 1f), (-3.8f, 6.55f, -2.6f, 0.9f), (-4.4f, 5.6f, 3.6f, 1.1f), (4.3f, 5.55f, -4.3f, 0.8f), (2.4f, 7.3f, -3.2f, 0.7f), (-1.2f, 6.6f, -4.1f, 0.8f)])
            HardBar(Limb.Body, new(x - 0.3f, y, z), new(x + 0.35f, y + 0.25f, z + 0.3f), size, size * 0.8f, Stone(255));
        // Les cristaux du sommet.
        foreach (var (from, to, size, color) in ((Vector3, Vector3, float, int)[])
                 [(new(-1.5f, 12.8f, 0.9f), new(-1.6f, 14.5f, 1.0f), 0.45f, Seam), (new(-1.3f, 12.6f, 0.8f), new(-0.5f, 13.7f, 0.5f), 0.32f, Violet),
                  (new(-1.6f, 12.5f, 0.8f), new(-2.4f, 13.5f, 1.3f), 0.3f, Violet), (new(1.3f, 10.2f, 2.75f), new(2.1f, 11.2f, 3.4f), 0.3f, Seam),
                  (new(-2.7f, 9.8f, -1.95f), new(-3.3f, 10.9f, -2.3f), 0.28f, Violet)])
        {
            Bar(Limb.Body, from, to, size, size, NightGlow(color));
            Bar(Limb.Body, to, to + Vector3.Normalize(to - from) * 0.35f, size * 0.45f, size * 0.45f, NightGlow(Foam));
        }

        // ---------- Les arbres ----------
        Func<Pixel, Paint> Crown(int main, int light, int salt) => px =>
        {
            var n = Pelt.Grain(px.X / 2 + (int)px.Face * 11, px.Y / 2, salt, 9);
            return n == 0 ? new Paint(Gold, true) : n < 3 ? light : n == 3 ? Pelt.Tone(main, 0.75f) : main;
        };
        void Tree(float x, float ground, float z, float tall, int leaves, int light, int salt)
        {
            Bar(Limb.Body, new(x, ground - 0.1f, z), new(x + 0.2f, ground + tall, z + 0.1f), 0.42f, 0.42f, px => px.X % 4 == 0 ? Pelt.Tone(Bark, 0.7f) : Bark);
            var top = ground + tall;
            Block(Limb.Body, x - 0.95f, x + 1.25f, top - 0.3f, top + 0.6f, z - 0.95f, z + 1.1f, Crown(leaves, light, salt));
            Block(Limb.Body, x - 0.45f, x + 0.8f, top + 0.55f, top + 1.2f, z - 0.5f, z + 0.65f, Crown(leaves, light, salt + 1));
            Block(Limb.Body, x + 0.6f, x + 1.6f, top - 0.6f, top + 0.15f, z - 0.3f, z + 0.6f, Crown(leaves, light, salt + 2));
        }
        void Pine(float x, float ground, float z, float size)
        {
            Bar(Limb.Body, new(x, ground - 0.1f, z), new(x, ground + size * 0.7f, z), 0.3f, 0.3f, NightFlat(Bark));
            for (var i = 0; i < 4; i++)
            {
                var w = (0.85f - i * 0.2f) * size;
                var y = ground + (0.5f + i * 0.52f) * size;
                Block(Limb.Body, x - w, x + w, y, y + 0.42f * size, z - w, z + w, px =>
                    px.Face == Face.Top ? Pelt.Grain(px.X, px.Y, 257, 6) == 0 ? new Paint(Seam, true) : LeafLight : px.Y == 0 ? ShellDark : Leaf);
            }
        }
        Tree(3.2f, 7.2f, 0.7f, 1.7f, Bloom, 0xFFC8EC, 261);
        Tree(-3.9f, 6.5f, 1.2f, 1.9f, Leaf, LeafLight, 265);
        Tree(1.1f, 8.4f, 1.0f, 1.3f, Moss, LeafLight, 269);
        Tree(-3.0f, 6.4f, 4.0f, 1.3f, Bloom, 0xFFC8EC, 273);
        // L'avant de la carapace reste dégagé : c'est la place du cavalier.
        Pine(2.4f, 7.2f, -2.9f, 0.9f);
        Pine(-2.4f, 8.4f, 1.4f, 0.85f);
        Pine(3.5f, 6.5f, -1.9f - 1.7f, 1f);
        Pine(1.2f, 7.2f, 3.4f, 1.1f);
        Pine(-0.4f, 9.8f, -1.7f, 0.6f);
        // Des fleurs-lanternes semées sur la carapace.
        for (var i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? -1 : 1, x = side * (3.6f + i % 3 * 0.45f), z = -3.9f + i * 0.37f;
            var ground = MathF.Abs(x) < 4.2f ? 6.5f : 5.5f;
            var tall = 0.3f + i % 4 * 0.14f;
            Block(Limb.Body, x - 0.07f, x + 0.07f, ground - 0.02f, ground + tall, z - 0.07f, z + 0.07f, NightFlat(Leaf));
            Block(Limb.Body, x - 0.2f, x + 0.2f, ground + tall, ground + tall + 0.24f, z - 0.2f, z + 0.2f, NightGlow(i % 3 == 0 ? Bloom : i % 3 == 1 ? Seam : Violet));
        }

        // ---------- La cascade : une source, des marches d'eau, et la grande chute ----------
        Func<Pixel, Paint> water = px =>
        {
            var n = Pelt.Grain(px.X / 2 + (int)px.Face * 7, px.Y / 7, 277, 6);
            return new(n == 0 ? Foam : n == 1 ? 0x8CECFC : n == 2 ? 0x3CB0F0 : Water, true);
        };
        const float W0 = -1.5f, W1 = -0.1f;
        Block(Limb.Body, 1.35f, 1.62f, 8.4f, 9.45f, W0 + 0.15f, W1 - 0.15f, water);
        Block(Limb.Body, 1.2f, 1.75f, 9.35f, 9.65f, W0, W1, Stone(279));
        Block(Limb.Body, 1.62f, 2.8f, 8.38f, 8.55f, W0 + 0.05f, W1 - 0.05f, water);
        Block(Limb.Body, 2.66f, 2.9f, 7.2f, 8.53f, W0 + 0.1f, W1 - 0.1f, water);
        Block(Limb.Body, 2.9f, 3.47f, 7.17f, 7.32f, W0, W1, water);
        Block(Limb.Body, 3.3f, 3.55f, 6.5f, 7.3f, W0 - 0.05f, W1 + 0.05f, water);
        Block(Limb.Body, 3.55f, 4.33f, 6.47f, 6.62f, W0 - 0.1f, W1 + 0.1f, water);
        Block(Limb.Body, 4.14f, 4.4f, 5.5f, 6.6f, W0 - 0.15f, W1 + 0.15f, water);
        Block(Limb.Body, 4.4f, 5.14f, 5.47f, 5.62f, W0 - 0.2f, W1 + 0.2f, water);
        Block(Limb.Body, 4.96f, 5.2f, 4.4f, 5.6f, W0 - 0.25f, W1 + 0.25f, water);
        Block(Limb.Body, 5.2f, 6.14f, 4.37f, 4.52f, W0 - 0.3f, W1 + 0.3f, water);
        // La chute se découpe en filets de plus en plus fins.
        m.Sheet(Limb.Body, V(6.12f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
            [V2(W0 - 0.3f, 4.45f), V2(W1 + 0.3f, 4.45f), V2(W1 + 0.55f, 0.9f), V2(W0 - 0.55f, 0.9f)], (p, edge) =>
            {
                int x = (int)MathF.Floor(p.X / Model.Pixel), y = (int)MathF.Floor(p.Y / Model.Pixel);
                var strand = Pelt.Grain(x, 0, 281, 5);
                if (y < 16 && Pelt.Grain(x, y / 3, 283, 16) > y) return Paint.Empty;
                return new(strand == 0 ? Foam : strand == 1 ? 0x3CB0F0 : Pelt.Grain(x, (y + x * 3) / 6, 285, 5) == 0 ? Foam : Water, true);
            });
        static Vector2 V2(float z, float y) => new Vector2(z, y) * K;
        // L'écume au pied de la chute.
        foreach (var (z, y, size) in ((float, float, float)[])[(-1.9f, 1.1f, 0.5f), (-1.1f, 0.75f, 0.7f), (-0.2f, 1.0f, 0.55f), (0.3f, 0.55f, 0.35f), (-1.6f, 0.4f, 0.3f)])
            Block(Limb.Body, 6.15f - size / 2, 6.15f + size / 2, y - size / 2, y + size / 2, z - size / 2, z + size / 2, NightGlow(Foam));

        // ---------- La tête, vieille et douce ----------
        m.Pivots[Limb.Head] = V(0, 3.9f, -5.3f);
        HardBar(Limb.Head, new(0, 3.8f, -5.2f), new(0, 4.6f, -7.7f), 2.1f, 1.8f, Hide(291));
        Hard(Limb.Head, -1.7f, 1.7f, 3.6f, 6.3f, -10.15f, -7.2f, px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                if (px.Y == 15 && px.X is >= 3 and <= 11) return SkinDark;
                if (px.Y == 8 && px.X is >= 4 and <= 9) return SkinDark;
                if (px.Y == 3) return SkinDark;
                if (px.Y < 3) return Belly;
            }
            if (px.Face == Face.Near)
            {
                if (px.Y is >= 9 and <= 11 && Math.Min(px.X, px.Columns - 1 - px.X) is 1 or 2) return new(Gold, true);
                if (px.Y == 12 && (px.X <= 3 || px.X >= px.Columns - 4)) return Ink;
                if (px.Y < 4) return Belly;
            }
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 4, px.Y / 4, 293, 3) == 0 ? Moss : Hide(295)(px);
            return Hide(295)(px);
        });
        // Le bec, les narines, les sourcils de mousse et la barbe de lianes.
        Block(Limb.Head, -1.0f, 1.0f, 3.8f, 4.9f, -10.9f, -10.1f, px => px.Y == 0 ? SkinDark : px.Face == Face.Near && px.Y == px.Rows - 2 && (px.X == 3 || px.X == px.Columns - 4) ? Ink : Claw);
        Block(Limb.Head, -0.55f, 0.55f, 4.9f, 5.25f, -10.55f, -10.1f, NightFlat(SkinLight));
        foreach (var side in (float[])[-1, 1])
        {
            Bar(Limb.Head, new(side * 1.7f, 5.85f, -9.8f), new(side * 1.82f, 6.15f, -8.2f), 0.5f, 0.45f, px => Pelt.Grain(px.X / 2, px.Y / 2, 297, 3) == 0 ? LeafLight : Moss);
            m.Flap(Limb.Head, V(side * 1.75f, 6.1f, -8.3f), V(side * 2.6f, 6.6f, -6.6f), Vector3.UnitY, 0.8f * K, (t, s, edge) => edge < 0.03f ? LeafLight : Moss);
            m.Flap(Limb.Head, V(side * 0.9f, 3.8f, -9.6f), V(side * 1.15f, 2.2f, -9.1f), Vector3.UnitX, 0.8f * K, (t, s, edge) => t > 0.8f ? new Paint(Seam, true) : edge < 0.03f ? LeafLight : Moss);
        }
        m.Flap(Limb.Head, V(0, 3.75f, -9.8f), V(0, 1.8f, -9.5f), Vector3.UnitX, 1.0f * K, (t, s, edge) => t > 0.82f ? new Paint(Seam, true) : MathF.Abs(s) < 0.03f ? Leaf : Moss);
        // Une petite pousse lumineuse sur le crâne.
        Bar(Limb.Head, new(0, 6.2f, -8.8f), new(0, 7.2f, -8.5f), 0.18f, 0.18f, NightFlat(Leaf));
        Block(Limb.Head, -0.3f, 0.3f, 7.15f, 7.7f, -8.8f, -8.2f, NightGlow(Bloom));

        // ---------- La queue ----------
        m.Pivots[Limb.Tail] = V(0, 3.4f, 5.6f);
        Bar(Limb.Tail, new(0, 3.3f, 5.4f), new(0, 0.9f, 10.2f), 1.1f, 0.9f, Hide(299));
        // De grosses vertèbres de pierre font un escalier, du sol au bord de la carapace.
        foreach (var (top, z) in ((float, float)[])[(3.6f, 6.6f), (2.7f, 7.7f), (1.8f, 8.8f), (0.95f, 9.9f)])
            Hard(Limb.Tail, -1.1f, 1.1f, top - 0.95f, top, z - 0.55f, z + 0.65f, Stone(301));
        m.Flap(Limb.Tail, V(0, 0.9f, 10.3f), V(0, 1.6f, 12f), Vector3.UnitY, 1.2f * K, (t, s, edge) => edge < 0.03f ? new Paint(Seam, true) : Leaf);

        // ---------- Les pattes, comme des piliers ----------
        var frontLeg = (Top: new Vector2(-3.9f, 3.5f), Knee: new Vector2(-3.2f, 2.1f), Ankle: new Vector2(-4.0f, 0.75f));
        var hindLeg = (Top: new Vector2(3.9f, 3.5f), Knee: new Vector2(3.2f, 2.1f), Ankle: new Vector2(4.0f, 0.75f));
        foreach (var limb in FourLegs)
        {
            var (_, side, front) = Foot(limb);
            var (top, knee, ankle) = front ? frontLeg : hindLeg;
            Limb lower = limb - Limb.LegFL + Limb.KneeFL, paw = limb - Limb.LegFL + Limb.PawFL;
            Vector3 P(float x, Vector2 v) => new(side * x, v.Y, v.X);
            m.Pivots[limb] = V(side * 4.2f, top.Y, top.X);
            m.Pivots[lower] = V(side * 5.2f, knee.Y, knee.X);
            m.Pivots[paw] = V(side * 5.25f, ankle.Y, ankle.X);
            HardBar(limb, P(4.0f, top + new Vector2(0, 0.2f)), P(5.2f, knee), 2.1f, 2.2f, Hide(303));
            HardBar(lower, P(5.2f, knee + new Vector2(0, 0.3f)), P(5.25f, ankle), 1.75f, 1.85f, Hide(305));
            Hard(paw, side * 5.25f - 1.1f, side * 5.25f + 1.1f, 0.02f, 1.1f, ankle.X - 1.25f, ankle.X + 1.05f, Hide(307));
            for (var toe = -1; toe <= 1; toe++)
                Block(paw, side * 5.25f + toe * 0.68f - 0.24f, side * 5.25f + toe * 0.68f + 0.24f, 0, 0.55f, ankle.X - 1.75f, ankle.X - 1.2f, NightFlat(Claw));
            // Une plaque de pierre et de mousse sur le genou.
            Hard(lower, side * 6.15f - 0.25f, side * 6.15f + 0.25f, 1.4f, 2.7f, knee.X - 0.7f, knee.X + 0.6f, Stone(309));
        }
        m.Scale(1 / K);

        const float Cycle = 4, Speed = 0.5f;
        float Sway(Anim anim, float f) => anim switch
        {
            Anim.Sommeil => -2.6f + MathF.Sin(f * MathF.PI / 2) * 0.04f,
            Anim.Marche or Anim.Fuite => -0.08f + MathF.Sin(f * MathF.PI) * 0.05f,
            _ => MathF.Sin(f * MathF.PI / 2) * 0.04f,
        };
        return new(Species.TortueMontagne, "Tortue-montagne",
            "Une colline qui marche. Elle dort des jours entiers ; grimpe sur son dos pour cueillir cristaux et fleurs rares.", Speed, 0.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Solids = solids,
            Bob = (anim, f) => Sway(anim, f),
            Moves = (limb, anim, f) =>
            {
                var sleeping = anim == Anim.Sommeil;
                if (limb == Limb.Head)
                    return sleeping ? new LimbPose(-0.22f + MathF.Sin(f * MathF.PI / 2) * 0.01f, 0)
                        : anim == Anim.Curieux ? new LimbPose(0.16f, MathF.Sin(f * MathF.PI / 2) * 0.3f)
                        : new LimbPose(MathF.Sin(f * MathF.PI / 2) * 0.05f, MathF.Sin(f * MathF.PI / 4) * 0.1f);
                if (limb == Limb.Tail) return new LimbPose(sleeping ? 0.3f : 0, MathF.Sin(f * MathF.PI / 2) * 0.04f);
                var (index, part) = limb switch
                {
                    >= Limb.LegFL and <= Limb.LegBR => (limb - Limb.LegFL, 0),
                    >= Limb.KneeFL and <= Limb.KneeBR => (limb - Limb.KneeFL, 1),
                    >= Limb.PawFL and <= Limb.PawBR => (limb - Limb.PawFL, 2),
                    _ => (-1, 0),
                };
                if (index < 0) return null;
                var front = index < 2;
                // Couchée, les pattes s'allongent et les pieds restent à plat.
                if (sleeping) return new LimbPose(part == 1 ? 0 : (front ? 1.5f : -1.5f) * (part == 0 ? 1 : -1), 0);
                if (anim is not (Anim.Marche or Anim.Fuite)) return default(LimbPose);
                // Une patte à la fois, très lentement : le pied posé reste où il est.
                var leg = front ? frontLeg : hindLeg;
                var phase = f / Cycle + index switch { 0 => 0.75f, 1 => 0.25f, 2 => 0f, _ => 0.5f };
                var (back, up) = Gait.Foot(phase, Speed * Gait.Stance * Cycle, 0.55f);
                var (upper, lower) = Gait.Reach(leg.Top, leg.Knee, leg.Ankle, leg.Ankle + new Vector2(back, up - Sway(anim, f)));
                return new LimbPose(part == 0 ? upper : part == 1 ? lower : -(upper + lower), 0);
            },
        };
    }
}
