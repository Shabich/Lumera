namespace Lumera.Core;

/// <summary>Le drake, le basilic, le monstre des mers et le grand dragon.</summary>
public static partial class Creatures
{
    private static CreatureModel Drake()
    {
        const int Back = 0x4F4A26, Hide = 0x80723F, Shade = 0x93854C, Belly = 0xD8C089, Seam = 0xB09A66, Spine = 0x33290F,
            Claw = 0xEFE4C6, Amber = 0xFFB238, Horn = 0xD9C9A0, Mouth = 0x6E2A22;
        var b = new Beast();
        var skin = Beast.Scales(Back, Hide, Shade, Belly, Seam, 1);
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 0.86f, 0);
        Ring[] body =
        [
            new(0, 0.96f, -0.66f, 0.21f, 0.25f), new(0, 0.95f, -0.42f, 0.37f, 0.36f), new(0, 0.86f, -0.1f, 0.3f, 0.28f),
            new(0, 0.84f, 0.22f, 0.27f, 0.26f), new(0, 0.88f, 0.48f, 0.31f, 0.29f), new(0, 0.86f, 0.72f, 0.19f, 0.2f),
        ];
        b.Tube(Limb.Body, skin, 14, body);
        b.Crest(Limb.Body, body, 10, 0.24f, 0.045f, Spine);
        b.Crest(Limb.Body, body, 7, 0.11f, 0.032f, Back, out_: 0.6f);
        b.Crest(Limb.Body, body, 7, 0.11f, 0.032f, Back, out_: -0.6f);

