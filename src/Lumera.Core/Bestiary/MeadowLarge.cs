using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Prés et forêts (suite) : ours, cerf, écureuil, papillon.</summary>
public static partial class Creatures
{
    // ---------- 5. L'Ours-ruche : un grand ours doux qui porte un essaim ----------
    private static Rig HiveBearRig => new(new(-0.42f, 0.84f), new(-0.35f, 0.5f), new(-0.45f, 0.18f), new(0.45f, 0.84f), new(0.34f, 0.52f), new(0.52f, 0.22f), 0.8f);

    private static CreatureModel OursRucheModel()
    {
        const int Coat = 0x8A5A30, Light = 0xAD7640, Dark = 0x634020, Muzzle = 0xE4BF88, Ink = 0x1E120A, Claw = 0xF0DDB8,
            Straw = 0xE2B04C, StrawDark = 0xA87428, Honey = 0xFFB81E, Glow = 0xFFDA62, Wax = 0x7A4A18, Green = 0x6FA844, White = 0xFFF8EC, Pink = 0xF7A8C0;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Light, 71, 0.2f);
        var muzzle = Craft.Fur(Muzzle, 0xF4D8A8, 0xCBA270, Muzzle, 72, 0);
        var dark = Craft.Fur(Dark, Coat, 0x472C14, Dark, 73, 0);
        // Sur les flancs, des plaques de rayons de miel : des alvéoles qui luisent, cerclées de cire.
        Func<Pixel, Paint> Combed(int salt) => px =>
        {
            if (px.Face is not (Face.Left or Face.Right)) return fur(px);
            var row = px.Y / 4;
            var x = px.X + row % 2 * 2 + salt;
            var cell = x / 4;
            if (px.Y < px.Rows * 0.25f || px.Y > px.Rows * 0.8f || Pelt.Grain(cell, row, 74 + salt, 5) > 1) return fur(px);
            var (u, v) = (x % 4, px.Y % 4);
            if (u == 0 || v == 0) return Wax;
            return Pelt.Grain(cell, row, 75, 3) == 0 ? Honey : new Paint(u == 2 && v == 2 ? Glow : Honey, true);
        };

        m.Pivots[Limb.Body] = At(0, 0.95f, 0);
        m.Beam(Limb.Body, At(0, 1.02f, -0.62f), At(0, 1.02f, -0.02f), 0.78f, 0.74f, Combed(0));
        m.Beam(Limb.Body, At(0, 1.0f, -0.08f), At(0, 0.93f, 0.66f), 0.72f, 0.66f, Combed(3));
        Ball(m, Limb.Body, At(0, 1.2f, -0.34f), At(0.66f, 0.5f, 0.6f), fur);
        Ball(m, Limb.Body, At(0, 0.93f, 0.55f), At(0.68f, 0.62f, 0.42f), fur);
        // Une épaisse crinière sous le cou.
        for (var i = -2; i <= 2; i++)
            m.Tuft(Limb.Body, At(i * 0.11f, 1.0f, -0.63f), At(i * 0.16f, 0.62f - (i & 1) * 0.06f, -0.66f), Vector3.UnitX, 0.2f, Coat, Light);

