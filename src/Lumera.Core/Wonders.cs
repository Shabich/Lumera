using System.Numerics;

namespace Lumera.Core;

/// <summary>Les merveilles paisibles : méduse de vent, tortue-jardin, golem de mousse, baleine céleste.</summary>
public static partial class Creatures
{
    /// <summary>Une fleur de lumière qui flotte : une corolle de pétales ajourés, un cœur doré et de longs rubans.</summary>
    private static CreatureModel Jellyfish()
    {
        const int Violet = 0x9A78F0, Deep = 0x5A46B0, Rose = 0xF29AD8, Pale = 0xF4F0FF, Cyan = 0x7FF0F0, Gold = 0xFFE29A;
        var m = new Model();
        // Des pétales de dentelle : un liseré, des nervures, et des jours entre elles.
        Func<float, float, float, Paint> Petal(int main, int heart) => (t, side, edge) =>
        {
            if (edge < 0.02f) return new Paint(Cyan, true);
            if (MathF.Abs(side) < 0.016f) return new Paint(Gold, true);
            var vein = MathF.Abs(MathF.IEEERemainder(MathF.Abs(side) - t * 0.35f, 0.14f));
            if (vein < 0.016f) return new Paint(heart, true);
            if (t > 0.45f && t < 0.8f && vein > 0.06f && edge > 0.1f) return Paint.Empty;
            return Pelt.Tone(main, 0.85f + t * 0.35f);
        };

        m.Pivots[Limb.Body] = At(0, 1.5f, 0);
        // Huit grands pétales en cloche, qui se retroussent au bord ; huit petits, roses, entre eux.
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.Tau / 8;
            var (c, s) = (MathF.Cos(angle), MathF.Sin(angle));
            Vector3 Out(float radius, float y, float turn = 0) => At(MathF.Cos(angle + turn) * radius, y, MathF.Sin(angle + turn) * radius);
            var across = At(-s, 0, c);
            m.Flap(Limb.Body, Out(0.04f, 2.04f), Out(0.56f, 1.72f), across, 0.46f, Petal(Violet, Deep));
            m.Flap(Limb.Body, Out(0.5f, 1.77f), Out(0.74f, 1.24f), across, 0.56f, Petal(Violet, Cyan));
            m.Flap(Limb.Body, Out(0.7f, 1.3f), Out(0.98f, 1.34f), across, 0.3f, Petal(Rose, Pale));
            var half = MathF.Tau / 16;
            var between = At(-MathF.Sin(angle + half), 0, MathF.Cos(angle + half));
            m.Flap(Limb.Body, Out(0.1f, 1.94f, half), Out(0.54f, 1.36f, half), between, 0.3f, Petal(Rose, Violet));
            // Les étamines, chacune avec sa perle.
            m.Beam(Limb.Body, Out(0.14f, 1.62f), Out(0.34f, 1.08f, half), 0.02f, 0.02f, _ => new Paint(Pale, true));
            m.Box(Limb.Body, Out(0.34f, 1.05f, half), At(0.07f, 0.07f, 0.07f), _ => new Paint(i % 2 == 0 ? Gold : Cyan, true));
        }
        // Le bouton du sommet et le cœur.
        m.Box(Limb.Body, At(0, 2.06f, 0), At(0.2f, 0.1f, 0.2f), _ => new Paint(Rose, true));
        m.Box(Limb.Body, At(0, 2.16f, 0), At(0.09f, 0.14f, 0.09f), _ => new Paint(Gold, true));
        m.Box(Limb.Body, At(0, 1.66f, 0), At(0.3f, 0.3f, 0.3f), px => new Paint((px.X + px.Y) % 4 < 2 ? Gold : 0xFFF6D0, true));
        m.Box(Limb.Body, At(0, 1.48f, 0), At(0.18f, 0.14f, 0.18f), _ => new Paint(Rose, true));

        // Quatre longs rubans qui ondulent, terminés par une petite lanterne.
        Limb[] strands = [Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        for (var i = 0; i < 4; i++)
        {
            var angle = i * MathF.Tau / 4 + MathF.Tau / 16;
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            var from = At(c * 0.16f, 1.5f, s * 0.16f);
            m.Pivots[strands[i]] = from;
            for (var k = 1; k <= 5; k++)
            {
                var wave = k % 2 == 0 ? -0.11f : 0.11f;
                var to = At(c * (0.16f + k * 0.08f) - s * wave, 1.5f - k * 0.3f, s * (0.16f + k * 0.08f) + c * wave);
                m.Flap(strands[i], from, to + (to - from) * 0.12f, At(-s, 0, c), 0.19f - k * 0.025f, (t, side, edge) =>
                    edge < 0.012f ? new(Cyan, true) : MathF.Abs(side) < 0.014f ? new(Gold, true) : (Paint)(k % 2 == 0 ? Rose : Violet));
                from = to;
            }
            m.Box(strands[i], from + At(0, -0.07f, 0), At(0.08f, 0.1f, 0.08f), _ => new Paint(Gold, true));
            m.Box(strands[i], from + At(0, 0.01f, 0), At(0.1f, 0.025f, 0.1f), _ => new Paint(Deep));
            m.Box(strands[i], from + At(0, -0.13f, 0), At(0.05f, 0.025f, 0.05f), _ => new Paint(Deep));
        }
        m.Scale(1.25f);
        return new(Species.Meduse, "Méduse de vent",
            "Une fleur de lumière qui flotte au-dessus des prés et des îles. Touche-la : sa brise te rend léger un moment.", 0.5f, 1.2f, m.Pivots) { Triangles = m.Tris };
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
}
