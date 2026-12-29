using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — la guivre des cavernes : un long serpent cuirassé, sans yeux, qui entend la pioche.</summary>
public static partial class Creatures
{
    private const float GuivreSize = 2.5f;

    private static CreatureModel GuivreCavernesModel()
    {
        const int Hide = 0x6A5270, Light = 0x8E7292, Dark = 0x3C2C4C, Belly = 0xD8B49C, Seam = 0xA87C74, Plate = 0x7E747C,
            PlateLight = 0xA89CA4, PlateDark = 0x4A4254, Horn = 0xD8CCB0, HornDark = 0x8C7C68, Mouth = 0x6C1834, Flesh = 0xB83458,
            Ember = 0xF8842C, Gold = 0xFFC850, Violet = 0x9B6CFF, Silver = 0xC8D8F0;
        var m = new Model { Dot = 1f / 14 };

        // De grosses écailles sur les flancs, un ventre en anneaux clairs, une rangée de braises.
        Func<Pixel, Paint> Peau(int k) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 4 == 0 ? Seam : Belly;
            if (px.Face is Face.Left or Face.Right)
            {
                var low = (px.Y + 0.5f) / px.Rows;
                if (low < 0.24f) return px.X % 4 == 0 ? Seam : Belly;
                if (low is > 0.34f and < 0.46f && (px.X + k) % 6 is 1 or 2) return new Paint((px.X + k) % 6 == 1 ? Gold : Ember, true);
            }
            var row = px.Y / 3;
            var at = (px.X + row % 2 * 2) % 5;
            if (px.Y % 3 == 0) return at == 0 ? Dark : Hide;
            return at == 0 ? Dark : Pelt.Grain((px.X + row % 2 * 2) / 5, row, 210 + k, 5) == 0 ? Light : Hide;
        };
        Func<Pixel, Paint> Cuirasse(int k) => BossRoc(220 + k, Plate, PlateLight, PlateDark);
        Func<Pixel, Paint> Corne = px => (int)(px.Along * 6) % 3 == 2 ? HornDark : Horn;

