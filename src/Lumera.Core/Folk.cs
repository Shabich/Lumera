using System.Numerics;

namespace Lumera.Core;

/// <summary>Les peuples : visages peints, habits brodés, mains et accessoires.</summary>
public static partial class Creatures
{
    /// <summary>Une étoffe : un grain léger et des plis verticaux.</summary>
    private static Func<Pixel, Paint> Cloth(int main, int fold, int light, int salt) => px =>
        px.Face is not (Face.Top or Face.Bottom) && (px.X + (int)px.Face * 3) % 5 == 2 ? fold
        : Pelt.Grain(px.X + (int)px.Face * 13, px.Y, salt, 9) == 0 ? light : main;

    /// <summary>Jambes bottées et bras à mains, communs aux trois peuples.</summary>
    private static void Limbs(Model m, float hip, float shoulderY, float shoulderX, Func<Pixel, Paint> trousers, int boot, int sole,
        int strap, Func<Pixel, Paint> sleeve, int hand, int cuff, bool glowCuff)
    {
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.115f;
            m.Pivots[limb] = At(x, hip, 0);
            m.Box(limb, At(x, (hip + 0.2f) / 2, 0), At(0.17f, hip - 0.18f, 0.18f), trousers);
            // La botte : tige à revers, lacet, bout arrondi et semelle.
            m.Box(limb, At(x, 0.13f, -0.005f), At(0.195f, 0.2f, 0.205f), px =>
                px.Y >= px.Rows - 2 ? strap : px.Face == Face.Near && (px.X + px.Y) % 3 == 0 ? strap : Pelt.Grain(px.X, px.Y, 41, 6) == 0 ? sole : boot);
            m.Box(limb, At(x, 0.075f, -0.14f), At(0.18f, 0.09f, 0.09f), Pelt.Solid(boot, sole, 42));
            m.Box(limb, At(x, 0.016f, -0.04f), At(0.2f, 0.032f, 0.29f), _ => sole);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var x = side * shoulderX;
            m.Pivots[limb] = At(x, shoulderY, 0);
            Vector3 elbow = At(x * 1.1f, shoulderY - 0.23f, 0.01f), wrist = At(x * 1.19f, shoulderY - 0.45f, -0.01f);
            m.Beam(limb, At(x * 0.96f, shoulderY + 0.03f, 0), elbow, 0.14f, 0.14f, sleeve);
            m.Beam(limb, elbow, wrist, 0.125f, 0.125f, sleeve);
            m.Box(limb, wrist, At(0.145f, 0.06f, 0.145f), px => new Paint(px.X % 3 == 0 ? cuff : Pelt.Tone(cuff, 0.82f), glowCuff));
            m.Box(limb, wrist + At(0, -0.085f, -0.005f), At(0.09f, 0.11f, 0.11f), px => px.Face is Face.Near or Face.Bottom && px.X == 1 ? Pelt.Tone(hand, 0.82f) : hand);
            m.Box(limb, wrist + At(-side * 0.055f, -0.07f, -0.04f), At(0.04f, 0.07f, 0.045f), _ => hand);
        }
    }

    /// <summary>Un visage de face : yeux à pupille et éclat, sourcils, nez, bouche et joues.</summary>
    private static Paint? Visage(Pixel px, int iris, int brow, int nose, int mouth, int cheek, bool glow = false)
    {
        if (px.Face != Face.Near) return null;
        var x = Math.Min(px.X, px.Columns - 1 - px.X);
        var y = px.Y;
        if (x is 2 or 3 && y is 4 or 5)
            return x == 2 && y == 5 ? new Paint(0xFFFFFF, glow) : x == 3 && y == 4 ? (Paint)0x14101E : new Paint(iris, glow);
        if (x is 1 or 4 && y is 4 or 5) return new Paint(0xF4F0F8);
        if (y == 6 && x is >= 2 and <= 4) return brow;
        if (y == 3 && x == px.Columns / 2 - 1) return nose;
        if (y == 1 && x >= px.Columns / 2 - 2) return mouth;
        if (y is 2 or 3 && x is 1 or 2) return cheek;
        return null;
    }

    private static CreatureModel Watcher()
    {
        const int Cloak = 0x2B2F55, Fold = 0x222648, CloakLight = 0x363C6A, Tunic = 0x383D6B, Trousers = 0x1E2140, Boot = 0x4A3348, Sole = 0x241A28,
            Skin = 0xE8C9A8, Shade = 0xD0AA8C, Hair = 0x3A2A3E, HairLight = 0x523A56, Leather = 0x8A5A3C, LeatherDark = 0x6A422C,
            Metal = 0xD9C878, Thread = 0x38E8D0;
        var m = new Model();
        var cloak = Cloth(Cloak, Fold, CloakLight, 43);
        var tunic = Cloth(Tunic, Cloak, CloakLight, 44);
        var leather = Pelt.Solid(Leather, LeatherDark, 45);

        m.Pivots[Limb.Body] = At(0, 1.02f, 0);
        m.Box(Limb.Body, At(0, 0.78f, 0), At(0.42f, 0.22f, 0.26f), px => px.Y < 2 ? new(Thread, true) : tunic(px));
        m.Box(Limb.Body, At(0, 1.12f, 0), At(0.46f, 0.48f, 0.27f), px =>
        {
            if (px.Face == Face.Near)
            {
                // Le col croisé et ses broderies qui luisent.
                var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
                if (middle < 1 && px.Y % 3 == 0 && px.Y < px.Rows - 3) return new(Thread, true);
                if (px.Y > px.Rows - 7 && MathF.Abs(middle - (px.Y - (px.Rows - 7))) < 1) return Metal;
            }
            return tunic(px);
        });
        // Ceinture, boucle et sacoche.
        m.Box(Limb.Body, At(0, 0.86f, 0), At(0.47f, 0.08f, 0.285f), leather);
        m.Box(Limb.Body, At(0, 0.86f, -0.15f), At(0.1f, 0.09f, 0.025f), px => px.X is 1 && px.Y is 1 ? LeatherDark : Metal);
        m.Box(Limb.Body, At(0.22f, 0.74f, -0.1f), At(0.13f, 0.17f, 0.11f), px => px.Y >= px.Rows - 2 ? LeatherDark : px.Face == Face.Near && px.X == 2 && px.Y == 2 ? Metal : Leather);
        m.Beam(Limb.Body, At(-0.2f, 1.36f, -0.142f), At(0.18f, 0.88f, -0.15f), 0.055f, 0.02f, leather);
        // Les épaules, la capuche rabattue et la cape bordée de fil lumineux.
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Body, At(side * 0.23f, 1.34f, 0), At(0.17f, 0.11f, 0.31f), px => px.Y == 0 ? Metal : cloak(px));
        m.Beam(Limb.Body, At(-0.2f, 1.33f, 0.18f), At(0.2f, 1.33f, 0.18f), 0.13f, 0.13f, cloak);
        m.Sheet(Limb.Body, At(0, 0, 0.19f), Vector3.UnitX, Vector3.Normalize(At(0, 1, -0.11f)),
            [new(-0.23f, 1.36f), new(0.23f, 1.36f), new(0.36f, 0.42f), new(0.22f, 0.5f), new(0.1f, 0.4f), new(0, 0.5f), new(-0.1f, 0.4f), new(-0.22f, 0.5f), new(-0.36f, 0.42f)],
            (p, edge) =>
            {
                if (edge < 0.033f && p.Y < 1.3f) return new(Thread, true);
                if (Vector2.Distance(p, new(0, 0.98f)) is var d && (d < 0.03f || d is > 0.075f and < 0.1f)) return new(Thread, true);
                var fold = (int)MathF.Floor((p.X / (1.7f - p.Y) + 1) * 11);
                return fold % 3 == 0 ? Fold : Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 46, 9) == 0 ? CloakLight : Cloak;
            });

        m.Pivots[Limb.Head] = At(0, 1.38f, 0);
        m.Box(Limb.Head, At(0, 1.4f, 0), At(0.13f, 0.08f, 0.13f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.6f, 0), At(0.375f, 0.345f, 0.34f), px =>
        {
            if (Visage(px, 0x38E8D0, Hair, Shade, 0xA86C64, 0xE4A898, false) is { } face) return face;
            var high = px.Y >= px.Rows - 3 || px.Face == Face.Far || px.Face == Face.Top || (px.Face is Face.Left or Face.Right && px.X > px.Columns / 2);
            return high ? Pelt.Grain(px.X + (int)px.Face * 7, px.Y / 3, 47, 4) == 0 ? HairLight : Hair : Skin;
        });
        // La chevelure : une calotte, la nuque et des mèches.
        Func<Pixel, Paint> hair = px => Pelt.Grain(px.X + (int)px.Face * 7, px.Y / 3, 48, 4) == 0 ? HairLight : Hair;
        m.Box(Limb.Head, At(0, 1.79f, 0.015f), At(0.41f, 0.08f, 0.39f), hair);
        m.Box(Limb.Head, At(0, 1.62f, 0.19f), At(0.39f, 0.34f, 0.07f), hair);
        for (var i = 0; i < 4; i++)
            m.Tuft(Limb.Head, At(-0.15f + i * 0.1f, 1.8f, -0.17f), At(-0.19f + i * 0.115f, 1.68f - i % 2 * 0.02f, -0.2f), Vector3.UnitX, 0.12f, Hair, HairLight);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.2f, 1.59f, 0), At(0.035f, 0.09f, 0.07f), _ => Skin);
            m.Tuft(Limb.Head, At(side * 0.19f, 1.77f, -0.08f), At(side * 0.23f, 1.56f, -0.11f), Vector3.UnitZ, 0.13f, Hair, HairLight);
        }
        m.Tuft(Limb.Head, At(0.04f, 1.81f, 0.08f), At(0.12f, 1.94f, 0.2f), Vector3.UnitX, 0.11f, Hair, HairLight);

        Limbs(m, 0.7f, 1.3f, 0.3f, Cloth(Trousers, 0x161830, Cloak, 49), Boot, Sole, Leather, tunic, Skin, Thread, true);
        return new(Species.Veilleur, "Veilleur", "Toi et tes amis, vus par les autres.", 4.3f, 6.8f, m.Pivots, []) { Shapes = m.Tris };
    }

    private static CreatureModel Kitsune()
    {
        const int Fur = 0xE9E2F2, White = 0xFCF8FF, Shade = 0xC8BCDC, Tip = 0x8A6CC8, Robe = 0x5A3F8C, Fold = 0x4A3278, Light = 0x6C50A0,
            Hem = 0x3A2A5C, Sash = 0xE8B45A, SashDark = 0xC08A3C, Mark = 0x38E8D0, Ink = 0x20243F, Nose = 0x2A2038, Rose = 0xF0B0C8, Wood = 0x6E4A3A;
        var m = new Model();
        var robe = Cloth(Robe, Fold, Light, 51);
        var fur = Craft.Fur(Fur, White, Shade, White, 52, 0);
        var sash = Pelt.Solid(Sash, SashDark, 53);

        m.Pivots[Limb.Body] = At(0, 0.66f, 0);
        // La robe évasée à l'ourlet doré semé de losanges.
        m.Box(Limb.Body, At(0, 0.34f, 0), At(0.48f, 0.18f, 0.36f), px =>
            px.Y < 2 ? Sash : px.Y is 3 or 4 && px.X % 4 == 1 ? new(Mark, true) : robe(px));
        m.Box(Limb.Body, At(0, 0.49f, 0), At(0.4f, 0.14f, 0.3f), robe);
        m.Box(Limb.Body, At(0, 0.63f, 0), At(0.3f, 0.16f, 0.23f), sash);
        m.Box(Limb.Body, At(0, 0.81f, 0), At(0.37f, 0.22f, 0.25f), px =>
        {
            if (px.Face == Face.Near)
            {
                var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
                if (MathF.Abs(middle - px.Y * 0.6f) < 0.8f) return White;
                if (middle < 1.5f && px.Y is 1 or 2) return new(Mark, true);
            }
            return robe(px);
        });
        m.Box(Limb.Body, At(0, 0.63f, 0.15f), At(0.22f, 0.13f, 0.08f), sash);
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Body, At(side * 0.04f, 0.6f, 0.19f), At(side * 0.19f, 0.34f, 0.24f), Vector3.UnitX, 0.11f, (t, _, edge) => edge < 0.022f ? SashDark : t > 0.7f ? Mark : Sash);
        m.Box(Limb.Body, At(0.2f, 0.54f, -0.08f), At(0.11f, 0.13f, 0.09f), px => px.Y >= px.Rows - 1 || px.Y == 1 ? Sash : Wood);

        m.Pivots[Limb.Head] = At(0, 0.93f, 0);
        m.Box(Limb.Head, At(0, 1.13f, -0.01f), At(0.42f, 0.36f, 0.31f), px =>
        {
            if (px.Face == Face.Near)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (x is 2 or 3 && px.Y is 5 or 6 or 7) return x == 2 && px.Y == 7 ? new(0xFFFFFF, true) : x == 3 && px.Y == 5 ? (Paint)0x6A4AA0 : Ink;
                if (px.Y == 8 && x is >= 1 and <= 3 || px.Y == 9 && x == 1) return new(Mark, true);
                if (px.Y is 3 or 4 && x is 1 or 2) return Rose;
                if (x >= px.Columns / 2 - 1 && px.Y >= px.Rows - 3) return new(Mark, true);
            }
            if (px.Face is Face.Left or Face.Right && px.Y is 4 or 5 && px.X < 5) return new(Mark, true);
            return fur(px);
        });
        // Le museau pointu.
        m.Box(Limb.Head, At(0, 1.07f, -0.21f), At(0.19f, 0.14f, 0.11f), px => px.Face == Face.Near && px.Y == 0 ? Shade : White);
        m.Box(Limb.Head, At(0, 1.06f, -0.29f), At(0.11f, 0.09f, 0.07f), px => px.Face == Face.Near && px.Y == 0 ? Nose : White);
        m.Box(Limb.Head, At(0, 1.095f, -0.325f), At(0.055f, 0.045f, 0.035f), _ => Nose);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.13f, 1.27f, 0), At(side * 0.27f, 1.63f, 0.02f), Vector3.UnitX, 0.21f,
                (t, s, edge) => t > 0.72f ? Tip : edge < 0.028f ? Fur : MathF.Abs(s) < 0.05f ? Rose : Shade);
            for (var i = 0; i < 3; i++)
                m.Tuft(Limb.Head, At(side * 0.2f, 1.08f - i * 0.045f, -0.08f + i * 0.04f), At(side * (0.37f - i * 0.03f), 1.06f - i * 0.1f, 0.02f + i * 0.04f), Vector3.UnitY, 0.12f, Fur, White);
        }
        m.Tuft(Limb.Head, At(0, 1.3f, -0.05f), At(0.04f, 1.44f, -0.13f), Vector3.UnitX, 0.12f, Fur, Tip);

        // La grande queue touffue, au bout lumineux.
        m.Pivots[Limb.Tail] = At(0, 0.55f, 0.14f);
        Vector3[] tail = [At(0, 0.52f, 0.15f), At(0, 0.54f, 0.36f), At(0, 0.72f, 0.55f), At(0, 0.96f, 0.6f), At(0, 1.13f, 0.54f)];
        float[] thick = [0.14f, 0.26f, 0.3f, 0.2f];
        for (var i = 0; i < 4; i++)
        {
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var tip = i == 3;
            m.Beam(Limb.Tail, tail[i] - d * 0.04f, tail[i + 1] + d * 0.02f, thick[i], thick[i], tip ? Craft.Fur(Tip, Shade, Hem, Tip, 54, 0) : fur);
        }
        foreach (var side in (float[])[-1, 1])
        {
            m.Tuft(Limb.Tail, At(side * 0.12f, 0.62f, 0.44f), At(side * 0.22f, 0.82f, 0.68f), Vector3.UnitZ, 0.19f, Fur, White);
            m.Tuft(Limb.Tail, At(side * 0.11f, 0.9f, 0.6f), At(side * 0.17f, 1.14f, 0.72f), Vector3.UnitZ, 0.16f, Tip, Shade);
        }
        m.Box(Limb.Tail, At(0, 1.17f, 0.52f), At(0.11f, 0.13f, 0.11f), px => new Paint(px.X == 1 && px.Y == 2 ? 0xFFFFFF : Mark, true));

        Limbs(m, 0.42f, 0.88f, 0.22f, Cloth(Hem, 0x2C1E48, Fold, 55), Hem, Wood, Sash, (px) => px.Along > 0.72f ? Sash : robe(px), Fur, Tip, false);
        return new(Species.Kitsa, "Kitsa", "Esprit-renard des grands arbres. Tisse, cuisine et raconte.", 0.8f, 2f, m.Pivots, []) { Shapes = m.Tris };
    }

    private static CreatureModel Fisher()
    {
        const int Skin = 0x7FB8B0, Shade = 0x5E9490, Pale = 0xA8D8CC, Blue = 0x2F4A8C, Fold = 0x243C74, Wave = 0x4A6CB0, Sash = 0xE8D6AC,
            SashDark = 0xC4B088, Straw = 0xD9A95A, Weave = 0xB8883E, StrawLight = 0xECC478, Dark = 0x243056, Glow = 0x8FFFF0, Reed = 0x8A9A4A, Wood = 0x6E4A3A;
        var m = new Model();
        var blue = Cloth(Blue, Fold, Wave, 57);
        var sash = Pelt.Solid(Sash, SashDark, 58);
        // La paille tressée : des brins croisés.
        Func<Pixel, Paint> straw = px => (px.X / 2 + px.Y / 2) % 2 == 0 ? px.X % 2 == 0 ? StrawLight : Straw : px.Y % 2 == 0 ? Weave : Straw;
        Func<Pixel, Paint> waves = px => px.Y is 2 or 3 && (px.X + (px.Y == 3 ? 2 : 0)) % 4 < 2 ? Wave : px.Y == 0 ? Sash : blue(px);

        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Box(Limb.Body, At(0, 0.55f, 0), At(0.5f, 0.18f, 0.34f), waves);
        m.Box(Limb.Body, At(0, 0.7f, 0), At(0.43f, 0.16f, 0.29f), blue);
        m.Box(Limb.Body, At(0, 0.79f, 0), At(0.44f, 0.09f, 0.3f), sash);
        m.Box(Limb.Body, At(0, 1.02f, 0), At(0.43f, 0.4f, 0.27f), px =>
        {
            if (px.Face == Face.Near && MathF.Abs(Math.Abs(px.X - (px.Columns - 1) / 2f) - px.Y * 0.45f) < 0.8f) return Sash;
            return waves(px);
        });
        m.Beam(Limb.Body, At(0.18f, 1.2f, -0.145f), At(-0.17f, 0.8f, -0.155f), 0.05f, 0.02f, sash);
        // Une nasse tressée dans le dos, et ses roseaux.
        m.Box(Limb.Body, At(0, 0.94f, 0.23f), At(0.28f, 0.34f, 0.18f), px => px.Y >= px.Rows - 2 || px.Y == 1 ? Wood : straw(px));
        for (var i = 0; i < 4; i++)
        {
            Vector3 foot = At(-0.09f + i * 0.06f, 1.08f, 0.24f), head = At(-0.14f + i * 0.09f, 1.46f - i % 2 * 0.08f, 0.31f);
            m.Beam(Limb.Body, foot, head, 0.028f, 0.028f, _ => Reed);
            m.Box(Limb.Body, head, At(0.05f, 0.09f, 0.05f), _ => Wood);
        }

        m.Pivots[Limb.Head] = At(0, 1.2f, 0);
        m.Box(Limb.Head, At(0, 1.23f, 0), At(0.12f, 0.08f, 0.12f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.41f, 0), At(0.37f, 0.31f, 0.33f), px =>
            Visage(px, 0x1E2A50, Shade, Shade, Dark, Pale)
            ?? (px.Face == Face.Near && px.Y >= px.Rows - 2 && px.X % 3 == 1 ? new Paint(Glow, true)
                : Pelt.Grain(px.X / 2 + (int)px.Face * 9, px.Y / 2, 59, 6) == 0 ? (Paint)Shade : Skin));
        foreach (var side in (float[])[-1, 1])
        {
            // Ouïes en éventail de chaque côté.
            var root = At(side * 0.17f, 1.37f, 0.02f);
            foreach (var (y, z) in ((float, float)[])[(1.54f, 0.1f), (1.39f, 0.14f), (1.24f, 0.09f)])
                m.Flap(Limb.Head, root, At(side * 0.39f, y, z), Vector3.UnitY, 0.11f, (t, s, edge) => new(MathF.Abs(s) < 0.02f || edge < 0.018f ? Glow : Shade, t > 0.5f));
            m.Beam(Limb.Head, At(side * 0.05f, 1.32f, -0.17f), At(side * 0.13f, 1.24f, -0.18f), 0.018f, 0.018f, _ => Shade);
            m.Beam(Limb.Head, At(side * 0.13f, 1.24f, -0.18f), At(side * 0.14f, 1.13f, -0.14f), 0.014f, 0.014f, _ => Shade);
        }
        // Le grand chapeau de paille et sa perle.
        foreach (var (size, y) in ((float, float)[])[(0.78f, 1.57f), (0.56f, 1.615f), (0.4f, 1.665f), (0.26f, 1.715f), (0.13f, 1.765f)])
            m.Box(Limb.Head, At(0, y, 0), At(size, 0.05f, size), px =>
                px.Face is Face.Top or Face.Bottom && (px.X == 0 || px.Y == 0 || px.X == px.Columns - 1 || px.Y == px.Rows - 1) ? Wood : straw(px));
        m.Box(Limb.Head, At(0, 1.82f, 0), At(0.07f, 0.07f, 0.07f), _ => new Paint(Glow, true));
        foreach (var (x, z) in ((float, float)[])[(0.36f, 0.2f), (-0.36f, 0.2f), (0.36f, -0.24f), (-0.36f, -0.24f)])
        {
            m.Beam(Limb.Head, At(x, 1.55f, z), At(x, 1.46f, z), 0.014f, 0.014f, _ => Wood);
            m.Box(Limb.Head, At(x, 1.43f, z), At(0.05f, 0.065f, 0.05f), _ => new Paint(Glow, true));
        }

        Limbs(m, 0.55f, 1.12f, 0.27f, Cloth(Dark, 0x1C2648, Wave, 60), Wood, Dark, Sash, px => px.Along > 0.72f ? Sash : blue(px), Skin, Glow, true);
        return new(Species.Neli, "Nélis", "Peuple des lacs : pêche, herborise et vit sur pilotis.", 0.8f, 2f, m.Pivots, []) { Shapes = m.Tris };
    }
}