        // La ruche de paille, en anneaux, posée sur le dos.
        Func<Pixel, Paint> Ring(int salt) => px =>
        {
            if (px.Face is Face.Top or Face.Bottom) return (px.X + px.Y) % 4 == 0 ? StrawDark : Straw;
            if (px.Y == 0) return StrawDark;
            return (px.X + px.Y * 2 + salt) % 6 == 0 ? StrawDark : px.Y == px.Rows - 1 ? 0xF3C868 : Straw;
        };
        var y = 1.34f;
        foreach (var (wide, tall) in ((float, float)[])[(0.56f, 0.13f), (0.66f, 0.14f), (0.6f, 0.13f), (0.48f, 0.12f), (0.32f, 0.1f), (0.14f, 0.07f)])
        {
            m.Box(Limb.Body, At(0, y + tall / 2, 0.14f), At(wide, tall, wide * 0.72f), Ring((int)(y * 10)));
            m.Box(Limb.Body, At(0, y + tall / 2, 0.14f), At(wide * 0.72f, tall * 0.96f, wide), Ring((int)(y * 10) + 3));
            y += tall;
        }
        foreach (var side in (float[])[-1, 1])
        {
            // L'entrée de la ruche, qui luit de l'intérieur, et le miel qui déborde.
            var door = At(side * 0.335f, 1.54f, 0.14f);
            m.Box(Limb.Body, door, At(0.02f, 0.13f, 0.13f), px => px.X is 0 or 3 || px.Y == 3 ? Wax : new Paint(px.Y < 2 ? Honey : Ink, px.Y < 2));
            m.Sheet(Limb.Body, At(side * 0.402f, 0, 0.14f), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.3f, 1.42f), new(0.3f, 1.42f), new(0.28f, 1.24f), new(0.22f, 1.21f), new(0.19f, 1.34f), new(0.08f, 1.32f), new(0.06f, 1.08f), new(0.0f, 1.05f), new(-0.04f, 1.3f), new(-0.17f, 1.33f), new(-0.21f, 1.16f), new(-0.27f, 1.19f)],
                (p, edge) => new(edge < 0.02f ? Honey : Glow, true));
            foreach (var (bx, by, bz, petal) in ((float, float, float, int)[])[(0.34f, 1.36f, -0.12f, White), (0.3f, 1.37f, 0.38f, Pink), (0.2f, 1.73f, 0.33f, White)])
                Blossom(m, Limb.Body, At(side * (bx + 0.03f), by, bz), At(side, 0.7f, 0), 0.09f, petal, 0xFFFFFF, Glow, bx * 9);
            for (var i = 0; i < 4; i++)
                m.Tuft(Limb.Body, At(side * 0.28f, 1.36f, -0.14f + i * 0.17f), At(side * 0.45f, 1.27f - (i & 1) * 0.06f, -0.1f + i * 0.18f), Vector3.UnitZ, 0.13f, Green, 0x97CC5C);
        }

        m.Pivots[Limb.Head] = At(0, 1.08f, -0.6f);
        m.Beam(Limb.Head, At(0, 1.04f, -0.56f), At(0, 1.08f, -0.76f), 0.44f, 0.44f, fur);
        m.Box(Limb.Head, At(0, 1.09f, -0.89f), At(0.52f, 0.44f, 0.36f), px =>
        {
            if (Craft.Eye(px, 7, 7, 0x6A3E18, Ink, wide: 2, tall: 2) is { } eye) return eye;
            if (px.Face == Face.Near && Craft.Gaze(px, 3, 7, 0x7A4A20, Ink, false) is { } look) return look;
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 1.0f, -1.04f), At(0, 0.98f, -1.24f), 0.27f, 0.21f, px => px.Face == Face.Far && px.Y < 2 && Math.Abs(px.X - px.Columns / 2) < 2 ? Ink : muzzle(px));
        m.Box(Limb.Head, At(0, 1.065f, -1.25f), At(0.12f, 0.085f, 0.05f), px => px.Face == Face.Top && px.X < 2 ? 0x6A4A3A : Ink);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.22f, 1.36f, -0.84f), At(0.17f, 0.16f, 0.08f), px =>
                px.Face == Face.Near && px.X is > 0 and < 4 && px.Y < 3 ? Muzzle : dark(px));
            m.Tuft(Limb.Head, At(side * 0.24f, 1.0f, -0.82f), At(side * 0.37f, 0.9f, -0.68f), Vector3.UnitY, 0.18f, Coat, Light);
        }
        // Une couronne de fleurs.
        foreach (var (x, z, petal) in ((float, float, int)[])[(-0.12f, -0.84f, White), (0.04f, -0.9f, Pink), (0.15f, -0.8f, White), (-0.01f, -0.76f, Glow)])
            Blossom(m, Limb.Head, At(x, 1.345f, z), At(x, 1, -0.3f), 0.08f, petal, 0xFFFFFF, Honey, x * 20);
        foreach (var x in (float[])[-0.17f, 0.1f])
            m.Flap(Limb.Head, At(x, 1.32f, -0.83f), At(x * 1.9f, 1.37f, -0.72f), Vector3.UnitZ, 0.09f, (t, s, edge) => MathF.Abs(s) < 0.012f ? 0x4F7E30 : Green);

        m.Pivots[Limb.Tail] = At(0, 1.02f, 0.72f);
        Ball(m, Limb.Tail, At(0, 1.03f, 0.77f), At(0.18f, 0.16f, 0.16f), dark);

        // Trois abeilles de chaque côté tournent autour de la ruche.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(0, 1.65f, 0.14f);
            foreach (var at in (Vector3[])[At(side * 0.56f, 1.78f, -0.1f), At(side * 0.46f, 2.05f, 0.3f), At(side * 0.64f, 1.46f, 0.36f)])
            {
                m.Box(limb, at, At(0.065f, 0.065f, 0.1f), px => px.Face is Face.Near or Face.Far ? Ink : px.X == 1 ? Ink : new Paint(Glow, true));
                m.Box(limb, at + At(0, 0, -0.065f), At(0.05f, 0.05f, 0.035f), Flat(Ink));
                foreach (var wing in (float[])[-1, 1])
                    m.Flap(limb, at + At(wing * 0.02f, 0.03f, 0), at + At(wing * 0.09f, 0.09f, 0.03f), Vector3.UnitZ, 0.065f, (t, s, edge) => edge < 0.01f ? 0xBFD8E8 : White);
            }
        }

        FurLegs(m, HiveBearRig, 0.28f, 0.31f, 1.6f, new(fur, fur, dark, Claw));
        return new(Species.OursRuche, "Ours-ruche",
            "Lent et débonnaire. Des abeilles ont bâti leur ruche sur son dos : il sent le miel et les fleurs.", 0.6f, 3.2f, m.Pivots)
        {
            Triangles = m.Tris, Legs = HiveBearRig, SleepLift = -0.55f,
            Moves = (limb, anim, f) =>
            {
                if (limb is not (Limb.ArmL or Limb.ArmR)) return null;
                // L'essaim va et vient ; endormi, il se pose.
                var side = limb == Limb.ArmL ? 1f : -1f;
                return anim == Anim.Sommeil ? new(0, 0)
                    : new(MathF.Sin(f * 2.3f + side) * 0.1f, MathF.Sin(f * 0.9f + side * 1.3f) * 1.1f, MathF.Sin(f * 3.1f + side) * 0.08f);
            },
        };
    }

    // ---------- 6. Le Cerf-cerisier : ses bois sont un arbre en fleurs ----------
    private static Rig CherryDeerRig => new(new(-0.32f, 0.92f), new(-0.26f, 0.52f), new(-0.35f, 0.15f), new(0.34f, 0.95f), new(0.22f, 0.6f), new(0.44f, 0.3f), 1.1f);

    private static CreatureModel CerfCerisierModel()
    {
        const int Coat = 0xC98763, Light = 0xDFA57E, Dark = 0x9C5E44, Cream = 0xFBEBDD, Hoof = 0x4A2A24,
            Wood = 0x6E4434, WoodLight = 0x93604A, Pink = 0xF7A8C4, Pale = 0xFFD9E6, Deep = 0xE46C9A, Heart = 0xFFE27A, Leaf = 0x8CC860, Ink = 0x24120E;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Cream, 81, 0.25f);
        var cream = Craft.Fur(Cream, 0xFFF8F0, 0xEBCFBE, Cream, 82, 0);
        var bark = Craft.Fur(Wood, WoodLight, 0x4C2C22, Wood, 83, 0);
        // La robe : des pétales clairs semés sur le dos.
        Func<Pixel, Paint> Petals(int salt) => px =>
        {
            if (px.Face is Face.Left or Face.Right or Face.Top && (px.Face == Face.Top || px.Y > px.Rows / 2))
            {
                var cell = Pelt.Grain((px.X + salt) / 3, px.Y / 3, 84, 6);
                if (cell == 0 && !((px.X + salt) % 3 == 2 && px.Y % 3 == 2)) return (px.X + px.Y) % 3 == 0 ? Pink : Pale;
            }
            return fur(px);
        };

        m.Pivots[Limb.Body] = At(0, 0.98f, 0);
        m.Beam(Limb.Body, At(0, 1.02f, -0.48f), At(0, 0.98f, -0.04f), 0.44f, 0.48f, Petals(0));
        m.Beam(Limb.Body, At(0, 0.975f, -0.08f), At(0, 0.98f, 0.26f), 0.37f, 0.4f, Petals(5));
        m.Beam(Limb.Body, At(0, 0.985f, 0.22f), At(0, 1.02f, 0.52f), 0.42f, 0.44f, Petals(11));
        // Un plastron de pétales en collier.
        for (var i = -3; i <= 3; i++)
        {
            var x = i * 0.065f;
            var color = (i & 1) == 0 ? Pink : Pale;
            m.Flap(Limb.Body, At(x, 1.1f, -0.49f - (3 - Math.Abs(i)) * 0.008f), At(x * 1.55f, 0.77f + Math.Abs(i) * 0.045f, -0.55f), Vector3.UnitX, 0.12f,
                (t, s, edge) => edge < 0.016f ? Deep : color);
        }

        m.Pivots[Limb.Head] = At(0, 1.14f, -0.4f);
        m.Beam(Limb.Head, At(0, 1.1f, -0.38f), At(0, 1.56f, -0.6f), 0.19f, 0.22f, fur);
        m.Beam(Limb.Head, At(0, 1.08f, -0.47f), At(0, 1.48f, -0.67f), 0.11f, 0.08f, cream);
        for (var i = 0; i < 5; i++)
            m.Tuft(Limb.Head, At(0, 1.58f - i * 0.1f, -0.5f + i * 0.045f), At(0, 1.55f - i * 0.11f, -0.28f + i * 0.045f), Vector3.UnitY, 0.13f, Deep, Pink);
        m.Beam(Limb.Head, At(0, 1.65f, -0.5f), At(0, 1.62f, -0.78f), 0.27f, 0.23f, px =>
            Craft.Eye(px, 4, 3, 0x7A3A50, Ink) ?? (px.Face is Face.Left or Face.Right && px.Y < 2 ? cream(px) : fur(px)));
        m.Beam(Limb.Head, At(0, 1.595f, -0.76f), At(0, 1.57f, -0.96f), 0.155f, 0.125f, px =>
            px.Face == Face.Far ? px.Y >= px.Rows - 2 ? Ink : Cream : px.Face == Face.Top && px.X >= px.Columns - 2 ? Ink : cream(px));
        Blossom(m, Limb.Head, At(0, 1.775f, -0.68f), At(0, 1, -0.7f), 0.07f, Pale, 0xFFFFFF, Heart);

        // Les bois : un cerisier à deux maîtresses branches, chargé de bouquets.
        void Cluster(Vector3 at, float size, int seed)
        {
            m.Box(Limb.Head, at, new Vector3(size * 0.75f), px => Pelt.Grain(px.X + (int)px.Face * 7, px.Y, 85 + seed, 3) switch { 0 => Pale, 1 => Deep, _ => Pink });
            Vector3[] ways = [At(0, 0.3f, -1), At(1, 0.2f, 0), At(-1, 0.3f, 0.1f), At(0.1f, 1, 0.1f), At(0, 0.1f, 1)];
            for (var i = 0; i < ways.Length; i++)
                Blossom(m, Limb.Head, at + Vector3.Normalize(ways[i]) * size * 0.62f, ways[i], size * (0.75f + Pelt.Grain(i, seed, 86, 3) * 0.08f),
                    (i + seed) % 3 == 0 ? Pale : Pink, (i + seed) % 3 == 0 ? 0xFFFFFF : Pale, Heart, seed + i);
        }
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.11f, 1.68f, -0.56f), At(side * 0.38f, 1.74f, -0.46f), Vector3.UnitY, 0.15f,
                (t, s, edge) => edge < 0.024f ? Dark : MathF.Abs(s) < 0.028f && t < 0.75f ? Pink : Coat);
            Vector3 a = At(side * 0.07f, 1.74f, -0.57f), b = At(side * 0.22f, 2.0f, -0.52f), c = At(side * 0.46f, 2.14f, -0.46f), d = At(side * 0.66f, 2.36f, -0.5f);
            Vector3 up = At(side * 0.2f, 2.36f, -0.6f), back = At(side * 0.5f, 2.22f, -0.18f), front = At(side * 0.4f, 2.04f, -0.76f);
            m.Beam(Limb.Head, a, b, 0.09f, 0.09f, bark);
            m.Beam(Limb.Head, b, c, 0.07f, 0.07f, bark);
            m.Beam(Limb.Head, c, d, 0.048f, 0.048f, bark);
            m.Beam(Limb.Head, b, up, 0.048f, 0.048f, bark);
            m.Beam(Limb.Head, c, back, 0.042f, 0.042f, bark);
            m.Beam(Limb.Head, b, front, 0.038f, 0.038f, bark);
            Cluster(d, 0.11f, 1);
            Cluster(up, 0.12f, 2);
            Cluster(back, 0.105f, 3);
            Cluster(front, 0.085f, 4);
            Cluster(c + At(0, 0.07f, 0), 0.075f, 5);
            // Quelques feuilles, et des fleurs qui pendent.
            foreach (var (root, way) in ((Vector3, Vector3)[])[(c, At(side * 0.14f, -0.06f, 0.05f)), (b, At(-side * 0.08f, 0.08f, 0.1f)), (d, At(side * 0.13f, 0.06f, 0))])
                m.Flap(Limb.Head, root, root + way, Vector3.UnitZ, 0.08f, (t, s, edge) => MathF.Abs(s) < 0.01f ? 0x5C8E3C : Leaf);
            var hang = c + At(side * 0.04f, -0.2f, 0);
            m.Beam(Limb.Head, c, hang, 0.012f, 0.012f, Flat(0x5C8E3C));
            Blossom(m, Limb.Head, hang, At(side * 0.3f, 0, -1), 0.065f, Pink, Pale, Heart);
        }

        m.Pivots[Limb.Tail] = At(0, 1.1f, 0.48f);
        m.Beam(Limb.Tail, At(0, 1.08f, 0.48f), At(0, 1.22f, 0.66f), 0.12f, 0.1f, fur);
        foreach (var (x, yy, z) in ((float, float, float)[])[(0, 1.42f, 0.84f), (-0.16f, 1.24f, 0.86f), (0.16f, 1.24f, 0.86f), (0, 1.05f, 0.82f)])
            m.Flap(Limb.Tail, At(0, 1.2f, 0.62f), At(x, yy, z), x == 0 ? Vector3.UnitX : Vector3.UnitY, 0.17f, (t, s, edge) => edge < 0.02f ? Pale : t > 0.6f ? Pink : Deep);
        Blossom(m, Limb.Tail, At(0, 1.24f, 0.72f), At(0, 0.6f, 1), 0.1f, Pale, 0xFFFFFF, Heart);

        // Des pétales flottent autour de lui.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(0, 1.6f, -0.3f);
            foreach (var at in (Vector3[])[At(side * 0.66f, 1.95f, -0.2f), At(side * 0.5f, 1.5f, 0.1f), At(side * 0.78f, 1.3f, -0.45f), At(side * 0.42f, 1.75f, 0.35f)])
                m.Flap(limb, at, at + At(side * 0.05f, -0.04f, 0.03f), At(0.3f, 1, 0.4f), 0.05f, (t, s, edge) => new(t > 0.6f ? Pale : Pink, true));
        }

        FurLegs(m, CherryDeerRig, 0.15f, 0.165f, 0.78f, new(fur, fur, fur, Hoof, true));
        return new(Species.CerfCerisier, "Cerf-cerisier",
            "Ses bois fleurissent toute l'année. Il marche sans bruit et laisse des pétales derrière lui.", 1.1f, 6.5f, m.Pivots)
        {
            Triangles = m.Tris, Legs = CherryDeerRig, SleepLift = -0.68f,
            Moves = (limb, anim, f) =>
            {
                if (limb is not (Limb.ArmL or Limb.ArmR)) return null;
                var side = limb == Limb.ArmL ? 1f : -1f;
                return new(MathF.Sin(f * 1.1f + side) * 0.14f, MathF.Sin(f * 0.7f + side) * 0.5f, side * MathF.Sin(f * 1.4f) * 0.1f);
            },
        };
    }

    // ---------- 7. L'Écureuil-planeur ----------
    private static CreatureModel EcureuilPlaneurModel()
    {
        const int Coat = 0x8E6FB0, Light = 0xAB8CCB, Dark = 0x66498A, Cream = 0xF8EEDC, Rose = 0xF0A0B0,
            Teal = 0x5CE0C8, Gold = 0xFFD862, Ink = 0x1C1026, Claw = 0x4A3050;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Cream, 91, 0.25f);
        var cream = Craft.Fur(Cream, 0xFFFBF2, 0xE6D4BC, Cream, 92, 0);
        Paint Back(Pixel px)
        {
            if (px.Face == Face.Top)
            {
                var mid = Math.Abs(px.Y - (px.Rows - 1) / 2f);
                if (mid < 1) return Dark;
                if (mid is >= 1 and < 2 && px.X % 3 == 0) return new(Teal, true);
            }
            return fur(px);
        }

        m.Pivots[Limb.Body] = At(0, 0.24f, 0);
        m.Beam(Limb.Body, At(0, 0.27f, -0.17f), At(0, 0.24f, 0.06f), 0.22f, 0.21f, Back);
        m.Beam(Limb.Body, At(0, 0.24f, 0.02f), At(0, 0.26f, 0.22f), 0.24f, 0.23f, Back);

        m.Pivots[Limb.Head] = At(0, 0.32f, -0.16f);
        m.Box(Limb.Head, At(0, 0.42f, -0.25f), At(0.26f, 0.22f, 0.21f), px =>
        {
            if (Craft.Eye(px, 3, 3, 0x3A2250, Ink, wide: 2, tall: 2) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right) return px.Y < 3 ? cream(px) : px.Y == 5 && px.X is > 1 and < 6 ? Dark : fur(px);
            if (px.Face == Face.Near) return px.Y < 3 ? cream(px) : Math.Abs(px.X - (px.Columns - 1) / 2f) < 1 ? Dark : fur(px);
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.385f, -0.35f), At(0, 0.375f, -0.43f), 0.12f, 0.09f, cream);
        m.Box(Limb.Head, At(0, 0.41f, -0.435f), At(0.045f, 0.032f, 0.025f), Flat(Rose));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.085f, 0.5f, -0.23f), At(side * 0.165f, 0.63f, -0.21f), Vector3.UnitX, 0.14f,
                (t, s, edge) => edge < 0.02f ? Dark : MathF.Abs(s) < 0.03f && t < 0.6f ? Rose : Coat);
            m.Tuft(Limb.Head, At(side * 0.155f, 0.61f, -0.21f), At(side * 0.21f, 0.73f, -0.16f), Vector3.UnitX, 0.065f, Dark, Cream);
            m.Tuft(Limb.Head, At(side * 0.11f, 0.38f, -0.29f), At(side * 0.23f, 0.33f, -0.2f), Vector3.UnitY, 0.11f, Cream, 0xFFFFFF);
            m.Flap(Limb.Head, At(side * 0.045f, 0.38f, -0.4f), At(side * 0.21f, 0.39f, -0.36f), Vector3.UnitY, 0.05f,
                (t, s, edge) => MathF.Abs(s) < 0.008f || MathF.Abs(s) > 0.017f && t > 0.4f ? 0xFFFFFF : Paint.Empty);
        }
        // Une petite feuille sur la tête.
        m.Flap(Limb.Head, At(0, 0.53f, -0.27f), At(0.11f, 0.6f, -0.22f), Vector3.UnitZ, 0.09f, (t, s, edge) => MathF.Abs(s) < 0.01f ? 0x4F8E3C : 0x8CCB60);

        // La queue en panache, plus grosse que lui, enroulée au-dessus du dos.
        Vector3[] tail = [At(0, 0.27f, 0.2f), At(0, 0.4f, 0.42f), At(0, 0.66f, 0.46f), At(0, 0.82f, 0.28f)];
        Func<Pixel, Paint> Plume(int salt) => px =>
        {
            if (px.Face is Face.Top or Face.Bottom or Face.Left or Face.Right)
            {
                var band = (px.X + salt + Pelt.Grain(px.X, px.Y, 93, 2)) % 6;
                if (band == 0) return Dark;
                if (band == 3) return Light;
            }
            return fur(px);
        };
        m.Pivots[Limb.Tail] = tail[0];
        m.Pivots[Limb.Tail2] = tail[1];
        m.Pivots[Limb.Tail3] = tail[2];
        m.Beam(Limb.Tail, tail[0], tail[1] + At(0, 0.03f, 0.03f), 0.13f, 0.13f, Plume(0));
        m.Beam(Limb.Tail2, tail[1] - At(0, 0.03f, 0), tail[2] + At(0, 0.05f, 0), 0.22f, 0.19f, Plume(2));
        m.Beam(Limb.Tail3, tail[2], tail[3], 0.19f, 0.17f, Plume(4));
        m.Tuft(Limb.Tail3, tail[3] + At(0, 0, 0.03f), At(0, 0.78f, 0.1f), Vector3.UnitX, 0.19f, Light, Cream);
        foreach (var side in (float[])[-1, 1])
        {
            m.Tuft(Limb.Tail, tail[0] + At(side * 0.05f, 0, 0.05f), tail[1] + At(side * 0.15f, -0.01f, 0.08f), At(0, 0.8f, -0.6f), 0.15f, Coat, Light);
            m.Tuft(Limb.Tail2, tail[1] + At(side * 0.09f, 0, 0), tail[2] + At(side * 0.19f, 0.05f, 0.08f), At(0, 0.1f, -1), 0.17f, Coat, Cream);
            m.Tuft(Limb.Tail3, tail[2] + At(side * 0.08f, 0.02f, 0.03f), tail[3] + At(side * 0.17f, 0.07f, -0.01f), At(0, -0.6f, -0.8f), 0.15f, Light, Cream);
        }

        // La membrane qui sert à planer, des pattes avant aux pattes arrière.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.11f, 0.25f, 0.01f);
            m.Sheet(limb, At(side * 0.11f, 0.25f, 0), At(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.2f), new(0.14f, -0.24f), new(0.2f, -0.16f), new(0.16f, -0.02f), new(0.19f, 0.12f), new(0.23f, 0.24f), new(0.14f, 0.26f), new(0, 0.2f)],
                (p, edge) => edge < 0.022f ? Dark : p.X > 0.1f && Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 94, 9) == 0 ? new Paint(Gold, true) : p.X > 0.11f ? Light : Cream);
        }

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var z = front ? -0.15f : 0.17f;
            Stump(m, limb, At(side * 0.11f, 0.23f, z), At(side * (front ? 0.14f : 0.15f), 0, z - 0.02f), 0.065f, fur, cream, Claw);
            if (!front) Ball(m, limb, At(side * 0.13f, 0.21f, z), At(0.09f, 0.15f, 0.17f), fur);
        }

        return new(Species.EcureuilPlaneur, "Écureuil-planeur",
            "Il saute de branche en branche et plane avec ses membranes. Son panache est plus gros que lui.", 1.3f, 5.5f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.1f,
            Bob = (anim, f) => anim == Anim.Fuite ? 0.25f + MathF.Abs(MathF.Sin(f * 5)) * 0.3f : anim == Anim.Vol ? 0.5f + MathF.Sin(f * 2) * 0.08f : null,
            Moves = (limb, anim, f) =>
            {
                var gliding = anim is Anim.Vol or Anim.Fuite;
                var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
                // Repliée, la membrane pend le long des flancs ; en vol, elle se tend.
                if (wing != 0) return new(0, 0, wing * (gliding ? 0.06f + MathF.Sin(f * 7) * 0.08f : -1.25f));
                if (gliding && limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)
                    return new(limb is Limb.LegFL or Limb.LegFR ? 0.9f : -0.9f, 0, (limb is Limb.LegFL or Limb.LegBL ? -1 : 1) * 0.6f);
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k < 0) return null;
                if (gliding) return new(k == 0 ? 0.6f : 0.55f, MathF.Sin(f * 4 - k) * 0.1f);
                if (anim == Anim.Sommeil) return new(-0.12f, k == 0 ? 0.35f : 0.3f);
                var twitch = anim == Anim.Curieux ? MathF.Sin(f * 8 - k) * 0.12f : MathF.Sin(f * 2 - k * 0.8f) * 0.07f;
                return new(twitch, MathF.Sin(f * 1.4f - k * 0.7f) * 0.08f);
            },
        };
    }

    // ---------- 8. Le Papillon-vitrail ----------
    /// <summary>Un vitrail : des éclats de verre coloré, sertis de plomb sombre.</summary>
    private static Paint Stained(Vector2 p, float edge, int salt)
    {
        const int Lead = 0x241A3C;
        if (edge < 0.035f) return Lead;
        const float Size = 0.15f;
        int cx = (int)MathF.Floor(p.X / Size), cy = (int)MathF.Floor(p.Y / Size);
        float best = 9, second = 9;
        var pick = 0;
        for (var y = cy - 1; y <= cy + 1; y++)
        for (var x = cx - 1; x <= cx + 1; x++)
        {
            var seed = new Vector2(x + 0.15f + Pelt.Grain(x, y, salt, 8) * 0.1f, y + 0.15f + Pelt.Grain(x, y, salt + 1, 8) * 0.1f) * Size;
            var d = Vector2.Distance(p, seed);
            if (d < best) (second, best, pick) = (best, d, Pelt.Grain(x, y, salt + 2, 6));
            else if (d < second) second = d;
        }
        if (second - best < 0.024f) return Lead;
        // Du turquoise près du corps, puis bleu, violet, rose et or vers le bout.
        var far = p.Length() + (pick - 2.5f) * 0.045f;
        var glass = far < 0.24f ? 0x45E6D0 : far < 0.38f ? 0x4AA8FF : far < 0.52f ? 0x8C6CF4 : far < 0.66f ? 0xF06AB8 : 0xFFC24A;
        return new(best < 0.035f ? Pelt.Mix(glass, 0xFFFFFF, 0.55f) : pick % 2 == 0 ? glass : Pelt.Mix(glass, 0xFFFFFF, 0.2f), true);
    }

    private static CreatureModel PapillonVitrailModel()
    {
        const int Body = 0x3C2C62, Soft = 0x5C4890, Fluff = 0xD8CCF4, Band = 0x45E6D0, Gold = 0xFFD862, Ink = 0x17102A;
        var m = new Model();
        var fur = Craft.Fur(Body, Soft, Ink, Soft, 95, 0);
        var fluff = Craft.Fur(Soft, Fluff, Body, Fluff, 96, 0.4f);

        m.Pivots[Limb.Body] = At(0, 0.8f, 0);
        m.Box(Limb.Body, At(0, 0.8f, -0.03f), At(0.15f, 0.15f, 0.21f), fluff);
        for (var i = -1; i <= 1; i++)
            m.Tuft(Limb.Body, At(i * 0.045f, 0.86f, -0.09f), At(i * 0.09f, 0.95f, 0.04f), Vector3.UnitX, 0.09f, Soft, Fluff);
        m.Pivots[Limb.Tail] = At(0, 0.79f, 0.07f);
        Func<Pixel, Paint> Rings = px => px.Face is not (Face.Near or Face.Far) && px.X % 4 == 1 ? new Paint(Band, true) : fur(px);
        m.Beam(Limb.Tail, At(0, 0.79f, 0.06f), At(0, 0.75f, 0.3f), 0.12f, 0.12f, Rings);
        m.Beam(Limb.Tail, At(0, 0.75f, 0.28f), At(0, 0.66f, 0.48f), 0.08f, 0.08f, Rings);
        m.Box(Limb.Tail, At(0, 0.655f, 0.5f), At(0.045f, 0.045f, 0.045f), Shine(Gold));

        m.Pivots[Limb.Head] = At(0, 0.82f, -0.13f);
        m.Box(Limb.Head, At(0, 0.84f, -0.2f), At(0.17f, 0.15f, 0.14f), px =>
        {
            if (Craft.Eye(px, 1, 1, Band, Ink, true, 2, 2) is { } eye) return eye;
            if (px.Face == Face.Near && px.X is 1 or 3 && px.Y is 1 or 2) return new(px.Y == 2 ? 0xBFFFF4 : Band, true);
            return fur(px);
        });
        foreach (var side in (float[])[-1, 1])
        {
            // Deux antennes en plumes, avec une perle de lumière.
            Vector3 a = At(side * 0.045f, 0.91f, -0.23f), b = At(side * 0.14f, 1.13f, -0.34f), c = At(side * 0.25f, 1.24f, -0.33f);
            m.Beam(Limb.Head, a, b, 0.018f, 0.018f, Flat(Body));
            m.Beam(Limb.Head, b, c, 0.016f, 0.016f, Flat(Body));
            for (var i = 1; i <= 4; i++)
            {
                var at = Vector3.Lerp(a, b, i / 4.5f);
                m.Flap(Limb.Head, at, at + At(side * 0.06f, -0.005f, -0.04f), Vector3.UnitY, 0.028f, (t, s, edge) => Fluff);
            }
            m.Box(Limb.Head, c, new Vector3(0.055f), Shine(Gold));
        }

        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var z = front ? -0.09f : 0.05f;
            m.Pivots[limb] = At(side * 0.05f, 0.74f, z);
            var knee = At(side * 0.14f, 0.65f, z * 1.8f);
            m.Beam(limb, m.Pivots[limb], knee, 0.022f, 0.022f, Flat(Body));
            m.Beam(limb, knee, At(side * 0.16f, 0.5f, z * 2.2f), 0.018f, 0.018f, Flat(Ink));
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.07f, 0.85f, -0.02f);
            // L'aile avant, large et pointue, puis l'aile arrière avec sa queue.
            m.Sheet(limb, At(side * 0.07f, 0.852f, -0.02f), At(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.08f), new(0.2f, -0.3f), new(0.46f, -0.46f), new(0.72f, -0.54f), new(0.82f, -0.46f), new(0.76f, -0.28f), new(0.66f, -0.14f), new(0.68f, -0.04f), new(0.46f, 0.04f), new(0, 0.03f)],
                (p, edge) =>
                {
                    if (edge < 0.075f && edge >= 0.035f && p.Length() > 0.52f && Pelt.Grain((int)(p.X * 14), (int)(p.Y * 14), 97, 2) == 0) return new(0xFFFFFF, true);
                    return Stained(p, edge, 98);
                });
            m.Sheet(limb, At(side * 0.07f, 0.845f, -0.01f), At(side, 0, 0), Vector3.UnitZ,
                [new(0, 0), new(0.4f, 0.04f), new(0.56f, 0.18f), new(0.5f, 0.34f), new(0.38f, 0.4f), new(0.42f, 0.58f), new(0.33f, 0.62f), new(0.26f, 0.44f), new(0.12f, 0.36f), new(0, 0.12f)],
                (p, edge) => Vector2.Distance(p, new(0.34f, 0.23f)) is var d && d < 0.045f ? new Paint(Gold, true) : d < 0.085f ? 0x241A3C : Stained(p, edge, 101));
        }

        return new(Species.PapillonVitrail, "Papillon-vitrail",
            "Ses ailes sont des vitraux qui éclairent doucement le sous-bois.", 1f, 4f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.5f,
            Bob = (anim, f) => anim == Anim.Sommeil ? null : 0.12f + MathF.Sin(f * (anim == Anim.Fuite ? 9 : 4.5f)) * 0.07f + MathF.Sin(f * 1.3f) * 0.08f,
            Moves = (limb, anim, f) =>
            {
                var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
                if (wing != 0)
                    return anim switch
                    {
                        // Endormi, il referme ses ailes au-dessus de lui.
                        Anim.Sommeil => new(0, 0, wing * 1.42f),
                        _ => new(0, 0, wing * (0.5f + MathF.Sin(f * (anim == Anim.Fuite ? 14 : anim == Anim.Curieux ? 4 : 7)) * 0.65f)),
                    };
                if (limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)
                    return anim == Anim.Sommeil ? default(LimbPose) : new(MathF.Sin(f * 2.3f + (int)limb) * 0.15f, 0);
                if (limb == Limb.Tail) return new(MathF.Sin(f * 2.2f) * 0.12f, 0);
                return null;
            },
        };
    }
}
