using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Quatre propositions de tête pour le grand dragon, sur le même cou (tête vers -Z) : royale, prédateur,
/// bélier, ancienne (et une cinquième : l'ancienne avec les yeux de l'actuelle). Toutes ont leur mâchoire articulée (Limb.Jaw). Voir Creatures.DragonHead.
/// </summary>
public static partial class Creatures
{
    private const int WyrmGum = 0xC24A56, WyrmTooth = 0xFFF6E2;

    private static Vector3 H(float x, float y, float z) => new(x, y, z);

    // ---------- Les pièces communes ----------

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

    /// <summary>
    /// Un œil enchâssé : l'orbite sombre, puis le globe qui luit, visible de côté comme de face, avec sa pupille
    /// (« slit » : sa largeur, de 0 à 1) et un reflet.
    /// </summary>
    private static void Eye(Model m, float side, Vector3 at, float height, float length, int iris, int heart, float slit)
    {
        m.Box(Limb.Skull, H(side * (at.X - 0.25f), at.Y, at.Z + 0.05f), H(0.9f, height + 0.5f, length + 0.4f), _ => WyrmInk);
        m.Box(Limb.Skull, H(side * (at.X - 0.1f), at.Y, at.Z - 0.2f), H(0.8f, height, length), px =>
        {
            if (px.Face is Face.Top or Face.Bottom or Face.Far) return WyrmInk;
            var u = (px.X + 0.5f) / px.Columns - 0.5f;
            var v = (px.Y + 0.5f) / px.Rows - 0.5f;
            // De face : tout l'iris, barré de la pupille.
            if (px.Face is Face.Near) return px.X == px.Columns / 2 && MathF.Abs(v) < 0.3f ? (Paint)0x1A0206 : new Paint(MathF.Abs(v) < 0.25f ? heart : iris, true);
            if (MathF.Abs(u) > 0.5f - 0.6f / px.Columns && MathF.Abs(v) > 0.5f - 0.6f / px.Rows) return WyrmInk;
            if (MathF.Abs(u) < slit / 2 && MathF.Abs(v) < 0.4f) return 0x1A0206;
            if (px.X == 1 && px.Y == px.Rows - 2) return new(0xFFFFFF, true);
            return new(MathF.Abs(u) < 0.28f && MathF.Abs(v) < 0.28f ? heart : iris, true);
        });
    }

    private static void Nostril(Model m, float side, float x, float y, float z, float size)
    {
        m.Box(Limb.Skull, H(side * x, y, z), H(size, size * 0.8f, size * 1.2f), px =>
            px.Face is Face.Near or Face.Top && px.X > 0 && px.X < px.Columns - 1 && px.Y > 0 && px.Y < px.Rows - 1 ? WyrmInk : WyrmBack);
        m.Box(Limb.Skull, H(side * x, y, z - size * 0.6f), H(size * 0.35f, size * 0.3f, 0.12f), _ => new Paint(WyrmFlame, true));
    }

    // ==================== 1. La royale : une haute couronne ====================

