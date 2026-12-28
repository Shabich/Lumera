namespace Lumera.Core;

/// <summary>Le grand dragon.</summary>
public static partial class Creatures
{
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
