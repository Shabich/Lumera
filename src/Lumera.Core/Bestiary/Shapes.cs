using System.Numerics;

namespace Lumera.Core;

/// <summary>Les formes qui servent aux créatures du bestiaire : boules, champignons, fleurs, houppes, pattes.</summary>
public static partial class Creatures
{
    /// <summary>Une couleur qui luit.</summary>
    private static Func<Pixel, Paint> Shine(int color) => _ => new Paint(color, true);

    private static Func<Pixel, Paint> Flat(int color) => _ => color;

    /// <summary>Une forme arrondie : trois pavés qui se croisent.</summary>
    private static void Ball(Model m, Limb limb, Vector3 center, Vector3 size, Func<Pixel, Paint> paint)
    {
        m.Box(limb, center, size * At(1, 0.72f, 0.72f), paint);
        m.Box(limb, center, size * At(0.78f, 1, 0.66f), paint);
        m.Box(limb, center, size * At(0.74f, 0.7f, 1), paint);
    }

    /// <summary>Un champignon penché : un pied, un chapeau à pois et des lamelles claires dessous.</summary>
    private static void Mushroom(Model m, Limb limb, Vector3 root, Vector3 way, float tall, float cap, int color, int dot, bool glow = false)
    {
        way = Vector3.Normalize(way);
        var top = root + way * tall;
        m.Beam(limb, root, top, cap * 0.28f, cap * 0.28f, Flat(0xF2E6CE));
        m.Beam(limb, top - way * cap * 0.06f, top + way * cap * 0.22f, cap, cap, px => px.Face switch
        {
            Face.Near => new Paint((px.X + px.Y) % 2 == 0 ? 0xF7E9C8 : 0xD9C39C, glow),
            Face.Far => new Paint(px.X % 3 == 1 && px.Y % 3 == 1 ? dot : color, glow),
            _ => new Paint(color, glow),
        });
        m.Beam(limb, top + way * cap * 0.2f, top + way * cap * 0.4f, cap * 0.62f, cap * 0.62f,
            px => new Paint((px.X * 2 + px.Y) % 5 == 0 ? dot : Pelt.Tone(color, 1.14f), glow));
    }

