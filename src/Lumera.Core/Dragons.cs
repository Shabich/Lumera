using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Le dragon carmin, boss des Pics de Brume : quatre fois la fée-dragon. Une couronne de cornes d'ivoire,
/// une mâchoire qui s'ouvre, un poitrail de braise et des ailes à bras, avant-bras, poignet et longs doigts.
/// Dessiné directement en blocs (quatre pixels par bloc), la tête vers -Z, les pieds à zéro.
/// </summary>
public static partial class Creatures
{
    private const int WyrmRed = 0xAE202C, WyrmBright = 0xD6433A, WyrmBack = 0x72121F, WyrmNight = 0x42080F, WyrmInk = 0x1E0409,
        WyrmBelly = 0xE6A05C, WyrmCream = 0xFFD490, WyrmSeam = 0xA85A34, WyrmHorn = 0x2C1C22, WyrmRing = 0x503840,
        WyrmIvory = 0xEEE0C4, WyrmShade = 0xBCA684, WyrmFire = 0xFFB648, WyrmFlame = 0xFF6A22, WyrmSpark = 0xFFF0B0,
        WyrmSail = 0x8A1522, WyrmMouth = 0x5A0A14;

    // Les appuis de l'aile droite, vus du dessus (écart au milieu, z) : épaule, coude, poignet, bouts des
    // trois doigts, puis où la voile rejoint le corps.
    private static Vector2 WingS => new(3.2f, -4);
    private static Vector2 WingE => new(13, -0.5f);
    private static Vector2 WingW => new(22, -7);
    private static Vector2 WingT1 => new(41, -5.5f);
    private static Vector2 WingT2 => new(37, 8);
    private static Vector2 WingT3 => new(26, 15.5f);
    private static Vector2 WingP => new(13, 13);

    /// <summary>
    /// La tête du grand dragon à montrer : 0 l'actuelle ; 1 royale, 2 prédateur, 3 bélier, 4 ancienne,
    /// 5 ancienne aux yeux de l'actuelle (voir
    /// DragonHeads.cs). À régler avant d'afficher quoi que ce soit ; les autres partiront après le choix.
    /// </summary>
    public static int DragonHead { get; set; }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, CreatureModel> Heads = new();

    private static CreatureModel GreatDragon() => GreatDragon(0);

    private static CreatureModel GreatDragon(int head)
    {
        var m = new Model { Dot = 0.25f };
        var solids = new List<GiantDeck.Solid>();
        static Vector3 P(float x, float y, float z) => new(x, y, z);

        // Un volume sur lequel on marche et contre lequel on se cogne.
        void Hard(Limb limb, Vector3 from, Vector3 to, float width, float height, Func<Pixel, Paint> paint)
        {
            m.Beam(limb, from, to, width, height, paint);
            var d = Vector3.Normalize(to - from);
            solids.Add(new(limb, (from + to) / 2, Quaternion.CreateFromYawPitchRoll(MathF.Atan2(d.X, d.Z), -MathF.Asin(d.Y), 0),
                new(width / 2, height / 2, (to - from).Length() / 2)));
        }

        // Une grande épine plate de la crête, plus un socle de corne.
        void Blade(Limb limb, Vector3 root, Vector3 lean, float length, float width)
        {
            var tip = root + Vector3.Normalize(lean) * length;
            var across = Vector3.Cross(Vector3.UnitX, Vector3.Normalize(lean));
            m.Flap(limb, root - Vector3.Normalize(lean) * 0.4f, tip, across, width,
                (t, s, edge) => t > 0.74f ? WyrmIvory : t > 0.66f ? WyrmShade : edge < 0.2f ? WyrmRing : MathF.Abs(s) < 0.14f ? WyrmSail : WyrmHorn);
            m.Beam(limb, root - P(0, 0.3f, 0), root + Vector3.Normalize(lean) * length * 0.3f, width * 0.32f, width * 0.45f, Pelt.Solid(WyrmHorn, WyrmRing, 7));
        }

        // Une plaque du ventre, qui luit entre ses bords.
        Func<Pixel, Paint> Furnace(int salt) => px =>
            px.Face is Face.Top or Face.Bottom or Face.Near or Face.Far && px.Y % 2 == 0 && Pelt.Grain(px.X / 2, px.Y / 2, salt, 3) == 0
                ? new Paint(Pelt.Grain(px.X / 2, px.Y, salt, 2) == 0 ? WyrmFire : WyrmFlame, true)
                : px.X % 5 == 0 || px.Y == 0 ? WyrmSeam : px.Y == px.Rows - 1 ? WyrmCream : WyrmBelly;

        // ---------- Le corps : un poitrail énorme, la taille fine, des hanches puissantes ----------
        m.Pivots[Limb.Body] = P(0, 12, 0);
        Hard(Limb.Body, P(0, 12.6f, -7.5f), P(0, 12.4f, -0.5f), 7, 7, WyrmHide(1));
        Hard(Limb.Body, P(0, 12.1f, -1.2f), P(0, 11.9f, 3.8f), 5.2f, 5.4f, WyrmHide(2));
        Hard(Limb.Body, P(0, 11.9f, 3), P(0, 12.2f, 8.6f), 6.2f, 6, WyrmHide(3));
        m.Beam(Limb.Body, P(0, 15.9f, -6.6f), P(0, 15.6f, -1.4f), 4.6f, 1.1f, WyrmHide(4));
        m.Beam(Limb.Body, P(0, 14.8f, 3.6f), P(0, 14.9f, 8), 4, 1, WyrmHide(5));
        // Le bréchet et le fourneau : des plaques qui se chevauchent du cou jusqu'à la queue.
        for (var i = 0; i < 6; i++)
            m.Beam(Limb.Body, P(0, 9.6f + i * 0.85f, -7.7f - i * 0.05f + (i == 5 ? 0.3f : 0)), P(0, 9.9f + i * 0.85f, -7.2f), 5.2f - i * 0.42f, 0.8f, Furnace(11 + i));
        for (var i = 0; i < 12; i++)
        {
            var z = -7 + i * 1.3f;
            var (width, low) = z < -1 ? (5f, 9f) : z < 3.4f ? (3.6f, 9.25f) : (4.4f, 8.85f);
            m.Beam(Limb.Body, P(0, low + 0.12f, z), P(0, low - 0.14f, z + 1.35f), width, 0.55f, Furnace(21 + i));
        }
        // La crête du dos.
        for (var i = 0; i < 9; i++)
        {
            var z = -6.8f + i * 1.85f;
            var y = z < -1.4f ? 16.3f : z < 3.4f ? 14.6f : 15.2f;
            var tall = i < 3 ? 3.4f + i * 0.35f : 3.9f - (i - 3) * 0.3f;
            Blade(Limb.Body, P(0, y, z), P(0, 1, 0.75f), tall, 1.8f);
        }
        foreach (var side in (float[])[-1, 1])
        {
            // Armure des épaules et des hanches, avec leurs épines.
            m.Beam(Limb.Body, P(side * 3.55f, 15, -7), P(side * 3.3f, 14.4f, -2.2f), 1.5f, 2.2f, WyrmPlate(31));
            m.Beam(Limb.Body, P(side * 4, 13.4f, -6), P(side * 3.8f, 12.9f, -3), 0.9f, 1.8f, WyrmPlate(32));
            m.Beam(Limb.Body, P(side * 3.15f, 14, 4), P(side * 2.95f, 13.8f, 7.6f), 1.2f, 2, WyrmPlate(33));
            for (var i = 0; i < 3; i++)
                Horns(m, Limb.Body, 0.75f - i * 0.1f, P(side * 3.7f, 15.6f - i * 0.25f, -5.8f + i * 1.5f),
                    P(side * (5 - i * 0.2f), 17 - i * 0.35f, -4.8f + i * 1.6f), P(side * (5.5f - i * 0.3f), 18.2f - i * 0.5f, -3.6f + i * 1.7f));
            Horns(m, Limb.Body, 0.6f, P(side * 3.3f, 14.6f, 5.6f), P(side * 4.4f, 15.7f, 6.8f), P(side * 4.8f, 16.4f, 8.2f));
            // Des balafres de braise sur les côtes.
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Body, P(side * 3.52f, 13.2f - i * 0.15f, -4.6f + i * 1.25f), P(side * 3.52f, 10.9f, -3.9f + i * 1.25f), 0.18f, 0.32f,
                    px => new Paint(px.X % 3 == 0 ? WyrmFire : WyrmFlame, true));
        }

