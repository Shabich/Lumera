using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Jungle : panthère, paresseux, grenouille.</summary>
public static partial class Creatures
{
    private static CreatureModel[] RainforestBeasts() => [PanthereLianeModel(), ParesseuxJardinModel(), GrenouilleClocheModel(), ToucanLanterneModel(), SerpentPlumesModel(), GorilleMousseModel()];

    /// <summary>Une liane : des brins qui suivent les points donnés, avec une feuille à chaque nœud.</summary>
    private static void Vine(Model m, Limb limb, float thick, params Vector3[] points)
    {
        for (var i = 0; i + 1 < points.Length; i++)
        {
            m.Beam(limb, points[i], points[i + 1], thick, thick, Craft.Fur(0x4F9A3A, 0x7FC452, 0x2F6A2A, 0x4F9A3A, 140, 0));
            var way = Vector3.Normalize(points[i + 1] - points[i]);
            var side = Vector3.Cross(way, Vector3.UnitY);
            side = side.LengthSquared() < 0.01f ? Vector3.UnitX : Vector3.Normalize(side);
            if (i % 2 == 1) side = -side;
            Leaf(m, limb, points[i + 1], points[i + 1] + side * 0.09f + At(0, 0.045f, 0.03f), 0.075f, way);
        }
    }

    private static void Leaf(Model m, Limb limb, Vector3 root, Vector3 tip, float width, Vector3 across) =>
        m.Flap(limb, root, tip, across, width, (t, s, edge) => MathF.Abs(s) < 0.01f ? 0x3C7A2E : edge < 0.016f ? 0x5EA83E : 0x8CD45C);

    // ---------- 9. La Panthère-liane ----------
    private static Rig VinePantherRig => new(new(-0.34f, 0.66f), new(-0.26f, 0.38f), new(-0.36f, 0.13f), new(0.34f, 0.68f), new(0.2f, 0.42f), new(0.46f, 0.23f), 1.1f);

    private static CreatureModel PanthereLianeModel()
    {
        const int Coat = 0x1F3B48, Light = 0x2F5A66, Dark = 0x12242E, Belly = 0x8FC4B0, Glow = 0x5CFFB0, Eye = 0xFFD83A,
            Ink = 0x061014, Claw = 0xDCEFE0, Rose = 0xD88AA0, Pink = 0xFF7AAE;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Belly, 111, 0.18f);
        var muzzle = Craft.Fur(Belly, 0xB8E0CC, 0x6FA494, Belly, 112, 0);
        // Des rosettes qui luisent : un anneau de points autour d'un cœur sombre.
        Func<Pixel, Paint> Rosettes(int salt) => px =>
        {
            if (px.Face is Face.Left or Face.Right or Face.Top)
            {
                int x = px.X + salt + (int)px.Face * 3, row = px.Y / 5, column = (x + row % 2 * 3) / 6;
                int u = (x + row % 2 * 3) % 6, v = px.Y % 5;
                if (Pelt.Grain(column, row, 113, 4) != 0)
                {
                    var ring = u is >= 1 and <= 3 && v is >= 1 and <= 3 && (u != 2 || v != 2) && !(u == 3 && v == 1);
                    if (ring) return new(Glow, true);
                    if (u == 2 && v == 2) return Dark;
                }
            }
            return fur(px);
        };

