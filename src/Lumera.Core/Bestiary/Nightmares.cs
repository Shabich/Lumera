using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Bestiaire — les cauchemars : six monstres de la nuit. Ici, seulement les modèles et les gestes.
/// Pour chacun, « Curieux » est le geste d'attaque.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel[] NightmareBeasts() =>
        [SongecreuxModel(), ChuchoteurModel(), PantinModel(), MangeRevesModel(), BrameNuitModel(), MainRampanteModel()];

    /// <summary>Une matière en mèches : des traits de quelques pixels, clairs ou sombres.</summary>
    private static Func<Pixel, Paint> RevePeau(int main, int light, int dark, int salt, int longueur = 4) => px =>
    {
        var g = Pelt.Grain((px.X + (int)px.Face * 23 + Pelt.Grain(px.Y, 0, salt, 3)) / longueur, px.Y / 2, salt, 9);
        return g == 0 ? light : g is 1 or 2 ? dark : main;
    };

    /// <summary>Monte vite puis redescend : une secousse entre « from » et « to ».</summary>
    private static float ReveBosse(float t, float from, float peak, float to) => BossDoux(t, from, peak) - BossDoux(t, peak, to);

    // ==================== Songecreux ====================

    private static CreatureModel SongecreuxModel()
    {
        const int Ash = 0x6A678C, Pale = 0x9C98BC, Shade = 0x454264, Ink = 0x211E34, Rag = 0x34304E, RagEdge = 0x6C6494;
        var m = new Model { Dot = 1f / 28 };
        var skin = RevePeau(Ash, Pale, Shade, 401, 5);
        var limb_ = RevePeau(Ash, Pale, Shade, 402, 6);

        // ---------- Le buste, voûté ----------
        m.Pivots[Limb.Body] = At(0, 1.28f, 0.1f);
        m.Beam(Limb.Body, At(0, 1.22f, 0.1f), At(0, 1.4f, 0.12f), 0.29f, 0.19f, skin);
        m.Beam(Limb.Body, At(0, 1.36f, 0.12f), At(0, 1.74f, 0.15f), 0.17f, 0.14f, skin);
        // La cage, creuse : des côtes qui saillent.
        m.Beam(Limb.Body, At(0, 1.68f, 0.16f), At(0, 2.16f, -0.06f), 0.34f, 0.22f, skin);
        for (var i = 0; i < 4; i++)
        {
            var c = Vector3.Lerp(At(0, 1.74f, 0.13f), At(0, 2.04f, -0.01f), i / 3f);
            foreach (var side in (float[])[-1, 1])
            {
                m.Beam(Limb.Body, c + At(side * 0.19f, 0.02f, -0.03f), c + At(side * 0.025f, -0.05f, -0.135f), 0.028f, 0.028f, Flat(Pale));
                m.Beam(Limb.Body, c + At(side * 0.19f, 0.02f, -0.03f), c + At(side * 0.14f, 0.03f, 0.12f), 0.028f, 0.028f, Flat(Shade));
            }
        }
        // L'échine.
        for (var i = 0; i < 6; i++)
            m.Box(Limb.Body, Vector3.Lerp(At(0, 1.5f, 0.22f), At(0, 2.16f, 0.06f), i / 5f), At(0.06f, 0.055f, 0.07f), Flat(Pale));
        m.Beam(Limb.Body, At(-0.28f, 2.13f, -0.03f), At(0.28f, 2.13f, -0.03f), 0.13f, 0.12f, skin);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Body, At(side * 0.27f, 2.14f, -0.03f), At(0.14f, 0.14f, 0.15f), skin);

        // Des lambeaux qui pendent des épaules et des hanches.
        Paint Haillon(Vector2 p, float edge) =>
            edge < 0.018f ? RagEdge : p.Y < -0.5f && Pelt.Grain((int)MathF.Floor(p.X * 16), (int)MathF.Floor(p.Y * 9), 403, 9) == 0 ? Paint.Empty
            : MathF.Abs(MathF.IEEERemainder(p.X + p.Y * 0.12f, 0.17f)) < 0.025f ? Ink : Rag;
        m.Sheet(Limb.Body, At(0, 2.16f, 0.1f), Vector3.UnitX, Vector3.Normalize(At(0, 0.97f, -0.24f)),
            [new(-0.27f, 0), new(0.27f, 0), new(0.32f, -0.7f), new(0.22f, -0.55f), new(0.14f, -1.15f), new(0.05f, -0.72f), new(-0.04f, -0.95f), new(-0.14f, -0.6f), new(-0.26f, -1.02f), new(-0.3f, -0.45f)], Haillon);
        foreach (var (z, deep) in ((float, float)[])[(-0.015f, 0.62f), (0.22f, 0.8f)])
            m.Sheet(Limb.Body, At(0, 1.34f, z), Vector3.UnitX, Vector3.UnitY,
                [new(-0.16f, 0), new(0.16f, 0), new(0.19f, -deep * 0.6f), new(0.1f, -deep * 0.4f), new(0.06f, -deep), new(-0.01f, -deep * 0.45f), new(-0.1f, -deep * 0.82f), new(-0.13f, -deep * 0.35f), new(-0.19f, -deep * 0.55f)], Haillon);

        // ---------- La tête, sans visage ----------
        m.Pivots[Limb.Head] = At(0, 2.17f, -0.07f);
        m.Beam(Limb.Head, At(0, 2.13f, -0.05f), At(0, 2.36f, -0.24f), 0.09f, 0.09f, limb_);
        Func<Pixel, Paint> visage = px =>
        {
            if (px.Face != Face.Near) return Pelt.Grain(px.X / 3, px.Y / 3 + (int)px.Face * 7, 404, 7) == 0 ? Ash : Pale;
            // Là où seraient les traits : seulement un creux d'ombre.
            var dx = (px.X - (px.Columns - 1) / 2f) / (px.Columns * 0.42f);
            var dy = (px.Y - (px.Rows - 1) * 0.55f) / (px.Rows * 0.4f);
            var d = dx * dx + dy * dy;
            return d < 0.55f ? Pelt.Mix(Pale, Shade, 0.45f * (1 - d / 0.55f)) : Pale;
        };
        m.Box(Limb.Head, At(0, 2.45f, -0.27f), At(0.25f, 0.36f, 0.25f), visage);
        m.Box(Limb.Head, At(0, 2.64f, -0.255f), At(0.19f, 0.05f, 0.19f), Flat(Pale));
        m.Box(Limb.Head, At(0, 2.45f, -0.25f), At(0.29f, 0.24f, 0.17f), px => px.Face == Face.Near ? visage(px) : Pale);
        m.Box(Limb.Head, At(0, 2.265f, -0.28f), At(0.15f, 0.05f, 0.17f), Flat(Ash));

        // ---------- Les jambes ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb hipL = side < 0 ? Limb.LegFL : Limb.LegFR, knee = side < 0 ? Limb.KneeFL : Limb.KneeFR;
            var hip = At(side * 0.12f, 1.28f, 0.1f);
            var k = At(side * 0.16f, 0.68f, -0.04f);
            var ankle = At(side * 0.17f, 0.09f, 0.08f);
            m.Pivots[hipL] = hip;
            m.Pivots[knee] = k;
            m.Beam(hipL, hip, k, 0.11f, 0.11f, limb_);
            m.Box(knee, k, At(0.11f, 0.11f, 0.12f), Flat(Ash));
            m.Beam(knee, k, ankle, 0.08f, 0.08f, limb_);
            m.Beam(knee, ankle + At(0, -0.02f, 0.02f), At(side * 0.18f, 0.035f, -0.2f), 0.09f, 0.065f, Flat(Shade));
        }

        // ---------- Les longs bras qui traînent ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb arm = side < 0 ? Limb.WingL : Limb.WingR, fore = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            var shoulder = At(side * 0.29f, 2.13f, -0.03f);
            var elbow = At(side * 0.43f, 1.32f, 0.07f);
            var wrist = At(side * 0.49f, 0.46f, -0.08f);
            m.Pivots[arm] = shoulder;
            m.Pivots[fore] = elbow;
            m.Beam(arm, shoulder, elbow, 0.085f, 0.085f, limb_);
            m.Box(fore, elbow, At(0.1f, 0.1f, 0.1f), Flat(Ash));
            m.Beam(fore, elbow, wrist, 0.07f, 0.07f, limb_);
            var palm = At(side * 0.5f, 0.33f, -0.13f);
            m.Beam(fore, wrist, palm, 0.13f, 0.07f, Flat(Shade));
            // Quatre doigts interminables, dont le bout frôle le sol.
            for (var i = 0; i < 4; i++)
            {
                var spread = (i - 1.5f) * 0.05f;
                var mid = palm + At(side * spread * 0.9f, -0.17f, -0.09f + MathF.Abs(spread) * 0.3f);
                var tip = At(side * (0.5f + spread * 1.9f), 0.018f + (i is 0 or 3 ? 0.04f : 0), -0.36f + MathF.Abs(spread));
                m.Beam(fore, palm + At(side * spread * 0.6f, 0.02f, 0), mid, 0.033f, 0.033f, Flat(Ash));
                m.Beam(fore, mid, tip, 0.024f, 0.024f, px => px.Along > 0.6f ? Ink : Shade);
            }
        }

        return new(Species.Songecreux, "Songecreux",
            "Silhouette sans visage qui traîne ses bras dans les rêves oubliés. Elle avance lentement et ne s'arrête jamais.", 1.2f, 3f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = 0,
            Bob = (anim, f) => 0,
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.WingL or Limb.WingTipL or Limb.LegFL or Limb.KneeFL ? -1f : 1f;
                var left = side < 0 ? 0 : MathF.PI;
                // Le coup : les bras montent lentement, restent suspendus, puis s'abattent.
                var t = f * 0.6f % 1;
                var up = BossDoux(t, 0, 0.48f);
                var down = BossDoux(t, 0.62f, 0.72f);
                var back = BossDoux(t, 0.84f, 1);
                var raise = up * (1 - down);
                var hit = down * (1 - back);
                var rate = anim == Anim.Fuite ? 6.5f : 2.6f;
                switch (limb)
                {
                    case Limb.Head:
                        return anim switch
                        {
                            Anim.Curieux => new(raise * 0.25f - hit * 0.45f, 0, raise * 0.45f),
                            Anim.Marche => new(MathF.Sin(f * rate * 2) * 0.04f - 0.05f, MathF.Sin(f * 0.7f) * 0.15f, MathF.Sin(f * rate) * 0.08f),
                            Anim.Fuite => new(-0.3f, 0, MathF.Sin(f * 17) * 0.09f),
                            Anim.Sommeil => new(-0.8f, 0, 0.2f),
                            // La tête se penche, lentement, comme si elle écoutait.
                            _ => new(MathF.Sin(f * 0.8f) * 0.05f, MathF.Sin(f * 0.37f) * 0.2f, MathF.Sin(f * 0.55f) * 0.3f),
                        };
                    case Limb.WingL or Limb.WingR:
                        return anim switch
                        {
                            Anim.Curieux => new(raise * 2.6f + hit * 0.85f, 0, side * (raise * 0.3f - hit * 0.08f)),
                            Anim.Marche => new(-0.16f + MathF.Sin(f * rate + left) * 0.12f, 0, side * 0.02f),
                            Anim.Fuite => new(-0.75f + MathF.Sin(f * rate + left) * 0.2f, 0, side * 0.12f),
                            Anim.Sommeil => new(0, 0, side * 0.02f),
                            _ => new(MathF.Sin(f * 0.9f + left) * 0.04f, 0, side * (0.02f + MathF.Sin(f * 1.3f) * 0.015f)),
                        };
                    case Limb.WingTipL or Limb.WingTipR:
                        return anim switch
                        {
                            Anim.Curieux => new(raise * 0.35f + hit * 0.5f, 0),
                            Anim.Marche => new(-0.1f + MathF.Max(0, MathF.Sin(f * rate + left - 0.8f)) * 0.1f, 0),
                            Anim.Fuite => new(-0.15f, 0),
                            _ => new(MathF.Max(0, MathF.Sin(f * 1.1f + left)) * 0.03f, 0),
                        };
                    case Limb.LegFL or Limb.LegFR:
                        return anim switch
                        {
                            Anim.Marche => new(MathF.Sin(f * rate + left) * 0.32f, 0),
                            Anim.Fuite => new(MathF.Sin(f * rate + left) * 0.7f, 0),
                            Anim.Curieux => new(side < 0 ? hit * 0.3f : -hit * 0.18f, 0),
                            _ => default(LimbPose),
                        };
                    case Limb.KneeFL or Limb.KneeFR:
                        return anim switch
                        {
                            Anim.Marche => new(-MathF.Max(0, MathF.Cos(f * rate + left)) * 0.5f, 0),
                            Anim.Fuite => new(-MathF.Max(0, MathF.Cos(f * rate + left)) * 1.1f, 0),
                            Anim.Curieux => new(-hit * 0.15f, 0),
                            _ => default(LimbPose),
                        };
                    default: return default(LimbPose);
                }
            },
        };
    }

    // ==================== Chuchoteur ====================

    private static CreatureModel ChuchoteurModel()
    {
        const int Black = 0x231E36, Deep = 0x141022, Fold = 0x3A3158, Rim = 0x6E5E9C, Void = 0x05040B, Eye = 0xE6E2FF;
        var m = new Model { Dot = 1f / 24 };
        var cloth = RevePeau(Black, Fold, Deep, 411, 6);

        // Un pan de voile : des plis, un ourlet plus clair et quelques accrocs.
        Func<Vector2, float, Paint> Voile(int salt, int main = Black) => (p, edge) =>
        {
            if (edge < 0.03f) return Rim;
            if (p.Y < -0.45f && Pelt.Grain((int)MathF.Floor(p.X * 12), (int)MathF.Floor(p.Y * 8), salt, 13) == 0) return Paint.Empty;
            var fold = MathF.IEEERemainder(p.X + MathF.Sin(p.Y * 4) * 0.03f + salt * 0.037f, 0.21f);
            return MathF.Abs(fold) < 0.022f ? Fold : fold is > 0.04f and < 0.085f ? Deep : main;
        };
        // Le bas d'un pan, en pointes inégales.
        static Vector2[] Pan(float top, float bottom, float deep, float lean = 0) =>
        [
            new(-top / 2, 0), new(top / 2, 0), new(bottom / 2 + lean, -deep * 0.82f), new(bottom * 0.28f + lean, -deep * 0.6f),
            new(bottom * 0.14f + lean, -deep), new(-bottom * 0.04f + lean, -deep * 0.66f), new(-bottom * 0.22f + lean, -deep * 0.93f),
            new(-bottom * 0.34f + lean, -deep * 0.62f), new(-bottom / 2 + lean, -deep * 0.86f),
        ];

        // ---------- Le cœur du voile ----------
        m.Pivots[Limb.Body] = At(0, 1.3f, 0);
        m.Beam(Limb.Body, At(0, 1.42f, 0.02f), At(0, 1.02f, 0.08f), 0.34f, 0.26f, cloth);
        m.Beam(Limb.Body, At(0, 1.1f, 0.07f), At(0, 0.74f, 0.14f), 0.22f, 0.17f, cloth);
        m.Beam(Limb.Body, At(-0.25f, 1.42f, 0.02f), At(0.25f, 1.42f, 0.02f), 0.2f, 0.17f, cloth);

        // ---------- La capuche et les trois yeux ----------
        m.Pivots[Limb.Head] = At(0, 1.45f, 0);
        m.Box(Limb.Head, At(0, 1.7f, 0.03f), At(0.36f, 0.42f, 0.24f), px => px.Face == Face.Near ? Void : cloth(px));
        m.Box(Limb.Head, At(0, 1.93f, -0.06f), At(0.42f, 0.09f, 0.34f), px => px.Face == Face.Bottom ? Void : cloth(px));
        m.Beam(Limb.Head, At(0, 1.95f, 0.04f), At(0, 2.08f, 0.26f), 0.19f, 0.11f, cloth);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.205f, 1.7f, -0.06f), At(0.07f, 0.45f, 0.32f), px => px.Face == (side < 0 ? Face.Right : Face.Left) ? Void : cloth(px));
            m.Beam(Limb.Head, At(side * 0.2f, 1.92f, -0.23f), At(side * 0.235f, 1.52f, -0.235f), 0.035f, 0.035f, Flat(Rim));
        }
        m.Beam(Limb.Head, At(-0.2f, 1.945f, -0.235f), At(0.2f, 1.945f, -0.235f), 0.035f, 0.035f, Flat(Rim));
        // Des plis qui retombent de la capuche et l'arrondissent.
        m.Box(Limb.Head, At(0, 1.99f, -0.02f), At(0.3f, 0.06f, 0.26f), cloth);
        foreach (var side in (float[])[-1, 1])
        {
            m.Sheet(Limb.Head, At(side * 0.25f, 1.98f, -0.02f), Vector3.UnitZ, Vector3.Normalize(At(-side * 0.16f, 1, 0)),
                [new(-0.19f, -0.04f), new(0.08f, 0.02f), new(0.24f, -0.2f), new(0.26f, -0.58f), new(0.16f, -0.44f), new(0.08f, -0.72f), new(0, -0.5f), new(-0.16f, -0.56f)],
                Voile(side < 0 ? 424 : 425, Fold));
        }
        // Trois petits yeux pâles, posés de travers.
        foreach (var (x, y, size) in ((float, float, float)[])[(-0.075f, 1.72f, 0.042f), (0.07f, 1.75f, 0.042f), (0.02f, 1.635f, 0.032f)])
            m.Box(Limb.Head, At(x, y, -0.095f), At(size, size, 0.02f), Shine(Eye));
        // La mantille sur les épaules.
        m.Sheet(Limb.Head, At(0, 1.56f, 0.17f), Vector3.UnitX, Vector3.Normalize(At(0, 1, -0.28f)), Pan(0.42f, 0.72f, 0.62f), Voile(412, Fold));

        // ---------- Les pans de devant, qui s'ouvrent pour frapper ----------
        foreach (var side in (float[])[-1, 1])
        {
            var limb = side < 0 ? Limb.LegFL : Limb.LegFR;
            m.Pivots[limb] = At(side * 0.2f, 1.45f, -0.1f);
            m.Sheet(limb, At(side * 0.13f, 1.48f, side < 0 ? -0.13f : -0.142f), Vector3.UnitX, Vector3.Normalize(At(0, 1, -0.08f)),
                Pan(0.24f, 0.33f, side < 0 ? 1.18f : 1.02f, side * 0.02f), Voile(side < 0 ? 413 : 414));
        }

        // ---------- Les côtés, comme des manches sans bras ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb arm = side < 0 ? Limb.WingL : Limb.WingR, fore = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            var shoulder = At(side * 0.22f, 1.45f, 0.02f);
            var elbow = At(side * 0.46f, 1.22f, 0.02f);
            var end = At(side * 0.66f, 0.95f, -0.02f);
            m.Pivots[arm] = shoulder;
            m.Pivots[fore] = elbow;
            m.Beam(arm, shoulder, elbow, 0.11f, 0.11f, cloth);
            m.Beam(fore, elbow, end, 0.07f, 0.07f, cloth);
            var along = Vector3.Normalize(elbow - shoulder);
            var up = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, along)) * (along.X < 0 ? -1 : 1);
            var reach = (elbow - shoulder).Length();
            m.Sheet(arm, shoulder, along, up,
                [new(0, 0.03f), new(reach + 0.02f, 0.02f), new(reach + 0.03f, -0.62f), new(reach * 0.7f, -0.4f), new(reach * 0.45f, -0.82f), new(reach * 0.2f, -0.5f), new(0, -0.7f)],
                Voile(side < 0 ? 415 : 416));
            along = Vector3.Normalize(end - elbow);
            up = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, along)) * (along.X < 0 ? -1 : 1);
            reach = (end - elbow).Length();
            m.Sheet(fore, elbow, along, up,
                [new(-0.02f, 0.02f), new(reach, 0), new(reach + 0.16f, -0.12f), new(reach * 0.9f, -0.2f), new(reach, -0.55f), new(reach * 0.55f, -0.3f), new(reach * 0.3f, -0.6f), new(-0.02f, -0.5f)],
                Voile(side < 0 ? 417 : 418));
            // Le profil du voile.
            m.Sheet(Limb.Body, At(side * 0.19f, 1.46f, 0.04f), Vector3.UnitZ, Vector3.UnitY,
                Pan(0.24f, 0.42f, side < 0 ? 0.95f : 1.1f, 0.06f), Voile(side < 0 ? 419 : 420));
        }

        // ---------- La traîne ----------
        Vector3[] train = [At(0, 1.45f, 0.14f), At(0, 1.02f, 0.3f), At(0, 0.68f, 0.5f), At(0, 0.44f, 0.82f)];
        float[] wide = [0.5f, 0.44f, 0.34f, 0.16f];
        Limb[] parts = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[parts[i]] = train[i];
            var d = train[i] - train[i + 1];
            var length = d.Length();
            float a = wide[i] / 2, b = wide[i + 1] / 2;
            m.Sheet(parts[i], train[i], Vector3.UnitX, d / length,
                i < 2
                    ? [new(-a, 0.03f), new(a, 0.03f), new(b + 0.06f, -length - 0.14f), new(b * 0.4f, -length + 0.02f), new(0, -length - 0.1f), new(-b * 0.5f, -length + 0.02f), new(-b - 0.07f, -length - 0.18f)]
                    : [new(-a, 0.03f), new(a, 0.03f), new(b, -length), new(b * 0.3f, -length * 0.6f), new(0, -length - 0.2f), new(-b * 0.5f, -length * 0.65f), new(-b - 0.03f, -length - 0.08f)],
                Voile(421 + i));
            // La même traîne vue de côté, pour qu'elle garde du corps.
            var down = -d / length;
            var rise = Vector3.Normalize(Vector3.Cross(down, Vector3.UnitX));
            if (rise.Y < 0) rise = -rise;
            float h = a * 0.55f, k = b * 0.55f;
            m.Sheet(parts[i], train[i], down, rise,
                [new(-0.03f, h), new(length, k), new(length + 0.08f, 0), new(length * 0.75f, -k * 0.3f), new(length + 0.02f, -k - 0.08f), new(length * 0.55f, -h * 0.6f), new(length * 0.35f, -h - 0.08f), new(-0.03f, -h * 0.7f)],
                Voile(426 + i));
        }

        // ---------- Les longs doigts d'ombre, cachés tant qu'il n'attaque pas ----------
        foreach (var side in (float[])[-1, 1])
        {
            var limb = side < 0 ? Limb.ArmL : Limb.ArmR;
            var root = At(side * 0.14f, 1.3f, -0.08f);
            var wrist = At(side * 0.26f, 1.22f, -0.55f);
            m.Pivots[limb] = root;
            m.Beam(limb, root, wrist, 0.065f, 0.065f, cloth);
            for (var i = 0; i < 3; i++)
            {
                var knuckle = wrist + At(side * (i - 1) * 0.09f, (i == 1 ? 0.08f : 0.03f), -0.18f);
                m.Beam(limb, wrist, knuckle, 0.035f, 0.035f, Flat(Fold));
                m.Beam(limb, knuckle, knuckle + At(side * (i - 1) * 0.03f, -0.13f, -0.16f), 0.025f, 0.025f, px => px.Along > 0.55f ? new Paint(Eye, true) : (Paint)Rim);
            }
        }

        return new(Species.Chuchoteur, "Chuchoteur",
            "Un drap de nuit qui flotte et murmure à l'oreille des dormeurs. On ne voit de lui que trois yeux pâles.", 2f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            Shows = (limb, anim) => anim == Anim.Curieux || limb is not (Limb.ArmL or Limb.ArmR),
            // Il flotte toujours ; endormi, il s'affaisse presque au sol.
            Bob = (anim, f) => anim switch
            {
                Anim.Sommeil => -0.2f + MathF.Sin(f * 1.1f) * 0.02f,
                Anim.Curieux => 0.08f + MathF.Sin(f * 4) * 0.05f,
                Anim.Vol => 0.25f + MathF.Sin(f * 2.4f) * 0.12f,
                _ => 0.06f + MathF.Sin(f * 1.7f) * 0.07f,
            },
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.WingL or Limb.WingTipL or Limb.LegFL or Limb.ArmL ? -1f : 1f;
                var (rate, trail) = anim switch
                {
                    Anim.Fuite => (9f, 0.75f), Anim.Vol => (5f, 0.45f), Anim.Marche => (3.5f, 0.25f), Anim.Sommeil => (1f, 0f), Anim.Curieux => (6f, 0.1f), _ => (2f, 0f),
                };
                // La frappe : le voile s'ouvre grand, puis les doigts d'ombre jaillissent.
                var t = f * 0.8f % 1;
                var open = BossDoux(t, 0, 0.4f) * (1 - BossDoux(t, 0.8f, 1));
                var strike = BossDoux(t, 0.45f, 0.56f) * (1 - BossDoux(t, 0.72f, 0.95f));
                switch (limb)
                {
                    case Limb.Head:
                        return anim == Anim.Curieux
                            ? new(-strike * 0.4f + open * 0.1f, 0, MathF.Sin(f * 13) * 0.05f * open)
                            : new(anim == Anim.Fuite ? -0.25f : anim == Anim.Sommeil ? -0.5f : MathF.Sin(f * 0.9f) * 0.06f,
                                MathF.Sin(f * 0.6f) * 0.25f * (trail == 0 ? 1 : 0.2f), MathF.Sin(f * 0.8f) * 0.12f);
                    case Limb.WingL or Limb.WingR:
                        return anim == Anim.Curieux
                            ? new(0, side * open * 0.35f, side * (open * 0.95f - strike * 0.2f))
                            : new(0, side * -trail * 0.6f, side * (MathF.Sin(f * rate) * (anim == Anim.Vol ? 0.32f : 0.1f) + (anim == Anim.Vol ? 0.3f : 0)));
                    case Limb.WingTipL or Limb.WingTipR:
                        return anim == Anim.Curieux
                            ? new(0, side * open * 0.3f, side * (open * 0.45f + MathF.Sin(f * 11) * 0.06f))
                            : new(0, side * -trail * 0.4f, side * MathF.Sin(f * rate - 1.1f) * (anim == Anim.Vol ? 0.35f : 0.14f));
                    case Limb.LegFL or Limb.LegFR:
                        return anim == Anim.Curieux
                            ? new(0, side * -open * 0.5f, side * open * 0.55f)
                            : new(-trail * 0.55f + MathF.Sin(f * rate + side) * 0.07f, 0, side * MathF.Max(0, MathF.Sin(f * rate * 0.7f + side)) * 0.06f);
                    // La traîne : un pitch négatif la soulève derrière.
                    case Limb.Tail or Limb.Tail2 or Limb.Tail3:
                        var k = limb == Limb.Tail ? 0 : limb - Limb.Tail2 + 1;
                        return new(-trail * (k == 0 ? 0.45f : 0.2f) + MathF.Sin(f * rate - k * 1.2f) * (0.06f + k * 0.05f),
                            MathF.Sin(f * rate * 0.55f - k) * 0.08f);
                    case Limb.ArmL or Limb.ArmR:
                        return new(open * 0.35f - strike * 0.45f, side * (strike * 0.25f - (1 - strike) * 0.5f));
                    default: return default(LimbPose);
                }
            },
        };
    }

    // ==================== Pantin ====================

    private static CreatureModel PantinModel()
    {
        const int Wood = 0xA87A50, Light = 0xCFA06A, Dark = 0x74503A, Crack = 0x281812, Peg = 0x48302A, Thread = 0x948CB8, Violet = 0x9B6CFF;
        var m = new Model { Dot = 1f / 28 };
        // Du bois : des veines dans le sens de la pièce, et des nœuds.
        Func<Pixel, Paint> Bois(int salt) => px =>
        {
            var line = Pelt.Grain(0, px.Y + (int)px.Face * 19, salt, 6);
            if (Pelt.Grain(px.X / 2, px.Y / 2 + (int)px.Face * 11, salt + 1, 41) == 0) return Dark;
            if (px.Along > 0.93f || px.Along < 0.07f) return Dark;
            var broken = Pelt.Grain(px.X / 7, px.Y + (int)px.Face * 5, salt + 2, 3) == 0;
            return line == 0 && !broken ? Light : line == 1 && !broken ? Dark : Wood;
        };
        void Cheville(Limb limb, Vector3 at, float size) =>
            m.Box(limb, at, new Vector3(size), px => px.Face is Face.Left or Face.Right && px.X == px.Columns / 2 && px.Y == px.Rows / 2 ? Light : Peg);
        // Des éclats de bois à une cassure.
        void Echardes(Limb limb, Vector3 at, Vector3 way, float spread)
        {
            for (var i = 0; i < 4; i++)
            {
                var off = At(((i & 1) * 2 - 1) * spread, 0, ((i & 2) - 1) * spread);
                m.Beam(limb, at + off, at + off * 1.3f + way * (0.45f + i * 0.22f), 0.022f, 0.022f, Flat(i % 2 == 0 ? Light : Wood));
            }
        }
        void Fil(Limb limb, Vector3 a, Vector3 b) => m.Beam(limb, a, b, 0.009f, 0.009f, px => new Paint(Thread, true));

        // ---------- Le buste, fendu ----------
        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Box(Limb.Body, At(0, 0.9f, 0), At(0.32f, 0.16f, 0.2f), Bois(431));
        m.Beam(Limb.Body, At(0, 0.96f, 0), At(0, 1.1f, 0), 0.1f, 0.1f, Flat(Peg));
        m.Box(Limb.Body, At(0, 1.27f, 0), At(0.42f, 0.36f, 0.24f), px =>
        {
            if (px.Face == Face.Near)
            {
                // Une fente en dents de scie, et un cœur vide où reste une lueur.
                var mid = px.Columns * 0.62f + ((px.Y / 2) % 2 == 0 ? -1 : 1) - px.Y * 0.18f;
                var width = px.Y is > 2 and < 8 ? 1.9f : 0.6f;
                if (MathF.Abs(px.X - mid) < width)
                    return px.Y is 4 or 5 && MathF.Abs(px.X - mid) < 1 ? new Paint(Violet, true) : Crack;
            }
            return Bois(432)(px);
        });
        m.Box(Limb.Body, At(0, 1.465f, 0), At(0.34f, 0.05f, 0.2f), Flat(Dark));
        // Les fils des épaules montent tout droit ; l'un d'eux est rompu.
        Fil(Limb.Body, At(-0.17f, 1.47f, 0.06f), At(-0.19f, 3.35f, 0.08f));
        Fil(Limb.Body, At(0.17f, 1.47f, 0.06f), At(0.18f, 2.0f, 0.07f));
        Fil(Limb.Body, At(0.18f, 2.0f, 0.07f), At(0.27f, 1.78f, 0.12f));
        Fil(Limb.Body, At(0.2f, 3.35f, 0.04f), At(0.19f, 2.42f, 0.05f));

        // ---------- La tête, penchée, à moitié brisée ----------
        m.Pivots[Limb.Head] = At(0, 1.5f, 0);
        m.Beam(Limb.Head, At(0, 1.45f, 0), At(0, 1.58f, -0.01f), 0.07f, 0.07f, Flat(Peg));
        m.Box(Limb.Head, At(0, 1.75f, -0.02f), At(0.3f, 0.34f, 0.27f), px =>
        {
            if (px.Face == Face.Near)
            {
                var u = px.X - px.Columns / 2;
                // Le côté manquant du visage.
                if (u + (px.Y - px.Rows / 2) / 2 > 1 && px.Y > px.Rows / 3)
                    return u > 1 && px.Y == px.Rows / 2 + 1 && u < 4 ? new Paint(Violet, true) : Crack;
                // Une paupière fendue, fine, et une bouche cousue d'un trait.
                if (px.Y == px.Rows / 2 + 1 && u is >= -4 and <= -2) return Crack;
                if (px.Y == 2 && u is >= -3 and <= 2) return Crack;
                if (u == -3 && px.Y is > 2 and < 5) return Dark;
            }
            return Bois(433)(px);
        });
        m.Box(Limb.Head, At(-0.02f, 1.935f, -0.02f), At(0.22f, 0.04f, 0.2f), Flat(Dark));
        Echardes(Limb.Head, At(0.09f, 1.91f, -0.11f), At(0.03f, 0.09f, 0), 0.025f);
        // Le fil de la tête tient à la nuque.
        Fil(Limb.Body, At(-0.02f, 1.47f, 0.1f), At(-0.04f, 3.45f, 0.17f));

        // ---------- Les jambes ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb hipL = side < 0 ? Limb.LegFL : Limb.LegFR, knee = side < 0 ? Limb.KneeFL : Limb.KneeFR;
            var hip = At(side * 0.11f, 0.85f, 0);
            var k = At(side * 0.14f, 0.46f, -0.04f);
            var ankle = At(side * 0.15f, 0.09f, 0.01f);
            m.Pivots[hipL] = hip;
            m.Pivots[knee] = k;
            Cheville(hipL, hip, 0.11f);
            m.Beam(hipL, hip, k + At(0, 0.04f, 0), 0.11f, 0.11f, Bois(434));
            Cheville(knee, k, 0.11f);
            m.Beam(knee, k + At(0, -0.03f, 0), ankle, 0.095f, 0.095f, Bois(435));
            m.Box(knee, At(side * 0.15f, 0.045f, side < 0 ? -0.05f : -0.01f), At(0.13f, 0.09f, side < 0 ? 0.21f : 0.13f), Bois(436));
            // Le pied droit est cassé net.
            if (side > 0) Echardes(knee, At(0.15f, 0.045f, -0.075f), At(0.01f, 0, -0.09f), 0.022f);
            // Aux genoux, il ne reste que des bouts de fil cassés.
            Fil(knee, k + At(side * 0.05f, 0.02f, -0.05f), k + At(side * 0.13f, -0.16f, -0.08f));
        }

        // ---------- Les bras, et leurs fils qui montent dans le vide ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb arm = side < 0 ? Limb.WingL : Limb.WingR, fore = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            var shoulder = At(side * 0.28f, 1.4f, 0);
            var elbow = At(side * 0.38f, 1.0f, 0.03f);
            var hand = At(side * 0.43f, 0.6f, -0.05f);
            m.Pivots[arm] = shoulder;
            m.Pivots[fore] = elbow;
            Cheville(arm, shoulder, 0.12f);
            m.Beam(arm, shoulder, Vector3.Lerp(shoulder, elbow, 0.92f), 0.095f, 0.095f, Bois(437));
            Cheville(fore, elbow, 0.095f);
            if (side < 0)
                m.Beam(fore, elbow, hand, 0.085f, 0.085f, Bois(438));
            else
            {
                // L'avant-bras droit est brisé : deux morceaux qui ne tiennent plus que par un fil.
                var a = Vector3.Lerp(elbow, hand, 0.34f);
                var b = Vector3.Lerp(elbow, hand, 0.66f) + At(0.035f, -0.01f, 0);
                m.Beam(fore, elbow, a, 0.085f, 0.085f, Bois(438));
                Echardes(fore, a, (hand - elbow) * 0.14f, 0.02f);
                m.Beam(fore, b, hand, 0.085f, 0.085f, Bois(439));
                Echardes(fore, b, (elbow - hand) * 0.12f, 0.02f);
                Fil(fore, a, b);
            }
            m.Box(fore, hand + At(0, -0.05f, -0.01f), At(0.07f, 0.11f, 0.1f), Bois(440));
            for (var i = -1; i <= 1; i++)
                m.Beam(fore, hand + At(i * 0.022f, -0.08f, -0.03f), hand + At(i * 0.038f, -0.2f, -0.06f - MathF.Abs(i) * -0.02f), 0.022f, 0.022f, Flat(i == 0 ? Light : Dark));

            // Le fil de la main : deux segments qui se plient quand le bras remonte.
            Limb high = side < 0 ? Limb.LegBL : Limb.LegBR, low = side < 0 ? Limb.KneeBL : Limb.KneeBR;
            var top = At(side * 0.43f, 3.35f, -0.02f);
            var knot = At(side * 0.43f, 1.97f, 0.05f);
            m.Pivots[high] = top;
            m.Pivots[low] = knot;
            Fil(high, top, knot);
            Fil(low, knot, hand);
        }

        // Des gestes saccadés : la marionnette tient la pose, puis saute à la suivante.
        static float Saccade(float f, float rate)
        {
            var step = f * rate;
            return (MathF.Floor(step) + BossDoux(step - MathF.Floor(step), 0, 0.3f)) / rate;
        }
        // Les angles d'un bras (épaule, coude) : la même formule sert au bras et à son fil.
        static (float Upper, float Lower) Bras(float side, Anim anim, float f)
        {
            var phase = side < 0 ? 0 : MathF.PI;
            switch (anim)
            {
                case Anim.Curieux:
                {
                    // Les fils le hissent bras levés, puis le lâchent : il frappe.
                    var t = Saccade(f + (side < 0 ? 0 : 0.16f), 9) * 0.8f % 1;
                    var up = BossDoux(t, 0.05f, 0.4f);
                    var down = BossDoux(t, 0.55f, 0.66f);
                    var back = BossDoux(t, 0.82f, 1);
                    return (up * (1 - down) * 2.5f + down * (1 - back) * 0.95f, up * (1 - down) * 0.5f + down * (1 - back) * 0.25f);
                }
                case Anim.Marche:
                {
                    var g = Saccade(f, 7);
                    return (0.45f + MathF.Sin(g * 5 + phase) * 0.55f, 0.3f + MathF.Max(0, MathF.Sin(g * 5 + phase)) * 0.6f);
                }
                case Anim.Fuite:
                {
                    var g = Saccade(f, 14);
                    return (MathF.Sin(g * 10 + phase) * 1.2f, 0.7f);
                }
                case Anim.Sommeil:
                    return (0, 0);
                default:
                {
                    // Un bras se lève d'un coup, puis retombe.
                    var g = Saccade(f, 5);
                    var tic = MathF.Max(0, MathF.Sin(g * 1.9f + phase * 0.7f) - 0.55f) * 2;
                    return (tic * 0.6f, tic * 0.9f);
                }
            }
        }

        return new(Species.Pantin, "Pantin",
            "Marionnette brisée d'un rêve abandonné. Ses fils montent dans le vide, et quelque chose les tire encore.", 1.6f, 4f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = 0,
            Bob = (anim, f) => anim switch
            {
                Anim.Marche => MathF.Abs(MathF.Sin(Saccade(f, 7) * 5)) * 0.07f,
                Anim.Fuite => MathF.Abs(MathF.Sin(Saccade(f, 14) * 10)) * 0.13f,
                _ => 0,
            },
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.WingL or Limb.WingTipL or Limb.LegFL or Limb.KneeFL or Limb.LegBL or Limb.KneeBL ? -1f : 1f;
                var phase = side < 0 ? 0 : MathF.PI;
                switch (limb)
                {
                    case Limb.WingL or Limb.WingR: return new(Bras(side, anim, f).Upper, 0);
                    case Limb.WingTipL or Limb.WingTipR: return new(Bras(side, anim, f).Lower, 0);
                    case Limb.LegBL or Limb.LegBR or Limb.KneeBL or Limb.KneeBR:
                    {
                        // Où est la main, de profil (z, y) : le fil la suit.
                        var (a, b) = Bras(side, anim, f);
                        static Vector2 Turn(Vector2 v, float angle) =>
                            new(v.X * MathF.Cos(angle) + v.Y * MathF.Sin(angle), v.Y * MathF.Cos(angle) - v.X * MathF.Sin(angle));
                        Vector2 shoulder = new(0, 1.4f), elbow = new(0.03f, 1.0f), hand = new(-0.05f, 0.6f);
                        var now = shoulder + Turn(elbow - shoulder, a) + Turn(hand - elbow, a + b);
                        var (upper, lower) = Gait.Reach(new(-0.02f, 3.35f), new(0.05f, 1.97f), hand, now);
                        return new(limb is Limb.LegBL or Limb.LegBR ? upper : lower, 0);
                    }
                    case Limb.Head:
                    {
                        var g = Saccade(f, anim == Anim.Curieux ? 9 : 4);
                        return anim switch
                        {
                            Anim.Sommeil => new(-0.6f, 0, 0.5f),
                            Anim.Curieux => new(-0.15f, MathF.Sin(g * 7) * 0.2f, MathF.Sin(g * 11) * 0.45f),
                            Anim.Fuite => new(-0.1f, 0, MathF.Sin(g * 9) * 0.3f),
                            _ => new(MathF.Sin(g * 1.3f) * 0.08f, MathF.Sin(g * 0.9f) * 0.4f, 0.22f + MathF.Sin(g * 1.7f) * 0.2f),
                        };
                    }
                    case Limb.LegFL or Limb.LegFR:
                        return anim switch
                        {
                            Anim.Marche => new(MathF.Sin(Saccade(f, 7) * 5 + phase) * 0.5f, 0),
                            Anim.Fuite => new(MathF.Sin(Saccade(f, 14) * 10 + phase) * 0.9f, 0),
                            Anim.Curieux => new(side < 0 ? 0.25f : -0.15f, 0),
                            _ => default(LimbPose),
                        };
                    case Limb.KneeFL or Limb.KneeFR:
                        return anim switch
                        {
                            Anim.Marche => new(-MathF.Max(0, MathF.Cos(Saccade(f, 7) * 5 + phase)) * 0.9f, 0),
                            Anim.Fuite => new(-MathF.Max(0, MathF.Cos(Saccade(f, 14) * 10 + phase)) * 1.3f, 0),
                            _ => default(LimbPose),
                        };
                    default: return default(LimbPose);
                }
            },
        };
    }

    // ==================== Mange-rêves ====================

    private static CreatureModel MangeRevesModel()
    {
        const int Hide = 0x524062, Light = 0x75608A, Dark = 0x362844, Cloth = 0x8E7A9C, Patch = 0x6A5A8A, Stitch = 0xD8CCE0,
            Down = 0xE8E0F4, Maw = 0x0A0612, Gum = 0x2A1038, Tooth = 0xC8BCD8, Glow = 0x9B6CFF, Eye = 0xE6E2FF, Claw = 0x1E1628;
        var m = new Model { Dot = 1f / 24 };
        var fur = RevePeau(Hide, Light, Dark, 451, 3);

        // Le dos : une toile de coussin, avec sa trame, des pièces cousues et des déchirures.
        Func<Pixel, Paint> coussin = px =>
        {
            if (px.Face == Face.Bottom) return Dark;
            var u = px.X + (int)px.Face * 7;
            if (px.Face == Face.Top)
            {
                if (px.X == px.Columns / 2) return px.Y % 3 == 0 ? Stitch : Dark;
                if (px.Y == px.Rows / 2 && px.X % 3 == 0) return Stitch;
            }
            if (px.X == 0 || px.Y == 0 || px.X == px.Columns - 1 || px.Y == px.Rows - 1) return Patch;
            return (u / 3 + px.Y / 3) % 2 == 0 ? Cloth : Pelt.Tone(Cloth, 0.9f);
        };

        m.Pivots[Limb.Body] = At(0, 0.55f, 0.1f);
        Ball(m, Limb.Body, At(0, 0.6f, 0.2f), At(1.16f, 0.82f, 1.0f), fur);
        m.Box(Limb.Body, At(0, 0.62f, -0.14f), At(0.86f, 0.66f, 0.36f), fur);
        // Le coussin posé sur l'échine, gonflé, aux coins qui rebiquent.
        m.Box(Limb.Body, At(0, 1.02f, 0.27f), At(0.84f, 0.24f, 0.72f), coussin);
        m.Box(Limb.Body, At(0, 1.15f, 0.27f), At(0.62f, 0.09f, 0.52f), coussin);
        foreach (var sx in (float[])[-1, 1])
        foreach (var sz in (float[])[-1, 1])
            m.Beam(Limb.Body, At(sx * 0.38f, 1.08f, 0.27f + sz * 0.32f), At(sx * 0.53f, 1.18f, 0.27f + sz * 0.44f), 0.08f, 0.08f, Flat(Patch));
        // La bourre qui sort des déchirures.
        foreach (var (x, y, z, size) in ((float, float, float, float)[])
                 [(-0.17f, 1.19f, 0.14f, 0.17f), (-0.09f, 1.23f, 0.23f, 0.12f), (-0.25f, 1.18f, 0.24f, 0.1f), (0.3f, 1.14f, 0.45f, 0.14f), (0.37f, 1.11f, 0.36f, 0.09f), (0.43f, 1.0f, 0.05f, 0.11f)])
            Ball(m, Limb.Body, At(x, y, z), new Vector3(size), px => Pelt.Grain(px.X / 2, px.Y / 2 + (int)px.Face, 452, 4) == 0 ? Stitch : Down);
        foreach (var (x, z, lx, lz) in ((float, float, float, float)[])[(-0.2f, 0.12f, -0.14f, -0.12f), (-0.1f, 0.28f, 0.1f, 0.14f), (0.32f, 0.47f, 0.14f, 0.08f), (0.27f, 0.4f, -0.04f, 0.17f)])
            m.Flap(Limb.Body, At(x, 1.2f, z), At(x + lx, 1.34f, z + lz), Vector3.UnitX, 0.1f, (t, s, edge) => edge < 0.018f || MathF.Abs(s) < 0.008f ? Stitch : Down);

        // Des plumes perdues qui flottent au-dessus de lui.
        m.Pivots[Limb.Tail2] = At(0, 1.2f, 0.25f);
        m.Pivots[Limb.Tail] = At(0, 0.62f, 0.66f);
        m.Beam(Limb.Tail, At(0, 0.62f, 0.62f), At(0, 0.5f, 0.86f), 0.13f, 0.13f, fur);
        m.Tuft(Limb.Tail, At(0, 0.51f, 0.83f), At(0, 0.62f, 1.1f), Vector3.UnitX, 0.24f, Dark, Cloth);
        foreach (var (x, y, z) in ((float, float, float)[])[(-0.46f, 1.45f, 0.1f), (0.38f, 1.55f, 0.42f), (0.08f, 1.64f, -0.02f)])
            m.Flap(Limb.Tail2, At(x, y, z), At(x + 0.16f, y + 0.09f, z + 0.05f), Vector3.Normalize(At(0, 0.6f, 1)), 0.11f,
                (t, s, edge) => new Paint(MathF.Abs(s) < 0.012f || edge < 0.012f ? Cloth : Down, true));

        // ---------- La gueule : le haut ----------
        Func<Pixel, Paint> ombre = px => Pelt.Grain(px.X / 3, px.Y / 3, 453, 17) == 0 ? new Paint(Gum, true) : new Paint(Maw, true);
        m.Pivots[Limb.Head] = At(0, 0.62f, -0.24f);
        m.Box(Limb.Head, At(0, 0.8f, -0.5f), At(0.9f, 0.28f, 0.52f), px => px.Face == Face.Bottom ? ombre(px) : fur(px));
        m.Box(Limb.Head, At(0, 0.97f, -0.46f), At(0.66f, 0.1f, 0.4f), fur);
        foreach (var side in (float[])[-1, 1])
        {
            // Deux fentes pâles, à demi closes.
            m.Box(Limb.Head, At(side * 0.23f, 0.87f, -0.765f), At(0.13f, 0.04f, 0.02f), Shine(Eye));
            m.Beam(Limb.Head, At(side * 0.09f, 0.93f, -0.78f), At(side * 0.33f, 0.9f, -0.76f), 0.06f, 0.05f, Flat(Dark));
            // De petites oreilles en coin d'oreiller.
            m.Beam(Limb.Head, At(side * 0.33f, 0.98f, -0.38f), At(side * 0.52f, 1.16f, -0.3f), 0.1f, 0.07f, fur);
            m.Box(Limb.Head, At(side * 0.53f, 1.17f, -0.3f), At(0.05f, 0.05f, 0.05f), Flat(Stitch));
        }
        // Des dents émoussées, inégales.
        for (var i = 0; i < 7; i++)
        {
            var x = -0.39f + i * 0.13f;
            var len = i % 3 == 0 ? 0.13f : i % 3 == 1 ? 0.07f : 0.095f;
            m.Beam(Limb.Head, At(x, 0.67f, -0.725f), At(x + (i % 2 - 0.5f) * 0.02f, 0.67f - len, -0.73f), 0.055f, 0.045f, Flat(Tooth));
        }

        // ---------- Le fond de la gueule ----------
        m.Box(Limb.Body, At(0, 0.52f, -0.34f), At(0.76f, 0.34f, 0.06f), ombre);
        m.Box(Limb.Body, At(0, 0.53f, -0.385f), At(0.14f, 0.1f, 0.03f), Shine(0x3A1C68));
        m.Box(Limb.Body, At(0, 0.53f, -0.405f), At(0.05f, 0.04f, 0.02f), Shine(Glow));

        // Les joues : deux peaux sombres qui ferment la gueule sur les côtés.
        foreach (var side in (float[])[-1, 1])
            m.Sheet(Limb.Body, At(side * 0.405f, 0.53f, -0.24f), -Vector3.UnitZ, Vector3.UnitY,
                [new(-0.05f, 0.2f), new(0.3f, 0.16f), new(0.17f, 0.04f), new(0.13f, -0.05f), new(0.32f, -0.17f), new(-0.05f, -0.2f)],
                (p, edge) => edge < 0.03f ? Dark : Gum);

        // ---------- La mâchoire ----------
        m.Pivots[Limb.ArmL] = At(0, 0.42f, -0.26f);
        m.Box(Limb.ArmL, At(0, 0.29f, -0.52f), At(0.84f, 0.16f, 0.52f), px => px.Face == Face.Top ? ombre(px) : fur(px));
        for (var i = 0; i < 6; i++)
        {
            var x = -0.325f + i * 0.13f;
            var len = i % 3 == 1 ? 0.13f : 0.075f;
            m.Beam(Limb.ArmL, At(x, 0.36f, -0.74f), At(x, 0.36f + len, -0.745f), 0.055f, 0.045f, Flat(Tooth));
        }
        m.Beam(Limb.ArmL, At(0.04f, 0.375f, -0.4f), At(0.08f, 0.39f, -0.68f), 0.18f, 0.03f, Flat(Gum));

        // Des bouffées de rêve aspirées, seulement pendant la bouchée.
        foreach (var (limb, k) in ((Limb, int)[])[(Limb.WingL, 0), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(0, 0.55f, -0.8f);
            for (var i = 0; i < 6; i++)
            {
                var a = i * MathF.Tau / 6 + k * 0.5f;
                var far = 0.22f + (i % 3) * 0.09f;
                var at = At(MathF.Cos(a) * far * 1.5f, 0.55f + MathF.Sin(a) * far * 0.8f, -1.0f - k * 0.22f - (i % 2) * 0.1f);
                m.Beam(limb, at, at + At(-MathF.Cos(a) * 0.09f, -MathF.Sin(a) * 0.05f, 0.11f), 0.028f, 0.028f,
                    _ => new Paint(i % 2 == 0 ? Down : Glow, true));
            }
        }

        // ---------- Quatre pattes courtes ----------
        foreach (var (limb, side, z) in ((Limb, float, float)[])[(Limb.LegFL, -1, -0.12f), (Limb.LegFR, 1, -0.12f), (Limb.LegBL, -1, 0.5f), (Limb.LegBR, 1, 0.5f)])
            Stump(m, limb, At(side * 0.44f, 0.46f, z), At(side * 0.53f, 0, z - 0.03f), 0.21f, fur, Flat(Dark), Claw);

        return new(Species.MangeReves, "Mange-rêves",
            "Il porte sur le dos l'oreiller de ceux qu'il a réveillés. Sa gueule d'ombre avale les beaux songes.", 1.3f, 3.5f, m.Pivots)
        {
            Triangles = m.Tris,
            Shows = (limb, anim) => anim == Anim.Curieux || limb is not (Limb.WingL or Limb.WingR),
            SleepLift = -0.1f,
            Bob = (anim, f) => anim switch
            {
                Anim.Marche => MathF.Abs(MathF.Sin(f * 5)) * 0.04f,
                Anim.Fuite => MathF.Abs(MathF.Sin(f * 9)) * 0.13f,
                Anim.Curieux => ReveBosse(f * 0.7f % 1, 0.62f, 0.7f, 0.84f) * 0.2f,
                Anim.Sommeil => -0.1f + MathF.Sin(f * 1.2f) * 0.012f,
                _ => MathF.Sin(f * 1.6f) * 0.012f,
            },
            Moves = (limb, anim, f) =>
            {
                // La bouchée : la gueule s'ouvre lentement, aspire, puis claque.
                var t = f * 0.7f % 1;
                var open = BossDoux(t, 0, 0.45f) * (1 - BossDoux(t, 0.64f, 0.7f));
                var rate = anim == Anim.Fuite ? 9f : 5f;
                switch (limb)
                {
                    case Limb.Head:
                        return anim switch
                        {
                            Anim.Curieux => new(open * 0.62f, 0, MathF.Sin(f * 23) * 0.02f * open),
                            Anim.Sommeil => default(LimbPose),
                            Anim.Marche or Anim.Fuite => new(0.03f + MathF.Abs(MathF.Sin(f * rate)) * 0.09f, 0),
                            _ => new(MathF.Max(0, MathF.Sin(f * 0.9f)) * 0.09f, MathF.Sin(f * 0.5f) * 0.12f),
                        };
                    case Limb.ArmL:
                        return anim switch
                        {
                            Anim.Curieux => new(-open * 0.34f, 0),
                            Anim.Sommeil => new(0.05f, 0),
                            Anim.Marche or Anim.Fuite => new(-MathF.Abs(MathF.Sin(f * rate)) * 0.08f, 0),
                            _ => new(-MathF.Max(0, MathF.Sin(f * 0.9f)) * 0.07f, 0),
                        };
                    case Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR:
                        var diagonal = limb is Limb.LegFL or Limb.LegBR ? 1f : -1f;
                        return anim switch
                        {
                            Anim.Marche => new(MathF.Sin(f * rate) * 0.4f * diagonal, 0),
                            Anim.Fuite => new(MathF.Sin(f * rate + (limb is Limb.LegFL or Limb.LegFR ? 0 : 2.2f)) * 0.75f, 0),
                            _ => default(LimbPose),
                        };
                    case Limb.WingL or Limb.WingR:
                        return new(0, 0, f * (limb == Limb.WingL ? 5 : -3.5f));
                    case Limb.Tail: return new(MathF.Sin(f * 2) * 0.08f, MathF.Sin(f * (anim == Anim.Fuite ? 9 : 2.4f)) * 0.3f);
                    case Limb.Tail2: return new(MathF.Sin(f * 0.9f) * 0.05f, f * 0.35f, MathF.Sin(f * 1.3f) * 0.07f);
                    default: return default(LimbPose);
                }
            },
        };
    }

    // ==================== Brame-nuit ====================

    private static CreatureModel BrameNuitModel()
    {
        const int Hide = 0x453C58, Light = 0x6C5E82, Dark = 0x2A2438, Bone = 0xB4A8BE, Bramble = 0x6A4658, Thorn = 0xC29AA8,
            Violet = 0x9B6CFF, Pale = 0xD8C4FF, Hoof = 0x17121F;
        var m = new Model { Dot = 1f / 24 };
        var fur = RevePeau(Hide, Light, Dark, 461, 4);
        Func<Pixel, Paint> ronce = px => Pelt.Grain(px.X / 3, px.Y + (int)px.Face * 7, 462, 5) == 0 ? Dark : Bramble;

        // ---------- Le corps décharné : l'échine, les côtes, et la lueur au milieu ----------
        m.Pivots[Limb.Body] = At(0, 1.3f, 0.1f);
        m.Beam(Limb.Body, At(0, 1.66f, -0.4f), At(0, 1.56f, 0.55f), 0.22f, 0.17f, fur);
        // Le poitrail et le bassin.
        m.Beam(Limb.Body, At(0, 1.46f, -0.56f), At(0, 1.43f, -0.3f), 0.46f, 0.5f, fur);
        m.Beam(Limb.Body, At(0, 1.42f, 0.36f), At(0, 1.42f, 0.66f), 0.4f, 0.38f, fur);
        m.Beam(Limb.Body, At(0, 1.1f, -0.36f), At(0, 1.23f, 0.42f), 0.1f, 0.09f, fur);
        // La lueur violette, au creux de la cage.
        m.Box(Limb.Body, At(0, 1.36f, -0.06f), At(0.16f, 0.24f, 0.4f), px =>
            new Paint(Pelt.Grain(px.X / 2, px.Y / 2 + (int)px.Face * 3, 463, 4) == 0 ? Pale : Violet, true));
        for (var i = 0; i < 4; i++)
        {
            var z = -0.26f + i * 0.165f;
            var low = 1.13f + i * 0.025f;
            foreach (var side in (float[])[-1, 1])
            {
                m.Beam(Limb.Body, At(side * 0.07f, 1.62f, z), At(side * 0.25f, 1.46f, z + 0.02f), 0.05f, 0.05f, fur);
                m.Beam(Limb.Body, At(side * 0.25f, 1.46f, z + 0.02f), At(side * 0.21f, low + 0.05f, z + 0.06f), 0.048f, 0.048f, Flat(Light));
                m.Beam(Limb.Body, At(side * 0.21f, low + 0.05f, z + 0.06f), At(side * 0.04f, low - 0.01f, z + 0.08f), 0.042f, 0.042f, Flat(Bone));
            }
        }
        // Une crinière de ronces sèches et des lambeaux de poil.
        for (var i = 0; i < 6; i++)
        {
            var z = -0.42f + i * 0.19f;
            m.Beam(Limb.Body, At(0, 1.68f - i * 0.015f, z), At((i % 2 - 0.5f) * 0.14f, 1.83f - i * 0.018f, z + 0.12f), 0.035f, 0.035f, ronce);
        }
        foreach (var side in (float[])[-1, 1])
        {
            m.Tuft(Limb.Body, At(side * 0.22f, 1.36f, -0.45f), At(side * 0.27f, 0.99f, -0.28f), Vector3.UnitZ, 0.19f, Dark, Hide);
            m.Tuft(Limb.Body, At(side * 0.19f, 1.34f, 0.5f), At(side * 0.23f, 1.05f, 0.66f), Vector3.UnitZ, 0.14f, Dark, Hide);
        }
        m.Pivots[Limb.Tail] = At(0, 1.52f, 0.64f);
        m.Beam(Limb.Tail, At(0, 1.52f, 0.62f), At(0, 1.36f, 0.82f), 0.07f, 0.07f, fur);
        m.Tuft(Limb.Tail, At(0, 1.39f, 0.79f), At(0, 1.07f, 0.94f), Vector3.UnitX, 0.17f, Dark, Light);

        // ---------- Le cou ----------
        m.Pivots[Limb.Head] = At(0, 1.55f, -0.46f);
        m.Beam(Limb.Head, At(0, 1.46f, -0.42f), At(0, 1.98f, -0.8f), 0.2f, 0.27f, fur);
        for (var i = 0; i < 3; i++)
            m.Tuft(Limb.Head, At(0, 1.54f + i * 0.14f, -0.6f - i * 0.1f), At(0, 1.24f + i * 0.14f, -0.72f - i * 0.1f), Vector3.UnitX, 0.18f, Dark, Light);

        // ---------- La tête, longue et creusée ----------
        m.Pivots[Limb.Neck2] = At(0, 1.98f, -0.8f);
        m.Box(Limb.Neck2, At(0, 2.03f, -0.89f), At(0.28f, 0.24f, 0.27f), fur);
        m.Beam(Limb.Neck2, At(0, 2.02f, -0.98f), At(0, 1.8f, -1.36f), 0.16f, 0.15f, px => px.Face == Face.Top && px.Along > 0.2f ? (px.Y is 0 || px.Y == px.Rows - 1 ? Hide : Bone) : fur(px));
        m.Box(Limb.Neck2, At(0, 1.775f, -1.39f), At(0.13f, 0.11f, 0.09f), Flat(Hoof));
        foreach (var side in (float[])[-1, 1])
        {
            // Des orbites sombres, où veille un trait violet.
            m.Box(Limb.Neck2, At(side * 0.14f, 2.04f, -0.94f), At(0.035f, 0.085f, 0.13f), Flat(Hoof));
            m.Box(Limb.Neck2, At(side * 0.16f, 2.04f, -0.955f), At(0.015f, 0.03f, 0.08f), Shine(Pale));
            m.Box(Limb.Neck2, At(side * 0.07f, 2.035f, -1.025f), At(0.05f, 0.028f, 0.02f), Shine(Pale));
            m.Flap(Limb.Neck2, At(side * 0.13f, 2.08f, -0.8f), At(side * 0.44f, 2.09f, -0.66f), Vector3.UnitY, 0.13f,
                (t, s, edge) => edge < 0.02f ? Light : t is > 0.2f and < 0.75f && MathF.Abs(s) < 0.025f ? Bramble : Dark);

            // Les bois en ronces : des branches tordues hérissées d'épines.
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            void Ronce(Vector3 a, Vector3 b, float thick, int thorns, bool bud = false)
            {
                m.Beam(Limb.Neck2, a, b, thick, thick, ronce);
                var d = Vector3.Normalize(b - a);
                var u = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitZ));
                var w = Vector3.Cross(d, u);
                for (var i = 0; i < thorns; i++)
                {
                    var at = Vector3.Lerp(a, b, (i + 0.6f) / (thorns + 0.4f));
                    var way = (i % 4) switch { 0 => u, 1 => w, 2 => -u, _ => -w };
                    m.Beam(Limb.Neck2, at, at + (way + d * 0.55f) * (0.06f + thick * 0.6f), 0.022f, 0.022f, Flat(Thorn));
                }
                if (bud) m.Box(Limb.Neck2, b + d * 0.02f, new Vector3(0.05f), Shine(Violet));
            }
            Ronce(P(0.08f, 2.13f, -0.86f), P(0.3f, 2.45f, -0.8f), 0.085f, 3);
            Ronce(P(0.3f, 2.45f, -0.8f), P(0.62f, 2.62f, -0.66f), 0.07f, 4);
            Ronce(P(0.62f, 2.62f, -0.66f), P(0.7f, 3.02f, -0.52f), 0.05f, 3);
            Ronce(P(0.7f, 3.02f, -0.52f), P(0.54f, 3.24f, -0.58f), 0.032f, 2, true);
            Ronce(P(0.3f, 2.45f, -0.8f), P(0.34f, 2.66f, -1.08f), 0.05f, 2);
            Ronce(P(0.34f, 2.66f, -1.08f), P(0.22f, 2.76f, -1.26f), 0.032f, 1);
            Ronce(P(0.62f, 2.62f, -0.66f), P(0.94f, 2.77f, -0.74f), 0.042f, 2, true);
            Ronce(P(0.48f, 2.55f, -0.73f), P(0.38f, 2.94f, -0.6f), 0.04f, 2);
        }

        // ---------- Les longues pattes maigres ----------
        foreach (var (hip, knee, side, front) in ((Limb, Limb, float, bool)[])
                 [(Limb.LegFL, Limb.KneeFL, -1, true), (Limb.LegFR, Limb.KneeFR, 1, true), (Limb.LegBL, Limb.KneeBL, -1, false), (Limb.LegBR, Limb.KneeBR, 1, false)])
        {
            var top = At(side * 0.2f, front ? 1.38f : 1.42f, front ? -0.42f : 0.5f);
            var mid = At(side * 0.24f, front ? 0.72f : 0.8f, front ? -0.36f : 0.38f);
            var fet = At(side * 0.25f, 0.13f, front ? -0.45f : 0.6f);
            m.Pivots[hip] = top;
            m.Pivots[knee] = mid;
            m.Beam(hip, top + At(0, 0.08f, 0), mid, 0.11f, 0.17f, fur);
            m.Box(knee, mid, At(0.1f, 0.1f, 0.11f), Flat(Light));
            m.Beam(knee, mid, fet, 0.065f, 0.075f, fur);
            m.Box(knee, At(side * 0.25f, 0.075f, fet.Z - 0.02f), At(0.11f, 0.15f, 0.14f),
                px => px.Face == Face.Near && px.X == px.Columns / 2 ? Dark : Hoof);
            m.Tuft(knee, At(side * 0.25f, 0.27f, fet.Z + 0.03f), At(side * 0.25f, 0.1f, fet.Z + 0.13f), Vector3.UnitX, 0.08f, Dark, Hide);
        }

        return new(Species.BrameNuit, "Brame-nuit",
            "Grand cerf aux bois de ronces. Une lueur violette bat entre ses côtes ; quand il baisse la tête, il charge.", 2.2f, 8f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.85f,
            Bob = (anim, f) => anim switch
            {
                Anim.Sommeil => -0.85f + MathF.Sin(f * 1.1f) * 0.012f,
                Anim.Marche => MathF.Abs(MathF.Sin(f * 4)) * 0.035f,
                Anim.Fuite => MathF.Abs(MathF.Sin(f * 9)) * 0.2f,
                Anim.Curieux => ReveBosse(f * 0.6f % 1, 0.56f, 0.66f, 0.82f) * 0.2f,
                _ => MathF.Sin(f * 1.4f) * 0.012f,
            },
            Moves = (limb, anim, f) =>
            {
                var front = limb is Limb.LegFL or Limb.LegFR or Limb.KneeFL or Limb.KneeFR;
                var left = limb is Limb.LegFL or Limb.KneeFL or Limb.LegBL or Limb.KneeBL;
                // L'attaque : il baisse les bois, gratte le sol, s'élance puis relève la tête d'un coup.
                var t = f * 0.6f % 1;
                var lower = BossDoux(t, 0, 0.2f) * (1 - BossDoux(t, 0.62f, 0.7f));
                var toss = ReveBosse(t, 0.62f, 0.72f, 0.95f);
                var paw = BossDoux(t, 0.14f, 0.2f) * (1 - BossDoux(t, 0.46f, 0.52f));
                var lunge = ReveBosse(t, 0.52f, 0.64f, 0.86f);
                switch (limb)
                {
                    case Limb.Head:
                        return anim switch
                        {
                            Anim.Curieux => new(-lower * 1.2f + toss * 0.3f, 0),
                            Anim.Fuite => new(-0.95f + MathF.Sin(f * 9) * 0.08f, 0),
                            Anim.Marche => new(-0.14f + MathF.Sin(f * 8) * 0.05f, MathF.Sin(f * 0.7f) * 0.08f),
                            Anim.Sommeil => new(-1.0f, 0.35f),
                            _ => new(MathF.Sin(f * 0.7f) * 0.07f, MathF.Sin(f * 0.43f) * 0.25f),
                        };
                    case Limb.Neck2:
                        return anim switch
                        {
                            Anim.Curieux => new(-lower * 0.1f + toss * 0.5f, 0),
                            Anim.Fuite => new(0.1f, 0),
                            Anim.Sommeil => new(0.45f, 0),
                            // De temps en temps, la tête tressaille.
                            _ => new(0, 0, MathF.Max(0, MathF.Sin(f * 1.1f) - 0.85f) * MathF.Sin(f * 31) * 1.4f),
                        };
                    case Limb.Tail: return new(anim == Anim.Fuite ? -0.6f : MathF.Sin(f * 1.5f) * 0.05f, MathF.Sin(f * 2.3f) * 0.2f);
                    case Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR:
                    {
                        // Au pas, dans l'ordre : arrière gauche, avant gauche, arrière droite, avant droite.
                        var phase = (front, left) switch { (false, true) => 0f, (true, true) => 1.57f, (false, false) => 3.14f, _ => 4.71f };
                        return anim switch
                        {
                            Anim.Marche => new(MathF.Sin(f * 4 + phase) * 0.32f, 0),
                            Anim.Fuite => new(MathF.Sin(f * 9 + (front ? 0 : 2.4f) + (left ? 0 : 0.4f)) * 0.75f, 0),
                            Anim.Curieux => new(limb == Limb.LegFR ? paw * (0.35f + MathF.Sin(f * 19) * 0.3f) + lunge * 0.5f
                                : front ? lunge * 0.55f : -lunge * 0.55f, 0),
                            Anim.Sommeil => new(front ? -1.4f : 1.4f, 0),
                            _ => default(LimbPose),
                        };
                    }
                    case Limb.KneeFL or Limb.KneeFR or Limb.KneeBL or Limb.KneeBR:
                    {
                        var phase = (front, left) switch { (false, true) => 0f, (true, true) => 1.57f, (false, false) => 3.14f, _ => 4.71f };
                        var fold = front ? -1f : 1f;
                        return anim switch
                        {
                            Anim.Marche => new(fold * MathF.Max(0, MathF.Cos(f * 4 + phase)) * 0.55f, 0),
                            Anim.Fuite => new(fold * MathF.Max(0, MathF.Cos(f * 9 + (front ? 0 : 2.4f) + (left ? 0 : 0.4f))) * 1.0f, 0),
                            Anim.Curieux => new(limb == Limb.KneeFR ? -paw * (0.8f + MathF.Sin(f * 19 + 1) * 0.3f) : fold * lunge * 0.3f, 0),
                            Anim.Sommeil => new(front ? 2.7f : -2.7f, 0),
                            _ => default(LimbPose),
                        };
                    }
                    default: return default(LimbPose);
                }
            },
        };
    }

    // ==================== Main rampante ====================

    private static CreatureModel MainRampanteModel()
    {
        const int Shadow = 0x383058, Light = 0x5C508A, Dark = 0x221C3A, Nail = 0xC4B8E8, Vein = 0x9B6CFF, Smoke = 0x2C2448;
        var m = new Model { Dot = 1f / 32 };
        var skin = RevePeau(Shadow, Light, Dark, 471, 5);

        // ---------- La paume et le poignet ----------
        m.Pivots[Limb.Body] = At(0, 0.34f, 0.14f);
        m.Beam(Limb.Body, At(0, 0.34f, 0.26f), At(0, 0.45f, -0.11f), 0.44f, 0.2f, px =>
        {
            // Des veines violettes sur le dos de la main, qui partent vers les doigts.
            if (px.Face == Face.Top && px.X > 1 && (px.Y == 2 + px.X / 5 || px.Y == px.Rows - 3 - px.X / 4 || px.Y == px.Rows / 2 && px.X > px.Columns / 2))
                return new Paint(Vein, true);
            return skin(px);
        });
        m.Beam(Limb.Body, At(0, 0.3f, 0.34f), At(0, 0.35f, 0.14f), 0.3f, 0.21f, skin);

        // Le poignet s'effiloche en fumée.
        Vector3[] smoke = [At(0, 0.31f, 0.32f), At(0, 0.33f, 0.48f), At(0, 0.4f, 0.62f), At(0, 0.52f, 0.73f)];
        Limb[] parts = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[parts[i]] = smoke[i];
            var thick = 0.19f - i * 0.055f;
            m.Beam(parts[i], smoke[i], smoke[i + 1], thick, thick * 0.75f, px => Pelt.Grain(px.X / 2, px.Y / 2 + (int)px.Face * 5, 472 + i, 4) == 0 ? Shadow : Smoke);
            foreach (var side in (float[])[-1, 1])
                m.Tuft(parts[i], smoke[i] + At(side * thick * 0.35f, 0, 0), smoke[i + 1] + At(side * (0.1f + i * 0.02f), 0.05f * side, 0.05f), Vector3.UnitY, 0.12f - i * 0.02f, Smoke, Light);
        }

        // ---------- Les quatre doigts : trois phalanges chacun ----------
        void Doigt(Limb a, Limb b, Limb? c, Vector3 root, Vector3 knuckle, Vector3 joint, Vector3 tip, float thick)
        {
            m.Pivots[a] = root;
            m.Pivots[b] = knuckle;
            var d = c ?? b;
            if (c is { } last) m.Pivots[last] = joint;
            m.Beam(a, root, knuckle, thick, thick, skin);
            m.Box(b, knuckle, new Vector3(thick * 1.22f), px => px.Face == Face.Top ? Light : Shadow);
            m.Beam(b, knuckle, joint, thick * 0.84f, thick * 0.84f, skin);
            m.Box(d, joint, new Vector3(thick * 0.98f), px => px.Face == Face.Top ? Light : Shadow);
            m.Beam(d, joint, tip, thick * 0.66f, thick * 0.66f, skin);
            // L'ongle, pâle et long.
            var way = Vector3.Normalize(tip - joint);
            m.Beam(d, tip - way * 0.04f, tip + way * 0.045f, thick * 0.4f, thick * 0.32f, Flat(Nail));
        }
        Doigt(Limb.LegFL, Limb.KneeFL, Limb.PawFL, At(-0.16f, 0.43f, -0.02f), At(-0.36f, 0.6f, -0.18f), At(-0.49f, 0.36f, -0.34f), At(-0.53f, 0.07f, -0.4f), 0.115f);
        Doigt(Limb.LegFR, Limb.KneeFR, Limb.PawFR, At(-0.055f, 0.45f, -0.08f), At(-0.12f, 0.66f, -0.34f), At(-0.17f, 0.4f, -0.56f), At(-0.19f, 0.075f, -0.66f), 0.128f);
        Doigt(Limb.LegBL, Limb.KneeBL, Limb.PawBL, At(0.065f, 0.45f, -0.08f), At(0.14f, 0.64f, -0.33f), At(0.2f, 0.38f, -0.53f), At(0.23f, 0.07f, -0.61f), 0.124f);
        Doigt(Limb.LegBR, Limb.KneeBR, Limb.PawBR, At(0.16f, 0.42f, 0.01f), At(0.38f, 0.55f, -0.1f), At(0.52f, 0.33f, -0.21f), At(0.58f, 0.065f, -0.25f), 0.102f);
        // Le pouce, sur le côté, en arrière.
        Doigt(Limb.WingL, Limb.WingTipL, null, At(-0.15f, 0.34f, 0.18f), At(-0.39f, 0.4f, 0.16f), At(-0.52f, 0.24f, 0.05f), At(-0.56f, 0.075f, -0.03f), 0.14f);

        return new(Species.MainRampante, "Main rampante",
            "Une main d'ombre sans personne au bout. Elle court sur ses doigts et s'agrippe aux chevilles.", 2.5f, 5.5f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.05f,
            Bob = (anim, f) =>
            {
                var t = f * 0.9f % 1;
                return anim switch
                {
                    Anim.Marche => MathF.Abs(MathF.Sin(f * 9)) * 0.035f,
                    Anim.Fuite => MathF.Abs(MathF.Sin(f * 15)) * 0.1f,
                    // Elle se ramasse, puis bondit.
                    Anim.Curieux => ReveBosse(t, 0.42f, 0.62f, 0.86f) * 0.75f - ReveBosse(t, 0, 0.3f, 0.45f) * 0.05f,
                    Anim.Sommeil => -0.05f,
                    _ => MathF.Sin(f * 2.2f) * 0.012f,
                };
            },
            Moves = (limb, anim, f) =>
            {
                var t = f * 0.9f % 1;
                // Les doigts s'écartent au-dessus de la proie, puis se referment d'un coup.
                var open = BossDoux(t, 0.36f, 0.52f) * (1 - BossDoux(t, 0.6f, 0.68f));
                var grab = BossDoux(t, 0.6f, 0.68f) * (1 - BossDoux(t, 0.82f, 0.95f));
                var rate = anim == Anim.Fuite ? 15f : 9f;
                var (finger, level) = limb switch
                {
                    >= Limb.LegFL and <= Limb.LegBR => (limb - Limb.LegFL, 0),
                    >= Limb.KneeFL and <= Limb.KneeBR => (limb - Limb.KneeFL, 1),
                    >= Limb.PawFL and <= Limb.PawBR => (limb - Limb.PawFL, 2),
                    _ => (-1, 0),
                };
                if (finger >= 0)
                {
                    // Un doigt sur deux se lève en même temps.
                    var phase = f * rate + (finger % 2) * MathF.PI + finger * 0.35f;
                    var lift = MathF.Max(0, MathF.Cos(phase));
                    switch (anim)
                    {
                        case Anim.Marche or Anim.Fuite:
                            var big = anim == Anim.Fuite ? 1.4f : 1;
                            return level switch
                            {
                                0 => new(lift * 0.3f * big, MathF.Sin(phase) * -0.14f),
                                1 => new(lift * 0.15f * big, 0),
                                _ => new(-lift * 0.3f, 0),
                            };
                        case Anim.Curieux:
                            var spread = (finger - 1.5f) * -0.16f * open;
                            return level switch
                            {
                                0 => new(open * 0.55f + grab * 0.12f, spread),
                                1 => new(open * 0.5f - grab * 0.3f, 0),
                                _ => new(open * 0.45f - grab * 0.55f, 0),
                            };
                        case Anim.Sommeil:
                            return new(level == 0 ? 0.12f : level == 1 ? 0.05f : -0.08f, 0);
                        default:
                        {
                            // Au repos, un doigt après l'autre tapote le sol.
                            var tap = MathF.Max(0, MathF.Sin(f * 5 - finger * 0.9f)) * MathF.Max(0, MathF.Sin(f * 0.9f));
                            return level == 0 ? new(tap * 0.35f, 0) : level == 1 ? new(tap * 0.1f, 0) : new(-tap * 0.25f, 0);
                        }
                    }
                }
                switch (limb)
                {
                    case Limb.WingL:
                        return anim switch
                        {
                            Anim.Marche or Anim.Fuite => new(0, MathF.Sin(f * rate + 2) * 0.18f, -MathF.Max(0, MathF.Cos(f * rate + 2)) * 0.3f),
                            Anim.Curieux => new(0, -open * 0.35f + grab * 0.3f, -open * 0.6f),
                            _ => default(LimbPose),
                        };
                    case Limb.WingTipL:
                        return anim == Anim.Curieux ? new(0, grab * 0.6f, -open * 0.4f + grab * 0.2f) : default(LimbPose);
                    case Limb.Tail or Limb.Tail2 or Limb.Tail3:
                        var k = limb == Limb.Tail ? 0 : limb - Limb.Tail2 + 1;
                        var wave = anim == Anim.Fuite ? 12f : anim == Anim.Marche ? 7f : 3f;
                        return new(MathF.Sin(f * wave - k * 1.3f) * 0.16f - (anim is Anim.Fuite or Anim.Marche ? 0 : 0.04f), MathF.Sin(f * wave * 0.6f - k) * 0.28f);
                    default: return default(LimbPose);
                }
            },
        };
    }
}
