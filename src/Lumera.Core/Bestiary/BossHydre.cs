using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — l'hydre des roseaux : trois cous, trois têtes différentes, et un marais sur le dos.</summary>
public static partial class Creatures
{
    private const float HydreSize = 2.6f;

    private static CreatureModel HydreRoseauxModel()
    {
        const int Moss = 0x367456, Light = 0x5CA070, Dark = 0x214A40, Night = 0x143028, Belly = 0xE4C878, Seam = 0xB8944C,
            Mouth = 0x6C1C40, Flesh = 0xC04870, Ivory = 0xF4ECD0, Bone = 0xB8A884, Ink = 0x0C1814, Violet = 0x9B6CFF,
            Turquoise = 0x38E8D0, Amber = 0xFFB830, Rose = 0xF078A8, Reed = 0x8CA848, Cattail = 0x7C4C2C, Pad = 0x58B458;
        var m = new Model { Dot = 1f / 14 };

        // Une peau de marais : écailles rondes, taches sombres sur le dos, ventre d'ocre à anneaux.
        Func<Pixel, Paint> Peau(int k) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 4 == 0 ? Seam : Belly;
            if (px.Face is Face.Left or Face.Right)
            {
                var low = (px.Y + 0.5f) / px.Rows;
                if (low < 0.22f) return px.X % 4 == 0 ? Seam : Belly;
                if (low is > 0.42f and < 0.56f && (px.X + k * 2) % 7 == 3) return new Paint(Turquoise, true);
                if (low > 0.76f) return BossGrain(px, 261 + k, 3) == 0 ? Night : Dark;
            }
            if (px.Face == Face.Top) return BossGrain(px, 262 + k, 3) == 0 ? Night : Dark;
            var row = px.Y / 3;
            var at = (px.X + row % 2 * 2) % 4;
            return px.Y % 3 == 0 ? (at == 0 ? Dark : Moss) : at == 0 ? Dark : Pelt.Grain((px.X + row % 2 * 2) / 4, row, 260 + k, 5) == 0 ? Light : Moss;
        };
        // Une nageoire ou une collerette tendue sur des baleines claires.
        Func<Vector2, float, Paint> Collerette(int color, int rim) => (p, edge) =>
            edge < 0.06f ? new Paint(rim, true)
            : MathF.Abs(MathF.IEEERemainder(MathF.Atan2(p.Y, p.X + 0.1f), 0.38f)) * (p.Length() + 0.1f) < 0.035f ? Ivory
            : p.Length() < 0.35f ? Pelt.Tone(color, 0.65f) : color;

        // ---------- Le corps, large et bas ----------
        m.Pivots[Limb.Body] = At(0, 1.4f, 0.2f);
        m.Beam(Limb.Body, At(0, 1.5f, -0.9f), At(0, 1.55f, 0.5f), 2.25f, 1.35f, Peau(0));
        m.Beam(Limb.Body, At(0, 1.55f, 0.2f), At(0, 1.3f, 1.7f), 1.9f, 1.15f, Peau(1));
        BossCaillou(m, Limb.Body, 0, 2.1f, 0.25f, 1.7f, 0.6f, 1.9f, Peau(2));

