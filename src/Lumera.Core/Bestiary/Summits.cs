using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Pics et brume.</summary>
public static partial class Creatures
{
    private static CreatureModel[] SummitsBeasts() => [YetiDouxModel(), ChevreNuageModel(), AigleTonnerreModel(), LoupGivreModel(), SalamandreBrumeModel()];

    // ---------- Outils des Pics de Brume ----------

    /// <summary>Un pelage long : des mèches verticales qui tombent, décalées d'une colonne à l'autre.</summary>
    private static Func<Pixel, Paint> SummitShag(int main, int light, int dark, int salt) => px =>
    {
        if (px.Face == Face.Bottom) return dark;
        var fall = (px.Y + Pelt.Grain(px.X + (int)px.Face * 29, 0, salt, 6)) / 6;
        var strand = Pelt.Grain(px.X + (int)px.Face * 29, fall, salt + 1, 9);
        return strand <= 1 ? light : strand == 2 ? dark : main;
    };

    /// <summary>Une frange en dents de scie qui pend d'un point à un autre (poils longs).</summary>
    private static void SummitFringe(Model m, Limb limb, Vector3 from, Vector3 to, float drop, int main, int tip)
    {
        var along = to - from;
        var length = along.Length();
        along /= length;
        var teeth = Math.Max(2, (int)MathF.Round(length / 0.1f));
        var step = length / teeth;
        var outline = new List<Vector2> { new(0, 0.05f), new(length, 0.05f), new(length, -drop * 0.3f) };
        for (var i = teeth - 1; i >= 0; i--)
        {
            outline.Add(new((i + 0.6f) * step, -drop * (i % 3 == 1 ? 1f : i % 3 == 2 ? 0.72f : 0.86f)));
            outline.Add(new(i * step, -drop * 0.3f));
        }
        m.Sheet(limb, from, along, Vector3.UnitY, [.. outline], (p, edge) => p.Y < -drop * 0.55f ? tip : main);
    }

    /// <summary>Un cristal penché : un fût, puis une pointe qui luit.</summary>
    private static void SummitCrystal(Model m, Limb limb, Vector3 root, Vector3 tip, float thick, int body, int shine)
    {
        var mid = Vector3.Lerp(root, tip, 0.66f);
        m.Beam(limb, root, mid, thick, thick * 0.86f, px => px.X % 4 == 1 ? new Paint(shine, true) : px.Face is Face.Top or Face.Left ? body : Pelt.Tone(body, 0.78f));
        m.Beam(limb, Vector3.Lerp(root, tip, 0.62f), tip, thick * 0.46f, thick * 0.46f, _ => new Paint(shine, true));
    }

    // ---------- Yéti doux ----------