        // ---------- Le cou : trois tronçons, la gorge en plaques, la crête ----------
        Vector3[] neck = WyrmNeck;
        float[] girth = [4.1f, 3.4f, 2.9f];
        for (var i = 0; i < 3; i++)
        {
            var joint = Spine.NeckJoints[i];
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            var back = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            if (back.Z < 0) back = -back;
            m.Pivots[joint] = neck[i];
            Hard(joint, neck[i] - d * 0.7f, neck[i + 1] + d * 0.7f, girth[i], girth[i] * 1.08f, WyrmHide(40 + i));
            var length = Vector3.Distance(neck[i], neck[i + 1]);
            var plates = (int)MathF.Round(length / 1.15f);
            for (var k = 0; k < plates; k++)
            {
                var at = Vector3.Lerp(neck[i], neck[i + 1], (k + 0.5f) / plates) - back * girth[i] * 0.55f;
                m.Beam(joint, at - d * 0.7f - back * 0.12f, at + d * 0.55f + back * 0.08f, girth[i] * 0.66f, 0.5f, Furnace(45 + i * 4 + k));
            }
            foreach (var t in (float[])[0.2f, 0.72f])
            {
                var root = Vector3.Lerp(neck[i], neck[i + 1], t) + back * girth[i] * 0.55f;
                Blade(joint, root, back + d * 0.7f, 2.9f - i * 0.35f - t * 0.25f, 1.35f - i * 0.12f);
            }
            foreach (var side in (float[])[-1, 1])
                m.Beam(joint, Vector3.Lerp(neck[i], neck[i + 1], 0.1f) + P(side * girth[i] * 0.52f, 0, 0) + back * 0.4f,
                    Vector3.Lerp(neck[i], neck[i + 1], 0.85f) + P(side * girth[i] * 0.5f, 0, 0) + back * 0.4f, 0.4f, girth[i] * 0.5f, WyrmPlate(50 + i));
        }

        // ---------- La tête et sa mâchoire ----------
        m.Pivots[Limb.Skull] = neck[3];
        m.Pivots[Limb.Jaw] = P(0, 21.9f, -13.4f);
        // Le même volume solide pour toutes les têtes.
        Hard(Limb.Skull, P(0, 23.6f, -12.4f), P(0, 23.5f, -16.8f), 4.2f, 3.4f, WyrmHide(60, false));
        switch (head)
        {
            case 1: RoyalHead(m); break;
            case 2: HunterHead(m); break;
            case 3: RamHead(m); break;
            case 4: ElderHead(m); break;
            case 5: ElderHead(m, currentEyes: true); break;
            default: CurrentHead(m); break;
        }