        // Le marais qu'elle porte : des nénuphars, des roseaux et des massettes.
        foreach (var (x, y, z, r, flower) in ((float, float, float, float, bool)[])
                 [(-0.62f, 2.34f, -0.1f, 0.46f, true), (0.55f, 2.42f, 0.55f, 0.5f, false), (-0.25f, 2.44f, 1.05f, 0.38f, false), (0.72f, 2.24f, -0.45f, 0.34f, true)])
        {
            MerPlat(m, Limb.Body, y, [new(x - r, z - r * 0.3f), new(x - r * 0.4f, z - r), new(x + r * 0.6f, z - r * 0.8f), new(x + r, z + r * 0.1f), new(x + r * 0.5f, z + r * 0.9f), new(x, z + r * 0.15f), new(x - r * 0.6f, z + r * 0.8f)],
                (p, edge) => edge < 0.05f ? Light : Pad);
            if (flower) Blossom(m, Limb.Body, At(x, y + 0.1f, z), At(0, 1, -0.3f), r * 0.55f, Rose, 0xFFD8E8, Amber);
        }
        foreach (var (x, z, h) in ((float, float, float)[])[(-0.3f, 0.25f, 1.5f), (-0.12f, 0.45f, 1.05f), (0.18f, 0.9f, 1.35f), (0.34f, 1.05f, 0.9f), (-0.55f, 0.75f, 1.0f), (0.05f, 0.1f, 0.85f)])
        {
            var tip = At(x * 1.3f, 2.3f + h, z + 0.15f);
            m.Beam(Limb.Body, At(x, 2.2f, z), tip, 0.07f, 0.07f, Flat(Reed));
            m.Beam(Limb.Body, Vector3.Lerp(At(x, 2.2f, z), tip, 0.7f), Vector3.Lerp(At(x, 2.2f, z), tip, 0.94f), 0.17f, 0.17f, Flat(Cattail));
            m.Box(Limb.Body, tip + At(0, 0.03f, 0), At(0.08f, 0.08f, 0.08f), Shine(Turquoise));
        }

        // ---------- La queue ----------
        Vector3[] tail = [At(0, 1.3f, 1.55f), At(0, 0.95f, 2.45f), At(0, 0.62f, 3.25f), At(0, 0.42f, 4.0f), At(0, 0.34f, 4.7f), At(0, 0.46f, 5.3f)];
        float[] thick = [1.1f, 0.85f, 0.62f, 0.44f, 0.28f];
        for (var i = 0; i < 5; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            m.Pivots[limb] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var t = thick[i];
            m.Beam(limb, tail[i] - d * t * 0.25f, tail[i + 1] + d * t * 0.2f, t, t * 0.9f, Peau(3 + i));
            var length = (tail[i + 1] - tail[i]).Length();
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            m.Sheet(limb, tail[i] + up * t * 0.38f, d, up,
                [new(0, 0), new(length * 0.4f, t * 0.62f), new(length * 0.55f, t * 0.3f), new(length * 0.95f, t * 0.5f), new(length, -0.02f)],
                (p, edge) => edge < 0.04f ? new Paint(Violet, true) : Flesh);
        }
        MerDebout(m, Limb.Tail5, 0, [new(5.0f, 0.5f), new(5.6f, 1.15f), new(5.75f, 0.72f), new(6.3f, 0.66f), new(5.75f, 0.42f), new(5.85f, 0.04f), new(5.25f, 0.34f)], Collerette(Flesh, Violet));

