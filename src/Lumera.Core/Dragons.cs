namespace Lumera.Core;

/// <summary>Le drake, le basilic, le monstre des mers et le grand dragon.</summary>
public static partial class Creatures
{
    private static CreatureModel Drake()
    {
        const int Deep = 0x145A46, Jade = 0x2C9A62, Leaf = 0x6CC55A, Belly = 0xF2EBB0, Seam = 0xC9C478, Dark = 0x0E3A34,
            Gold = 0xFFD24A, Amber = 0xF5922E, Rust = 0xC4562E, Horn = 0x8A5A3A, HornTip = 0xF2DCA8, Claw = 0xF6E8C4,
            Iris = 0xFFC42E, Glow = 0xC8FF7A, Mouth = 0x8A2E3A;
        var b = new Beast();
        var p = Beast.P;
        var skin = Beast.Scales(Deep, Jade, Leaf, Belly, Seam, 1);
        int Sails(float t, float u) => t > 0.86f ? Rust : Math.Abs(u - 0.5f) < 0.13f && t < 0.66f ? Leaf : Shapes.Mix(Gold, Amber, t * 1.5f);

        b.Pivot(Limb.Body, 0, 0.86f, 0);
        Ring[] body =
        [
            new(0, 0.98f, -0.6f, 0.16f, 0.21f), new(0, 0.95f, -0.4f, 0.27f, 0.3f), new(0, 0.88f, -0.1f, 0.22f, 0.23f),
            new(0, 0.86f, 0.22f, 0.19f, 0.2f), new(0, 0.89f, 0.48f, 0.23f, 0.23f), new(0, 0.87f, 0.68f, 0.14f, 0.15f),
        ];
        b.Tube(Limb.Body, skin, 16, body);
        b.Dots(Limb.Body, body, 8, 0.05f, Glow);
        // La crête en feuilles : une voile dorée court sur le dos.
        var spines = new List<(System.Numerics.Vector3, System.Numerics.Vector3)>();
        for (var i = 0; i < 8; i++)
        {
            var z = -0.42f + i * 0.14f;
            var tall = 0.4f - Math.Abs(i - 2) * 0.045f;
            spines.Add((p(0, 1.14f - i * 0.008f, z), p(0, 1.14f + tall, z + tall * 0.75f)));
        }
        b.Sail(Limb.Body, spines, 0.022f, Deep, Sails);
        // Les voiles de plané, tendues sur les flancs entre les pattes.
        foreach (var side in (float[])[-1, 1])
        {
            var root = p(side * 0.24f, 0.98f, -0.34f);
            b.Fan(Limb.Body, root,
                [p(side * 0.74f, 0.98f, -0.34f), p(side * 0.8f, 0.86f, -0.04f), p(side * 0.66f, 0.76f, 0.24f), p(side * 0.3f, 0.74f, 0.44f)],
                0.02f, Deep, Sails, Glow, 0.16f);
        }

        b.Pivot(Limb.Head, 0, 1.0f, -0.54f);
        Ring[] neck =
        [
            new(0, 0.98f, -0.52f, 0.17f, 0.2f), new(0, 1.14f, -0.72f, 0.12f, 0.135f), new(0, 1.36f, -0.78f, 0.1f, 0.105f),
            new(0, 1.55f, -0.82f, 0.095f, 0.1f), new(0, 1.66f, -0.94f, 0.11f, 0.11f),
        ];
        b.Tube(Limb.Head, skin, 13, neck);
        b.Crest(Limb.Head, neck, 7, 0.13f, 0.028f, Amber, 1.3f);
        b.Tube(Limb.Head, skin, 13, new(0, 1.66f, -0.9f, 0.1f, 0.1f), new(0, 1.69f, -1.04f, 0.19f, 0.15f), new(0, 1.66f, -1.19f, 0.135f, 0.11f),
            new(0, 1.63f, -1.34f, 0.085f, 0.07f), new(0, 1.63f, -1.42f, 0.035f, 0.03f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.35f ? Mouth : Belly, 10,
            new(0, 1.58f, -1.01f, 0.1f, 0.045f), new(0, 1.53f, -1.2f, 0.065f, 0.032f), new(0, 1.535f, -1.37f, 0.028f, 0.018f));
        b.Blob(Limb.Head, p(0, 1.81f, -1.07f), p(0.07f, 0.09f, 0.1f), Glow, true);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.163f, 1.73f, -1.09f), side, 0.105f, Iris, true);
            b.Blob(Limb.Head, p(side * 0.194f, 1.73f, -1.1f), p(0.012f, 0.085f, 0.028f), Dark);
            b.Spike(Limb.Head, p(side * 0.11f, 1.8f, -1.16f), p(side * 0.2f, 1.83f, -0.94f), 0.028f, Deep);
            b.Blob(Limb.Head, p(side * 0.045f, 1.665f, -1.41f), p(0.02f, 0.025f, 0.03f), Dark);
            b.Spike(Limb.Head, p(side * 0.055f, 1.6f, -1.31f), p(side * 0.06f, 1.53f, -1.3f), 0.013f, Claw);
            // Des bois recourbés comme des branches.
            b.Spike(Limb.Head, p(side * 0.09f, 1.8f, -1.0f), p(side * 0.3f, 2.14f, -0.62f), 0.048f, Horn, p(0, 0.12f, -0.03f));
            b.Spike(Limb.Head, p(side * 0.17f, 1.98f, -0.88f), p(side * 0.4f, 2.16f, -0.92f), 0.024f, HornTip, p(0, 0.04f, 0));
            b.Spike(Limb.Head, p(side * 0.23f, 2.07f, -0.77f), p(side * 0.3f, 2.32f, -0.66f), 0.018f, HornTip);
            var root = p(side * 0.12f, 1.66f, -0.94f);
            b.Fan(Limb.Head, root, [p(side * 0.45f, 1.9f, -0.76f), p(side * 0.52f, 1.66f, -0.68f), p(side * 0.42f, 1.44f, -0.74f), p(side * 0.2f, 1.34f, -0.82f)],
                0.016f, Rust, Sails, Glow);
            b.Tube(Limb.Head, Beast.Plain(Gold), 5, new(side * 0.07f, 1.62f, -1.34f, 0.012f), new(side * 0.22f, 1.5f, -1.34f, 0.008f), new(side * 0.3f, 1.34f, -1.16f, 0.003f));
        }

        b.Pivot(Limb.Tail, 0, 0.87f, 0.62f);
        Ring[] tail =
        [
            new(0, 0.88f, 0.6f, 0.15f), new(0, 0.74f, 0.94f, 0.105f), new(0, 0.62f, 1.3f, 0.075f), new(0, 0.64f, 1.66f, 0.056f),
            new(0, 0.84f, 1.92f, 0.044f), new(0, 1.12f, 1.92f, 0.035f), new(0, 1.26f, 1.72f, 0.027f), new(0, 1.16f, 1.54f, 0.018f),
        ];
        b.Tube(Limb.Tail, skin, 11, tail);
        b.Dots(Limb.Tail, tail, 9, 0.038f, Glow);
        b.Crest(Limb.Tail, tail, 9, 0.12f, 0.022f, Amber, 1.2f);
        // Au bout, un bouquet de feuilles.
        var end = p(0, 1.16f, 1.54f);
        foreach (var side in (float[])[-1, 1])
            b.Fan(Limb.Tail, end, [p(side * 0.3f, 1.36f, 1.4f), p(side * 0.36f, 1.1f, 1.3f), p(side * 0.2f, 0.92f, 1.34f)], 0.012f, Rust, Sails, Glow);

        var limbs = Beast.Scales(Deep, Jade, Leaf, Jade, Deep, 2);
        foreach (var (front, hind, side) in ((Limb, Limb, float)[])[(Limb.LegFL, Limb.LegBL, -1), (Limb.LegFR, Limb.LegBR, 1)])
        {
            b.Leg(front, limbs, Dark, Claw, 0.055f, new(side * 0.21f, 0.9f, -0.4f, 0.125f), new(side * 0.33f, 0.57f, -0.3f, 0.07f),
                new(side * 0.35f, 0.24f, -0.44f, 0.044f), new(side * 0.35f, 0.08f, -0.47f, 0.056f));
            b.Leg(hind, limbs, Dark, Claw, 0.055f, new(side * 0.18f, 0.9f, 0.46f, 0.145f), new(side * 0.33f, 0.6f, 0.3f, 0.08f),
                new(side * 0.35f, 0.29f, 0.57f, 0.044f), new(side * 0.36f, 0.08f, 0.45f, 0.056f));
        }
        return b.Model(Species.Drake, "Drake des parois",
            "Compagnon à crête de feuilles : grimpe les falaises et plane sur ses voiles. Aime la galette de lune.", 1.3f, 10f);
    }

    private static CreatureModel Basilisk()
    {
        const int Deep = 0x2A2670, Violet = 0x4E46A8, Lilac = 0x7A6AD0, Belly = 0xF0C8E4, Seam = 0xC89CCC, Dark = 0x1C1848,
            Magenta = 0xD8489C, Rose = 0xFF8CB8, Gold = 0xFFD86A, Ice = 0x8AF4FF, Pink = 0xFF9CE8, Claw = 0xF4ECFF,
            Tooth = 0xFFF8F0, Mouth = 0x6A2050;
        var b = new Beast();
        var p = Beast.P;
        var skin = Beast.Scales(Deep, Violet, Lilac, Belly, Seam, 3);
        int Frill(float t, float u) => t > 0.87f ? Magenta : Math.Abs(u - 0.5f) < 0.13f && t < 0.6f ? Gold : Shapes.Mix(Rose, Magenta, (t - 0.2f) * 1.4f);
        // Un cristal : une pointe à facettes qui luit, cernée de deux éclats.
        void Crystal(Limb limb, System.Numerics.Vector3 from, System.Numerics.Vector3 to, float r, int color)
        {
            var mid = System.Numerics.Vector3.Lerp(from, to, 0.55f);
            Shapes.Tube(b.Tris, limb, [new(from, r * 0.6f, r * 0.6f), new(mid, r, r), new(to, 0.003f, 0.003f)], Beast.Plain(color), 6, 1, true);
            var span = to - from;
            foreach (var side in (float[])[-1, 1])
                b.Spike(limb, from, from + span * 0.5f + p(side * r * 2.4f, 0, side * r), r * 0.55f, Shapes.Mix(color, Violet, 0.35f), default, true);
        }

        b.Pivot(Limb.Body, 0, 0.9f, 0);
        Ring[] body =
        [
            new(0, 1.02f, -0.76f, 0.32f, 0.31f), new(0, 1.12f, -0.44f, 0.6f, 0.52f), new(0, 0.98f, -0.02f, 0.49f, 0.41f),
            new(0, 0.86f, 0.42f, 0.41f, 0.34f), new(0, 0.84f, 0.76f, 0.29f, 0.25f),
        ];
        b.Tube(Limb.Body, skin, 18, body);
        b.Dots(Limb.Body, body, 9, 0.09f, Pink, 0.05f);
        for (var i = 0; i < 6; i++)
        {
            var z = -0.55f + i * 0.25f;
            var y = 1.58f - Math.Abs(i - 0.8f) * 0.085f;
            var tall = 0.52f - Math.Abs(i - 1) * 0.055f;
            Crystal(Limb.Body, p(0, y - 0.08f, z), p(0, y + tall, z + tall * 0.45f), 0.085f, i % 2 == 0 ? Ice : Pink);
            foreach (var side in (float[])[-1, 1])
                Crystal(Limb.Body, p(side * (0.36f - i * 0.025f), y - 0.2f, z + 0.1f), p(side * (0.62f - i * 0.03f), y - 0.2f + tall * 0.6f, z + 0.28f),
                    0.05f, i % 2 == 0 ? Pink : Ice);
        }

        b.Pivot(Limb.Head, 0, 0.98f, -0.72f);
        b.Tube(Limb.Head, skin, 15, new(0, 1.04f, -0.66f, 0.32f, 0.3f), new(0, 1.04f, -0.94f, 0.27f, 0.24f), new(0, 1.06f, -1.16f, 0.35f, 0.26f),
            new(0, 0.99f, -1.42f, 0.25f, 0.175f), new(0, 0.96f, -1.6f, 0.19f, 0.13f), new(0, 0.96f, -1.68f, 0.09f, 0.065f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.3f ? Mouth : h < -0.4f ? Belly : Deep, 12,
            new(0, 0.77f, -0.96f, 0.26f, 0.1f), new(0, 0.7f, -1.28f, 0.26f, 0.075f), new(0, 0.72f, -1.58f, 0.15f, 0.048f));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 5; i++)
            {
                var z = -1.16f - i * 0.09f;
                var x = 0.245f - i * 0.02f;
                b.Spike(Limb.Head, p(side * x, 0.89f, z), p(side * x, 0.78f - (i == 3 ? 0.06f : 0), z), 0.028f, Tooth);
                b.Spike(Limb.Head, p(side * (x - 0.02f), 0.74f, z - 0.045f), p(side * (x - 0.02f), 0.83f, z - 0.045f), 0.02f, Tooth);
            }
            b.SoftEye(p(side * 0.33f, 1.14f, -1.24f), side, 0.16f, Ice, true);
            b.Blob(Limb.Head, p(side * 0.378f, 1.14f, -1.25f), p(0.014f, 0.13f, 0.04f), Dark);
            b.Spike(Limb.Head, p(side * 0.25f, 1.25f, -1.38f), p(side * 0.4f, 1.3f, -1.04f), 0.055f, Deep);
            b.Blob(Limb.Head, p(side * 0.1f, 1.09f, -1.62f), p(0.05f, 0.05f, 0.07f), Dark);
            // Cornes de bélier enroulées, couleur de nacre.
            Ring[] horn =
            [
                new(side * 0.22f, 1.28f, -1.06f, 0.1f), new(side * 0.46f, 1.54f, -0.9f, 0.085f), new(side * 0.7f, 1.48f, -0.72f, 0.065f),
                new(side * 0.78f, 1.22f, -0.76f, 0.045f), new(side * 0.72f, 1.08f, -0.96f, 0.024f), new(side * 0.66f, 1.14f, -1.1f, 0.005f),
            ];
            Shapes.Tube(b.Tris, Limb.Head, horn, (_, _, ring, _) => ring % 2 == 0 ? Claw : 0xC8B4E8, 9, 5);
            // La grande collerette.
            var root = p(side * 0.24f, 0.98f, -0.92f);
            b.Fan(Limb.Head, root,
                [p(side * 0.66f, 1.68f, -0.62f), p(side * 0.96f, 1.34f, -0.56f), p(side * 1.02f, 0.94f, -0.6f), p(side * 0.82f, 0.56f, -0.68f), p(side * 0.42f, 0.38f, -0.8f)],
                0.034f, Deep, Frill, Ice);
            b.Tube(Limb.Head, Beast.Plain(Rose), 6, new(side * 0.16f, 0.94f, -1.66f, 0.025f), new(side * 0.42f, 0.78f, -1.74f, 0.017f), new(side * 0.56f, 0.52f, -1.54f, 0.005f));
        }
        Crystal(Limb.Head, p(0, 1.22f, -1.26f), p(0, 1.62f, -1.34f), 0.07f, Pink);
        b.Blob(Limb.Head, p(0, 1.2f, -1.42f), p(0.12f, 0.09f, 0.14f), Ice, true);

        b.Pivot(Limb.Tail, 0, 0.84f, 0.7f);
        Ring[] tail =
        [
            new(0, 0.86f, 0.66f, 0.31f, 0.27f), new(0, 0.72f, 1.12f, 0.22f, 0.19f), new(0, 0.56f, 1.56f, 0.15f, 0.13f),
            new(0, 0.52f, 1.98f, 0.1f, 0.095f), new(0, 0.64f, 2.3f, 0.075f, 0.07f),
        ];
        b.Tube(Limb.Tail, skin, 15, tail);
        b.Dots(Limb.Tail, tail, 7, 0.07f, Pink, 0.1f);
        for (var i = 0; i < 6; i++)
        {
            var z = 0.8f + i * 0.25f;
            var y = 1.08f - i * 0.085f;
            Crystal(Limb.Tail, p(0, y - 0.06f, z), p(0, y + 0.3f - i * 0.025f, z + 0.16f), 0.052f, i % 2 == 0 ? Pink : Ice);
        }
        foreach (var (x, y, z) in ((float, float, float)[])[(0.34f, 0.76f, 2.44f), (-0.34f, 0.76f, 2.44f), (0, 1.14f, 2.52f), (0.2f, 1.0f, 2.62f), (-0.2f, 1.0f, 2.62f), (0, 0.6f, 2.74f)])
            Crystal(Limb.Tail, p(0, 0.66f, 2.32f), p(x, y, z), 0.085f, x > 0 ? Ice : Pink);

        var limbs = Beast.Scales(Deep, Violet, Lilac, Violet, Deep, 4);
        foreach (var (front, hind, side) in ((Limb, Limb, float)[])[(Limb.LegFL, Limb.LegBL, -1), (Limb.LegFR, Limb.LegBR, 1)])
        {
            b.Leg(front, limbs, Dark, Claw, 0.11f, new(side * 0.46f, 1.02f, -0.48f, 0.26f), new(side * 0.7f, 0.62f, -0.38f, 0.17f),
                new(side * 0.7f, 0.3f, -0.54f, 0.11f), new(side * 0.7f, 0.14f, -0.6f, 0.135f));
            b.Leg(hind, limbs, Dark, Claw, 0.1f, new(side * 0.34f, 0.86f, 0.48f, 0.23f), new(side * 0.58f, 0.56f, 0.32f, 0.14f),
                new(side * 0.58f, 0.28f, 0.62f, 0.09f), new(side * 0.6f, 0.13f, 0.48f, 0.11f));
            Crystal(front, p(side * 0.78f, 0.62f, -0.36f), p(side * 1.04f, 0.9f, -0.14f), 0.055f, Ice);
        }
        return b.Model(Species.Basilic, "Basilic",
            "Compagnon massif couronné de cristaux : pétrifie les rôdeurs. Aime le ragoût des profondeurs.", 1f, 6f);
    }

    private static CreatureModel Orca()
    {
        const int Abyss = 0x143C7A, Lagoon = 0x1E9CB4, Foam = 0x5AD4C8, Belly = 0xE8F8E4, Seam = 0xAEE0D0, Coral = 0xFF7A86,
            Peach = 0xFFC08A, Violet = 0x9A62D8, Pearl = 0xFFF2D8, Glow = 0x9CFFF0, Dark = 0x0E2450, Gold = 0xFFD860, Mouth = 0x8A2A5A;
        var b = new Beast();
        var p = Beast.P;
        var skin = Beast.Scales(Abyss, Lagoon, Foam, Belly, Seam, 5);
        int Veil(float t, float u) => t > 0.86f ? Violet : Math.Abs(u - 0.5f) < 0.13f && t < 0.62f ? Peach : Shapes.Mix(Peach, Coral, t * 1.6f);
        int Deepveil(float t, float u) => t > 0.84f ? Coral : Math.Abs(u - 0.5f) < 0.13f && t < 0.6f ? Foam : Shapes.Mix(Lagoon, Violet, t * 1.3f);

        b.Pivot(Limb.Body, 0, 0.7f, 0);
        Ring[] body =
        [
            new(0, 0.72f, -0.72f, 0.24f, 0.27f), new(0, 0.7f, -0.46f, 0.33f, 0.34f), new(0, 0.68f, -0.06f, 0.31f, 0.31f),
            new(0, 0.66f, 0.32f, 0.25f, 0.26f), new(0, 0.66f, 0.66f, 0.19f, 0.2f),
        ];
        b.Tube(Limb.Body, skin, 18, body);
        b.Dots(Limb.Body, body, 10, 0.075f, Glow, 0f);
        // Le grand voile du dos, ouvert derrière la selle.
        var spines = new List<(System.Numerics.Vector3, System.Numerics.Vector3)>();
        for (var i = 0; i < 6; i++)
        {
            var z = 0.02f + i * 0.14f;
            var tall = 0.62f - i * 0.075f;
            spines.Add((p(0, 0.94f - i * 0.022f, z), p(0, 0.94f + tall, z + tall * 0.85f)));
        }
        b.Sail(Limb.Body, spines, 0.026f, Abyss, Veil);
        foreach (var side in (float[])[-1, 1])
            b.Fan(Limb.Body, p(side * 0.24f, 0.56f, 0.34f), [p(side * 0.66f, 0.5f, 0.56f), p(side * 0.6f, 0.4f, 0.84f), p(side * 0.34f, 0.4f, 0.98f)],
                0.02f, Abyss, Deepveil, Glow);

        // Le long cou en col de cygne et la tête couronnée.
        b.Pivot(Limb.Head, 0, 0.82f, -0.66f);
        Ring[] neck =
        [
            new(0, 0.76f, -0.64f, 0.24f, 0.26f), new(0, 1.0f, -0.92f, 0.17f, 0.18f), new(0, 1.34f, -1.0f, 0.135f, 0.14f),
            new(0, 1.66f, -1.0f, 0.12f, 0.125f), new(0, 1.86f, -1.12f, 0.135f, 0.135f),
        ];
        b.Tube(Limb.Head, skin, 15, neck);
        b.Dots(Limb.Head, neck, 6, 0.045f, Glow, -0.1f);
        var mane = new List<(System.Numerics.Vector3, System.Numerics.Vector3)>();
        for (var i = 0; i < 6; i++)
        {
            var y = 1.82f - i * 0.19f;
            var z = i < 4 ? -0.94f + i * 0.02f : -0.86f + (i - 3) * 0.1f;
            mane.Add((p(0, y, z), p(0, y + 0.12f, z + 0.36f - i * 0.022f)));
        }
        b.Sail(Limb.Head, mane, 0.016f, Abyss, Veil);
        b.Tube(Limb.Head, skin, 15, new(0, 1.86f, -1.08f, 0.13f, 0.13f), new(0, 1.9f, -1.23f, 0.22f, 0.175f), new(0, 1.85f, -1.4f, 0.15f, 0.12f),
            new(0, 1.82f, -1.57f, 0.095f, 0.075f), new(0, 1.825f, -1.66f, 0.04f, 0.032f));
        b.Tube(Limb.Head, (_, h, _, _) => h > 0.35f ? Mouth : Belly, 10,
            new(0, 1.77f, -1.18f, 0.12f, 0.05f), new(0, 1.71f, -1.4f, 0.075f, 0.036f), new(0, 1.72f, -1.6f, 0.03f, 0.02f));
        b.Blob(Limb.Head, p(0, 2.04f, -1.26f), p(0.09f, 0.11f, 0.12f), Pearl, true);
        foreach (var side in (float[])[-1, 1])
        {
            b.SoftEye(p(side * 0.19f, 1.94f, -1.28f), side, 0.12f, Gold, true);
            b.Blob(Limb.Head, p(side * 0.226f, 1.94f, -1.29f), p(0.012f, 0.095f, 0.03f), Dark);
            b.Spike(Limb.Head, p(side * 0.12f, 2.02f, -1.36f), p(side * 0.24f, 2.06f, -1.1f), 0.032f, Abyss);
            b.Blob(Limb.Head, p(side * 0.05f, 1.865f, -1.65f), p(0.022f, 0.028f, 0.032f), Dark);
            b.Spike(Limb.Head, p(side * 0.06f, 1.79f, -1.54f), p(side * 0.065f, 1.71f, -1.53f), 0.015f, Pearl);
            // Cornes de corail nacré.
            b.Spike(Limb.Head, p(side * 0.1f, 2.02f, -1.18f), p(side * 0.34f, 2.42f, -0.8f), 0.05f, Pearl, p(0, 0.13f, -0.02f));
            b.Spike(Limb.Head, p(side * 0.19f, 2.22f, -1.05f), p(side * 0.44f, 2.4f, -1.08f), 0.024f, Coral, p(0, 0.05f, 0));
            b.Spike(Limb.Head, p(side * 0.27f, 2.34f, -0.92f), p(side * 0.32f, 2.6f, -0.82f), 0.018f, Coral);
            var root = p(side * 0.14f, 1.87f, -1.12f);
            b.Fan(Limb.Head, root,
                [p(side * 0.54f, 2.22f, -0.92f), p(side * 0.7f, 1.94f, -0.8f), p(side * 0.66f, 1.66f, -0.84f), p(side * 0.42f, 1.46f, -0.94f)],
                0.018f, Violet, Veil, Glow);
            // Longues moustaches à perles.
            b.Tube(Limb.Head, Beast.Plain(Peach), 6, new(side * 0.07f, 1.82f, -1.6f, 0.017f), new(side * 0.34f, 1.72f, -1.68f, 0.012f),
                new(side * 0.52f, 1.46f, -1.46f, 0.008f), new(side * 0.56f, 1.28f, -1.18f, 0.004f));
            b.Blob(Limb.Head, p(side * 0.56f, 1.27f, -1.17f), p(0.06f, 0.06f, 0.06f), Glow, true);
        }

        b.Pivot(Limb.Tail, 0, 0.66f, 0.6f);
        Ring[] tail =
        [
            new(0, 0.66f, 0.58f, 0.2f, 0.21f), new(0, 0.6f, 0.98f, 0.14f, 0.15f), new(0, 0.54f, 1.38f, 0.1f, 0.11f),
            new(0, 0.58f, 1.78f, 0.075f, 0.082f), new(0, 0.76f, 2.1f, 0.052f, 0.058f), new(0, 1.04f, 2.24f, 0.035f, 0.04f),
        ];
        b.Tube(Limb.Tail, skin, 13, tail);
        b.Dots(Limb.Tail, tail, 8, 0.05f, Glow, 0f);
        b.Crest(Limb.Tail, tail, 10, 0.16f, 0.02f, Coral, 1.3f);
        var tip = p(0, 1.02f, 2.23f);
        b.Fan(Limb.Tail, tip, [p(0, 1.82f, 2.36f), p(0, 1.66f, 2.72f), p(0, 1.3f, 2.94f), p(0, 0.92f, 2.88f), p(0, 0.62f, 2.66f)], 0.022f, Abyss, Veil, Glow);
        foreach (var side in (float[])[-1, 1])
            b.Fan(Limb.Tail, tip, [p(side * 0.46f, 1.34f, 2.46f), p(side * 0.54f, 1.02f, 2.62f), p(side * 0.36f, 0.76f, 2.54f)], 0.014f, Abyss, Deepveil, Glow);

        // Les nageoires, larges comme des ailes.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            System.Numerics.Vector3 W(float x, float y, float z) => p(x * side, y, z);
            var shoulder = W(0.27f, 0.62f, -0.46f);
            var wrist = W(0.78f, 0.7f, -0.7f);
            b.Wing(limb, shoulder, W(0.52f, 0.68f, -0.42f), wrist,
            [
                [wrist, W(1.3f, 0.7f, -0.82f), W(1.78f, 0.6f, -0.56f)],
                [wrist, W(1.22f, 0.66f, -0.44f), W(1.62f, 0.52f, -0.06f)],
                [wrist, W(1.02f, 0.62f, -0.14f), W(1.24f, 0.46f, 0.34f)],
                [wrist, W(0.7f, 0.58f, 0.0f), W(0.72f, 0.42f, 0.46f)],
            ], W(0.26f, 0.5f, 0.12f), 0.055f, Lagoon, Abyss, Pearl, Deepveil);
        }
        return b.Model(Species.Orque, "Dragon des lagons",
            "Grand serpent des mers aux voiles de corail, doux avec qui l'apprivoise : nage vite et partage son air. Aime le nectar.", 1.6f, 11f);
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