        // ---------- La queue et sa lame ----------
        Vector3[] tail = WyrmTail;
        float[] thick = [4.6f, 3.9f, 3.3f, 2.75f, 2.3f, 1.95f, 1.65f, 1.4f, 1.2f, 1, 0.85f];
        for (var i = 0; i < thick.Length; i++)
        {
            var limb = Spine.TailJoint(i);
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            if (i == 0 || i >= 3) m.Pivots[limb] = tail[i];
            Hard(limb, tail[i] - d * thick[i] * 0.22f, tail[i + 1] + d * thick[i] * 0.22f, thick[i], thick[i], WyrmHide(90 + i));
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var mid = Vector3.Lerp(tail[i], tail[i + 1], 0.45f);
            m.Beam(limb, mid - up * thick[i] * 0.52f - d * 1.1f, mid - up * thick[i] * 0.52f + d * 1, thick[i] * 0.62f, 0.35f, Furnace(100 + i));
            Blade(limb, mid + up * thick[i] * 0.45f, up + d * 0.8f, 2.6f - i * 0.17f, 1.4f - i * 0.07f);
        }
        var end = tail[^1];
        var last = Spine.TailJoint(thick.Length - 1);
        var out_ = Vector3.Normalize(tail[^1] - tail[^2]);
        var rise = Vector3.Normalize(Vector3.Cross(out_, Vector3.UnitX));
        if (rise.Y < 0) rise = -rise;
        // Un fer de lance debout, et deux crochets sur les côtés.
        m.Sheet(last, end - out_ * 0.3f, out_, rise,
            [new(0, 0.4f), new(1.2f, 1.9f), new(0.9f, 0.75f), new(2.4f, 1.55f), new(5.2f, 0), new(2.4f, -1.55f), new(0.9f, -0.75f), new(1.2f, -1.9f), new(0, -0.4f)],
            (p, edge) => edge < 0.25f ? WyrmIvory : MathF.Abs(p.Y) < 0.18f && p.X < 4 ? new Paint(WyrmFire, true) : p.X > 3.4f ? WyrmShade : WyrmNight);
        foreach (var side in (float[])[-1, 1])
            Horns(m, last, 0.7f, end - out_ * 1.2f, end + P(side * 1.6f, 0.2f, -0.1f), end + P(side * 2.2f, 0.6f, 1.2f));

        Wings(m);
        WyrmLegs(m, solids);

