using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — le léviathan des nuages : un colosse du ciel à six voiles, coiffé d'un croissant, qu'on affronte à dos de dragon.</summary>
public static partial class Creatures
{
    private const float NuagesSize = 4;

    private static CreatureModel LeviathanNuagesModel()
    {
        const int Pearl = 0xD8D4EC, PearlLight = 0xF4F2FF, PearlShade = 0xA8A0CC, Dusk = 0x6E5C9C, Deep = 0x453A72,
            Rose = 0xE88CB0, Peach = 0xFFB890, Gold = 0xFFCC58, GoldDark = 0xC8903C, Ivory = 0xF4E8C8, Ink = 0x1C1430,
            Mouth = 0x7C2454, Glow = 0x38E8D0, Violet = 0x9B6CFF;
        var m = new Model { Dot = 1f / 14 };

        // Le dos sombre aux larges plaques, les flancs nacrés, le ventre à sillons.
        Func<Pixel, Paint> Peau(int k) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 5 == 0 ? PearlShade : PearlLight;
            if (px.Face == Face.Top) return BossGrain(px, 240 + k, 6) == 0 ? Dusk : px.X % 8 == 0 ? Ink : Deep;
            if (px.Face is Face.Left or Face.Right)
            {
                var y = (px.Y + 0.5f) / px.Rows;
                if (y < 0.3f) return px.Y % 3 == 0 ? PearlShade : PearlLight;
                if (y < 0.38f) return Gold;
                // Une ligne de runes qui luit sur le flanc.
                if (y > 0.5f && y < 0.66f && (px.X + k * 5) % 9 is 1 or 2 or 4 && px.Y % 3 != 0) return new Paint(Glow, true);
                if (y > 0.74f) return BossGrain(px, 241 + k, 5) == 0 ? Deep : Dusk;
            }
            return BossGrain(px, 242 + k, 5) switch { 0 => PearlLight, 1 => PearlShade, _ => Pearl };
        };

        // Un banc de nuages : des boules claires au-dessus, mauves dessous.
        Func<Pixel, Paint> Nuee = px => px.Face == Face.Bottom ? PearlShade : px.Face == Face.Top ? 0xFFFFFF
            : px.Y < px.Rows / 3 ? Pearl : BossGrain(px, 250, 7, 2) == 0 ? 0xFFFFFF : PearlLight;
        void Nuage(Limb limb, float x, float y, float z, float size)
        {
            BossCaillou(m, limb, x, y, z, size, size * 0.62f, size, Nuee);
            BossCaillou(m, limb, x + size * 0.46f, y - size * 0.08f, z + size * 0.2f, size * 0.6f, size * 0.4f, size * 0.6f, Nuee);
            BossCaillou(m, limb, x - size * 0.4f, y - size * 0.1f, z - size * 0.3f, size * 0.55f, size * 0.36f, size * 0.55f, Nuee);
        }

        // ---------- Le corps ----------
        m.Pivots[Limb.Body] = At(0, 1.8f, 0);
        m.Beam(Limb.Body, At(0, 1.75f, -2.5f), At(0, 1.95f, -0.9f), 2.1f, 1.95f, Peau(0));
        m.Beam(Limb.Body, At(0, 1.95f, -1.2f), At(0, 1.9f, 0.7f), 2.55f, 2.3f, Peau(1));
        m.Beam(Limb.Body, At(0, 1.9f, 0.4f), At(0, 1.8f, 1.8f), 2.0f, 1.85f, Peau(2));