        b.Pivot(Limb.Head, 0, 0.98f, -0.58f);
        Ring[] neck =
            [new(0, 0.98f, -0.56f, 0.22f, 0.25f), new(0, 1.04f, -0.82f, 0.17f, 0.19f), new(0, 1.17f, -1.02f, 0.14f, 0.15f), new(0, 1.24f, -1.2f, 0.15f, 0.15f)];
        b.Tube(Limb.Head, skin, 12, neck);
        b.Crest(Limb.Head, neck, 5, 0.15f, 0.03f, Spine);
        b.Tube(Limb.Head, skin, 12, new(0, 1.25f, -1.14f, 0.13f, 0.13f), new(0, 1.28f, -1.3f, 0.23f, 0.17f), new(0, 1.23f, -1.48f, 0.15f, 0.12f),
            new(0, 1.21f, -1.66f, 0.12f, 0.085f), new(0, 1.215f, -1.74f, 0.05f, 0.04f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.3f ? Mouth : Belly, 10,
            new(0, 1.12f, -1.26f, 0.14f, 0.06f), new(0, 1.04f, -1.48f, 0.1f, 0.045f), new(0, 1.035f, -1.68f, 0.06f, 0.03f));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 5; i++)
            {
                var z = -1.42f - i * 0.065f;
                b.Spike(Limb.Head, p(side * (0.11f - i * 0.011f), 1.16f, z), p(side * (0.115f - i * 0.012f), 1.085f - (i == 3 ? 0.04f : 0), z), 0.017f, Claw);
                b.Spike(Limb.Head, p(side * (0.095f - i * 0.01f), 1.07f, z - 0.03f), p(side * (0.1f - i * 0.01f), 1.125f, z - 0.03f), 0.012f, Claw);
            }
            b.Blob(Limb.Head, p(side * 0.07f, 1.285f, -1.7f), p(0.03f, 0.035f, 0.05f), Spine);
            b.Spike(Limb.Head, p(side * 0.13f, 1.39f, -1.24f), p(side * 0.26f, 1.56f, -0.76f), 0.065f, Horn, p(0, 0.09f, 0));
            b.Spike(Limb.Head, p(side * 0.18f, 1.3f, -1.2f), p(side * 0.36f, 1.34f, -0.94f), 0.038f, Horn, p(0.03f * side, 0, 0));
            b.Spike(Limb.Head, p(side * 0.16f, 1.18f, -1.24f), p(side * 0.33f, 1.1f, -1.06f), 0.03f, Spine);
            b.Spike(Limb.Head, p(side * 0.1f, 1.08f, -1.28f), p(side * 0.17f, 0.95f, -1.12f), 0.024f, Spine);
        }
        b.Spike(Limb.Head, p(0, 1.29f, -1.64f), p(0, 1.42f, -1.6f), 0.035f, Horn);
        b.Eyes(0.175f, 1.33f, -1.37f, 0.085f, Amber, Back);

        b.Pivot(Limb.Tail, 0, 0.86f, 0.66f);
        Ring[] tail =
        [
            new(0, 0.88f, 0.62f, 0.23f, 0.23f), new(0, 0.78f, 1.0f, 0.165f, 0.16f), new(0, 0.66f, 1.42f, 0.115f, 0.11f),
            new(0, 0.62f, 1.84f, 0.08f, 0.075f), new(0, 0.7f, 2.22f, 0.05f, 0.048f), new(0, 0.84f, 2.48f, 0.025f, 0.025f),
        ];
        b.Tube(Limb.Tail, skin, 12, tail);
        b.Crest(Limb.Tail, tail, 11, 0.17f, 0.032f, Spine);
        foreach (var side in (float[])[-1, 1])
            b.Spike(Limb.Tail, p(0, 0.8f, 2.42f), p(side * 0.17f, 0.94f, 2.68f), 0.04f, Horn);
        b.Spike(Limb.Tail, p(0, 0.82f, 2.45f), p(0, 1.04f, 2.72f), 0.045f, Amber, glow: true);

        var limbSkin = Beast.Scales(Back, Hide, Shade, Hide, Seam, 2);
        foreach (var (front, hind, side) in ((Limb, Limb, float)[])[(Limb.LegFL, Limb.LegBL, -1), (Limb.LegFR, Limb.LegBR, 1)])
        {
            b.Leg(front, limbSkin, Back, Claw, 0.075f, new(side * 0.29f, 0.9f, -0.42f, 0.17f), new(side * 0.47f, 0.6f, -0.34f, 0.11f),
                new(side * 0.5f, 0.27f, -0.46f, 0.07f), new(side * 0.51f, 0.1f, -0.5f, 0.085f));
            b.Leg(hind, limbSkin, Back, Claw, 0.075f, new(side * 0.25f, 0.9f, 0.46f, 0.2f), new(side * 0.47f, 0.6f, 0.3f, 0.12f),
                new(side * 0.48f, 0.3f, 0.6f, 0.07f), new(side * 0.5f, 0.1f, 0.47f, 0.085f));
        }
        return b.Model(Species.Drake, "Drake des parois",
            "Compagnon sans ailes : grimpe les falaises et plane des hauteurs. Aime la galette de lune.", 1.3f, 10f);
    }

    private static CreatureModel Basilisk()
    {
        const int Back = 0x44566C, Hide = 0x6F8598, Shade = 0x8598AA, Belly = 0xC3CCD2, Seam = 0x99A6B0, Spine = 0x26344A,
            Tip = 0x9FD8FF, Claw = 0xEDE8D6, Tooth = 0xF8F4E8, Eye = 0x5FD6FF, Mouth = 0x5A2436;
        var b = new Beast();
        var skin = Beast.Scales(Back, Hide, Shade, Belly, Seam, 3);
        var p = Beast.P;

        b.Pivot(Limb.Body, 0, 0.9f, 0);
        Ring[] body =
        [
            new(0, 1.02f, -0.78f, 0.34f, 0.32f), new(0, 1.12f, -0.46f, 0.64f, 0.54f), new(0, 0.98f, -0.02f, 0.53f, 0.43f),
            new(0, 0.86f, 0.42f, 0.44f, 0.36f), new(0, 0.84f, 0.76f, 0.32f, 0.27f),
        ];
        b.Tube(Limb.Body, skin, 16, body);
        b.Crest(Limb.Body, body, 9, 0.46f, 0.07f, Spine, 0.6f);
        foreach (var side in (float[])[-1, 1])
        {
            b.Crest(Limb.Body, body, 8, 0.32f, 0.055f, Spine, 0.8f, side * 0.45f);
            b.Crest(Limb.Body, body, 6, 0.2f, 0.045f, Back, 1f, side * 0.85f);
        }

        b.Pivot(Limb.Head, 0, 0.98f, -0.72f);
        b.Tube(Limb.Head, skin, 14, new(0, 1.04f, -0.66f, 0.34f, 0.32f), new(0, 1.02f, -0.92f, 0.3f, 0.26f), new(0, 1.04f, -1.16f, 0.39f, 0.27f),
            new(0, 0.98f, -1.42f, 0.29f, 0.19f), new(0, 0.95f, -1.62f, 0.24f, 0.15f), new(0, 0.95f, -1.7f, 0.12f, 0.08f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.3f ? Mouth : h < -0.4f ? Belly : Back, 12,
            new(0, 0.74f, -0.96f, 0.29f, 0.11f), new(0, 0.66f, -1.3f, 0.3f, 0.085f), new(0, 0.68f, -1.6f, 0.2f, 0.06f));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 6; i++)
            {
                var z = -1.14f - i * 0.085f;
                var x = 0.27f - i * 0.018f;
                b.Spike(Limb.Head, p(side * x, 0.87f, z), p(side * x, 0.75f - (i == 4 ? 0.05f : 0), z), 0.028f, Tooth);
                b.Spike(Limb.Head, p(side * (x - 0.02f), 0.71f, z - 0.04f), p(side * (x - 0.02f), 0.81f, z - 0.04f), 0.022f, Tooth);
            }
            b.Blob(Limb.Head, p(side * 0.13f, 1.08f, -1.64f), p(0.06f, 0.06f, 0.08f), Spine);
            b.Spike(Limb.Head, p(side * 0.3f, 1.22f, -1.06f), p(side * 0.66f, 1.54f, -0.66f), 0.1f, Claw, p(0.06f * side, 0.1f, 0));
            b.Spike(Limb.Head, p(side * 0.36f, 1.02f, -1.0f), p(side * 0.68f, 0.98f, -0.74f), 0.07f, Spine);
            b.Spike(Limb.Head, p(side * 0.34f, 0.84f, -1.02f), p(side * 0.58f, 0.66f, -0.84f), 0.055f, Spine);
            b.Spike(Limb.Head, p(side * 0.24f, 0.62f, -1.2f), p(side * 0.34f, 0.46f, -1.08f), 0.045f, Spine);
        }
        b.Spike(Limb.Head, p(0, 1.07f, -1.58f), p(0, 1.32f, -1.56f), 0.065f, Claw, p(0, 0, 0.05f));
        for (var i = 0; i < 4; i++)
            b.Spike(Limb.Head, p(0, 1.18f + i * 0.04f, -1.36f + i * 0.17f), p(0, 1.42f + i * 0.08f, -1.22f + i * 0.2f), 0.05f, Spine);
        b.Eyes(0.34f, 1.14f, -1.3f, 0.12f, Eye, Back);

        b.Pivot(Limb.Tail, 0, 0.84f, 0.7f);
        Ring[] tail =
        [
            new(0, 0.86f, 0.66f, 0.34f, 0.29f), new(0, 0.74f, 1.12f, 0.25f, 0.21f), new(0, 0.6f, 1.58f, 0.17f, 0.15f),
            new(0, 0.52f, 2.0f, 0.12f, 0.11f), new(0, 0.54f, 2.3f, 0.09f, 0.085f),
        ];
        b.Tube(Limb.Tail, skin, 14, tail);
        b.Crest(Limb.Tail, tail, 9, 0.28f, 0.05f, Spine);
        b.Crest(Limb.Tail, tail, 6, 0.17f, 0.035f, Back, 1f, 0.7f);
        b.Crest(Limb.Tail, tail, 6, 0.17f, 0.035f, Back, 1f, -0.7f);
        b.Blob(Limb.Tail, p(0, 0.55f, 2.4f), p(0.34f, 0.28f, 0.32f), Back);
        foreach (var (x, y, z) in ((float, float, float)[])[(0.34f, 0.58f, 2.46f), (-0.34f, 0.58f, 2.46f), (0, 0.94f, 2.56f), (0.2f, 0.82f, 2.62f), (-0.2f, 0.82f, 2.62f), (0, 0.6f, 2.82f)])
            b.Spike(Limb.Tail, p(0, 0.55f, 2.4f), p(x, y, z), 0.06f, Claw);
        // Les pointes de l'échine luisent comme la pierre qu'il fige.
        for (var i = 0; i < 4; i++) b.Blob(Limb.Body, p(0, 1.66f - i * 0.11f, -0.42f + i * 0.27f), p(0.06f, 0.09f, 0.1f), Tip, true);

        var limbSkin = Beast.Scales(Back, Hide, Shade, Hide, Seam, 4);
        foreach (var (front, hind, side) in ((Limb, Limb, float)[])[(Limb.LegFL, Limb.LegBL, -1), (Limb.LegFR, Limb.LegBR, 1)])
        {
            b.Leg(front, limbSkin, Back, Claw, 0.11f, new(side * 0.48f, 1.02f, -0.48f, 0.27f), new(side * 0.72f, 0.62f, -0.38f, 0.18f),
                new(side * 0.72f, 0.3f, -0.54f, 0.12f), new(side * 0.72f, 0.14f, -0.6f, 0.14f));
            b.Leg(hind, limbSkin, Back, Claw, 0.1f, new(side * 0.36f, 0.86f, 0.48f, 0.24f), new(side * 0.6f, 0.56f, 0.32f, 0.15f),
                new(side * 0.6f, 0.28f, 0.62f, 0.095f), new(side * 0.62f, 0.13f, 0.48f, 0.115f));
        }
        return b.Model(Species.Basilic, "Basilic",
            "Compagnon massif hérissé de piques : pétrifie les rôdeurs. Aime le ragoût des profondeurs.", 1f, 6f);
    }

    private static CreatureModel Orca()
    {
        const int Back = 0x7E5A36, Hide = 0xB98E5C, Shade = 0xCBA26C, Belly = 0xF0E0B8, Seam = 0xD2BC8E, Stripe = 0x54361E,
            Sail = 0xD0702E, Rim = 0x8E3A20, Bone = 0x4A2C18, Tooth = 0xFAF4E2, Eye = 0x40F0D8, Gill = 0x7A2C26;
        var b = new Beast();
        var p = Beast.P;
        var scales = Beast.Scales(Back, Hide, Shade, Belly, Seam, 5);
        Skin striped = (along, h, ring, side) => h > -0.3f && ring % 3 == 0 ? Stripe : scales(along, h, ring, side);
        int Fin(float t, float u) => t > 0.84f ? Rim : Math.Abs(u - 0.5f) < 0.08f ? Shapes.Mix(Sail, Belly, 0.4f) : Shapes.Mix(Sail, Rim, t * 0.6f);

        b.Pivot(Limb.Body, 0, 0.7f, 0);
        b.Tube(Limb.Body, striped, 16, new(0, 0.72f, -0.92f, 0.25f, 0.26f), new(0, 0.73f, -0.6f, 0.33f, 0.35f), new(0, 0.72f, -0.15f, 0.36f, 0.37f),
            new(0, 0.71f, 0.3f, 0.31f, 0.32f), new(0, 0.7f, 0.66f, 0.24f, 0.25f));
        // La voilure : de longues épines et la peau tendue entre elles.
        List<(System.Numerics.Vector3 Foot, System.Numerics.Vector3 Top)> spines = [];
        for (var i = 0; i < 7; i++)
        {
            var z = -0.7f + i * 0.21f;
            var tall = 0.66f - Math.Abs(i - 2) * 0.08f;
            spines.Add((p(0, 1.0f, z), p(0, 1.0f + tall, z + tall * 0.55f)));
        }
        for (var i = 0; i < spines.Count; i++)
        {
            var (foot, top) = spines[i];
            b.Spike(Limb.Body, foot, top, 0.03f, Bone);
            if (i + 1 < spines.Count)
                Shapes.Web(b.Tris, Limb.Body, [foot, System.Numerics.Vector3.Lerp(foot, top, 0.9f)],
                    [spines[i + 1].Foot, System.Numerics.Vector3.Lerp(spines[i + 1].Foot, spines[i + 1].Top, 0.9f)], Fin, 0, 4, 4);
        }

        b.Pivot(Limb.Head, 0, 0.72f, -0.9f);
        b.Tube(Limb.Head, scales, 14, new(0, 0.72f, -0.86f, 0.26f, 0.27f), new(0, 0.76f, -1.12f, 0.29f, 0.25f), new(0, 0.77f, -1.36f, 0.18f, 0.16f),
            new(0, 0.78f, -1.7f, 0.11f, 0.095f), new(0, 0.79f, -2.02f, 0.085f, 0.07f), new(0, 0.795f, -2.12f, 0.04f, 0.035f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.3f ? Gill : Belly, 10,
            new(0, 0.55f, -0.98f, 0.21f, 0.1f), new(0, 0.53f, -1.4f, 0.12f, 0.055f), new(0, 0.55f, -1.98f, 0.055f, 0.03f));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 9; i++)
            {
                var z = -1.34f - i * 0.082f;
                var x = 0.15f - i * 0.011f;
                b.Spike(Limb.Head, p(side * x, 0.72f, z), p(side * (x + 0.012f), 0.6f, z), 0.016f, Tooth);
                b.Spike(Limb.Head, p(side * (x * 0.8f), 0.56f, z - 0.04f), p(side * (x * 0.85f), 0.68f, z - 0.04f), 0.013f, Tooth);
            }
            b.Spike(Limb.Head, p(side * 0.19f, 0.92f, -1.06f), p(side * 0.34f, 1.18f, -0.62f), 0.05f, Bone, p(0, 0.05f, 0));
            b.Spike(Limb.Head, p(side * 0.07f, 0.84f, -2.02f), p(side * 0.3f, 0.6f, -1.66f), 0.014f, Bone, p(side * 0.08f, 0, 0));
            for (var i = 0; i < 3; i++) b.Blob(Limb.Body, p(side * 0.31f, 0.68f, -0.74f + i * 0.085f), p(0.03f, 0.24f - i * 0.03f, 0.03f), Gill);
            System.Numerics.Vector3[] ribs = [p(side * 0.62f, 0.9f, -0.7f), p(side * 0.66f, 0.64f, -0.62f), p(side * 0.5f, 0.42f, -0.68f)];
            var root = p(side * 0.22f, 0.66f, -0.98f);
            foreach (var rib in ribs) b.Spike(Limb.Head, root, rib, 0.022f, Bone);
            for (var i = 0; i < 2; i++) Shapes.Web(b.Tris, Limb.Head, [root, ribs[i]], [root, ribs[i + 1]], Fin, 0.2f, 5, 4);
        }
        b.Eyes(0.245f, 0.87f, -1.18f, 0.09f, Eye, Back);

        b.Pivot(Limb.Tail, 0, 0.7f, 0.6f);
        Ring[] tail =
        [
            new(0, 0.7f, 0.56f, 0.25f, 0.27f), new(0, 0.7f, 1.04f, 0.18f, 0.2f), new(0, 0.7f, 1.52f, 0.12f, 0.14f),
            new(0, 0.7f, 1.98f, 0.075f, 0.09f), new(0, 0.7f, 2.34f, 0.04f, 0.06f),
        ];
        b.Tube(Limb.Tail, striped, 12, tail);
        b.Crest(Limb.Tail, tail, 9, 0.2f, 0.022f, Bone);
        foreach (var up in (float[])[-1, 1])
        {
            var root = p(0, 0.7f, 2.26f);
            System.Numerics.Vector3[] a = [root, p(0, 0.7f + up * 0.34f, 2.48f), p(0, 0.7f + up * 0.62f, 2.82f)];
            System.Numerics.Vector3[] c = [root, p(0, 0.7f + up * 0.04f, 2.5f), p(0, 0.7f + up * 0.02f, 2.74f)];
            Shapes.Web(b.Tris, Limb.Tail, a, c, Fin, 0.22f);
            b.Spike(Limb.Tail, root, a[2], 0.026f, Bone);
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = p(side * 0.28f, 0.54f, -0.54f);
            b.Pivots[limb] = root;
            System.Numerics.Vector3[][] rays =
            [
                [root, p(side * 0.72f, 0.56f, -0.72f), p(side * 1.12f, 0.46f, -0.44f)],
                [root, p(side * 0.68f, 0.52f, -0.46f), p(side * 0.98f, 0.42f, -0.1f)],
                [root, p(side * 0.52f, 0.5f, -0.28f), p(side * 0.62f, 0.42f, 0.08f)],
            ];
            foreach (var ray in rays) Shapes.Tube(b.Tris, limb, [new(ray[0], 0.04f, 0.04f), new(ray[1], 0.026f, 0.026f), new(ray[2], 0.006f, 0.006f)], Beast.Plain(Bone), 6);
            Shapes.Web(b.Tris, limb, rays[0], rays[1], Fin, 0.18f);
            Shapes.Web(b.Tris, limb, rays[1], rays[2], Fin, 0.18f);
        }
        return b.Model(Species.Orque, "Orque des mers",
            "Monstre marin à voilure, doux avec qui l'apprivoise : nage vite et partage son air. Aime le nectar.", 1.6f, 11f);
    }

    private static CreatureModel GreatDragon()
    {
        const int Back = 0x641019, Red = 0xB4222E, Shade = 0xCC3A36, Belly = 0xE8A05E, Seam = 0xBE6E44, Horn = 0x2A1A20,
            Ivory = 0xEADCC0, Fire = 0xFFB648, Membrane = 0x8E1624, Deep = 0x55101E, Mouth = 0x3C0A10;
        var b = new Beast();
        var p = Beast.P;
        var skin = Beast.Scales(Back, Red, Shade, Belly, Seam, 6);

        b.Pivot(Limb.Body, 0, 1.1f, 0);
        Ring[] body =
        [
            new(0, 1.24f, -0.68f, 0.24f, 0.29f), new(0, 1.2f, -0.42f, 0.42f, 0.44f), new(0, 1.1f, -0.06f, 0.36f, 0.35f),
            new(0, 1.06f, 0.3f, 0.3f, 0.3f), new(0, 1.08f, 0.56f, 0.34f, 0.32f), new(0, 1.06f, 0.8f, 0.2f, 0.21f),
        ];
        b.Tube(Limb.Body, skin, 16, body);
        b.Crest(Limb.Body, body, 11, 0.26f, 0.048f, Horn);
        for (var i = 0; i < 3; i++) b.Blob(Limb.Body, p(0, 0.93f + i * 0.14f, -0.66f + i * -0.02f), p(0.26f - i * 0.05f, 0.1f, 0.12f), Fire, true);

        b.Pivot(Limb.Head, 0, 1.36f, -0.6f);
        Ring[] neck =
        [
            new(0, 1.28f, -0.56f, 0.26f, 0.29f), new(0, 1.62f, -0.82f, 0.18f, 0.19f), new(0, 1.96f, -0.88f, 0.145f, 0.15f),
            new(0, 2.22f, -0.94f, 0.135f, 0.14f), new(0, 2.34f, -1.1f, 0.15f, 0.15f),
        ];
        b.Tube(Limb.Head, skin, 14, neck);
        b.Crest(Limb.Head, neck, 8, 0.17f, 0.032f, Horn, 1.4f);
        b.Tube(Limb.Head, skin, 14, new(0, 2.34f, -1.06f, 0.14f, 0.14f), new(0, 2.37f, -1.22f, 0.24f, 0.19f), new(0, 2.32f, -1.42f, 0.16f, 0.13f),
            new(0, 2.28f, -1.64f, 0.125f, 0.095f), new(0, 2.285f, -1.74f, 0.05f, 0.042f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.3f ? Mouth : h < -0.4f ? Belly : Back, 10,
            new(0, 2.2f, -1.18f, 0.15f, 0.07f), new(0, 2.05f, -1.42f, 0.11f, 0.05f), new(0, 1.99f, -1.64f, 0.065f, 0.03f));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 5; i++)
            {
                var z = -1.38f - i * 0.065f;
                b.Spike(Limb.Head, p(side * (0.11f - i * 0.01f), 2.23f, z), p(side * (0.12f - i * 0.011f), 2.13f - (i == 3 ? 0.05f : 0), z), 0.019f, Ivory);
                b.Spike(Limb.Head, p(side * (0.09f - i * 0.009f), 2.1f - i * 0.022f, z - 0.02f), p(side * (0.095f - i * 0.009f), 2.17f - i * 0.022f, z - 0.02f), 0.014f, Ivory);
            }
            b.Blob(Limb.Head, p(side * 0.07f, 2.355f, -1.7f), p(0.03f, 0.035f, 0.05f), Horn);
            // Une couronne de cornes.
            b.Spike(Limb.Head, p(side * 0.12f, 2.48f, -1.18f), p(side * 0.34f, 2.84f, -0.6f), 0.07f, Horn, p(0, 0.13f, 0));
            b.Spike(Limb.Head, p(side * 0.19f, 2.42f, -1.14f), p(side * 0.48f, 2.56f, -0.74f), 0.045f, Horn, p(0.05f * side, 0.04f, 0));
            b.Spike(Limb.Head, p(side * 0.2f, 2.3f, -1.14f), p(side * 0.42f, 2.28f, -0.88f), 0.035f, Horn);
            b.Spike(Limb.Head, p(side * 0.13f, 2.18f, -1.18f), p(side * 0.27f, 2.04f, -0.98f), 0.028f, Horn);
        }
        b.Eyes(0.185f, 2.43f, -1.31f, 0.09f, Fire, Back);

        b.Pivot(Limb.Tail, 0, 1.08f, 0.74f);
        Ring[] tail =
        [
            new(0, 1.08f, 0.72f, 0.24f, 0.25f), new(0, 0.9f, 1.18f, 0.17f, 0.17f), new(0, 0.68f, 1.64f, 0.12f, 0.12f),
            new(0, 0.56f, 2.1f, 0.085f, 0.082f), new(0, 0.62f, 2.56f, 0.058f, 0.056f), new(0, 0.86f, 2.92f, 0.04f, 0.038f),
            new(0, 1.14f, 3.08f, 0.028f, 0.026f),
        ];
        b.Tube(Limb.Tail, skin, 12, tail);
        b.Crest(Limb.Tail, tail, 13, 0.17f, 0.028f, Horn);
        // La pointe en fer de lance.
        var end = p(0, 1.1f, 3.06f);
        foreach (var side in (float[])[-1, 1])
            Shapes.Web(b.Tris, Limb.Tail, [end, p(side * 0.22f, 1.24f, 3.12f), p(0, 1.56f, 3.34f)], [end, p(0, 1.34f, 3.2f), p(0, 1.56f, 3.34f)],
                (_, _) => Deep, 0, 5, 3);
        b.Spike(Limb.Tail, end, p(0, 1.56f, 3.34f), 0.03f, Horn);

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            System.Numerics.Vector3 W(float x, float y, float z) => p(x * side, y, z);
            var wrist = W(1.45f, 1.62f, -0.75f);
            b.Wing(limb, W(0.3f, 1.46f, -0.3f), W(0.82f, 1.62f, -0.06f), wrist,
            [
                [wrist, W(2.45f, 1.66f, -1.0f), W(3.45f, 1.58f, -0.86f)],
                [wrist, W(2.35f, 1.64f, -0.42f), W(3.3f, 1.52f, 0.06f)],
                [wrist, W(2.05f, 1.6f, 0.08f), W(2.7f, 1.48f, 0.9f)],
                [wrist, W(1.45f, 1.56f, 0.22f), W(1.65f, 1.44f, 1.3f)],
            ], W(0.28f, 1.26f, 0.6f), 0.12f, Red, Back, Ivory,
            (t, u) => t > 0.9f ? Deep : t < 0.12f ? Red : Math.Abs(u - 0.5f) < 0.07f ? Shapes.Mix(Membrane, Shade, 0.6f) : Shapes.Mix(Membrane, Deep, t * 0.7f));
        }

        var limbSkin = Beast.Scales(Back, Red, Shade, Red, Back, 7);
        foreach (var (front, hind, side) in ((Limb, Limb, float)[])[(Limb.LegFL, Limb.LegBL, -1), (Limb.LegFR, Limb.LegBR, 1)])
        {
            b.Leg(front, limbSkin, Back, Ivory, 0.085f, new(side * 0.31f, 1.1f, -0.42f, 0.18f), new(side * 0.47f, 0.7f, -0.28f, 0.11f),
                new(side * 0.47f, 0.3f, -0.5f, 0.072f), new(side * 0.47f, 0.11f, -0.54f, 0.09f));
            b.Leg(hind, limbSkin, Back, Ivory, 0.09f, new(side * 0.27f, 1.1f, 0.54f, 0.22f), new(side * 0.49f, 0.74f, 0.34f, 0.13f),
                new(side * 0.49f, 0.36f, 0.7f, 0.075f), new(side * 0.49f, 0.12f, 0.54f, 0.095f));
        }
        b.Scale(2.2f);
        return b.Model(Species.Dragon, "Dragon carmin",
            "Créature légendaire des Pics de Brume. Posé, il accepte un ragoût et laisse une écaille.", 3f, 12f);
    }
}
