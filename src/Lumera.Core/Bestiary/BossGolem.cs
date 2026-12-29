using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — le golem-montagne : un géant de pierre qu'on escalade jusqu'au cœur.</summary>
public static partial class Creatures
{
    private const float GolemSize = 3;

    private static CreatureModel GolemMontagneModel()
    {
        const int Stone = 0x7C7488, Light = 0x9C94A4, Dark = 0x4C4660, Warm = 0x8C7C74, WarmLight = 0xAC9C8C, WarmDark = 0x5C4C50,
            Moss = 0x4E8C48, Leaf = 0x2E7458, Trunk = 0x6C4A34, Deep = 0x161024, Glow = 0x38E8D0, Violet = 0x9B6CFF,
            Amber = 0xFFC040, Water = 0x7CC8E8, Foam = 0xE8F8FF;
        var m = new Model { Dot = 1f / 14 };
        Func<Pixel, Paint> Roc(int s) => BossRoc(s, Stone, Light, Dark, Moss);
        Func<Pixel, Paint> Nu(int s) => BossRoc(s, Stone, Light, Dark);
        Func<Pixel, Paint> Brun(int s) => BossRoc(s, Warm, WarmLight, WarmDark, Moss);
        Func<Pixel, Paint> Veine(int s) => BossRoc(s, Stone, Light, Dark, Moss, Glow);

        // Sur les membres penchés, pas de mousse : leur « dessus » est tourné vers l'avant.
        Func<Pixel, Paint> Membre(int s) => BossRoc(s, Stone, Light, Dark);
        Func<Pixel, Paint> Terre(int s) => BossRoc(s, Warm, WarmLight, WarmDark);
        Func<Pixel, Paint> Rune(int s) => BossRoc(s, Stone, Light, Dark, -1, Glow);

        // Un pin : un tronc et des étages de plus en plus petits.
        void Pin(Limb limb, float x, float y, float z, float h)
        {
            m.Beam(limb, At(x, y - 0.1f, z), At(x, y + h * 0.4f, z), h * 0.12f, h * 0.12f, Flat(Trunk));
            for (var i = 0; i < 4; i++)
            {
                var w = h * (0.56f - i * 0.12f);
                m.Box(limb, At(x, y + h * (0.36f + i * 0.18f), z), At(w, h * 0.13f, w),
                    px => BossGrain(px, 90 + i, 4, 2) == 0 ? Pelt.Tone(Leaf, 1.35f) : Leaf);
            }
        }

        // ---------- Le bassin et le torse ----------
        m.Pivots[Limb.Body] = At(0, 2.7f, 0.3f);
        BossCaillou(m, Limb.Body, 0, 2.6f, 0.35f, 3, 1.3f, 1.9f, Brun(1));
        BossCaillou(m, Limb.Body, 0, 3.5f, 0.1f, 3.5f, 1.4f, 2.3f, Veine(2));
        // La grande cage de pierre, penchée en avant.
        BossCaillou(m, Limb.Body, 0, 4.9f, 0.05f, 5.1f, 2.1f, 2.8f, Roc(3));
        // Le cœur : une porte de côtes de pierre autour d'un cristal violet.
        m.Box(Limb.Body, At(0, 4.55f, -1.34f), At(1.5f, 1.3f, 0.12f), Flat(Deep));
        BossCristal(m, Limb.Body, At(0, 4.3f, -1.38f), At(0, 0.42f, -0.06f), 0.42f, Violet);
        BossCristal(m, Limb.Body, At(-0.2f, 4.15f, -1.36f), At(-0.3f, 0.2f, -0.05f), 0.18f, Glow);
        BossCristal(m, Limb.Body, At(0.22f, 4.2f, -1.36f), At(0.3f, 0.28f, -0.05f), 0.18f, Glow);
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Body, At(side * 1.25f, 4.05f + i * 0.48f, -1.3f), At(side * 0.5f, 3.9f + i * 0.5f, -1.6f), 0.26f, 0.3f, Nu(4 + i));
            // Les épaulières : de gros blocs où poussent des pins.
            BossCaillou(m, Limb.Body, side * 2.75f, 5.75f, 0, 1.9f, 1.4f, 2.1f, Brun(8));
            BossCaillou(m, Limb.Body, side * 3.0f, 6.35f, 0.3f, 1.2f, 0.7f, 1.3f, Roc(9));
            Pin(Limb.Body, side * 3.05f, 6.65f, 0.35f, 1.15f);
            Pin(Limb.Body, side * 2.55f, 6.35f, -0.5f, 0.7f);
            BossCristal(m, Limb.Body, At(side * 3.4f, 6.0f, -0.4f), At(side * 0.55f, 0.75f, -0.2f), 0.26f, side < 0 ? Glow : Violet);
        }

        // ---------- La montagne sur le dos ----------
        BossCaillou(m, Limb.Body, 0, 6.05f, 0.55f, 3.8f, 1.1f, 2.6f, Roc(10));
        BossCaillou(m, Limb.Body, -0.25f, 6.95f, 0.85f, 2.7f, 1.0f, 2.0f, Brun(11));
        BossCaillou(m, Limb.Body, 0.15f, 7.75f, 1.0f, 1.8f, 0.9f, 1.4f, Roc(12));
        BossCaillou(m, Limb.Body, -0.1f, 8.45f, 1.1f, 1.0f, 0.8f, 0.9f, Nu(13));
        BossCaillou(m, Limb.Body, -0.1f, 8.95f, 1.15f, 0.55f, 0.55f, 0.55f, BossRoc(14, 0xE8E8F4, 0xFFFFFF, 0xC0C4DC));
        Pin(Limb.Body, 1.4f, 6.5f, 1.25f, 1.3f);
        Pin(Limb.Body, -1.45f, 6.5f, 0.2f, 0.95f);
        Pin(Limb.Body, 0.9f, 7.3f, 0.35f, 0.85f);
        Pin(Limb.Body, -1.2f, 7.4f, 1.3f, 1.2f);
        Pin(Limb.Body, 0.55f, 8.15f, 1.45f, 0.75f);
        // Le petit autel des veilleurs, près du sommet : deux montants et un linteau.
        foreach (var x in (float[])[-0.95f, -0.35f])
            m.Box(Limb.Body, At(x, 7.75f, 0.1f), At(0.16f, 0.7f, 0.16f), Flat(0xCFC4AC));
        m.Box(Limb.Body, At(-0.65f, 8.15f, 0.1f), At(0.94f, 0.16f, 0.24f), Flat(0xE0D6C0));
        m.Box(Limb.Body, At(-0.65f, 7.75f, 0.1f), At(0.18f, 0.18f, 0.18f), Shine(Amber));
        // L'escalier de corniches dans le dos, pour grimper.
        for (var i = 0; i < 9; i++)
        {
            var x = i % 2 == 0 ? -0.55f : 0.55f;
            var y = 2.6f + i * 0.47f;
            var z = i < 3 ? 1.35f + i * 0.08f : i < 7 ? 1.65f : 2.0f - (i - 7) * 0.2f;
            m.Box(Limb.Body, At(x, y, z), At(0.85f, 0.2f, 0.55f), Brun(15 + i));
        }
        // La cascade qui tombe de l'épaule.
        m.Sheet(Limb.Body, At(1.75f, 0, 1.9f), Vector3.UnitX, Vector3.UnitY,
            [new(-0.22f, 6.4f), new(0.24f, 6.4f), new(0.34f, 4.6f), new(0.5f, 2.6f), new(0.14f, 2.9f), new(-0.08f, 2.3f), new(-0.34f, 2.8f), new(-0.3f, 4.8f)],
            (p, edge) => new(Pelt.Grain((int)(p.X * 14), (int)(p.Y * 4), 5, 4) == 0 || p.Y < 2.9f ? Foam : Water, true));
        // Les lianes qui pendent sous la cage, avec leurs fruits de lumière.
        for (var i = 0; i < 8; i++)
        {
            var x = -2.3f + i * 0.65f;
            if (MathF.Abs(x) < 0.7f) continue;
            var len = 0.7f + i * 37 % 5 * 0.2f;
            m.Beam(Limb.Body, At(x, 4.0f, -1.0f), At(x, 4.0f - len, -1.05f), 0.08f, 0.08f, Flat(Leaf));
            m.Box(Limb.Body, At(x, 3.95f - len, -1.05f), At(0.16f, 0.2f, 0.16f), Shine(i % 2 == 0 ? Glow : Violet));
        }

        // ---------- La tête ----------
        m.Pivots[Limb.Head] = At(0, 5.5f, -1.0f);
        BossCaillou(m, Limb.Head, 0, 5.95f, -1.8f, 2.1f, 1.15f, 1.5f, Nu(30));
        m.Box(Limb.Head, At(0, 6.48f, -1.9f), At(2.3f, 0.42f, 1.55f), Roc(31)); // l'arcade
        m.Box(Limb.Head, At(0, 5.85f, -2.58f), At(0.42f, 0.7f, 0.3f), Nu(32)); // le nez
        // Le palais : au fond de la gueule, le passage qui mène au cœur.
        m.Box(Limb.Head, At(0, 5.26f, -1.7f), At(1.5f, 0.3f, 1.2f), px => px.Face is Face.Bottom or Face.Near ? Deep : Dark);
        m.Box(Limb.Head, At(0, 4.75f, -1.3f), At(1.4f, 1.0f, 0.2f), px =>
        {
            if (px.Face != Face.Near) return Deep;
            float dx = (px.X + 0.5f) / px.Columns - 0.5f, dy = (px.Y + 0.5f) / px.Rows - 0.45f, d = dx * dx + dy * dy * 1.4f;
            return d < 0.012f ? new Paint(0xD8C4FF, true) : d < 0.035f ? new Paint(Violet, true) : d < 0.07f ? 0x3C2470 : Deep;
        });
        foreach (var x in (float[])[-0.62f, -0.28f, 0.28f, 0.62f])
            m.Box(Limb.Head, At(x, 5.08f, -2.36f), At(0.2f, 0.34f, 0.2f), BossRoc(33, 0xD8D0C0, 0xF0EADC, 0xA89C90));
        foreach (var side in (float[])[-1, 1])
        {
            // Les joues et les tempes, avec une corne de pierre.
            BossCaillou(m, Limb.Head, side * 0.98f, 5.45f, -1.75f, 0.55f, 1.3f, 1.2f, Brun(34));
            m.Beam(Limb.Head, At(side * 0.95f, 6.45f, -1.7f), At(side * 1.75f, 7.0f, -1.55f), 0.42f, 0.42f, Nu(35));
            m.Beam(Limb.Head, At(side * 1.72f, 6.98f, -1.55f), At(side * 1.95f, 7.55f, -1.7f), 0.24f, 0.24f, Nu(36));
            // La paupière de pierre : on ne voit qu'elle quand il dort.
            m.Box(Limb.Head, At(side * 0.6f, 6.08f, -2.545f), At(0.62f, 0.2f, 0.08f), Flat(Dark));
        }
        // La barbe de mousse.
        foreach (var x in (float[])[-1.05f, -0.82f, 0.82f, 1.05f])
            m.Sheet(Limb.Head, At(x, 5.0f, -2.2f), Vector3.UnitX, Vector3.UnitY,
                [new(-0.14f, 0), new(0.14f, 0), new(0.1f, -0.6f), new(0.03f, -0.3f), new(-0.02f, -0.95f), new(-0.08f, -0.45f)],
                (p, edge) => p.Y < -0.65f ? new Paint(Glow, true) : (Paint)Moss);
        Pin(Limb.Head, 0.45f, 6.66f, -1.55f, 0.7f);

        // La mâchoire : elle s'ouvre assez pour qu'on y entre.
        m.Pivots[Limb.Neck2] = At(0, 5.1f, -1.2f);
        m.Box(Limb.Neck2, At(0, 4.3f, -1.95f), At(1.9f, 0.5f, 1.35f), px => px.Face == Face.Top ? Deep : Brun(37)(px));
        foreach (var x in (float[])[-0.6f, -0.2f, 0.2f, 0.6f])
            m.Box(Limb.Neck2, At(x, 4.66f, -2.5f), At(0.2f, MathF.Abs(x) > 0.4f ? 0.42f : 0.26f, 0.18f), BossRoc(38, 0xD8D0C0, 0xF0EADC, 0xA89C90));
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Neck2, At(side * 0.92f, 4.75f, -1.7f), At(0.22f, 0.6f, 0.7f), Nu(39));
        // La langue : un chemin de pierres lumineuses.
        for (var i = 0; i < 3; i++)
            m.Box(Limb.Neck2, At(i % 2 == 0 ? -0.1f : 0.12f, 4.57f, -2.2f + i * 0.34f), At(0.3f, 0.06f, 0.24f), Shine(Glow));

        // Les yeux : deux fentes d'ambre, étroites et calmes. Cachées quand il dort.
        m.Pivots[Limb.Neck3] = m.Pivots[Limb.Neck2];
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Neck3, At(side * 0.6f, 6.08f, -2.6f), At(0.5f, 0.13f, 0.06f), Shine(Amber));
            m.Box(Limb.Neck3, At(side * 0.55f, 6.08f, -2.635f), At(0.13f, 0.13f, 0.03f), Shine(0xFFF4C8));
        }

        // ---------- Les bras : longs, aux poings énormes ----------
        Vector2 shoulder = new(0, 5.4f), elbow = new(0.35f, 3.45f), wrist = new(-0.75f, 1.45f);
        foreach (var side in (float[])[-1, 1])
        {
            Limb up = side < 0 ? Limb.LegFL : Limb.LegFR, fore = side < 0 ? Limb.KneeFL : Limb.KneeFR, hand = side < 0 ? Limb.PawFL : Limb.PawFR;
            var s = At(side * 3.05f, shoulder.Y, shoulder.X);
            var e = At(side * 3.6f, elbow.Y, elbow.X);
            var w = At(side * 3.6f, wrist.Y, wrist.X);
            m.Pivots[up] = s;
            m.Pivots[fore] = e;
            m.Pivots[hand] = w;
            m.Beam(up, s, e, 1.05f, 1.05f, Rune(40));
            BossCaillou(m, up, e.X, e.Y, e.Z, 1.25f, 1.1f, 1.25f, Brun(41));
            m.Beam(fore, e, w, 1.2f, 1.2f, Membre(42));
            m.Beam(fore, Vector3.Lerp(e, w, 0.35f), Vector3.Lerp(e, w, 0.92f), 1.45f, 1.45f, Rune(43));
            // La mousse s'accroche au-dessus des poignets.
            m.Box(fore, At(w.X, 2.55f, (elbow.X + wrist.X) / 2 - 0.1f), At(1.3f, 0.18f, 1.0f), Brun(47));
            BossCristal(m, fore, Vector3.Lerp(e, w, 0.45f) + At(side * 0.55f, 0.2f, 0), At(side * 0.55f, 0.65f, 0.15f), 0.24f, Glow);
            // Le poing et ses doigts.
            BossCaillou(m, hand, w.X, 1.0f, wrist.X - 0.15f, 1.55f, 1.2f, 1.6f, Nu(44));
            for (var k = -1; k <= 1; k++)
            {
                m.Box(hand, At(w.X + k * 0.48f, 0.66f, wrist.X - 0.98f), At(0.42f, 0.66f, 0.42f), Brun(45 + k));
                m.Box(hand, At(w.X + k * 0.48f, 0.38f, wrist.X - 0.9f), At(0.36f, 0.3f, 0.36f), Nu(48 + k));
            }
            m.Box(hand, At(w.X - side * 0.85f, 0.75f, wrist.X - 0.35f), At(0.42f, 0.5f, 0.7f), Brun(50));
        }

        // ---------- Les jambes ----------
        Vector2 hip = new(0.35f, 2.65f), knee = new(-0.2f, 1.6f), ankle = new(0.3f, 0.55f);
        foreach (var side in (float[])[-1, 1])
        {
            Limb thigh = side < 0 ? Limb.LegBL : Limb.LegBR, shin = side < 0 ? Limb.KneeBL : Limb.KneeBR, foot = side < 0 ? Limb.PawBL : Limb.PawBR;
            var x = side * 1.45f;
            m.Pivots[thigh] = At(x, hip.Y, hip.X);
            m.Pivots[shin] = At(x, knee.Y, knee.X);
            m.Pivots[foot] = At(x, ankle.Y, ankle.X);
            m.Beam(thigh, At(x, hip.Y + 0.1f, hip.X), At(x, knee.Y, knee.X), 1.3f, 1.3f, Terre(52));
            BossCaillou(m, shin, x, knee.Y, knee.X - 0.2f, 1.15f, 0.8f, 0.9f, Brun(53));
            m.Beam(shin, At(x, knee.Y, knee.X), At(x, ankle.Y - 0.1f, ankle.X), 1.15f, 1.15f, Rune(54));
            m.Box(foot, At(x, 0.32f, ankle.X - 0.3f), At(1.6f, 0.64f, 1.7f), Nu(55));
            for (var k = -1; k <= 1; k++)
                m.Box(foot, At(x + k * 0.52f, 0.22f, ankle.X - 1.3f), At(0.44f, 0.44f, 0.44f), Brun(56 + k));
        }

        m.Scale(GolemSize);
        float Lever(Anim anim, float f) => anim switch
        {
            Anim.Sommeil => -1.35f * GolemSize + MathF.Sin(f * 0.8f) * 0.08f,
            Anim.Marche => -0.12f * GolemSize + MathF.Abs(MathF.Sin(f * MathF.PI)) * 0.3f,
            Anim.Fuite => (-0.1f - BossDoux(f * 0.5f % 1, 0.62f, 0.72f) * (1 - BossDoux(f * 0.5f % 1, 0.82f, 1)) * 0.55f) * GolemSize,
            _ => MathF.Sin(f * 1.3f) * 0.07f,
        };
        return new(Species.GolemMontagne, "Golem-montagne",
            "Un géant endormi qui porte une montagne. On grimpe les corniches de son dos et on entre par sa gueule jusqu'au cœur de cristal.",
            2.1f, 3f, m.Pivots)
        {
            Triangles = m.Tris,
            Shows = (limb, anim) => limb != Limb.Neck3 || anim != Anim.Sommeil,
            Bob = (anim, f) => Lever(anim, f),
            Moves = (limb, anim, f) =>
            {
                var drop = -Lever(anim, f) / GolemSize;
                var slam = anim == Anim.Fuite ? BossCoup(f, 0.5f) : 0;
                var left = limb is Limb.LegFL or Limb.KneeFL or Limb.PawFL or Limb.LegBL or Limb.KneeBL or Limb.PawBL;
                var (part, leg) = limb switch
                {
                    Limb.LegBL or Limb.LegBR => (0, true), Limb.KneeBL or Limb.KneeBR => (1, true), Limb.PawBL or Limb.PawBR => (2, true),
                    Limb.LegFL or Limb.LegFR => (0, false), Limb.KneeFL or Limb.KneeFR => (1, false), Limb.PawFL or Limb.PawFR => (2, false), _ => (-1, false),
                };
                if (part >= 0 && leg)
                {
                    var (back, lift) = anim == Anim.Marche ? Gait.Foot(f * 0.5f + (left ? 0 : 0.5f), 0.9f, 0.4f) : (0f, 0f);
                    // Endormi, les pieds avancent un peu pour laisser plier les genoux.
                    var forward = anim == Anim.Sommeil ? -0.7f : 0;
                    return BossPatte(part, hip, knee, ankle, ankle + new Vector2(back + forward, lift + drop));
                }
                if (part >= 0)
                {
                    if (anim == Anim.Sommeil) return BossPatte(part, shoulder, elbow, wrist, wrist + new Vector2(-1.1f, drop + 0.05f));
                    if (anim == Anim.Fuite)
                    {
                        // Les deux poings levés au-dessus de la tête, puis abattus devant lui.
                        var rest = wrist + new Vector2(-0.6f, drop);
                        var high = new Vector2(-2.0f, 7.0f);
                        return BossPatte(part, shoulder, elbow, wrist, Vector2.Lerp(rest, high, slam));
                    }
                    var swing = anim == Anim.Marche ? MathF.Sin(f * MathF.PI + (left ? MathF.PI : 0)) : 0;
                    var breathe = anim == Anim.Curieux ? 0 : MathF.Sin(f * 1.3f) * 0.04f;
                    var target = anim == Anim.Curieux
                        ? wrist + new Vector2(-0.9f, 1.3f + MathF.Sin(f * 2) * 0.2f)
                        : wrist + new Vector2(swing * 0.6f, breathe + MathF.Abs(swing) * 0.2f);
                    return BossPatte(part, shoulder, elbow, wrist, target);
                }
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.42f + MathF.Sin(f * 0.8f) * 0.02f, 0.12f),
                        Anim.Curieux => new(0.22f + MathF.Sin(f * 9) * 0.02f, MathF.Sin(f * 0.8f) * 0.12f),
                        Anim.Fuite => new(0.2f - slam * 0.1f, 0),
                        Anim.Marche => new(MathF.Sin(f * MathF.Tau) * 0.04f, MathF.Sin(f * MathF.PI) * 0.07f),
                        _ => new(MathF.Sin(f * 0.7f) * 0.05f, MathF.Sin(f * 0.45f) * 0.3f),
                    };
                var jaw = anim switch
                {
                    Anim.Sommeil => 0f, Anim.Curieux => -0.55f - MathF.Sin(f * 9) * 0.04f, Anim.Fuite => -0.4f,
                    _ => -0.08f - MathF.Max(0, MathF.Sin(f * 0.6f)) * 0.12f,
                };
                if (limb == Limb.Neck2) return new(jaw, 0);
                if (limb == Limb.Neck3) return new(-jaw, 0);
                return default(LimbPose);
            },
        };
    }
}
