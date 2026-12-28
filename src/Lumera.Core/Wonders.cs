using System.Numerics;

namespace Lumera.Core;

/// <summary>Les merveilles paisibles : méduse de vent, tortue-jardin, golem de mousse, baleine céleste.</summary>
public static partial class Creatures
{
    /// <summary>Un dôme de gelée lumineuse d'où traînent des filaments et des voiles.</summary>
    private static CreatureModel Jellyfish()
    {
        const int Skin = 0x8FD8F8, Deep = 0x5A8AE0, Violet = 0xB58CFF, Pink = 0xF2A6E8, Pale = 0xE8FAFF;
        var m = new Model();
        Func<Pixel, Paint> Dome(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return new Paint((px.X + px.Y) % 3 == 0 ? Pink : Violet, true);
            if (px.Y == 0) return new Paint(Pale, true);
            if (Pelt.Grain(px.X / 2, px.Y / 2, salt, 9) == 0) return new Paint(Pink, true);
            return px.X % 4 == 0 ? new Paint(Pale, true) : Pelt.Grain(px.X, px.Y, salt, 3) == 0 ? Deep : Skin;
        };
        m.Pivots[Limb.Body] = At(0, 1.3f, 0);
        m.Box(Limb.Body, At(0, 1.28f, 0), At(0.92f, 0.22f, 0.92f), Dome(5));
        m.Box(Limb.Body, At(0, 1.47f, 0), At(0.72f, 0.18f, 0.72f), Dome(7));
        m.Box(Limb.Body, At(0, 1.6f, 0), At(0.44f, 0.12f, 0.44f), Dome(9));
        m.Box(Limb.Body, At(0, 1.22f, 0), At(0.36f, 0.16f, 0.36f), _ => new Paint(0xFFF0B8, true));
        // La frange du dôme, et quatre grands filaments qui ondulent.
        for (var i = -3; i <= 3; i += 2)
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(i * 0.13f, 1.18f, side * 0.45f), At(i * 0.14f, 0.92f, side * 0.5f), 0.03f, 0.03f, _ => new Paint(Violet, true));
            m.Beam(Limb.Body, At(side * 0.45f, 1.18f, i * 0.13f), At(side * 0.5f, 0.92f, i * 0.14f), 0.03f, 0.03f, _ => new Paint(Violet, true));
        }
        Limb[] strands = [Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        for (var i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -0.2f : 0.2f, z = i < 2 ? -0.2f : 0.2f;
            m.Pivots[strands[i]] = At(x, 1.18f, z);
            var from = At(x, 1.18f, z);
            for (var k = 1; k <= 4; k++)
            {
                var to = At(x * (1 + k * 0.22f) + (k % 2) * 0.05f, 1.18f - k * 0.3f, z * (1 + k * 0.22f));
                m.Beam(strands[i], from, to, 0.055f - k * 0.008f, 0.055f - k * 0.008f, _ => new Paint(Skin, true));
                from = to;
            }
            m.Box(strands[i], from, At(0.07f, 0.07f, 0.07f), _ => new Paint(Pink, true));
            m.Flap(strands[i], At(x * 0.5f, 1.16f, z * 0.5f), At(x * 1.3f, 0.35f, z * 1.3f), At(z, 0, -x), 0.2f,
                (t, s, edge) => edge < 0.025f ? new(Pink, true) : MathF.Abs(s) < 0.02f ? (Paint)Pale : Pelt.Tone(Violet, 0.9f + t * 0.3f));
        }
        return new(Species.Meduse, "Méduse de vent",
            "Flotte au-dessus des prés et des îles. Touche-la : sa brise te rend léger un moment.", 0.5f, 1.2f, m.Pivots) { Triangles = m.Tris };
    }

    /// <summary>Une vieille tortue qui porte un petit jardin sur son dos.</summary>
    private static CreatureModel Turtle()
    {
        const int Skin = 0x5E9A7A, Light = 0x86C29A, Dark = 0x3A6A58, Shell = 0x6E5A44, Rim = 0xB89A68, Leaf = 0x47A873, Ink = 0x14101E;
        var m = new Model();
        var fur = Craft.Fur(Skin, Light, Dark, Light, 61);
        // Les écailles de la carapace : des plaques cernées.
        Func<Pixel, Paint> Plates(int salt) => px =>
        {
            if (px.Y % 6 == 0 || (px.X + px.Y / 6 * 3) % 7 == 0) return Rim;
            if (Pelt.Grain(px.X / 3, px.Y / 3, salt, 5) == 0) return Leaf;
            return Pelt.Grain(px.X, px.Y, salt, 4) == 0 ? Pelt.Tone(Shell, 1.2f) : Shell;
        };
        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        m.Box(Limb.Body, At(0, 0.38f, 0), At(1.0f, 0.2f, 1.3f), fur);
        m.Box(Limb.Body, At(0, 0.53f, 0), At(1.3f, 0.14f, 1.55f), Plates(3));
        m.Box(Limb.Body, At(0, 0.71f, 0.02f), At(1.08f, 0.24f, 1.3f), Plates(5));
        m.Box(Limb.Body, At(0, 0.89f, 0.04f), At(0.78f, 0.14f, 0.94f), Plates(7));
        // Le jardin : des touffes, des fleurs et des champignons lumineux.
        foreach (var (x, z, h) in ((float, float, float)[])[(-0.24f, -0.2f, 0.34f), (0.26f, 0.12f, 0.44f), (-0.12f, 0.34f, 0.3f), (0.18f, -0.34f, 0.24f)])
        {
            m.Tuft(Limb.Body, At(x, 0.95f, z), At(x + 0.06f, 0.95f + h, z), Vector3.UnitX, 0.3f, Leaf, 0x8FE8B0);
            m.Tuft(Limb.Body, At(x, 0.95f, z), At(x, 0.95f + h * 0.8f, z + 0.1f), Vector3.UnitZ, 0.26f, 0x2F8264, Leaf);
            m.Box(Limb.Body, At(x + 0.07f, 0.97f + h, z), At(0.09f, 0.09f, 0.09f), _ => new Paint(x < 0 ? 0xC79BFF : 0xFFD070, true));
        }
        foreach (var (x, z) in ((float, float)[])[(0.34f, 0.42f), (0.42f, 0.3f), (-0.4f, 0.1f)])
        {
            m.Box(Limb.Body, At(x, 0.9f, z), At(0.05f, 0.16f, 0.05f), _ => 0xE4D8C0);
            m.Box(Limb.Body, At(x, 1.0f, z), At(0.15f, 0.07f, 0.15f), px => new Paint(px.Face == Face.Top && (px.X + px.Y) % 3 == 0 ? 0xFFFFFF : 0x38B8F0, true));
        }

        m.Pivots[Limb.Head] = At(0, 0.45f, -0.65f);
        m.Beam(Limb.Head, At(0, 0.43f, -0.6f), At(0, 0.55f, -0.9f), 0.24f, 0.24f, fur);
        m.Beam(Limb.Head, At(0, 0.58f, -0.82f), At(0, 0.55f, -1.16f), 0.36f, 0.3f,
            px => Craft.Eye(px, 6, 4, 0xFFD070, Ink, true) ?? fur(px));
        m.Box(Limb.Head, At(0, 0.5f, -1.18f), At(0.28f, 0.14f, 0.1f), px => px.Face == Face.Near && px.Y == 0 ? Dark : Light);

        m.Pivots[Limb.Tail] = At(0, 0.42f, 0.66f);
        m.Beam(Limb.Tail, At(0, 0.42f, 0.66f), At(0, 0.32f, 0.98f), 0.14f, 0.12f, fur);
        foreach (var limb in FourLegs)
        {
            var (_, side, front) = Foot(limb);
            var z = front ? -0.44f : 0.46f;
            m.Pivots[limb] = At(side * 0.54f, 0.4f, z);
            m.Box(limb, At(side * 0.6f, 0.2f, z), At(0.3f, 0.4f, 0.34f), fur);
            for (var toe = -1; toe <= 1; toe++)
                m.Box(limb, At(side * 0.6f + toe * 0.09f, 0.04f, z - 0.19f), At(0.07f, 0.08f, 0.08f), _ => 0xE8DCC0);
        }
        return new(Species.Tortue, "Tortue-jardin",
            "Lente et douce. Des baies poussent sur son dos : clique pour en cueillir.", 0.35f, 0.7f, m.Pivots) { Triangles = m.Tris };
    }

    /// <summary>Un colosse de pierre et de mousse, avec un petit arbre sur l'épaule.</summary>
    private static CreatureModel MossGolem()
    {
        const int Stone = 0x6A7080, Crack = 0x3A4050, Moss = 0x3E8A62, Bright = 0x6CC58A, Glow = 0x8FFFF0, Wood = 0x6E5444;
        var m = new Model();
        Func<Pixel, Paint> Rock(int salt, float mossy = 0.35f) => px =>
        {
            var hang = (int)(px.Rows * mossy) + Pelt.Grain(px.X, 0, salt, 3);
            if (px.Face == Face.Top || (px.Face != Face.Bottom && px.Y >= px.Rows - hang))
                return Pelt.Grain(px.X, px.Y, salt, 6) == 0 ? Bright : Moss;
            if ((px.X + Pelt.Grain(px.Y / 3, 1, salt, 4)) % 7 == 0 || Pelt.Grain(px.X / 3, px.Y / 3, salt, 11) == 0) return Crack;
            return Pelt.Grain(px.X / 2, px.Y / 2, salt, 4) == 0 ? Pelt.Tone(Stone, 1.18f) : Stone;
        };
        m.Pivots[Limb.Body] = At(0, 1.1f, 0);
        m.Box(Limb.Body, At(0, 0.94f, 0), At(0.66f, 0.36f, 0.5f), Rock(71, 0.2f));
        m.Box(Limb.Body, At(0, 1.4f, 0), At(1.06f, 0.6f, 0.72f), Rock(73, 0.4f));
        // Le cœur qui bat au milieu de la poitrine.
        m.Box(Limb.Body, At(0, 1.38f, -0.37f), At(0.2f, 0.2f, 0.04f), px => new Paint((px.X + px.Y) % 2 == 0 ? Glow : 0xE8FFF8, true));
        m.Beam(Limb.Body, At(0.36f, 1.66f, 0.08f), At(0.46f, 2.16f, 0.1f), 0.1f, 0.1f, _ => Wood);
        foreach (var (x, y, z, s) in ((float, float, float, float)[])[(0.46f, 2.28f, 0.1f, 0.42f), (0.3f, 2.14f, 0.2f, 0.26f), (0.64f, 2.12f, 0, 0.24f)])
            m.Box(Limb.Body, At(x, y, z), At(s, s * 0.7f, s), px => new Paint(Pelt.Grain(px.X, px.Y, 75, 9) == 0 ? 0xC79BFF : Pelt.Grain(px.X / 2, px.Y / 2, 76, 3) == 0 ? Bright : Moss));
        foreach (var x in (float[])[-0.4f, -0.2f, 0.05f])
            m.Tuft(Limb.Body, At(x, 1.68f, 0.1f), At(x - 0.08f, 2.0f, 0.14f), Vector3.UnitX, 0.2f, Moss, Bright);

        m.Pivots[Limb.Head] = At(0, 1.72f, -0.18f);
        m.Box(Limb.Head, At(0, 1.87f, -0.26f), At(0.46f, 0.34f, 0.4f), Rock(77, 0.25f));
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.11f, 1.85f, -0.47f), At(0.09f, 0.06f, 0.02f), _ => new Paint(Glow, true));

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.62f, 1.55f, 0);
            m.Box(limb, At(side * 0.69f, 1.3f, 0), At(0.3f, 0.56f, 0.34f), Rock(79));
            m.Box(limb, At(side * 0.73f, 0.72f, -0.04f), At(0.38f, 0.62f, 0.42f), Rock(81, 0.15f));
            for (var i = 0; i < 3; i++)
                m.Beam(limb, At(side * (0.62f + i * 0.11f), 1.02f, 0.16f), At(side * (0.64f + i * 0.11f), 0.62f - i * 0.08f, 0.24f), 0.04f, 0.04f, _ => Moss);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            m.Pivots[limb] = At(side * 0.22f, 0.78f, 0);
            m.Box(limb, At(side * 0.25f, 0.5f, 0), At(0.32f, 0.54f, 0.38f), Rock(83, 0.1f));
            m.Box(limb, At(side * 0.27f, 0.12f, -0.06f), At(0.42f, 0.24f, 0.54f), Rock(85, 0.3f));
        }
        return new(Species.Golem, "Golem de mousse",
            "Garde les graines de la jungle. Clique : il t'en confie quelques-unes.", 0.45f, 0.9f, m.Pivots) { Triangles = m.Tris };
    }

    /// <summary>La baleine céleste : longue, lente, des voiles lumineux et un dos couvert de jardins.</summary>
    private static CreatureModel SkyWhale()
    {
        const int Back = 0x34508C, Side = 0x4A74B8, Belly = 0xD8E8F8, Glow = 0x8FFFF0, Violet = 0xB58CFF, Ink = 0x10142A;
        var m = new Model();
        Func<Pixel, Paint> Skin(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return px.Y % 3 == 0 ? Pelt.Tone(Belly, 0.82f) : Belly;
            if (px.Face == Face.Top) return Pelt.Grain(px.X / 3, px.Y / 3, salt, 9) == 0 ? new Paint(0x6CC58A) : Pelt.Grain(px.X, px.Y, salt, 4) == 0 ? Pelt.Tone(Back, 1.2f) : Back;
            if (px.Y < px.Rows / 4) return Belly;
            if (px.Y == px.Rows / 2 && px.X % 4 == 1) return new Paint(Glow, true);
            if (Pelt.Grain(px.X / 2, px.Y / 2, salt + 1, 23) == 0) return new Paint(Violet, true);
            return px.Y > px.Rows * 3 / 4 ? Back : Pelt.Grain(px.X / 2, px.Y / 2, salt, 5) == 0 ? Pelt.Tone(Side, 1.14f) : Side;
        };
        Func<float, float, float, Paint> Veil = (t, s, edge) =>
            edge < 0.05f ? new(Glow, true) : MathF.Abs(MathF.IEEERemainder(s - t * s * 0.4f, 0.16f)) < 0.03f ? new(Violet, true) : (Paint)Pelt.Tone(Side, 0.9f + t * 0.35f);

        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Beam(Limb.Body, At(0, 0.9f, -1.0f), At(0, 0.92f, 0.5f), 1.1f, 0.95f, Skin(91));
        m.Beam(Limb.Body, At(0, 0.93f, 0.4f), At(0, 0.95f, 1.3f), 0.74f, 0.66f, Skin(93));
        for (var i = 0; i < 4; i++)
            m.Tuft(Limb.Body, At(0, 1.34f, -0.5f + i * 0.36f), At(0, 1.72f - i * 0.05f, -0.3f + i * 0.36f), Vector3.UnitZ, 0.34f, 0x47A873, Glow, true);

        m.Pivots[Limb.Head] = At(0, 0.9f, -0.95f);
        m.Beam(Limb.Head, At(0, 0.88f, -0.95f), At(0, 0.84f, -1.85f), 0.96f, 0.78f, px => Craft.Eye(px, 8, 9, Glow, Ink, true) ?? Skin(95)(px));
        m.Box(Limb.Head, At(0, 0.68f, -1.9f), At(0.82f, 0.34f, 0.3f), px => px.Face == Face.Near ? (px.X % 3 == 0 ? Pelt.Tone(Belly, 0.8f) : Belly) : Belly);
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Head, At(side * 0.3f, 1.2f, -1.6f), At(side * 0.85f, 1.75f, -0.9f), At(0, 0.3f, 1), 0.3f, Veil);

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.55f, 0.7f, -0.45f);
            m.Flap(limb, At(side * 0.52f, 0.7f, -0.45f), At(side * 2.5f, 0.45f, 0.5f), At(0, 0.1f, 1), 0.85f, Veil);
        }
        m.Pivots[Limb.Tail] = At(0, 0.95f, 1.25f);
        m.Beam(Limb.Tail, At(0, 0.95f, 1.25f), At(0, 0.97f, 2.05f), 0.44f, 0.4f, Skin(97));
        m.Pivots[Limb.Tail2] = At(0, 0.97f, 2.0f);
        m.Beam(Limb.Tail2, At(0, 0.97f, 2.0f), At(0, 0.99f, 2.55f), 0.22f, 0.2f, Skin(99));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Tail2, At(0, 0.99f, 2.45f), At(side * 1.25f, 1.02f, 3.1f), At(0, 0, 1), 0.6f, Veil);
            m.Beam(Limb.Tail2, At(side * 0.2f, 0.95f, 2.6f), At(side * 0.55f, 0.6f, 3.5f), 0.035f, 0.035f, _ => new Paint(Violet, true));
        }
        m.Scale(3.4f);
        return new(Species.Baleine, "Baleine céleste",
            "Passe lentement entre les îles flottantes, très haut. La voir porte chance.", 2.4f, 3.2f, m.Pivots) { Triangles = m.Tris };
    }
}