    private static void RoyalHead(Model m)
    {
        // Un front haut, un mufle court et droit, fièrement relevé au bout.
        m.Beam(Limb.Skull, H(0, 25.3f, -12.8f), H(0, 25.2f, -16.2f), 3, 0.9f, WyrmHide(201, false));
        m.Beam(Limb.Skull, H(0, 23.4f, -16.4f), H(0, 23.1f, -19.6f), 2.9f, 2.1f, WyrmHide(202, false));
        m.Beam(Limb.Skull, H(0, 23.1f, -19.3f), H(0, 23.2f, -21), 2.3f, 1.7f, WyrmHide(203, false));
        // L'arête du nez, dorée.
        m.Beam(Limb.Skull, H(0, 24.6f, -16.3f), H(0, 24.15f, -20.6f), 0.6f, 0.45f, px => px.X % 4 == 0 ? WyrmShade : WyrmFire);
        // Le diadème et son joyau.
        m.Beam(Limb.Skull, H(-1.8f, 25.5f, -16), H(1.8f, 25.5f, -16), 0.7f, 0.8f, px => px.X % 4 == 0 ? WyrmShade : WyrmIvory);
        m.Box(Limb.Skull, H(0, 25.9f, -16.4f), H(0.9f, 1.1f, 0.5f), px => new Paint(px.X is 1 or 2 && px.Y > 1 ? WyrmSpark : WyrmFlame, true));
        Curl(m, Limb.Skull, 0.75f, 0.3f, Ivory, H(0, 26, -15.6f), H(0, 27.8f, -15.9f), H(0, 29.3f, -15.4f));
        Maw(m, -20.8f, 1.9f);

        foreach (var side in (float[])[-1, 1])
        {
            // La couronne : une lyre de cornes épaisses, en arrière puis vers le ciel, la pointe revenant en avant.
            Func<int, Func<Pixel, Paint>> Crown(int tip) => i => i >= tip ? WyrmBone()
                : px => px.Along < 0.18f ? WyrmFire : px.X % 4 == 0 ? WyrmShade : WyrmIvory;
            Curl(m, Limb.Skull, 1.9f, 0.45f, i => i is 1 or 3 ? px => px.Along > 0.78f ? WyrmFire : px.X % 4 == 0 ? WyrmShade : WyrmIvory : Crown(4)(i),
                H(side * 1.3f, 25, -13.8f), H(side * 2.8f, 26.9f, -12),
                H(side * 4, 29, -11.2f), H(side * 4.4f, 31.2f, -11.6f), H(side * 3.9f, 33, -13), H(side * 2.8f, 34.2f, -14.8f));
            Curl(m, Limb.Skull, 1.25f, 0.4f, Crown(2), H(side * 0.8f, 25.4f, -13.6f), H(side * 1.35f, 27.8f, -12.4f),
                H(side * 1.8f, 30, -12.4f), H(side * 1.5f, 31.8f, -13.6f));
            Curl(m, Limb.Skull, 1.05f, 0.35f, Crown(2), H(side * 2, 24.4f, -13), H(side * 3.9f, 25.2f, -11.2f),
                H(side * 5.3f, 26.8f, -10.6f), H(side * 5.6f, 28.8f, -11.4f));
            // La narine.
            Nostril(m, side, 0.75f, 23.95f, -20.6f, 0.75f);
            // L'arcade relevée, et l'œil d'or.
            m.Beam(Limb.Skull, H(side * 2.1f, 25.1f, -16.8f), H(side * 2.35f, 25.4f, -13.9f), 0.8f, 0.6f, px => px.Y == 0 ? WyrmShade : WyrmNight);
            Eye(m, side, H(2.3f, 24.2f, -15.95f), 1.3f, 1.8f, WyrmFire, WyrmSpark, 0.16f);
            // Des joues en éventail : une collerette à trois pointes, bordée d'or.
            m.Beam(Limb.Skull, H(side * 2, 22.7f, -13), H(side * 1.8f, 22.7f, -16.4f), 0.6f, 1.1f, WyrmPlate(210));
            m.Sheet(Limb.Skull, H(side * 2.1f, 23, -13.2f), Vector3.Normalize(H(side * 0.6f, 0, 0.8f)), Vector3.UnitY,
                [new(0, 1.3f), new(1.6f, 1.5f), new(3.8f, 2.3f), new(2.6f, 0.6f), new(3.9f, -0.1f), new(2.2f, -0.6f), new(2.9f, -2), new(0, -1.1f)],
                (p, edge) => edge < 0.3f ? WyrmIvory : edge < 0.55f ? WyrmFire : p.X < 1.2f ? WyrmBright : WyrmSail);
            Gum(m, Limb.Skull, H(side * 1.05f, 22.3f, -15), H(side * 0.95f, 22.25f, -20.8f));
            for (var i = 0; i < 5; i++)
            {
                var z = -20.6f + i * 1.1f;
                Fang(m, Limb.Skull, H(side * 1.12f, 22.3f, z), H(side * 1.18f, 22.3f - (i == 1 ? 1.1f : 0.55f), z), 0.32f);
            }
        }

        m.Beam(Limb.Jaw, H(0, 21.45f, -12.9f), H(0, 21.1f, -16.8f), 2.9f, 1.1f, WyrmHide(204, false));
        m.Beam(Limb.Jaw, H(0, 21.1f, -16.4f), H(0, 21.05f, -20.4f), 2.1f, 0.85f, WyrmHide(205, false));
        foreach (var side in (float[])[-1, 1])
        {
            Gum(m, Limb.Jaw, H(side * 0.95f, 21.55f, -14.5f), H(side * 0.85f, 21.4f, -20.2f));
            for (var i = 0; i < 4; i++)
                Fang(m, Limb.Jaw, H(side * 0.98f, 21.4f, -19.9f + i * 1.2f), H(side * 1, 21.4f + (i == 0 ? 0.95f : 0.5f), -19.9f + i * 1.2f), 0.3f);
        }
        // Une courte barbe de pointes d'ivoire.
        for (var i = 0; i < 3; i++)
            Curl(m, Limb.Jaw, 0.7f - i * 0.1f, 0.3f, Ivory, H(0, 20.8f, -18.6f + i * 1.7f), H(0, 19.9f, -18 + i * 1.7f), H(0, 19.3f, -17 + i * 1.7f));
    }

