using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// La tête du grand dragon, sur son cou (vers -Z) : un vieux sage aux longs bois, aux barbillons et à la crinière
/// de flammes, avec sa mâchoire articulée (Limb.Jaw).
/// </summary>
public static partial class Creatures
{
    private const int WyrmGum = 0xC24A56, WyrmTooth = 0xFFF6E2;

    private static Vector3 H(float x, float y, float z) => new(x, y, z);

    // ---------- Les pièces de la tête ----------

    /// <summary>Une longue corne courbe, qui s'affine régulièrement jusqu'à sa pointe.</summary>
    private static void Curl(Model m, Limb limb, float wide, float thin, Func<int, Func<Pixel, Paint>> paint, params Vector3[] points)
    {
        for (var i = 0; i + 1 < points.Length; i++)
        {
            var thick = float.Lerp(wide, thin, i / MathF.Max(1, points.Length - 2f));
            var d = Vector3.Normalize(points[i + 1] - points[i]);
            m.Beam(limb, points[i] - d * thick * 0.25f, points[i + 1] + d * thick * 0.2f, thick, thick, paint(i));
        }
    }

    /// <summary>De la corne sombre annelée, dont les derniers tronçons sont d'ivoire.</summary>
    private static Func<int, Func<Pixel, Paint>> Dark(int tipFrom) => i => i >= tipFrom ? WyrmBone()
        : px => px.X % 4 == 0 || px.Face == Face.Top ? WyrmRing : WyrmHorn;

    /// <summary>De l'ivoire cerclé d'ombre.</summary>
    private static Func<int, Func<Pixel, Paint>> Ivory => i => px =>
        px.X % 5 == 0 ? WyrmShade : i == 0 && px.Along < 0.4f ? WyrmShade : WyrmIvory;

    private static void Fang(Model m, Limb limb, Vector3 root, Vector3 tip, float thick)
    {
        var mid = Vector3.Lerp(root, tip, 0.6f);
        m.Beam(limb, root, mid, thick, thick, _ => WyrmShade);
        m.Beam(limb, mid, tip, thick * 0.6f, thick * 0.6f, _ => WyrmTooth);
    }

    /// <summary>La gencive : un bourrelet rose où les dents prennent racine.</summary>
    private static void Gum(Model m, Limb limb, Vector3 from, Vector3 to) =>
        m.Beam(limb, from, to, 0.45f, 0.4f, px => Pelt.Grain(px.X, px.Y, 66, 4) == 0 ? WyrmSail : WyrmGum);

    /// <summary>L'intérieur de la gueule : le palais, la langue et la braise au fond.</summary>
    private static void Maw(Model m, float front, float width)
    {
        m.Beam(Limb.Skull, H(0, 22.14f, -14.5f), H(0, 22.02f, front + 0.4f), width, 0.22f, px => Pelt.Grain(px.X / 2, px.Y, 66, 4) == 0 ? WyrmSail : WyrmMouth);
        m.Beam(Limb.Jaw, H(0, 21.65f, -14), H(0, 21.45f, front + 1.2f), width * 0.65f, 0.2f, px => px.Y == px.Rows / 2 ? WyrmFlame : 0xC83848);
        m.Beam(Limb.Jaw, H(0, 21.75f, -13.6f), H(0, 21.7f, -15), width, 0.3f, px => new Paint(Pelt.Grain(px.X, px.Y, 82, 3) == 0 ? WyrmSpark : WyrmFlame, true));
    }