        // ---------- Les têtes ----------
        // « style » : 0 la reine au milieu, 1 la tête aux voiles, 2 la tête cornue.
        void Tete(Limb limb, Limb jaw, Vector3 h, float size, int style)
        {
            var eyes = style == 0 ? Violet : style == 1 ? Turquoise : Amber;
            Vector3 H(float x, float y, float z) => h + At(x, y, z) * size;
            m.Box(limb, H(0, 0.04f, -0.3f), At(0.82f, 0.56f, 0.74f) * size, px =>
            {
                if (px.Face == Face.Bottom) return Mouth;
                if (px.Face is Face.Left or Face.Right)
                {
                    // Un regard étroit sous une arcade sombre.
                    int u = px.X - 2, v = px.Y - px.Rows / 2;
                    if (v == 1 && u is >= -1 and <= 4) return Ink;
                    if (v == 0 && u is >= 0 and <= 3) return u == 1 ? Ink : new Paint(eyes, true);
                    if (v == -1 && u is >= 0 and <= 3) return Night;
                }
                return Peau(10 + style)(px);
            });
            m.Beam(limb, H(0, 0.06f, -0.6f), H(0, -0.04f, -1.32f), 0.56f * size, 0.34f * size, px => px.Face == Face.Bottom ? Mouth : Peau(13 + style)(px));
            m.Box(limb, H(0, 0.34f, -0.45f), At(0.9f, 0.14f, 0.5f) * size, Flat(Dark));
            foreach (var side in (float[])[-1, 1])
            {
                m.Box(limb, H(side * 0.14f, 0.16f, -1.24f), At(0.12f, 0.1f, 0.14f) * size, Flat(Night));
                foreach (var (x, z, len) in ((float, float, float)[])[(0.2f, -1.22f, 0.36f), (0.25f, -0.92f, 0.18f), (0.34f, -0.62f, 0.26f)])
                    m.Beam(limb, H(side * x, -0.16f, z), H(side * (x + 0.02f), -0.16f - len, z - 0.03f), 0.09f * size, 0.09f * size, px => px.Along > 0.7f ? 0xFFFFFF : Ivory);
            }
            // La mâchoire du bas et sa langue.
            m.Beam(jaw, H(0, -0.3f, -0.05f), H(0, -0.56f, -1.18f), 0.56f * size, 0.18f * size, px => px.Face == Face.Top ? Mouth : px.Face == Face.Bottom ? Belly : Peau(16)(px));
            m.Beam(jaw, H(0, -0.28f, -0.2f), H(0, -0.45f, -1.02f), 0.2f * size, 0.06f * size, px => px.Along > 0.6f ? new Paint(Rose, true) : (Paint)Flesh);
            foreach (var side in (float[])[-1, 1])
            {
                m.Beam(jaw, H(side * 0.22f, -0.5f, -1.1f), H(side * 0.23f, -0.24f, -1.11f), 0.09f * size, 0.09f * size, px => px.Along > 0.6f ? 0xFFFFFF : Ivory);
                m.Beam(jaw, H(side * 0.22f, -0.42f, -0.66f), H(side * 0.23f, -0.24f, -0.66f), 0.07f * size, 0.07f * size, Flat(Ivory));
                switch (style)
                {
                    case 0: // La reine : une couronne de bois de saule, et des joues en éventail.
                        m.Beam(limb, H(side * 0.28f, 0.34f, -0.3f), H(side * 0.62f, 0.95f, 0.05f), 0.17f * size, 0.17f * size, Flat(Bone));
                        m.Beam(limb, H(side * 0.62f, 0.95f, 0.05f), H(side * 0.7f, 1.45f, 0.45f), 0.11f * size, 0.11f * size, Flat(Ivory));
                        m.Beam(limb, H(side * 0.55f, 0.84f, -0.02f), H(side * 1.02f, 1.12f, -0.12f), 0.09f * size, 0.09f * size, px => px.Along > 0.6f ? new Paint(Violet, true) : (Paint)Ivory);
                        m.Sheet(limb, H(side * 0.4f, -0.05f, -0.1f), Vector3.Normalize(At(side * 0.86f, 0, 0.5f)), Vector3.UnitY,
                            [new(0, 0.28f * size), new(0.62f * size, 0.5f * size), new(0.5f * size, 0.14f * size), new(0.86f * size, -0.1f * size), new(0.46f * size, -0.18f * size), new(0.5f * size, -0.52f * size), new(0, -0.26f * size)],
                            Collerette(0x7C48C0, Violet));
                        break;
                    case 1: // La tête aux voiles : de grandes nageoires et des barbillons.
                        m.Sheet(limb, H(side * 0.38f, 0, -0.25f), Vector3.Normalize(At(side * 0.7f, 0, 0.72f)), Vector3.UnitY,
                            [new(0, 0.3f * size), new(0.55f * size, 0.95f * size), new(0.66f * size, 0.5f * size), new(1.2f * size, 0.42f * size), new(0.8f * size, 0.02f * size), new(1.02f * size, -0.42f * size), new(0.44f * size, -0.3f * size), new(0, -0.26f * size)],
                            Collerette(0x208C90, Turquoise));
                        m.Beam(limb, H(side * 0.22f, -0.1f, -1.2f), H(side * 0.72f, -0.55f, -1.15f), 0.07f * size, 0.07f * size, Flat(Light));
                        m.Beam(limb, H(side * 0.72f, -0.55f, -1.15f), H(side * 0.82f, -0.98f, -0.8f), 0.05f * size, 0.05f * size, px => px.Along > 0.5f ? new Paint(Turquoise, true) : (Paint)Light);
                        break;
                    default: // La cornue : deux cornes de bélier et des épines au menton.
                        m.Beam(limb, H(side * 0.36f, 0.3f, -0.2f), H(side * 0.72f, 0.66f, 0.2f), 0.26f * size, 0.26f * size, px => (int)(px.Along * 4) % 2 == 0 ? Bone : Ivory);
                        m.Beam(limb, H(side * 0.72f, 0.66f, 0.2f), H(side * 0.95f, 0.36f, 0.45f), 0.2f * size, 0.2f * size, px => (int)(px.Along * 4) % 2 == 0 ? Bone : Ivory);
                        m.Beam(limb, H(side * 0.95f, 0.36f, 0.45f), H(side * 1.02f, 0.02f, 0.05f), 0.13f * size, 0.13f * size, px => px.Along > 0.5f ? new Paint(Amber, true) : (Paint)Ivory);
                        m.Beam(limb, H(side * 0.36f, -0.18f, -0.3f), H(side * 0.76f, -0.36f, 0.1f), 0.12f * size, 0.12f * size, Flat(Bone));
                        break;
                }
            }
            if (style == 0)
            {
                BossCristal(m, limb, H(0, 0.34f, -0.34f), At(0, 0.34f, -0.1f) * size, 0.2f * size, Violet);
                m.Beam(limb, H(0, 0.28f, -1.1f), H(0, 0.56f, -1.3f), 0.14f * size, 0.14f * size, Flat(Ivory));
            }
        }
        // Une crête le long du cou.
        void Cou(Limb limb, Vector3 a, Vector3 b, float t, int color, int rim, int k)
        {
            var d = Vector3.Normalize(b - a);
            m.Beam(limb, a - d * t * 0.25f, b + d * t * 0.25f, t, t, Peau(k));
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            var length = (b - a).Length();
            m.Sheet(limb, a + back * t * 0.4f, d, back,
                [new(0, 0), new(length * 0.3f, t * 0.55f), new(length * 0.45f, t * 0.22f), new(length * 0.8f, t * 0.5f), new(length, 0)],
                (p, edge) => edge < 0.04f ? new Paint(rim, true) : color);
        }