        m.Pivots[Limb.Body] = At(0, 0.68f, 0);
        m.Beam(Limb.Body, At(0, 0.71f, -0.48f), At(0, 0.69f, -0.1f), 0.36f, 0.4f, Rosettes(0));
        m.Beam(Limb.Body, At(0, 0.68f, -0.14f), At(0, 0.69f, 0.22f), 0.28f, 0.29f, Rosettes(7));
        m.Beam(Limb.Body, At(0, 0.69f, 0.18f), At(0, 0.71f, 0.48f), 0.33f, 0.35f, Rosettes(13));
        Ball(m, Limb.Body, At(0, 0.8f, -0.32f), At(0.32f, 0.25f, 0.32f), Rosettes(3));
        // La liane qui s'enroule autour du corps, et ses fleurs.
        Vine(m, Limb.Body, 0.035f, At(-0.19f, 0.6f, -0.42f), At(-0.13f, 0.93f, -0.3f), At(0.13f, 0.93f, -0.19f), At(0.19f, 0.66f, -0.08f), At(0.04f, 0.53f, 0.01f),
            At(-0.16f, 0.66f, 0.08f), At(-0.09f, 0.84f, 0.18f), At(0.12f, 0.86f, 0.28f), At(0.18f, 0.66f, 0.38f));
        foreach (var (x, y, z) in ((float, float, float)[])[(-0.12f, 0.95f, -0.3f), (0.2f, 0.68f, -0.07f), (0.1f, 0.89f, 0.28f)])
            Blossom(m, Limb.Body, At(x, y, z), At(x, y - 0.65f, 0), 0.075f, Pink, 0xFFC2DA, 0xFFF08A, z * 11);