    /// <summary>L'œil d'un côté : un globe qui luit, sous une arcade lourde.</summary>
    private static void WyrmEye(Model m, float side)
    {
        m.Box(Limb.Skull, H(side * 2.14f, 24.05f, -15.35f), H(0.24f, 1.25f, 1.9f), px =>
        {
            if (px.Face is not (Face.Left or Face.Right)) return WyrmInk;
            var u = (px.X + 0.5f) / px.Columns - 0.5f;
            var v = (px.Y + 0.5f) / px.Rows - 0.5f;
            if (px.X == 0 || px.X == px.Columns - 1 || px.Y == 0 || px.Y == px.Rows - 1) return WyrmInk;
            if (MathF.Abs(u + 0.06f) < 0.08f) return 0x1A0206;
            if (px.X == 1 && px.Y == px.Rows - 2) return new(0xFFFFFF, true);
            return new(MathF.Abs(v) > 0.18f || MathF.Abs(u) > 0.28f ? WyrmFlame : WyrmSpark, true);
        });
        m.Beam(Limb.Skull, H(side * 2.05f, 25.15f, -16.7f), H(side * 2.35f, 25.45f, -13.6f), 0.9f, 0.75f, WyrmPlate(72));
    }

    private static void Nostril(Model m, float side, float x, float y, float z, float size)
    {
        m.Box(Limb.Skull, H(side * x, y, z), H(size, size * 0.8f, size * 1.2f), px =>
            px.Face is Face.Near or Face.Top && px.X > 0 && px.X < px.Columns - 1 && px.Y > 0 && px.Y < px.Rows - 1 ? WyrmInk : WyrmBack);
        m.Box(Limb.Skull, H(side * x, y, z - size * 0.6f), H(size * 0.35f, size * 0.3f, 0.12f), _ => new Paint(WyrmFlame, true));
    }

