using System.Numerics;

namespace Lumera.Core;

/// <summary>Les animaux : pelages en mèches, grands yeux, pattes articulées et détails lumineux.</summary>
public static partial class Creatures
{
    private static Limb[] FourLegs => [Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR];

    /// <summary>La patte, son côté (-1 ou 1) et si elle est à l'avant.</summary>
    private static (Limb Limb, float Side, bool Front) Foot(Limb limb) =>
        (limb, limb is Limb.LegFL or Limb.LegBL ? -1 : 1, limb is Limb.LegFL or Limb.LegFR);

    private static CreatureModel Deer()
    {
        const int Coat = 0x6E5A7A, Dark = 0x4A3B55, Light = 0x8A7496, Belly = 0xD6C6D6, Hoof = 0x2A2036,
            Turquoise = 0x38E8D0, Violet = 0x9B6CFF, Eye = 0x1A1430, Nose = 0x241A2E;
        var b = new Beast();
        var p = Beast.P;
        Skin fur = (_, h, ring, side) => h < -0.6f ? Belly : h > 0.75f ? Dark : Noise.Hash(90, ring, side, 0) % 4 == 0 ? Light : Coat;

        b.Pivot(Limb.Body, 0, 0.95f, 0);
        b.Tube(Limb.Body, fur, 14, new(0, 1.0f, -0.48f, 0.14f, 0.18f), new(0, 0.98f, -0.3f, 0.25f, 0.28f), new(0, 0.93f, 0.02f, 0.21f, 0.22f),
            new(0, 0.96f, 0.3f, 0.23f, 0.25f), new(0, 0.98f, 0.5f, 0.11f, 0.13f));
        b.Tufts(Limb.Body, p(0, 0.96f, -0.34f), p(0.2f, 0.24f, 0.18f), 46, 0.07f, Belly, Light, 1);
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 7; i++)
                b.Blob(Limb.Body, p(side * (0.225f - Math.Abs(i - 2) * 0.008f), 1.08f - i % 2 * 0.09f, -0.26f + i * 0.11f),
                    p(0.025f, 0.05f - i * 0.003f, 0.05f - i * 0.003f), Turquoise, true);

