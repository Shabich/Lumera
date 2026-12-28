using System.Numerics;

namespace Lumera.Core;

/// <summary>Les peuples : visages, habits brodés, mains et accessoires.</summary>
public static partial class Creatures
{
    /// <summary>Jambes bottées et bras à mains, communs aux trois peuples.</summary>
    private static void Limbs(Beast b, float hip, float shoulderY, float shoulderX, Skin trousers, int boot, int sole,
        Skin sleeve, int hand, int cuff, bool glowCuff)
    {
        var p = Beast.P;
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.12f;
            b.Tube(limb, trousers, 10, new(x, hip, 0, 0.105f), new(x, hip * 0.55f, -0.01f, 0.08f), new(x, 0.2f, 0, 0.072f));
            b.Tube(limb, Beast.Plain(boot), 10, new(x, 0.24f, 0, 0.09f), new(x, 0.07f, -0.01f, 0.085f), new(x, 0.035f, -0.03f, 0.08f, 0.04f));
            b.Tube(limb, Beast.Plain(boot), 8, new(x, 0.07f, -0.02f, 0.075f, 0.055f), new(x, 0.055f, -0.13f, 0.06f, 0.04f), new(x, 0.05f, -0.16f, 0.025f, 0.02f));
            b.Tube(limb, Beast.Plain(sole), 10, new(x, 0.02f, 0.05f, 0.08f, 0.02f), new(x, 0.02f, -0.15f, 0.065f, 0.02f));
            b.Pivot(limb, x, hip, 0);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var x = side * shoulderX;
            b.Tube(limb, sleeve, 10, new(x * 0.9f, shoulderY, 0, 0.085f), new(x * 1.12f, shoulderY - 0.24f, 0.01f, 0.062f), new(x * 1.2f, shoulderY - 0.42f, -0.01f, 0.07f));
            b.Pivot(limb, x, shoulderY, 0);
            var wrist = p(x * 1.2f, shoulderY - 0.45f, -0.01f);
            Shapes.Tube(b.Tris, limb, [new(wrist + p(0, 0.05f, 0), 0.075f, 0.075f), new(wrist, 0.078f, 0.078f)], Beast.Plain(cuff), 10, 1, glowCuff);
            b.Blob(limb, wrist + p(0, -0.065f, -0.005f), p(0.09f, 0.11f, 0.1f), hand);
            for (var i = -1; i <= 1; i++)
                b.Spike(limb, wrist + p(0, -0.09f, i * 0.028f - 0.01f), wrist + p(0, -0.165f, i * 0.036f - 0.02f), 0.018f, hand);
            b.Spike(limb, wrist + p(-side * 0.03f, -0.06f, -0.03f), wrist + p(-side * 0.055f, -0.11f, -0.07f), 0.018f, hand);
        }
    }

    private static CreatureModel Watcher()
    {
        const int Cloak = 0x2B2F55, Fold = 0x222648, Tunic = 0x383D6B, Legs = 0x1E2140, Boot = 0x4A3348, Sole = 0x241A28,
            Skin = 0xE8C9A8, Hair = 0x3A2A3E, Leather = 0x8A5A3C, Metal = 0xD9C878, Thread = 0x38E8D0;
        var b = new Beast();
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 1.02f, 0);
        b.Tube(Limb.Body, (_, _, ring, side) => side % 4 == 0 ? Cloak : Tunic, 14, new(0, 0.68f, 0, 0.2f, 0.13f), new(0, 0.82f, 0, 0.19f, 0.12f),
            new(0, 1.06f, 0, 0.24f, 0.14f), new(0, 1.28f, 0, 0.27f, 0.15f), new(0, 1.4f, 0, 0.14f, 0.11f));
        // Ceinture, boucle, sacoche et broderie lumineuse.
        b.Tube(Limb.Body, Beast.Plain(Leather), 14, new(0, 0.78f, 0, 0.205f, 0.135f), new(0, 0.85f, 0, 0.2f, 0.13f));
        b.Blob(Limb.Body, p(0, 0.815f, -0.14f), p(0.09f, 0.07f, 0.03f), Metal);
        b.Blob(Limb.Body, p(0.2f, 0.72f, -0.08f), p(0.12f, 0.16f, 0.1f), Leather);
        for (var i = 0; i < 5; i++) b.Blob(Limb.Body, p(0, 0.93f + i * 0.085f, -0.125f - i * 0.006f + (i == 4 ? 0.012f : 0)), p(0.03f, 0.045f, 0.02f), Thread, true);
        foreach (var side in (float[])[-1, 1])
        {
            b.Tube(Limb.Body, Beast.Plain(Leather), 6, new(side * 0.2f, 1.33f, -0.11f, 0.028f), new(side * 0.02f, 1.02f, -0.15f, 0.028f), new(side * -0.14f, 0.84f, -0.13f, 0.028f));
            b.Blob(Limb.Body, p(side * 0.27f, 1.35f, 0), p(0.17f, 0.11f, 0.22f), Cloak);
        }
        // La cape tombe dans le dos, bordée de fil lumineux.
        Vector3[] left = [p(-0.22f, 1.36f, 0.11f), p(-0.3f, 0.9f, 0.24f), p(-0.34f, 0.42f, 0.3f)];
        Vector3[] right = [p(0.22f, 1.36f, 0.11f), p(0.3f, 0.9f, 0.24f), p(0.34f, 0.42f, 0.3f)];
        Vector3[] middle = [p(0, 1.38f, 0.13f), p(0, 0.9f, 0.2f), p(0, 0.48f, 0.34f)];
        Shapes.Web(b.Tris, Limb.Body, left, middle, (t, u) => (int)(u * 7) % 2 == 0 ? Cloak : Fold, 0, 9, 7);
        Shapes.Web(b.Tris, Limb.Body, middle, right, (t, u) => (int)(u * 7) % 2 == 0 ? Cloak : Fold, 0, 9, 7);
        foreach (var edge in (Vector3[][])[[left[2], middle[2]], [middle[2], right[2]]])
            Shapes.Tube(b.Tris, Limb.Body, [new(edge[0], 0.016f, 0.016f), new(edge[1], 0.016f, 0.016f)], Beast.Plain(Thread), 6, 2, true);
        // La capuche rabattue.
        b.Tube(Limb.Body, Beast.Plain(Fold), 10, new(-0.2f, 1.36f, 0.08f, 0.05f), new(0, 1.3f, 0.19f, 0.1f), new(0.2f, 1.36f, 0.08f, 0.05f));

        b.Pivot(Limb.Head, 0, 1.38f, 0);
        b.Tube(Limb.Head, Beast.Plain(Skin), 10, new(0, 1.38f, 0, 0.065f), new(0, 1.48f, 0, 0.065f));
        b.Tube(Limb.Head, Beast.Plain(Skin), 16, new(0, 1.45f, -0.01f, 0.07f), new(0, 1.52f, -0.01f, 0.16f, 0.16f), new(0, 1.64f, 0, 0.19f, 0.18f),
            new(0, 1.76f, 0, 0.14f, 0.14f), new(0, 1.8f, 0, 0.05f));
        // Cheveux : calotte et mèches.
        b.Blob(Limb.Head, p(0, 1.73f, 0.04f), p(0.42f, 0.24f, 0.37f), Hair);
        b.Blob(Limb.Head, p(0, 1.62f, 0.11f), p(0.38f, 0.3f, 0.2f), Hair);
        b.Tufts(Limb.Head, p(0, 1.71f, 0.04f), p(0.18f, 0.11f, 0.16f), 70, 0.1f, Hair, 0x523A56, 13);
        for (var i = 0; i < 5; i++) b.Spike(Limb.Head, p(-0.12f + i * 0.06f, 1.79f, -0.11f), p(-0.15f + i * 0.065f, 1.69f, -0.2f), 0.045f, Hair);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.075f, 1.625f, -0.172f), side, 0.05f, Thread, true);
            b.Spike(Limb.Head, p(side * 0.035f, 1.675f, -0.19f), p(side * 0.13f, 1.69f, -0.16f), 0.014f, Hair);
            b.Blob(Limb.Head, p(side * 0.19f, 1.6f, 0), p(0.04f, 0.08f, 0.06f), Skin);
        }
        b.Spike(Limb.Head, p(0, 1.61f, -0.17f), p(0, 1.57f, -0.215f), 0.025f, Skin);
        b.Spike(Limb.Head, p(-0.035f, 1.53f, -0.163f), p(0.035f, 1.53f, -0.163f), 0.009f, 0xA86C64);

        Limbs(b, 0.72f, 1.3f, 0.31f, (_, _, ring, _) => ring == 2 ? Tunic : Legs, Boot, Sole, (a, _, _, _) => a > 0.75f ? Cloak : Tunic, Skin, Thread, true);
        return b.Model(Species.Veilleur, "Veilleur", "Toi et tes amis, vus par les autres.", 4.3f, 6.8f);
    }

    private static CreatureModel Kitsune()
    {
        const int Fur = 0xE9E2F2, Tip = 0x8A6CC8, Robe = 0x5A3F8C, Hem = 0x3A2A5C, Sash = 0xE8B45A, Mark = 0x38E8D0, Eye = 0x20243F,
            Nose = 0x2A2038, Rose = 0xF0B0C8, Wood = 0x6E4A3A;
        var b = new Beast();
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 0.66f, 0);
        b.Tube(Limb.Body, (along, _, ring, side) => along < 0.16f ? Sash : (ring + side) % 6 == 0 ? Hem : Robe, 16,
            new(0, 0.3f, 0, 0.25f, 0.2f), new(0, 0.45f, 0, 0.21f, 0.16f), new(0, 0.62f, 0, 0.14f, 0.11f), new(0, 0.82f, 0, 0.19f, 0.13f), new(0, 0.93f, 0, 0.09f, 0.08f));
        b.Tube(Limb.Body, Beast.Plain(Sash), 14, new(0, 0.58f, 0, 0.155f, 0.125f), new(0, 0.67f, 0, 0.16f, 0.125f));
        b.Blob(Limb.Body, p(0, 0.62f, 0.15f), p(0.2f, 0.12f, 0.08f), Sash);
        foreach (var side in (float[])[-1, 1])
        {
            b.Tube(Limb.Body, Beast.Plain(Fur), 7, new(side * 0.1f, 0.91f, -0.07f, 0.03f), new(side * 0.02f, 0.72f, -0.125f, 0.028f));
            b.Blob(Limb.Body, p(side * 0.07f, 0.54f, -0.15f), p(0.04f, 0.09f, 0.02f), Mark, true);
        }
        b.Blob(Limb.Body, p(0, 0.75f, -0.135f), p(0.07f, 0.09f, 0.035f), Mark, true);
        b.Blob(Limb.Body, p(0.19f, 0.5f, -0.07f), p(0.11f, 0.13f, 0.09f), Wood);

        b.Pivot(Limb.Head, 0, 0.93f, 0);
        b.Tube(Limb.Head, Beast.Plain(Fur), 16, new(0, 1.0f, 0.08f, 0.09f), new(0, 1.11f, 0.02f, 0.21f, 0.18f), new(0, 1.11f, -0.1f, 0.19f, 0.15f),
            new(0, 1.05f, -0.2f, 0.09f, 0.075f), new(0, 1.035f, -0.31f, 0.045f, 0.04f), new(0, 1.035f, -0.34f, 0.015f, 0.015f));
        b.Blob(Limb.Head, p(0, 1.055f, -0.335f), p(0.055f, 0.038f, 0.035f), Nose);
        b.Spike(Limb.Head, p(-0.045f, 1.0f, -0.29f), p(0.045f, 1.0f, -0.29f), 0.008f, Nose, p(0, -0.018f, -0.012f));
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.09f, 1.14f, -0.225f), side, 0.07f, Eye);
            b.Spike(Limb.Head, p(side * 0.05f, 1.2f, -0.215f), p(side * 0.17f, 1.24f, -0.13f), 0.014f, Mark, default, true);
            b.Spike(Limb.Head, p(side * 0.13f, 1.08f, -0.2f), p(side * 0.23f, 1.1f, -0.08f), 0.012f, Rose);
            b.Ear(p(side * 0.11f, 1.24f, -0.01f), p(side * 0.25f, 1.55f, 0.02f), 0.085f, Fur, Rose);
            b.Spike(Limb.Head, p(side * 0.215f, 1.45f, 0.015f), p(side * 0.265f, 1.6f, 0.025f), 0.035f, Tip);
            for (var i = 0; i < 4; i++)
                b.Spike(Limb.Head, p(side * 0.16f, 1.1f - i * 0.035f, -0.06f + i * 0.02f), p(side * (0.3f - i * 0.02f), 1.07f - i * 0.07f, 0.04f + i * 0.02f), 0.038f, Fur);
        }
        b.Tufts(Limb.Head, p(0, 1.26f, -0.02f), p(0.05f, 0.04f, 0.07f), 12, 0.08f, Fur, Tip, 14);

        // La grande queue touffue, au bout lumineux.
        b.Pivot(Limb.Tail, 0, 0.55f, 0.14f);
        Ring[] tail = [new(0, 0.52f, 0.14f, 0.06f), new(0, 0.54f, 0.36f, 0.13f), new(0, 0.72f, 0.56f, 0.17f), new(0, 0.96f, 0.6f, 0.12f), new(0, 1.12f, 0.54f, 0.03f)];
        b.Tube(Limb.Tail, (along, _, ring, side) => along > 0.72f ? Tip : (ring + side) % 7 == 0 ? Tip : Fur, 14, tail);
        b.Tufts(Limb.Tail, p(0, 0.62f, 0.45f), p(0.13f, 0.15f, 0.14f), 50, 0.1f, Fur, 0xD8CCEC, 15);
        b.Tufts(Limb.Tail, p(0, 0.94f, 0.6f), p(0.1f, 0.14f, 0.1f), 36, 0.09f, Tip, Fur, 16);
        b.Blob(Limb.Tail, p(0, 1.14f, 0.53f), p(0.11f, 0.14f, 0.11f), Mark, true);

        Limbs(b, 0.44f, 0.88f, 0.22f, Beast.Plain(Hem), Hem, Wood, (a, _, _, _) => a > 0.72f ? Sash : Robe, Fur, Tip, false);
        return b.Model(Species.Kitsa, "Kitsa", "Esprit-renard des grands arbres. Tisse, cuisine et raconte.", 0.8f, 2f);
    }

    private static CreatureModel Fisher()
    {
        const int Skin = 0x7FB8B0, Shade = 0x5E9490, Cloth = 0x2F4A8C, Wave = 0x4A6CB0, Sash = 0xE8D6AC, Straw = 0xD9A95A, Weave = 0xB8883E,
            Dark = 0x243056, Eye = 0x141830, Glow = 0x8FFFF0, Reed = 0x8A9A4A, Wood = 0x6E4A3A;
        var b = new Beast();
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 0.9f, 0);
        b.Tube(Limb.Body, (along, _, ring, side) => along < 0.14f ? Sash : ring % 4 == 1 && side % 2 == 0 ? Wave : Cloth, 16,
            new(0, 0.48f, 0, 0.26f, 0.18f), new(0, 0.66f, 0, 0.2f, 0.14f), new(0, 0.9f, 0, 0.21f, 0.14f), new(0, 1.12f, 0, 0.24f, 0.14f), new(0, 1.22f, 0, 0.09f, 0.08f));
        b.Tube(Limb.Body, Beast.Plain(Sash), 14, new(0, 0.65f, 0, 0.21f, 0.15f), new(0, 0.73f, 0, 0.21f, 0.15f));
        b.Tube(Limb.Body, Beast.Plain(Sash), 6, new(0.16f, 1.17f, -0.1f, 0.03f), new(0, 0.92f, -0.15f, 0.03f), new(-0.15f, 0.73f, -0.13f, 0.03f));
        // Une nasse tressée dans le dos.
        b.Tube(Limb.Body, (_, _, ring, side) => (ring + side) % 2 == 0 ? Straw : Weave, 12,
            new(0, 0.72f, 0.2f, 0.07f), new(0, 0.95f, 0.24f, 0.14f, 0.11f), new(0, 1.14f, 0.23f, 0.16f, 0.12f));
        for (var i = 0; i < 4; i++) b.Spike(Limb.Body, p(-0.09f + i * 0.06f, 1.13f, 0.24f), p(-0.13f + i * 0.085f, 1.5f - i % 2 * 0.07f, 0.3f), 0.018f, Reed);

        b.Pivot(Limb.Head, 0, 1.2f, 0);
        b.Tube(Limb.Head, Beast.Plain(Skin), 10, new(0, 1.18f, 0, 0.06f), new(0, 1.28f, 0, 0.06f));
        b.Tube(Limb.Head, (_, h, ring, side) => Noise.Hash(96, ring, side, 0) % 7 == 0 ? Shade : Skin, 16,
            new(0, 1.26f, -0.01f, 0.07f), new(0, 1.34f, -0.02f, 0.16f, 0.14f), new(0, 1.44f, 0, 0.18f, 0.17f), new(0, 1.54f, 0, 0.13f, 0.13f), new(0, 1.57f, 0, 0.04f));
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.085f, 1.42f, -0.16f), side, 0.065f, Eye);
            // Ouïes en éventail de chaque côté.
            var root = p(side * 0.16f, 1.36f, 0.02f);
            Vector3[] ribs = [p(side * 0.34f, 1.5f, 0.09f), p(side * 0.36f, 1.38f, 0.11f), p(side * 0.3f, 1.25f, 0.08f)];
            foreach (var rib in ribs) b.Spike(Limb.Head, root, rib, 0.012f, Glow, default, true);
            for (var i = 0; i < 2; i++) Shapes.Web(b.Tris, Limb.Head, [root, ribs[i]], [root, ribs[i + 1]], (t, _) => Shapes.Mix(Shade, Glow, t), 0.2f, 4, 3);
            b.Tube(Limb.Head, Beast.Plain(Shade), 5, new(side * 0.035f, 1.34f, -0.16f, 0.009f), new(side * 0.11f, 1.27f, -0.17f, 0.007f), new(side * 0.12f, 1.17f, -0.13f, 0.002f));
        }
        b.Spike(Limb.Head, p(-0.045f, 1.335f, -0.165f), p(0.045f, 1.335f, -0.165f), 0.009f, Dark, p(0, -0.015f, -0.008f));
        // Le grand chapeau de paille, tressé en anneaux, et sa perle.
        b.Tube(Limb.Head, (_, _, ring, side) => (ring + side / 2) % 2 == 0 ? Straw : Weave, 8, new(-0.001f, 1.52f, 0, 0.001f), new(0, 1.52f, 0.001f, 0.001f));
        Vector3 Brim(int i, float r, float y) => p(MathF.Cos(i * MathF.Tau / 20) * r, y, MathF.Sin(i * MathF.Tau / 20) * r);
        (float R, float Y)[] hat = [(0.46f, 1.54f), (0.38f, 1.59f), (0.3f, 1.62f), (0.22f, 1.67f), (0.13f, 1.73f), (0.05f, 1.8f), (0.001f, 1.82f)];
        for (var k = 0; k + 1 < hat.Length; k++)
        for (var i = 0; i < 20; i++)
        {
            var color = (i + k) % 2 == 0 ? Straw : Weave;
            b.Tris.Add(new(Limb.Head, Brim(i, hat[k].R, hat[k].Y), Brim(i + 1, hat[k].R, hat[k].Y), Brim(i + 1, hat[k + 1].R, hat[k + 1].Y), color, false));
            b.Tris.Add(new(Limb.Head, Brim(i, hat[k].R, hat[k].Y), Brim(i + 1, hat[k + 1].R, hat[k + 1].Y), Brim(i, hat[k + 1].R, hat[k + 1].Y), color, false));
        }
        b.Blob(Limb.Head, p(0, 1.83f, 0), p(0.06f, 0.07f, 0.06f), Glow, true);
        for (var i = 0; i < 4; i++)
        {
            var at = Brim(i * 5 + 3, 0.45f, 1.53f);
            b.Spike(Limb.Head, at, at - p(0, 0.09f, 0), 0.006f, Wood);
            b.Blob(Limb.Head, at - p(0, 0.11f, 0), p(0.045f, 0.055f, 0.045f), Glow, true);
        }

        Limbs(b, 0.6f, 1.12f, 0.27f, (_, _, ring, _) => ring % 3 == 0 ? Wave : Dark, Wood, Dark, (a, _, _, _) => a > 0.72f ? Sash : Cloth, Skin, Glow, true);
        return b.Model(Species.Neli, "Nélis", "Peuple des lacs : pêche, herborise et vit sur pilotis.", 0.8f, 2f);
    }
}