    private static void WyrmHead(Model m)
    {
        m.Beam(Limb.Skull, H(0, 25.3f, -12.8f), H(0, 25, -16.2f), 2.6f, 0.8f, WyrmPlate(261));
        m.Beam(Limb.Skull, H(0, 23.3f, -16.4f), H(0, 23, -20), 2.6f, 1.8f, WyrmHide(262, false));
        m.Beam(Limb.Skull, H(0, 23.1f, -19.8f), H(0, 23.15f, -21.6f), 2.9f, 1.9f, WyrmHide(263, false));
        m.Beam(Limb.Skull, H(0, 24.3f, -16.8f), H(0, 23.95f, -20), 1, 0.45f, WyrmPlate(264));
        Maw(m, -21.2f, 1.8f);

        // Une flamme de crinière : sombre à la racine, puis de braise, la pointe blanche.
        void Flame(Limb limb, Vector3 root, Vector3 lean, float length, float width)
        {
            var d = Vector3.Normalize(lean);
            var across = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, d));
            var bend = root + d * length * 0.6f;
            var tip = bend + Vector3.Normalize(d + Vector3.UnitY * 0.7f) * length * 0.45f;
            Paint Burn(float t) => t > 0.82f ? new(WyrmSpark, true) : t > 0.55f ? new(WyrmFire, true) : t > 0.25f ? new(WyrmFlame, true) : (Paint)WyrmSail;
            m.Flap(limb, root, bend + d * 0.5f, across, width, (t, s, edge) => Burn(t * 0.66f));
            m.Flap(limb, bend - d * 0.4f, tip, Vector3.Normalize(Vector3.Cross(Vector3.UnitX, tip - bend)), width * 0.6f, (t, s, edge) => Burn(0.55f + t * 0.45f));
        }

        // La crête de feu, du front à la nuque.
        for (var i = 0; i < 4; i++)
            Flame(Limb.Skull, H(0, 25.3f, -15.4f + i * 1.25f), H(0, 0.75f - i * 0.1f, 0.65f + i * 0.12f), 3 + i * 0.6f, 1.6f);

        foreach (var side in (float[])[-1, 1])
        {
            // La crinière autour des joues.
            for (var i = 0; i < 6; i++)
            {
                var up = 1 - i * 0.4f;
                Flame(Limb.Skull, H(side * (1.7f + (i % 2) * 0.35f), 24.8f - i * 0.6f, -12.9f - i * 0.12f),
                    H(side * (0.45f + i % 3 * 0.12f), up * 0.55f, 0.75f), 3.6f - i % 3 * 0.5f, 1.3f);
            }
            // Les longs bois, très en arrière, avec deux andouillers.
            Curl(m, Limb.Skull, 1.05f, 0.25f, Dark(3), H(side * 1.3f, 25.1f, -14.2f), H(side * 2.2f, 27, -11.8f),
                H(side * 2.9f, 28.4f, -8.8f), H(side * 3.7f, 29.4f, -5.6f), H(side * 4.8f, 30.6f, -2.6f), H(side * 5.6f, 32.2f, -0.4f));
            Curl(m, Limb.Skull, 0.65f, 0.22f, Dark(1), H(side * 2.3f, 27.1f, -11.6f), H(side * 3.3f, 29.3f, -11.2f), H(side * 3.5f, 31.2f, -10));
            Curl(m, Limb.Skull, 0.55f, 0.2f, Dark(1), H(side * 3.6f, 29.3f, -5.8f), H(side * 4.4f, 31.4f, -5), H(side * 4.6f, 33, -3.6f));
            Nostril(m, side, 0.85f, 24.05f, -21.3f, 0.85f);
            // De longs sourcils d'ivoire, au-dessus de l'arcade sombre, qui retombent en arrière.
            Curl(m, Limb.Skull, 0.95f, 0.2f, Ivory, H(side * 1.6f, 25.7f, -16.8f), H(side * 2.5f, 26.4f, -15),
                H(side * 3.4f, 26.3f, -13.2f), H(side * 4, 25.3f, -12));
            WyrmEye(m, side);
            m.Beam(Limb.Skull, H(side * 2, 22.8f, -13), H(side * 1.7f, 22.7f, -16.6f), 0.6f, 1.1f, WyrmPlate(266));
            // Les barbillons, qui partent du nez et flottent loin derrière.
            Curl(m, Limb.Skull, 0.5f, 0.14f, i => px => i >= 4 ? new Paint(WyrmFlame, true) : px.X % 4 == 0 ? WyrmShade : WyrmFire,
                H(side * 1.3f, 23, -21.2f), H(side * 2.9f, 22.2f, -21), H(side * 4.1f, 20.7f, -19.4f), H(side * 4.8f, 19.1f, -17.2f),
                H(side * 5.5f, 17.9f, -14.8f), H(side * 6.3f, 17.2f, -12.2f), H(side * 7.3f, 17.1f, -9.8f));
            Gum(m, Limb.Skull, H(side * 1.02f, 22.3f, -15), H(side * 1, 22.2f, -21.2f));
            for (var i = 0; i < 5; i++)
            {
                var z = -20.9f + i * 1.15f;
                Fang(m, Limb.Skull, H(side * 1.1f, 22.3f, z), H(side * 1.15f, 22.3f - (i == 0 ? 1.35f : 0.45f), z), 0.3f);
            }
        }

        m.Beam(Limb.Jaw, H(0, 21.45f, -12.9f), H(0, 21.1f, -16.8f), 2.8f, 1.1f, WyrmHide(267, false));
        m.Beam(Limb.Jaw, H(0, 21.1f, -16.4f), H(0, 21, -20.8f), 2.3f, 0.85f, WyrmHide(268, false));
        foreach (var side in (float[])[-1, 1])
        {
            Gum(m, Limb.Jaw, H(side * 0.95f, 21.5f, -14.5f), H(side * 0.95f, 21.4f, -20.6f));
            for (var i = 0; i < 4; i++)
                Fang(m, Limb.Jaw, H(side * 1, 21.35f, -20.2f + i * 1.25f), H(side * 1.02f, 21.85f, -20.2f + i * 1.25f), 0.28f);
        }
        // La longue barbe d'ivoire : une touffe de mèches effilées, la plus longue au milieu.
        foreach (var (x, length) in ((float, float)[])[(0, 1), (-0.45f, 0.75f), (0.45f, 0.75f), (-0.9f, 0.5f), (0.9f, 0.5f)])
            Curl(m, Limb.Jaw, 0.6f, 0.15f, Ivory, H(x, 20.8f, -19.4f), H(x * 1.1f, 20.8f - 2 * length, -19.2f),
                H(x * 1.2f, 20.8f - 3.8f * length, -18.2f), H(x * 1.3f, 20.8f - 5.2f * length, -16.6f));
    }
}