        // La reine, au milieu : trois articulations et sa mâchoire mobile.
        Vector3[] middle = [At(0, 1.9f, -0.6f), At(0, 3.05f, -1.15f), At(0, 4.25f, -0.95f), At(0, 4.95f, -1.55f)];
        Limb[] joints = [Limb.Head, Limb.Neck2];
        for (var i = 0; i < 2; i++)
        {
            m.Pivots[joints[i]] = middle[i];
            Cou(joints[i], middle[i], middle[i + 1], 0.8f - i * 0.12f, 0x7C48C0, Violet, 20 + i);
        }
        m.Pivots[Limb.Neck3] = middle[2];
        Cou(Limb.Neck3, middle[2], middle[3], 0.54f, 0x7C48C0, Violet, 22);
        m.Pivots[Limb.Skull] = middle[3] + At(0, -0.2f, -0.1f);
        Tete(Limb.Neck3, Limb.Skull, middle[3], 1.1f, 0);

        // Les deux sœurs, sur les côtés.
        foreach (var side in (float[])[-1, 1])
        {
            Limb low = side < 0 ? Limb.LegFL : Limb.LegFR, high = side < 0 ? Limb.KneeFL : Limb.KneeFR, head = side < 0 ? Limb.PawFL : Limb.PawFR;
            Vector3[] neck = [At(side * 0.75f, 1.65f, -0.7f), At(side * 1.85f, 2.35f, -1.25f), At(side * 2.25f, 3.3f, -1.2f), At(side * 2.35f, 3.55f, -1.95f)];
            var color = side < 0 ? 0x208C90 : 0xD8782C;
            var rim = side < 0 ? Turquoise : Amber;
            m.Pivots[low] = neck[0];
            Cou(low, neck[0], neck[1], 0.66f, color, rim, 23);
            m.Pivots[high] = neck[1];
            Cou(high, neck[1], neck[2], 0.54f, color, rim, 24);
            Cou(high, neck[2], neck[3], 0.46f, color, rim, 25);
            m.Pivots[head] = neck[3];
            Tete(head, head, neck[3], 0.9f, side < 0 ? 1 : 2);
        }