        m.Pivots[Limb.Head] = At(0, 0.76f, -0.45f);
        m.Beam(Limb.Head, At(0, 0.72f, -0.4f), At(0, 0.88f, -0.62f), 0.22f, 0.22f, Rosettes(5));
        m.Box(Limb.Head, At(0, 0.93f, -0.72f), At(0.32f, 0.25f, 0.27f), px =>
        {
            if (Craft.Eye(px, 4, 4, Eye, Ink, true, 2, 2) is { } eye) return eye;
            if (px.Face == Face.Near)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (x is 1 or 2 && px.Y is 4 or 5) return x == 2 && px.Y == 4 ? Ink : new Paint(Eye, true);
                if (x is 0 or 1 or 2 && px.Y == 6 || x == 3 && px.Y == 4) return Ink;
                if (x == px.Columns / 2 - 1 && px.Y >= 5) return new(Glow, true);
            }
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.885f, -0.84f), At(0, 0.875f, -0.95f), 0.18f, 0.11f, muzzle);
        m.Box(Limb.Head, At(0, 0.925f, -0.95f), At(0.07f, 0.045f, 0.03f), Flat(Ink));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.11f, 1.03f, -0.68f), At(side * 0.19f, 1.17f, -0.65f), Vector3.UnitX, 0.14f,
                (t, s, edge) => edge < 0.025f ? Dark : t < 0.6f && MathF.Abs(s) < 0.035f ? Rose : Coat);
            m.Tuft(Limb.Head, At(side * 0.15f, 0.9f, -0.66f), At(side * 0.26f, 0.83f, -0.55f), Vector3.UnitY, 0.13f, Coat, Light);
            m.Flap(Limb.Head, At(side * 0.07f, 0.87f, -0.92f), At(side * 0.27f, 0.85f, -0.86f), Vector3.UnitY, 0.045f,
                (t, s, edge) => MathF.Abs(s) < 0.008f || MathF.Abs(s) > 0.015f && t > 0.45f ? 0xD8FFE8 : Paint.Empty);
        }

        // Deux longues lianes partent des épaules et flottent comme des fouets.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.13f, 0.84f, -0.34f);
            Vector3[] whip = [m.Pivots[limb], At(side * 0.33f, 1.08f, -0.3f), At(side * 0.46f, 1.14f, -0.08f), At(side * 0.52f, 1.02f, 0.16f), At(side * 0.55f, 0.95f, 0.38f)];
            Vine(m, limb, 0.028f, whip);
            Leaf(m, limb, whip[^1], whip[^1] + At(side * 0.03f, -0.02f, 0.2f), 0.13f, Vector3.UnitX);
            m.Box(limb, whip[^1], new Vector3(0.05f), Shine(Glow));
        }

        // La longue queue, quatre tronçons, terminée par un bouton de fleur et ses feuilles.
        Vector3[] tail = [At(0, 0.73f, 0.45f), At(0, 0.62f, 0.72f), At(0, 0.55f, 0.99f), At(0, 0.65f, 1.23f), At(0, 0.9f, 1.34f)];
        Limb[] joints = [Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4];
        for (var i = 0; i < 4; i++)
        {
            m.Pivots[joints[i]] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var thick = 0.12f - i * 0.016f;
            m.Beam(joints[i], tail[i] - d * 0.02f, tail[i + 1] + d * 0.02f, thick, thick, Rosettes(17 + i * 5));
        }
        foreach (var (x, z) in ((float, float)[])[(-0.15f, 0), (0.15f, 0), (0, -0.15f), (0, 0.13f)])
            Leaf(m, Limb.Tail4, tail[4], tail[4] + At(x, 0.11f, z), 0.12f, At(z, 0, -x));
        m.Box(Limb.Tail4, tail[4] + At(0, 0.1f, 0), At(0.085f, 0.13f, 0.085f), px => new Paint(px.Y > px.Rows / 2 ? 0xFFB0D0 : Pink, true));

        FurLegs(m, VinePantherRig, 0.13f, 0.17f, 0.85f, new(Rosettes(23), fur, fur, Claw));
        return new(Species.PanthereLiane, "Panthère-liane",
            "Elle se coule entre les troncs sans un bruit. Des lianes fleuries vivent sur elle.", 1.2f, 6.8f, m.Pivots)
        {
            Triangles = m.Tris, Legs = VinePantherRig, SleepLift = -0.44f,
            Moves = (limb, anim, f) =>
            {
                if (limb is Limb.ArmL or Limb.ArmR)
                {
                    var side = limb == Limb.ArmL ? -1f : 1f;
                    return anim == Anim.Sommeil ? new(0, 0, side * -0.5f)
                        : new(MathF.Sin(f * 1.6f + side) * 0.1f, MathF.Sin(f * 1.1f + side * 2) * 0.16f, side * MathF.Sin(f * (anim == Anim.Curieux ? 4 : 1.9f)) * 0.16f);
                }
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, Limb.Tail4 => 3, _ => -1 };
                if (k < 0) return null;
                if (anim == Anim.Sommeil) return new(k == 0 ? -0.1f : -0.12f, 0.62f);
                if (anim == Anim.Fuite) return new(MathF.Sin(f * 8 - k) * 0.08f - (k == 0 ? 0.2f : 0.1f), 0);
                return new(MathF.Sin(f * 1.3f - k) * 0.05f, MathF.Sin(f * (anim == Anim.Curieux ? 4 : 1.8f) - k * 0.9f) * 0.2f);
            },
        };
    }

    // ---------- 10. Le Paresseux-jardin : tant il est lent que des plantes poussent sur son dos ----------
    /// <summary>Cinq paresseux : un couple d'oiseaux, un oiseau seul, ou seulement le nid ; les couleurs changent.</summary>
    private static readonly int[][] Nesters = [[0x6AB8FF, 0xFF8AB4], [0xFF5A4A, 0xFFD23C], [0x6AB8FF], [0xFFD23C], []];

    private static CreatureModel ParesseuxJardinModel(int look = 0)
    {
        const int Coat = 0x8F7A5C, Light = 0xB09A74, Dark = 0x6A573E, Face_ = 0xF0E2C4, Mask = 0x4A3424, Ink = 0x1A100A,
            Moss = 0x6BAA48, Sprig = 0x9AD464, Claw = 0xE8D8B0, Wood = 0x7A5434, Blue = 0x6AB8FF, Pink = 0xFF8AB4, White = 0xFFF8F0;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Light, 121, 0.2f);
        var face = Craft.Fur(Face_, 0xFFF4DC, 0xDCC8A4, Face_, 122, 0);
        // Sur le dos, le pelage verdit : la mousse a pris.
        Paint Mossy(Pixel px)
        {
            var high = px.Face == Face.Top || px.Face is Face.Left or Face.Right or Face.Far && px.Y > px.Rows * 0.55f + Pelt.Grain(px.X, 1, 123, 4) - 2;
            if (high && px.Face != Face.Bottom) return Pelt.Grain(px.X / 2, px.Y / 2, 124, 5) switch { 0 => Sprig, 1 => 0x4E8A36, _ => Moss };
            return fur(px);
        }

        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        Ball(m, Limb.Body, At(0, 0.56f, 0.14f), At(0.66f, 0.58f, 0.66f), Mossy);
        m.Beam(Limb.Body, At(0, 0.54f, 0.08f), At(0, 0.66f, -0.3f), 0.48f, 0.44f, Mossy);
        // Des mèches de poils qui pendent.
        for (var i = 0; i < 5; i++)
        foreach (var side in (float[])[-1, 1])
            m.Tuft(Limb.Body, At(side * 0.3f, 0.5f, -0.1f + i * 0.11f), At(side * 0.39f, 0.26f - (i & 1) * 0.05f, -0.06f + i * 0.12f), Vector3.UnitZ, 0.13f, Coat, Light);

        // Sur le dos, un nid de brindilles avec ses œufs, parmi les fougères et les fleurs.
        var nest = At(0, 0.87f, 0.18f);
        m.Box(Limb.Body, nest, At(0.3f, 0.05f, 0.3f), px => Pelt.Grain(px.X, px.Y, 125, 3) == 0 ? 0xC8A860 : 0xA88848);
        for (var layer = 0; layer < 3; layer++)
        for (var i = 0; i < 10; i++)
        {
            var turn = i * 0.628f + layer * 0.31f;
            var radius = 0.17f + layer * 0.012f;
            Vector3 from = nest + At(MathF.Cos(turn) * radius, 0.02f + layer * 0.028f, MathF.Sin(turn) * radius);
            Vector3 to = nest + At(MathF.Cos(turn + 0.8f) * radius, 0.035f + layer * 0.028f, MathF.Sin(turn + 0.8f) * radius);
            m.Beam(Limb.Body, from, to, 0.028f, 0.028f, Flat((i + layer) % 3 == 0 ? 0x5A3C24 : (i + layer) % 3 == 1 ? Wood : 0x9A7040));
        }
        foreach (var (x, z) in ((float, float)[])[(-0.055f, -0.02f), (0.055f, -0.03f), (0.005f, 0.065f)])
        {
            Paint Shell(Pixel px) => Pelt.Grain(px.X + (int)px.Face * 3, px.Y, 126, 6) == 0 ? 0x6FD8C8 : 0xF4F8EC;
            Ball(m, Limb.Body, nest + At(x, 0.075f, z), At(0.09f, 0.115f, 0.09f), Shell);
        }
        foreach (var (x, y, z) in ((float, float, float)[])[(-0.2f, 0.8f, -0.06f), (-0.16f, 0.76f, 0.44f), (0.2f, 0.79f, -0.04f)])
        {
            var root = At(x, y, z);
            for (var i = 0; i < 5; i++)
            {
                var way = At(MathF.Cos(i * 1.257f + x * 9) * 0.14f, 0.11f, MathF.Sin(i * 1.257f + x * 9) * 0.14f);
                Leaf(m, Limb.Body, root, root + way, 0.065f, At(-way.Z, 0, way.X));
            }
        }
        foreach (var (x, y, z, color) in ((float, float, float, int)[])[(0.25f, 0.86f, 0.36f, Blue), (-0.27f, 0.85f, 0.14f, White), (0.04f, 0.87f, -0.07f, Pink)])
        {
            m.Beam(Limb.Body, At(x, y - 0.1f, z), At(x, y, z), 0.014f, 0.014f, Flat(Moss));
            Blossom(m, Limb.Body, At(x, y, z), At(x * 0.5f, 1, -0.2f), 0.058f, color, 0xFFFFFF, 0xFFE860, x * 30);
        }
        Mushroom(m, Limb.Body, At(-0.3f, 0.66f, 0.3f), At(-1, 0.5f, 0.3f), 0.06f, 0.11f, 0xE07A38, 0xFFF0D0);

        m.Pivots[Limb.Head] = At(0, 0.68f, -0.3f);
        m.Box(Limb.Head, At(0, 0.72f, -0.46f), At(0.38f, 0.32f, 0.3f), fur);
        m.Box(Limb.Head, At(0, 0.72f, -0.46f), At(0.32f, 0.38f, 0.24f), fur);
        // Le visage : un masque clair et deux bandes sombres autour de petits yeux mi-clos.
        m.Box(Limb.Head, At(0, 0.705f, -0.615f), At(0.3f, 0.24f, 0.02f), px =>
        {
            if (px.Face != Face.Near) return Face_;
            var x = Math.Min(px.X, px.Columns - 1 - px.X);
            if (px.Y == 4 && x == 2) return Ink;
            if (px.Y == 5 && x is >= 1 and <= 3) return Mask;
            if (px.Y is 3 or 4 && x is >= 0 and <= 3 || px.Y == 2 && x is >= 0 and <= 1) return Mask;
            if (x == 0 && px.Y is 0 or 7) return Coat;
            return face(px);
        });
        m.Box(Limb.Head, At(0, 0.665f, -0.645f), At(0.1f, 0.085f, 0.05f), face);
        m.Box(Limb.Head, At(0, 0.695f, -0.675f), At(0.062f, 0.036f, 0.02f), Flat(Ink));
        m.Box(Limb.Head, At(0, 0.643f, -0.673f), At(0.055f, 0.012f, 0.008f), Flat(Mask));
        for (var i = -2; i <= 2; i++)
            m.Tuft(Limb.Head, At(i * 0.06f, 0.89f, -0.5f), At(i * 0.09f, 0.98f, -0.36f), Vector3.UnitX, 0.1f, Coat, Light);
        Blossom(m, Limb.Head, At(0.14f, 0.91f, -0.52f), At(0.5f, 1, -0.7f), 0.07f, Pink, 0xFFC8DC, 0xFFE860);

        // Les oiseaux du nid, perchés sur le bord et tournés l'un vers l'autre.
        var birds = Nesters[look];
        for (var i = 0; i < birds.Length; i++)
        {
            var (limb, side) = i == 0 ? (Limb.Tail, -1f) : (Limb.WingL, 1f);
            var color = birds[i];
            var perch = nest + At(side * 0.19f, 0.09f, i == 0 ? -0.06f : 0.07f);
            m.Pivots[limb] = perch;
            m.Box(limb, perch + At(0, 0.055f, 0), At(0.11f, 0.095f, 0.085f), px => px.Face == Face.Bottom ? White : color);
            // Le ventre clair, du côté du nid.
            m.Box(limb, perch + At(-side * 0.045f, 0.04f, 0), At(0.035f, 0.065f, 0.065f), Flat(White));
            var head = perch + At(-side * 0.035f, 0.135f, 0);
            m.Box(limb, head, At(0.075f, 0.072f, 0.07f), px => px.Face is Face.Near or Face.Far && px.Y == 1 && px.X == 1 ? Ink : color);
            m.Box(limb, head + At(-side * 0.052f, -0.008f, 0), At(0.035f, 0.022f, 0.025f), Flat(0xFF9820));
            m.Beam(limb, perch + At(side * 0.05f, 0.06f, 0), perch + At(side * 0.13f, 0.1f, 0), 0.035f, 0.035f, Flat(color));
        }
        if (!m.Pivots.ContainsKey(Limb.Tail)) m.Pivots[Limb.Tail] = nest;

        // De très longs bras devant, des jambes courtes derrière, trois grandes griffes partout.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var top = front ? At(side * 0.28f, 0.6f, -0.2f) : At(side * 0.24f, 0.4f, 0.34f);
            var elbow = front ? At(side * 0.43f, 0.34f, -0.22f) : At(side * 0.34f, 0.22f, 0.36f);
            var hand = front ? At(side * 0.4f, 0.06f, -0.48f) : At(side * 0.34f, 0.06f, 0.28f);
            m.Pivots[limb] = top;
            m.Beam(limb, top, elbow, 0.15f, 0.15f, fur);
            m.Beam(limb, elbow, hand, 0.125f, 0.125f, fur);
            for (var toe = -1; toe <= 1; toe++)
            {
                Vector3 root = hand + At(toe * 0.04f, 0, -0.03f), bend = root + At(toe * 0.012f, 0.005f, -0.09f);
                m.Beam(limb, root, bend, 0.03f, 0.03f, Flat(Claw));
                m.Beam(limb, bend, bend + At(0, -0.045f, -0.045f), 0.022f, 0.022f, Flat(0xC8B488));
            }
        }

        return new(Species.ParesseuxJardin, "Paresseux-jardin",
            "Il bouge si peu qu'on a fait un nid sur son dos, parmi la mousse et les fleurs.", 0.25f, 0.9f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.2f,
            Bob = (anim, f) => anim is Anim.Marche or Anim.Fuite ? MathF.Abs(MathF.Sin(f * 2)) * 0.035f : null,
            Moves = (limb, anim, f) =>
            {
                if (limb is Limb.Tail or Limb.WingL)
                    // Les oiseaux sautillent et regardent de côté, chacun à son rythme.
                    return anim == Anim.Sommeil ? default(LimbPose)
                        : new(0, MathF.Sin(f * (limb == Limb.Tail ? 0.8f : 1.1f)) * 0.5f, MathF.Max(0, MathF.Sin(f * (limb == Limb.Tail ? 4 : 3.3f))) * 0.15f);
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.45f, 0.2f),
                        Anim.Curieux => new(0, MathF.Sin(f * 0.6f) * 0.3f, MathF.Sin(f * 0.9f) * 0.3f),
                        _ => new(MathF.Sin(f * 0.5f) * 0.05f, MathF.Sin(f * 0.3f) * 0.4f),
                    };
                if (limb is not (Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)) return null;
                var front = limb is Limb.LegFL or Limb.LegFR;
                var side = limb is Limb.LegFL or Limb.LegBL ? -1f : 1f;
                if (anim == Anim.Sommeil) return new(front ? 0.35f : 0.2f, 0, side * (front ? 0.5f : 0.35f));
                if (anim is not (Anim.Marche or Anim.Fuite)) return default(LimbPose);
                // Des gestes très lents, en diagonale.
                var swing = MathF.Sin(f * 2 + (limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI));
                return new(swing * (front ? 0.28f : 0.35f), 0);
            },
        };
    }

    // ---------- 11. La Grenouille-cloche : sa gorge est une cloche de verre qui sonne ----------
    private static CreatureModel GrenouilleClocheModel()
    {
        const int Skin = 0x2FBF9A, Light = 0x6AE0B0, Dark = 0x1C8A78, Belly = 0xE8F8C8, Spot = 0x1A5C68, Orange = 0xFF9A3C,
            Gold = 0xFFD24A, Bright = 0xFFF2A8, Bronze = 0xB87820, Ink = 0x0A1C18, Violet = 0xA878F0;
        var m = new Model();
        Func<Pixel, Paint> Hide(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Belly;
            if (px.Face is Face.Left or Face.Right or Face.Near && px.Y < 2) return Belly;
            var cell = Pelt.Grain((px.X + salt) / 3 + (int)px.Face * 9, px.Y / 3, 131, 7);
            if (cell == 0 && !((px.X + salt) % 3 == 2 && px.Y % 3 == 0)) return Spot;
            if (px.Face == Face.Top && Pelt.Grain(px.X, px.Y, 132 + salt, 23) == 0) return new(Bright, true);
            return Pelt.Grain(px.X, px.Y, 133 + salt, 6) == 0 ? Light : cell == 1 ? Dark : Skin;
        };
        var skin = Hide(0);

        m.Pivots[Limb.Body] = At(0, 0.36f, 0);
        m.Beam(Limb.Body, At(0, 0.44f, -0.2f), At(0, 0.3f, 0.34f), 0.52f, 0.32f, Hide(1));
        Ball(m, Limb.Body, At(0, 0.37f, 0.08f), At(0.6f, 0.34f, 0.46f), Hide(2));
        // Deux crêtes dorées le long du dos.
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Body, At(side * 0.19f, 0.6f, -0.16f), At(side * 0.16f, 0.46f, 0.34f), 0.035f, 0.035f, Flat(Gold));

        m.Pivots[Limb.Head] = At(0, 0.48f, -0.16f);
        m.Box(Limb.Head, At(0, 0.57f, -0.32f), At(0.52f, 0.2f, 0.34f), Hide(3));
        m.Box(Limb.Head, At(0, 0.555f, -0.5f), At(0.4f, 0.13f, 0.08f), Hide(4));
        // La large bouche.
        m.Box(Limb.Head, At(0, 0.515f, -0.33f), At(0.53f, 0.022f, 0.35f), Flat(Spot));
        m.Box(Limb.Head, At(0, 0.515f, -0.505f), At(0.41f, 0.022f, 0.082f), Flat(Spot));
        foreach (var side in (float[])[-1, 1])
        {
            // Les yeux sur des bosses, petits, sous une paupière.
            m.Box(Limb.Head, At(side * 0.18f, 0.71f, -0.32f), At(0.15f, 0.12f, 0.16f), Hide(5));
            m.Box(Limb.Head, At(side * 0.18f, 0.705f, -0.405f), At(0.09f, 0.07f, 0.02f), px =>
                px.Y == px.Rows - 1 ? Dark : px.X == 1 ? Ink : new Paint(Orange, true));
            m.Box(Limb.Head, At(side * 0.258f, 0.705f, -0.33f), At(0.012f, 0.07f, 0.09f), px => px.Y == px.Rows - 1 ? Dark : px.X == 1 ? Ink : new Paint(Orange, true));
            m.Box(Limb.Head, At(side * 0.05f, 0.605f, -0.543f), At(0.025f, 0.02f, 0.01f), Flat(Ink));
        }
        // Une campanule pousse sur sa tête.
        Vector3 a = At(0.04f, 0.66f, -0.26f), b = At(0.08f, 0.9f, -0.24f), c = At(0.0f, 0.97f, -0.34f);
        m.Beam(Limb.Head, a, b, 0.022f, 0.022f, Flat(0x4F9A3A));
        m.Beam(Limb.Head, b, c, 0.018f, 0.018f, Flat(0x4F9A3A));
        m.Box(Limb.Head, c + At(0, -0.035f, 0), At(0.07f, 0.07f, 0.07f), Flat(Violet));
        m.Box(Limb.Head, c + At(0, -0.085f, 0), At(0.11f, 0.035f, 0.11f), px => new Paint(px.Face == Face.Bottom ? Bright : 0xC8A0FF, px.Face == Face.Bottom));
        Leaf(m, Limb.Head, a + At(0, 0.04f, 0), a + At(-0.16f, 0.13f, 0.03f), 0.08f, Vector3.UnitZ);

        // La gorge-cloche : du verre doré, qui se balance avec son battant.
        m.Pivots[Limb.Tail] = At(0, 0.5f, -0.45f);
        Func<Pixel, Paint> Glass(int salt) => px =>
        {
            if (px.Face is Face.Top) return new(Gold, true);
            if (px.Y == 0) return new(Orange, true);
            if (px.X == 1 && px.Y > 1) return new(0xFFFFFF, true);
            if (px.Y == px.Rows / 2 && (px.X + salt) % 3 == 0) return new(Orange, true);
            return new(px.Y < px.Rows / 2 ? Gold : Bright, true);
        };
        m.Box(Limb.Tail, At(0, 0.46f, -0.52f), At(0.09f, 0.06f, 0.09f), Flat(Bronze));
        m.Box(Limb.Tail, At(0, 0.385f, -0.52f), At(0.19f, 0.1f, 0.17f), Glass(0));
        m.Box(Limb.Tail, At(0, 0.29f, -0.52f), At(0.25f, 0.1f, 0.22f), Glass(1));
        m.Box(Limb.Tail, At(0, 0.215f, -0.52f), At(0.33f, 0.055f, 0.28f), px => new Paint(px.Face == Face.Bottom ? Bronze : (px.X % 3 == 0 ? Bright : Bronze), px.Face != Face.Bottom));
        m.Beam(Limb.Tail, At(0, 0.2f, -0.52f), At(0, 0.13f, -0.52f), 0.02f, 0.02f, Flat(Bronze));
        m.Box(Limb.Tail, At(0, 0.115f, -0.52f), At(0.065f, 0.065f, 0.065f), Shine(Orange));

        // Des pattes avant courtes aux doigts ronds, et les grandes cuisses repliées.
        void Toes(Limb limb, Vector3 from, float side, float length)
        {
            for (var toe = -1; toe <= 1; toe++)
            {
                var tip = from + At((side * 0.4f + toe * 0.5f) * length, -0.012f, -length);
                m.Beam(limb, from, tip, 0.028f, 0.022f, Flat(Orange));
                m.Box(limb, tip, At(0.048f, 0.028f, 0.048f), Flat(Orange));
            }
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            Vector3 top = At(side * 0.25f, 0.4f, -0.16f), elbow = At(side * 0.38f, 0.21f, -0.14f), hand = At(side * 0.36f, 0.035f, -0.3f);
            m.Pivots[limb] = top;
            m.Beam(limb, top, elbow, 0.11f, 0.11f, skin);
            m.Beam(limb, elbow, hand, 0.085f, 0.085f, skin);
            Toes(limb, hand, side, 0.11f);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            Vector3 hip = At(side * 0.25f, 0.3f, 0.3f), knee = At(side * 0.46f, 0.4f, 0.02f), ankle = At(side * 0.46f, 0.08f, 0.34f), foot = At(side * 0.46f, 0.035f, 0.1f);
            m.Pivots[limb] = hip;
            m.Beam(limb, hip, knee, 0.17f, 0.17f, Hide(6));
            m.Beam(limb, knee, ankle, 0.105f, 0.105f, Hide(7));
            m.Beam(limb, ankle, foot, 0.085f, 0.06f, Hide(8));
            Toes(limb, foot, side, 0.15f);
        }

        return new(Species.GrenouilleCloche, "Grenouille-cloche",
            "Quand sa gorge de verre se balance, toute la jungle entend sonner.", 0.8f, 3.6f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.04f,
            Bob = (anim, f) => anim == Anim.Marche ? MathF.Max(0, MathF.Sin(f * 4)) * 0.22f : anim == Anim.Fuite ? MathF.Max(0, MathF.Sin(f * 7)) * 0.42f : null,
            Moves = (limb, anim, f) =>
            {
                if (limb == Limb.Tail)
                    return anim == Anim.Sommeil ? default(LimbPose) : new(MathF.Sin(f * (anim == Anim.Curieux ? 7 : 2.5f)) * (anim == Anim.Curieux ? 0.45f : 0.14f), 0);
                if (limb == Limb.Head)
                    return anim switch { Anim.Sommeil => new(-0.08f, 0), Anim.Curieux => new(0.16f + MathF.Sin(f * 3.5f) * 0.05f, 0), _ => new(MathF.Sin(f * 2) * 0.025f, MathF.Sin(f * 0.5f) * 0.12f) };
                var jump = anim == Anim.Marche ? MathF.Max(0, MathF.Sin(f * 4)) : anim == Anim.Fuite ? MathF.Max(0, MathF.Sin(f * 7)) : 0;
                return limb switch
                {
                    // En sautant, les pattes arrière se détendent.
                    Limb.LegBL or Limb.LegBR => new(-jump * 0.8f, 0),
                    Limb.LegFL or Limb.LegFR => new(jump * 0.5f, 0),
                    _ => null,
                };
            },
        };
    }
}