        // ---------- La queue qui ondule, avec ses voiles ----------
        Vector3[] tail = [At(0, 1.8f, 1.6f), At(0, 1.7f, 3.0f), At(0, 1.6f, 4.3f), At(0, 1.6f, 5.5f), At(0, 1.7f, 6.6f), At(0, 1.85f, 7.6f)];
        float[] thick = [1.55f, 1.15f, 0.82f, 0.56f, 0.34f];
        for (var i = 0; i < 5; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            m.Pivots[limb] = tail[i];
            var t = thick[i];
            m.Beam(limb, tail[i] - At(0, 0, t * 0.2f), tail[i + 1] + At(0, 0, t * 0.15f), t * 1.12f, t, Peau(3 + i));
            // Les épines du dos.
            var top = Vector3.Lerp(tail[i], tail[i + 1], 0.55f) + At(0, t * 0.45f, 0);
            m.Beam(limb, top, top + At(0, t * 0.55f, t * 0.5f), t * 0.14f, t * 0.18f, px => px.Along > 0.6f ? new Paint(Gold, true) : (Paint)Ivory);
        }
        // Au bout : un grand croissant et deux longs rubans.
        foreach (var side in (float[])[-1, 1])
        {
            MerPlat(m, Limb.Tail5, 1.85f, [new(0, 7.2f), new(side * 0.8f, 7.6f), new(side * 1.9f, 8.7f), new(side * 1.0f, 8.4f), new(side * 0.4f, 8.6f), new(0, 8.0f)],
                (p, edge) => edge < 0.07f ? new Paint(Gold, true) : MathF.Abs(MathF.IEEERemainder(p.Y - MathF.Abs(p.X) * 0.8f, 0.36f)) < 0.06f ? Rose : Dusk);
            MerPlat(m, Limb.Tail5, 1.83f, [new(side * 0.06f, 7.7f), new(side * 0.34f, 8.9f), new(side * 0.2f, 9.9f), new(side * 0.55f, 10.7f), new(side * 0.02f, 10.0f), new(side * 0.04f, 8.9f)],
                (p, edge) => edge < 0.05f ? new Paint(Glow, true) : Peach);
        }

        // ---------- Trois paires de voiles ----------
        void Voile(Limb inner, Limb outer, float side, float z, float y, float span, float chord)
        {
            Vector3 P(float x, float dy, float dz) => At(side * x, y + dy, z + dz);
            var root = P(0.7f, 0, 0);
            var mid = P(0.7f + span * 0.45f, 0.16f, -chord * 0.22f);
            var end = P(0.7f + span, 0.2f, chord * 0.5f);
            m.Pivots[inner] = root;
            m.Pivots[outer] = mid;
            m.Beam(inner, root, mid, chord * 0.17f, chord * 0.14f, Peau(10));
            m.Beam(outer, mid, end, chord * 0.1f, chord * 0.09f, px => px.Along > 0.7f ? Ivory : Pearl);
            m.Beam(outer, mid, mid + P(0.3f, 0.05f, -0.45f) - P(0, 0, 0), chord * 0.07f, chord * 0.07f, px => px.Along > 0.5f ? new Paint(Gold, true) : (Paint)Ivory);
            Paint Toile(Vector2 p, float edge)
            {
                var x = MathF.Abs(p.X) - 0.7f;
                var u = x / span;
                var v = (p.Y - z) / chord;
                if (edge < 0.08f) return new Paint(v > 0.2f ? Gold : Ivory, v > 0.2f);
                // Les baleines de la voile, qui partent du poignet.
                var angle = MathF.Atan2(p.Y - (z - chord * 0.3f), x - span * 0.3f);
                if (MathF.Abs(MathF.IEEERemainder(angle, 0.42f)) * (MathF.Abs(x - span * 0.3f) + 0.3f) < 0.055f) return PearlLight;
                if (u > 0.3f && MathF.Abs(MathF.IEEERemainder(x * 0.9f + v * 1.6f, 1.1f)) < 0.05f) return new Paint(Glow, true);
                var t = v + u * 0.45f + (Pelt.Grain((int)(p.X * 7), (int)(p.Y * 7), 251, 5) - 2) * 0.02f;
                return t < 0.12f ? Deep : t < 0.36f ? Dusk : t < 0.66f ? 0x9C74BC : t < 0.92f ? Rose : Peach;
            }
            MerPlat(m, inner, y + 0.07f, [new(side * 0.6f, z - chord * 0.2f), new(side * (0.7f + span * 0.45f), z - chord * 0.22f), new(side * (0.7f + span * 0.46f), z + chord * 0.95f),
                new(side * (0.7f + span * 0.3f), z + chord * 0.68f), new(side * (0.7f + span * 0.18f), z + chord * 0.88f), new(side * 0.62f, z + chord * 0.55f)], Toile);
            MerPlat(m, outer, y + 0.11f, [new(side * (0.7f + span * 0.45f), z - chord * 0.22f), new(side * (0.7f + span * 0.8f), z + chord * 0.05f), new(side * (0.7f + span), z + chord * 0.5f),
                new(side * (0.7f + span * 0.82f), z + chord * 0.52f), new(side * (0.7f + span * 0.8f), z + chord * 0.95f), new(side * (0.7f + span * 0.64f), z + chord * 0.72f),
                new(side * (0.7f + span * 0.56f), z + chord * 1.02f), new(side * (0.7f + span * 0.45f), z + chord * 0.95f)], Toile);
        }
        foreach (var side in (float[])[-1, 1])
        {
            var left = side < 0;
            Voile(left ? Limb.WingL : Limb.WingR, left ? Limb.WingTipL : Limb.WingTipR, side, -1.2f, 2.0f, 6.2f, 2.3f);
            Voile(left ? Limb.LegFL : Limb.LegFR, left ? Limb.KneeFL : Limb.KneeFR, side, 1.0f, 1.75f, 4.0f, 1.55f);
            Voile(left ? Limb.LegBL : Limb.LegBR, left ? Limb.KneeBL : Limb.KneeBR, side, 2.7f, 1.6f, 2.5f, 1.1f);
        }