        return new(Species.Dragon, "Dragon carmin",
            "Boss des Pics de Brume, quatre fois la fée-dragon. Posé, il accepte un ragoût et laisse une écaille.", 4, 14, m.Pivots)
        {
            Triangles = m.Tris,
            Solids = solids,
        };
    }

    /// <summary>Une corne en tronçons annelés, à la pointe d'ivoire.</summary>
    private static void Horns(Model m, Limb limb, float wide, params Vector3[] points)
    {
        for (var i = 0; i + 1 < points.Length; i++)
        {
            var thick = wide * (1 - i * 0.22f);
            var d = Vector3.Normalize(points[i + 1] - points[i]);
            m.Beam(limb, points[i] - d * thick * 0.2f, points[i + 1] + d * thick * 0.15f, thick, thick,
                i + 2 == points.Length ? WyrmBone() : px => px.X % 4 == 0 ? WyrmRing : px.Face == Face.Top ? WyrmRing : WyrmHorn);
        }
    }

    /// <summary>L'œil de la tête actuelle et son arcade, d'un côté.</summary>
    private static void CurrentEye(Model m, float side)
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        // L'œil : un globe qui luit, la pupille fendue, sous une arcade lourde.
        m.Box(Limb.Skull, P(side * 2.14f, 24.05f, -15.35f), P(0.24f, 1.25f, 1.9f), px =>
        {
            if (px.Face is not (Face.Left or Face.Right)) return WyrmInk;
            var u = (px.X + 0.5f) / px.Columns - 0.5f;
            var v = (px.Y + 0.5f) / px.Rows - 0.5f;
            if (px.X == 0 || px.X == px.Columns - 1 || px.Y == 0 || px.Y == px.Rows - 1) return WyrmInk;
            if (MathF.Abs(u + 0.06f) < 0.08f) return 0x1A0206;
            if (px.X == 1 && px.Y == px.Rows - 2) return new(0xFFFFFF, true);
            return new(MathF.Abs(v) > 0.18f || MathF.Abs(u) > 0.28f ? WyrmFlame : WyrmSpark, true);
        });
        m.Beam(Limb.Skull, P(side * 2.05f, 25.15f, -16.7f), P(side * 2.35f, 25.45f, -13.6f), 0.9f, 0.75f, WyrmPlate(72));
    }

    private static void CurrentHead(Model m)
    {
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        m.Beam(Limb.Skull, P(0, 25.3f, -12.8f), P(0, 25.1f, -16), 2.6f, 0.7f, WyrmPlate(61));
        // Le mufle, un peu busqué.
        m.Beam(Limb.Skull, P(0, 23.25f, -16.4f), P(0, 23, -19.2f), 3, 2, WyrmHide(62, false));
        m.Beam(Limb.Skull, P(0, 23.15f, -19), P(0, 22.95f, -21.4f), 2.5f, 1.75f, WyrmHide(63, false));
        for (var i = 0; i < 4; i++)
            m.Beam(Limb.Skull, P(0, 24.45f - i * 0.12f, -16.7f - i * 1.05f), P(0, 24.2f - i * 0.12f, -17.6f - i * 1.05f), 1.1f - i * 0.1f, 0.4f, WyrmPlate(64 + i));
        // Le palais, rouge sombre.
        m.Beam(Limb.Skull, P(0, 22.14f, -14.5f), P(0, 22.02f, -20.8f), 2, 0.22f, px => Pelt.Grain(px.X / 2, px.Y, 66, 4) == 0 ? WyrmSail : WyrmMouth);
        Horns(m, Limb.Skull, 0.75f, P(0, 23.8f, -20.7f), P(0, 25.2f, -20.6f), P(0, 26.2f, -19.7f));
        foreach (var side in (float[])[-1, 1])
        {
            // La narine fumante.
            m.Box(Limb.Skull, P(side * 0.75f, 23.95f, -20.9f), P(0.7f, 0.45f, 0.9f), px =>
                px.Face == Face.Near ? px.X is 1 && px.Y is 0 or 1 ? new Paint(WyrmFlame, true) : (Paint)WyrmInk : WyrmBack);
            // Les crocs du haut.
            for (var i = 0; i < 6; i++)
            {
                var z = -20.8f + i * 1.05f;
                var fang = i == 0 ? 1.15f : i == 3 ? 0.95f : 0.6f;
                m.Beam(Limb.Skull, P(side * (1.02f + i * 0.04f), 22.3f, z), P(side * (1.06f + i * 0.04f), 22.3f - fang, z - 0.12f), 0.26f, 0.3f,
                    px => px.Along > 0.55f ? 0xFFF6E2 : WyrmShade);
            }
            // La joue et ses pointes.
            m.Beam(Limb.Skull, P(side * 2.05f, 22.5f, -13), P(side * 1.75f, 22.55f, -16.6f), 0.7f, 1.2f, WyrmPlate(70));
            for (var i = 0; i < 3; i++)
                Horns(m, Limb.Skull, 0.55f - i * 0.08f, P(side * 2.1f, 22.6f - i * 0.45f, -13.2f - i * 0.6f),
                    P(side * (3.1f - i * 0.25f), 22.2f - i * 0.65f, -11.8f - i * 0.5f), P(side * (3.4f - i * 0.3f), 22.3f - i * 0.8f, -10.4f - i * 0.4f));
            CurrentEye(m, side);
            // La couronne : deux grandes cornes, deux moyennes, et la petite de l'arcade.
            Horns(m, Limb.Skull, 1.35f, P(side * 1.35f, 25, -13.8f), P(side * 2.5f, 26.9f, -11.6f), P(side * 3.3f, 28, -8.8f), P(side * 3.6f, 28.3f, -5.8f), P(side * 3.5f, 29.1f, -3.4f));
            Horns(m, Limb.Skull, 0.9f, P(side * 2, 24.2f, -12.9f), P(side * 3.7f, 24.8f, -10.8f), P(side * 4.7f, 25.6f, -8.6f), P(side * 4.9f, 26.8f, -7));
            Horns(m, Limb.Skull, 0.5f, P(side * 2.2f, 25.5f, -15.4f), P(side * 2.7f, 26.7f, -14.6f), P(side * 2.8f, 27.5f, -13.4f));
            // La collerette.
            m.Sheet(Limb.Skull, P(side * 1.9f, 23.2f, -12.6f), Vector3.Normalize(P(side * 0.55f, 0, 0.83f)), Vector3.UnitY,
                [new(0, 1.4f), new(1.8f, 2.4f), new(1.6f, 1.3f), new(3.6f, 1.2f), new(2.4f, 0.2f), new(3.7f, -1), new(2, -0.9f), new(2.2f, -2.4f), new(0, -1.5f)],
                (p, edge) => edge < 0.22f ? WyrmNight : MathF.Abs(MathF.IEEERemainder(MathF.Atan2(p.Y, p.X), 0.45f)) * p.Length() < 0.14f ? WyrmHorn
                    : p.Length() < 1.3f ? WyrmBright : WyrmSail);
        }

        // ---------- La mâchoire du bas ----------
        m.Beam(Limb.Jaw, P(0, 21.45f, -12.9f), P(0, 21.1f, -16.8f), 3, 1.1f, WyrmHide(80, false));
        m.Beam(Limb.Jaw, P(0, 21.1f, -16.4f), P(0, 20.95f, -20.8f), 2.3f, 0.85f, WyrmHide(81, false));
        m.Beam(Limb.Jaw, P(0, 21.65f, -14), P(0, 21.45f, -20), 1.3f, 0.18f, px => px.Y == px.Rows / 2 ? WyrmFlame : 0xC83848);
        m.Beam(Limb.Jaw, P(0, 21.75f, -13.6f), P(0, 21.7f, -15), 2.2f, 0.3f, px => new Paint(Pelt.Grain(px.X, px.Y, 82, 3) == 0 ? WyrmSpark : WyrmFlame, true));
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 5; i++)
            {
                var z = -20.4f + i * 1.15f;
                var fang = i == 0 ? 0.9f : 0.5f;
                m.Beam(Limb.Jaw, P(side * (0.98f + i * 0.05f), 21.2f, z), P(side * (1 + i * 0.05f), 21.3f + fang, z), 0.24f, 0.26f,
                    px => px.Along > 0.55f ? 0xFFF6E2 : WyrmShade);
            }
            Horns(m, Limb.Jaw, 0.4f, P(side * 1.2f, 21, -16), P(side * 1.7f, 20.2f, -14.8f), P(side * 1.8f, 19.9f, -13.6f));
        }
        Horns(m, Limb.Jaw, 0.45f, P(0, 20.7f, -20), P(0, 19.8f, -19.4f), P(0, 19.3f, -18.4f));
    }

    private static Vector3[] WyrmNeck => [new(0, 13.2f, -6.2f), new(0, 17.2f, -9.6f), new(0, 21, -11), new(0, 23.2f, -13.2f)];

    private static Vector3[] WyrmTail =>
    [
        new(0, 12, 7.4f), new(0, 10.6f, 10.2f), new(0, 8.9f, 12.8f), new(0, 7.1f, 15.3f), new(0, 5.4f, 17.8f), new(0, 4.1f, 20.3f),
        new(0, 3.3f, 22.7f), new(0, 3.1f, 25), new(0, 3.4f, 27.1f), new(0, 4.1f, 29), new(0, 5.2f, 30.6f), new(0, 6.6f, 31.8f),
    ];

    private static Func<Pixel, Paint> WyrmBone() => px => px.Along > 0.45f ? (Pelt.Grain(px.X, px.Y, 8, 6) == 0 ? WyrmShade : WyrmIvory) : WyrmShade;

    /// <summary>De grandes écailles imbriquées, le dos sombre, une bande claire sur le bas des flancs.</summary>
    private static Func<Pixel, Paint> WyrmHide(int salt, bool lights = true) => px =>
    {
        if (px.Face == Face.Bottom) return px.X % 5 == 0 ? WyrmSeam : WyrmBelly;
        const int Wide = 5, High = 4;
        var row = px.Y / High;
        var x = px.X + row % 2 * 2;
        int u = x % Wide, v = px.Y % High;
        var grain = Pelt.Grain(x / Wide, row, salt, 7);
        var low = (px.Y + 0.5f) / px.Rows;
        var side = px.Face is Face.Left or Face.Right;
        if (side && low < 0.14f) return px.X % 5 == 0 ? WyrmSeam : WyrmBelly;
        var tone = px.Face == Face.Top || side && low > 0.74f ? WyrmBack : side && low < 0.3f ? WyrmBright : WyrmRed;
        // Quelques écailles encore chaudes.
        if (lights && side && grain == 6 && low is > 0.35f and < 0.55f && Pelt.Grain(x / Wide, row, salt + 1, 4) == 0 && v == 1 && u is 2 or 3)
            return new(WyrmFlame, true);
        if (v == 0 || u == 0 && v < 3) return Pelt.Tone(tone, 0.72f);
        if (v == High - 1) return Pelt.Tone(tone, 1.14f);
        return grain == 0 ? Pelt.Tone(tone, 0.84f) : grain == 1 ? Pelt.Tone(tone, 1.08f) : tone;
    };

    /// <summary>Les plaques d'armure : de la corne sombre aux bords clairs.</summary>
    private static Func<Pixel, Paint> WyrmPlate(int salt) => px =>
        px.Face == Face.Top ? px.X % 4 == 0 ? WyrmHorn : px.Y == px.Rows / 2 ? WyrmRing : WyrmNight
        : px.Y == px.Rows - 1 ? WyrmRing : px.X % 5 == 0 ? WyrmInk : Pelt.Grain(px.X / 2, px.Y / 2, salt, 4) == 0 ? WyrmHorn : WyrmNight;

    // ---------- Les ailes ----------
    private static void Wings(Model m)
    {
        foreach (var side in (float[])[-1, 1])
        {
            var arm = side < 0 ? Limb.WingL : Limb.WingR;
            var fore = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            var hand = side < 0 ? Limb.HandL : Limb.HandR;
            var first = side < 0 ? Limb.FingerAL : Limb.FingerAR;
            var second = side < 0 ? Limb.FingerBL : Limb.FingerBR;
            Vector3 At(Vector2 v, float y = 14) => new(side * v.X, y, v.Y);
            m.Pivots[arm] = At(WingS, 13.8f);
            m.Pivots[fore] = At(WingE);
            m.Pivots[hand] = m.Pivots[first] = m.Pivots[second] = At(WingW);

            void Bone(Limb limb, Vector3 from, Vector3 to, float thick)
            {
                var d = Vector3.Normalize(to - from);
                m.Beam(limb, from - d * thick * 0.3f, to + d * thick * 0.3f, thick, thick, px =>
                    px.Face == Face.Top ? px.X % 4 == 0 ? WyrmHorn : WyrmBright
                    : px.X % 6 == 0 ? WyrmNight : Pelt.Grain(px.X / 2, px.Y / 2, 130, 5) == 0 ? WyrmBack : WyrmRed);
            }
            void Claw(Limb limb, Vector3 root, Vector3 bend, Vector3 tip, float thick)
            {
                m.Beam(limb, root, bend, thick, thick, Pelt.Solid(WyrmIvory, WyrmShade, 131));
                m.Beam(limb, bend, tip, thick * 0.55f, thick * 0.55f, _ => WyrmIvory);
            }
            void Knuckle(Limb limb, Vector3 at, float size) => m.Box(limb, at, new(size, size, size), WyrmPlate(132));

            // Le bras, avec son muscle, puis l'avant-bras et sa membrane de devant.
            Bone(arm, At(WingS, 13.8f), At(WingE), 1.9f);
            m.Beam(arm, At(WingS, 13.8f), At(Vector2.Lerp(WingS, WingE, 0.55f)), 2.5f, 2.3f, WyrmHide(133, false));
            Knuckle(arm, At(WingE), 1.9f);
            Claw(arm, At(WingE, 14.4f), At(WingE + new Vector2(0.5f, -1.4f), 15.4f), At(WingE + new Vector2(0.9f, -2.8f), 15.1f), 0.7f);
            Bone(fore, At(WingE), At(WingW), 1.5f);
            Knuckle(hand, At(WingW), 2);
            // Le pouce griffu, devant.
            Bone(hand, At(WingW), At(WingW + new Vector2(1.6f, -3.2f)), 0.9f);
            Claw(hand, At(WingW + new Vector2(1.5f, -3)), At(WingW + new Vector2(2, -4.6f), 14.2f), At(WingW + new Vector2(1.4f, -6), 13.4f), 0.75f);
            foreach (var (limb, tip, thick) in ((Limb, Vector2, float)[])[(first, WingT1, 1.1f), (second, WingT2, 1f), (hand, WingT3, 0.95f)])
            {
                var knuckle = Vector2.Lerp(WingW, tip, 0.5f) + new Vector2(0, -0.6f);
                Bone(limb, At(WingW), At(knuckle), thick);
                Bone(limb, At(knuckle), At(tip), thick * 0.62f);
                Knuckle(limb, At(knuckle), thick * 1.15f);
                var out_ = Vector2.Normalize(tip - knuckle);
                Claw(limb, At(tip), At(tip + out_ * 1.2f, 13.8f), At(tip + out_ * 2 + new Vector2(0, 0.6f), 13.2f), 0.45f);
            }

            // Les voiles : rouge sombre près des os, veines de braise, bord festonné.
            void Sail(Limb limb, float y, Vector2[] outline, Vector2 root, Vector2[] veins)
            {
                m.Sheet(limb, new(0, y, 0), new(side, 0, 0), Vector3.UnitZ, outline, (p, edge) =>
                {
                    if (edge < 0.3f) return WyrmNight;
                    var from = p - root;
                    foreach (var vein in veins)
                    {
                        var d = Vector2.Normalize(vein - root);
                        var along = Vector2.Dot(from, d);
                        var away = from.X * d.Y - from.Y * d.X + MathF.Sin(along * 0.9f) * 0.3f;
                        if (along > 1.5f && along < Vector2.Distance(vein, root) * 0.85f && MathF.Abs(away) < 0.17f) return new(WyrmFlame, true);
                        // Les petites veines partent en biais.
                        if (along > 2 && along < Vector2.Distance(vein, root) * 0.7f && MathF.Abs(away) < 1.6f &&
                            MathF.Abs(MathF.IEEERemainder(along - MathF.Abs(away) * 1.5f, 3.6f)) < 0.14f) return WyrmBright;
                    }
                    var mottle = Pelt.Grain((int)MathF.Floor(p.X * 1.3f), (int)MathF.Floor(p.Y * 1.3f), 140, 7);
                    var r = from.Length();
                    var tone = r < 5 ? WyrmBright : r < 9.5f ? WyrmRed : r < 14.5f ? WyrmSail : WyrmBack;
                    return mottle == 0 ? Pelt.Tone(tone, 1.14f) : mottle == 1 ? Pelt.Tone(tone, 0.86f) : tone;
                });
            }
            Vector2 Dip(Vector2 a, Vector2 b, float by) => Vector2.Lerp(a, b, 0.5f) + Vector2.Normalize(WingW - Vector2.Lerp(a, b, 0.5f)) * by;
            Vector2 root2 = new(3, 9.5f);
            Sail(arm, 13.72f, [WingS, WingE, WingP, new(10, 10.6f), new(7.5f, 12), new(5.5f, 9.2f), root2], WingE, [WingP, root2]);
            Sail(fore, 13.68f, [WingE, WingW, WingP], WingW, [WingP]);
            Sail(hand, 13.64f, [WingW, WingT3, Dip(WingT3, WingP, 3), WingP], WingW, [Vector2.Lerp(WingT3, WingP, 0.6f)]);
            Sail(second, 13.6f, [WingW, WingT2, Dip(WingT2, WingT3, 3.6f), WingT3], WingW, [Vector2.Lerp(WingT2, WingT3, 0.5f)]);
            Sail(first, 13.56f, [WingW, WingT1, Dip(WingT1, WingT2, 4), WingT2], WingW, [Vector2.Lerp(WingT1, WingT2, 0.5f)]);
        }
    }

    // ---------- Quatre pattes de colosse ----------
    private static void WyrmLegs(Model m, List<GiantDeck.Solid> solids)
    {
        var rig = GreatDesign;
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        foreach (var side in (float[])[-1, 1])
        for (var pair = 0; pair < 2; pair++)
        {
            var (top, knee, ankle) = pair == 0 ? (rig.Shoulder, rig.Elbow, rig.Wrist) : (rig.Hip, rig.Knee, rig.Ankle);
            var upper = (pair == 0 ? Limb.LegFL : Limb.LegBL) + (side < 0 ? 0 : 1);
            var lower = upper - Limb.LegFL + Limb.KneeFL;
            var paw = upper - Limb.LegFL + Limb.PawFL;
            var x = side * 4.7f;
            Vector3 At(Vector2 v, float at) => P(at, v.Y, v.X);
            m.Pivots[upper] = P(side * 3.4f, top.Y, top.X);
            m.Pivots[lower] = At(knee, x);
            m.Pivots[paw] = At(ankle, x);
            var fat = pair == 0 ? 1f : 1.14f;
            var hip = P(side * 3.5f, top.Y + 0.7f, top.X);
            var joint = At(Vector2.Lerp(top, knee, 1.05f), x);
            m.Beam(upper, hip, joint, 2.5f * fat, 3.1f * fat, WyrmHide(150 + pair));
            var thigh = Vector3.Normalize(joint - hip);
            solids.Add(new(upper, (hip + joint) / 2, Quaternion.CreateFromYawPitchRoll(MathF.Atan2(thigh.X, thigh.Z), -MathF.Asin(thigh.Y), 0),
                new(1.25f * fat, 1.55f * fat, Vector3.Distance(hip, joint) / 2)));
            m.Beam(upper, Vector3.Lerp(hip, joint, 0.08f) + P(side * 1.15f, 0, 0), Vector3.Lerp(hip, joint, 0.7f) + P(side * 1.05f, 0, 0), 0.7f, 1.9f * fat, WyrmPlate(152));
            m.Beam(lower, At(Vector2.Lerp(knee, ankle, -0.08f), x), At(Vector2.Lerp(knee, ankle, 1.05f), x), 1.55f * fat, 1.75f * fat, WyrmHide(154 + pair));
            // L'ergot du coude (ou du jarret).
            var spur = At(knee, x) + P(0, 0.2f, pair == 0 ? 0.6f : -0.6f);
            m.Beam(lower, spur, spur + P(side * 0.4f, 0.9f, pair == 0 ? 1.5f : -1.5f), 0.65f, 0.65f, WyrmBone());
            var heel = ankle.X;
            m.Beam(paw, At(ankle + new Vector2(0, 0.2f), x), P(x, 0.8f, heel - 0.8f), 1.45f * fat, 1.45f * fat, WyrmHide(156 + pair, false));
            m.Box(paw, P(x, 0.55f, heel - 1.05f), P(2.5f * fat, 1.1f, 2.3f), Pelt.Solid(WyrmBack, WyrmNight, 157));
            // Quatre griffes : trois devant, une derrière.
            for (var toe = -1; toe <= 1; toe++)
            {
                var at = x + toe * 0.9f * fat;
                var spread = x + toe * 1.25f * fat;
                m.Beam(paw, P(at, 0.62f, heel - 1.9f), P(spread, 0.5f, heel - 3.1f), 0.72f, 0.78f, Pelt.Solid(WyrmRed, WyrmBack, 158));
                m.Beam(paw, P(spread, 0.62f, heel - 3), P(spread, 0.5f, heel - 3.75f), 0.46f, 0.52f, _ => WyrmIvory);
                m.Beam(paw, P(spread, 0.5f, heel - 3.65f), P(spread, 0.14f, heel - 4.15f), 0.28f, 0.28f, _ => WyrmShade);
            }
            m.Beam(paw, P(x, 0.7f, heel), P(x, 0.45f, heel + 1), 0.6f, 0.6f, Pelt.Solid(WyrmRed, WyrmBack, 159));
            m.Beam(paw, P(x, 0.45f, heel + 0.9f), P(x, 0.16f, heel + 1.6f), 0.3f, 0.3f, _ => WyrmIvory);
        }
    }

    // ==================== Ses gestes ====================

    /// <summary>Les rotations d'une aile droite repliée le long du flanc : bras, avant-bras, poignet, deux doigts.</summary>
    private static readonly LimbPose[] Folded =
    [
        new(0.44f, -0.04f, 1.09f), new(0.46f, -0.18f, -2.46f), new(0.31f, -0.43f, 0.36f), new(2.05f, -2.13f, -0.39f), new(0.67f, -0.31f, 1.14f),
    ];

    /// <summary>L'inclinaison d'une articulation d'une chaîne, pour que ses tronçons prennent ces angles (0 : à plat, 90 : debout).</summary>
    private static float Bend(ReadOnlySpan<float> rest, ReadOnlySpan<float> wanted, int joint) =>
        wanted[joint] - rest[joint] - (joint == 0 ? 0 : wanted[joint - 1] - rest[joint - 1]);

    private static float Degrees(Vector3 from, Vector3 to) => MathF.Atan2(to.Y - from.Y, MathF.Abs(to.Z - from.Z)) * 180 / MathF.PI;

    private static readonly float[] NeckRest = [.. Enumerable.Range(0, 3).Select(i => Degrees(WyrmNeck[i], WyrmNeck[i + 1])), 0];
    // La queue : un angle par articulation (les trois premiers tronçons vont ensemble).
    private static readonly float[] TailRest = [.. Enumerable.Range(0, 9).Select(i => Degrees(WyrmTail[i == 0 ? 0 : i + 2], WyrmTail[i == 0 ? 3 : i + 3]))];

    private static LimbPose? GreatPose(Limb limb, Anim anim, float f)
    {
        var flying = anim is Anim.Vol or Anim.Fuite;
        var attack = anim == Anim.Riposte;
        var asleep = anim == Anim.Sommeil;
        var breathe = MathF.Sin(f * MathF.PI / 2);
        static float Rad(float degrees) => degrees * MathF.PI / 180;
        static float Hit(float x) => MathF.Pow(MathF.Max(0, MathF.Sin(x)), 3);

        // ---------- Cou, tête et mâchoire ----------
        var neck = limb switch { Limb.Head => 0, Limb.Neck2 => 1, Limb.Neck3 => 2, Limb.Skull => 3, _ => -1 };
        if (neck >= 0)
        {
            var wave = MathF.Sin(f * MathF.PI - neck * 0.9f);
            ReadOnlySpan<float> wanted =
                flying ? [14, 6, 0, -6] :
                asleep ? [-18, -42, -4, 0] :
                attack ? [44, 34 + Hit(f * 2.4f) * -16, 12 - Hit(f * 2.4f) * 20, 2] :
                anim == Anim.Curieux ? [52, 56, 26, -14] :
                [NeckRest[0], NeckRest[1], NeckRest[2], -4];
            var pitch = Rad(Bend(NeckRest, wanted, neck));
            if (asleep) return new(pitch + breathe * 0.012f, 0.16f, 0);
            if (attack) return new(pitch, neck == 3 ? MathF.Sin(f * 9) * 0.06f * Hit(f * 2.4f) : 0);
            if (flying) return new(pitch + wave * 0.045f, MathF.Sin(f * 1.3f - neck * 0.5f) * 0.05f);
            return new(pitch + wave * 0.03f, MathF.Sin(f * MathF.PI / 2 - neck * 0.35f) * (anim == Anim.Marche ? 0.06f : 0.14f));
        }
        if (limb == Limb.Jaw)
        {
            // Un angle négatif ouvre la gueule.
            var open = attack ? 0.62f + MathF.Sin(f * 18) * 0.04f : asleep ? 0 : anim == Anim.Curieux ? 0.3f + MathF.Sin(f * MathF.PI) * 0.12f
                : flying ? 0.1f + MathF.Max(0, MathF.Sin(f * MathF.PI / 2)) * 0.12f : 0.07f + MathF.Max(0, breathe) * 0.08f;
            return new(-open, 0);
        }

        // ---------- La queue ----------
        var tail = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
        if (tail >= 0)
        {
            ReadOnlySpan<float> wanted =
                flying ? [-12, -9, -6, -3, -1, 1, 3, 5, 7] :
                asleep ? [-37, -14, -4, 0, 0, 0, 0, 2, 4] :
                attack ? [-20, -10, -2, 6, 14, 24, 36, 48, 58] :
                [TailRest[0], TailRest[1], TailRest[2], TailRest[3], TailRest[4], TailRest[5], TailRest[6], TailRest[7], TailRest[8]];
            // La queue part vers +Z : le sens de la rotation est inversé.
            var pitch = -Rad(Bend(TailRest, wanted, tail));
            if (asleep) return new(pitch, tail == 0 ? 0.12f : 0.2f);
            if (flying) return new(pitch + MathF.Sin(f * MathF.PI - tail * 0.7f) * 0.05f, MathF.Sin(f * MathF.PI / 2 - tail * 0.5f) * 0.07f);
            return new(pitch, MathF.Sin(f * (attack ? 4 : MathF.PI / 2) - tail * 0.55f) * (attack ? 0.14f : 0.09f));
        }

        // ---------- Les ailes ----------
        var part = limb switch
        {
            Limb.WingL or Limb.WingR => 0, Limb.WingTipL or Limb.WingTipR => 1, Limb.HandL or Limb.HandR => 2,
            Limb.FingerAL or Limb.FingerAR => 3, Limb.FingerBL or Limb.FingerBR => 4, _ => -1,
        };
        if (part >= 0)
        {
            var side = limb is Limb.WingL or Limb.WingTipL or Limb.HandL or Limb.FingerAL or Limb.FingerBL ? -1f : 1f;
            if (flying)
            {
                // Une série de grands battements, puis un long plané. Le bout de l'aile suit avec du retard.
                var beat = f * (anim == Anim.Fuite ? 4.4f : MathF.PI);
                var gliding = anim == Anim.Fuite ? 1 : Smooth(0.75f + MathF.Sin(f * MathF.PI / 4) * 1.6f);
                float Wave(float late) => MathF.Sin(beat - late) * gliding;
                var up = MathF.Max(0, MathF.Cos(beat)) * gliding;
                return part switch
                {
                    0 => new(Wave(1.6f) * 0.08f, side * -0.02f, side * (0.14f + Wave(0) * 0.46f)),
                    1 => new(0, side * -up * 0.14f, side * (-0.04f + Wave(0.8f) * 0.3f)),
                    2 => new(0, side * -up * 0.16f, side * (-0.02f + Wave(1.4f) * 0.24f)),
                    3 => new(0, side * -up * 0.2f, side * Wave(1.9f) * 0.08f),
                    _ => new(0, side * -up * 0.1f, side * Wave(1.9f) * 0.05f),
                };
            }
            var rest = Folded[part];
            var folded = new LimbPose(rest.Pitch, side * rest.Yaw, side * rest.Roll);
            // Menaçant, il entrouvre les ailes et les dresse.
            var spread = attack ? 0.72f + MathF.Sin(f * 4.8f) * 0.05f : anim == Anim.Curieux ? 0.4f : 0;
            var raised = new LimbPose(0, part is 0 ? side * -0.1f : 0, side * (part switch { 0 => 0.75f, 1 => -0.1f, 2 => -0.1f, _ => 0 }));
            // Endormi, les ailes s'affaissent un peu.
            var sway = part == 0 ? side * (breathe * (asleep ? 0.008f : 0.025f) - (asleep ? 0.2f : 0)) : 0;
            return new(float.Lerp(folded.Pitch, raised.Pitch, spread), float.Lerp(folded.Yaw, raised.Yaw, spread),
                float.Lerp(folded.Roll, raised.Roll, spread) + sway);
        }

        // ---------- Les pattes en vol : repliées sous le corps ----------
        if (flying)
            return limb switch
            {
                Limb.LegFL or Limb.LegFR => new(-0.55f, 0), Limb.KneeFL or Limb.KneeFR => new(-1.15f, 0), Limb.PawFL or Limb.PawFR => new(-0.5f, 0),
                Limb.LegBL or Limb.LegBR => new(-1.05f, 0), Limb.KneeBL or Limb.KneeBR => new(-0.35f, 0), Limb.PawBL or Limb.PawBR => new(-0.55f, 0),
                _ => null,
            };
        return null;
    }
}
