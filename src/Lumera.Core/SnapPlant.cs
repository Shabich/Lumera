using System.Numerics;

namespace Lumera.Core;

/// <summary>Le rôle d'un morceau de la plante-mâchoire.</summary>
public enum PlantRole { Base, Stem, Head, UpperJaw, LowerJaw }

/// <summary>
/// Un morceau de la plante-mâchoire, qui bouge autour de son pivot. <see cref="Parent"/> vaut -1 pour le
/// premier morceau d'une tige ; <see cref="Turn"/> est alors l'orientation de toute la tige.
/// Les pivots et les triangles sont donnés dans le repère de la tige (tête vers -Z).
/// </summary>
public sealed record PlantPart(PlantRole Role, int Parent, int Chain, int Step, Vector3 Pivot, float Turn, IReadOnlyList<Tri> Tris);

/// <summary>Ce que fait la plante à un instant donné.</summary>
/// <param name="Time">Secondes écoulées (pour le balancement).</param>
/// <param name="Attention">De 0 (personne) à 1 (quelqu'un tout près).</param>
/// <param name="Aim">Angle vers la proie, dans le repère de la tige.</param>
/// <param name="Snap">Secondes depuis le dernier claquement ; négatif : aucun.</param>
public readonly record struct PlantMood(float Time, float Attention, float Aim, float Snap);

/// <summary>
/// La plante-mâchoire géante : une rosette de feuilles, des tiges en tronçons et trois gueules dentées.
/// Le modèle tient debout au milieu de sa case, les pieds à la hauteur 0.
/// </summary>
public static class SnapPlant
{
    /// <summary>Distance (en blocs) à partir de laquelle elle remarque quelqu'un.</summary>
    public const float Notices = 6.5f;
    /// <summary>Jusqu'où ses têtes mordent, depuis le milieu de sa case.</summary>
    public const double Reach = 2.3;
    /// <summary>Temps entre deux claquements.</summary>
    public const float SnapEvery = 0.7f;

    private static IReadOnlyList<PlantPart>? _parts;
    public static IReadOnlyList<PlantPart> Parts => _parts ??= Build();

    private const int Leaf = 0x2F7A4A, LeafLight = 0x58A468, LeafDark = 0x1F5636, Vein = 0x9FD06A;
    private const int Stem = 0x3A8C50, StemDark = 0x286B3E, StemLight = 0x6BB864, Freckle = 0x8A2A58;
    private const int Skin = 0x9A2A5C, SkinDark = 0x661842, SkinLight = 0xC2457A, Spot = 0xFF8AB8, Lip = 0xC9DE6A;
    private const int Flesh = 0xC8305A, FleshDark = 0x7A1238, Throat = 0x2A0C20, Tooth = 0xF5ECD9, ToothShade = 0xD6C29A;
    private const int Nectar = 0xE8FF9A, Earth = 0x4A3524;

    private static Vector3 At(float x, float y, float z) => new(x, y, z);
    private static int Grain(int x, int y, int salt, int of) => Pelt.Grain(x, y, salt, of);
    private static Model Fresh() => new() { Dot = 1f / 24 };

    private static List<PlantPart> Build()
    {
        var parts = new List<PlantPart> { new(PlantRole.Base, -1, -1, 0, Vector3.Zero, 0, Rosette()) };
        // La grande tête, devant ; deux plus petites sur les côtés, vers l'arrière.
        Chain(parts, 0, 0, [At(0, 0, 0.12f), At(0.14f, 0.55f, 0.3f), At(0.04f, 1.08f, 0.3f), At(-0.04f, 1.55f, 0.12f), At(0, 1.82f, -0.12f)], 0.2f, 1);
        Chain(parts, 1, 2.15f, [At(0.04f, 0, -0.08f), At(0, 0.45f, -0.46f), At(0.04f, 0.82f, -0.54f), At(0, 1.02f, -0.7f)], 0.13f, 0.62f);
        Chain(parts, 2, -2.0f, [At(-0.04f, 0, -0.08f), At(0.02f, 0.3f, -0.44f), At(-0.03f, 0.55f, -0.56f), At(0, 0.68f, -0.74f)], 0.11f, 0.5f);
        return parts;
    }

