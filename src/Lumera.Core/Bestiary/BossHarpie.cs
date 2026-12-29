using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — la harpie d'orage : une grande rapace au visage pâle et calme, couronnée d'éclairs.</summary>
public static partial class Creatures
{
    private const float HarpieSize = 2;

    private static CreatureModel HarpieOrageModel()
    {
        const int Storm = 0x60669A, Cloud = 0x929AC4, Pale = 0xC4C8E0, White = 0xF4F6FF, Night = 0x34345A, Bolt = 0xFFE45C,
            BoltCore = 0xFFFBD0, Violet = 0x9B6CFF, Skin = 0xE8D8D4, Shade = 0xC0A8B0, Brow = 0x4C3C5C, Lip = 0x8C5470,
            Leg = 0xC89848, LegDark = 0x8C6430, Talon = 0x2C2434, Plum = 0x6A4A7C;
        var m = new Model { Dot = 1f / 18 };

        // Des plumes en rangées : une pointe claire, une ombre dessous.
        Func<Pixel, Paint> Plumes(int main, int tip, int shade) => px =>
        {
            var row = px.Y / 3;
            var at = (px.X + row % 2 * 2 + (int)px.Face) % 4;
            return px.Y % 3 == 0 ? (at is 1 or 2 ? tip : shade) : at == 0 ? shade : main;
        };
        var back = Plumes(Storm, Cloud, Night);
        var belly = Plumes(Pale, White, Cloud);
        var dark = Plumes(Night, Storm, Talon);

        // Une rémige : une longue plume effilée, à la nervure claire et au bout foudroyé.
        void Remige(Limb limb, Vector3 root, Vector3 tip, Vector3 across, float width, int main) =>
            m.Flap(limb, root, tip, across, width, (t, s, edge) =>
                t > 0.82f ? new Paint(t > 0.92f ? BoltCore : Bolt, true)
                : MathF.Abs(s) < 0.03f ? Pale
                : edge < 0.035f ? Night
                : t > 0.6f && MathF.Abs(MathF.IEEERemainder(t * 3 + MathF.Abs(s) * 4, 0.5f)) < 0.07f ? Plum : main);

        // La voilure : des bandes de plumes, un bord sombre et un éclair brisé qui la traverse.
        Func<Vector2, float, Paint> Voilure(float zag) => (p, edge) =>
        {
            if (edge < 0.05f) return Cloud;
            if (MathF.Abs(p.Y - zag - MathF.Abs(MathF.IEEERemainder(p.X, 0.5f)) * 1.1f) < 0.05f) return new Paint(Bolt, true);
            var band = (int)MathF.Floor((MathF.Abs(p.X) + MathF.Abs(p.Y) * 0.35f) / 0.22f) % 2;
            return MathF.Abs(MathF.IEEERemainder(p.Y * 2 + MathF.Abs(p.X), 0.34f)) < 0.04f ? Pale : band == 0 ? Cloud : Storm;
        };

        // ---------- Le corps, dressé comme celui d'un rapace ----------
        m.Pivots[Limb.Body] = At(0, 1.8f, 0);
        m.Beam(Limb.Body, At(0, 1.55f, 0.35f), At(0, 2.1f, -0.02f), 0.72f, 0.66f, back);
        m.Beam(Limb.Body, At(0, 1.95f, 0.04f), At(0, 2.65f, -0.2f), 0.9f, 0.7f, back);
        // Le plastron clair et le cœur d'orage.
        m.Beam(Limb.Body, At(0, 1.7f, -0.02f), At(0, 2.5f, -0.45f), 0.6f, 0.3f, belly);
        m.Beam(Limb.Body, At(0, 2.14f, -0.46f), At(0, 2.34f, -0.57f), 0.2f, 0.12f, Shine(Violet));
        m.Beam(Limb.Body, At(0, 2.2f, -0.54f), At(0, 2.28f, -0.6f), 0.09f, 0.08f, Shine(0xE0D0FF));
        // La collerette, en deux rangs de plumes.
        foreach (var side in (float[])[-1, 1])
        for (var i = 0; i < 4; i++)
        {
            var root = At(side * (0.08f + i * 0.11f), 2.72f - i * 0.02f, -0.36f + i * 0.09f);
            Remige(Limb.Body, root, root + At(side * (0.1f + i * 0.17f), -0.62f + i * 0.08f, -0.2f + i * 0.1f), At(1, 0, side * 0.5f), 0.26f, i % 2 == 0 ? Pale : Cloud);
        }

        // ---------- La tête : un visage pâle sous un capuchon de plumes ----------
        m.Pivots[Limb.Head] = At(0, 2.72f, -0.22f);
        m.Beam(Limb.Head, At(0, 2.6f, -0.2f), At(0, 3.02f, -0.3f), 0.28f, 0.28f, belly);
        // Le visage : adulte et sobre, des yeux étroits et un nez droit.
        m.Box(Limb.Head, At(0, 3.23f, -0.42f), At(0.5f, 0.62f, 0.34f), px =>
        {
            if (px.Face != Face.Near) return Skin;
            float x = (px.X + 0.5f) / px.Columns, y = (px.Y + 0.5f) / px.Rows;
            var side = MathF.Abs(x - 0.5f);
            if (y is > 0.62f and < 0.72f && side is > 0.1f and < 0.4f) return Brow;
            if (y is > 0.5f and < 0.6f && side is > 0.12f and < 0.36f) return side is > 0.2f and < 0.29f ? new Paint(Violet, true) : new Paint(0xF4ECFF);
            if (y is > 0.2f and < 0.29f && side < 0.15f) return Lip;
            if (y is > 0.36f and < 0.62f && side < 0.06f) return x < 0.5f ? Shade : Skin;
            if (y < 0.1f || side > 0.42f) return Shade;
            return Skin;
        });
        m.Beam(Limb.Head, At(0, 3.3f, -0.6f), At(0, 3.17f, -0.67f), 0.07f, 0.07f, Flat(Skin));
        // Le diadème et le capuchon.
        m.Box(Limb.Head, At(0, 3.52f, -0.6f), At(0.54f, 0.08f, 0.05f), Flat(Night));
        m.Box(Limb.Head, At(0, 3.54f, -0.625f), At(0.12f, 0.16f, 0.05f), Shine(Bolt));
        m.Box(Limb.Head, At(0, 3.6f, -0.34f), At(0.64f, 0.22f, 0.56f), dark);
        m.Box(Limb.Head, At(0, 3.24f, -0.14f), At(0.62f, 0.7f, 0.28f), dark);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.31f, 3.28f, -0.34f), At(0.14f, 0.7f, 0.48f), back);
            // Les longues mèches qui encadrent le visage.
            Remige(Limb.Head, At(side * 0.32f, 3.2f, -0.52f), At(side * 0.46f, 2.45f, -0.6f), At(1, 0, 0), 0.2f, Storm);
            Remige(Limb.Head, At(side * 0.36f, 3.4f, -0.3f), At(side * 0.95f, 2.85f, 0.15f), At(0, 1, 0), 0.28f, Cloud);
        }
        // La crête d'éclairs : des lames brisées, couchées vers l'arrière.
        foreach (var (x, tall, length, lean) in ((float, float, float, float)[])[(0, 0.82f, 1.0f, 0), (-0.24f, 0.52f, 0.85f, -0.35f), (0.24f, 0.52f, 0.85f, 0.35f)])
            m.Sheet(Limb.Head, At(x, 3.62f, -0.45f), Vector3.Normalize(At(lean, 0, 1)), Vector3.UnitY,
                [new(0, 0), new(0.2f, tall * 0.55f), new(0.14f, tall * 0.55f), new(0.5f, tall), new(0.4f, tall * 0.62f), new(0.52f, tall * 0.62f),
                 new(length, tall * 0.72f), new(0.6f, tall * 0.38f), new(0.72f, tall * 0.36f), new(0.34f, 0)],
                (p, edge) => new(edge < 0.05f ? Bolt : BoltCore, true));

        // ---------- Les pattes et leurs serres ----------
        Vector2 hip = new(0.15f, 1.6f), knee = new(-0.3f, 1.05f), ankle = new(0.2f, 0.55f);
        foreach (var side in (float[])[-1, 1])
        {
            Limb thigh = side < 0 ? Limb.LegBL : Limb.LegBR, shin = side < 0 ? Limb.KneeBL : Limb.KneeBR, foot = side < 0 ? Limb.PawBL : Limb.PawBR;
            var x = side * 0.34f;
            m.Pivots[thigh] = At(x, hip.Y, hip.X);
            m.Pivots[shin] = At(x, knee.Y, knee.X);
            m.Pivots[foot] = At(x, ankle.Y, ankle.X);
            m.Beam(thigh, At(x, hip.Y + 0.12f, hip.X + 0.06f), At(x, knee.Y, knee.X), 0.34f, 0.42f, back);
            m.Beam(shin, At(x, knee.Y, knee.X), At(x, ankle.Y, ankle.X), 0.18f, 0.2f, px => (int)(px.Along * 6) % 2 == 0 ? Leg : LegDark);
            m.Beam(foot, At(x, ankle.Y, ankle.X), At(x, 0.13f, -0.05f), 0.15f, 0.15f, px => (int)(px.Along * 5) % 2 == 0 ? Leg : LegDark);
            foreach (var (dx, dz) in ((float, float)[])[(-0.24f, -0.46f), (0, -0.55f), (0.24f, -0.46f), (0, 0.38f)])
            {
                var toe = At(x + dx, 0.09f, -0.05f + dz);
                m.Beam(foot, At(x, 0.13f, -0.05f), toe, 0.1f, 0.11f, Flat(Leg));
                m.Beam(foot, toe, toe + At(dx * 0.2f, -0.07f, MathF.Sign(dz) * 0.15f), 0.07f, 0.07f, Flat(Talon));
            }
        }

        // ---------- La queue en éventail ----------
        m.Pivots[Limb.Tail] = At(0, 1.65f, 0.3f);
        foreach (var (x, y, z) in ((float, float, float)[])[(-0.75f, 0.75f, 1.55f), (-0.38f, 0.6f, 1.8f), (0, 0.5f, 1.9f), (0.38f, 0.6f, 1.8f), (0.75f, 0.75f, 1.55f)])
            Remige(Limb.Tail, At(x * 0.2f, 1.66f, 0.28f), At(x, y, z), At(1, 0, -x * 0.5f), 0.42f, x == 0 || MathF.Abs(x) > 0.6f ? Storm : Night);

        // ---------- Les ailes repliées : une cape de plumes ----------
        foreach (var side in (float[])[-1, 1])
        {
            var arm = side < 0 ? Limb.ArmL : Limb.ArmR;
            var shoulder = At(side * 0.48f, 2.55f, -0.08f);
            var elbow = At(side * 0.82f, 2.2f, 0.38f);
            var wrist = At(side * 0.82f, 2.82f, -0.34f);
            m.Pivots[arm] = shoulder;
            m.Beam(arm, shoulder, elbow, 0.3f, 0.32f, back);
            m.Beam(arm, elbow, wrist, 0.22f, 0.24f, back);
            for (var k = -1; k <= 1; k++)
                m.Beam(arm, wrist, wrist + At(side * (0.04f + k * 0.08f), 0.2f - k * 0.09f, -0.3f), 0.07f, 0.07f, Flat(Talon));
            m.Sheet(arm, At(side * 0.8f, 0, 0), Vector3.Normalize(At(side * 0.16f, 0, 1)), Vector3.UnitY,
                [new(-0.34f, 2.82f), new(0.4f, 2.3f), new(1.0f, 1.8f), new(1.8f, 0.7f), new(1.3f, 0.95f), new(1.15f, 0.7f), new(0.8f, 1.25f), new(0.55f, 1.05f), new(0.2f, 1.8f), new(-0.2f, 2.3f)],
                Voilure(1.4f));
            // Petites plumes sur le dessus, longues rémiges qui descendent derrière.
            for (var i = 0; i < 4; i++)
            {
                var root = Vector3.Lerp(wrist, elbow, i / 3f) + At(side * 0.1f, -0.05f, 0);
                Remige(arm, root, root + At(side * 0.1f, -0.85f - i * 0.08f, 0.5f + i * 0.1f), At(0, 0.3f, 1), 0.36f, Cloud);
            }
            for (var i = 0; i < 6; i++)
            {
                var root = Vector3.Lerp(wrist, elbow, i / 5f) + At(side * 0.02f * i, 0, 0.04f);
                var end = At(side * (1.25f - i * 0.11f), 0.95f - MathF.Sin(i * 0.6f) * 0.5f, 0.3f + i * 0.28f);
                Remige(arm, root, end, At(0, 0.45f, 1), 0.42f, i % 2 == 0 ? Storm : Night);
            }
        }

        // ---------- Les ailes déployées ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb wing = side < 0 ? Limb.WingL : Limb.WingR, hand = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            var shoulder = P(0.45f, 2.55f, -0.05f);
            var elbow = P(1.45f, 2.75f, 0.1f);
            var wrist = P(2.5f, 2.85f, -0.4f);
            m.Pivots[wing] = shoulder;
            m.Pivots[hand] = wrist;
            m.Beam(wing, shoulder, elbow, 0.34f, 0.28f, back);
            m.Beam(wing, elbow, wrist, 0.26f, 0.22f, back);
            for (var k = -1; k <= 1; k++)
                m.Beam(hand, wrist, wrist + P(0.1f + k * 0.1f, 0.05f, -0.34f + k * k * 0.08f), 0.07f, 0.07f, Flat(Talon));
            MerPlat(m, wing, 2.76f, [new(side * 0.45f, -0.2f), new(side * 1.45f, -0.02f), new(side * 2.52f, -0.45f), new(side * 2.55f, 1.3f), new(side * 2.25f, 1.0f),
                new(side * 1.95f, 1.32f), new(side * 1.65f, 0.98f), new(side * 1.3f, 1.2f), new(side * 1.0f, 0.82f), new(side * 0.6f, 0.95f), new(side * 0.42f, 0.35f)], Voilure(0.2f));
            var fan = new List<Vector2> { new(side * 2.45f, -0.45f) };
            for (var i = 0; i <= 6; i++)
            {
                var turn = i / 6f * 1.5f;
                var reach = 1.75f - i * 0.04f;
                if (i > 0) fan.Add(new(side * (2.5f + MathF.Cos(turn - 0.12f) * reach * 0.66f), -0.36f + MathF.Sin(turn - 0.12f) * reach * 0.66f));
                fan.Add(new(side * (2.5f + MathF.Cos(turn) * reach), -0.36f + MathF.Sin(turn) * reach));
            }
            fan.Add(new(side * 2.3f, 0.3f));
            MerPlat(m, hand, 2.77f, [.. fan], Voilure(0.1f));
            // Les couvertures, courtes et claires, puis les longues rémiges.
            for (var i = 0; i < 7; i++)
            {
                var x = 0.55f + i * 0.31f;
                var root = P(x, 2.8f + i * 0.012f, -0.1f - (i > 3 ? (i - 3) * 0.1f : 0));
                Remige(wing, root, root + P(0.1f + i * 0.03f, -0.05f, 0.85f), P(1, 0, 0), 0.4f, Cloud);
                Remige(wing, root + P(0, -0.07f, 0.1f), root + P(0.2f + i * 0.07f, -0.1f, 1.55f + MathF.Min(i, 3) * 0.08f), P(1, 0, 0), 0.42f, i % 2 == 0 ? Storm : Night);
            }
            for (var i = 0; i < 7; i++)
            {
                // Au bout, les rémiges s'ouvrent comme des doigts.
                var turn = i / 6f * 1.5f;
                var root = P(2.5f - i * 0.03f, 2.83f - i * 0.015f, -0.36f + i * 0.07f);
                var end = root + P(MathF.Cos(turn) * (2.4f - i * 0.1f), 0.12f - i * 0.04f, MathF.Sin(turn) * (2.1f - i * 0.05f));
                Remige(hand, root, end, P(-MathF.Sin(turn), 0, MathF.Cos(turn)), 0.4f, i % 2 == 0 ? Storm : Night);
                if (i < 4) Remige(hand, root + P(0, 0.05f, 0), Vector3.Lerp(root, end, 0.5f) + P(0, 0.05f, 0.1f), P(-MathF.Sin(turn), 0, MathF.Cos(turn)), 0.34f, Cloud);
            }
        }

        // ---------- La ronde d'éclairs autour d'elle ----------
        foreach (var (ring, radius, height, count) in ((Limb, float, float, int)[])[(Limb.LegFL, 1.7f, 1.35f, 4), (Limb.LegFR, 1.3f, 3.5f, 3)])
        {
            m.Pivots[ring] = At(0, height, 0);
            for (var i = 0; i < count; i++)
            {
                var a = i * MathF.Tau / count + height;
                var at = At(MathF.Cos(a) * radius, height, MathF.Sin(a) * radius);
                var along = At(-MathF.Sin(a), 0, MathF.Cos(a));
                m.Sheet(ring, at, along, Vector3.UnitY,
                    [new(-0.2f, 0.34f), new(0.08f, 0.34f), new(-0.02f, 0.06f), new(0.18f, 0.08f), new(-0.14f, -0.42f), new(-0.04f, -0.06f), new(-0.22f, -0.06f)],
                    (p, edge) => new(edge < 0.04f ? Bolt : BoltCore, true));
            }
        }

        m.Scale(HarpieSize);
        float Lever(Anim anim, float f) => anim switch
        {
            Anim.Sommeil => -0.55f * HarpieSize + MathF.Sin(f * 1.1f) * 0.03f,
            Anim.Vol => 2.4f - MathF.Sin(f * 4) * 0.35f,
            Anim.Fuite => 2.2f + MathF.Sin(f * 3) * 0.9f,
            Anim.Marche => MathF.Abs(MathF.Sin(f * MathF.Tau)) * 0.16f - 0.1f,
            _ => MathF.Sin(f * 1.7f) * 0.05f,
        };
        return new(Species.HarpieOrage, "Harpie d'orage",
            "Elle niche au sommet des orages. Ses cris appellent la foudre et ses serres arrachent un veilleur à sa monture.",
            2.4f, 11f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => Lever(anim, f),
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => anim is Anim.Vol or Anim.Fuite or Anim.Curieux,
                Limb.ArmL or Limb.ArmR => anim is not (Anim.Vol or Anim.Fuite or Anim.Curieux),
                Limb.LegFL or Limb.LegFR => anim != Anim.Sommeil,
                _ => true,
            },
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.ArmL or Limb.WingL or Limb.WingTipL or Limb.LegBL or Limb.KneeBL or Limb.PawBL ? -1f : 1f;
                switch (limb)
                {
                    case Limb.LegFL or Limb.LegFR:
                        var spin = f * (anim is Anim.Fuite or Anim.Curieux ? 3.2f : MathF.PI / 2);
                        return new(0, limb == Limb.LegFL ? spin : -spin * 1.5f);
                    case Limb.WingL or Limb.WingR:
                        return anim switch
                        {
                            // Le bord d'attaque relevé : on voit la voilure de face.
                            Anim.Vol => new(0.5f + MathF.Sin(f * 4 + 1) * 0.15f, 0, side * (0.1f + MathF.Sin(f * 4) * 0.55f)),
                            // En piqué : les ailes hautes, tirées vers l'arrière.
                            Anim.Fuite => new(0.6f, side * -0.45f, side * (0.6f + MathF.Sin(f * 14) * 0.06f)),
                            // Ailes déployées pour impressionner.
                            _ => new(1.0f, 0, side * (0.45f + MathF.Sin(f * 9) * 0.05f)),
                        };
                    case Limb.WingTipL or Limb.WingTipR:
                        return anim switch
                        {
                            Anim.Vol => new(0, 0, side * (MathF.Sin(f * 4 - 1.1f) * 0.45f)),
                            Anim.Fuite => new(0, side * -0.5f, side * 0.15f),
                            _ => new(0, 0, side * (0.2f + MathF.Sin(f * 9 - 1) * 0.08f)),
                        };
                    case Limb.ArmL or Limb.ArmR:
                        return anim switch
                        {
                            // Elle s'enveloppe dans ses ailes.
                            Anim.Sommeil => new(-0.08f, side * -0.12f),
                            Anim.Marche => new(MathF.Sin(f * MathF.Tau) * 0.05f, 0, side * 0.08f),
                            _ => new(0, 0, side * MathF.Max(0, MathF.Sin(f * 1.7f)) * 0.07f),
                        };
                    case Limb.Head:
                        return anim switch
                        {
                            Anim.Sommeil => new(-0.5f + MathF.Sin(f * 1.1f) * 0.02f, 0.3f, 0.12f),
                            // Le cri : la tête rejetée en arrière.
                            Anim.Curieux => new(0.35f + MathF.Sin(f * 11) * 0.04f, MathF.Sin(f * 1.3f) * 0.2f),
                            Anim.Fuite => new(-0.3f, 0),
                            Anim.Marche => new(MathF.Sin(f * MathF.Tau * 2) * 0.05f, 0),
                            _ => new(MathF.Sin(f * 0.8f) * 0.06f, MathF.Sin(f * 0.55f) * 0.45f, MathF.Sin(f * 0.37f) * 0.14f),
                        };
                    case Limb.Tail:
                        return anim switch
                        {
                            Anim.Vol => new(0.45f + MathF.Sin(f * 4 - 1.6f) * 0.15f, 0),
                            Anim.Fuite => new(0.6f, MathF.Sin(f * 9) * 0.1f),
                            Anim.Sommeil => new(-0.22f, 0),
                            _ => new(MathF.Sin(f * 1.7f) * 0.06f, MathF.Sin(f * 0.9f) * 0.14f),
                        };
                }
                var part = limb switch { Limb.LegBL or Limb.LegBR => 0, Limb.KneeBL or Limb.KneeBR => 1, Limb.PawBL or Limb.PawBR => 2, _ => -1 };
                if (part < 0) return default(LimbPose);
                // En vol, les pattes pendent ; en piqué, les serres partent devant.
                if (anim == Anim.Vol) return new(part == 0 ? -0.35f : part == 1 ? -0.35f : -0.5f + MathF.Sin(f * 4) * 0.1f, 0);
                if (anim == Anim.Fuite) return new(part == 0 ? 0.55f : part == 1 ? 0.45f : -0.35f - BossCoup(f, 0.7f) * 0.5f, 0);
                var (step, lift) = anim == Anim.Marche ? Gait.Foot(f + (side < 0 ? 0 : 0.5f), 0.7f, 0.3f) : (0f, 0f);
                return BossPatte(part, hip, knee, ankle, ankle + new Vector2(step, lift - Lever(anim, f) / HarpieSize));
            },
        };
    }
}