        // ---------- Quatre pattes palmées ----------
        Vector2 shoulder = new(-0.55f, 1.35f), elbow = new(-0.2f, 0.75f), wrist = new(-0.75f, 0.2f);
        Vector2 hip = new(1.15f, 1.3f), knee = new(0.75f, 0.75f), ankle = new(1.3f, 0.2f);
        void Patte(Limb upper, Limb lower, float side, float x, Vector2 top, Vector2 mid, Vector2 end)
        {
            var a = At(side * (x - 0.35f), top.Y, top.X);
            var b = At(side * (x + 0.2f), mid.Y, mid.X);
            var c = At(side * (x + 0.15f), end.Y, end.X);
            m.Pivots[upper] = a;
            m.Pivots[lower] = b;
            m.Beam(upper, a, b, 0.66f, 0.72f, Peau(30));
            m.Beam(lower, b, c, 0.46f, 0.5f, Peau(31));
            m.Box(lower, At(c.X, 0.14f, end.X - 0.16f), At(0.6f, 0.28f, 0.56f), Peau(32));
            MerPlat(m, lower, 0.07f, [new(c.X - 0.3f, end.X - 0.3f), new(c.X - 0.52f, end.X - 0.95f), new(c.X - 0.18f, end.X - 0.72f), new(c.X, end.X - 1.08f),
                new(c.X + 0.18f, end.X - 0.72f), new(c.X + 0.52f, end.X - 0.95f), new(c.X + 0.3f, end.X - 0.3f)], (p, edge) => edge < 0.04f ? Seam : Dark);
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(lower, At(c.X + toe * 0.2f, 0.14f, end.X - 0.4f), At(c.X + toe * 0.46f, 0.07f, end.X - 1.0f), 0.12f, 0.12f, px => px.Along > 0.7f ? Ivory : Moss);
        }
        foreach (var side in (float[])[-1, 1])
        {
            Patte(side < 0 ? Limb.WingL : Limb.WingR, side < 0 ? Limb.WingTipL : Limb.WingTipR, side, 1.35f, shoulder, elbow, wrist);
            Patte(side < 0 ? Limb.LegBL : Limb.LegBR, side < 0 ? Limb.KneeBL : Limb.KneeBR, side, 1.25f, hip, knee, ankle);
        }