    /// <summary>Une tige en tronçons, puis sa tête et ses deux mâchoires.</summary>
    private static void Chain(List<PlantPart> parts, int chain, float turn, Vector3[] joints, float thick, float size)
    {
        var parent = -1;
        for (var i = 0; i < joints.Length - 1; i++)
        {
            var m = Fresh();
            var (a, b) = (joints[i], joints[i + 1]);
            var t = thick * (1 - i * 0.13f);
            Segment(m, a, b, t, chain * 7 + i);
            parts.Add(new(PlantRole.Stem, parent, chain, i, a, parent < 0 ? turn : 0, m.Tris));
            parent = parts.Count - 1;
        }
        var hinge = joints[^1];
        var neck = Fresh();
        Collar(neck, hinge, size);
        parts.Add(new(PlantRole.Head, parent, chain, joints.Length - 1, hinge, 0, neck.Tris));
        var head = parts.Count - 1;
        foreach (var upper in (bool[])[true, false])
        {
            var m = Fresh();
            Jaw(m, hinge, size, upper, chain);
            parts.Add(new(upper ? PlantRole.UpperJaw : PlantRole.LowerJaw, head, chain, joints.Length, hinge, 0, m.Tris));
        }
    }

    /// <summary>Un tronçon de tige : cannelures, taches, un nœud, deux épines et parfois une petite feuille.</summary>
    private static void Segment(Model m, Vector3 a, Vector3 b, float thick, int salt)
    {
        Paint Bark(Pixel px) => Grain(px.X / 2, px.Y, salt, 11) == 0 ? Freckle
            : (px.Y + (int)px.Face) % 3 == 0 ? StemDark
            : Grain(px.X, px.Y, salt + 1, 6) == 0 ? StemLight : Stem;
        var way = Vector3.Normalize(b - a);
        // Deux pavés croisés : la tige paraît ronde.
        m.Beam(Limb.Body, a - way * thick * 0.3f, b + way * thick * 0.2f, thick, thick * 0.66f, Bark);
        m.Beam(Limb.Body, a - way * thick * 0.25f, b + way * thick * 0.15f, thick * 0.66f, thick, Bark);
        m.Beam(Limb.Body, b - way * thick * 0.3f, b + way * thick * 0.15f, thick * 1.22f, thick * 1.22f,
            px => new Paint(Grain(px.X, px.Y, salt, 3) == 0 ? StemLight : StemDark));
        var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ));
        var back = Vector3.Cross(side, way);
        for (var i = 0; i < 4; i++)
        {
            var from = Vector3.Lerp(a, b, 0.2f + i * 0.19f);
            var out_ = (i % 2 == 0 ? side : -side) * (i < 2 ? 1 : 0.6f) + back * (i < 2 ? 0.2f : 0.9f);
            var root = from + out_ * thick * 0.4f;
            m.Beam(Limb.Body, root, root + (out_ * 0.8f + way * 0.5f) * thick * 0.7f, 0.035f, 0.035f, _ => ToothShade);
        }
        if (salt % 2 == 0)
        {
            var out_ = salt % 4 == 0 ? side : -side;
            Blade(m, Vector3.Lerp(a, b, 0.55f), Vector3.Normalize(out_ + way * 0.5f - back * 0.3f), 0.36f, 0.11f, -0.25f, salt);
        }
    }

    /// <summary>
    /// Une feuille en deux moitiés pliées le long de la nervure et en deux longueurs : elle monte puis retombe.
    /// </summary>
    private static void Blade(Model m, Vector3 root, Vector3 way, float length, float wide, float droop, int salt)
    {
        way = Vector3.Normalize(way);
        var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way));
        var mid = root + way * length * 0.55f;
        var next = Vector3.Normalize(way + Vector3.UnitY * droop * 2);
        Half(root, way, length * 0.55f, wide * 0.25f, wide, 0);
        Half(mid, next, length * 0.55f, wide, 0.01f, 0.55f);

        void Half(Vector3 from, Vector3 along, float len, float startWide, float endWide, float shade)
        {
            foreach (var flip in (float[])[-1, 1])
            {
                var across = Vector3.Normalize(side * flip + Vector3.UnitY * 0.35f);
                float belly = MathF.Max(startWide, endWide) * 1.05f;
                m.Sheet(Limb.Body, from, along, across,
                    [new(0, 0), new(len, 0), new(len, endWide * 0.5f), new(len * 0.5f, belly), new(0, startWide)],
                    (p, edge) =>
                    {
                        if (p.Y < 0.04f) return Vein;
                        // Des nervures en épi.
                        if (((int)((p.X - p.Y * 0.9f + shade) * 24) % 5 + 5) % 5 == 0) return LeafLight;
                        if (edge < 0.035f) return Grain((int)(p.X * 24), (int)(p.Y * 24), salt, 4) == 0 ? Freckle : LeafDark;
                        return flip < 0 ? Leaf : Pelt.Tone(Leaf, 1.12f);
                    });
            }
        }
    }

    /// <summary>Le pied : une motte, de grandes feuilles au sol, d'autres dressées et des vrilles.</summary>
    private static List<Tri> Rosette()
    {
        var m = Fresh();
        Func<Pixel, Paint> soil = px => Grain(px.X, px.Y, 3, 4) == 0 ? StemDark : Grain(px.X, px.Y, 5, 3) == 0 ? 0x5C4530 : Earth;
        m.Box(Limb.Body, At(0, 0.05f, 0), At(0.62f, 0.1f, 0.5f), soil);
        m.Box(Limb.Body, At(0, 0.06f, 0), At(0.46f, 0.12f, 0.66f), soil);
        m.Box(Limb.Body, At(0, 0.14f, 0.02f), At(0.34f, 0.14f, 0.34f), px => Grain(px.X, px.Y, 9, 3) == 0 ? StemDark : Stem);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.Tau / 8 + 0.25f;
            var way = At(MathF.Sin(angle), 0.42f, MathF.Cos(angle));
            Blade(m, At(way.X * 0.12f, 0.06f + i % 2 * 0.03f, way.Z * 0.12f), way, i % 2 == 0 ? 1.05f : 0.82f, i % 2 == 0 ? 0.27f : 0.2f, -0.3f, i);
        }
        for (var i = 0; i < 5; i++)
        {
            var angle = i * MathF.Tau / 5 + 0.9f;
            var way = At(MathF.Sin(angle) * 0.55f, 1, MathF.Cos(angle) * 0.55f);
            Blade(m, At(way.X * 0.2f, 0.08f, way.Z * 0.2f), way, 0.6f, 0.13f, -0.2f, 20 + i);
        }
        // Des vrilles qui s'enroulent au sol, avec une goutte qui luit au bout.
        for (var i = 0; i < 4; i++)
        {
            var angle = i * MathF.Tau / 4 + 0.6f;
            var from = At(MathF.Sin(angle) * 0.25f, 0.08f, MathF.Cos(angle) * 0.25f);
            for (var k = 1; k <= 6; k++)
            {
                var turn = angle + k * k * 0.07f;
                var to = from + At(MathF.Sin(turn), 0, MathF.Cos(turn)) * (0.17f - k * 0.012f) + At(0, k > 3 ? 0.05f : -0.01f, 0);
                m.Beam(Limb.Body, from, to, 0.05f - k * 0.005f, 0.05f - k * 0.005f, _ => k % 2 == 0 ? StemDark : Stem);
                from = to;
            }
            m.Box(Limb.Body, from, At(0.05f, 0.05f, 0.05f), _ => new Paint(Nectar, true));
        }
        return m.Tris;
    }

    /// <summary>Le col derrière la tête : des sépales pointus qui s'ouvrent autour de la charnière.</summary>
    private static void Collar(Model m, Vector3 hinge, float size)
    {
        m.Box(Limb.Body, hinge + At(0, 0, 0.09f) * size, At(0.34f, 0.3f, 0.24f) * size,
            px => Grain(px.X, px.Y, 31, 4) == 0 ? StemDark : Stem);
        // Le fond de la gorge, pour ne pas voir le ciel à travers la gueule ouverte.
        m.Box(Limb.Body, hinge + At(0, 0, -0.03f) * size, At(0.4f, 0.26f, 0.06f) * size, _ => Throat);
        for (var i = 0; i < 7; i++)
        {
            var angle = i * MathF.Tau / 7 + 0.2f;
            var way = At(MathF.Cos(angle), MathF.Sin(angle), 0.45f);
            var side = Vector3.Normalize(At(-MathF.Sin(angle), MathF.Cos(angle), 0));
            var len = (i % 2 == 0 ? 0.46f : 0.34f) * size;
            m.Sheet(Limb.Body, hinge + At(way.X, way.Y, 0.9f) * 0.11f * size, Vector3.Normalize(way), side,
                [new(0, -0.09f * size), new(len * 0.45f, -0.08f * size), new(len, 0), new(len * 0.45f, 0.08f * size), new(0, 0.09f * size)],
                (p, edge) => MathF.Abs(p.Y) < 0.025f ? Vein : edge < 0.03f || p.X > len * 0.75f ? Freckle : p.Y > 0 ? LeafLight : Leaf);
        }
    }

    /// <summary>
    /// Une mâchoire : une coque bombée faite de tranches, rouge dedans, tachetée dehors, bordée de grandes dents.
    /// </summary>
    private static void Jaw(Model m, Vector3 hinge, float size, bool upper, int chain)
    {
        var up = upper ? 1f : -1f;
        float[] wide = [0.46f, 0.72f, 0.84f, 0.84f, 0.72f, 0.5f, 0.28f];
        float[] high = [0.24f, 0.36f, 0.42f, 0.4f, 0.32f, 0.22f, 0.13f];
        const float step = 0.13f;
        Vector3 P(float x, float y, float z) => hinge + At(x, y * up, -z) * size;

        for (var i = 0; i < wide.Length; i++)
        {
            var slice = i;
            var (w, h) = (wide[i], high[i] * (upper ? 1 : 0.72f));
            var z = 0.06f + i * step;
            Paint Outside(Pixel px)
            {
                var side = px.Face is Face.Left or Face.Right;
                // La lèvre : la rangée qui touche la gueule.
                var row = side ? (upper ? px.Y : px.Rows - 1 - px.Y) : -1;
                if (row == 0) return Lip;
                if (row == 1) return SkinLight;
                if (Grain((px.X + slice * 3) / 2, px.Y / 2 + (int)px.Face * 9, 40 + chain, 7) == 0) return Spot;
                var vein = side ? (px.X + px.Y * 2 + slice) % 7 == 0 : px.Y % 4 == 1;
                if (vein) return SkinDark;
                return Grain(px.X, px.Y + slice, 41, 5) == 0 ? SkinLight : Skin;
            }
            // Le dedans : le bord clair, des veines, le fond presque noir vers la gorge.
            Paint Inside(Pixel px)
            {
                var edge = Math.Min(px.Y, px.Rows - 1 - px.Y);
                if (edge == 0) return Lip;
                if (edge == 1) return SkinLight;
                if (slice == 0) return Throat;
                if (slice == 1) return FleshDark;
                if (px.Y == px.Rows / 2) return FleshDark;
                if (Grain(px.X + slice, px.Y, 50 + chain, 9) == 0) return new(Spot, true);
                return (px.Y + px.X / 2) % 4 == 0 ? FleshDark : Flesh;
            }
            var mouth = upper ? Face.Bottom : Face.Top;
            m.Box(Limb.Body, P(0, h * 0.22f, z), At(w, h * 0.44f, step + 0.004f) * size,
                px => px.Face == mouth ? Inside(px) : Outside(px));
            m.Box(Limb.Body, P(0, h * 0.62f, z), At(w * 0.76f, h * 0.4f, step) * size, Outside);
            m.Box(Limb.Body, P(0, h * 0.9f, z), At(w * 0.42f, h * 0.2f, step - 0.004f) * size, Outside);
        }

        // Les dents : celles du haut et du bas sont décalées, elles s'emboîtent.
        var shift = upper ? 0 : 0.065f;
        foreach (var side in (float[])[-1, 1])
        for (var i = 0; i < 6; i++)
        {
            var z = 0.2f + i * 0.13f + shift;
            var k = Math.Clamp((int)MathF.Round((z - 0.06f) / step), 0, wide.Length - 1);
            var x = side * (wide[k] / 2 - 0.035f);
            Fang(P(x, 0.04f, z), P(x + side * 0.07f, -0.08f, z + 0.01f), P(x + side * 0.045f, -(i % 2 == 0 ? 0.23f : 0.18f), z + 0.02f), 0.062f);
        }
        var front = 0.06f + (wide.Length - 1) * step + step / 2;
        foreach (var x in upper ? (float[])[-0.09f, 0.09f] : [-0.03f, 0.03f])
            Fang(P(x, 0.04f, front - 0.04f), P(x, -0.08f, front + 0.04f), P(x, -0.21f, front + 0.02f), 0.06f);

        void Fang(Vector3 root, Vector3 bend, Vector3 tip, float thick)
        {
            m.Beam(Limb.Body, root, bend, thick * size, thick * size, px => px.Along < 0.35f ? ToothShade : Tooth);
            m.Beam(Limb.Body, bend, tip, thick * 0.55f * size, thick * 0.55f * size, _ => Tooth);
        }

        if (upper)
        {
            // Des piquants sur le dessus et des gouttes de nectar sous le palais.
            for (var i = 1; i < 6; i++)
            {
                var z = 0.06f + i * step;
                m.Beam(Limb.Body, P(0, high[i] * 0.96f, z), P(i % 2 == 0 ? 0.05f : -0.05f, high[i] + 0.13f, z - 0.05f), 0.04f * size, 0.04f * size,
                    px => px.Along > 0.6f ? Spot : SkinDark);
            }
            foreach (var (x, z) in ((float, float)[])[(-0.17f, 0.34f), (0.14f, 0.52f), (-0.07f, 0.66f)])
            {
                m.Beam(Limb.Body, P(x, 0.01f, z), P(x, -0.07f, z), 0.014f * size, 0.014f * size, _ => SkinLight);
                m.Box(Limb.Body, P(x, -0.085f, z), At(0.045f, 0.045f, 0.045f) * size, _ => new Paint(Nectar, true));
            }
        }
        else
        {
            // La langue, fourchue.
            Vector3[] tongue = [P(0, -0.02f, 0.14f), P(0.02f, 0.06f, 0.38f), P(-0.02f, 0.06f, 0.6f)];
            for (var i = 0; i < 2; i++)
                m.Beam(Limb.Body, tongue[i], tongue[i + 1], (0.17f - i * 0.04f) * size, 0.05f * size,
                    px => px.Face == Face.Top && px.Y == px.Rows / 2 ? FleshDark : SkinLight);
            foreach (var fork in (float[])[-1, 1])
                m.Beam(Limb.Body, tongue[2], P(fork * 0.09f, 0.1f, 0.76f), 0.06f * size, 0.04f * size, _ => SkinLight);
        }
    }

    /// <summary>De combien la tête plonge après un claquement (0 à 1).</summary>
    public static float Lunge(float snap) =>
        snap < 0 ? 0 : snap < 0.09f ? snap / 0.09f : snap < 0.22f ? 1 : Math.Max(0, 1 - (snap - 0.22f) / 0.38f);

    /// <summary>L'ouverture de la gueule : 0 fermée, 1 grande ouverte.</summary>
    public static float Gape(in PlantMood mood, int chain)
    {
        var breath = 0.2f + 0.09f * MathF.Sin(mood.Time * 1.3f + chain * 2.1f);
        var open = float.Lerp(breath, 1, mood.Attention);
        var t = mood.Snap;
        if (t < 0 || t > SnapEvery) return open;
        // Fermeture brutale, mâchoires serrées, puis elles se rouvrent.
        if (t < 0.06f) return open * (1 - t / 0.06f);
        if (t < 0.24f) return 0;
        return open * Math.Min(1, (t - 0.24f) / (SnapEvery - 0.24f));
    }

    /// <summary>La rotation d'un morceau : (bascule, orientation, roulis), dans cet ordre Y puis X puis Z.</summary>
    public static Vector3 Pose(PlantPart part, in PlantMood mood)
    {
        if (part.Role == PlantRole.Base) return Vector3.Zero;
        var (t, c, s) = (mood.Time, part.Chain, part.Step);
        var lunge = Lunge(mood.Snap);
        var stems = c == 0 ? 4 : 3;
        switch (part.Role)
        {
            case PlantRole.Stem:
                return new(
                    MathF.Sin(t * 0.83f + s * 0.9f + c * 2) * 0.045f - lunge * 0.17f - mood.Attention * 0.03f,
                    mood.Aim * 0.55f / stems + MathF.Sin(t * 0.47f + s + c) * 0.035f,
                    MathF.Sin(t * 0.69f + s * 0.7f + c * 1.7f) * 0.055f);
            case PlantRole.Head:
                return new(
                    MathF.Sin(t * 1.1f + c * 3) * 0.08f - mood.Attention * 0.1f - lunge * 0.22f,
                    mood.Aim * 0.45f + MathF.Sin(t * 0.53f + c * 4) * 0.12f * (1 - mood.Attention),
                    MathF.Sin(t * 0.77f + c) * 0.09f * (1 - lunge));
            case PlantRole.UpperJaw:
                return new(Gape(mood, c) * 0.72f, 0, 0);
            default:
                return new(-Gape(mood, c) * 0.42f, 0, 0);
        }
    }

    /// <summary>Le placement d'un morceau par rapport à son porteur (ou au pied de la plante).</summary>
    public static Matrix4x4 Local(PlantPart part, in PlantMood mood)
    {
        var turn = Pose(part, mood);
        var origin = part.Parent < 0 ? part.Pivot : part.Pivot - Parts[part.Parent].Pivot;
        var rest = Matrix4x4.CreateFromYawPitchRoll(turn.Y, turn.X, turn.Z);
        // La tige entière est d'abord tournée vers son côté.
        if (part.Parent >= 0 || part.Role == PlantRole.Base) return rest * Matrix4x4.CreateTranslation(origin);
        return rest * Matrix4x4.CreateTranslation(origin) * Matrix4x4.CreateRotationY(part.Turn);
    }

    /// <summary>Toute la plante figée dans une pose, pour la voir de loin ou la mesurer.</summary>
    public static List<Tri> Frozen(in PlantMood mood)
    {
        var world = new Matrix4x4[Parts.Count];
        var all = new List<Tri>();
        for (var i = 0; i < Parts.Count; i++)
        {
            var part = Parts[i];
            var local = Local(part, mood);
            var at = world[i] = part.Parent < 0 ? local : local * world[part.Parent];
            foreach (var tri in part.Tris)
                all.Add(tri with
                {
                    A = Vector3.Transform(tri.A - part.Pivot, at),
                    B = Vector3.Transform(tri.B - part.Pivot, at),
                    C = Vector3.Transform(tri.C - part.Pivot, at),
                });
        }
        return all;
    }
}