    // ==================== 2. Le prédateur : un long museau de reptile ====================

    private static void HunterHead(Model m)
    {
        // Crâne bas, museau effilé qui finit en crochet.
        m.Beam(Limb.Skull, H(0, 24.9f, -12.8f), H(0, 24.4f, -16.8f), 2.8f, 0.7f, WyrmPlate(221));
        m.Beam(Limb.Skull, H(0, 23.4f, -16.4f), H(0, 23, -20.5f), 2.5f, 1.55f, WyrmHide(222, false));
        m.Beam(Limb.Skull, H(0, 23, -20.2f), H(0, 22.85f, -24), 1.75f, 1.15f, WyrmHide(223, false));
        m.Beam(Limb.Skull, H(0, 22.95f, -23.7f), H(0, 23, -25.6f), 1.4f, 1.3f, WyrmHide(224, false));
        // Le bec : la pointe qui plonge devant la mâchoire.
        Curl(m, Limb.Skull, 1.15f, 0.4f, i => i == 0 ? WyrmHide(225, false) : WyrmBone(), H(0, 23.1f, -25.2f), H(0, 22.4f, -26.2f), H(0, 21.2f, -26.2f));
        // L'arête dentelée du museau.
        for (var i = 0; i < 9; i++)
        {
            var z = -15.6f - i * 1.05f;
            var y = 24.75f - i * 0.2f;
            Curl(m, Limb.Skull, 0.45f, 0.18f, Dark(1), H(0, y - 0.4f, z), H(0, y + 0.55f - i * 0.03f, z + 0.35f), H(0, y + 0.7f - i * 0.04f, z + 1));
        }
        Maw(m, -25, 1.3f);

        foreach (var side in (float[])[-1, 1])
        {
            Nostril(m, side, 0.55f, 23.55f, -24.7f, 0.65f);
            // L'arcade en visière, qui plonge vers l'avant : un regard de chasseur.
            m.Beam(Limb.Skull, H(side * 1.7f, 24.35f, -18.2f), H(side * 2.55f, 25.5f, -13.8f), 1.1f, 0.75f, WyrmPlate(226));
            Eye(m, side, H(2.3f, 24.1f, -16), 1, 2.1f, WyrmSpark, WyrmFire, 0.22f);
            // Des cornes en dards, couchées le long du cou.
            Curl(m, Limb.Skull, 1.15f, 0.25f, Dark(3), H(side * 1.7f, 24.6f, -13.6f), H(side * 2.3f, 25.4f, -10.6f),
                H(side * 2.7f, 25.9f, -7.6f), H(side * 2.8f, 26.3f, -4.8f), H(side * 2.7f, 26.8f, -2.4f));
            Curl(m, Limb.Skull, 0.75f, 0.22f, Dark(2), H(side * 2.1f, 23.4f, -13.4f), H(side * 3.1f, 23.5f, -10.8f),
                H(side * 3.5f, 23.7f, -8.4f), H(side * 3.5f, 24, -6.4f));
            // La joue creusée, les muscles de la mâchoire.
            m.Beam(Limb.Skull, H(side * 2.05f, 22.8f, -12.9f), H(side * 1.35f, 22.5f, -18), 0.65f, 0.9f, WyrmPlate(227));
            Gum(m, Limb.Skull, H(side * 0.95f, 22.35f, -15), H(side * 0.62f, 22.3f, -24.6f));
            // Des crocs très longs et inégaux, qui dépassent des lèvres.
            float[] up = [1.5f, 0.6f, 1.25f, 0.6f, 0.75f, 1.7f, 0.65f, 0.55f, 0.5f];
            for (var i = 0; i < up.Length; i++)
            {
                var z = -24.6f + i * 1.1f;
                var x = 0.72f + i * 0.055f;
                Fang(m, Limb.Skull, H(side * x, 22.35f, z), H(side * (x + 0.22f), 22.35f - up[i], z + 0.2f), 0.3f);
            }
        }

        m.Beam(Limb.Jaw, H(0, 21.45f, -12.9f), H(0, 21.1f, -17.5f), 2.6f, 1, WyrmHide(228, false));
        m.Beam(Limb.Jaw, H(0, 21.1f, -17.1f), H(0, 20.9f, -21.5f), 1.6f, 0.75f, WyrmHide(229, false));
        m.Beam(Limb.Jaw, H(0, 20.9f, -21.2f), H(0, 20.95f, -24.8f), 1.1f, 0.65f, WyrmHide(230, false));
        foreach (var side in (float[])[-1, 1])
        {
            Gum(m, Limb.Jaw, H(side * 0.9f, 21.5f, -14.5f), H(side * 0.45f, 21.25f, -24.4f));
            float[] low = [1.35f, 0.55f, 1, 0.55f, 0.6f, 1.2f, 0.55f, 0.45f];
            for (var i = 0; i < low.Length; i++)
            {
                var z = -24.1f + i * 1.15f;
                var x = 0.55f + i * 0.07f;
                Fang(m, Limb.Jaw, H(side * x, 21.2f, z), H(side * (x + 0.18f), 21.2f + low[i], z - 0.1f), 0.28f);
            }
        }
    }