    private static CreatureModel YetiDouxModel()
    {
        const int Coat = 0x5A6CB4, Light = 0x8FA2E0, Dark = 0x3C4886, Night = 0x2A3062, Muzzle = 0xF2D6C0, Shade = 0xD8AC9C,
            Pad = 0x3E3458, Silver = 0xDCE8F4, SilverDark = 0x93A8C8, Glim = 0x6CF4E0, Pine = 0x2E8864, Leaf = 0x5CCA8C,
            Bark = 0x6A4A48, Ink = 0x1C1836, Amber = 0xFFB440;
        var m = new Model();
        var fur = SummitShag(Coat, Light, Dark, 130);
        var furDark = SummitShag(Dark, Coat, Night, 134);

        // Le corps : des hanches, un large torse et la bosse des épaules.
        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Box(Limb.Body, At(0, 0.92f, 0.05f), At(0.84f, 0.5f, 0.6f), furDark);
        m.Box(Limb.Body, At(0, 1.4f, 0), At(1.1f, 0.62f, 0.74f), px =>
        {
            // Le poitrail clair, en bavette, et quelques lucioles dans les poils.
            if (px.Face == Face.Near)
            {
                var x = MathF.Abs(px.X - (px.Columns - 1) / 2f);
                var half = 5 + px.Y * 0.35f + Pelt.Grain(px.X, 3, 131, 3);
                if (x < half && px.Y < px.Rows - 3) return Pelt.Grain(px.X, px.Y / 4, 132, 5) == 0 ? Shade : Muzzle;
            }
            if (px.Face is Face.Left or Face.Right && px.Y % 7 == 3 && (px.X + px.Y) % 9 == 2) return new(Glim, true);
            return fur(px);
        });
        m.Box(Limb.Body, At(0, 1.75f, 0.13f), At(0.88f, 0.3f, 0.58f), fur);
        // Les franges qui tombent du torse et des hanches.
        SummitFringe(m, Limb.Body, At(-0.56f, 1.16f, -0.385f), At(-0.2f, 1.16f, -0.385f), 0.24f, Coat, Light);
        SummitFringe(m, Limb.Body, At(0.2f, 1.16f, -0.385f), At(0.56f, 1.16f, -0.385f), 0.24f, Coat, Light);
        SummitFringe(m, Limb.Body, At(-0.56f, 1.15f, 0.385f), At(0.56f, 1.15f, 0.385f), 0.3f, Coat, Light);
        foreach (var side in (float[])[-1, 1])
        {
            SummitFringe(m, Limb.Body, At(side * 0.565f, 1.14f, -0.36f), At(side * 0.565f, 1.14f, 0.36f), 0.24f, Dark, Coat);
            SummitFringe(m, Limb.Body, At(side * 0.435f, 0.74f, -0.24f), At(side * 0.435f, 0.74f, 0.34f), 0.18f, Dark, Coat);
        }
        SummitFringe(m, Limb.Body, At(-0.42f, 0.74f, -0.26f), At(0.42f, 0.74f, -0.26f), 0.16f, Dark, Coat);

        // Un pin penché a pris racine sur son épaule droite.
        Vector3 root = At(0.24f, 1.86f, 0.22f), bend = At(0.34f, 2.14f, 0.3f), top = At(0.52f, 2.42f, 0.34f);
        m.Beam(Limb.Body, root, bend, 0.09f, 0.09f, Pelt.Solid(Bark, Night, 2));
        m.Beam(Limb.Body, bend, top, 0.06f, 0.06f, Pelt.Solid(Bark, Night, 3));
        foreach (var (center, half, high) in ((Vector3, float, float)[])[(Vector3.Lerp(root, bend, 0.85f), 0.3f, 0.2f), (Vector3.Lerp(bend, top, 0.5f), 0.23f, 0.18f), (top, 0.16f, 0.2f)])
        {
            Vector2[] needles =
            [
                new(-half, -0.04f), new(-half * 0.55f, 0), new(-half * 0.6f, -0.07f), new(-half * 0.2f, -0.02f), new(0, -0.08f), new(half * 0.25f, -0.02f),
                new(half * 0.65f, -0.07f), new(half * 0.55f, 0), new(half, -0.04f), new(half * 0.35f, high * 0.55f), new(0, high), new(-half * 0.35f, high * 0.55f),
            ];
            Paint Needle(Vector2 p, float edge) => edge < 0.03f ? Leaf : Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32) / 2, 133, 11) == 0 ? new Paint(Glim, true) : Pine;
            m.Sheet(Limb.Body, center, Vector3.UnitX, Vector3.UnitY, needles, Needle);
            m.Sheet(Limb.Body, center + At(0, 0.004f, 0), Vector3.UnitZ, Vector3.UnitY, needles, Needle);
        }
        // Des éclats de lunargent de l'autre côté.
        SummitCrystal(m, Limb.Body, At(-0.26f, 1.84f, 0.2f), At(-0.42f, 2.24f, 0.34f), 0.13f, Silver, Glim);
        SummitCrystal(m, Limb.Body, At(-0.14f, 1.84f, 0.32f), At(-0.14f, 2.1f, 0.54f), 0.1f, Silver, Glim);
        SummitCrystal(m, Limb.Body, At(-0.34f, 1.82f, 0.08f), At(-0.56f, 2.04f, 0.06f), 0.09f, Silver, Glim);

        // La tête : un masque pêche, de gros sourcils de poils et un regard paisible.
        m.Pivots[Limb.Head] = At(0, 1.66f, -0.26f);
        m.Box(Limb.Head, At(0, 1.87f, -0.46f), At(0.625f, 0.56f, 0.47f), px =>
        {
            if (px.Face != Face.Near) return fur(px);
            if (Craft.Gaze(px, 4, 8, Amber, Ink) is { } eye) return eye;
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (x < 2 || px.Y > 12 || px.Y < 1 || px.Y > 11 && x > 6 || x == 2 && px.Y is < 3 or > 9) return fur(px);
            // La bouche, un sourire tranquille.
            if (px.Y == 3 && x >= 6 || px.Y == 4 && x == 5) return Pad;
            if (px.Y is 5 or 6 && x is 3 or 4) return 0xF0A8B0;
            return px.Y < 2 || x == 2 ? Shade : Muzzle;
        });
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.035f, 2.0f, -0.71f), At(side * 0.29f, 2.03f, -0.69f), 0.075f, 0.075f, SummitShag(Light, Silver, Coat, 135));
            // Deux petites défenses.
            m.Box(Limb.Head, At(side * 0.085f, 1.735f, -0.702f), At(0.04f, 0.085f, 0.03f), _ => 0xFFF8EC);
            // Des cornes de lunargent enroulées, au bout lumineux.
            Vector3[] horn = [At(side * 0.22f, 2.08f, -0.46f), At(side * 0.44f, 2.22f, -0.4f), At(side * 0.58f, 2.1f, -0.28f), At(side * 0.55f, 1.9f, -0.3f), At(side * 0.57f, 1.84f, -0.5f)];
            for (var i = 0; i < 4; i++)
                m.Beam(Limb.Head, horn[i], horn[i + 1], 0.13f - i * 0.022f, 0.13f - i * 0.022f,
                    px => i == 3 && px.Along > 0.4f ? new Paint(Glim, true) : px.X % 3 == 0 ? SilverDark : Silver);
            m.Flap(Limb.Head, At(side * 0.29f, 1.86f, -0.42f), At(side * 0.5f, 1.72f, -0.4f), Vector3.UnitY, 0.19f,
                (t, s, edge) => edge < 0.04f ? Coat : Shade);
            // Les favoris et la barbe.
            m.Tuft(Limb.Head, At(side * 0.29f, 1.74f, -0.66f), At(side * 0.46f, 1.48f, -0.62f), Vector3.UnitX, 0.17f, Coat, Light);
            m.Tuft(Limb.Head, At(side * 0.1f, 1.62f, -0.67f), At(side * 0.18f, 1.35f, -0.66f), Vector3.UnitX, 0.15f, Light, Silver);
        }
        m.Box(Limb.Head, At(0, 1.832f, -0.715f), At(0.15f, 0.095f, 0.07f), px => px.Face == Face.Top ? 0x6A5A80 : Pad);
        m.Tuft(Limb.Head, At(0, 1.63f, -0.68f), At(0, 1.28f, -0.68f), Vector3.UnitX, 0.2f, Light, Silver);
        foreach (var (x, y) in ((float, float)[])[(0, 2.38f), (-0.16f, 2.3f), (0.16f, 2.3f)])
            m.Tuft(Limb.Head, At(x * 0.5f, 2.13f, -0.55f), At(x, y, -0.38f), Vector3.UnitX, 0.17f, Coat, Light);

        // Les longs bras, avec leurs grosses mains et leurs bracelets de lunargent.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.6f, 1.62f, 0);
            m.Beam(limb, At(side * 0.6f, 1.68f, 0), At(side * 0.74f, 1.08f, -0.01f), 0.32f, 0.34f, fur);
            m.Beam(limb, At(side * 0.73f, 1.16f, 0), At(side * 0.77f, 0.56f, -0.13f), 0.36f, 0.38f, furDark);
            SummitFringe(m, limb, At(side * 0.938f, 1.0f, -0.24f), At(side * 0.938f, 1.0f, 0.16f), 0.3f, Coat, Light);
            SummitFringe(m, limb, At(side * 0.79f, 1.0f, 0.18f), At(side * 0.95f, 1.0f, 0.18f), 0.34f, Coat, Light);
            m.Box(limb, At(side * 0.77f, 0.6f, -0.12f), At(0.41f, 0.1f, 0.43f), px => px.X % 3 == 1 && px.Y == 1 ? new Paint(Glim, true) : px.Y == 0 ? SilverDark : Silver);
            m.Box(limb, At(side * 0.77f, 0.44f, -0.15f), At(0.36f, 0.26f, 0.37f), px => px.Face == Face.Bottom ? Muzzle : Pelt.Grain(px.X, px.Y, 136, 5) == 0 ? Night : Pad);
            for (var i = -1; i <= 1; i++)
                m.Beam(limb, At(side * 0.77f + i * 0.11f, 0.36f, -0.29f), At(side * 0.77f + i * 0.12f, 0.2f, -0.36f), 0.09f, 0.09f, Pelt.Solid(Pad, Night, 4));
        }

        // Deux jambes courtes et de larges pieds.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            m.Pivots[limb] = At(side * 0.27f, 0.74f, 0.04f);
            m.Beam(limb, At(side * 0.27f, 0.78f, 0.05f), At(side * 0.3f, 0.12f, 0.02f), 0.33f, 0.36f, furDark);
            SummitFringe(m, limb, At(side * 0.29f - 0.19f, 0.32f, -0.17f), At(side * 0.29f + 0.19f, 0.32f, -0.17f), 0.18f, Coat, Light);
            SummitFringe(m, limb, At(side * 0.468f, 0.34f, -0.16f), At(side * 0.468f, 0.34f, 0.2f), 0.2f, Coat, Light);
            m.Box(limb, At(side * 0.3f, 0.075f, -0.08f), At(0.38f, 0.15f, 0.5f), px =>
            {
                if (px.Face != Face.Bottom) return Pelt.Grain(px.X, px.Y, 137, 5) == 0 ? Night : Pad;
                // La plante : un grand coussinet et trois petits, sur un cuir sombre.
                int u = px.Y - px.Rows / 2, v = px.X;
                if (v is >= 3 and <= 8 && Math.Abs(u) + Math.Abs(v - 5) / 2 <= 3) return Shade;
                if (v is >= 11 and <= 13 && Math.Abs(u) is 0 or 1 or 4 or 5) return Shade;
                return Pad;
            });
            for (var i = -1; i <= 1; i++)
                m.Box(limb, At(side * 0.3f + i * 0.12f, 0.055f, -0.36f), At(0.095f, 0.11f, 0.08f), px => px.Face == Face.Near && px.Y >= 1 ? Silver : Pad);
        }

        return new(Species.YetiDoux, "Yéti doux",
            "Géant jardinier des hautes vallées. Offre-lui des baies : il te donne du lunargent et porte un pin sur l'épaule.", 0.9f, 4f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.6f,
            // Assis pour dormir : les jambes devant, les bras qui reposent, la tête qui pique.
            Moves = (limb, anim, f) => anim != Anim.Sommeil ? null : limb switch
            {
                Limb.LegFL or Limb.LegFR => new LimbPose(1.52f, limb == Limb.LegFL ? 0.15f : -0.15f),
                Limb.ArmL or Limb.ArmR => new LimbPose(0.62f, 0),
                Limb.Head => new LimbPose(-0.4f + MathF.Sin(f * 1.2f) * 0.03f, 0.1f),
                _ => null,
            },
        };
    }

    // ---------- Chèvre-nuage ----------

    private static CreatureModel ChevreNuageModel()
    {
        const int Top = 0xFFF4F0, Peach = 0xFFBCCB, Rose = 0xF27FC6, Lilac = 0x8E68E0, Skin = 0x3C3276, SkinDark = 0x2A2258,
            SkinLight = 0x5C50A0, Gold = 0xFFC548, GoldDark = 0xC8842C, Shine = 0xFFF0A0, Drop = 0x6CC8FF, Iris = 0x66F0FF, Ink = 0x161032;
        var m = new Model();

        // La toison : un ciel du soir (crème en haut, lilas en bas), avec des boucles dessinées.
        static int Curl(int x, int y, int color, int shade, int light)
        {
            var row = (y + 40) / 6;
            int u = (x + row % 2 * 4 + 40) % 8 - 4, v = (y + 40) % 6 - 2;
            var d = u * u + v * v;
            if (d is >= 5 and <= 9 && v >= 0) return light;
            if (d is >= 5 and <= 9 && v < 0 || d == 0) return shade;
            return color;
        }
        Func<Pixel, Paint> Fleece = px =>
        {
            if (px.Face == Face.Top) return Curl(px.X, px.Y, Top, Peach, 0xFFFFFF);
            if (px.Face == Face.Bottom) return Curl(px.X, px.Y, Lilac, Skin, Rose);
            var up = (px.Y + 0.5f) / px.Rows;
            return up > 0.66f ? Curl(px.X, px.Y, Top, Peach, 0xFFFFFF) : up > 0.33f ? Curl(px.X, px.Y, Peach, Rose, Top) : Curl(px.X, px.Y, Rose, Lilac, Peach);
        };
        // Une silhouette de nuage : un contour à bosses rondes, découpé dans une voile.
        void Cloud(Limb limb, Vector3 center, Vector3 right, Vector3 up, float rx, float ry, int bumps)
        {
            var outline = new Vector2[bumps * 6];
            for (var i = 0; i < outline.Length; i++)
            {
                var a = MathF.Tau * i / outline.Length;
                var puff = 1 + 0.22f * MathF.Sin(MathF.PI * (i % 6) / 6f);
                outline[i] = new(MathF.Cos(a) * rx * puff, MathF.Sin(a) * ry * puff);
            }
            m.Sheet(limb, center, right, up, outline, (p, edge) =>
            {
                var h = p.Y / ry;
                var (color, shade, light) = h > 0.3f ? (Top, Peach, 0xFFFFFF) : h > -0.35f ? (Peach, Rose, Top) : (Rose, Lilac, Peach);
                if (edge < 0.035f) return light;
                return Curl((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), color, shade, light);
            });
        }

        // Le corps : quatre gros volumes qui font les rondeurs du nuage.
        m.Pivots[Limb.Body] = At(0, 0.8f, 0);
        m.Box(Limb.Body, At(0, 0.82f, 0.02f), At(0.54f, 0.46f, 0.82f), Fleece);
        m.Box(Limb.Body, At(0, 0.86f, -0.22f), At(0.66f, 0.4f, 0.34f), Fleece);
        m.Box(Limb.Body, At(0, 0.91f, 0.27f), At(0.7f, 0.43f, 0.37f), Fleece);
        m.Box(Limb.Body, At(0, 1.08f, 0.05f), At(0.45f, 0.2f, 0.45f), Fleece);
        foreach (var side in (float[])[-1, 1])
        {
            Cloud(Limb.Body, At(side * 0.375f, 0.83f, -0.2f), Vector3.UnitZ, Vector3.UnitY, 0.21f, 0.19f, 7);
            Cloud(Limb.Body, At(side * 0.395f, 0.9f, 0.25f), Vector3.UnitZ, Vector3.UnitY, 0.24f, 0.22f, 8);
            Cloud(Limb.Body, At(side * 0.31f, 0.71f, 0.05f), Vector3.UnitZ, Vector3.UnitY, 0.18f, 0.13f, 6);
        }
        Cloud(Limb.Body, At(0, 1.13f, 0.06f), Vector3.UnitZ, Vector3.UnitY, 0.33f, 0.17f, 9);
        Cloud(Limb.Body, At(0, 0.84f, -0.425f), Vector3.UnitX, Vector3.UnitY, 0.24f, 0.2f, 8);
        Cloud(Limb.Body, At(0, 0.92f, 0.49f), Vector3.UnitX, Vector3.UnitY, 0.29f, 0.21f, 8);
        // Des perles de pluie pendent sous la toison.
        foreach (var (x, z, len) in ((float, float, float)[])[(0.22f, -0.12f, 0.12f), (-0.2f, 0.02f, 0.13f), (0.18f, 0.2f, 0.16f), (-0.23f, 0.3f, 0.11f), (0.04f, -0.02f, 0.09f)])
        {
            m.Beam(Limb.Body, At(x, 0.62f, z), At(x, 0.6f - len, z + 0.002f), 0.014f, 0.014f, _ => new Paint(Drop, true));
            m.Box(Limb.Body, At(x, 0.58f - len, z), At(0.05f, 0.075f, 0.05f), px => new Paint(px.Face == Face.Top ? 0xD8F4FF : Drop, true));
        }

        // La tête sombre, coiffée d'un petit nuage.
        m.Pivots[Limb.Head] = At(0, 0.98f, -0.34f);
        Func<Pixel, Paint> face = px => px.Face == Face.Bottom ? SkinDark : Pelt.Grain(px.X, px.Y, 140, 6) == 0 ? SkinLight : Skin;
        m.Beam(Limb.Head, At(0, 0.9f, -0.34f), At(0, 1.16f, -0.53f), 0.21f, 0.23f, face);
        Cloud(Limb.Head, At(0, 0.97f, -0.47f), Vector3.UnitX, Vector3.UnitY, 0.18f, 0.13f, 7);
        m.Box(Limb.Head, At(0, 1.22f, -0.6f), At(0.34f, 0.29f, 0.29f), px =>
        {
            if (px.Face == Face.Near && Craft.Gaze(px, 0, 4, Iris, Lilac) is { } front) return front;
            if (px.Face is Face.Left or Face.Right)
            {
                int u = px.X - 1, v = px.Y - 4;
                if (v == 2 && u is >= 0 and <= 2 || v == 1 && u == -1) return Lilac;
                if (v is 0 or 1 && u is >= 0 and <= 2) return v == 1 && u == 0 ? new Paint(0xFFFFFF, true) : u == 1 ? (Paint)Ink : new Paint(Iris, true);
            }
            return face(px);
        });
        m.Beam(Limb.Head, At(0, 1.155f, -0.72f), At(0, 1.12f, -0.86f), 0.18f, 0.15f, px =>
            px.Face == Face.Far ? px.Y == 3 && px.X is 1 or 4 ? Ink : px.Y == 1 && px.X is >= 1 and <= 4 ? 0xF4A8C8 : SkinLight
                : px.Face == Face.Top && px.X > px.Columns - 3 ? SkinLight : face(px));
        m.Box(Limb.Head, At(0, 1.39f, -0.55f), At(0.27f, 0.13f, 0.2f), Fleece);
        Cloud(Limb.Head, At(0, 1.42f, -0.657f), Vector3.UnitX, Vector3.UnitY, 0.15f, 0.08f, 6);
        Cloud(Limb.Head, At(0, 1.45f, -0.55f), Vector3.UnitZ, Vector3.UnitY, 0.14f, 0.09f, 6);
        m.Tuft(Limb.Head, At(0, 1.09f, -0.74f), At(0, 0.9f, -0.72f), Vector3.UnitX, 0.11f, Peach, Top);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.16f, 1.2f, -0.52f), At(side * 0.43f, 1.04f, -0.46f), Vector3.UnitY, 0.14f,
                (t, s, edge) => edge < 0.025f ? Skin : t < 0.82f ? Rose : Skin);
            // Deux cornes d'or en spirale sur les côtés : la marque de la chèvre-nuage.
            Vector3[] horn =
            [
                At(side * 0.1f, 1.33f, -0.58f), At(side * 0.19f, 1.55f, -0.46f), At(side * 0.27f, 1.55f, -0.25f), At(side * 0.31f, 1.37f, -0.17f),
                At(side * 0.34f, 1.21f, -0.28f), At(side * 0.37f, 1.24f, -0.44f), At(side * 0.4f, 1.36f, -0.45f),
            ];
            for (var i = 0; i < 6; i++)
            {
                var thick = 0.12f - i * 0.015f;
                var d = Vector3.Normalize(horn[i + 1] - horn[i]);
                m.Beam(Limb.Head, horn[i] - d * thick * 0.25f, horn[i + 1] + d * thick * 0.25f, thick, thick,
                    px => i >= 4 ? new Paint(Shine, true) : px.X % 3 == 0 ? GoldDark : Gold);
            }
        }

        m.Pivots[Limb.Tail] = At(0, 0.98f, 0.46f);
        m.Beam(Limb.Tail, At(0, 0.95f, 0.42f), At(0, 1.12f, 0.62f), 0.14f, 0.14f, Fleece);
        Cloud(Limb.Tail, At(0, 1.16f, 0.66f), Vector3.UnitZ, Vector3.UnitY, 0.13f, 0.12f, 6);
        Cloud(Limb.Tail, At(0, 1.155f, 0.665f), Vector3.UnitX, Vector3.UnitY, 0.13f, 0.11f, 6);

        var rig = new Rig(new(-0.24f, 0.66f), new(-0.19f, 0.4f), new(-0.26f, 0.14f), new(0.26f, 0.68f), new(0.16f, 0.43f), new(0.34f, 0.23f), 0.9f);
        var legs = new Pelt(Skin, SkinLight, SkinDark, SkinDark, SkinLight, SkinLight, SkinDark, SkinDark, Drop, Shine);
        m.Legs(rig, 0.17f, 0.18f, 0.82f, legs, Gold, Gold, true);
        // De petits nuages autour du haut des pattes.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
            Cloud(limb, At(side * 0.265f, 0.57f, front ? -0.22f : 0.23f), Vector3.UnitZ, Vector3.UnitY, 0.09f, 0.08f, 5);

        return new(Species.ChevreNuage, "Chèvre-nuage",
            "Broute les corniches dans la brume. Offre-lui du blé-lune : elle laisse une laine légère qui amortit les chutes.", 0.9f, 5f, m.Pivots)
        { Triangles = m.Tris, Legs = rig, SleepLift = -0.4f };
    }

    // ---------- Aigle-tonnerre ----------

    private static CreatureModel AigleTonnerreModel()
    {
        const int Storm = 0x2C2E6C, Night = 0x1A1A44, Slate = 0x4A50A0, Sky = 0x7C8CE0, Cloud = 0xF0EEFF, Ash = 0xB8B8E8,
            Bolt = 0xFFE23C, Flare = 0xFFF8B0, Gold = 0xFFAE28, GoldDark = 0xC87018, Claw = 0x2A2038, Iris = 0xFFD21C;
        var m = new Model();

        // Le plumage : des rangées de plumes arrondies, chacune bordée de clair.
        Func<Pixel, Paint> Plumage(int main, int light, int shade, int salt) => px =>
        {
            var row = px.Y / 3;
            var at = (px.X + row % 2 * 2) % 4;
            if (px.Y % 3 == 0) return at is 1 or 2 ? light : shade;
            return Pelt.Grain(px.X / 2, row, salt, 7) == 0 ? shade : main;
        };
        var back = Plumage(Storm, Slate, Night, 150);

        m.Pivots[Limb.Body] = At(0, 0.95f, 0);
        m.Beam(Limb.Body, At(0, 1.18f, -0.3f), At(0, 0.78f, 0.28f), 0.48f, 0.5f, px =>
        {
            // Le jabot clair, barré d'éclairs.
            if (px.Face == Face.Bottom || px.Face == Face.Near)
            {
                var v = px.Face == Face.Near ? px.Y : px.X;
                var u = px.Face == Face.Near ? px.X : px.Y;
                if ((v + (u % 6 < 3 ? u % 6 : 6 - u % 6)) % 8 == 2 && u > 0 && u < 14) return new(Bolt, true);
                return Plumage(Cloud, 0xFFFFFF, Ash, 151)(px);
            }
            return back(px);
        });
        m.Beam(Limb.Body, At(0, 0.93f, 0.02f), At(0, 0.66f, 0.42f), 0.33f, 0.3f, back);
        // La collerette de plumes blanches au bas du cou.
        foreach (var x in (float[])[-0.2f, -0.1f, 0, 0.1f, 0.2f])
            m.Flap(Limb.Body, At(x * 0.7f, 1.38f - MathF.Abs(x) * 0.2f, -0.45f), At(x * 1.45f, 0.98f + MathF.Abs(x) * 0.4f, -0.54f + MathF.Abs(x) * 0.2f), Vector3.UnitX, 0.15f,
                (t, s, edge) => edge < 0.022f ? Ash : t > 0.72f ? Sky : Cloud);

        // La tête blanche, un masque de nuit et un bec crochu.
        m.Pivots[Limb.Head] = At(0, 1.28f, -0.32f);
        m.Beam(Limb.Head, At(0, 1.2f, -0.26f), At(0, 1.6f, -0.45f), 0.29f, 0.3f, Plumage(Cloud, 0xFFFFFF, Ash, 152));
        m.Box(Limb.Head, At(0, 1.66f, -0.52f), At(0.35f, 0.31f, 0.38f), px =>
        {
            if (px.Face == Face.Near)
            {
                if (Craft.Gaze(px, 0, 4, Iris, Night) is { } front) return front;
                return px.Y >= 6 ? Night : px.Y is 3 or 4 or 5 ? Storm : Cloud;
            }
            if (px.Face is Face.Left or Face.Right)
            {
                // L'œil perçant sous une arcade, et un trait d'éclair qui file vers la nuque.
                int u = px.X - 6, v = px.Y - 4;
                if (v == 2 && u is >= -1 and <= 3 || v == 3 && u is >= 1 and <= 4) return Night;
                if (v is 0 or 1 && u is >= 0 and <= 2) return u == 2 && v == 1 ? new Paint(0xFFFFFF, true) : u == 1 ? (Paint)0x14101E : new Paint(Iris, true);
                if (px.Y == 3 && u is >= -3 and < 0 || px.Y == 4 && u is >= -5 and <= -3) return new(Bolt, true);
                if (px.Y >= 3 && px.Y <= 6 && u >= -4 && u <= 4) return Storm;
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 ? Sky : Cloud;
            return Plumage(Cloud, 0xFFFFFF, Ash, 153)(px);
        });
        m.Beam(Limb.Head, At(0, 1.645f, -0.69f), At(0, 1.625f, -0.89f), 0.17f, 0.14f, px =>
            px.Face == Face.Top ? 0xFFD050 : px.Face is Face.Left or Face.Right && px.X == 2 && px.Y == 3 ? Claw : px.Y == 0 ? GoldDark : Gold);
        m.Beam(Limb.Head, At(0, 1.66f, -0.86f), At(0, 1.5f, -0.93f), 0.1f, 0.09f, px => px.Along > 0.62f ? Claw : Gold);
        m.Beam(Limb.Head, At(0, 1.55f, -0.66f), At(0, 1.545f, -0.82f), 0.11f, 0.055f, Pelt.Solid(GoldDark, Gold, 3));
        // La crête en éclairs, qui luit.
        Vector2[] bolt =
        [
            new(0, -0.05f), new(0.22f, 0.02f), new(0.19f, -0.05f), new(0.55f, 0.06f), new(0.3f, 0.05f), new(0.34f, 0.13f), new(0, 0.06f),
        ];
        foreach (var (x, y, lift, size) in ((float, float, float, float)[])[(0, 1.8f, 0.5f, 1f), (-0.13f, 1.76f, 0.3f, 0.8f), (0.13f, 1.76f, 0.3f, 0.8f)])
        {
            var dir = Vector3.Normalize(At(x * 1.4f, lift, 1));
            var up = Vector3.Normalize(Vector3.UnitY - dir * dir.Y);
            m.Sheet(Limb.Head, At(x, y, -0.46f), dir, up, [.. bolt.Select(p => p * size)],
                (p, edge) => new(edge < 0.02f ? Gold : p.X > 0.3f * size ? Flare : Bolt, true));
        }

        // La queue en éventail.
        m.Pivots[Limb.Tail] = At(0, 0.72f, 0.36f);
        for (var i = -2; i <= 2; i++)
            m.Flap(Limb.Tail, At(i * 0.05f, 0.72f - Math.Abs(i) * 0.012f, 0.32f), At(i * 0.21f, 0.38f - Math.Abs(i) * 0.008f, 0.94f - Math.Abs(i) * 0.06f), At(1, 0, -i * 0.3f), 0.19f,
                (t, s, edge) => t is > 0.55f and < 0.68f ? new Paint(Bolt, true) : edge < 0.025f ? Slate : t > 0.82f ? Cloud : Storm);

        // Les pattes : des culottes de plumes, des tarses dorés et des serres.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            m.Pivots[limb] = At(side * 0.19f, 0.7f, 0.08f);
            m.Beam(limb, At(side * 0.18f, 0.8f, 0.1f), At(side * 0.2f, 0.4f, 0.03f), 0.19f, 0.22f, Plumage(Slate, Sky, Storm, 154));
            foreach (var x in (float[])[-0.05f, 0.05f])
                m.Flap(limb, At(side * 0.2f + x, 0.52f, -0.07f), At(side * 0.2f + x * 1.6f, 0.29f, -0.1f), Vector3.UnitX, 0.1f, (t, _, _) => t > 0.6f ? Sky : Slate);
            m.Beam(limb, At(side * 0.2f, 0.45f, 0.04f), At(side * 0.2f, 0.07f, 0), 0.09f, 0.09f, px => px.X % 3 == 0 ? GoldDark : Gold);
            foreach (var (x, z) in ((float, float)[])[(-0.09f, -0.18f), (0, -0.22f), (0.09f, -0.18f), (0, 0.17f)])
            {
                Vector3 toe = At(side * 0.2f + x, 0.045f, z);
                m.Beam(limb, At(side * 0.2f, 0.075f, 0), toe, 0.06f, 0.06f, Pelt.Solid(Gold, GoldDark, 5));
                m.Beam(limb, toe, toe + At(x * 0.25f, -0.038f, MathF.Sign(z) * 0.08f), 0.033f, 0.033f, _ => Claw);
            }
        }

        // Les ailes repliées : deux couches de plumes le long des flancs.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.25f, 1.18f, -0.2f);
            m.Beam(limb, At(side * 0.25f, 1.2f, -0.28f), At(side * 0.29f, 1.02f, 0.06f), 0.1f, 0.17f, back);
            // Coordonnées (z, y) : l'aile pend de l'épaule et se croise derrière.
            m.Sheet(limb, At(side * 0.305f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.34f, 1.22f), new(-0.08f, 1.32f), new(0.28f, 1.1f), new(0.6f, 0.82f), new(1.0f, 0.46f), new(0.68f, 0.52f), new(0.78f, 0.34f),
                 new(0.46f, 0.52f), new(0.48f, 0.36f), new(0.18f, 0.66f), new(-0.2f, 0.88f), new(-0.36f, 1.06f)],
                (p, edge) =>
                {
                    var along = p.X + (1.2f - p.Y) * 0.6f;
                    if (MathF.Abs(p.Y - (1.04f - p.X * 0.55f) - MathF.Abs(MathF.IEEERemainder(p.X, 0.24f)) * 0.7f + 0.04f) < 0.022f) return new(Bolt, true);
                    if (edge < 0.028f) return Sky;
                    if (along > 0.75f) return MathF.Abs(MathF.IEEERemainder(p.Y + p.X * 0.75f, 0.11f)) < 0.016f ? Slate : Night;
                    return Pelt.Scales((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), Storm, Slate, Night);
                });
            m.Sheet(limb, At(side * 0.33f, 0, 0), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.3f, 1.2f), new(-0.06f, 1.3f), new(0.3f, 1.08f), new(0.42f, 0.9f), new(0.24f, 0.96f), new(0.22f, 0.83f), new(0.04f, 0.97f), new(-0.02f, 0.86f), new(-0.22f, 1.02f)],
                (p, edge) => edge < 0.028f ? Cloud : Pelt.Scales((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), Slate, Sky, Storm));
        }

        // Les grandes ailes déployées, en « doigts » au bout, parcourues par la foudre.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.22f, 1.12f, -0.14f);
            Vector3 P(float x, float z, float y = 1.12f) => At(side * x, y, z);
            m.Beam(limb, P(0.16f, -0.16f), P(0.9f, -0.34f), 0.15f, 0.11f, back);
            m.Beam(limb, P(0.86f, -0.34f), P(1.6f, -0.24f), 0.11f, 0.085f, Plumage(Slate, Sky, Storm, 155));
            m.Sheet(limb, P(0, 0, 1.115f), At(side, 0, 0), Vector3.UnitZ,
                [new(0.14f, -0.2f), new(0.9f, -0.38f), new(1.6f, -0.3f), new(2.5f, -0.34f), new(2.0f, -0.13f), new(2.46f, -0.03f), new(1.9f, 0.08f),
                 new(2.24f, 0.28f), new(1.68f, 0.26f), new(1.9f, 0.54f), new(1.36f, 0.4f), new(1.3f, 0.68f), new(1.04f, 0.5f), new(0.88f, 0.74f),
                 new(0.66f, 0.52f), new(0.46f, 0.7f), new(0.32f, 0.46f), new(0.14f, 0.5f)],
                (p, edge) =>
                {
                    // Une ligne de foudre en dents de scie, puis les rémiges sombres.
                    var zig = MathF.Abs(MathF.IEEERemainder(p.X, 0.4f)) * 0.8f;
                    var line = p.Y - 0.16f + zig;
                    if (MathF.Abs(line) < 0.03f && edge > 0.03f) return new(Bolt, true);
                    if (MathF.Abs(line) < 0.06f) return Gold;
                    if (edge < 0.035f) return Sky;
                    if (line > 0) return MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.35f, 0.13f)) < 0.018f ? Slate : p.X > 1.75f && edge < 0.07f ? new Paint(Flare, true) : Night;
                    return Pelt.Scales((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), Storm, Slate, Night);
                });
            // Les petites plumes claires du bord d'attaque, posées juste au-dessus.
            m.Sheet(limb, P(0, 0, 1.185f), At(side, 0, 0), Vector3.UnitZ,
                [new(0.16f, -0.18f), new(0.9f, -0.36f), new(1.6f, -0.28f), new(2.05f, -0.29f), new(1.4f, -0.12f), new(1.24f, -0.02f), new(1.1f, -0.14f),
                 new(0.9f, 0.04f), new(0.76f, -0.08f), new(0.54f, 0.1f), new(0.4f, -0.02f), new(0.18f, 0.1f)],
                (p, edge) => edge < 0.03f ? Cloud : Pelt.Scales((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), Slate, Sky, Storm));
        }

        static bool Flying(Anim a) => a is Anim.Vol or Anim.Fuite;
        return new(Species.AigleTonnerre, "Aigle-tonnerre",
            "Niche sur les aiguilles et annonce l'orage. Offre-lui un poisson : ses plumes-éclairs font de belles lanternes.", 1.1f, 11f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.37f,
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => Flying(anim),
                Limb.ArmL or Limb.ArmR => !Flying(anim),
                // Couché, il rentre ses pattes sous ses plumes.
                Limb.LegFL or Limb.LegFR => anim != Anim.Sommeil,
                _ => true,
            },
            Bob = (anim, f) => Flying(anim) ? MathF.Sin(f * 5 + 2.4f) * 0.08f : anim == Anim.Marche ? MathF.Abs(MathF.Sin(f * 6)) * 0.05f : null,
            Moves = (limb, anim, f) =>
            {
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    var beat = anim == Anim.Fuite ? 8f : 5f;
                    return new LimbPose(0, side * -0.06f, side * (0.14f + MathF.Sin(f * beat) * 0.42f));
                }
                if (Flying(anim))
                    return limb switch
                    {
                        Limb.LegFL or Limb.LegFR => new LimbPose(-1.1f, 0),
                        Limb.Head => new LimbPose(-0.22f, MathF.Sin(f * 1.3f) * 0.08f),
                        Limb.Tail => new LimbPose(-0.4f + MathF.Sin(f * 4) * 0.06f, 0),
                        _ => new LimbPose(),
                    };
                if (limb is Limb.ArmL or Limb.ArmR) return new LimbPose(0, 0);
                if (anim != Anim.Sommeil) return null;
                return limb switch
                {
                    Limb.Head => new LimbPose(-0.3f + MathF.Sin(f * 1.2f) * 0.02f, 0.75f),
                    Limb.Tail => new LimbPose(-0.3f, 0),
                    _ => new LimbPose(),
                };
            },
        };
    }

    // ---------- Loup de givre ----------

    private static CreatureModel LoupGivreModel()
    {
        const int Deep = 0x1E2A50, Back = 0x2C4678, Mid = 0x4A74A8, Light = 0x86B4D4, Snow = 0xE4F6FA, Frost = 0xB4DCEC,
            Ice = 0x54D8F4, Shine = 0xC8FCFF, Nose = 0x141830, Gum = 0x7A3A6A, Amber = 0xFFB428;
        var m = new Model();
        var fur = Craft.Fur(Mid, Light, Back, Snow, 160, 0.26f);
        // La cape sombre du dos qui descend en pointes sur les flancs.
        Func<Pixel, Paint> Coat(int salt) => px =>
        {
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 3, px.Y, salt, 4) == 0 ? Back : Deep;
            if (px.Face is Face.Left or Face.Right)
            {
                var drop = px.Rows * 0.62f - Math.Abs((px.X + salt) % 6 - 3) * 1.6f;
                if (px.Y > drop) return Pelt.Grain(px.X, px.Y / 3, salt, 5) == 0 ? Back : Deep;
                if (px.Y == (int)(px.Rows * 0.42f) && (px.X + salt) % 5 == 1) return new(Ice, true);
            }
            return fur(px);
        };

        m.Pivots[Limb.Body] = At(0, 0.88f, 0);
        m.Beam(Limb.Body, At(0, 0.93f, -0.48f), At(0, 0.9f, -0.06f), 0.47f, 0.52f, Coat(161));
        m.Beam(Limb.Body, At(0, 0.91f, -0.1f), At(0, 0.92f, 0.22f), 0.33f, 0.37f, Coat(163));
        m.Beam(Limb.Body, At(0, 0.91f, 0.18f), At(0, 0.93f, 0.48f), 0.39f, 0.43f, Coat(165));
        // Le plastron de givre.
        foreach (var x in (float[])[-0.14f, 0, 0.14f])
            m.Tuft(Limb.Body, At(x * 0.8f, 1.02f, -0.5f), At(x * 1.2f, 0.56f + MathF.Abs(x) * 0.5f, -0.54f), Vector3.UnitX, 0.2f, Snow, Frost);
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 3; i++)
                m.Tuft(Limb.Body, At(side * 0.23f, 0.77f, -0.4f + i * 0.14f), At(side * 0.28f, 0.56f, -0.22f + i * 0.15f), Vector3.UnitY, 0.14f, Frost, Snow);
        }
        // La crinière de cristaux : de grands éclats couchés vers l'arrière.
        SummitCrystal(m, Limb.Body, At(0, 1.13f, -0.34f), At(0, 1.56f, -0.08f), 0.14f, Ice, Shine);
        SummitCrystal(m, Limb.Body, At(0, 1.1f, -0.16f), At(0, 1.4f, 0.14f), 0.11f, Ice, Shine);
        SummitCrystal(m, Limb.Body, At(0, 1.06f, 0.04f), At(0, 1.26f, 0.27f), 0.085f, Ice, Shine);
        SummitCrystal(m, Limb.Body, At(0, 1.09f, 0.26f), At(0, 1.26f, 0.48f), 0.07f, Ice, Shine);
        foreach (var side in (float[])[-1, 1])
        {
            SummitCrystal(m, Limb.Body, At(side * 0.16f, 1.1f, -0.36f), At(side * 0.38f, 1.4f, -0.08f), 0.11f, Ice, Shine);
            SummitCrystal(m, Limb.Body, At(side * 0.2f, 1.02f, -0.24f), At(side * 0.42f, 1.14f, 0.06f), 0.08f, Ice, Shine);
        }

        m.Pivots[Limb.Head] = At(0, 1.02f, -0.44f);
        m.Beam(Limb.Head, At(0, 0.97f, -0.4f), At(0, 1.28f, -0.66f), 0.3f, 0.34f, Coat(167));
        // La grande collerette, en couronne de pointes autour du cou.
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var (from, to, wide) in ((Vector3, Vector3, float)[])
                     [(At(0.13f, 1.28f, -0.62f), At(0.42f, 1.34f, -0.34f), 0.2f), (At(0.14f, 1.16f, -0.62f), At(0.46f, 1.02f, -0.36f), 0.23f),
                      (At(0.1f, 1.05f, -0.6f), At(0.32f, 0.72f, -0.54f), 0.2f)])
                m.Tuft(Limb.Head, At(side * from.X, from.Y, from.Z), At(side * to.X, to.Y, to.Z), At(0, 1, 0.5f), wide, Frost, Snow);
        }
        m.Tuft(Limb.Head, At(0, 1.06f, -0.6f), At(0, 0.7f, -0.7f), Vector3.UnitX, 0.22f, Snow, Frost);
        m.Box(Limb.Head, At(0, 1.33f, -0.73f), At(0.385f, 0.33f, 0.33f), px =>
        {
            if (px.Face == Face.Near)
            {
                if (Craft.Gaze(px, 0, 5, Amber, Nose) is { } front) return front;
                var edge = Math.Min(px.X, px.Columns - 1 - px.X);
                return px.Y >= 8 ? Deep : px.Y < 3 ? Snow : edge >= 4 ? Back : Frost;
            }
            if (px.Face is Face.Left or Face.Right)
            {
                // L'œil en amande, ambré, avec sa paupière sombre.
                int u = px.X - 5, v = px.Y - 5;
                if (v == 2 && u is >= -1 and <= 2 || v == 1 && u is -2 or 3) return Nose;
                if (v is 0 or 1 && u is >= 0 and <= 2) return u == 2 && v == 1 ? new Paint(0xFFFFFF, true) : u == 1 ? (Paint)Nose : new Paint(Amber, true);
                if (px.Y < 4 - (px.Columns - 1 - px.X) / 4) return Snow;
                if (px.Y >= 7) return Deep;
                return Back;
            }
            if (px.Face == Face.Top) return px.Y == px.Rows / 2 && px.X > 3 ? new Paint(Ice, true) : Deep;
            return Snow;
        });
        m.Beam(Limb.Head, At(0, 1.27f, -0.88f), At(0, 1.245f, -1.15f), 0.18f, 0.13f, px =>
            px.Face == Face.Top ? Back : px.Face is Face.Left or Face.Right ? px.Y == 0 && px.X % 3 == 1 ? Gum : px.Y >= px.Rows - 1 ? Mid : Frost : Snow);
        m.Box(Limb.Head, At(0, 1.285f, -1.155f), At(0.11f, 0.085f, 0.07f), px => px.Face == Face.Top ? 0x3A406A : Nose);
        m.Beam(Limb.Head, At(0, 1.17f, -0.84f), At(0, 1.155f, -1.08f), 0.13f, 0.06f, px => px.Face == Face.Top ? Gum : Snow);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.062f, 1.215f, -1.075f), At(side * 0.062f, 1.14f, -1.085f), 0.022f, 0.022f, _ => 0xFFFFFF);
            // De hautes oreilles pointues.
            m.Flap(Limb.Head, At(side * 0.13f, 1.45f, -0.68f), At(side * 0.25f, 1.79f, -0.6f), At(1, -0.35f * side, 0), 0.19f,
                (t, s, edge) => edge < 0.028f || t > 0.8f ? Deep : MathF.Abs(s) < 0.04f ? Gum : Mid);
            m.Beam(Limb.Head, At(side * 0.13f, 1.45f, -0.665f), At(side * 0.215f, 1.675f, -0.605f), 0.085f, 0.05f, px => px.Along > 0.6f ? Deep : Back);
            // Deux fines moustaches de givre.
            m.Tuft(Limb.Head, At(side * 0.18f, 1.24f, -0.82f), At(side * 0.36f, 1.17f, -0.68f), Vector3.UnitY, 0.11f, Snow, Frost);
        }

        // Une queue en panache, dont le bout est pris dans la glace.
        m.Pivots[Limb.Tail] = At(0, 0.98f, 0.46f);
        Vector3[] tail = [At(0, 0.98f, 0.44f), At(0, 0.93f, 0.68f), At(0, 0.93f, 0.94f), At(0, 1.06f, 1.16f)];
        float[] thick = [0.15f, 0.23f, 0.18f];
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            m.Beam(Limb.Tail, tail[i] - d * 0.03f, tail[i + 1] + d * 0.03f, thick[i], thick[i] * 1.06f, Coat(168 + i));
        }
        m.Tuft(Limb.Tail, At(0, 0.88f, 0.66f), At(0, 0.66f, 1.04f), Vector3.UnitZ, 0.2f, Frost, Snow);
        m.Tuft(Limb.Tail, At(0, 1.04f, 1.12f), At(0, 1.28f, 1.42f), Vector3.UnitY, 0.22f, Frost, Snow);
        SummitCrystal(m, Limb.Tail, At(0, 1.04f, 1.12f), At(0, 1.12f, 1.46f), 0.1f, Ice, Shine);
        foreach (var side in (float[])[-1, 1])
            SummitCrystal(m, Limb.Tail, At(side * 0.03f, 1.03f, 1.1f), At(side * 0.16f, 1.2f, 1.32f), 0.07f, Ice, Shine);

        var rig = new Rig(new(-0.34f, 0.82f), new(-0.26f, 0.48f), new(-0.35f, 0.14f), new(0.34f, 0.83f), new(0.2f, 0.53f), new(0.45f, 0.27f), 1.3f);
        var legs = new Pelt(Mid, Light, Back, Deep, Snow, Snow, Back, Back, Ice, Shine) { Glows = false };
        m.Legs(rig, 0.19f, 0.2f, 0.96f, legs, Shine, Frost);
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
            SummitCrystal(m, limb, At(side * 0.27f, front ? 0.62f : 0.66f, front ? -0.28f : 0.28f), At(side * 0.37f, front ? 0.72f : 0.78f, front ? -0.14f : 0.45f), 0.06f, Ice, Shine);

        return new(Species.LoupGivre, "Loup de givre",
            "Veille en meute sur les crêtes. Offre-lui du poisson : il te suit et ses cristaux éclairent la nuit.", 1.3f, 7.5f, m.Pivots)
        { Triangles = m.Tris, Legs = rig, SleepLift = -0.58f };
    }

    // ---------- Salamandre de brume ----------

    private static CreatureModel SalamandreBrumeModel()
    {
        const int Coral = 0xF26A3A, Flame = 0xFF9438, Ruby = 0xB42E54, Ink = 0x2A1850, Cream = 0xFFE090, Seam = 0xE8A85C,
            Glim = 0xFFF27A, Mist = 0xC8F4FF, Aqua = 0x6CE0E8, Violet = 0x9B6CFF, Iris = 0x54F0C0, Pupil = 0x140C28;
        var m = new Model();

        // La peau lisse : corail, de grandes taches d'encre cernées, et des points qui luisent.
        Func<Pixel, Paint> Skin(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 3 == 2 ? Seam : Cream;
            if (px.Face is Face.Left or Face.Right && px.Y < 2) return Cream;
            int cx = (px.X + salt) % 9 - 4, cy = (px.Y + (px.X + salt) / 9 * 3) % 6 - 3;
            var d = cx * cx + cy * cy * 2;
            if (d <= 4) return d == 0 && (salt + px.X / 9) % 2 == 0 ? new Paint(Glim, true) : Ink;
            if (d <= 8) return Ruby;
            return Pelt.Grain(px.X, px.Y, salt, 6) == 0 ? Flame : Coral;
        };
        // Une voile de brume : bord lumineux, nervures violettes et petits trous.
        Paint Veil(float t, float s, float edge)
        {
            if (edge < 0.022f) return new(Mist, true);
            if (MathF.Abs(MathF.IEEERemainder(t * 1.4f - MathF.Abs(s) * 3, 0.3f)) < 0.028f) return Violet;
            var x = (int)MathF.Floor(t * 14);
            var y = (int)MathF.Floor(s * 32);
            if (t > 0.5f && Pelt.Grain(x, y, 170, 9) == 0) return Paint.Empty;
            return t > 0.62f ? Mist : Aqua;
        }
        // La crête de brume posée sur le dos : des vagues qui montent et retombent vers l'arrière.
        void Crest(Limb limb, Vector3 from, Vector3 to, float height)
        {
            var along = to - from;
            var length = along.Length();
            along /= length;
            var up = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var waves = Math.Max(1, (int)MathF.Round(length / 0.15f));
            var step = length / waves;
            var outline = new List<Vector2> { new(0, -0.03f) };
            for (var i = 0; i < waves; i++)
            {
                outline.Add(new(i * step + step * 0.45f, height * 0.62f));
                outline.Add(new((i + 1.2f) * step, height));
                outline.Add(new(i * step + step * 0.95f, height * 0.42f));
                outline.Add(new((i + 1) * step, height * 0.12f));
            }
            outline.Add(new(length, -0.03f));
            m.Sheet(limb, from, along, up, [.. outline], (p, edge) =>
                edge < 0.02f ? new Paint(Mist, true) : p.Y > height * 0.55f ? Mist : p.Y > height * 0.25f ? Aqua : Violet);
        }

        m.Pivots[Limb.Body] = At(0, 0.24f, 0);
        m.Beam(Limb.Body, At(0, 0.25f, -0.36f), At(0, 0.27f, 0.02f), 0.4f, 0.25f, Skin(0));
        m.Beam(Limb.Body, At(0, 0.265f, -0.02f), At(0, 0.25f, 0.34f), 0.34f, 0.23f, Skin(5));
        Crest(Limb.Body, At(0, 0.375f, -0.3f), At(0, 0.385f, 0.02f), 0.23f);
        Crest(Limb.Body, At(0, 0.375f, 0.02f), At(0, 0.355f, 0.34f), 0.2f);

        // Une large tête plate, les yeux posés sur le dessus et la gorge qui luit.
        m.Pivots[Limb.Head] = At(0, 0.26f, -0.34f);
        m.Beam(Limb.Head, At(0, 0.29f, -0.33f), At(0, 0.29f, -0.66f), 0.43f, 0.19f, px =>
        {
            if (px.Face == Face.Far && px.Y == 1) return Pupil;
            if (px.Face is Face.Left or Face.Right && px.Y == 1 && px.X > 2) return Pupil;
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1.5f) return px.X % 3 == 0 ? new Paint(Glim, true) : Flame;
            return Skin(13)(px);
        });
        m.Beam(Limb.Head, At(0, 0.275f, -0.64f), At(0, 0.265f, -0.76f), 0.3f, 0.13f, px =>
        {
            if (px.Face == Face.Far) return px.Y == 2 && px.X is 2 or 7 ? Ink : px.Y == 0 ? Pupil : Coral;
            if (px.Face == Face.Bottom) return Cream;
            return px.Face is Face.Left or Face.Right && px.Y == 0 ? Pupil : Coral;
        });
        m.Box(Limb.Head, At(0, 0.175f, -0.53f), At(0.34f, 0.075f, 0.3f), px => new Paint(px.Face == Face.Bottom && px.X % 3 == 0 ? Seam : Cream, true));
        foreach (var side in (float[])[-1, 1])
        {
            // L'œil : une bosse ronde avec une paupière, un iris menthe, une fente et un reflet.
            m.Box(Limb.Head, At(side * 0.14f, 0.41f, -0.54f), At(0.125f, 0.11f, 0.14f), px =>
            {
                if (px.Face == Face.Top) return Ruby;
                if (px.Face is Face.Near || px.Face == (side < 0 ? Face.Left : Face.Right))
                {
                    if (px.Y == px.Rows - 1) return Ink;
                    if (px.Y == 0) return Coral;
                    var mid = px.Columns / 2;
                    if (px.X == mid && px.Y < px.Rows - 1) return Pupil;
                    return px.X == mid - 1 && px.Y == px.Rows - 2 ? new Paint(0xFFFFFF, true) : new Paint(Iris, true);
                }
                return Coral;
            });
            // Trois plumets de brume de chaque côté de la nuque.
            m.Flap(Limb.Head, At(side * 0.18f, 0.35f, -0.4f), At(side * 0.5f, 0.57f, -0.18f), At(0, 0.6f, 0.8f), 0.14f, Veil);
            m.Flap(Limb.Head, At(side * 0.2f, 0.29f, -0.39f), At(side * 0.6f, 0.37f, -0.17f), At(0, 0.6f, 0.8f), 0.14f, Veil);
            m.Flap(Limb.Head, At(side * 0.18f, 0.22f, -0.39f), At(side * 0.49f, 0.14f, -0.2f), At(0, 0.6f, 0.8f), 0.11f, Veil);
        }

        // La queue en quatre tronçons, avec ses voiles dessus et dessous.
        Vector3[] tail = [At(0, 0.25f, 0.32f), At(0, 0.22f, 0.62f), At(0, 0.19f, 0.89f), At(0, 0.19f, 1.13f), At(0, 0.23f, 1.34f)];
        float[] thick = [0.23f, 0.17f, 0.12f, 0.075f];
        Limb[] joints = [Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        for (var i = 0; i < 4; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            m.Pivots[joints[i]] = tail[i];
            m.Beam(joints[i], tail[i] - d * thick[i] * 0.2f, tail[i + 1] + d * thick[i] * 0.2f, thick[i], thick[i] * 0.86f, Skin(21 + i * 4));
            Crest(joints[i], tail[i] + At(0, thick[i] * 0.4f, 0), tail[i + 1] + At(0, thick[i] * 0.4f, 0), 0.18f - i * 0.02f);
        }
        m.Flap(Limb.Tail4, At(0, 0.22f, 1.28f), At(0, 0.42f, 1.72f), At(0, 1, -0.4f), 0.24f, Veil);
        m.Flap(Limb.Tail4, At(0.006f, 0.2f, 1.29f), At(0.006f, 0.04f, 1.6f), At(0, 1, 0.5f), 0.13f, Veil);
        m.Box(Limb.Tail4, At(0, 0.228f, 1.34f), At(0.09f, 0.09f, 0.09f), _ => new Paint(Glim, true));

        // Quatre pattes écartées, aux doigts ronds qui luisent.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var z = front ? -0.23f : 0.22f;
            var bend = front ? -0.07f : 0.07f;
            m.Pivots[limb] = At(side * 0.15f, 0.23f, z);
            Vector3 elbow = At(side * 0.37f, 0.22f, z + bend * 0.4f), wrist = At(side * 0.42f, 0.04f, z + bend);
            m.Beam(limb, At(side * 0.13f, 0.235f, z), elbow + At(side * 0.02f, 0, 0), 0.115f, 0.11f, Skin(31 + (front ? 0 : 3)));
            m.Beam(limb, elbow, wrist, 0.09f, 0.09f, Skin(37));
            m.Box(limb, At(side * 0.43f, 0.035f, z + bend - 0.015f), At(0.13f, 0.06f, 0.13f), Pelt.Solid(Coral, Ruby, 8));
            foreach (var (x, dz) in ((float, float)[])[(0.02f, -0.15f), (0.12f, -0.09f), (0.14f, 0.04f)])
            {
                var toe = At(side * (0.43f + x), 0.022f, z + bend + dz);
                m.Beam(limb, At(side * 0.43f, 0.032f, z + bend - 0.015f), toe, 0.038f, 0.038f, Pelt.Solid(Coral, Flame, 9));
                m.Box(limb, toe, At(0.052f, 0.042f, 0.052f), _ => new Paint(Glim, true));
            }
        }

        return new(Species.SalamandreBrume, "Salamandre de brume",
            "Se glisse près des cascades et fume de la brume. Offre-lui des baies : elle te montre les filons de lunargent.", 0.8f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            // Elle rampe : presque pas de rebond, le ventre au ras du sol.
            Bob = (anim, f) => anim == Anim.Sommeil ? -0.06f + MathF.Sin(f * 1.2f) * 0.008f
                : anim is Anim.Marche or Anim.Fuite ? MathF.Abs(MathF.Sin(f * (anim == Anim.Fuite ? 13 : 7))) * 0.02f : MathF.Sin(f * 2) * 0.008f,
            Moves = (limb, anim, f) =>
            {
                var moving = anim is Anim.Marche or Anim.Fuite or Anim.Vol;
                var rate = anim == Anim.Fuite ? 13f : 7f;
                if (limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)
                {
                    if (!moving) return new LimbPose();
                    var side = limb is Limb.LegFL or Limb.LegBL ? -1 : 1;
                    var phase = limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI;
                    // Elle rame en avançant le pied en l'air, puis pousse.
                    return new LimbPose(0, side * MathF.Sin(f * rate + phase) * 0.45f, side * MathF.Max(0, MathF.Cos(f * rate + phase)) * 0.3f);
                }
                if (limb is Limb.Tail or Limb.Tail2 or Limb.Tail3 or Limb.Tail4)
                {
                    var i = limb == Limb.Tail ? 0 : limb - Limb.Tail2 + 1;
                    if (anim == Anim.Sommeil) return new LimbPose(0, 0.5f + i * 0.14f);
                    var wave = moving ? MathF.Sin(f * rate - i * 1.1f) * 0.26f : MathF.Sin(f * 1.8f - i * 0.8f) * 0.14f;
                    return new LimbPose(0, wave);
                }
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new LimbPose(0, 0.25f),
                        Anim.Marche or Anim.Fuite or Anim.Vol => new LimbPose(0.03f, MathF.Sin(f * rate + 1.6f) * 0.14f),
                        Anim.Curieux => new LimbPose(0.22f + MathF.Sin(f * 3) * 0.08f, MathF.Sin(f * 1.7f) * 0.25f),
                        _ => new LimbPose(MathF.Sin(f * 0.9f) * 0.05f, MathF.Sin(f * 0.55f) * 0.3f),
                    };
                return new LimbPose();
            },
        };
    }
}
