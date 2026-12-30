using System.Numerics;

namespace Lumera.Core;

/// <summary>Les peuples : visages peints, habits brodés, mains et accessoires.</summary>
public static partial class Creatures
{
    /// <summary>Une étoffe : un grain léger et des plis verticaux.</summary>
    private static Func<Pixel, Paint> Cloth(int main, int fold, int light, int salt) => px =>
        px.Face is not (Face.Top or Face.Bottom) && (px.X + (int)px.Face * 3) % 5 == 2 ? fold
        : Pelt.Grain(px.X + (int)px.Face * 13, px.Y, salt, 9) == 0 ? light : main;

    /// <summary>Jambes bottées et bras à mains, communs aux trois peuples.</summary>
    private static void Limbs(Model m, float hip, float shoulderY, float shoulderX, Func<Pixel, Paint> trousers, int boot, int sole,
        int strap, Func<Pixel, Paint> sleeve, int hand, int cuff, bool glowCuff, bool shod = true)
    {
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.115f;
            m.Pivots[limb] = At(x, hip, 0);
            m.Box(limb, At(x, (hip + 0.2f) / 2, 0), At(0.17f, hip - 0.18f, 0.18f), trousers);
            // La botte : tige à revers, lacet, bout arrondi et semelle.
            if (!shod) continue;
            m.Box(limb, At(x, 0.13f, -0.005f), At(0.195f, 0.2f, 0.205f), px =>
                px.Y >= px.Rows - 2 ? strap : px.Face == Face.Near && (px.X + px.Y) % 3 == 0 ? strap : Pelt.Grain(px.X, px.Y, 41, 6) == 0 ? sole : boot);
            m.Box(limb, At(x, 0.075f, -0.14f), At(0.18f, 0.09f, 0.09f), Pelt.Solid(boot, sole, 42));
            m.Box(limb, At(x, 0.016f, -0.04f), At(0.2f, 0.032f, 0.29f), _ => sole);
        }
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var x = side * shoulderX;
            m.Pivots[limb] = At(x, shoulderY, 0);
            Vector3 elbow = At(x * 1.1f, shoulderY - 0.23f, 0.01f), wrist = At(x * 1.19f, shoulderY - 0.45f, -0.01f);
            m.Beam(limb, At(x * 0.96f, shoulderY + 0.03f, 0), elbow, 0.14f, 0.14f, sleeve);
            m.Beam(limb, elbow, wrist, 0.125f, 0.125f, sleeve);
            m.Box(limb, wrist, At(0.145f, 0.06f, 0.145f), px => new Paint(px.X % 3 == 0 ? cuff : Pelt.Tone(cuff, 0.82f), glowCuff));
            m.Box(limb, wrist + At(0, -0.085f, -0.005f), At(0.09f, 0.11f, 0.11f), px => px.Face is Face.Near or Face.Bottom && px.X == 1 ? Pelt.Tone(hand, 0.82f) : hand);
            m.Box(limb, wrist + At(-side * 0.055f, -0.07f, -0.04f), At(0.04f, 0.07f, 0.045f), _ => hand);
        }
    }

    /// <summary>Un visage de face : yeux à pupille et éclat, sourcils, nez, bouche et joues.</summary>
    private static Paint? Visage(Pixel px, int iris, int brow, int nose, int mouth, int cheek, bool glow = false)
    {
        if (px.Face != Face.Near) return null;
        var x = Math.Min(px.X, px.Columns - 1 - px.X);
        var y = px.Y;
        if (Craft.Gaze(px, 1, 4, iris, 0x3A2630, glow) is { } eye) return eye;
        if (y == 6 && x is >= 2 and <= 4) return brow;
        if (y == 3 && x == px.Columns / 2 - 1) return nose;
        if (y == 1 && x >= px.Columns / 2 - 2) return mouth;
        if (y is 2 or 3 && x is 1 or 2) return cheek;
        return null;
    }

    /// <summary>
    /// Le visage adulte des Veilleurs : des yeux d'une seule ligne (un blanc, un iris) sous le sourcil,
    /// un nez, une bouche, sans joues roses.
    /// </summary>
    private static Paint? Portrait(Pixel px, Look l)
    {
        if (px.Face != Face.Near) return null;
        var x = Math.Min(px.X, px.Columns - 1 - px.X);
        var y = px.Y;
        if (y == 5 && x == 2) return 0xE8E4E8;
        if (y == 5 && x == 3) return Pelt.Tone(l.Iris, 0.6f);
        // Les femmes gardent un cil au coin de l'œil.
        if (l.Woman && y == 5 && x == 1) return 0x3A2630;
        if (y == 6 && x is >= 2 and <= 3) return Pelt.Tone(l.Hair, 0.8f);
        if (y is 3 or 4 && x == px.Columns / 2 - 1) return Pelt.Tone(l.Shade, 0.95f);
        if (y == 1 && x >= px.Columns / 2 - 2)
            return l.Woman ? Pelt.Mix(l.Skin, 0xB03850, 0.6f) : Pelt.Tone(l.Shade, 0.68f);
        return null;
    }

    /// <summary>Les traits d'un Veilleur : son visage, sa coiffure, sa tenue.</summary>
    private sealed record Look(string Name, bool Woman, int Skin, int Shade, int Hair, int HairLight, int Iris, int Cloak, int Fold, int CloakLight,
        int Style, bool Beard = false, int Extra = 0, int Accent = 0xD9C878);

    // Extra : 0 rien, 1 écharpe, 2 capuche, 3 bandeau, 4 chapeau, 5 fleur, 6 lunettes.
    private static Look[] Looks =>
    [
        new("Homme 1", false, 0xE8C9A8, 0xD0AA8C, 0x3A2A3E, 0x523A56, 0x38E8D0, 0x2B2F55, 0x222648, 0x363C6A, 0),
        new("Homme 2", false, 0x8A5A40, 0x744832, 0x1C1418, 0x332428, 0xE8B45A, 0x2E5A44, 0x244A38, 0x3C7056, 6, Beard: true),
        new("Homme 3", false, 0xF2D8C4, 0xDCB8A0, 0xB8502A, 0xD8703C, 0x5AB0E8, 0x6A2438, 0x581C2E, 0x84344A, 4),
        new("Homme 4", false, 0xC89470, 0xAE7C5A, 0x4A2E20, 0x6A4430, 0x7AD060, 0x8A6A2C, 0x745822, 0xA8843A, 5, Extra: 1, Accent: 0xC8482E),
        new("Homme 5", false, 0xE0BC9C, 0xC49E80, 0xA8A8B8, 0xD0D0DC, 0x9B8CFF, 0x44546C, 0x38465C, 0x566884, 0, Beard: true, Extra: 2),
        new("Femme 1", true, 0xF0CFB0, 0xDAB092, 0x8A3420, 0xB04C2C, 0x3AD0A0, 0x1E5C68, 0x174A54, 0x2A7480, 1),
        new("Femme 2", true, 0x7A4A34, 0x663C2A, 0x18101C, 0x2E2036, 0xE8A0F0, 0x5A2C5C, 0x4A224C, 0x743C76, 2, Extra: 3, Accent: 0x38E8D0),
        new("Femme 3", true, 0xF4DCC0, 0xE0BC9E, 0xE0B050, 0xF4D070, 0x4A8CF0, 0x3C6030, 0x314F27, 0x4E7A3E, 3, Extra: 5, Accent: 0xF080B0),
        new("Femme 4", true, 0xD8A880, 0xC08E68, 0x14121C, 0x2C2838, 0x9A6038, 0x8C3C54, 0x743044, 0xA84E68, 7, Extra: 6),
        new("Femme 5", true, 0xE8C4A4, 0xCEA686, 0xB8A0E8, 0xD8C8FC, 0x38E8D0, 0x7C88A8, 0x687290, 0x98A4C4, 4, Extra: 4, Accent: 0x4A3A6A),
    ];

    private static readonly (int Skin, int Shade)[] SkinTones =
        [(0xF2D8C4, 0xDCB8A0), (0xE8C9A8, 0xD0AA8C), (0xE0BC9C, 0xC49E80), (0xD8A880, 0xC08E68),
         (0xC89470, 0xAE7C5A), (0xA87252, 0x905E40), (0x8A5A40, 0x744832), (0x6A402C, 0x563222)];
    private static readonly (int Hair, int Light)[] HairTints =
        [(0x3A2A3E, 0x523A56), (0x1C1418, 0x332428), (0xB8502A, 0xD8703C), (0x4A2E20, 0x6A4430), (0xA8A8B8, 0xD0D0DC), (0x8A3420, 0xB04C2C),
         (0x18101C, 0x2E2036), (0xE0B050, 0xF4D070), (0x14121C, 0x2C2838), (0xB8A0E8, 0xD8C8FC), (0x3A6AA8, 0x5A90D0), (0x3E9078, 0x5CB89C)];
    private static readonly int[] IrisTints = [0x38E8D0, 0xE8B45A, 0x5AB0E8, 0x7AD060, 0x9B8CFF, 0xE8A0F0, 0x9A6038, 0x3AD0A0];
    private static readonly (int Cloak, int Fold, int Light)[] OutfitTints =
        [(0x2B2F55, 0x222648, 0x363C6A), (0x2E5A44, 0x244A38, 0x3C7056), (0x6A2438, 0x581C2E, 0x84344A), (0x8A6A2C, 0x745822, 0xA8843A),
         (0x44546C, 0x38465C, 0x566884), (0x1E5C68, 0x174A54, 0x2A7480), (0x5A2C5C, 0x4A224C, 0x743C76), (0x3C6030, 0x314F27, 0x4E7A3E),
         (0x8C3C54, 0x743044, 0xA84E68), (0x7C88A8, 0x687290, 0x98A4C4), (0x2A2A32, 0x202028, 0x3A3A44), (0xCFC6B4, 0xB4AB9A, 0xE6DECC)];
    private static readonly int[] AccentTints = [0xD9C878, 0xC8482E, 0x38E8D0, 0xF080B0, 0x9B6CFF, 0x4A3A6A, 0x6AB04A, 0xF0F0F4];

    /// <summary>Habille un Veilleur avec les choix d'un joueur.</summary>
    private static Look Tailor(Skin s) => new(
        "Ta composition", s.Woman, SkinTones[s.Tone].Skin, SkinTones[s.Tone].Shade, HairTints[s.Hair].Hair, HairTints[s.Hair].Light,
        IrisTints[s.Eyes], OutfitTints[s.Outfit].Cloak, OutfitTints[s.Outfit].Fold, OutfitTints[s.Outfit].Light,
        s.Style, s.Beard, s.Extra, AccentTints[s.Accent]);

    /// <summary>La coiffure : une calotte, puis ce qui la distingue.</summary>
    private static void Hairdo(Model m, Look l, bool covered = false)
    {
        Func<Pixel, Paint> hair = px => Pelt.Grain(px.X + (int)px.Face * 7, px.Y / 3, 48, 4) == 0 ? l.HairLight : l.Hair;
        void Fringe()
        {
            for (var i = 0; i < 4; i++)
                m.Tuft(Limb.Head, At(-0.15f + i * 0.1f, 1.8f, -0.17f), At(-0.19f + i * 0.115f, 1.68f - i % 2 * 0.02f, -0.2f), Vector3.UnitX, 0.12f, l.Hair, l.HairLight);
        }
        // Cheveux ras : une fine calotte.
        if (l.Style == 6)
        {
            if (covered) return;
            m.Box(Limb.Head, At(0, 1.775f, 0.01f), At(0.39f, 0.035f, 0.36f), hair);
            m.Box(Limb.Head, At(0, 1.66f, 0.172f), At(0.385f, 0.22f, 0.02f), hair);
            return;
        }
        // Sous un casque, seules les longueurs dépassent.
        if (covered && l.Style is not (1 or 3 or 4 or 7)) return;
        if (!covered)
        {
            m.Box(Limb.Head, At(0, 1.79f, 0.015f), At(0.41f, 0.08f, 0.39f), hair);
            m.Box(Limb.Head, At(0, 1.62f, 0.19f), At(0.39f, 0.34f, 0.07f), hair);
        }
        if (l.Style == 5)
        {
            // Des boucles en petites touffes rondes.
            for (var i = 0; i < 26; i++)
            {
                var angle = i * 2.4f;
                var ring = 0.08f + i % 3 * 0.065f;
                var at = At(MathF.Cos(angle) * ring * 1.3f, 1.83f - i % 3 * 0.02f, MathF.Sin(angle) * ring + 0.03f);
                m.Box(Limb.Head, at, At(0.1f, 0.09f, 0.1f), i % 3 == 0 ? Pelt.Solid(l.HairLight, l.Hair, i) : hair);
            }
            foreach (var side in (float[])[-1, 1])
                for (var i = 0; i < 3; i++)
                    m.Box(Limb.Head, At(side * 0.21f, 1.74f - i * 0.09f, 0.08f + i * 0.04f), At(0.09f, 0.09f, 0.1f), hair);
            return;
        }
        if (!covered) Fringe();
        foreach (var side in (float[])[-1, 1])
            if (!covered) m.Tuft(Limb.Head, At(side * 0.19f, 1.77f, -0.08f), At(side * 0.23f, l.Woman ? 1.42f : 1.56f, -0.11f), Vector3.UnitZ, 0.13f, l.Hair, l.HairLight);
        switch (l.Style)
        {
            case 1: // Longs jusqu'au milieu du dos.
                m.Box(Limb.Head, At(0, 1.33f, 0.2f), At(0.4f, 0.32f, 0.07f), hair);
                m.Box(Limb.Head, At(0, 1.13f, 0.215f), At(0.32f, 0.12f, 0.055f), hair);
                foreach (var side in (float[])[-1, 1])
                {
                    m.Box(Limb.Head, At(side * 0.205f, 1.52f, 0.06f), At(0.06f, 0.46f, 0.22f), hair);
                    m.Tuft(Limb.Head, At(side * 0.14f, 1.12f, 0.215f), At(side * 0.17f, 0.99f, 0.22f), Vector3.UnitX, 0.12f, l.Hair, l.HairLight);
                }
                break;
            case 2: // Chignon.
                m.Box(Limb.Head, At(0, 1.83f, 0.15f), At(0.22f, 0.17f, 0.2f), hair);
                m.Box(Limb.Head, At(0, 1.93f, 0.15f), At(0.14f, 0.05f, 0.13f), hair);
                m.Beam(Limb.Head, At(-0.17f, 1.9f, 0.14f), At(0.17f, 1.84f, 0.17f), 0.022f, 0.022f, _ => new Paint(l.Accent, true));
                break;
            case 3: // Une natte.
                for (var i = 0; i < 6; i++)
                    m.Box(Limb.Head, At(i % 2 * 0.03f - 0.015f, 1.45f - i * 0.085f, 0.23f), At(0.13f - i * 0.009f, 0.095f, 0.09f - i * 0.006f),
                        i % 2 == 0 ? Pelt.Solid(l.Hair, l.HairLight, i) : Pelt.Solid(l.HairLight, l.Hair, i));
                m.Box(Limb.Head, At(0, 0.945f, 0.23f), At(0.09f, 0.04f, 0.07f), _ => l.Accent);
                m.Tuft(Limb.Head, At(0, 0.93f, 0.23f), At(0, 0.82f, 0.25f), Vector3.UnitX, 0.09f, l.Hair, l.HairLight);
                break;
            case 4: // Queue de cheval haute.
                if (!covered)
                {
                    m.Box(Limb.Head, At(0, 1.77f, 0.24f), At(0.1f, 0.07f, 0.07f), _ => l.Accent);
                    m.Beam(Limb.Head, At(0, 1.77f, 0.25f), At(0, 1.62f, 0.37f), 0.15f, 0.13f, hair);
                }
                else m.Beam(Limb.Head, At(0, 1.55f, 0.24f), At(0, 1.62f, 0.36f), 0.13f, 0.11f, hair);
                m.Beam(Limb.Head, At(0, 1.64f, 0.36f), At(0, 1.34f, 0.36f), 0.13f, 0.11f, hair);
                m.Tuft(Limb.Head, At(0, 1.36f, 0.36f), At(0, 1.18f, 0.34f), Vector3.UnitX, 0.13f, l.Hair, l.HairLight);
                break;
            case 7: // Carré jusqu'au menton.
                m.Box(Limb.Head, At(0, 1.46f, 0.2f), At(0.42f, 0.09f, 0.08f), hair);
                foreach (var side in (float[])[-1, 1])
                    m.Box(Limb.Head, At(side * 0.205f, 1.6f, 0.02f), At(0.065f, 0.37f, 0.3f), hair);
                break;
            default:
                m.Tuft(Limb.Head, At(0.04f, 1.81f, 0.08f), At(0.12f, 1.94f, 0.2f), Vector3.UnitX, 0.11f, l.Hair, l.HairLight);
                break;
        }
    }

    /// <summary>La barbe et les petits accessoires de tête.</summary>
    private static void Finery(Model m, Look l, Worn worn = default)
    {
        Func<Pixel, Paint> hair = px => Pelt.Grain(px.X + (int)px.Face * 7, px.Y, 52, 4) == 0 ? l.HairLight : l.Hair;
        Func<Pixel, Paint> cloth = Cloth(l.Cloak, l.Fold, l.CloakLight, 53);
        if (l.Beard)
        {
            m.Box(Limb.Head, At(0, 1.455f, -0.165f), At(0.29f, 0.09f, 0.05f), hair);
            m.Box(Limb.Head, At(0, 1.39f, -0.15f), At(0.19f, 0.07f, 0.06f), hair);
            m.Box(Limb.Head, At(0, 1.525f, -0.182f), At(0.17f, 0.035f, 0.02f), hair);
            foreach (var side in (float[])[-1, 1])
                m.Box(Limb.Head, At(side * 0.178f, 1.52f, -0.1f), At(0.03f, 0.17f, 0.13f), hair);
        }
        // Le casque prend la place des coiffes ; le gorgerin et la cape, celle de l'écharpe.
        var extra = worn.Helmet > 0 && l.Extra is 2 or 3 or 4 or 5 || (worn.Chest > 1 || worn.Cape > 0) && l.Extra == 1 ? 0 : l.Extra;
        switch (extra)
        {
            case 1: // Écharpe qui flotte.
                m.Box(Limb.Body, At(0, 1.39f, 0), At(0.3f, 0.09f, 0.3f), Pelt.Solid(l.Accent, Pelt.Tone(l.Accent, 0.8f), 54));
                m.Flap(Limb.Body, At(0.08f, 1.39f, 0.15f), At(0.25f, 0.98f, 0.36f), Vector3.UnitX, 0.16f,
                    (t, _, edge) => edge < 0.02f ? Pelt.Tone(l.Accent, 0.7f) : (int)(t * 9) % 4 == 0 ? l.Skin : l.Accent);
                break;
            case 2: // Capuche relevée.
                m.Box(Limb.Head, At(0, 1.845f, 0.04f), At(0.47f, 0.07f, 0.45f), cloth);
                m.Box(Limb.Head, At(0, 1.63f, 0.245f), At(0.47f, 0.44f, 0.06f), cloth);
                foreach (var side in (float[])[-1, 1])
                    m.Box(Limb.Head, At(side * 0.228f, 1.64f, 0.05f), At(0.04f, 0.42f, 0.38f), cloth);
                m.Box(Limb.Head, At(0, 1.845f, -0.19f), At(0.47f, 0.07f, 0.02f), _ => l.Accent);
                break;
            case 3: // Bandeau lumineux.
                m.Box(Limb.Head, At(0, 1.755f, 0.005f), At(0.425f, 0.04f, 0.405f), _ => new Paint(l.Accent, true));
                break;
            case 4: // Chapeau à large bord.
                m.Box(Limb.Head, At(0, 1.82f, 0), At(0.66f, 0.035f, 0.64f), Pelt.Solid(l.Accent, Pelt.Tone(l.Accent, 0.82f), 55));
                m.Box(Limb.Head, At(0, 1.9f, 0.01f), At(0.34f, 0.13f, 0.32f), Pelt.Solid(l.Accent, Pelt.Tone(l.Accent, 0.82f), 56));
                m.Box(Limb.Head, At(0, 1.855f, 0.01f), At(0.36f, 0.04f, 0.34f), _ => 0xD9C878);
                break;
            case 5: // Une fleur à la tempe.
                Vector3 bloom = At(0.215f, 1.73f, -0.1f);
                foreach (var (y, z) in ((float, float)[])[(0.055f, 0), (-0.055f, 0), (0, 0.055f), (0, -0.055f)])
                    m.Box(Limb.Head, bloom + At(0.005f, y, z), At(0.03f, 0.06f, 0.06f), _ => l.Accent);
                m.Box(Limb.Head, bloom + At(0.022f, 0, 0), At(0.025f, 0.05f, 0.05f), _ => new Paint(0xFFE060, true));
                break;
            case 6: // Lunettes rondes.
                foreach (var side in (float[])[-1, 1])
                {
                    var at = At(side * 0.108f, 1.595f, -0.182f);
                    foreach (var y in (float[])[-0.05f, 0.05f]) m.Box(Limb.Head, at + At(0, y, 0), At(0.11f, 0.014f, 0.01f), _ => 0x3A2A30);
                    foreach (var x in (float[])[-0.055f, 0.055f]) m.Box(Limb.Head, at + At(x, 0, 0), At(0.014f, 0.11f, 0.01f), _ => 0x3A2A30);
                }
                m.Box(Limb.Head, At(0, 1.6f, -0.182f), At(0.1f, 0.014f, 0.01f), _ => 0x3A2A30);
                break;
        }
    }

    private static CreatureModel Watcher(int variant = 0, Worn worn = default)
    {
        var l = Lumera.Core.Skin.From(variant) is { } chosen ? Tailor(chosen) : Looks[variant % Looks.Length];
        const int Trousers = 0x1E2140, Boot = 0x4A3348, Sole = 0x241A28, Leather = 0x8A5A3C, LeatherDark = 0x6A422C,
            Metal = 0xD9C878, Thread = 0x38E8D0;
        int Cloak = l.Cloak, Fold = l.Fold, CloakLight = l.CloakLight, Tunic = Pelt.Mix(l.Cloak, l.CloakLight, 0.6f),
            Skin = l.Skin, Shade = l.Shade, Hair = l.Hair, HairLight = l.HairLight;
        var m = new Model();
        var cloak = Cloth(Cloak, Fold, CloakLight, 43);
        var tunic = Cloth(Tunic, Cloak, CloakLight, 44);
        var leather = Pelt.Solid(Leather, LeatherDark, 45);

        m.Pivots[Limb.Body] = At(0, 1.02f, 0);
        m.Box(Limb.Body, At(0, 0.78f, 0), At(0.42f, 0.22f, 0.26f), px => px.Y < 2 && worn.Legs == 0 ? new(Thread, true) : tunic(px));
        if (l.Woman && worn.Legs == 0)
        {
            // La jupe évasée, à l'ourlet brodé.
            m.Box(Limb.Body, At(0, 0.68f, 0), At(0.48f, 0.2f, 0.32f), px => px.Y < 2 ? Metal : cloak(px));
            m.Box(Limb.Body, At(0, 0.56f, 0), At(0.55f, 0.1f, 0.37f), px => px.Y == 0 ? new(Thread, true) : cloak(px));
        }
        m.Box(Limb.Body, At(0, 1.12f, 0), At(l.Woman ? 0.41f : 0.46f, 0.48f, 0.27f), px =>
        {
            if (px.Face == Face.Near)
            {
                // Le col croisé et ses broderies qui luisent.
                var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
                if (middle < 1 && px.Y % 3 == 0 && px.Y < px.Rows - 3) return new(Thread, true);
                if (px.Y > px.Rows - 7 && MathF.Abs(middle - (px.Y - (px.Rows - 7))) < 1) return Metal;
            }
            return tunic(px);
        });
        // Ceinture, boucle et sacoche.
        if (worn.Chest == 0) m.Box(Limb.Body, At(0, 0.86f, 0), At(0.47f, 0.08f, 0.285f), leather);
        if (worn.Chest == 0) m.Box(Limb.Body, At(0, 0.86f, -0.15f), At(0.1f, 0.09f, 0.025f), px => px.X is 1 && px.Y is 1 ? LeatherDark : Metal);
        m.Box(Limb.Body, At(0.22f, 0.74f, -0.1f), At(0.13f, 0.17f, 0.11f), px => px.Y >= px.Rows - 2 ? LeatherDark : px.Face == Face.Near && px.X == 2 && px.Y == 2 ? Metal : Leather);
        if (worn.Chest == 0) m.Beam(Limb.Body, At(-0.2f, 1.36f, -0.142f), At(0.18f, 0.88f, -0.15f), 0.055f, 0.02f, leather);
        // Les épaules, la capuche rabattue et la cape bordée de fil lumineux.
        var broad = l.Woman ? 0.21f : 0.23f;
        foreach (var side in (float[])[-1, 1])
            if (worn.Chest == 0) m.Box(Limb.Body, At(side * broad, 1.34f, 0), At(0.17f, 0.11f, 0.31f), px => px.Y == 0 ? Metal : cloak(px));
        // Une cape portée remplace celle de la tenue.
        if (worn.Cape == 0) m.Beam(Limb.Body, At(-0.2f, 1.33f, 0.18f), At(0.2f, 1.33f, 0.18f), 0.13f, 0.13f, cloak);
        if (worn.Cape == 0) m.Sheet(Limb.Body, At(0, 0, 0.19f), Vector3.UnitX, Vector3.Normalize(At(0, 1, -0.11f)),
            [new(-0.23f, 1.36f), new(0.23f, 1.36f), new(0.36f, 0.42f), new(0.22f, 0.5f), new(0.1f, 0.4f), new(0, 0.5f), new(-0.1f, 0.4f), new(-0.22f, 0.5f), new(-0.36f, 0.42f)],
            (p, edge) =>
            {
                if (edge < 0.033f && p.Y < 1.3f) return new(Thread, true);
                if (Vector2.Distance(p, new(0, 0.98f)) is var d && (d < 0.03f || d is > 0.075f and < 0.1f)) return new(Thread, true);
                var fold = (int)MathF.Floor((p.X / (1.7f - p.Y) + 1) * 11);
                return fold % 3 == 0 ? Fold : Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 46, 9) == 0 ? CloakLight : Cloak;
            });

        m.Pivots[Limb.Head] = At(0, 1.38f, 0);
        m.Box(Limb.Head, At(0, 1.4f, 0), At(0.13f, 0.08f, 0.13f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.6f, 0), At(0.375f, 0.345f, 0.34f), px =>
        {
            if (Portrait(px, l) is { } face) return face;
            var high = px.Y >= px.Rows - 3 || px.Face == Face.Far || px.Face == Face.Top || (px.Face is Face.Left or Face.Right && px.X > px.Columns / 2);
            return high ? Pelt.Grain(px.X + (int)px.Face * 7, px.Y / 3, 47, 4) == 0 ? HairLight : Hair : Skin;
        });
        Hairdo(m, l, worn.Helmet > 0);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.2f, 1.59f, 0), At(0.035f, 0.09f, 0.07f), _ => Skin);
        Finery(m, l, worn);

        var shoulder = l.Woman ? 0.27f : 0.3f;
        var width = l.Woman ? 0.41f : 0.46f;
        Limbs(m, 0.7f, 1.3f, shoulder, Cloth(Trousers, 0x161830, Cloak, 49), Boot, Sole, Leather, tunic, Skin, Thread, true, worn.Boots == 0);
        // Ce qu'on porte par-dessus.
        if (worn.Helmet > 0) WearHelmet(m, worn.Helmet);
        if (worn.Chest > 0) WearChest(m, worn.Chest, width, 1.3f, shoulder);
        if (worn.Legs > 0) WearLegs(m, worn.Legs, width, worn.Chest > 0);
        if (worn.Boots > 0) WearBoots(m, worn.Boots);
        if (worn.Cape > 0) WearCape(m, worn.Cape, worn.Chest > 0);
        if (worn.Talisman > 0) WearTalisman(m, worn.Talisman, worn.Chest > 0);
        return new(Species.Veilleur, "Veilleur", "Toi et tes amis, vus par les autres. " + l.Name + ".", 4.3f, 6.8f, m.Pivots) { Triangles = m.Tris };
    }

    /// <summary>Les robes des Kitsa. Extra : 0 rien, 1 ombrelle, 2 lanterne, 3 couronne de fleurs, 4 grelot et écharpe.</summary>
    private sealed record Fox(string Name, int Fur, int White, int Shade, int Tip, int Robe, int Sash, int Mark, int Extra, int Tails = 1);

    private static Fox[] Foxes =>
    [
        new("Robe de lune", 0xE9E2F2, 0xFCF8FF, 0xC8BCDC, 0x8A6CC8, 0x5A3F8C, 0xE8B45A, 0x38E8D0, 0),
        new("Robe d'automne", 0xE08038, 0xFFF4E4, 0xB85C24, 0x6A2C1C, 0x2E6A4C, 0xF0E0B0, 0xFFD860, 1),
        new("Robe de nuit", 0x3C3A54, 0xC8C8E0, 0x2A2840, 0xE8E8F8, 0x9C2C48, 0xD8D0E8, 0xFF7A8C, 2),
        new("Robe des sages", 0xF2D488, 0xFFF8DC, 0xD4AC5C, 0xFFFFFF, 0x1E5A70, 0xF08A50, 0x8AFFC0, 3, Tails: 3),
        new("Robe de neige", 0xD4ECF8, 0xFFFFFF, 0xA8C8E0, 0x4A8CD0, 0x3C74C0, 0xF4F0F8, 0xFFFFFF, 4),
    ];

    /// <summary>Ce qu'un Kitsa emporte avec lui.</summary>
    private static void Trinket(Model m, Fox coat)
    {
        const int Wood = 0x6E4A3A;
        switch (coat.Extra)
        {
            case 1: // Une ombrelle de feuille rouge sur l'épaule.
                m.Beam(Limb.Body, At(0.23f, 0.62f, -0.06f), At(0.3f, 1.62f, 0.12f), 0.028f, 0.028f, _ => Wood);
                foreach (var (size, y) in ((float, float)[])[(0.62f, 1.6f), (0.42f, 1.645f), (0.2f, 1.69f)])
                    m.Box(Limb.Body, At(0.3f, y, 0.12f), At(size, 0.05f, size), px =>
                        px.Face is Face.Top or Face.Bottom && (px.X == px.Columns / 2 || px.Y == px.Rows / 2) ? coat.Sash : Pelt.Grain(px.X, px.Y, 61, 5) == 0 ? 0xA82C20 : 0xD04828);
                break;
            case 2: // Un bâton à lanterne.
                m.Beam(Limb.Body, At(-0.26f, 0.18f, -0.05f), At(-0.34f, 1.5f, -0.05f), 0.035f, 0.035f, _ => Wood);
                m.Beam(Limb.Body, At(-0.34f, 1.48f, -0.05f), At(-0.52f, 1.48f, -0.05f), 0.025f, 0.025f, _ => Wood);
                m.Box(Limb.Body, At(-0.52f, 1.34f, -0.05f), At(0.15f, 0.17f, 0.15f), px =>
                    px.Y == 0 || px.Y == px.Rows - 1 || px.X == 0 || px.X == px.Columns - 1 ? coat.Robe : new Paint(0xFFD070, true));
                break;
            case 3: // Une couronne de fleurs.
                for (var i = 0; i < 9; i++)
                {
                    var angle = i * MathF.Tau / 9;
                    var at = At(MathF.Sin(angle) * 0.19f, 1.335f, MathF.Cos(angle) * 0.14f - 0.01f);
                    int[] petals = [0xF080B0, 0xFFFFFF, 0x9B8CFF];
                    m.Box(Limb.Head, at, At(0.075f, 0.055f, 0.075f), px => px.Face == Face.Top && px.X == 1 && px.Y == 1 ? new Paint(0xFFE060, true) : petals[i % 3]);
                }
                break;
            case 4: // Une écharpe et son grelot.
                m.Box(Limb.Body, At(0, 0.925f, 0), At(0.33f, 0.08f, 0.27f), Pelt.Solid(0xE05060, 0xB83848, 62));
                m.Flap(Limb.Body, At(-0.1f, 0.92f, 0.13f), At(-0.3f, 0.66f, 0.38f), Vector3.UnitX, 0.13f, (t, _, edge) => edge < 0.02f ? 0xB83848 : t > 0.8f ? 0xFFFFFF : 0xE05060);
                m.Box(Limb.Body, At(0, 0.87f, -0.16f), At(0.08f, 0.08f, 0.06f), _ => new Paint(0xFFD860, true));
                break;
        }
    }

    private static CreatureModel Kitsune(int variant = 0)
    {
        var coat = Foxes[variant];
        int Fur = coat.Fur, White = coat.White, Shade = coat.Shade, Tip = coat.Tip, Robe = coat.Robe, Fold = Pelt.Tone(coat.Robe, 0.82f),
            Light = Pelt.Tone(coat.Robe, 1.2f), Hem = Pelt.Tone(coat.Robe, 0.64f), Sash = coat.Sash, SashDark = Pelt.Tone(coat.Sash, 0.8f), Mark = coat.Mark;
        const int Ink = 0x20243F, Nose = 0x2A2038, Rose = 0xF0B0C8, Wood = 0x6E4A3A;
        var m = new Model();
        var robe = Cloth(Robe, Fold, Light, 51);
        var fur = Craft.Fur(Fur, White, Shade, White, 52, 0);
        var sash = Pelt.Solid(Sash, SashDark, 53);

        m.Pivots[Limb.Body] = At(0, 0.66f, 0);
        // La robe évasée à l'ourlet doré semé de losanges.
        m.Box(Limb.Body, At(0, 0.34f, 0), At(0.48f, 0.18f, 0.36f), px =>
            px.Y < 2 ? Sash : px.Y is 3 or 4 && px.X % 4 == 1 ? new(Mark, true) : robe(px));
        m.Box(Limb.Body, At(0, 0.49f, 0), At(0.4f, 0.14f, 0.3f), robe);
        m.Box(Limb.Body, At(0, 0.63f, 0), At(0.3f, 0.16f, 0.23f), sash);
        m.Box(Limb.Body, At(0, 0.81f, 0), At(0.37f, 0.22f, 0.25f), px =>
        {
            if (px.Face == Face.Near)
            {
                var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
                if (MathF.Abs(middle - px.Y * 0.6f) < 0.8f) return White;
                if (middle < 1.5f && px.Y is 1 or 2) return new(Mark, true);
            }
            return robe(px);
        });
        m.Box(Limb.Body, At(0, 0.63f, 0.15f), At(0.22f, 0.13f, 0.08f), sash);
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Body, At(side * 0.04f, 0.6f, 0.19f), At(side * 0.19f, 0.34f, 0.24f), Vector3.UnitX, 0.11f, (t, _, edge) => edge < 0.022f ? SashDark : t > 0.7f ? Mark : Sash);
        m.Box(Limb.Body, At(0.2f, 0.54f, -0.08f), At(0.11f, 0.13f, 0.09f), px => px.Y >= px.Rows - 1 || px.Y == 1 ? Sash : Wood);

        m.Pivots[Limb.Head] = At(0, 0.93f, 0);
        m.Box(Limb.Head, At(0, 1.13f, -0.01f), At(0.42f, 0.36f, 0.31f), px =>
        {
            if (px.Face == Face.Near)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (x is 2 or 3 && px.Y is 5 or 6 or 7) return x == 2 && px.Y == 7 ? new(0xFFFFFF, true) : x == 3 && px.Y == 5 ? (Paint)Tip : Ink;
                if (px.Y == 8 && x is >= 1 and <= 3 || px.Y == 9 && x == 1) return new(Mark, true);
                if (px.Y is 3 or 4 && x is 1 or 2) return Rose;
                if (x >= px.Columns / 2 - 1 && px.Y >= px.Rows - 3) return new(Mark, true);
            }
            if (px.Face is Face.Left or Face.Right && px.Y is 4 or 5 && px.X < 5) return new(Mark, true);
            return fur(px);
        });
        // Le museau pointu.
        m.Box(Limb.Head, At(0, 1.07f, -0.21f), At(0.19f, 0.14f, 0.11f), px => px.Face == Face.Near && px.Y == 0 ? Shade : White);
        m.Box(Limb.Head, At(0, 1.06f, -0.29f), At(0.11f, 0.09f, 0.07f), px => px.Face == Face.Near && px.Y == 0 ? Nose : White);
        m.Box(Limb.Head, At(0, 1.095f, -0.325f), At(0.055f, 0.045f, 0.035f), _ => Nose);
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Head, At(side * 0.13f, 1.27f, 0), At(side * 0.27f, 1.63f, 0.02f), Vector3.UnitX, 0.21f,
                (t, s, edge) => t > 0.72f ? Tip : edge < 0.028f ? Fur : MathF.Abs(s) < 0.05f ? Rose : Shade);
            for (var i = 0; i < 3; i++)
                m.Tuft(Limb.Head, At(side * 0.2f, 1.08f - i * 0.045f, -0.08f + i * 0.04f), At(side * (0.37f - i * 0.03f), 1.06f - i * 0.1f, 0.02f + i * 0.04f), Vector3.UnitY, 0.12f, Fur, White);
        }
        m.Tuft(Limb.Head, At(0, 1.3f, -0.05f), At(0.04f, 1.44f, -0.13f), Vector3.UnitX, 0.12f, Fur, Tip);

        // La grande queue touffue, au bout lumineux.
        m.Pivots[Limb.Tail] = At(0, 0.55f, 0.14f);
        Vector3[] tail = [At(0, 0.52f, 0.15f), At(0, 0.54f, 0.36f), At(0, 0.72f, 0.55f), At(0, 0.96f, 0.6f), At(0, 1.13f, 0.54f)];
        float[] thick = [0.14f, 0.26f, 0.3f, 0.2f];
        foreach (var turn in (float[])(coat.Tails == 3 ? [-0.75f, 0, 0.75f] : [0]))
        {
            var first = m.Tris.Count;
            for (var i = 0; i < 4; i++)
            {
                var d = Vector3.Normalize(tail[i + 1] - tail[i]);
                var tip = i == 3;
                m.Beam(Limb.Tail, tail[i] - d * 0.04f, tail[i + 1] + d * 0.02f, thick[i], thick[i], tip ? Craft.Fur(Tip, Shade, Hem, Tip, 54, 0) : fur);
            }
            foreach (var side in (float[])[-1, 1])
            {
                m.Tuft(Limb.Tail, At(side * 0.12f, 0.62f, 0.44f), At(side * 0.22f, 0.82f, 0.68f), Vector3.UnitZ, 0.19f, Fur, White);
                m.Tuft(Limb.Tail, At(side * 0.11f, 0.9f, 0.6f), At(side * 0.17f, 1.14f, 0.72f), Vector3.UnitZ, 0.16f, Tip, Shade);
            }
            m.Box(Limb.Tail, At(0, 1.17f, 0.52f), At(0.11f, 0.13f, 0.11f), px => new Paint(px.X == 1 && px.Y == 2 ? 0xFFFFFF : Mark, true));
            if (turn == 0) continue;
            // Les queues de côté s'écartent en éventail depuis le bas du dos.
            var spin = System.Numerics.Quaternion.CreateFromYawPitchRoll(turn, 0, 0);
            var root = At(0, 0.52f, 0.15f);
            for (var t = first; t < m.Tris.Count; t++)
            {
                var tri = m.Tris[t];
                m.Tris[t] = tri with
                {
                    A = Vector3.Transform(tri.A - root, spin) + root, B = Vector3.Transform(tri.B - root, spin) + root,
                    C = Vector3.Transform(tri.C - root, spin) + root,
                };
            }
        }
        Trinket(m, coat);

        Limbs(m, 0.42f, 0.88f, 0.22f, Cloth(Hem, 0x2C1E48, Fold, 55), Hem, Wood, Sash, (px) => px.Along > 0.72f ? Sash : robe(px), Fur, Tip, false);
        return new(Species.Kitsa, "Kitsa", "Esprit-renard des grands arbres. Tisse, cuisine et raconte. " + coat.Name + ".", 0.8f, 2f, m.Pivots) { Triangles = m.Tris };
    }

    private static CreatureModel Fisher(int variant = 0)
    {
        // Trois familles des lacs : la peau, la tunique et la coiffe changent.
        var (name, Skin, Blue) = variant switch
        {
            1 => ("Famille du corail", 0xE89C90, 0x2C6C5C),
            2 => ("Famille des profondeurs", 0x6C6CB8, 0x6A3470),
            _ => ("Famille du lac", 0x7FB8B0, 0x2F4A8C),
        };
        int Shade = Pelt.Tone(Skin, 0.78f), Pale = Pelt.Mix(Skin, 0xFFFFFF, 0.35f), Fold = Pelt.Tone(Blue, 0.82f), Wave = Pelt.Tone(Blue, 1.45f);
        const int Sash = 0xE8D6AC, SashDark = 0xC4B088, Straw = 0xD9A95A, Weave = 0xB8883E, StrawLight = 0xECC478, Dark = 0x243056,
            Glow = 0x8FFFF0, Reed = 0x8A9A4A, Wood = 0x6E4A3A;
        var m = new Model();
        var blue = Cloth(Blue, Fold, Wave, 57);
        var sash = Pelt.Solid(Sash, SashDark, 58);
        // La paille tressée : des brins croisés.
        Func<Pixel, Paint> straw = px => (px.X / 2 + px.Y / 2) % 2 == 0 ? px.X % 2 == 0 ? StrawLight : Straw : px.Y % 2 == 0 ? Weave : Straw;
        Func<Pixel, Paint> waves = px => px.Y is 2 or 3 && (px.X + (px.Y == 3 ? 2 : 0)) % 4 < 2 ? Wave : px.Y == 0 ? Sash : blue(px);

        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Box(Limb.Body, At(0, 0.55f, 0), At(0.5f, 0.18f, 0.34f), waves);
        m.Box(Limb.Body, At(0, 0.7f, 0), At(0.43f, 0.16f, 0.29f), blue);
        m.Box(Limb.Body, At(0, 0.79f, 0), At(0.44f, 0.09f, 0.3f), sash);
        m.Box(Limb.Body, At(0, 1.02f, 0), At(0.43f, 0.4f, 0.27f), px =>
        {
            if (px.Face == Face.Near && MathF.Abs(Math.Abs(px.X - (px.Columns - 1) / 2f) - px.Y * 0.45f) < 0.8f) return Sash;
            return waves(px);
        });
        m.Beam(Limb.Body, At(0.18f, 1.2f, -0.145f), At(-0.17f, 0.8f, -0.155f), 0.05f, 0.02f, sash);
        // Une nasse tressée dans le dos, et ses roseaux.
        m.Box(Limb.Body, At(0, 0.94f, 0.23f), At(0.28f, 0.34f, 0.18f), px => px.Y >= px.Rows - 2 || px.Y == 1 ? Wood : straw(px));
        for (var i = 0; i < 4; i++)
        {
            Vector3 foot = At(-0.09f + i * 0.06f, 1.08f, 0.24f), head = At(-0.14f + i * 0.09f, 1.46f - i % 2 * 0.08f, 0.31f);
            m.Beam(Limb.Body, foot, head, 0.028f, 0.028f, _ => Reed);
            m.Box(Limb.Body, head, At(0.05f, 0.09f, 0.05f), _ => Wood);
        }

        m.Pivots[Limb.Head] = At(0, 1.2f, 0);
        m.Box(Limb.Head, At(0, 1.23f, 0), At(0.12f, 0.08f, 0.12f), _ => Shade);
        m.Box(Limb.Head, At(0, 1.41f, 0), At(0.37f, 0.31f, 0.33f), px =>
            Visage(px, 0x1E2A50, Shade, Shade, Dark, Pale)
            ?? (px.Face == Face.Near && px.Y >= px.Rows - 2 && px.X % 3 == 1 ? new Paint(Glow, true)
                : Pelt.Grain(px.X / 2 + (int)px.Face * 9, px.Y / 2, 59, 6) == 0 ? (Paint)Shade : Skin));
        foreach (var side in (float[])[-1, 1])
        {
            // Ouïes en éventail de chaque côté.
            var root = At(side * 0.17f, 1.37f, 0.02f);
            foreach (var (y, z) in ((float, float)[])[(1.54f, 0.1f), (1.39f, 0.14f), (1.24f, 0.09f)])
                m.Flap(Limb.Head, root, At(side * 0.39f, y, z), Vector3.UnitY, 0.11f, (t, s, edge) => new(MathF.Abs(s) < 0.02f || edge < 0.018f ? Glow : Shade, t > 0.5f));
            m.Beam(Limb.Head, At(side * 0.05f, 1.32f, -0.17f), At(side * 0.13f, 1.24f, -0.18f), 0.018f, 0.018f, _ => Shade);
            m.Beam(Limb.Head, At(side * 0.13f, 1.24f, -0.18f), At(side * 0.14f, 1.13f, -0.14f), 0.014f, 0.014f, _ => Shade);
        }
        if (variant == 1)
        {
            // Une feuille de nénuphar en guise de chapeau, et sa fleur.
            Func<Pixel, Paint> pad = px => px.Face is Face.Top or Face.Bottom && (px.X == px.Columns / 2 || px.Y == px.Rows / 2 || MathF.Abs(px.X - px.Columns / 2) == MathF.Abs(px.Y - px.Rows / 2))
                ? 0x8CD070 : Pelt.Grain(px.X / 2, px.Y / 2, 63, 5) == 0 ? 0x2E7A4A : 0x46A05C;
            m.Box(Limb.Head, At(0.02f, 1.6f, 0.02f), At(0.72f, 0.045f, 0.68f), pad);
            m.Box(Limb.Head, At(0.02f, 1.64f, 0.02f), At(0.3f, 0.04f, 0.3f), pad);
            Vector3 bloom = At(0.14f, 1.69f, -0.08f);
            foreach (var (x, z) in ((float, float)[])[(0.09f, 0), (-0.09f, 0), (0, 0.09f), (0, -0.09f)])
                m.Flap(Limb.Head, bloom, bloom + At(x, 0.11f, z), Vector3.Normalize(At(z, 0, -x)), 0.11f, (t, _, edge) => edge < 0.02f || t > 0.8f ? 0xF060A0 : 0xFFB8D8);
            m.Box(Limb.Head, bloom + At(0, 0.04f, 0), At(0.07f, 0.06f, 0.07f), _ => new Paint(0xFFE060, true));
        }
        else if (variant == 2)
        {
            // Une coiffe de coquillage en éventail, et ses perles.
            m.Box(Limb.Head, At(0, 1.585f, 0), At(0.4f, 0.05f, 0.36f), _ => Sash);
            for (var i = -3; i <= 3; i++)
            {
                var tip = At(i * 0.12f, 1.92f - i * i * 0.022f, 0.06f);
                m.Flap(Limb.Head, At(0, 1.57f, 0.04f), tip, Vector3.Normalize(Vector3.Cross(tip - At(0, 1.57f, 0.04f), Vector3.UnitZ)), 0.15f,
                    (t, s, edge) => edge < 0.018f ? 0xF4A0C0 : MathF.Abs(s) < 0.014f ? 0xC8A8F0 : t > 0.75f ? 0xFFF0F8 : 0xF8D0E0);
            }
            for (var i = -2; i <= 2; i++)
                m.Box(Limb.Head, At(i * 0.08f, 1.6f, -0.19f), At(0.045f, 0.045f, 0.03f), _ => new Paint(i == 0 ? Glow : 0xFFFFFF, true));
        }
        else
        {
            // Le grand chapeau de paille et sa perle.
            foreach (var (size, y) in ((float, float)[])[(0.78f, 1.57f), (0.56f, 1.615f), (0.4f, 1.665f), (0.26f, 1.715f), (0.13f, 1.765f)])
                m.Box(Limb.Head, At(0, y, 0), At(size, 0.05f, size), px =>
                    px.Face is Face.Top or Face.Bottom && (px.X == 0 || px.Y == 0 || px.X == px.Columns - 1 || px.Y == px.Rows - 1) ? Wood : straw(px));
            m.Box(Limb.Head, At(0, 1.82f, 0), At(0.07f, 0.07f, 0.07f), _ => new Paint(Glow, true));
            foreach (var (x, z) in ((float, float)[])[(0.36f, 0.2f), (-0.36f, 0.2f), (0.36f, -0.24f), (-0.36f, -0.24f)])
            {
                m.Beam(Limb.Head, At(x, 1.55f, z), At(x, 1.46f, z), 0.014f, 0.014f, _ => Wood);
                m.Box(Limb.Head, At(x, 1.43f, z), At(0.05f, 0.065f, 0.05f), _ => new Paint(Glow, true));
            }
        }

        Limbs(m, 0.55f, 1.12f, 0.27f, Cloth(Dark, 0x1C2648, Wave, 60), Wood, Dark, Sash, px => px.Along > 0.72f ? Sash : blue(px), Skin, Glow, true);
        return new(Species.Neli, "Nélis", "Peuple des lacs : pêche, herborise et vit sur pilotis. " + name + ".", 0.8f, 2f, m.Pivots) { Triangles = m.Tris };
    }
}