        // Un tronçon de serpent : la chair, puis la plaque de pierre sur l'échine et son épine.
        void Troncon(Limb limb, Vector3 a, Vector3 b, float t, int k, bool spike = true)
        {
            var d = Vector3.Normalize(b - a);
            m.Beam(limb, a - d * t * 0.22f, b + d * t * 0.22f, t, t * 0.94f, Peau(k));
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Z < -0.01f && MathF.Abs(up.Y) < 0.8f) up = -up;
            if (up.Y < 0 && MathF.Abs(up.Y) >= 0.8f) up = -up;
            m.Beam(limb, Vector3.Lerp(a, b, 0.06f) + up * t * 0.43f, Vector3.Lerp(a, b, 0.86f) + up * t * 0.5f, t * 0.76f, t * 0.24f, Cuirasse(k));
            if (!spike) return;
            var root = Vector3.Lerp(a, b, 0.6f) + up * t * 0.55f;
            var back = Vector3.Normalize(up + d * (limb >= Limb.Tail ? 0.7f : -0.7f));
            m.Beam(limb, root, root + back * t * 0.5f, t * 0.16f, t * 0.2f, Corne);
            m.Beam(limb, root + back * t * 0.46f, root + back * t * 0.72f, t * 0.08f, t * 0.09f, Flat(Horn));
        }

        // ---------- Le poitrail, posé au sol ----------
        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        Troncon(Limb.Body, At(0, 0.95f, 0.95f), At(0, 1.0f, 0.15f), 1.3f, 1);
        Troncon(Limb.Body, At(0, 1.0f, 0.15f), At(0, 1.25f, -0.6f), 1.42f, 2);
        // Des filons arrachés à la roche, restés plantés dans ses épaules.
        foreach (var side in (float[])[-1, 1])
        {
            BossCristal(m, Limb.Body, At(side * 0.55f, 1.55f, 0.1f), At(side * 0.55f, 0.55f, 0.25f), 0.24f, Silver);
            BossCristal(m, Limb.Body, At(side * 0.62f, 1.4f, 0.5f), At(side * 0.45f, 0.3f, 0.35f), 0.17f, Violet);
        }

        // ---------- Le cou dressé ----------
        Vector3[] neck = [At(0, 1.2f, -0.45f), At(0, 2.25f, -1.05f), At(0, 3.3f, -0.95f), At(0, 3.95f, -1.55f)];
        Limb[] necks = [Limb.Head, Limb.Neck2];
        for (var i = 0; i < 2; i++)
        {
            m.Pivots[necks[i]] = neck[i];
            Troncon(necks[i], neck[i], neck[i + 1], 1.02f - i * 0.16f, 3 + i);
        }
        m.Pivots[Limb.Neck3] = neck[2];
        Troncon(Limb.Neck3, neck[2], neck[3], 0.72f, 6, false);

        // ---------- La tête : un casque de pierre, pas d'yeux ----------
        var h = neck[3];
        Vector3 H(float x, float y, float z) => h + At(x, y, z);
        m.Box(Limb.Neck3, H(0, 0.04f, -0.4f), At(1.04f, 0.66f, 0.9f), px =>
        {
            if (px.Face == Face.Bottom) return Mouth;
            // Trois fossettes qui sentent les vibrations, sous le bord du casque.
            if (px.Face is Face.Left or Face.Right && px.Y is 3 or 4 && px.X % 4 is 1 or 2) return new Paint(px.Y == 4 ? 0xD8C4FF : Violet, true);
            return Peau(7)(px);
        });
        m.Box(Limb.Neck3, H(0, 0.45f, -0.45f), At(1.16f, 0.28f, 1.02f), Cuirasse(8));
        m.Box(Limb.Neck3, H(0, 0.62f, -0.3f), At(0.7f, 0.18f, 0.72f), Cuirasse(9));
        m.Beam(Limb.Neck3, H(0, 0.14f, -0.75f), H(0, -0.04f, -1.62f), 0.66f, 0.42f, px => px.Face == Face.Bottom ? Mouth : Peau(10)(px));
        m.Beam(Limb.Neck3, H(0, 0.4f, -0.8f), H(0, 0.2f, -1.66f), 0.46f, 0.2f, Cuirasse(11));
        // La corne-foreuse du museau.
        m.Beam(Limb.Neck3, H(0, 0.24f, -1.5f), H(0, 0.62f, -1.92f), 0.3f, 0.3f, Corne);
        m.Beam(Limb.Neck3, H(0, 0.6f, -1.9f), H(0, 0.92f, -2.08f), 0.15f, 0.15f, Flat(Horn));
        foreach (var side in (float[])[-1, 1])
        {
            // Les crocs du haut.
            foreach (var (x, z, len) in ((float, float, float)[])[(0.24f, -1.5f, 0.46f), (0.27f, -1.2f, 0.24f), (0.38f, -0.85f, 0.34f)])
                m.Beam(Limb.Neck3, H(side * x, -0.18f, z), H(side * (x + 0.04f), -0.18f - len, z - 0.06f), 0.11f, 0.11f, px => px.Along > 0.7f ? 0xFFF8EC : Horn);
            // Deux cornes couchées en arrière.
            m.Beam(Limb.Neck3, H(side * 0.4f, 0.55f, -0.3f), H(side * 0.78f, 0.98f, 0.45f), 0.26f, 0.26f, Corne);
            m.Beam(Limb.Neck3, H(side * 0.76f, 0.96f, 0.42f), H(side * 0.8f, 1.02f, 1.05f), 0.13f, 0.13f, Flat(Horn));
            // Les grandes oreilles en éventail, qui écoutent la pioche.
            m.Sheet(Limb.Neck3, H(side * 0.52f, 0, -0.3f), Vector3.Normalize(At(side * 0.82f, 0, 0.57f)), Vector3.UnitY,
                [new(0, 0.3f), new(0.45f, 0.86f), new(0.62f, 0.55f), new(1.2f, 0.62f), new(0.98f, 0.18f), new(1.34f, -0.18f), new(0.86f, -0.24f), new(0.92f, -0.66f), new(0.45f, -0.42f), new(0, -0.3f)],
                (p, edge) =>
                {
                    var angle = MathF.Atan2(p.Y, p.X + 0.05f);
                    if (MathF.Abs(MathF.IEEERemainder(angle, 0.42f)) * (p.Length() + 0.1f) < 0.04f) return Horn;
                    if (edge < 0.08f) return new Paint(Ember, true);
                    return p.Length() < 0.5f ? Flesh : 0x8C2850;
                });
            // Des barbillons sensibles.
            m.Beam(Limb.Neck3, H(side * 0.3f, -0.05f, -1.45f), H(side * 0.82f, -0.35f, -1.6f), 0.08f, 0.08f, Flat(Light));
            m.Beam(Limb.Neck3, H(side * 0.82f, -0.35f, -1.6f), H(side * 1.08f, -0.85f, -1.2f), 0.06f, 0.06f, px => px.Along > 0.6f ? new Paint(Violet, true) : (Paint)Light);
        }

        // La mâchoire du bas.
        m.Pivots[Limb.Skull] = H(0, -0.25f, -0.2f);
        m.Beam(Limb.Skull, H(0, -0.38f, -0.1f), H(0, -0.56f, -1.45f), 0.72f, 0.24f, px => px.Face == Face.Top ? Mouth : px.Face == Face.Bottom ? Belly : Peau(12)(px));
        m.Beam(Limb.Skull, H(0, -0.34f, -0.3f), H(0, -0.46f, -1.2f), 0.26f, 0.08f, px => px.Along > 0.6f ? new Paint(0xFF6888, true) : (Paint)Flesh);
        foreach (var side in (float[])[-1, 1])
        foreach (var (x, z, len) in ((float, float, float)[])[(0.28f, -1.34f, 0.38f), (0.3f, -1.0f, 0.22f), (0.31f, -0.62f, 0.28f)])
            m.Beam(Limb.Skull, H(side * x, -0.45f, z), H(side * (x + 0.02f), -0.45f + len, z), 0.1f, 0.1f, px => px.Along > 0.7f ? 0xFFF8EC : Horn);

        // ---------- La queue, qui serpente sur le sol ----------
        Vector3[] tail =
        [
            At(0, 0.95f, 0.95f), At(0.55f, 0.66f, 1.6f), At(1.3f, 0.55f, 1.95f), At(1.85f, 0.48f, 2.65f), At(1.55f, 0.42f, 3.45f),
            At(0.75f, 0.36f, 3.85f), At(-0.05f, 0.31f, 4.25f), At(-0.45f, 0.27f, 4.95f), At(-0.2f, 0.34f, 5.65f), At(0.3f, 0.6f, 6.1f),
        ];
        float[] thick = [1.14f, 1.02f, 0.92f, 0.82f, 0.72f, 0.62f, 0.52f, 0.42f, 0.32f];
        for (var i = 0; i < thick.Length; i++)
        {
            var limb = i == 0 ? Limb.Tail : Limb.Tail2 + (i - 1);
            m.Pivots[limb] = tail[i];
            Troncon(limb, tail[i], tail[i + 1], thick[i], 13 + i);
        }
        // Au bout, une massue de cristaux qu'elle fait tinter.
        var end = tail[^1];
        BossCaillou(m, Limb.Tail9, end.X, end.Y, end.Z, 0.5f, 0.45f, 0.5f, Cuirasse(30));
        foreach (var (way, color) in ((Vector3, int)[])[(At(0.15f, 0.7f, 0.25f), Silver), (At(0.6f, 0.2f, 0.2f), Violet), (At(-0.5f, 0.35f, 0.3f), Violet), (At(0.05f, 0.1f, 0.75f), Silver)])
            BossCristal(m, Limb.Tail9, end, way, 0.19f, color);

        // ---------- Les deux bras fouisseurs ----------
        Vector2 shoulder = new(-0.3f, 1.25f), elbow = new(0.25f, 1.85f), wrist = new(-0.75f, 0.45f);
        foreach (var side in (float[])[-1, 1])
        {
            Limb up = side < 0 ? Limb.LegFL : Limb.LegFR, fore = side < 0 ? Limb.KneeFL : Limb.KneeFR, hand = side < 0 ? Limb.PawFL : Limb.PawFR;
            var s = At(side * 0.62f, shoulder.Y, shoulder.X);
            var e = At(side * 1.5f, elbow.Y, elbow.X);
            var w = At(side * 1.65f, wrist.Y, wrist.X);
            m.Pivots[up] = s;
            m.Pivots[fore] = e;
            m.Pivots[hand] = w;
            m.Beam(up, s, e, 0.56f, 0.56f, Peau(32));
            BossCaillou(m, up, e.X, e.Y, e.Z, 0.66f, 0.6f, 0.66f, Cuirasse(33));
            m.Beam(up, e, e + At(side * 0.35f, 0.5f, 0.35f), 0.2f, 0.2f, Corne);
            m.Beam(fore, e, w, 0.6f, 0.6f, Peau(34));
            m.Beam(fore, Vector3.Lerp(e, w, 0.3f), Vector3.Lerp(e, w, 0.85f), 0.72f, 0.72f, Cuirasse(35));
            m.Box(hand, At(w.X, 0.3f, wrist.X - 0.2f), At(0.78f, 0.46f, 0.72f), Cuirasse(36));
            // Trois griffes en pioche.
            for (var k = -1; k <= 1; k++)
            {
                var root = At(w.X + k * 0.26f, 0.32f, wrist.X - 0.45f);
                var mid = root + At(k * 0.1f, 0.04f, -0.5f);
                m.Beam(hand, root, mid, 0.2f, 0.22f, Corne);
                m.Beam(hand, mid - At(0, 0, -0.04f), mid + At(k * 0.06f, -0.26f, -0.34f), 0.11f, 0.13f, Flat(Horn));
            }
        }

        m.Scale(GuivreSize);
        float Lever(Anim anim, float f) => anim switch
        {
            Anim.Sommeil => MathF.Sin(f * 0.9f) * 0.02f,
            Anim.Marche => MathF.Abs(MathF.Sin(f * MathF.PI)) * 0.15f,
            _ => MathF.Sin(f * 1.6f) * 0.05f,
        };
        return new(Species.GuivreCavernes, "Guivre des cavernes",
            "Aveugle mais à l'ouïe terrible : le bruit d'une pioche la réveille. Elle creuse la roche et garde les filons profonds.",
            3f, 7f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => Lever(anim, f),
            Moves = (limb, anim, f) =>
            {
                var asleep = anim == Anim.Sommeil;
                // L'attaque : le cou se ramasse en arrière, puis jaillit.
                var strike = anim == Anim.Fuite ? BossCoup(f, 0.6f) : 0;
                var wind = anim == Anim.Fuite ? MathF.Sin(MathF.Min(1, f * 0.6f % 1 / 0.6f) * MathF.PI) : 0;
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
                if (k >= 0)
                {
                    var rate = anim switch { Anim.Fuite => 5f, Anim.Marche or Anim.Vol => MathF.PI, Anim.Sommeil => 0.6f, _ => 1.2f };
                    var amp = anim switch { Anim.Fuite => 0.14f, Anim.Marche or Anim.Vol => 0.2f, Anim.Sommeil => 0.012f, Anim.Curieux => 0.04f, _ => 0.07f };
                    // Le bout de la queue se dresse et tremble quand elle écoute.
                    var rattle = anim == Anim.Curieux && k >= 6 ? MathF.Sin(f * 22) * 0.12f : 0;
                    return new LimbPose(0, MathF.Sin(f * rate - k * 0.8f) * amp + rattle);
                }
                var sway = MathF.Sin(f * (anim == Anim.Marche ? MathF.PI : 0.9f));
                switch (limb)
                {
                    case Limb.Head:
                        return asleep ? new(-0.88f, 0.35f) : anim switch
                        {
                            Anim.Fuite => new(wind * 0.3f - strike * 0.75f, 0),
                            Anim.Curieux => new(0.12f, MathF.Sin(f * 0.9f) * 0.3f),
                            _ => new(MathF.Sin(f * 1.4f) * 0.04f - (anim == Anim.Marche ? 0.2f : 0), sway * 0.16f),
                        };
                    case Limb.Neck2:
                        return asleep ? new(-0.82f, 0.55f) : anim switch
                        {
                            Anim.Fuite => new(wind * 0.3f - strike * 0.65f, 0),
                            Anim.Curieux => new(0.1f, MathF.Sin(f * 0.9f - 0.6f) * 0.2f),
                            _ => new(MathF.Sin(f * 1.4f - 0.8f) * 0.05f, sway * -0.08f),
                        };
                    case Limb.Neck3:
                        return asleep ? new(1.72f, 0.6f) : anim switch
                        {
                            Anim.Fuite => new(-wind * 0.45f + strike * 1.05f, 0),
                            // Elle penche la tête, une oreille vers le bruit.
                            Anim.Curieux => new(-0.1f, MathF.Sin(f * 0.9f - 1.2f) * 0.25f, MathF.Sin(f * 0.7f) * 0.42f),
                            _ => new(MathF.Sin(f * 1.4f - 1.6f) * 0.06f + (anim == Anim.Marche ? 0.2f : 0), sway * -0.12f),
                        };
                    case Limb.Skull:
                        return new(asleep ? 0f : anim switch
                        {
                            Anim.Fuite => -0.3f - strike * 0.55f,
                            Anim.Curieux => -0.1f - MathF.Max(0, MathF.Sin(f * 12)) * 0.08f,
                            _ => -0.1f - MathF.Max(0, MathF.Sin(f * 0.8f)) * 0.18f,
                        }, 0);
                }
                var (part, left) = limb switch
                {
                    Limb.LegFL => (0, true), Limb.KneeFL => (1, true), Limb.PawFL => (2, true),
                    Limb.LegFR => (0, false), Limb.KneeFR => (1, false), Limb.PawFR => (2, false), _ => (-1, false),
                };
                if (part < 0) return default(LimbPose);
                var (back, lift) = anim == Anim.Marche ? Gait.Foot(f * 0.5f + (left ? 0 : 0.5f), 1.1f, 0.45f) : (0f, 0f);
                var reach = asleep ? -0.3f : strike * -0.5f;
                return BossPatte(part, shoulder, elbow, wrist, wrist + new Vector2(back + reach, lift - Lever(anim, f) / GuivreSize));
            },
        };
    }
}