    // ==================== 3. Le bélier : cornes enroulées et front cuirassé ====================

    private static void RamHead(Model m)
    {
        // Un bouclier sur le front, bombé, en trois plaques.
        m.Beam(Limb.Skull, H(0, 25.6f, -12.6f), H(0, 26, -15.4f), 3.6f, 1.4f, WyrmPlate(241));
        m.Beam(Limb.Skull, H(0, 26.1f, -15), H(0, 25.2f, -17.6f), 4.2f, 1.3f, px => px.Y == 0 || px.X % 6 == 0 ? WyrmShade : WyrmIvory);
        m.Beam(Limb.Skull, H(0, 25.3f, -17.3f), H(0, 24.6f, -18.8f), 2.6f, 0.7f, px => px.X % 4 == 0 ? WyrmShade : WyrmIvory);
        // Une arête sombre au milieu du bouclier.
        m.Beam(Limb.Skull, H(0, 26.4f, -12.8f), H(0, 26.95f, -15.1f), 0.8f, 0.6f, WyrmPlate(244));
        m.Beam(Limb.Skull, H(0, 26.95f, -15.1f), H(0, 25.9f, -17.7f), 0.8f, 0.6f, WyrmPlate(245));
        // Un mufle court, large et carré.
        m.Beam(Limb.Skull, H(0, 23.3f, -16.4f), H(0, 23.1f, -20.2f), 4, 2.3f, WyrmHide(242, false));
        m.Beam(Limb.Skull, H(0, 24.55f, -17.4f), H(0, 24.3f, -20.1f), 2.4f, 0.6f, WyrmPlate(243));
        Curl(m, Limb.Skull, 1.1f, 0.35f, _ => WyrmBone(), H(0, 24.2f, -19.6f), H(0, 25.6f, -20.2f), H(0, 26.7f, -19.6f));
        Maw(m, -20, 2.8f);

        foreach (var side in (float[])[-1, 1])
        {
            // La grande corne enroulée : en arrière, vers le bas, puis devant la joue et la pointe qui ressort.
            var coil = new Vector3[17];
            for (var i = 0; i < coil.Length; i++)
            {
                var t = i / (coil.Length - 1f);
                var turn = -0.15f + t * 5.6f;
                var radius = 3.7f - t * 1.7f;
                coil[i] = H(side * (2.1f + MathF.Sin(t * 2.6f) * 2.4f + t * 2.6f), 23.6f + MathF.Cos(turn) * radius, -13 + MathF.Sin(turn) * radius);
            }
            Curl(m, Limb.Skull, 2.1f, 0.45f, i => i >= 13 ? WyrmBone() : px => i == 0 && px.Along < 0.5f ? WyrmShade : px.X % 3 == 0 ? WyrmShade : i % 2 == 0 ? WyrmIvory : 0xD8C49E, coil);
            Nostril(m, side, 1.2f, 23.9f, -20.3f, 1);
            // Une arcade en muraille.
            m.Beam(Limb.Skull, H(side * 2, 24.9f, -18), H(side * 2.5f, 25.6f, -14.4f), 1.4f, 0.9f, WyrmPlate(246));
            Eye(m, side, H(2.55f, 24.15f, -16.8f), 1.1f, 1.5f, WyrmFlame, WyrmFire, 0.34f);
            m.Beam(Limb.Skull, H(side * 2.2f, 22.8f, -13), H(side * 2.1f, 22.7f, -16.6f), 0.9f, 1.3f, WyrmPlate(247));
            Gum(m, Limb.Skull, H(side * 1.7f, 22.2f, -15), H(side * 1.6f, 22.15f, -20));
            for (var i = 0; i < 5; i++)
            {
                var z = -19.7f + i * 1.05f;
                Fang(m, Limb.Skull, H(side * 1.75f, 22.2f, z), H(side * 1.8f, 21.55f, z), 0.45f);
            }
        }

        // Une mâchoire en enclume, qui avance, avec deux défenses.
        m.Beam(Limb.Jaw, H(0, 21.2f, -12.9f), H(0, 20.6f, -17), 4, 1.7f, WyrmHide(248, false));
        m.Beam(Limb.Jaw, H(0, 20.6f, -16.6f), H(0, 20.6f, -21), 3.7f, 1.6f, WyrmHide(249, false));
        m.Beam(Limb.Jaw, H(0, 19.8f, -18), H(0, 19.9f, -21.2f), 2.6f, 0.5f, WyrmPlate(250));
        foreach (var side in (float[])[-1, 1])
        {
            Gum(m, Limb.Jaw, H(side * 1.55f, 21.45f, -14.5f), H(side * 1.55f, 21.4f, -20.8f));
            Curl(m, Limb.Jaw, 1.2f, 0.35f, _ => WyrmBone(), H(side * 1.8f, 20.8f, -20.2f), H(side * 2.55f, 22.2f, -21.2f), H(side * 2.8f, 23.8f, -21.1f), H(side * 2.6f, 25, -20.3f));
            for (var i = 0; i < 4; i++)
                Fang(m, Limb.Jaw, H(side * 1.55f, 21.4f, -19 + i * 1.2f), H(side * 1.55f, 22, -19 + i * 1.2f), 0.42f);
            Curl(m, Limb.Jaw, 0.8f, 0.3f, Dark(1), H(side * 1.9f, 20.4f, -15.5f), H(side * 3, 19.7f, -14.4f), H(side * 3.5f, 19.7f, -13));
        }
        Fang(m, Limb.Jaw, H(-0.55f, 21.2f, -20.8f), H(-0.55f, 22, -20.9f), 0.45f);
        Fang(m, Limb.Jaw, H(0.55f, 21.2f, -20.8f), H(0.55f, 22, -20.9f), 0.45f);
    }

    // ==================== 4. L'ancienne : barbillons, crinière de flammes, longs bois ====================

    private static void ElderHead(Model m, bool currentEyes = false)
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
            // De longs sourcils d'ivoire, qui retombent en arrière (au-dessus de l'arcade sombre de l'actuelle).
            var lift = currentEyes ? 0.7f : 0;
            Curl(m, Limb.Skull, 0.95f, 0.2f, Ivory, H(side * 1.6f, 25 + lift, -16.8f), H(side * 2.5f, 25.7f + lift, -15),
                H(side * 3.4f, 25.6f + lift, -13.2f), H(side * 4, 24.6f + lift, -12));
            if (currentEyes) CurrentEye(m, side);
            else Eye(m, side, H(2.3f, 24.1f, -16), 1.1f, 1.7f, WyrmSpark, WyrmTooth, 0.2f);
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