        b.Pivot(Limb.Head, 0, 1.12f, -0.4f);
        b.Tube(Limb.Head, fur, 11, new(0, 1.08f, -0.36f, 0.13f, 0.16f), new(0, 1.3f, -0.48f, 0.085f, 0.1f), new(0, 1.52f, -0.54f, 0.08f, 0.085f));
        b.Tube(Limb.Head, fur, 12, new(0, 1.58f, -0.48f, 0.08f, 0.08f), new(0, 1.62f, -0.58f, 0.14f, 0.13f), new(0, 1.58f, -0.72f, 0.095f, 0.09f),
            new(0, 1.54f, -0.84f, 0.06f, 0.058f), new(0, 1.535f, -0.89f, 0.028f, 0.028f));
        b.Blob(Limb.Head, p(0, 1.565f, -0.875f), p(0.085f, 0.05f, 0.05f), Nose);
        b.Tufts(Limb.Head, p(0, 1.3f, -0.5f), p(0.07f, 0.16f, 0.08f), 18, 0.055f, Belly, Light, 2);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.125f, 1.645f, -0.64f), side, 0.075f, Eye);
            b.Ear(p(side * 0.1f, 1.68f, -0.52f), p(side * 0.34f, 1.8f, -0.44f), 0.06f, Coat, Violet);
            // Les bois : deux perches ramifiées qui éclairent.
            Vector3[] beam = [p(side * 0.06f, 1.72f, -0.56f), p(side * 0.17f, 1.96f, -0.5f), p(side * 0.33f, 2.1f, -0.42f), p(side * 0.36f, 2.3f, -0.48f)];
            for (var i = 0; i < 3; i++)
                Shapes.Tube(b.Tris, Limb.Head, [new(beam[i], 0.032f - i * 0.007f, 0.032f - i * 0.007f), new(beam[i + 1], 0.026f - i * 0.007f, 0.026f - i * 0.007f)],
                    Beast.Plain(Turquoise), 7, 2, true);
            b.Spike(Limb.Head, beam[1], p(side * 0.1f, 2.14f, -0.66f), 0.022f, Turquoise, p(0, 0, -0.04f), true);
            b.Spike(Limb.Head, beam[2], p(side * 0.52f, 2.2f, -0.4f), 0.018f, Turquoise, p(0, 0.02f, 0), true);
            b.Spike(Limb.Head, beam[2], p(side * 0.26f, 2.28f, -0.28f), 0.016f, Turquoise, default, true);
            b.Spike(Limb.Head, beam[3], p(side * 0.3f, 2.44f, -0.52f), 0.016f, Turquoise, default, true);
            foreach (var tip in (Vector3[])[p(side * 0.1f, 2.14f, -0.66f), p(side * 0.52f, 2.2f, -0.4f), p(side * 0.3f, 2.44f, -0.52f)])
                b.Blob(Limb.Head, tip, p(0.05f, 0.06f, 0.05f), 0xC8FFF4, true);
        }

        b.Pivot(Limb.Tail, 0, 1.05f, 0.46f);
        b.Tube(Limb.Tail, fur, 8, new(0, 1.04f, 0.46f, 0.07f), new(0, 1.14f, 0.58f, 0.075f), new(0, 1.2f, 0.66f, 0.02f));
        b.Tufts(Limb.Tail, p(0, 1.13f, 0.6f), p(0.06f, 0.07f, 0.08f), 24, 0.07f, Violet, Belly, 3);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var x = side * 0.16f;
            Ring[] leg = front
                ? [new(x, 0.88f, -0.32f, 0.09f), new(x, 0.52f, -0.29f, 0.045f), new(x, 0.3f, -0.35f, 0.036f), new(x, 0.09f, -0.33f, 0.033f)]
                : [new(x, 0.9f, 0.32f, 0.11f), new(x, 0.6f, 0.24f, 0.058f), new(x, 0.34f, 0.42f, 0.036f), new(x, 0.09f, 0.34f, 0.033f)];
            b.HoofLeg(limb, (a, _, _, _) => a > 0.68f ? Dark : Coat, Hoof, 0.05f, leg);
            b.Blob(limb, leg[^1].At + p(0, 0.05f, 0), p(0.085f, 0.03f, 0.085f), Turquoise, true);
        }
        return b.Model(Species.CerfLanterne, "Cerf-lanterne",
            "Paisible et craintif. Approche-le en marchant. Ses bois éclairent les clairières.", 1.1f, 6.5f);
    }

    private static CreatureModel Pelotin()
    {
        const int Down = 0xEDE3F2, Shade = 0xCBBBDD, Feet = 0x6E5A7A, Eye = 0x20243F, Blue = 0x4AA8FF, Cheek = 0xF4B4C8, Skin = 0xD8A8B8;
        var b = new Beast();
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 0.42f, 0);
        b.Tube(Limb.Body, Beast.Plain(Down), 16, new(0, 0.45f, -0.32f, 0.12f, 0.12f), new(0, 0.44f, -0.2f, 0.27f, 0.25f), new(0, 0.46f, 0.04f, 0.31f, 0.29f),
            new(0, 0.45f, 0.26f, 0.24f, 0.23f), new(0, 0.44f, 0.36f, 0.08f, 0.08f));
        b.Puffs(Limb.Body, p(0, 0.48f, 0.03f), p(0.27f, 0.25f, 0.3f), 110, 0.17f, Down, Shade);

        b.Pivot(Limb.Head, 0, 0.44f, -0.28f);
        b.Tube(Limb.Head, Beast.Plain(Down), 14, new(0, 0.47f, -0.27f, 0.15f, 0.14f), new(0, 0.47f, -0.4f, 0.19f, 0.17f), new(0, 0.45f, -0.5f, 0.12f, 0.1f),
            new(0, 0.445f, -0.53f, 0.04f, 0.035f));
        b.Blob(Limb.Head, p(0, 0.455f, -0.535f), p(0.05f, 0.032f, 0.03f), Skin);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.115f, 0.52f, -0.5f), side, 0.085f, Eye);
            b.Blob(Limb.Head, p(side * 0.14f, 0.44f, -0.49f), p(0.05f, 0.035f, 0.035f), Cheek);
            // Antennes à houppe lumineuse.
            b.Tube(Limb.Head, Beast.Plain(Feet), 6, new(side * 0.07f, 0.6f, -0.4f, 0.014f), new(side * 0.1f, 0.76f, -0.45f, 0.011f), new(side * 0.15f, 0.87f, -0.42f, 0.008f));
            b.Blob(Limb.Head, p(side * 0.15f, 0.89f, -0.42f), p(0.1f, 0.1f, 0.1f), Blue, true);
            for (var i = 0; i < 6; i++)
                b.Spike(Limb.Head, p(side * 0.15f, 0.89f, -0.42f),
                    p(side * 0.15f + MathF.Cos(i * 1.047f) * 0.1f, 0.89f + MathF.Sin(i * 1.047f) * 0.1f, -0.4f), 0.012f, 0xA8DCFF, default, true);
        }

        b.Pivot(Limb.Tail, 0, 0.48f, 0.33f);
        b.Tube(Limb.Tail, Beast.Plain(Shade), 9, new(0, 0.48f, 0.32f, 0.06f), new(0, 0.54f, 0.43f, 0.1f), new(0, 0.58f, 0.5f, 0.03f));
        b.Puffs(Limb.Tail, p(0, 0.54f, 0.44f), p(0.08f, 0.08f, 0.08f), 16, 0.11f, Shade, Down);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.19f, z = front ? -0.18f : 0.2f;
            b.Leg(limb, Beast.Plain(Feet), Skin, 0x4A3B55, 0.036f, new(x, 0.27f, z, 0.075f), new(x, 0.14f, z, 0.048f), new(x, 0.05f, z - 0.01f, 0.05f));
        }
        return b.Model(Species.Pelotin, "Pelotin", "Boule de duvet curieuse. Vient vers qui tient du blé-lune.", 0.9f, 3.5f);
    }

    private static CreatureModel Swinger()
    {
        const int Fur = 0x4C5AA8, Dark = 0x2F3670, Light = 0x6A7AC8, Face = 0xE4D4F0, Eye = 0x141830, Turquoise = 0x38E8D0,
            Violet = 0x9B6CFF, Hand = 0xC9A8D8;
        var b = new Beast();
        var p = Beast.P;
        Skin fur = (_, h, ring, side) => h < -0.55f ? Face : Noise.Hash(91, ring, side, 0) % 4 == 0 ? Light : h > 0.7f ? Dark : Fur;

        b.Pivot(Limb.Body, 0, 0.55f, 0);
        b.Tube(Limb.Body, fur, 12, new(0, 0.62f, -0.24f, 0.1f, 0.11f), new(0, 0.6f, -0.1f, 0.17f, 0.17f), new(0, 0.53f, 0.08f, 0.14f, 0.14f),
            new(0, 0.52f, 0.24f, 0.12f, 0.12f), new(0, 0.53f, 0.3f, 0.05f, 0.05f));
        b.Tufts(Limb.Body, p(0, 0.58f, -0.04f), p(0.15f, 0.15f, 0.2f), 60, 0.06f, Fur, Light, 6);
        for (var i = 0; i < 5; i++) b.Blob(Limb.Body, p(0, 0.77f - i * 0.028f, -0.14f + i * 0.09f), p(0.05f, 0.04f, 0.055f), Violet, true);

        b.Pivot(Limb.Head, 0, 0.7f, -0.2f);
        b.Tube(Limb.Head, fur, 14, new(0, 0.8f, -0.13f, 0.09f, 0.09f), new(0, 0.84f, -0.24f, 0.2f, 0.18f), new(0, 0.83f, -0.36f, 0.19f, 0.16f),
            new(0, 0.8f, -0.43f, 0.1f, 0.09f));
        b.Blob(Limb.Head, p(0, 0.82f, -0.39f), p(0.3f, 0.24f, 0.12f), Face);
        b.Blob(Limb.Head, p(0, 0.755f, -0.46f), p(0.13f, 0.09f, 0.07f), Face);
        b.Blob(Limb.Head, p(0, 0.782f, -0.5f), p(0.045f, 0.03f, 0.02f), Eye);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.085f, 0.855f, -0.445f), side, 0.095f, Eye);
            b.Ear(p(side * 0.16f, 0.93f, -0.24f), p(side * 0.36f, 1.1f, -0.2f), 0.09f, Dark, Violet);
        }
        b.Tufts(Limb.Head, p(0, 0.94f, -0.26f), p(0.06f, 0.06f, 0.08f), 14, 0.08f, Light, Violet, 7);

        // La longue queue remonte en crosse et finit en lanterne.
        b.Pivot(Limb.Tail, 0, 0.56f, 0.24f);
        Ring[] tail =
        [
            new(0, 0.54f, 0.24f, 0.06f), new(0, 0.56f, 0.5f, 0.045f), new(0, 0.72f, 0.66f, 0.04f), new(0, 0.95f, 0.68f, 0.035f),
            new(0, 1.14f, 0.56f, 0.03f), new(0, 1.18f, 0.42f, 0.026f),
        ];
        b.Tube(Limb.Tail, (_, _, ring, _) => ring % 4 == 0 ? Violet : Dark, 9, tail);
        b.Blob(Limb.Tail, p(0, 1.14f, 0.38f), p(0.17f, 0.19f, 0.17f), Turquoise, true);
        for (var i = 0; i < 5; i++)
        {
            var a = i * MathF.Tau / 5;
            b.Spike(Limb.Tail, p(0, 1.2f, 0.4f), p(MathF.Cos(a) * 0.13f, 1.08f, 0.38f + MathF.Sin(a) * 0.13f), 0.026f, Dark, p(MathF.Cos(a) * 0.06f, 0.05f, MathF.Sin(a) * 0.06f));
        }

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.17f, z = front ? -0.17f : 0.19f;
            b.Leg(limb, Beast.Plain(front ? Fur : Dark), Hand, Face, 0.03f, new(side * 0.11f, 0.5f, z, 0.065f), new(x * 1.2f, 0.3f, z + (front ? 0.06f : -0.06f), 0.038f),
                new(x * 1.15f, 0.06f, z, 0.032f));
        }
        return b.Model(Species.Balancin, "Balancin", "Acrobate de la jungle. Offre-lui une baie : il te rapporte du nectar.", 1.2f, 5f);
    }

    private static CreatureModel Digger()
    {
        const int Shell = 0x9C4F4A, Plate = 0x6E3A40, Rim = 0xC87860, Skin = 0xE0A878, Deep = 0xB87E58, Claw = 0xF2E4BC, Eye = 0x20243F,
            Ember = 0xFF8A4A, Nose = 0x7A3A3A;
        var b = new Beast();
        var p = Beast.P;
        Skin hide = (_, h, ring, side) => h > 0.2f ? Plate : Noise.Hash(92, ring, side, 0) % 3 == 0 ? Deep : Skin;

        b.Pivot(Limb.Body, 0, 0.38f, 0);
        b.Tube(Limb.Body, hide, 14, new(0, 0.38f, -0.36f, 0.17f, 0.15f), new(0, 0.38f, -0.12f, 0.29f, 0.2f), new(0, 0.38f, 0.16f, 0.29f, 0.2f),
            new(0, 0.36f, 0.4f, 0.13f, 0.12f));
        // La carapace : des arceaux qui se chevauchent, chacun avec son liseré et ses pointes.
        for (var i = 0; i < 5; i++)
        {
            var z = -0.3f + i * 0.15f;
            var w = 0.33f - Math.Abs(i - 2) * 0.028f;
            var top = 0.56f - Math.Abs(i - 2) * 0.03f;
            Skin ring = (along, h, _, _) => along > 0.72f ? Rim : h > 0.6f ? Plate : Shell;
            b.Tube(Limb.Body, ring, 14, new(0, 0.41f, z - 0.09f, w * 0.82f, (top - 0.3f) * 0.8f), new(0, 0.43f, z + 0.02f, w, top - 0.3f),
                new(0, 0.43f, z + 0.1f, w * 1.02f, top - 0.29f));
            for (var k = -2; k <= 2; k++)
            {
                var a = k * 0.55f;
                var at = p(MathF.Sin(a) * w, 0.43f + MathF.Cos(a) * (top - 0.3f), z + 0.04f);
                b.Spike(Limb.Body, at, at + p(MathF.Sin(a) * 0.09f, MathF.Cos(a) * 0.09f, 0.08f), 0.028f, Claw);
            }
            if (i is 1 or 2 or 3) b.Blob(Limb.Body, p(0, 0.43f + top - 0.29f, z - 0.02f), p(0.07f, 0.05f, 0.09f), Ember, true);
        }

        b.Pivot(Limb.Head, 0, 0.36f, -0.36f);
        b.Tube(Limb.Head, hide, 12, new(0, 0.37f, -0.34f, 0.15f, 0.13f), new(0, 0.37f, -0.5f, 0.155f, 0.125f), new(0, 0.32f, -0.65f, 0.08f, 0.065f),
            new(0, 0.31f, -0.74f, 0.05f, 0.045f));
        b.Blob(Limb.Head, p(0, 0.32f, -0.755f), p(0.11f, 0.085f, 0.055f), Nose);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.13f, 0.42f, -0.55f), side, 0.055f, Eye);
            b.Ear(p(side * 0.1f, 0.46f, -0.42f), p(side * 0.19f, 0.7f, -0.34f), 0.05f, Skin, Nose);
            for (var i = 0; i < 3; i++)
                b.Spike(Limb.Head, p(side * 0.05f, 0.32f, -0.68f + i * 0.03f), p(side * (0.24f - i * 0.02f), 0.3f + i * 0.04f, -0.62f + i * 0.05f), 0.006f, Claw);
        }

        b.Pivot(Limb.Tail, 0, 0.34f, 0.36f);
        Ring[] tail = [new(0, 0.34f, 0.36f, 0.1f), new(0, 0.3f, 0.56f, 0.065f), new(0, 0.32f, 0.74f, 0.04f)];
        b.Tube(Limb.Tail, (_, _, ring, _) => ring % 2 == 0 ? Plate : Shell, 9, tail);
        b.Blob(Limb.Tail, p(0, 0.33f, 0.78f), p(0.13f, 0.13f, 0.14f), Ember, true);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.27f, z = front ? -0.22f : 0.22f;
            b.Leg(limb, Beast.Plain(Skin), Deep, Claw, front ? 0.056f : 0.045f, new(side * 0.2f, 0.34f, z, 0.11f), new(x, 0.19f, z + 0.03f, 0.075f), new(x, 0.07f, z, 0.07f));
        }
        return b.Model(Species.Fouisseur, "Fouisseur d'ambre",
            "Creuseur des canyons. Offre-lui des graines : il déterre de l'ambre de braise.", 0.7f, 4f);
    }

    private static CreatureModel Goat()
    {
        const int Coat = 0xDDE8F4, Shade = 0xA9BCD6, Light = 0xF6FAFF, Horn = 0x8FFFF0, Hoof = 0x3A4466, Eye = 0x20243F, Nose = 0x5A6488,
            Rose = 0xE8B8C8;
        var b = new Beast();
        var p = Beast.P;
        Skin fur = (_, h, ring, side) => h < -0.6f ? Light : Noise.Hash(93, ring, side, 0) % 4 == 0 ? Light : h > 0.75f ? Shade : Coat;

        b.Pivot(Limb.Body, 0, 0.76f, 0);
        b.Tube(Limb.Body, fur, 14, new(0, 0.8f, -0.42f, 0.14f, 0.17f), new(0, 0.79f, -0.24f, 0.24f, 0.27f), new(0, 0.74f, 0.04f, 0.21f, 0.22f),
            new(0, 0.77f, 0.28f, 0.22f, 0.23f), new(0, 0.79f, 0.45f, 0.1f, 0.11f));
        b.Tufts(Limb.Body, p(0, 0.78f, -0.2f), p(0.23f, 0.26f, 0.24f), 80, 0.09f, Coat, Light, 8);
        b.Tufts(Limb.Body, p(0, 0.77f, 0.24f), p(0.2f, 0.21f, 0.2f), 40, 0.07f, Coat, Shade, 9);

        b.Pivot(Limb.Head, 0, 0.98f, -0.38f);
        b.Tube(Limb.Head, fur, 11, new(0, 0.9f, -0.34f, 0.12f, 0.15f), new(0, 1.04f, -0.46f, 0.1f, 0.11f), new(0, 1.13f, -0.52f, 0.09f, 0.1f));
        b.Tube(Limb.Head, fur, 12, new(0, 1.18f, -0.46f, 0.09f, 0.09f), new(0, 1.2f, -0.58f, 0.155f, 0.14f), new(0, 1.13f, -0.72f, 0.1f, 0.095f),
            new(0, 1.09f, -0.82f, 0.07f, 0.062f), new(0, 1.085f, -0.86f, 0.03f, 0.028f));
        b.Blob(Limb.Head, p(0, 1.12f, -0.845f), p(0.09f, 0.045f, 0.05f), Nose);
        b.Tufts(Limb.Head, p(0, 0.98f, -0.66f), p(0.04f, 0.08f, 0.04f), 16, 0.09f, Light, Shade, 10);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.135f, 1.23f, -0.64f), side, 0.072f, Eye);
            b.Ear(p(side * 0.12f, 1.24f, -0.53f), p(side * 0.36f, 1.22f, -0.46f), 0.055f, Coat, Rose);
            // Les cornes annelées s'enroulent vers l'arrière.
            Ring[] horn =
            [
                new(side * 0.07f, 1.3f, -0.6f, 0.05f), new(side * 0.11f, 1.53f, -0.54f, 0.042f), new(side * 0.17f, 1.62f, -0.36f, 0.033f),
                new(side * 0.25f, 1.54f, -0.2f, 0.022f), new(side * 0.32f, 1.4f, -0.22f, 0.006f),
            ];
            Shapes.Tube(b.Tris, Limb.Head, horn, (_, _, ring, _) => ring % 2 == 0 ? Horn : 0x4FC8C0, 8, 5, true);
        }

        b.Pivot(Limb.Tail, 0, 0.88f, 0.42f);
        b.Tube(Limb.Tail, fur, 8, new(0, 0.86f, 0.42f, 0.055f), new(0, 0.98f, 0.52f, 0.055f), new(0, 1.04f, 0.56f, 0.015f));
        b.Tufts(Limb.Tail, p(0, 0.96f, 0.51f), p(0.05f, 0.07f, 0.06f), 20, 0.07f, Light, Shade, 11);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var x = side * 0.16f;
            Ring[] leg = front
                ? [new(x, 0.66f, -0.27f, 0.095f), new(x, 0.4f, -0.25f, 0.052f), new(x, 0.23f, -0.3f, 0.043f), new(x, 0.09f, -0.29f, 0.04f)]
                : [new(x, 0.68f, 0.27f, 0.11f), new(x, 0.45f, 0.2f, 0.065f), new(x, 0.25f, 0.36f, 0.045f), new(x, 0.09f, 0.3f, 0.04f)];
            b.HoofLeg(limb, (a, _, _, _) => a < 0.4f ? Coat : Shade, Hoof, 0.062f, leg);
            b.Tufts(limb, leg[^1].At + p(0, 0.09f, 0), p(0.04f, 0.05f, 0.045f), 14, 0.055f, Light, Coat, 12);
        }
        return b.Model(Species.Cabri, "Cabri de brume",
            "Bouquetin des pics. Offre-lui une baie : il gratte la roche et trouve du lunargent.", 0.9f, 5.5f);
    }

    private static CreatureModel Koi()
    {
        const int Scale = 0x9FD0F0, Pale = 0xD8EEFA, Back = 0x3A4A9C, Fin = 0xC89BFF, Deep = 0x8A5CE0, Spot = 0xFFB070, Eye = 0x141830;
        var b = new Beast();
        var p = Beast.P;
        Skin skin = (_, h, ring, side) =>
        {
            if (h > 0.65f) return Back;
            if (h < -0.6f) return Pale;
            var v = Noise.Hash(94, ring / 2, side / 2, 0) % 6;
            return v == 0 ? Spot : (ring + side) % 2 == 0 ? Scale : Shapes.Mix(Scale, Pale, 0.45f);
        };
        int Veil(float t, float u) => t > 0.8f ? Fin : (int)(u * 7) % 2 == 0 ? Deep : Shapes.Mix(Deep, Pale, t);

        b.Pivot(Limb.Body, 0, 0.2f, 0);
        Ring[] body = [new(0, 0.2f, -0.24f, 0.08f, 0.11f), new(0, 0.21f, -0.06f, 0.11f, 0.15f), new(0, 0.2f, 0.12f, 0.08f, 0.11f), new(0, 0.2f, 0.28f, 0.03f, 0.05f)];
        Shapes.Tube(b.Tris, Limb.Body, body, skin, 16, 8);
        // Grande nageoire dorsale et petites nageoires de côté.
        Shapes.Web(b.Tris, Limb.Body, [p(0, 0.31f, -0.12f), p(0, 0.46f, -0.04f), p(0, 0.52f, 0.14f)], [p(0, 0.31f, -0.12f), p(0, 0.32f, 0.08f), p(0, 0.3f, 0.2f)], Veil, 0.1f);
        foreach (var side in (float[])[-1, 1])
        {
            var root = p(side * 0.09f, 0.14f, -0.1f);
            Shapes.Web(b.Tris, Limb.Body, [root, p(side * 0.24f, 0.12f, -0.02f), p(side * 0.3f, 0.04f, 0.1f)],
                [root, p(side * 0.14f, 0.1f, 0.05f), p(side * 0.14f, 0.03f, 0.14f)], Veil, 0.16f, 6, 5);
            for (var i = 0; i < 3; i++) b.Blob(Limb.Body, p(side * 0.1f, 0.22f, -0.03f + i * 0.08f), p(0.015f, 0.03f, 0.03f), Spot, true);
        }

        b.Pivot(Limb.Head, 0, 0.2f, -0.22f);
        Shapes.Tube(b.Tris, Limb.Head, [new(0, 0.2f, -0.22f, 0.085f, 0.115f), new(0, 0.2f, -0.34f, 0.07f, 0.085f), new(0, 0.19f, -0.43f, 0.025f, 0.03f)], skin, 14, 5);
        b.Blob(Limb.Head, p(0, 0.19f, -0.435f), p(0.05f, 0.04f, 0.025f), Back);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.07f, 0.235f, -0.34f), side, 0.05f, Eye);
            b.Tube(Limb.Head, Beast.Plain(Fin), 5, new(side * 0.025f, 0.17f, -0.42f, 0.008f), new(side * 0.1f, 0.13f, -0.45f, 0.006f), new(side * 0.13f, 0.07f, -0.38f, 0.002f));
        }

        b.Pivot(Limb.Tail, 0, 0.2f, 0.26f);
        var stem = p(0, 0.2f, 0.25f);
        foreach (var up in (float[])[-1, 1])
            Shapes.Web(b.Tris, Limb.Tail, [stem, p(0, 0.2f + up * 0.17f, 0.42f), p(0, 0.2f + up * 0.26f, 0.68f)],
                [stem, p(0, 0.2f + up * 0.02f, 0.44f), p(0, 0.2f, 0.56f)], Veil, 0.2f);
        return b.Model(Species.Carpe, "Carpe-lune", "Poisson des Lacs Miroirs. S'attrape avec un filet de roseaux.", 0.8f, 3f);
    }

    private static CreatureModel Prowler()
    {
        const int Shade = 0x14101F, Smoke = 0x241C34, Edge = 0x3A2A58, Eye = 0xF2F0FF, Core = 0x7A4CC8, Claw = 0x55446E;
        var b = new Beast();
        var p = Beast.P;
        Skin dark = (_, h, ring, side) => Noise.Hash(95, ring, side, 0) % 5 == 0 ? Smoke : Shade;

        b.Pivot(Limb.Body, 0, 0.72f, 0);
        Ring[] body = [new(0, 0.8f, -0.44f, 0.13f, 0.17f), new(0, 0.78f, -0.24f, 0.24f, 0.26f), new(0, 0.68f, 0.06f, 0.14f, 0.15f), new(0, 0.74f, 0.32f, 0.18f, 0.19f), new(0, 0.74f, 0.5f, 0.07f, 0.08f)];
        b.Tube(Limb.Body, dark, 12, body);
        // Des lambeaux de fumée dressés sur l'échine.
        b.Crest(Limb.Body, body, 14, 0.3f, 0.035f, Smoke, 1.3f);
        b.Crest(Limb.Body, body, 9, 0.2f, 0.025f, Edge, 1.6f, 0.7f);
        b.Crest(Limb.Body, body, 9, 0.2f, 0.025f, Edge, 1.6f, -0.7f);
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 3; i++)
                b.Blob(Limb.Body, p(side * (0.215f - i * 0.02f), 0.75f - i * 0.03f, -0.26f + i * 0.11f), p(0.03f, 0.13f - i * 0.025f, 0.035f), Core, true);

        b.Pivot(Limb.Head, 0, 0.82f, -0.38f);
        b.Tube(Limb.Head, dark, 12, new(0, 0.84f, -0.36f, 0.13f, 0.15f), new(0, 0.9f, -0.5f, 0.19f, 0.14f), new(0, 0.86f, -0.66f, 0.12f, 0.085f),
            new(0, 0.84f, -0.82f, 0.06f, 0.045f), new(0, 0.84f, -0.86f, 0.02f, 0.015f));
        b.Tube(Limb.Head, dark, 8, new(0, 0.76f, -0.5f, 0.11f, 0.045f), new(0, 0.71f, -0.68f, 0.065f, 0.028f), new(0, 0.715f, -0.79f, 0.025f, 0.015f));
        foreach (var side in (float[])[-1, 1])
        {
            b.Spike(Limb.Head, p(side * 0.07f, 0.91f, -0.72f), p(side * 0.17f, 0.95f, -0.55f), 0.028f, Eye, p(0, 0.015f, -0.01f), true);
            b.Spike(Limb.Head, p(side * 0.12f, 0.98f, -0.46f), p(side * 0.26f, 1.3f, -0.26f), 0.055f, Smoke, p(0, 0.05f, 0));
            b.Spike(Limb.Head, p(side * 0.16f, 0.9f, -0.44f), p(side * 0.38f, 1.02f, -0.2f), 0.035f, Edge);
            for (var i = 0; i < 4; i++)
                b.Spike(Limb.Head, p(side * (0.07f - i * 0.01f), 0.82f, -0.62f - i * 0.055f), p(side * (0.075f - i * 0.01f), 0.74f, -0.62f - i * 0.055f), 0.012f, Eye, default, true);
        }

        b.Pivot(Limb.Tail, 0, 0.74f, 0.42f);
        Ring[] tail = [new(0, 0.74f, 0.44f, 0.09f), new(0, 0.66f, 0.74f, 0.065f), new(0, 0.74f, 1.02f, 0.042f), new(0, 0.92f, 1.2f, 0.018f)];
        b.Tube(Limb.Tail, dark, 9, tail);
        b.Crest(Limb.Tail, tail, 10, 0.19f, 0.022f, Edge, 1.4f);
        b.Blob(Limb.Tail, p(0, 0.95f, 1.23f), p(0.07f, 0.09f, 0.07f), Core, true);

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var x = side * 0.25f;
            Ring[] leg = front
                ? [new(side * 0.18f, 0.74f, -0.26f, 0.085f), new(x, 0.42f, -0.2f, 0.038f), new(x, 0.2f, -0.34f, 0.026f), new(x, 0.07f, -0.34f, 0.03f)]
                : [new(side * 0.15f, 0.74f, 0.3f, 0.1f), new(x, 0.48f, 0.16f, 0.05f), new(x, 0.24f, 0.44f, 0.028f), new(x, 0.07f, 0.32f, 0.03f)];
            b.Leg(limb, dark, Smoke, Claw, 0.045f, leg);
        }
        return b.Model(Species.Rodeur, "Rôdeur d'ombre", "Hante les profondeurs. Craint la lumière ; frappe-le pour le disperser.", 1.2f, 3.6f);
    }
}