        m.Scale(HydreSize);
        float Lever(Anim anim, float f) => anim switch
        {
            Anim.Sommeil => (-0.55f + MathF.Sin(f * 0.9f) * 0.02f) * HydreSize,
            Anim.Marche => MathF.Abs(MathF.Sin(f * MathF.PI)) * 0.14f - 0.05f,
            _ => MathF.Sin(f * 1.5f) * 0.06f,
        };
        return new(Species.HydreRoseaux, "Hydre des roseaux",
            "Trois sœurs d'un seul corps, qui veillent sur un souvenir au fond des marais. Tant qu'une tête reste éveillée, les autres se relèvent.",
            2.2f, 5f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => Lever(anim, f),
            Moves = (limb, anim, f) =>
            {
                var asleep = anim == Anim.Sommeil;
                // Quelle tête, et à quel étage du cou.
                var (neck, level) = limb switch
                {
                    Limb.Head => (0, 0), Limb.Neck2 => (0, 1), Limb.Neck3 => (0, 2),
                    Limb.LegFL => (-1, 0), Limb.KneeFL => (-1, 1), Limb.PawFL => (-1, 2),
                    Limb.LegFR => (1, 0), Limb.KneeFR => (1, 1), Limb.PawFR => (1, 2), _ => (9, 0),
                };
                // Les têtes frappent l'une après l'autre.
                float Strike(int which) => anim == Anim.Fuite ? BossCoup(f + (which + 1) / 2.1f, 0.7f) : 0;
                if (neck != 9)
                {
                    var phase = neck * 2.1f;
                    var strike = Strike(neck);
                    if (asleep)
                    {
                        var breath = MathF.Sin(f * 0.9f + phase) * 0.02f;
                        return neck == 0
                            ? new(level switch { 0 => -0.95f, 1 => -0.95f, _ => 1.75f } + breath, level == 0 ? 0.2f : 0.35f)
                            : new(level switch { 0 => -0.5f, 1 => -0.68f, _ => 1.12f } + breath, level == 0 ? neck * -0.25f : neck * 0.2f);
                    }
                    var sway = MathF.Sin(f * (anim == Anim.Marche ? MathF.PI : 1.1f) + phase - level * 0.8f);
                    var nod = MathF.Sin(f * 1.6f + phase - level * 0.9f);
                    if (anim == Anim.Fuite)
                    {
                        var ready = MathF.Sin(MathF.Min(1, (f + (neck + 1) / 2.1f) * 0.7f % 1 / 0.6f) * MathF.PI);
                        return new(level switch { 0 => ready * 0.2f - strike * 0.55f, 1 => ready * 0.25f - strike * 0.55f, _ => -ready * 0.35f + strike * 0.85f }, level == 2 ? 0 : neck * -0.1f * strike);
                    }
                    if (anim == Anim.Curieux)
                        return new(level == 0 ? 0.08f + nod * 0.03f : level == 1 ? 0.06f : -0.1f + nod * 0.08f, level == 2 ? -neck * 0.2f + sway * 0.12f : neck * 0.08f);
                    return new(nod * 0.06f, sway * (level == 2 ? -0.16f : 0.13f), level == 2 ? MathF.Sin(f * 0.6f + phase) * 0.12f : 0);
                }
                if (limb == Limb.Skull)
                    return new(asleep ? 0f : anim switch
                    {
                        Anim.Fuite => -0.25f - Strike(0) * 0.55f,
                        Anim.Curieux => -0.45f - MathF.Sin(f * 9) * 0.05f,
                        _ => -MathF.Max(0, MathF.Sin(f * 0.9f)) * 0.22f,
                    }, 0);
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail5 ? limb - Limb.Tail2 + 1 : -1;
                if (k >= 0)
                {
                    var rate = anim switch { Anim.Fuite => 5f, Anim.Marche => MathF.PI, Anim.Sommeil => 0.5f, _ => 1.3f };
                    var amp = asleep ? 0.015f : anim == Anim.Fuite ? 0.2f : 0.11f;
                    // Couchée, la queue se relève juste assez pour reposer sur le sol.
                    return new LimbPose(asleep && k == 0 ? -0.17f : 0, MathF.Sin(f * rate - k * 0.8f) * amp + (asleep ? 0.25f : 0));
                }
                var (part, front, left) = limb switch
                {
                    Limb.WingL => (0, true, true), Limb.WingTipL => (1, true, true), Limb.WingR => (0, true, false), Limb.WingTipR => (1, true, false),
                    Limb.LegBL => (0, false, true), Limb.KneeBL => (1, false, true), Limb.LegBR => (0, false, false), Limb.KneeBR => (1, false, false),
                    _ => (-1, false, false),
                };
                if (part < 0) return default(LimbPose);
                var (top, mid, end) = front ? (shoulder, elbow, wrist) : (hip, knee, ankle);
                var (back, lift) = anim == Anim.Marche ? Gait.Foot(f * 0.5f + (left == front ? 0 : 0.5f), 0.75f, 0.35f) : (0f, 0f);
                // Couchée, elle étale ses pattes.
                var spread = asleep ? front ? -0.3f : 0.2f : 0;
                var target = end + new Vector2(back + spread, lift - Lever(anim, f) / HydreSize);
                // Le pied tourne avec la jambe : on le remonte d'autant que ses doigts plongeraient.
                var turned = target;
                for (var pass = 0; pass < 4; pass++)
                {
                    var (up, down) = Gait.Reach(top, mid, end, turned);
                    var tilt = MathF.Sin(up + down);
                    turned = target + new Vector2(0, tilt < 0 ? -tilt * 0.95f : tilt * 0.2f);
                }
                return BossPatte(part, top, mid, end, turned);
            },
        };
    }
}
