using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Prés et forêts.</summary>
public static partial class Creatures
{
    private static CreatureModel[] MeadowBeasts() => [MousseronModel(), RenardBraiseModel(), HibouEcorceModel(), LievrePissenlitModel(), OursRucheModel(), CerfCerisierModel(), EcureuilPlaneurModel(), PapillonVitrailModel()];

    // ---------- 1. Le Mousseron : un hérisson qui porte une petite forêt sur le dos ----------
    private static CreatureModel MousseronModel()
    {
        const int Bark = 0x6B4A36, Dark = 0x47301F, Tip = 0xE8D2A4, Skin = 0xD9B48E, Cream = 0xF3E2C2, Rose = 0xD98C86,
            Moss = 0x5E9E4A, Sprig = 0x93CF62, Ink = 0x1C1210, Red = 0xD8473C, Dot = 0xFFF4DC, Blue = 0x5FD8F0, Amber = 0xF0A63C;
        var m = new Model();
        var skin = Craft.Fur(Skin, Cream, 0xC29A74, Cream, 31);
        // Le dos : des piquants peints, et des coussins de mousse par endroits.
        Paint Back(Pixel px)
        {
            if (px.Face == Face.Bottom) return Cream;
            if (px.Face is Face.Left or Face.Right && px.Y < 3) return skin(px);
            if (Pelt.Grain(px.X / 3 + (int)px.Face * 11, px.Y / 3, 33, 6) == 0) return Pelt.Grain(px.X, px.Y, 34, 3) == 0 ? Sprig : Moss;
            var strand = Pelt.Grain((px.X + px.Y) / 3, px.X - px.Y + (int)px.Face * 40, 36, 7);
            return strand == 0 ? Tip : strand <= 3 ? Bark : Dark;
        }

        m.Pivots[Limb.Body] = At(0, 0.28f, 0);
        var center = At(0, 0.29f, 0.07f);
        var half = At(0.29f, 0.21f, 0.34f);
        Ball(m, Limb.Body, center, half * 2, Back);
        m.Box(Limb.Body, center + At(0, 0.05f, 0), At(0.48f, 0.38f, 0.56f), Back);
        // Des rangées de piquants couchés vers l'arrière, tout autour du dos.
        for (var row = 0; row < 6; row++)
        for (var k = -4; k <= 4; k++)
        {
            var z = -0.62f + row * 0.29f + (k & 1) * 0.09f;
            var angle = k * 0.34f;
            var ring = MathF.Sqrt(MathF.Max(0.05f, 1 - z * z));
            var normal = At(MathF.Sin(angle) * ring, MathF.Cos(angle) * ring, z);
            var root = center + normal * half * 0.9f;
            var way = Vector3.Normalize(normal + At(0, 0.15f, 0.75f));
            var tip = root + way * (0.19f + Pelt.Grain(row, k, 35, 3) * 0.025f);
            // Deux lames croisées : le piquant se voit de partout.
            var across = At(MathF.Cos(angle), -MathF.Sin(angle), 0);
            m.Tuft(Limb.Body, root, tip, across, 0.08f, Bark, Tip);
            m.Flap(Limb.Body, root, tip, Vector3.Cross(way, across), 0.045f, (t, s, edge) => t > 0.6f ? Tip : Dark);
        }
        // La petite forêt : grands chapeaux rouges, champignons bleus qui luisent, jeunes pousses.
        Mushroom(m, Limb.Body, At(0.02f, 0.46f, 0.1f), At(0.05f, 1, 0.08f), 0.17f, 0.23f, Red, Dot);
        Mushroom(m, Limb.Body, At(-0.14f, 0.43f, 0.22f), At(-0.5f, 1, 0.25f), 0.11f, 0.15f, Red, Dot);
        Mushroom(m, Limb.Body, At(0.17f, 0.42f, 0.0f), At(0.7f, 1, -0.1f), 0.09f, 0.12f, Amber, Dot);
        Mushroom(m, Limb.Body, At(0.12f, 0.41f, 0.28f), At(0.45f, 1, 0.55f), 0.1f, 0.085f, Blue, 0xE8FFFF, true);
        Mushroom(m, Limb.Body, At(0.18f, 0.38f, 0.23f), At(0.9f, 0.8f, 0.3f), 0.07f, 0.065f, Blue, 0xE8FFFF, true);
        Mushroom(m, Limb.Body, At(-0.18f, 0.41f, -0.04f), At(-0.8f, 1, -0.2f), 0.08f, 0.075f, Blue, 0xE8FFFF, true);
        foreach (var (x, z, lean) in ((float, float, float)[])[(-0.07f, -0.08f, -0.3f), (0.1f, -0.1f, 0.35f), (-0.03f, 0.34f, -0.1f)])
        {
            var root = At(x, 0.45f, z);
            var tip = root + At(lean * 0.12f, 0.14f, 0.02f);
            m.Beam(Limb.Body, root, tip, 0.016f, 0.016f, Flat(Moss));
            foreach (var side in (float[])[-1, 1])
                m.Flap(Limb.Body, tip, tip + At(side * 0.09f, 0.035f, 0), Vector3.UnitZ, 0.055f, (t, s, edge) => MathF.Abs(s) < 0.012f ? Moss : Sprig);
        }

        m.Pivots[Limb.Head] = At(0, 0.26f, -0.22f);
        m.Box(Limb.Head, At(0, 0.27f, -0.34f), At(0.29f, 0.25f, 0.18f), px =>
        {
            if (Craft.Eye(px, 3, 4, 0x4A2E1C, Dark, wide: 2, tall: 2) is { } eye) return eye;
            if (px.Face == Face.Top) return px.X < 2 ? skin(px) : Back(px);
            if (px.Face == Face.Near && Craft.Gaze(px, 1, 3, 0x5A3820, Dark, false) is { } look) return look;
            return skin(px);
        });
        m.Beam(Limb.Head, At(0, 0.245f, -0.42f), At(0, 0.225f, -0.52f), 0.17f, 0.13f, skin);
        m.Beam(Limb.Head, At(0, 0.228f, -0.51f), At(0, 0.232f, -0.59f), 0.09f, 0.075f, Flat(Skin));
        m.Box(Limb.Head, At(0, 0.248f, -0.605f), At(0.062f, 0.055f, 0.045f), px => px.Face == Face.Top && px.X == 0 ? 0x6A4A44 : Ink);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.11f, 0.38f, -0.3f), At(side * 0.19f, 0.47f, -0.27f), Vector3.UnitX, 0.11f,
                (t, s, edge) => edge < 0.022f ? Bark : Rose);
            // Des moustaches fines.
            m.Flap(Limb.Head, At(side * 0.045f, 0.22f, -0.53f), At(side * 0.19f, 0.2f, -0.49f), Vector3.UnitY, 0.035f,
                (t, s, edge) => MathF.Abs(s) < 0.008f || s > 0.008f && t > 0.5f ? Cream : Paint.Empty);
        }
        for (var i = -2; i <= 2; i++)
            m.Tuft(Limb.Head, At(i * 0.06f, 0.39f, -0.34f), At(i * 0.09f, 0.48f, -0.2f), Vector3.UnitX, 0.075f, Bark, Tip);
        Mushroom(m, Limb.Head, At(-0.04f, 0.39f, -0.32f), At(-0.3f, 1, -0.2f), 0.05f, 0.06f, Red, Dot);

        var paw = Craft.Fur(0xB98A68, Skin, 0x9A6E50, 0xB98A68, 32);
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
            Stump(m, limb, At(side * 0.18f, 0.17f, front ? -0.14f : 0.24f), At(side * 0.2f, 0, front ? -0.17f : 0.26f), 0.09f, skin, paw, Dark);

        m.Pivots[Limb.Tail] = At(0, 0.22f, 0.38f);
        m.Beam(Limb.Tail, At(0, 0.22f, 0.37f), At(0, 0.24f, 0.47f), 0.09f, 0.08f, Back);

        return new(Species.Mousseron, "Mousseron",
            "Un hérisson qui cultive des champignons sur son dos. Il trottine dans la mousse et se roule pour dormir.", 0.7f, 2.4f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.08f,
            // Il se dandine en marchant.
            Moves = (limb, anim, f) => limb == Limb.Body && anim is Anim.Marche or Anim.Fuite ? new(0, MathF.Sin(f * 6) * 0.04f, MathF.Sin(f * 6) * 0.06f) : null,
        };
    }

    // ---------- 2. Le Renard-braise : une flamme au bout de la queue ----------
    private static Rig FoxRig => new(new(-0.23f, 0.52f), new(-0.17f, 0.31f), new(-0.25f, 0.11f), new(0.25f, 0.53f), new(0.14f, 0.34f), new(0.33f, 0.18f), 1f);

    private static CreatureModel RenardBraiseModel()
    {
        const int Coat = 0xE0662A, Light = 0xF58C3C, Dark = 0xB6461E, Sock = 0x3A1F1C, Cream = 0xFBEBD2, Shade = 0xE6CBA8,
            Gold = 0xFFD658, Flame = 0xFF8A20, Ember = 0xE0381C, White = 0xFFF6C0, Ink = 0x1A0E0C;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Cream, 41, 0.3f);
        var cream = Craft.Fur(Cream, 0xFFFAEE, Shade, Cream, 42, 0);
        var sock = Craft.Fur(Sock, 0x5A302A, 0x241210, Sock, 43, 0);
        // Des braises dans le pelage : quelques points qui luisent le long du dos.
        Paint Coals(Pixel px)
        {
            if (px.Face == Face.Top && Pelt.Grain(px.X, px.Y, 44, 11) == 0) return new(Pelt.Grain(px.X, px.Y, 45, 2) == 0 ? Gold : Flame, true);
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1) return Dark;
            return fur(px);
        }

        m.Pivots[Limb.Body] = At(0, 0.54f, 0);
        m.Beam(Limb.Body, At(0, 0.565f, -0.3f), At(0, 0.545f, 0.02f), 0.27f, 0.29f, Coals);
        m.Beam(Limb.Body, At(0, 0.54f, -0.02f), At(0, 0.56f, 0.2f), 0.21f, 0.22f, Coals);
        m.Beam(Limb.Body, At(0, 0.55f, 0.16f), At(0, 0.575f, 0.36f), 0.25f, 0.26f, Coals);
        foreach (var x in (float[])[-0.08f, 0, 0.08f])
            m.Tuft(Limb.Body, At(x, 0.62f, -0.31f), At(x * 1.5f, 0.37f - (x == 0 ? 0.06f : 0), -0.36f), Vector3.UnitX, 0.13f, Cream, 0xFFFFFF);

        m.Pivots[Limb.Head] = At(0, 0.62f, -0.25f);
        m.Beam(Limb.Head, At(0, 0.59f, -0.24f), At(0, 0.8f, -0.39f), 0.15f, 0.17f, fur);
        for (var i = 0; i < 3; i++)
            m.Tuft(Limb.Head, At(0, 0.8f - i * 0.07f, -0.32f + i * 0.045f), At(0, 0.82f - i * 0.085f, -0.17f + i * 0.055f), Vector3.UnitY, 0.11f, Dark, Flame);
        m.Beam(Limb.Head, At(0, 0.845f, -0.34f), At(0, 0.83f, -0.55f), 0.27f, 0.22f, px =>
        {
            if (Craft.Eye(px, 3, 3, Gold, Ink, true, 2, 2) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right)
                return px.Y < 2 ? cream(px) : px.Y == 5 && px.X is >= 2 and <= 4 ? Sock : fur(px);
            if (px.Face == Face.Near)
                return Math.Abs(px.X - (px.Columns - 1) / 2f) + Math.Abs(px.Y - (px.Rows - 2)) < 2 ? new Paint(Gold, true) : px.Y < 3 ? cream(px) : fur(px);
            // La marque de braise sur le front.
            if (px.Face == Face.Top && Math.Abs(px.X - px.Columns + 3) + Math.Abs(px.Y - (px.Rows - 1) / 2f) < 2.4f) return new(Flame, true);
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.8f, -0.53f), At(0, 0.785f, -0.66f), 0.13f, 0.1f, px => px.Face is Face.Left or Face.Right or Face.Bottom && px.Y < 2 || px.Face == Face.Bottom ? cream(px) : fur(px));
        m.Beam(Limb.Head, At(0, 0.785f, -0.65f), At(0, 0.78f, -0.72f), 0.08f, 0.065f, cream);
        m.Box(Limb.Head, At(0, 0.81f, -0.73f), At(0.055f, 0.045f, 0.04f), Flat(Ink));
        foreach (var side in (float[])[-1, 1])
        {
            // Grandes oreilles pointues, au cœur incandescent.
            m.Flap(Limb.Head, At(side * 0.09f, 0.92f, -0.41f), At(side * 0.2f, 1.2f, -0.37f), Vector3.UnitX, 0.17f, (t, s, edge) =>
                t > 0.74f ? Sock : edge < 0.025f ? Coat : new Paint(t < 0.35f ? Gold : Flame, true));
            // Les joues en collerette.
            m.Tuft(Limb.Head, At(side * 0.12f, 0.81f, -0.42f), At(side * 0.25f, 0.74f, -0.33f), Vector3.UnitY, 0.13f, Cream, 0xFFFFFF);
            m.Tuft(Limb.Head, At(side * 0.12f, 0.87f, -0.4f), At(side * 0.24f, 0.88f, -0.28f), Vector3.UnitY, 0.09f, Light, Flame);
        }

        // La queue : trois tronçons touffus qui remontent, et une vraie flamme au bout.
        Vector3[] tail = [At(0, 0.57f, 0.33f), At(0, 0.63f, 0.53f), At(0, 0.77f, 0.72f), At(0, 0.97f, 0.8f)];
        m.Pivots[Limb.Tail] = tail[0];
        m.Pivots[Limb.Tail2] = tail[1];
        m.Pivots[Limb.Tail3] = tail[2];
        m.Beam(Limb.Tail, tail[0], tail[1] + At(0, 0.02f, 0.03f), 0.15f, 0.15f, fur);
        m.Beam(Limb.Tail2, tail[1], tail[2] + At(0, 0.03f, 0.03f), 0.25f, 0.24f, fur);
        m.Beam(Limb.Tail3, tail[2], tail[3], 0.21f, 0.2f, px => px.Along > 0.62f ? cream(px) : px.Along > 0.45f && Pelt.Grain(px.X, px.Y, 46, 2) == 0 ? cream(px) : fur(px));
        foreach (var side in (float[])[-1, 1])
        {
            m.Tuft(Limb.Tail2, tail[1] + At(side * 0.1f, 0, 0), tail[2] + At(side * 0.19f, -0.02f, 0.03f), At(0, 0.6f, -0.8f), 0.17f, Coat, Light);
            m.Tuft(Limb.Tail3, tail[2] + At(side * 0.09f, 0.02f, 0), tail[3] + At(side * 0.15f, -0.02f, 0.02f), At(0, 0.3f, -1), 0.14f, Light, Cream);
        }
        // La flamme : des langues rouges, orange puis claires, croisées.
        void Tongue(Vector3 from, Vector3 to, Vector3 across, float width, int outer, int inner) =>
            m.Flap(Limb.Tail3, from, to, across, width, (t, s, edge) => new(edge < 0.03f ? outer : t > 0.7f ? outer : inner, true));
        var fire = tail[3] + At(0, -0.03f, -0.01f);
        foreach (var across in (Vector3[])[Vector3.UnitX, Vector3.UnitZ])
        {
            Tongue(fire, fire + At(0, 0.32f, -0.06f), across, 0.2f, Flame, Gold);
            Tongue(fire, fire + At(0, 0.16f, -0.02f), across, 0.11f, Gold, White);
        }
        Tongue(fire, fire + At(0.13f, 0.21f, 0.04f), Vector3.UnitX, 0.11f, Ember, Flame);
        Tongue(fire, fire + At(-0.12f, 0.17f, 0.02f), Vector3.UnitX, 0.1f, Ember, Flame);
        Tongue(fire, fire + At(0, 0.2f, 0.13f), Vector3.UnitZ, 0.11f, Ember, Flame);
        foreach (var (at, size) in ((Vector3, float)[])[(At(0.08f, 0.4f, -0.02f), 0.035f), (At(-0.1f, 0.33f, 0.08f), 0.028f), (At(0.02f, 0.47f, -0.12f), 0.022f)])
            m.Box(Limb.Tail3, fire + at, new Vector3(size), Shine(Gold));

        FurLegs(m, FoxRig, 0.1f, 0.12f, 0.62f, new(fur, sock, sock, Shade));
        return new(Species.RenardBraise, "Renard-braise",
            "Vif et joueur. La flamme de sa queue réchauffe sans jamais brûler.", 1.2f, 6f, m.Pivots)
        {
            Triangles = m.Tris, Legs = FoxRig, SleepLift = -0.3f,
            Moves = (limb, anim, f) =>
            {
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k < 0) return null;
                // Endormi, il ramène la queue contre son flanc ; sinon elle ondule comme une flamme.
                if (anim == Anim.Sommeil) return new(k == 0 ? -0.5f : -0.35f, k == 0 ? 0.6f : 0.75f);
                var fast = anim is Anim.Fuite or Anim.Curieux;
                return new(MathF.Sin(f * (fast ? 7 : 2.3f) - k * 0.9f) * 0.09f - (anim == Anim.Fuite && k == 0 ? 0.3f : 0),
                    MathF.Sin(f * (fast ? 6 : 1.7f) - k * 0.8f) * (fast ? 0.2f : 0.13f));
            },
        };
    }

    // ---------- 3. Le Hibou-écorce : un vieux tronc qui cligne des yeux ----------
    private static CreatureModel HibouEcorceModel()
    {
        const int Bark = 0x7A5A3E, Deep = 0x54381F, Pale = 0xA8875E, Cream = 0xEBD9B0, Ring = 0xC2A273, Moss = 0x6BA84C,
            Leaf = 0x8CC957, Autumn = 0xE09A3A, Beak = 0xE8B040, Claw = 0x3C2A18, Iris = 0xFFB424, Ink = 0x1C120A;
        var m = new Model();
        // L'écorce : de longues fibres verticales, des nœuds et un peu de mousse en haut.
        Func<Pixel, Paint> Trunk(int salt) => px =>
        {
            var column = px.X + (int)px.Face * 13;
            if (px.Face is Face.Top) return Pelt.Grain(px.X / 2, px.Y / 2, salt, 3) == 0 ? Leaf : Moss;
            var fibre = Pelt.Grain(column, (px.Y + Pelt.Grain(column, 0, salt, 5)) / 5, salt, 9);
            if (Pelt.Grain(column / 3, px.Y / 3, salt + 1, 23) == 0) return Deep;
            return fibre < 3 ? Deep : fibre == 3 ? Pale : Bark;
        };
        var trunk = Trunk(51);
        // Le ventre : des plumes en chevrons clairs.
        Paint Chest(Pixel px)
        {
            if (px.Face != Face.Near) return trunk(px);
            var v = (px.Y + Math.Abs(px.X - px.Columns / 2) / 1) % 4;
            var inside = Math.Abs(px.X - (px.Columns - 1) / 2f) < px.Columns * 0.34f;
            return inside ? v == 0 ? Bark : v == 1 ? Ring : Cream : trunk(px);
        }

        m.Pivots[Limb.Body] = At(0, 0.45f, 0);
        m.Box(Limb.Body, At(0, 0.46f, 0.02f), At(0.4f, 0.5f, 0.34f), Chest);
        m.Box(Limb.Body, At(0, 0.45f, 0.02f), At(0.47f, 0.36f, 0.28f), trunk);
        m.Box(Limb.Body, At(0, 0.25f, 0.03f), At(0.3f, 0.12f, 0.26f), trunk);
        // La queue, en éventail de plumes d'écorce.
        foreach (var (x, len) in ((float, float)[])[(-0.11f, 0.24f), (0, 0.3f), (0.11f, 0.24f)])
            m.Flap(Limb.Body, At(x * 0.5f, 0.3f, 0.16f), At(x, 0.3f - len * 0.7f, 0.18f + len * 0.6f), Vector3.UnitX, 0.14f,
                (t, s, edge) => edge < 0.022f ? Deep : MathF.Abs(s) < 0.012f ? Pale : Bark);
        Mushroom(m, Limb.Body, At(-0.17f, 0.55f, 0.15f), At(-0.6f, 0.8f, 0.8f), 0.06f, 0.1f, 0xD9783C, 0xFFE9C0);
        Mushroom(m, Limb.Body, At(-0.14f, 0.46f, 0.17f), At(-0.3f, 0.6f, 1f), 0.04f, 0.065f, 0xD9783C, 0xFFE9C0);

        m.Pivots[Limb.Head] = At(0, 0.71f, 0);
        m.Box(Limb.Head, At(0, 0.87f, 0), At(0.5f, 0.32f, 0.34f), Trunk(53));
        m.Box(Limb.Head, At(0, 1.045f, 0.01f), At(0.4f, 0.05f, 0.28f), Trunk(54));
        foreach (var side in (float[])[-1, 1])
        {
            // Le disque du visage : des cernes d'arbre autour d'un petit œil d'ambre.
            var eye = At(side * 0.115f, 0.875f, -0.178f);
            var round = Enumerable.Range(0, 16).Select(i => new Vector2(MathF.Cos(i * MathF.Tau / 16) * 0.135f, MathF.Sin(i * MathF.Tau / 16) * 0.14f)).ToArray();
            m.Sheet(Limb.Head, eye, Vector3.UnitX, Vector3.UnitY, round, (p, edge) =>
            {
                var d = p.Length();
                if (edge < 0.025f) return Deep;
                if (d < 0.062f) return Cream;
                return (int)(d / 0.028f) % 2 == 0 ? Ring : Cream;
            });
            m.Box(Limb.Head, eye + At(0, 0, -0.012f), At(0.094f, 0.094f, 0.02f), px =>
                px.Face != Face.Near ? Deep : px.X == 1 && px.Y == 1 ? Ink : px.X == 0 && px.Y == 2 ? new Paint(0xFFFFFF, true) : new Paint(Iris, true));
            // Les sourcils de mousse.
            m.Tuft(Limb.Head, eye + At(-side * 0.09f, 0.085f, -0.02f), eye + At(side * 0.19f, 0.17f, -0.01f), Vector3.UnitY, 0.09f, Moss, Leaf);
            // Deux aigrettes en branches, avec leurs feuilles.
            Vector3 a = At(side * 0.17f, 1.02f, -0.02f), b = At(side * 0.27f, 1.2f, 0), c = At(side * 0.3f, 1.34f, 0.04f);
            m.Beam(Limb.Head, a, b, 0.06f, 0.06f, Trunk(55));
            m.Beam(Limb.Head, b, c, 0.038f, 0.038f, Trunk(56));
            m.Beam(Limb.Head, b, b + At(side * 0.14f, 0.05f, -0.02f), 0.03f, 0.03f, Trunk(57));
            foreach (var (root, way, color) in ((Vector3, Vector3, int)[])
                     [(c, At(side * 0.05f, 0.12f, 0.02f), Leaf), (b + At(side * 0.14f, 0.05f, -0.02f), At(side * 0.1f, 0.03f, 0), Autumn), (c, At(-side * 0.1f, 0.04f, 0.02f), Moss)])
                m.Flap(Limb.Head, root, root + way, At(way.Y, -way.X, 0), 0.085f, (t, s, edge) => MathF.Abs(s) < 0.012f ? Deep : color);
        }
        // Le bec crochu.
        m.Beam(Limb.Head, At(0, 0.86f, -0.18f), At(0, 0.79f, -0.25f), 0.065f, 0.06f, Flat(Beak));
        m.Beam(Limb.Head, At(0, 0.8f, -0.245f), At(0, 0.745f, -0.23f), 0.035f, 0.035f, Flat(0xB9822A));
        // Le front : un V clair qui prolonge le bec.
        m.Sheet(Limb.Head, At(0, 0.9f, -0.182f), Vector3.UnitX, Vector3.UnitY, [new(0, -0.02f), new(0.09f, 0.13f), new(0.045f, 0.15f), new(0, 0.08f), new(-0.045f, 0.15f), new(-0.09f, 0.13f)],
            (p, edge) => edge < 0.018f ? Deep : Pale);

        // Les ailes repliées : trois rangs de plumes, des feuilles au bout.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.23f, 0.66f, 0.02f);
            m.Beam(limb, At(side * 0.235f, 0.66f, -0.08f), At(side * 0.25f, 0.64f, 0.14f), 0.07f, 0.09f, Trunk(58));
            void Feather(float out_, Vector2 root, Vector2 tip, float width, int main, int vein)
            {
                var from = At(side * out_, root.Y, root.X);
                var to = At(side * (out_ + 0.02f), tip.Y, tip.X);
                m.Flap(limb, from, to, Vector3.Cross(to - from, Vector3.UnitX), width,
                    (t, s, edge) => edge < 0.022f ? Deep : MathF.Abs(s) < 0.012f ? vein : t > 0.78f ? Autumn : main);
            }
            for (var i = 0; i < 4; i++)
                Feather(0.255f, new(-0.06f + i * 0.06f, 0.58f), new(-0.02f + i * 0.13f, 0.14f + i * 0.04f), 0.13f, i % 2 == 0 ? Bark : Pale, Deep);
            for (var i = 0; i < 3; i++)
                Feather(0.275f, new(-0.08f + i * 0.08f, 0.66f), new(-0.02f + i * 0.13f, 0.4f + i * 0.03f), 0.12f, i == 1 ? Ring : Bark, Cream);
            Feather(0.29f, new(-0.1f, 0.68f), new(0.14f, 0.6f), 0.11f, Moss, Leaf);
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            m.Pivots[limb] = At(side * 0.11f, 0.24f, 0);
            m.Beam(limb, At(side * 0.11f, 0.24f, 0.01f), At(side * 0.115f, 0.04f, -0.01f), 0.1f, 0.1f, Craft.Fur(Pale, Cream, Bark, Pale, 59));
            m.Box(limb, At(side * 0.115f, 0.035f, -0.02f), At(0.08f, 0.055f, 0.09f), Flat(Beak));
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(side * 0.115f + toe * 0.03f, 0.035f, -0.06f), At(side * 0.115f + toe * 0.06f, 0.012f, -0.15f), 0.028f, 0.028f, Flat(Claw));
            m.Beam(limb, At(side * 0.115f, 0.035f, 0.02f), At(side * 0.115f, 0.012f, 0.09f), 0.026f, 0.026f, Flat(Claw));
        }

        return new(Species.HibouEcorce, "Hibou-écorce",
            "Il se tient si immobile qu'on le prend pour une souche, jusqu'à ce que ses yeux d'ambre s'ouvrent.", 0.5f, 2.6f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.1f,
            Bob = (anim, f) => anim is Anim.Marche ? MathF.Abs(MathF.Sin(f * 6)) * 0.06f : anim is Anim.Vol or Anim.Fuite ? 0.35f + MathF.Sin(f * 8) * 0.06f : null,
            Moves = (limb, anim, f) =>
            {
                var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
                if (wing != 0)
                    return anim switch
                    {
                        Anim.Vol or Anim.Fuite => new(0, 0, wing * (1.15f + MathF.Sin(f * 9) * 0.6f)),
                        Anim.Curieux => new(0, 0, wing * (0.18f + MathF.Max(0, MathF.Sin(f * 3)) * 0.2f)),
                        _ => new(0, 0, wing * MathF.Max(0, MathF.Sin(f * 1.6f)) * 0.04f),
                    };
                if (limb != Limb.Head) return null;
                return anim switch
                {
                    // La tête du hibou tourne très loin, et se penche quand il observe.
                    Anim.Repos => new(0, MathF.Sin(f * 0.5f) * 1.1f),
                    Anim.Curieux => new(0.05f, MathF.Sin(f * 0.8f) * 0.3f, MathF.Sin(f * 1.8f) * 0.4f),
                    Anim.Sommeil => new(-0.28f, 0),
                    _ => default,
                };
            },
        };
    }

    // ---------- 4. Le Lièvre-pissenlit : des oreilles et une queue en aigrettes ----------
    private static CreatureModel LievrePissenlitModel()
    {
        const int Coat = 0xD8CBB0, Light = 0xEEE6D2, Dark = 0xB4A284, Belly = 0xFBF7EA, Rose = 0xF0AEB4,
            Yellow = 0xFFD83A, Gold = 0xF5AE1E, Stem = 0x7FB84A, Claw = 0x7A6650, Ink = 0x2A1E18;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Belly, 61, 0.3f);
        var white = Craft.Fur(Belly, 0xFFFFFF, Light, Belly, 62, 0);

        m.Pivots[Limb.Body] = At(0, 0.36f, 0);
        Ball(m, Limb.Body, At(0, 0.33f, 0.13f), At(0.32f, 0.33f, 0.36f), fur);
        m.Beam(Limb.Body, At(0, 0.3f, 0.06f), At(0, 0.5f, -0.14f), 0.23f, 0.23f, fur);
        m.Beam(Limb.Body, At(0, 0.28f, 0.0f), At(0, 0.45f, -0.18f), 0.17f, 0.14f, white);
        m.Pivots[Limb.Tail] = At(0, 0.38f, 0.29f);
        Puff(m, Limb.Tail, At(0, 0.44f, 0.4f), 0.16f, 46);

        m.Pivots[Limb.Head] = At(0, 0.52f, -0.14f);
        m.Box(Limb.Head, At(0, 0.66f, -0.2f), At(0.27f, 0.23f, 0.24f), px =>
        {
            if (Craft.Eye(px, 4, 3, 0x6FA83C, Ink, wide: 2, tall: 2) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right && px.Y < 2) return white(px);
            if (px.Face == Face.Near && px.Y < 3) return white(px);
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.625f, -0.31f), At(0, 0.615f, -0.39f), 0.15f, 0.11f, white);
        m.Box(Limb.Head, At(0, 0.66f, -0.395f), At(0.05f, 0.03f, 0.025f), Flat(Rose));
        // La collerette : une fleur de pissenlit autour du cou.
        for (var ring = 0; ring < 2; ring++)
        for (var i = 0; i < 14 - ring * 2; i++)
        {
            var angle = (i + ring * 0.5f) * MathF.Tau / (14 - ring * 2);
            var way = At(MathF.Cos(angle), 0, MathF.Sin(angle));
            var root = At(0, 0.525f - ring * 0.02f, -0.16f) + way * 0.09f;
            var tip = At(0, 0.565f - ring * 0.06f, -0.16f) + way * (0.24f - ring * 0.02f);
            var color = ring == 0 ? Yellow : Gold;
            m.Flap(Limb.Head, root, tip, At(-way.Z, 0, way.X), 0.085f,
                (t, s, edge) => t > 0.72f && MathF.Abs(s) < 0.01f ? Paint.Empty : new(edge < 0.014f && t > 0.5f ? 0xFFF08A : color, true));
        }
        foreach (var side in (float[])[-1, 1])
        {
            // De très longues oreilles qui finissent en aigrettes.
            Vector3 a = At(side * 0.07f, 0.76f, -0.17f), b = At(side * 0.13f, 1.04f, -0.1f), c = At(side * 0.19f, 1.22f, 0.0f);
            m.Beam(Limb.Head, a, b, 0.095f, 0.05f, px => px.Face == Face.Bottom || px.Face == Face.Near ? fur(px) : px.Face == Face.Top && px.Y > 0 && px.Y < px.Rows - 1 ? Rose : fur(px));
            m.Beam(Limb.Head, a + At(0, 0, -0.028f), b + At(0, 0, -0.028f), 0.05f, 0.012f, Flat(Rose));
            m.Beam(Limb.Head, b - (b - a) * 0.08f, b + (b - a) * 0.14f, 0.066f, 0.04f, fur);
            m.Beam(Limb.Head, b, c, 0.026f, 0.026f, px => px.Along > 0.45f ? Stem : Coat);
            Puff(m, Limb.Head, c + At(side * 0.01f, 0.05f, 0.02f), 0.095f, 24);
            // Moustaches et joues.
            m.Flap(Limb.Head, At(side * 0.06f, 0.61f, -0.37f), At(side * 0.22f, 0.6f, -0.34f), Vector3.UnitY, 0.05f,
                (t, s, edge) => MathF.Abs(s) < 0.008f || MathF.Abs(s) > 0.017f && t > 0.4f ? 0xFFFFFF : Paint.Empty);
            m.Tuft(Limb.Head, At(side * 0.11f, 0.61f, -0.24f), At(side * 0.21f, 0.56f, -0.18f), Vector3.UnitY, 0.09f, Light, Belly);
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
            Stump(m, limb, At(side * 0.08f, 0.32f, -0.1f), At(side * 0.085f, 0, -0.14f), 0.07f, fur, white, Claw);
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            // La grosse cuisse et le long pied posé à plat.
            m.Pivots[limb] = At(side * 0.15f, 0.28f, 0.14f);
            Ball(m, limb, At(side * 0.17f, 0.25f, 0.15f), At(0.11f, 0.26f, 0.27f), fur);
            m.Beam(limb, At(side * 0.17f, 0.17f, 0.24f), At(side * 0.175f, 0.05f, 0.14f), 0.075f, 0.08f, fur);
            m.Beam(limb, At(side * 0.175f, 0.035f, 0.18f), At(side * 0.18f, 0.033f, -0.04f), 0.09f, 0.065f, px => px.Along > 0.7f ? white(px) : fur(px));
        }

        return new(Species.LievrePissenlit, "Lièvre-pissenlit",
            "Il bondit dans les prés en semant des aigrettes. Détale si on lui court après.", 1.2f, 7f, m.Pivots)
        {
            Triangles = m.Tris, SleepLift = -0.07f,
            Bob = (anim, f) => anim == Anim.Marche ? MathF.Abs(MathF.Sin(f * 5)) * 0.17f : anim == Anim.Fuite ? MathF.Abs(MathF.Sin(f * 8)) * 0.34f : null,
            // Il bondit : les deux pattes avant ensemble, puis les deux arrière.
            Moves = (limb, anim, f) =>
            {
                if (anim is not (Anim.Marche or Anim.Fuite)) return null;
                var beat = MathF.Sin(f * (anim == Anim.Fuite ? 8 : 5) * 2);
                return limb switch
                {
                    Limb.LegFL or Limb.LegFR => new(beat * 0.6f, 0),
                    Limb.LegBL or Limb.LegBR => new(-beat * 0.55f, 0),
                    _ => null,
                };
            },
        };
    }
}