    /// <summary>Une fleur plate à cinq pétales, tournée vers « facing ».</summary>
    private static void Blossom(Model m, Limb limb, Vector3 center, Vector3 facing, float radius, int petal, int tip, int heart, float turn = 0)
    {
        facing = Vector3.Normalize(facing);
        var right = Vector3.Normalize(Vector3.Cross(MathF.Abs(facing.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY, facing));
        var up = Vector3.Cross(facing, right);
        var outline = new Vector2[15];
        for (var i = 0; i < 15; i++)
        {
            var angle = turn + i * MathF.Tau / 15;
            var r = radius * (i % 3 == 0 ? 0.52f : 1);
            outline[i] = new(MathF.Cos(angle) * r, MathF.Sin(angle) * r);
        }
        m.Sheet(limb, center, right, up, outline, (p, edge) =>
        {
            var d = p.Length();
            if (d < radius * 0.28f) return new(heart, true);
            return d > radius * 0.7f ? tip : petal;
        });
    }

    /// <summary>Une houppe de pissenlit : des aigrettes qui partent dans tous les sens.</summary>
    private static void Puff(Model m, Limb limb, Vector3 center, float radius, int seeds)
    {
        m.Box(limb, center, new Vector3(radius * 0.5f), Flat(0xC9B77E));
        for (var i = 0; i < seeds; i++)
        {
            // Des points bien répartis sur une sphère (spirale dorée).
            var y = 1 - 2 * (i + 0.5f) / seeds;
            var ring = MathF.Sqrt(1 - y * y);
            var way = new Vector3(MathF.Cos(i * 2.39996f) * ring, y, MathF.Sin(i * 2.39996f) * ring);
            var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY));
            var tip = center + way * radius;
            m.Beam(limb, center, tip, 0.012f, 0.012f, Flat(0xE4DCC0));
            var glow = i % 7 == 0;
            var star = radius * 0.36f;
            foreach (var across in (Vector3[])[side, Vector3.Cross(way, side)])
                m.Sheet(limb, tip, across, way, [new(-star, 0.02f), new(-0.02f, -0.02f), new(0, -0.04f), new(0.02f, -0.02f), new(star, 0.02f), new(0, 0.05f)],
                    (p, edge) => new(MathF.Abs(p.X) > star * 0.5f ? 0xFFFFFF : 0xF4F0DC, glow));
        }
    }

    /// <summary>Les pelages d'une patte : le haut, le bas, le pied et les griffes ou le sabot.</summary>
    private sealed record Legwear(Func<Pixel, Paint> Upper, Func<Pixel, Paint> Lower, Func<Pixel, Paint> Paw, int Claw, bool Hoof = false);

    /// <summary>Quatre pattes à genoux, couvertes du pelage donné (voir Spine.Legs pour les dragons).</summary>
    private static void FurLegs(Model m, Rig rig, float topX, float x, float fat, Legwear wear)
    {
        foreach (var side in (float[])[-1, 1])
        for (var pair = 0; pair < 2; pair++)
        {
            var (top, knee, ankle) = pair == 0 ? (rig.Shoulder, rig.Elbow, rig.Wrist) : (rig.Hip, rig.Knee, rig.Ankle);
            var first = (pair == 0 ? Limb.LegFL : Limb.LegBL) + (side < 0 ? 0 : 1);
            Limb lower = first - Limb.LegFL + Limb.KneeFL, paw = first - Limb.LegFL + Limb.PawFL;
            Vector3 On(Vector2 v) => At(side * x, v.Y, v.X);
            m.Pivots[first] = At(side * topX, top.Y, top.X);
            m.Pivots[lower] = On(knee);
            m.Pivots[paw] = On(ankle);
            var size = fat * (pair == 0 ? 1f : 1.1f);
            m.Beam(first, At(side * topX, top.Y + 0.06f * fat, top.X), On(Vector2.Lerp(top, knee, 1.08f)), 0.15f * size, 0.2f * size, wear.Upper);
            m.Beam(lower, On(Vector2.Lerp(knee, ankle, -0.1f)), On(Vector2.Lerp(knee, ankle, 1.06f)), 0.105f * size, 0.12f * size, wear.Lower);
            var heel = ankle.X - 0.04f * fat;
            m.Beam(paw, On(ankle + new Vector2(0, 0.02f)), At(side * x, 0.07f * fat, heel - 0.02f * fat), 0.095f * fat, 0.095f * fat, wear.Lower);
            if (wear.Hoof)
            {
                m.Box(paw, At(side * x, 0.045f * fat, heel - 0.04f * fat), At(0.1f, 0.09f, 0.13f) * fat,
                    px => px.Face == Face.Near && px.X == px.Columns / 2 ? Pelt.Tone(wear.Claw, 0.6f) : wear.Claw);
                continue;
            }
            m.Box(paw, At(side * x, 0.045f * fat, heel - 0.06f * fat), At(0.14f, 0.09f, 0.18f) * fat, wear.Paw);
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(paw, At(side * x + toe * 0.045f * fat, 0.04f * fat, heel - 0.14f * fat),
                    At(side * x + toe * 0.055f * fat, 0.012f * fat, heel - 0.19f * fat), 0.03f * fat, 0.03f * fat, Flat(wear.Claw));
        }
    }

    /// <summary>Une patte droite et simple, pour les petites bêtes, avec ses doigts.</summary>
    private static void Stump(Model m, Limb limb, Vector3 top, Vector3 foot, float thick, Func<Pixel, Paint> leg, Func<Pixel, Paint> paw, int claw)
    {
        m.Pivots[limb] = top;
        m.Beam(limb, top, foot with { Y = thick * 0.5f }, thick, thick, leg);
        m.Box(limb, foot + At(0, thick * 0.35f, -thick * 0.35f), At(thick * 1.25f, thick * 0.7f, thick * 1.5f), paw);
        for (var toe = -1; toe <= 1; toe++)
            m.Beam(limb, foot + At(toe * thick * 0.4f, thick * 0.3f, -thick), foot + At(toe * thick * 0.5f, 0.008f, -thick * 1.55f), 0.022f, 0.022f, Flat(claw));
    }
}