        // ---------- Les nuages qu'il emporte, et ses cœurs d'orage ----------
        Nuage(Limb.Body, -0.8f, 3.1f, -0.3f, 1.25f);
        Nuage(Limb.Body, 0.85f, 3.0f, 0.9f, 1.1f);
        Nuage(Limb.Body, -0.6f, 2.85f, 1.55f, 0.8f);
        Nuage(Limb.Tail, 0.25f, 2.55f, 2.5f, 0.85f);
        Nuage(Limb.Tail3, -0.1f, 2.05f, 4.9f, 0.55f);
        Nuage(Limb.Body, 0.75f, 0.9f, -0.6f, 0.9f);
        Nuage(Limb.Body, -0.8f, 0.9f, 0.8f, 0.85f);
        foreach (var (limb, z, y, size) in ((Limb, float, float, float)[])[(Limb.Body, -1.3f, 2.95f, 1.1f), (Limb.Body, 0.35f, 3.05f, 1.4f), (Limb.Tail2, 3.6f, 2.15f, 0.75f)])
        {
            BossCristal(m, limb, At(0, y, z), At(0, size * 0.85f, size * 0.2f), size * 0.36f, Violet);
            foreach (var side in (float[])[-1, 1])
                BossCristal(m, limb, At(side * 0.18f * size, y, z + 0.1f), At(side * size * 0.45f, size * 0.42f, size * 0.2f), size * 0.2f, Violet);
        }

        // ---------- La tête ----------
        m.Pivots[Limb.Head] = At(0, 1.8f, -2.4f);
        m.Box(Limb.Head, At(0, 1.98f, -3.2f), At(2.0f, 1.0f, 1.7f), px =>
        {
            if (px.Face == Face.Bottom) return Mouth;
            if (px.Face is Face.Left or Face.Right)
            {
                // Un œil ancien, étroit et calme, sous une lourde paupière.
                int u = px.X - 7, v = px.Y - 5;
                if (u is >= -1 and <= 6 && v == 3) return Ink;
                if (u is >= 0 and <= 5 && v == 2) return Deep;
                if (u is >= 0 and <= 5 && v is 0 or 1) return u == 2 ? Ink : new Paint(u == 1 && v == 1 ? 0xFFFFFF : Gold, true);
                if (u is >= -1 and <= 6 && v == -1) return PearlShade;
            }
            return Peau(20)(px);
        });
        m.Box(Limb.Head, At(0, 1.82f, -4.45f), At(1.6f, 0.66f, 0.95f), px => px.Face == Face.Bottom ? Mouth : Peau(21)(px));
        m.Box(Limb.Head, At(0, 1.72f, -5.1f), At(1.15f, 0.46f, 0.4f), px => px.Face == Face.Bottom ? Mouth : px.Y == 0 ? Gold : Peau(22)(px));
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.98f, 2.44f, -3.4f), At(0.36f, 0.24f, 1.1f), px => px.Face == Face.Top ? Deep : Dusk);
            // Le croissant : deux immenses cornes recourbées.
            Vector3[] horn = [At(side * 0.8f, 2.4f, -2.95f), At(side * 1.9f, 2.75f, -2.9f), At(side * 2.65f, 3.45f, -3.35f), At(side * 2.75f, 4.3f, -4.1f), At(side * 2.25f, 4.85f, -4.9f)];
            for (var i = 0; i < 4; i++)
            {
                var w = 0.56f - i * 0.12f;
                var last = i == 3;
                m.Beam(Limb.Head, horn[i], horn[i + 1], w, w, px => last && px.Along > 0.55f ? new Paint(Glow, true) : (int)(px.Along * 5) % 3 == 2 ? GoldDark : Ivory);
            }
            // Des fanons de nacre et de longues moustaches.
            m.Sheet(Limb.Head, At(side * 0.78f, 1.5f, -3.6f), Vector3.UnitZ, Vector3.UnitY,
                [new(-1.55f, 0.1f), new(0.9f, 0.1f), new(0.7f, -0.3f), new(0.4f, -0.14f), new(0.15f, -0.5f), new(-0.2f, -0.2f), new(-0.5f, -0.55f), new(-0.8f, -0.22f), new(-1.15f, -0.48f), new(-1.4f, -0.14f)],
                (p, edge) => (int)MathF.Floor(p.X * 7) % 2 == 0 ? Ivory : PearlShade);
            Vector3[] whisker = [At(side * 0.6f, 1.8f, -5.1f), At(side * 1.7f, 2.1f, -5.0f), At(side * 2.5f, 1.7f, -4.0f), At(side * 2.85f, 1.45f, -2.6f), At(side * 3.3f, 1.75f, -1.6f)];
            for (var i = 0; i < 4; i++)
                m.Beam(Limb.Head, whisker[i], whisker[i + 1], 0.17f - i * 0.028f, 0.17f - i * 0.028f, i == 3 ? px => px.Along > 0.4f ? new Paint(Glow, true) : (Paint)Rose : _ => Rose);
        }
        // Le cœur d'orage du front : son point faible.
        m.Box(Limb.Head, At(0, 2.5f, -3.35f), At(0.9f, 0.14f, 0.9f), Flat(GoldDark));
        BossCristal(m, Limb.Head, At(0, 2.5f, -3.35f), At(0, 0.65f, -0.2f), 0.42f, Violet);
        Nuage(Limb.Head, 0, 2.55f, -2.55f, 0.85f);

        // La mâchoire : un large plancher à sillons, avec sa barbe de nuées.
        m.Pivots[Limb.Neck2] = At(0, 1.5f, -2.5f);
        m.Beam(Limb.Neck2, At(0, 1.3f, -2.4f), At(0, 1.14f, -4.95f), 1.7f, 0.34f, px =>
            px.Face == Face.Top ? Mouth : px.Face == Face.Bottom ? (px.Y % 3 == 0 ? PearlShade : PearlLight) : px.Y > px.Rows - 3 ? Gold : Pearl);
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var (x, z, len) in ((float, float, float)[])[(0.62f, -4.75f, 0.55f), (0.74f, -4.1f, 0.3f), (0.76f, -3.4f, 0.4f)])
                m.Beam(Limb.Neck2, At(side * x, 1.25f, z), At(side * (x + 0.05f), 1.25f + len, z - 0.04f), 0.15f, 0.15f, px => px.Along > 0.75f ? 0xFFFFFF : Ivory);
        }
        Nuage(Limb.Neck2, 0, 0.82f, -4.2f, 0.8f);
        Nuage(Limb.Neck2, 0.2f, 0.85f, -3.2f, 0.65f);

        // La tête, dessinée à part, est grossie autour du cou.
        var neck = m.Pivots[Limb.Head];
        Vector3 Grand(Vector3 v) => neck + (v - neck) * 1.22f;
        for (var i = 0; i < m.Tris.Count; i++)
            if (m.Tris[i].Limb is Limb.Head or Limb.Neck2)
                m.Tris[i] = m.Tris[i] with { A = Grand(m.Tris[i].A), B = Grand(m.Tris[i].B), C = Grand(m.Tris[i].C) };
        m.Pivots[Limb.Neck2] = Grand(m.Pivots[Limb.Neck2]);
        MerAuSol(m);
        m.Scale(NuagesSize);
        return new(Species.LeviathanNuages, "Léviathan des nuages",
            "Il porte l'orage sur son dos, au-dessus des Îles Flottantes. On ne l'affronte qu'à dos de dragon, en visant ses cœurs d'orage.",
            5f, 13f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.8f + MathF.Sin(f * 0.7f) * 0.3f : 5 + MathF.Sin(f * (anim == Anim.Fuite ? 2.4f : 1.1f) - 1) * (anim == Anim.Fuite ? 1.4f : 0.9f),
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 2.4f, Anim.Vol or Anim.Marche => MathF.PI / 2, Anim.Sommeil => 0.5f, _ => 1.1f };
                var amp = anim switch { Anim.Fuite => 0.34f, Anim.Vol => 0.36f, Anim.Marche => 0.26f, Anim.Sommeil => 0.02f, Anim.Curieux => 0.1f, _ => 0.16f };
                var (pair, tip) = limb switch
                {
                    Limb.WingL or Limb.WingR => (0, false), Limb.WingTipL or Limb.WingTipR => (0, true),
                    Limb.LegFL or Limb.LegFR => (1, false), Limb.KneeFL or Limb.KneeFR => (1, true),
                    Limb.LegBL or Limb.LegBR => (2, false), Limb.KneeBL or Limb.KneeBR => (2, true), _ => (-1, false),
                };
                if (pair >= 0)
                {
                    var side = limb is Limb.WingL or Limb.WingTipL or Limb.LegFL or Limb.KneeFL or Limb.LegBL or Limb.KneeBL ? -1f : 1f;
                    // Les trois paires rament l'une après l'autre, comme les avirons d'une galère.
                    var beat = f * rate - pair * 0.9f - (tip ? 0.9f : 0);
                    var roll = side * MathF.Sin(beat) * amp * (tip ? 0.85f : 1);
                    var pitch = tip ? 0.05f : 0.28f + MathF.Cos(beat) * amp * 0.3f;
                    return anim switch
                    {
                        // Endormi, il plie ses voiles vers l'arrière.
                        Anim.Sommeil => new(0, side * (tip ? -0.55f : -0.75f), roll + side * (tip ? -0.12f : 0.1f)),
                        Anim.Fuite => new(pitch + (tip ? 0 : 0.15f), side * (tip ? -0.35f : -0.3f), roll + side * 0.18f),
                        Anim.Curieux => new(tip ? 0 : 0.5f, 0, roll + side * (tip ? 0.15f : 0.35f)),
                        _ => new(pitch, 0, roll + side * (tip ? 0.05f : 0.2f)),
                    };
                }
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail5 ? limb - Limb.Tail2 + 1 : -1;
                if (k >= 0)
                    return new LimbPose(MathF.Sin(f * rate - 1.6f - k * 0.8f) * amp * 0.45f, MathF.Sin(f * rate * 0.5f - k * 0.7f) * amp * 0.3f);
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.03f + MathF.Sin(f * 0.7f) * 0.01f, 0),
                        Anim.Curieux => new(0.3f + MathF.Sin(f * 8) * 0.02f, MathF.Sin(f * 0.9f) * 0.15f),
                        Anim.Fuite => new(-0.14f, MathF.Sin(f * rate) * 0.05f),
                        _ => new(MathF.Sin(f * rate + 0.8f) * 0.05f, MathF.Sin(f * 0.45f) * 0.14f),
                    };
                if (limb == Limb.Neck2)
                    return new LimbPose(anim switch
                    {
                        Anim.Sommeil => 0f, Anim.Curieux => -0.55f - MathF.Sin(f * 8) * 0.04f, Anim.Fuite => -0.42f - MathF.Sin(f * 3) * 0.08f,
                        _ => -0.04f - MathF.Max(0, MathF.Sin(f * 0.6f)) * 0.14f,
                    }, 0);
                return default(LimbPose);
            },
        };
    }
}
