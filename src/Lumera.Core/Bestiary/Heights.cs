using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Ciel et îles.</summary>
public static partial class Creatures
{
    private static CreatureModel[] HeightsBeasts() => [RaieNuagesModel(), ColibriPrismeModel(), LionAileModel(), BallonneauModel(), PhenixModel()];

    // ====================================================================================
    // Outils communs aux bêtes du ciel
    // ====================================================================================

    /// <summary>
    /// Un petit œil de côté : iris de couleur, pupille, reflet et trait de paupière.
    /// Le volume doit aller de l'arrière vers l'avant (les grandes colonnes sont devant).
    /// </summary>
    private static Paint? CielOeil(Pixel px, int x, int y, int iris, int lid)
    {
        if (px.Face is not (Face.Left or Face.Right)) return null;
        int u = px.X - x, v = px.Y - y;
        if (v == 2 && u is >= 0 and <= 2 || v == 1 && u == -1) return lid;
        if (v is not (0 or 1) || u is < 0 or > 2) return null;
        if (u == 0) return new Paint(Pelt.Tone(iris, 0.75f), true);
        if (u == 1) return v == 0 ? (Paint)0x150E22 : new Paint(iris, true);
        return v == 1 ? new Paint(0xFFFFFF, true) : (Paint)0x150E22;
    }

    /// <summary>Une plume : une tige claire, un liseré, et le bout d'une autre couleur.</summary>
    private static Func<float, float, float, Paint> CielPlume(int main, int stem, int tip, float from, bool glow = false) =>
        (t, s, edge) =>
        {
            if (t > from) return new(edge < 0.02f ? Pelt.Tone(tip, 1.15f) : tip, glow);
            if (MathF.Abs(s) < 0.012f) return stem;
            if (t > from - 0.09f) return Pelt.Mix(main, tip, 0.5f);
            return edge < 0.018f ? Pelt.Tone(main, 0.78f) : main;
        };

    /// <summary>Les couleurs d'une aile à plumes, de l'épaule vers le bout.</summary>
    private sealed record CielPlumage(int Bone, int BoneDark, int Cover, int CoverDark, int Feather, int Stem, int Tip, int Second, int SecondTip);

    /// <summary>
    /// Une grande aile à plumes déployée : os épais, couvertures en volumes près du corps,
    /// puis des plumes découpées, chacune à sa hauteur pour ne pas scintiller.
    /// </summary>
    private static void CielAile(Model m, Limb limb, float side, Vector3 shoulder, float size, CielPlumage c)
    {
        Vector3 At(float x, float z, float y = 0) => shoulder + new Vector3(side * x, y, z) * size;
        m.Pivots[limb] = shoulder;
        Vector3 elbow = At(0.6f, -0.16f, 0.03f), wrist = At(1.08f, -0.14f, 0.04f), hand = At(1.38f, -0.04f, 0.04f);
        Func<Pixel, Paint> bone = px => px.X % 4 == 0 ? c.BoneDark : px.Face == Face.Top ? Pelt.Tone(c.Bone, 1.12f) : c.Bone;
        // Les couvertures : de petites plumes en rangées, peintes sur un volume.
        Func<Pixel, Paint> cover = px =>
        {
            var along = px.Face is Face.Top or Face.Bottom ? px.Y + px.X / 3 % 2 * 2 : px.X;
            return (px.X % 3 == 2 && along % 4 != 0) || along % 4 == 0 ? c.CoverDark : c.Cover;
        };

        m.Beam(limb, At(-0.04f, 0), elbow, 0.15f * size, 0.14f * size, bone);
        m.Beam(limb, elbow, wrist, 0.115f * size, 0.105f * size, bone);
        m.Beam(limb, wrist, hand, 0.08f * size, 0.072f * size, bone);
        // Deux étages de volumes : l'aile est épaisse près du corps et s'amincit.
        m.Box(limb, At(0.3f, 0.05f, 0.004f), new Vector3(0.6f, 0.11f, 0.3f) * size, cover);
        m.Box(limb, At(0.25f, 0.24f, -0.004f), new Vector3(0.48f, 0.072f, 0.24f) * size, cover);
        m.Box(limb, At(0.8f, 0.0f, 0.012f), new Vector3(0.52f, 0.082f, 0.28f) * size, cover);
        m.Box(limb, At(0.74f, 0.18f, 0.006f), new Vector3(0.42f, 0.05f, 0.2f) * size, cover);

        // Les plumes secondaires, vers l'arrière.
        for (var i = 0; i < 9; i++)
        {
            var x = 0.08f + i * 0.125f;
            var z = 0.12f - 0.1f * MathF.Min(1, x);
            var root = At(x, z, -0.012f + (i % 2) * 0.012f + i * 0.0012f);
            var tip = At(x + 0.06f + i * 0.022f, z + 0.56f + i * 0.022f, -0.03f + (i % 2) * 0.012f + i * 0.0012f);
            m.Flap(limb, root, tip, new Vector3(1, 0, 0), 0.21f * size, CielPlume(c.Second, c.Stem, c.SecondTip, 0.7f));
            // Une seconde rangée, plus courte, par-dessus.
            var high = At(x + 0.05f, z - 0.02f, 0.028f + (i % 2) * 0.008f);
            m.Flap(limb, high, Vector3.Lerp(high, tip, 0.56f) + new Vector3(0, 0.034f, 0) * size, new Vector3(1, 0, 0), 0.17f * size,
                CielPlume(c.Cover, c.Stem, c.Feather, 0.66f));
        }
        // Les rémiges : un éventail ouvert au bout de la main.
        for (var i = 0; i < 8; i++)
        {
            var a = 1.3f - i * 0.19f;
            var root = Vector3.Lerp(wrist, hand, i / 7f) + new Vector3(0, -0.02f + i * 0.0065f, 0) * size;
            var length = (0.72f + 0.32f * MathF.Sin(i / 7f * 2.5f)) * size;
            var dir = new Vector3(side * MathF.Cos(a), 0, MathF.Sin(a));
            m.Flap(limb, root - dir * 0.05f * size, root + dir * length, new Vector3(-dir.Z, 0, dir.X), 0.19f * size,
                CielPlume(c.Feather, c.Stem, c.Tip, 0.62f, true));
        }
    }

    /// <summary>La même aile repliée contre le flanc : un volume, puis trois rangées de plumes.</summary>
    private static void CielAileRepliee(Model m, Limb limb, float side, Vector3 shoulder, float size, CielPlumage c)
    {
        Vector3 At(float x, float y, float z) => shoulder + new Vector3(side * x, y, z) * size;
        m.Pivots[limb] = shoulder;
        Func<Pixel, Paint> cover = px =>
        {
            var row = px.Y / 3;
            return px.Y % 3 == 0 || (px.X + row * 2) % 4 == 0 ? c.CoverDark : c.Cover;
        };
        m.Beam(limb, At(-0.05f, 0, -0.04f), At(0.07f, 0.06f, 0.3f), 0.15f * size, 0.15f * size, px => px.X % 4 == 0 ? c.BoneDark : c.Bone);
        m.Beam(limb, At(0.04f, -0.08f, 0.02f), At(0.075f, -0.04f, 0.46f), 0.09f * size, 0.24f * size, cover);
        for (var i = 0; i < 4; i++)
        {
            m.Flap(limb, At(0.1f + i * 0.004f, 0.02f - i * 0.055f, 0.1f + i * 0.02f), At(0.12f + i * 0.004f, 0.06f - i * 0.1f, 0.74f + i * 0.09f),
                Vector3.UnitY, 0.17f * size, CielPlume(c.Second, c.Stem, c.SecondTip, 0.7f));
            m.Flap(limb, At(0.08f + i * 0.005f, 0.05f - i * 0.02f, 0.28f), At(0.05f + i * 0.005f, 0.17f - i * 0.075f, 1.05f + i * 0.06f - i * i * 0.01f),
                Vector3.UnitY, 0.13f * size, CielPlume(c.Feather, c.Stem, c.Tip, 0.66f, true));
        }
        for (var i = 0; i < 3; i++)
            m.Flap(limb, At(0.132f + i * 0.004f, 0.08f - i * 0.07f, -0.02f), At(0.14f + i * 0.004f, 0.06f - i * 0.09f, 0.4f + i * 0.06f),
                Vector3.UnitY, 0.13f * size, CielPlume(c.Cover, c.Stem, c.Feather, 0.68f));
    }

    // ====================================================================================
    // Raie des nuages : la grande monture des Aïrans
    // ====================================================================================
    private static CreatureModel RaieNuagesModel()
    {
        const int Back = 0x4656B8, Deep = 0x2C3484, Mid = 0x6C84E0, Cloud = 0xF4F0FC, Shade = 0xCFC8EC, Lilac = 0xB49CF4,
            Gleam = 0xA8F4FF, Violet = 0x9B6CFF, Leather = 0xB8502E, LeatherDark = 0x7A2E22, Gold = 0xFFC94A, Cloth = 0xE8364E, Rope = 0xE8D8A8;
        var m = new Model();

        // La peau : dos indigo tacheté d'étoiles, flancs en volutes de nuage, ventre nacré.
        Func<Pixel, Paint> Skin(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 5 == 2 && px.Y % 4 != 0 ? Shade : Cloud;
            if (px.Face == Face.Top)
            {
                var mid = MathF.Abs(px.Y - (px.Rows - 1) / 2f);
                if (mid < 1) return px.X % 5 == 1 ? new Paint(Gleam, true) : Deep;
                if (Pelt.Grain(px.X, px.Y, salt, 41) == 0) return new(Gleam, true);
                return Pelt.Grain(px.X / 3, px.Y / 2, salt + 1, 6) == 0 ? Mid : Pelt.Grain(px.X / 2, px.Y / 2, salt + 2, 5) == 0 ? Deep : Back;
            }
            var low = (px.Y + 0.5f) / px.Rows;
            var wave = MathF.Sin(px.X * 0.55f + salt) * 0.09f;
            if (low + wave < 0.32f) return Cloud;
            if (low + wave < 0.42f) return Shade;
            if (low + wave < 0.52f) return Lilac;
            return Pelt.Grain(px.X / 2, px.Y / 2, salt, 7) == 0 ? Mid : Back;
        };

        // ---------- Le corps : trois volumes en fuseau, et le renflement du dos ----------
        m.Pivots[Limb.Body] = At(0, 0.55f, 0);
        m.Beam(Limb.Body, At(0, 0.55f, -0.95f), At(0, 0.57f, -0.35f), 0.82f, 0.36f, Skin(3));
        m.Beam(Limb.Body, At(0, 0.57f, -0.45f), At(0, 0.57f, 0.55f), 0.94f, 0.44f, Skin(5));
        m.Beam(Limb.Body, At(0, 0.56f, 0.45f), At(0, 0.55f, 1.05f), 0.6f, 0.3f, Skin(7));
        m.Beam(Limb.Body, At(0, 0.54f, 0.95f), At(0, 0.53f, 1.35f), 0.32f, 0.2f, Skin(9));

        // La quille nacrée, qui donne du ventre à la bête.
        m.Beam(Limb.Body, At(0, 0.35f, -0.7f), At(0, 0.34f, 0.5f), 0.56f, 0.16f,
            px => px.Face is Face.Left or Face.Right && px.Y == px.Rows / 2 && px.X % 5 == 2 ? new Paint(Gleam, true) : px.X % 6 == 0 ? Shade : Cloud);

        // Petites nageoires sous le ventre, qui touchent le sol au repos.
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Body, At(side * 0.3f, 0.42f, 0.35f), At(side * 0.62f, 0.04f, 0.8f), At(0, 0.3f, 1), 0.3f,
                (t, s, edge) => edge < 0.03f ? new(Violet, true) : MathF.Abs(MathF.IEEERemainder(s, 0.08f)) < 0.012f ? (Paint)Lilac : Shade);
            m.Flap(Limb.Body, At(side * 0.28f, 0.43f, -0.55f), At(side * 0.5f, 0.12f, -0.15f), At(0, 0.3f, 1), 0.22f,
                (t, s, edge) => edge < 0.03f ? new(Violet, true) : MathF.Abs(MathF.IEEERemainder(s, 0.08f)) < 0.012f ? (Paint)Lilac : Shade);
        }

        // ---------- La tête : large, avec deux cornes de nage enroulées ----------
        m.Pivots[Limb.Head] = At(0, 0.57f, -0.9f);
        m.Beam(Limb.Head, At(0, 0.57f, -0.88f), At(0, 0.56f, -1.32f), 0.68f, 0.3f, px =>
        {
            if (CielOeil(px, 7, 4, 0x58F0D0, Deep) is { } eye) return eye;
            if (px.Face == Face.Far)
                return px.Y == 2 && px.X > 2 && px.X < px.Columns - 3 ? Deep : px.Y < 2 ? Cloud : px.Y == 3 ? Shade : Back;
            return Skin(11)(px);
        });
        // Le bourrelet du front et sa perle de lumière.
        m.Beam(Limb.Head, At(0, 0.73f, -0.9f), At(0, 0.73f, -1.18f), 0.26f, 0.09f, Skin(12));
        m.Box(Limb.Head, At(0, 0.79f, -1.12f), At(0.1f, 0.07f, 0.1f), _ => new Paint(Gleam, true));
        foreach (var side in (float[])[-1, 1])
        {
            // L'arcade au-dessus de l'œil.
            m.Beam(Limb.Head, At(side * 0.3f, 0.71f, -1.0f), At(side * 0.33f, 0.7f, -1.3f), 0.1f, 0.06f, Pelt.Solid(Deep, Back, 2));
            Vector3[] horn = [At(side * 0.26f, 0.55f, -1.2f), At(side * 0.42f, 0.55f, -1.64f), At(side * 0.38f, 0.47f, -1.92f), At(side * 0.22f, 0.37f, -1.9f)];
            m.Beam(Limb.Head, horn[0], horn[1], 0.19f, 0.17f, px => px.Face == Face.Top ? Back : px.Face == Face.Bottom ? Cloud : Lilac);
            m.Beam(Limb.Head, horn[1], horn[2], 0.14f, 0.125f, px => px.X % 3 == 0 ? Mid : Lilac);
            m.Beam(Limb.Head, horn[2], horn[3], 0.09f, 0.085f, _ => new Paint(Gleam, true));
            // Deux barbillons de nuage.
            m.Flap(Limb.Head, At(side * 0.2f, 0.45f, -1.24f), At(side * 0.3f, 0.12f, -1.0f), At(0, 0, 1), 0.11f,
                (t, _, _) => t > 0.7f ? new(Gleam, true) : (Paint)Cloud);
        }

        // ---------- Les ailes : une voile continue, épaissie par trois étages de volumes ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            m.Pivots[limb] = At(side * 0.42f, 0.58f, 0);
            Vector3 P(float x, float y, float z) => At(side * x, y, z);

            Func<Pixel, Paint> Thick(float from) => px =>
            {
                if (px.Face == Face.Bottom) return (px.X + px.Y / 3) % 6 == 0 ? Shade : Cloud;
                if (px.Face == Face.Top)
                {
                    if (Pelt.Grain(px.X, px.Y, 13 + (int)(from * 9), 37) == 0) return new(Gleam, true);
                    return Pelt.Grain(px.X / 3, px.Y / 3, 15, 5) == 0 ? Mid : Pelt.Grain(px.X / 2, px.Y / 2, 17, 6) == 0 ? Deep : Back;
                }
                return px.Y == 0 ? Shade : Mid;
            };
            m.Box(limb, P(0.7f, 0.575f, -0.08f), At(0.62f, 0.23f, 1.06f), Thick(0.4f));
            m.Box(limb, P(1.25f, 0.58f, 0.04f), At(0.54f, 0.14f, 0.74f), Thick(0.9f));
            m.Box(limb, P(1.7f, 0.585f, 0.2f), At(0.42f, 0.076f, 0.44f), Thick(1.5f));

            // La voile : indigo au cœur, puis bleu, lilas, et un liseré qui luit.
            Vector2[] outline =
            [
                new(0.3f, -0.9f), new(0.9f, -0.72f), new(1.6f, -0.34f), new(2.25f, 0.12f), new(2.75f, 0.62f), new(2.95f, 0.98f),
                new(2.5f, 0.82f), new(2.2f, 0.92f), new(1.95f, 0.68f), new(1.72f, 0.95f), new(1.45f, 0.72f), new(1.18f, 1.0f),
                new(0.92f, 0.76f), new(0.66f, 1.02f), new(0.3f, 0.8f),
            ];
            m.Sheet(limb, P(0, 0.58f, 0), new Vector3(side, 0, 0), Vector3.UnitZ, outline, (p, edge) =>
            {
                if (edge < 0.04f) return new(Gleam, true);
                if (edge < 0.1f) return Lilac;
                // Des nervures en éventail depuis l'épaule.
                var from = p - new Vector2(0.2f, -0.3f);
                var angle = MathF.Atan2(from.Y, from.X);
                var r = from.Length();
                if (r > 0.9f && MathF.Abs(MathF.IEEERemainder(angle - 0.1f, 0.24f)) * r < 0.02f) return Lilac;
                // Trois ocelles en forme de gouttes de lumière.
                foreach (var (at, size) in ((Vector2, float)[])[(new(2.05f, 0.42f), 0.14f), (new(1.55f, 0.55f), 0.11f), (new(1.02f, 0.72f), 0.08f)])
                {
                    var d = Vector2.Distance(p, at);
                    if (d < size * 0.5f) return new(Cloud, true);
                    if (d < size) return new(Violet, true);
                    if (d < size * 1.4f) return Deep;
                }
                if (Pelt.Grain((int)(p.X * 32), (int)(p.Y * 32), 19, 53) == 0) return new(Gleam, true);
                var t = r + (Pelt.Grain((int)(p.X * 16), (int)(p.Y * 16), 21, 5) - 2) * 0.05f;
                return t < 0.9f ? Deep : t < 1.55f ? Back : t < 2.25f ? Mid : Lilac;
            });
            // Le bord d'attaque : un long bourrelet en deux tronçons.
            m.Beam(limb, P(0.4f, 0.585f, -0.82f), P(1.3f, 0.59f, -0.47f), 0.17f, 0.15f, px => px.X % 7 == 0 ? Deep : px.Face == Face.Bottom ? Cloud : Back);
            m.Beam(limb, P(1.25f, 0.588f, -0.5f), P(2.2f, 0.586f, 0.14f), 0.11f, 0.095f, px => px.X % 6 == 0 ? Deep : px.Face == Face.Bottom ? Cloud : Mid);
            m.Beam(limb, P(2.15f, 0.586f, 0.11f), P(2.72f, 0.583f, 0.64f), 0.06f, 0.055f, px => new Paint(px.X % 5 == 0 ? Lilac : Gleam, px.X % 5 != 0));
        }

        // ---------- La queue : trois tronçons, des ailerons et une lanterne ----------
        m.Pivots[Limb.Tail] = At(0, 0.54f, 1.3f);
        m.Pivots[Limb.Tail2] = At(0, 0.54f, 1.9f);
        m.Pivots[Limb.Tail3] = At(0, 0.54f, 2.45f);
        Func<Pixel, Paint> cord = px => px.X % 6 == 0 ? new Paint(Gleam, true) : px.Face == Face.Bottom ? Cloud : px.X % 6 == 3 ? Mid : Back;
        m.Beam(Limb.Tail, At(0, 0.54f, 1.27f), At(0, 0.54f, 1.93f), 0.15f, 0.13f, cord);
        m.Beam(Limb.Tail2, At(0, 0.54f, 1.88f), At(0, 0.54f, 2.47f), 0.1f, 0.09f, cord);
        m.Beam(Limb.Tail3, At(0, 0.54f, 2.43f), At(0, 0.54f, 2.95f), 0.06f, 0.055f, cord);
        m.Box(Limb.Tail3, At(0, 0.54f, 3.0f), At(0.14f, 0.14f, 0.14f), px => new Paint(px.X is 0 || px.Y is 0 ? Violet : Gleam, true));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Tail, At(side * 0.05f, 0.545f, 1.35f), At(side * 0.55f, 0.55f, 1.95f), At(0, 0, 1), 0.3f,
                (t, s, edge) => edge < 0.03f ? new Paint(Gleam, true) : t < 0.5f ? Back : Lilac);
            m.Flap(Limb.Tail3, At(side * 0.02f, 0.535f, 2.95f), At(side * 0.36f, 0.54f, 3.42f), At(0, 0, 1), 0.18f,
                (t, _, edge) => edge < 0.025f ? new(Gleam, true) : (Paint)Lilac);
        }
        m.Flap(Limb.Tail3, At(0, 0.54f, 2.98f), At(0, 0.62f, 3.55f), Vector3.UnitY, 0.2f,
            (t, _, edge) => edge < 0.025f ? new(Gleam, true) : (Paint)Violet);
        m.Flap(Limb.Body, At(0, 0.68f, 0.85f), At(0, 1.02f, 1.35f), At(0, -0.5f, 0.85f), 0.3f,
            (t, s, edge) => edge < 0.03f ? new Paint(Gleam, true) : t > 0.55f ? Lilac : Back);

        // ---------- La selle aïrane : tapis, siège, dosseret, rênes et sacoches ----------
        m.Box(Limb.Body, At(0, 0.8f, 0.0f), At(0.72f, 0.06f, 0.82f), px =>
        {
            var border = px.X < 2 || px.Y < 2 || px.X >= px.Columns - 2 || px.Y >= px.Rows - 2;
            if (border) return (px.X + px.Y) % 4 < 2 ? Gold : LeatherDark;
            return (px.X + px.Y) % 8 == 0 || (px.X - px.Y + 64) % 8 == 0 ? Gold : Cloth;
        });
        m.Box(Limb.Body, At(0, 0.875f, 0.02f), At(0.4f, 0.11f, 0.46f), px => px.Face == Face.Top
            ? px.Y == 0 || px.Y == px.Rows - 1 ? Gold : px.X % 4 == 0 ? LeatherDark : Leather
            : px.Y == px.Rows - 1 ? Gold : LeatherDark);
        m.Beam(Limb.Body, At(0, 0.88f, 0.21f), At(0, 1.14f, 0.31f), 0.34f, 0.09f, px => px.X >= px.Columns - 2 ? Gold : px.X % 3 == 0 ? LeatherDark : Leather);
        m.Beam(Limb.Body, At(0, 0.9f, -0.19f), At(0, 1.06f, -0.27f), 0.11f, 0.08f, px => px.X >= px.Columns - 2 ? Gold : LeatherDark);
        m.Box(Limb.Body, At(0, 1.08f, -0.28f), At(0.2f, 0.06f, 0.07f), _ => Gold);
        foreach (var side in (float[])[-1, 1])
        {
            // Rênes jusqu'à la tête.
            m.Beam(Limb.Body, At(side * 0.08f, 1.07f, -0.28f), At(side * 0.22f, 0.72f, -0.9f), 0.025f, 0.025f, _ => Rope);
            // Sangle, étrier et sacoche.
            m.Beam(Limb.Body, At(side * 0.36f, 0.82f, -0.12f), At(side * 0.485f, 0.55f, -0.12f), 0.07f, 0.035f, _ => LeatherDark);
            m.Box(Limb.Body, At(side * 0.5f, 0.52f, -0.12f), At(0.05f, 0.08f, 0.13f), _ => Gold);
            m.Box(Limb.Body, At(side * 0.4f, 0.76f, 0.36f), At(0.19f, 0.22f, 0.26f), px =>
                px.Face == Face.Top ? Leather : px.Y >= px.Rows - 3 ? px.X % 4 == 1 ? Gold : LeatherDark : Leather);
            // Une lanterne de route et un fanion.
            m.Beam(Limb.Body, At(side * 0.25f, 0.82f, 0.38f), At(side * 0.34f, 1.22f, 0.54f), 0.03f, 0.03f, _ => Rope);
            m.Box(Limb.Body, At(side * 0.34f, 1.25f, 0.55f), At(0.09f, 0.11f, 0.09f), px => px.Face is Face.Top or Face.Bottom ? Gold : new Paint(0xFFE89A, true));
            m.Flap(Limb.Body, At(side * 0.31f, 1.1f, 0.5f), At(side * 0.36f, 1.04f, 0.98f), Vector3.UnitY, 0.17f,
                (t, s, edge) => edge < 0.022f ? Gold : MathF.Abs(s) < 0.02f ? Gold : Cloth);
        }

        return new(Species.RaieNuages, "Raie des nuages",
            "Grande monture des Aïrans, entre les Îles Flottantes. Elle porte un veilleur et ses sacoches d'île en île.", 3f, 14f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, t) => anim switch
            {
                Anim.Sommeil => 0.02f + MathF.Sin(t * 1.1f) * 0.02f,
                Anim.Vol => 0.65f + MathF.Sin(t * 1.8f - 1.3f) * 0.14f,
                Anim.Fuite => 0.6f + MathF.Sin(t * 3.2f - 1.3f) * 0.16f,
                _ => 0.34f + MathF.Sin(t * 1.3f - 1.2f) * 0.07f,
            },
            Moves = (limb, anim, t) =>
            {
                var rate = anim switch { Anim.Vol => 1.8f, Anim.Fuite => 3.2f, Anim.Sommeil => 0.8f, _ => 1.3f };
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    var roll = anim switch
                    {
                        Anim.Sommeil => -0.1f + MathF.Sin(t * rate) * 0.025f,
                        Anim.Vol => 0.08f + MathF.Sin(t * rate) * 0.34f,
                        Anim.Fuite => 0.08f + MathF.Sin(t * rate) * 0.42f,
                        _ => 0.09f + MathF.Sin(t * rate) * 0.14f,
                    };
                    return new(0, 0, side * roll);
                }
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k >= 0)
                    return new(MathF.Sin(t * rate - 1.6f - k * 0.8f) * (anim == Anim.Sommeil ? 0.015f : 0.11f),
                        MathF.Sin(t * rate * 0.5f - k * 0.7f) * 0.09f + (anim == Anim.Sommeil ? 0.28f : 0));
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.08f, 0),
                        Anim.Curieux => new(0.14f + MathF.Sin(t * 2.6f) * 0.08f, MathF.Sin(t * 1.4f) * 0.18f),
                        _ => new(MathF.Sin(t * rate - 0.6f) * 0.05f, 0),
                    };
                return default(LimbPose);
            },
        };
    }

    // ====================================================================================
    // Colibri-prisme : un petit joyau qui fait du surplace
    // ====================================================================================
    private static CreatureModel ColibriPrismeModel()
    {
        const int Emerald = 0x12B48C, Sea = 0x0A7A78, Leaf = 0x7AF0B0, Indigo = 0x3C2C90, Violet = 0x9B6CFF, Magenta = 0xF0308C,
            Rose = 0xFF86C0, Gold = 0xFFD24A, Belly = 0xF2FCEC, Beak = 0x2A1C40, Cyan = 0x60F0FF, Blue = 0x4AA8FF;
        var m = new Model();
        int[] prism = [0xFF5A8A, 0xFF9A40, 0xFFE458, 0x6CF08C, 0x48D8F8, 0x6C7CFF, 0xB87CFF];

        // Des écailles de plumes irisées : elles changent de couleur d'une rangée à l'autre.
        Func<Pixel, Paint> Irid(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Belly;
            if (px.Face == Face.Top) return (px.X + px.Y) % 3 == 0 ? Violet : (px.X / 2) % 2 == 0 ? Indigo : Sea;
            var low = (px.Y + 0.5f) / px.Rows;
            if (low < 0.25f) return Belly;
            if (low < 0.4f) return (px.X + px.Y) % 2 == 0 ? Leaf : Belly;
            if (low > 0.8f) return (px.X + px.Y) % 2 == 0 ? Indigo : Sea;
            var at = (px.X + px.Y * 2 + salt) % 5;
            return at == 0 ? new Paint(Leaf, true) : at == 1 ? Sea : Emerald;
        };

        // ---------- Corps, penché comme un colibri en vol stationnaire ----------
        m.Pivots[Limb.Body] = At(0, 0.55f, 0);
        m.Beam(Limb.Body, At(0, 0.5f, 0.12f), At(0, 0.64f, -0.13f), 0.22f, 0.24f, Irid(1));
        m.Beam(Limb.Body, At(0, 0.44f, 0.24f), At(0, 0.53f, 0.05f), 0.15f, 0.15f, Irid(3));
        // La gorge de rubis, qui étincelle.
        m.Beam(Limb.Body, At(0, 0.54f, -0.08f), At(0, 0.66f, -0.2f), 0.18f, 0.12f,
            px => new Paint((px.X + px.Y) % 3 == 0 ? Rose : Magenta, (px.X + px.Y * 2) % 3 != 1));
        foreach (var x in (float[])[-1, 0, 1])
            m.Flap(Limb.Body, At(x * 0.05f, 0.57f, -0.17f - MathF.Abs(x) * -0.01f), At(x * 0.12f, 0.43f, -0.14f), Vector3.UnitX, 0.09f,
                (t, _, _) => new(t > 0.55f ? Rose : Magenta, t > 0.55f));

        // Les petites pattes repliées.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            m.Pivots[limb] = At(side * 0.06f, 0.45f, 0.08f);
            m.Beam(limb, At(side * 0.06f, 0.47f, 0.08f), At(side * 0.07f, 0.34f, 0.1f), 0.032f, 0.032f, _ => Gold);
            for (var toe = -1; toe <= 1; toe += 2)
                m.Beam(limb, At(side * 0.07f, 0.35f, 0.1f), At(side * 0.07f + toe * 0.025f, 0.315f, 0.05f), 0.022f, 0.022f, _ => Gold);
        }

        // ---------- Tête, long bec en aiguille et huppe en prismes ----------
        m.Pivots[Limb.Head] = At(0, 0.66f, -0.1f);
        m.Beam(Limb.Head, At(0, 0.715f, -0.09f), At(0, 0.72f, -0.33f), 0.215f, 0.2f, px =>
        {
            if (CielOeil(px, 3, 2, Gold, Indigo) is { } eye) return eye;
            if (px.Face == Face.Top) return px.X % 2 == 0 ? Violet : Indigo;
            if (px.Face == Face.Bottom) return Magenta;
            if (px.Face is Face.Left or Face.Right) return px.Y == 0 ? Rose : px.Y == 1 ? Belly : (px.X + px.Y) % 3 == 0 ? Leaf : Emerald;
            return px.Y < 2 ? Rose : Emerald;
        });
        m.Beam(Limb.Head, At(0, 0.705f, -0.32f), At(0, 0.69f, -0.47f), 0.062f, 0.055f, px => px.X < 2 ? Gold : Beak);
        m.Beam(Limb.Head, At(0, 0.69f, -0.46f), At(0, 0.655f, -0.72f), 0.032f, 0.032f, _ => Beak);
        for (var i = 0; i < 4; i++)
        {
            var color = prism[(i * 2 + 1) % prism.Length];
            m.Flap(Limb.Head, At(0, 0.8f, -0.27f + i * 0.055f), At(0, 1.0f - i * 0.03f, -0.19f + i * 0.09f), At(0, -0.4f, 0.9f), 0.065f,
                (t, _, _) => new(color, t > 0.5f));
        }

        // ---------- Ailes : un bras en volume, puis des plumes en arc-en-ciel ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = At(side * 0.1f, 0.67f, -0.03f);
            m.Pivots[limb] = root;
            Vector3 P(float x, float y, float z) => root + At(side * x, y, z);
            m.Beam(limb, P(-0.03f, 0, 0), P(0.17f, 0.075f, -0.02f), 0.085f, 0.06f, px => px.X % 3 == 0 ? Indigo : Emerald);
            m.Beam(limb, P(0.16f, 0.07f, -0.02f), P(0.31f, 0.13f, 0.01f), 0.055f, 0.04f, px => px.X % 3 == 0 ? Sea : Leaf);
            m.Beam(limb, P(0.01f, 0.0f, 0.06f), P(0.19f, 0.07f, 0.06f), 0.1f, 0.032f, px => (px.X + px.Y) % 3 == 0 ? Violet : Indigo);
            for (var i = 0; i < 7; i++)
            {
                var u = i / 6f;
                var color = prism[6 - i];
                var from = P(0.03f + u * 0.27f, 0.014f + u * 0.11f - i * 0.0042f, 0.02f);
                var to = P(0.08f + u * 0.62f, -0.015f + u * 0.3f - i * 0.0042f, 0.36f - u * u * 0.3f);
                m.Flap(limb, from, to, At(side, 0.35f, 0.25f), 0.125f,
                    (t, s, edge) => edge < 0.016f ? new(0xFFFFFF, true) : MathF.Abs(s) < 0.012f ? (Paint)Pelt.Tone(color, 0.7f)
                        : new(t < 0.3f ? Pelt.Mix(Emerald, color, t * 3.3f) : color, t > 0.55f));
            }
        }

        // ---------- Queue : un éventail court et deux longs rubans à cristaux ----------
        m.Pivots[Limb.Tail] = At(0, 0.46f, 0.22f);
        m.Pivots[Limb.Tail2] = At(0, 0.36f, 0.56f);
        for (var i = -2; i <= 2; i++)
        {
            var color = prism[(i + 5) % prism.Length];
            m.Flap(Limb.Tail, At(i * 0.025f, 0.47f + i * 0.004f, 0.2f), At(i * 0.12f, 0.33f + i * 0.004f, 0.52f - Math.Abs(i) * 0.035f), Vector3.UnitX, 0.1f,
                (t, s, edge) => edge < 0.014f ? Indigo : t > 0.6f ? new Paint(color, true) : Sea);
        }
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Tail, At(side * 0.035f, 0.46f, 0.22f), At(side * 0.1f, 0.36f, 0.58f), 0.03f, 0.03f, _ => Violet);
            m.Beam(Limb.Tail2, At(side * 0.098f, 0.363f, 0.56f), At(side * 0.2f, 0.34f, 0.88f), 0.026f, 0.026f, _ => Blue);
            m.Beam(Limb.Tail2, At(side * 0.198f, 0.34f, 0.87f), At(side * 0.22f, 0.44f, 1.06f), 0.022f, 0.022f, _ => Cyan);
            // Le cristal au bout : deux losanges croisés.
            Vector3 gem = At(side * 0.22f, 0.44f, 1.05f), end = At(side * 0.235f, 0.52f, 1.22f);
            foreach (var across in (Vector3[])[Vector3.UnitX, Vector3.UnitY])
                m.Flap(Limb.Tail2, gem, end, across, 0.13f, (t, s, edge) => new(edge < 0.018f ? 0xFFFFFF : s < 0 ? Cyan : Violet, true));
        }

        return new(Species.ColibriPrisme, "Colibri-prisme",
            "Butine les fleurs-voiles des Îles Flottantes. Le suivre mène aux bosquets cachés ; il aime le nectar.", 2f, 9f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, t) => anim == Anim.Sommeil ? -0.26f + MathF.Sin(t * 1.4f) * 0.008f
                : 0.3f + MathF.Sin(t * 3.1f) * 0.05f + MathF.Sin(t * 1.7f) * 0.03f,
            Moves = (limb, anim, t) =>
            {
                var sleep = anim == Anim.Sommeil;
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    if (sleep) return new(0, side * -1.15f, side * -0.3f);
                    var rate = anim == Anim.Fuite ? 34f : 26f;
                    return new(0, side * MathF.Cos(t * rate) * 0.25f, side * (0.05f + MathF.Sin(t * rate) * 0.7f));
                }
                if (limb == Limb.Tail) return new(sleep ? -0.25f : MathF.Sin(t * 3.1f - 1) * 0.16f - (anim == Anim.Fuite ? -0.25f : 0), 0);
                if (limb == Limb.Tail2) return new(MathF.Sin(t * 3.1f - 2) * (sleep ? 0.02f : 0.2f), MathF.Sin(t * 1.9f) * 0.08f);
                if (limb == Limb.Head)
                    return sleep ? new(-0.45f, 0.5f)
                        : anim == Anim.Curieux ? new(MathF.Sin(t * 5) * 0.2f, MathF.Sin(t * 2.3f) * 0.4f, MathF.Sin(t * 1.3f) * 0.3f)
                        : new(MathF.Sin(t * 1.3f) * 0.07f, anim == Anim.Repos ? MathF.Sin(t * 0.9f) * 0.3f : 0);
                if (limb is Limb.LegBL or Limb.LegBR) return new(anim == Anim.Fuite ? -0.9f : MathF.Sin(t * 3.1f) * 0.1f, 0);
                return default(LimbPose);
            },
        };
    }

    // ====================================================================================
    // Lion ailé : le gardien des ports du ciel
    // ====================================================================================
    private static Rig LionAileRig => new(new(-0.38f, 0.86f), new(-0.26f, 0.5f), new(-0.4f, 0.16f), new(0.42f, 0.86f), new(0.26f, 0.53f), new(0.52f, 0.27f), 1.1f);

    private static CreatureModel LionAileModel()
    {
        const int Coat = 0xF0B04C, Light = 0xFFD27A, Dark = 0xC07A2C, Night = 0x84481E, Cream = 0xFFF0CC, Claw = 0x4A2C50,
            Mane = 0xC0392E, ManeDeep = 0x7E1E3C, ManeLight = 0xF46A2C, Gold = 0xFFDC5A, Nose = 0x7A2C44, Turquoise = 0x38E8D0,
            Ivory = 0xF8F4FF, IvoryDark = 0xC8BCE8, Blue = 0x3E7CE8, Violet = 0x7A48D8, Glow = 0xA8FFF0;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Cream, 41);
        var legs = new Pelt(Coat, Light, Dark, Night, Cream, Cream, Dark, Dark, Gold, Gold) { Glows = false };
        var plumage = new CielPlumage(Coat, Dark, Ivory, IvoryDark, Blue, Cream, Glow, Ivory, Violet);

        // ---------- Corps : poitrail large, taille fine, croupe ronde ----------
        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Beam(Limb.Body, At(0, 0.93f, -0.52f), At(0, 0.9f, -0.08f), 0.54f, 0.54f, fur);
        m.Beam(Limb.Body, At(0, 0.89f, -0.14f), At(0, 0.9f, 0.3f), 0.42f, 0.42f, fur);
        m.Beam(Limb.Body, At(0, 0.9f, 0.24f), At(0, 0.93f, 0.6f), 0.48f, 0.47f, fur);
        foreach (var side in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(side * 0.13f, 0.82f - MathF.Abs(side) * 0.03f, -0.5f - side * 0.004f), At(side * 0.18f, 0.44f, -0.62f - MathF.Abs(side) * 0.01f), Vector3.UnitX, 0.2f, Mane, ManeLight);

        // ---------- Tête : couronne de crinière en deux rangs, museau carré ----------
        m.Pivots[Limb.Head] = At(0, 1.08f, -0.46f);
        Func<Pixel, Paint> maneBox = px =>
        {
            var strand = Pelt.Grain(px.X + (int)px.Face * 13, (px.Y + Pelt.Grain(px.X, 0, 43, 4)) / 4, 43, 6);
            return strand == 0 ? ManeLight : strand == 1 ? ManeDeep : Mane;
        };
        m.Beam(Limb.Head, At(0, 1.0f, -0.38f), At(0, 1.22f, -0.66f), 0.42f, 0.44f, maneBox);
        m.Box(Limb.Head, At(0, 1.28f, -0.67f), At(0.58f, 0.56f, 0.22f), maneBox);
        // Les mèches rayonnent autour de la face : un rang rouge, puis un rang d'or lumineux.
        Vector3 center = At(0, 1.28f, -0.66f);
        for (var i = 0; i < 14; i++)
        {
            var a = i * MathF.Tau / 14 + 0.22f;
            var radial = new Vector3(MathF.Cos(a), MathF.Sin(a), 0);
            var tangent = new Vector3(-radial.Y, radial.X, 0);
            var reach = 0.52f + (MathF.Sin(a) < -0.5f ? 0.06f : 0) + (i % 2) * 0.05f;
            m.Tuft(Limb.Head, center + radial * 0.2f + At(0, 0, (i % 3) * 0.011f), center + radial * reach + At(0, 0, 0.13f), tangent, 0.25f, Mane, ManeLight);
            var b = a + MathF.Tau / 28;
            var out_ = new Vector3(MathF.Cos(b), MathF.Sin(b), 0);
            m.Tuft(Limb.Head, center + out_ * 0.2f + At(0, 0, -0.08f - (i % 3) * 0.009f), center + out_ * 0.42f + At(0, 0, -0.05f),
                new Vector3(-out_.Y, out_.X, 0), 0.19f, ManeLight, Gold, i % 2 == 0);
        }
        m.Beam(Limb.Head, At(0, 1.3f, -0.68f), At(0, 1.29f, -0.98f), 0.38f, 0.36f, px =>
        {
            if (CielOeil(px, 4, 6, Turquoise, Night) is { } eye) return eye;
            if (px.Face == Face.Far)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                // De face : des yeux en amande sous un sourcil.
                if (px.Y == 8 && x is >= 1 and <= 4) return Night;
                if (px.Y == 7 && x == 2) return new(0xFFFFFF, true);
                if (px.Y is 6 or 7 && x is 2 or 3) return x == 3 && px.Y == 6 ? (Paint)0x150E22 : new Paint(Turquoise, true);
                return x >= 5 && px.Y > 5 ? Light : Coat;
            }
            if (px.Face == Face.Top) return px.Y is 5 or 6 && px.X > 3 ? Light : Coat;
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 1.215f, -0.95f), At(0, 1.2f, -1.14f), 0.23f, 0.17f, px =>
        {
            if (px.Face == Face.Far)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (px.Y >= px.Rows - 2 && x >= 2) return Nose;
                if (px.Y >= 1 && px.Y < px.Rows - 2 && x == 3) return Nose;
                return Cream;
            }
            if (px.Face == Face.Top) return px.X >= px.Columns - 2 ? Nose : Light;
            if (px.Face is Face.Left or Face.Right) return px.Y == 0 ? Nose : px.Y is 2 && px.X % 2 == 1 ? Dark : Cream;
            return Cream;
        });
        m.Box(Limb.Head, At(0, 1.105f, -1.03f), At(0.16f, 0.07f, 0.16f), px => px.Face == Face.Top ? Nose : Cream);
        foreach (var side in (float[])[-1, 1])
        {
            // Oreilles en volume, et longues moustaches.
            m.Beam(Limb.Head, At(side * 0.15f, 1.44f, -0.76f), At(side * 0.23f, 1.63f, -0.74f), 0.13f, 0.07f,
                px => px.Face == Face.Bottom && px.X > 1 && px.Y > 0 && px.Y < px.Rows - 1 ? Nose : Coat);
            m.Beam(Limb.Head, At(side * 0.22f, 1.61f, -0.74f), At(side * 0.25f, 1.69f, -0.73f), 0.06f, 0.05f, _ => ManeDeep);
            for (var i = 0; i < 2; i++)
                m.Beam(Limb.Head, At(side * 0.09f, 1.2f - i * 0.04f, -1.1f), At(side * 0.34f, 1.21f - i * 0.09f, -1.04f), 0.012f, 0.012f, _ => Cream);
        }
        // La crinière retombe en mèches épaisses sur la nuque et les épaules, pour le profil.
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 4; i++)
            {
                var from = At(side * (0.22f + i * 0.006f), 1.46f - i * 0.15f, -0.64f + i * 0.015f);
                m.Tuft(Limb.Head, from, from + At(side * 0.14f, -0.1f - i * 0.015f, 0.36f - i * 0.02f), At(side * 0.35f, 1, 0), 0.22f, i % 2 == 0 ? Mane : ManeDeep, ManeLight);
            }
        for (var i = -1; i <= 1; i++)
            m.Tuft(Limb.Head, At(i * 0.13f, 1.48f - MathF.Abs(i) * 0.03f, -0.62f), At(i * 0.19f, 1.55f - MathF.Abs(i) * 0.08f, -0.18f), Vector3.UnitX, 0.21f, Mane, ManeLight);
        // La gemme de clarté au front.
        m.Box(Limb.Head, At(0, 1.445f, -0.975f), At(0.07f, 0.09f, 0.035f), px => new Paint(px.Y > 1 ? Glow : Turquoise, true));

        // ---------- Queue en trois tronçons, terminée par un panache ----------
        Vector3[] tail = [At(0, 0.98f, 0.58f), At(0, 0.8f, 0.92f), At(0, 0.82f, 1.26f), At(0, 1.08f, 1.46f)];
        Limb[] joints = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[joints[i]] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            m.Beam(joints[i], tail[i] - d * 0.025f, tail[i + 1] + d * 0.025f, 0.11f - i * 0.02f, 0.11f - i * 0.02f, fur);
        }
        m.Box(Limb.Tail3, tail[3], At(0.13f, 0.13f, 0.13f), maneBox);
        foreach (var (x, y, z) in ((float, float, float)[])[(0, 0.36f, 0.14f), (-0.17f, 0.26f, 0.12f), (0.17f, 0.26f, 0.12f), (0, 0.1f, 0.33f)])
            m.Tuft(Limb.Tail3, tail[3] + At(x * 0.1f, 0, 0), tail[3] + At(x, y, z), x == 0 && y < 0.2f ? Vector3.UnitY : Vector3.UnitX, 0.17f, Mane, Gold, true);

        // ---------- Ailes : repliées au repos, grandes ouvertes en vol ----------
        foreach (var (folded, open, side) in ((Limb, Limb, float)[])[(Limb.ArmL, Limb.WingL, -1), (Limb.ArmR, Limb.WingR, 1)])
        {
            CielAileRepliee(m, folded, side, At(side * 0.24f, 1.11f, -0.28f), 1.05f, plumage);
            CielAile(m, open, side, At(side * 0.22f, 1.16f, -0.22f), 1.1f, plumage);
        }

        m.Legs(LionAileRig, 0.2f, 0.22f, 1.22f, legs, Claw, Night);

        return new(Species.LionAile, "Lion ailé",
            "Gardien des ports du ciel. Les Aïrans le prient de veiller sur leurs montures ; apprivoisé, il porte un veilleur.", 1.1f, 8f, m.Pivots)
        {
            Triangles = m.Tris,
            Legs = LionAileRig,
            SleepLift = -0.55f,
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => anim is Anim.Vol or Anim.Fuite,
                Limb.ArmL or Limb.ArmR => anim is not (Anim.Vol or Anim.Fuite),
                _ => true,
            },
            Bob = (anim, t) => anim switch
            {
                Anim.Vol => 0.55f + MathF.Sin(t * 2.6f - 1.4f) * 0.12f,
                Anim.Fuite => 0.3f + MathF.Sin(t * 4 - 1.4f) * 0.14f,
                _ => null,
            },
            Moves = (limb, anim, t) =>
            {
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    var rate = anim == Anim.Fuite ? 4f : 2.6f;
                    return new(0, side * MathF.Cos(t * rate) * 0.1f, side * (0.14f + MathF.Sin(t * rate) * 0.48f));
                }
                if (limb is Limb.ArmL or Limb.ArmR)
                {
                    var side = limb == Limb.ArmL ? -1 : 1;
                    return new(0, 0, side * (anim == Anim.Curieux ? 0.1f + MathF.Sin(t * 4) * 0.05f : MathF.Sin(t * 1.6f) * 0.02f));
                }
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k >= 0)
                    return anim == Anim.Sommeil ? new(k == 0 ? -0.1f : k == 1 ? -0.1f : -0.35f, k == 0 ? 0.3f : 0.45f)
                        : new((anim is Anim.Fuite or Anim.Vol ? (k == 0 ? 0.1f : -0.2f) : 0) + MathF.Sin(t * 2 - k) * 0.08f, MathF.Sin(t * 1.7f - k * 0.9f) * 0.2f);
                if (limb == Limb.Head && anim == Anim.Sommeil) return new(-0.2f + MathF.Sin(t * 1.2f) * 0.02f, 0.2f);
                return null;
            },
        };
    }

    // ====================================================================================
    // Ballonneau : une petite bête portée par sa poche d'air
    // ====================================================================================
    private static CreatureModel BallonneauModel()
    {
        const int Peach = 0xFF9A72, Coral = 0xE8486C, CoralDark = 0xA82C5C, Cream = 0xFFF2DA, Plum = 0x6A2C68,
            Teal = 0x1E9C9A, Sea = 0x14686E, Mint = 0x5CD8C0, Turquoise = 0x38E8D0, Pale = 0xC8FFF4, Gold = 0xFFD65A, Ink = 0x1C1030;
        var m = new Model();
        var fur = Craft.Fur(Teal, Mint, Sea, Cream, 47, 0.3f);

        // ---------- La poche d'air : huit pans penchés par étage, comme une vraie montgolfière ----------
        m.Pivots[Limb.Body] = At(0, 0.6f, 0);
        (float Y, float R)[] rings = [(0.63f, 0.11f), (0.8f, 0.36f), (1.04f, 0.47f), (1.29f, 0.37f), (1.45f, 0.13f)];
        Vector3 Corner(int ring, int k)
        {
            var a = (k + 0.5f) * MathF.Tau / 8;
            return At(MathF.Sin(a) * rings[ring].R, rings[ring].Y, 0.08f + MathF.Cos(a) * rings[ring].R);
        }
        for (var i = 0; i < 4; i++)
        for (var k = 0; k < 8; k++)
        {
            Vector3 a = Corner(i, k - 1), b = Corner(i, k), c = Corner(i + 1, k - 1), d = Corner(i + 1, k);
            Vector3 low = (a + b) / 2, high = (c + d) / 2;
            var right = Vector3.Normalize(b - a);
            var height = Vector3.Distance(low, high);
            var up = (high - low) / height;
            float w0 = Vector3.Distance(a, b) / 2, w1 = Vector3.Distance(c, d) / 2;
            int stage = i, gore = k;
            m.Sheet(Limb.Body, low, right, up, [new(-w0 - 0.012f, -0.012f), new(w0 + 0.012f, -0.012f), new(w1 + 0.012f, height + 0.012f), new(-w1 - 0.012f, height + 0.012f)],
                (p, edge) =>
                {
                    var t = p.Y / height;
                    // Le bas est crème, puis les fuseaux alternent corail et pêche.
                    if (stage == 0) return t > 0.7f ? Gold : Cream;
                    var main = gore % 2 == 0 ? Coral : Peach;
                    // Une guirlande de pointes dorées à l'étage le plus large.
                    if (stage == 1 && t > 0.72f + MathF.Abs(p.X) * 1.1f) return new Paint(Gold, true);
                    if (stage == 2 && MathF.Abs(p.X) + MathF.Abs(t - 0.45f) * height < 0.065f) return new Paint(MathF.Abs(p.X) < 0.02f ? Pale : Turquoise, true);
                    if (stage == 3 && t > 0.62f) return CoralDark;
                    if (edge < 0.055f) return gore % 2 == 0 ? CoralDark : Coral;
                    return MathF.Abs(p.X) < 0.017f ? Cream : main;
                });
        }
        // Les côtes, bien en relief, de bas en haut.
        for (var i = 0; i < 4; i++)
        for (var k = 0; k < 8; k++)
        {
            var thick = 0.04f + (i % 2) * 0.004f;
            m.Beam(Limb.Body, Corner(i, k), Corner(i + 1, k), thick, thick, px => px.X % 5 == 0 ? Gold : Plum);
        }
        // La valve, sa couronne de pétales et son bourgeon de lumière.
        m.Box(Limb.Body, At(0, 1.45f, 0.08f), At(0.24f, 0.05f, 0.24f), _ => Plum);
        for (var i = 0; i < 6; i++)
        {
            var a = i * MathF.Tau / 6 + 0.2f;
            var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            m.Flap(Limb.Body, At(0, 1.465f + i * 0.003f, 0.08f) + d * 0.05f, At(0, 1.6f + i * 0.003f, 0.08f) + d * 0.29f, new Vector3(-d.Z, 0, d.X), 0.15f,
                (t, w, edge) => edge < 0.022f ? new Paint(Turquoise, true) : MathF.Abs(w) < 0.013f ? (Paint)Mint : Teal);
        }
        m.Beam(Limb.Body, At(0, 1.46f, 0.08f), At(0, 1.66f, 0.11f), 0.028f, 0.028f, _ => Sea);
        m.Box(Limb.Body, At(0, 1.68f, 0.11f), At(0.08f, 0.08f, 0.08f), px => new Paint(px.Face == Face.Top ? Pale : Gold, true));
        // Une collerette de voiles là où la poche naît du dos.
        for (var i = 0; i < 8; i++)
        {
            var a = i * MathF.Tau / 8;
            var d = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
            m.Flap(Limb.Body, At(0, 0.69f, 0.08f) + d * 0.1f, At(0, 0.61f - (i % 2) * 0.04f, 0.08f) + d * 0.39f, new Vector3(-d.Z, 0, d.X), 0.17f,
                (t, w, edge) => edge < 0.022f ? new Paint(Gold, true) : t > 0.62f ? Mint : Cream);
        }

        // ---------- Le petit corps sous la poche ----------
        m.Beam(Limb.Body, At(0, 0.54f, 0.3f), At(0, 0.55f, -0.04f), 0.23f, 0.21f, fur);
        m.Beam(Limb.Body, At(0, 0.55f, 0.02f), At(0, 0.57f, -0.27f), 0.27f, 0.25f, fur);
        m.Beam(Limb.Body, At(0, 0.6f, 0.08f), At(0, 0.68f, 0.08f), 0.17f, 0.17f, _ => Sea);
        foreach (var x in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(x * 0.07f, 0.56f, -0.26f - MathF.Abs(x) * -0.008f), At(x * 0.11f, 0.38f, -0.33f), Vector3.UnitX, 0.12f, Cream, Pale);

        // ---------- La tête : devant la poche, les yeux sur les côtés, le museau en relief ----------
        m.Pivots[Limb.Head] = At(0, 0.6f, -0.24f);
        m.Beam(Limb.Head, At(0, 0.58f, -0.24f), At(0, 0.67f, -0.42f), 0.19f, 0.18f, fur);
        m.Beam(Limb.Head, At(0, 0.7f, -0.37f), At(0, 0.69f, -0.63f), 0.31f, 0.27f, px =>
        {
            if (CielOeil(px, 4, 4, Gold, Ink) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right)
                return px.Y is 2 or 3 && px.X is 2 or 3 ? Coral : px.Y < 2 ? Cream : fur(px);
            if (px.Face == Face.Top) return MathF.Abs(px.Y - (px.Rows - 1) / 2f) < 1 ? Gold : fur(px);
            if (px.Face == Face.Far)
            {
                var side = Math.Min(px.X, px.Columns - 1 - px.X);
                if (px.Y == 6 && side <= 2) return Ink;
                if (px.Y == 5 && side <= 1) return side == 0 ? new Paint(Gold, true) : new Paint(0xFFFFFF, true);
                if (px.Y == 4 && side <= 1) return side == 0 ? (Paint)Ink : new Paint(Gold, true);
            }
            return px.Face == Face.Bottom || px.Y < 3 ? Cream : Teal;
        });
        m.Beam(Limb.Head, At(0, 0.65f, -0.61f), At(0, 0.64f, -0.75f), 0.17f, 0.12f, px =>
            px.Face is Face.Left or Face.Right && px.Y == 1 ? Sea : px.Face == Face.Far && px.Y == 1 && px.X > 0 && px.X < px.Columns - 1 ? Plum : Cream);
        m.Box(Limb.Head, At(0, 0.705f, -0.745f), At(0.085f, 0.055f, 0.05f), px => px.Face == Face.Top ? Coral : Plum);
        m.Box(Limb.Head, At(0, 0.835f, -0.6f), At(0.05f, 0.05f, 0.04f), _ => new Paint(Turquoise, true));
        foreach (var side in (float[])[-1, 1])
        {
            // L'arcade, en relief au-dessus de l'œil, et la babine sous le museau.
            m.Beam(Limb.Head, At(side * 0.15f, 0.792f, -0.46f), At(side * 0.145f, 0.782f, -0.638f), 0.05f, 0.04f, _ => Sea);
            m.Beam(Limb.Head, At(side * 0.07f, 0.61f, -0.6f), At(side * 0.065f, 0.605f, -0.73f), 0.055f, 0.05f, _ => Mint);
            // De grandes oreilles en feuille, couchées vers l'arrière.
            m.Beam(Limb.Head, At(side * 0.09f, 0.8f, -0.45f), At(side * 0.19f, 0.9f, -0.44f), 0.08f, 0.05f, fur);
            m.Flap(Limb.Head, At(side * 0.16f, 0.87f, -0.44f), At(side * 0.5f, 1.06f, -0.34f), At(-side * 0.5f, 0.85f, 0.15f), 0.19f,
                (t, w, edge) => edge < 0.022f ? Sea : t > 0.76f ? new Paint(Gold, true) : MathF.Abs(w) < 0.035f ? Coral : Mint);
            m.Tuft(Limb.Head, At(side * 0.14f, 0.66f, -0.46f), At(side * 0.29f, 0.6f, -0.35f), Vector3.UnitY, 0.11f, Mint, Cream);
            for (var i = 0; i < 2; i++)
                m.Beam(Limb.Head, At(side * 0.07f, 0.65f - i * 0.025f, -0.71f), At(side * 0.23f, 0.66f - i * 0.065f, -0.67f), 0.011f, 0.011f, _ => Pale);
        }

        // ---------- Deux voiles sur les côtés de la poche, qui rament dans l'air ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            var root = At(side * 0.43f, 1.01f, 0.08f);
            m.Pivots[limb] = root;
            m.Beam(limb, root - At(side * 0.04f, 0, 0), root + At(side * 0.09f, 0.02f, 0.02f), 0.08f, 0.07f, px => px.X % 3 == 0 ? Gold : Plum);
            for (var i = 0; i < 3; i++)
                m.Flap(limb, root + At(side * 0.05f, 0.02f - i * 0.018f + i * 0.001f, 0),
                    root + At(side * (0.5f - i * 0.05f), 0.23f - i * 0.21f, 0.14f + i * 0.11f), At(0, 1, 0.3f + i * 0.2f), 0.23f - i * 0.018f,
                    (t, w, edge) => edge < 0.022f ? new Paint(Turquoise, true) : MathF.Abs(MathF.IEEERemainder(w, 0.055f)) < 0.01f ? (Paint)Teal : t < 0.45f ? Mint : Cream);
        }

        // ---------- Quatre petites pattes, avec leurs doigts ----------
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.11f, z = front ? -0.17f : 0.2f;
            m.Pivots[limb] = At(x, 0.5f, z);
            m.Beam(limb, At(x, 0.53f, z), At(side * 0.17f, 0.38f, z + 0.02f), 0.085f, 0.095f, fur);
            m.Beam(limb, At(side * 0.168f, 0.4f, z + 0.02f), At(side * 0.175f, 0.27f, z - 0.04f), 0.055f, 0.055f, _ => Sea);
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(side * 0.175f + toe * 0.022f, 0.275f, z - 0.035f), At(side * 0.175f + toe * 0.045f, 0.245f, z - 0.12f), 0.028f, 0.028f, px => px.X > 1 ? Coral : Cream);
        }

        // ---------- La longue queue et sa graine-lanterne ----------
        Vector3[] tail = [At(0, 0.54f, 0.27f), At(0, 0.44f, 0.56f), At(0, 0.45f, 0.84f), At(0, 0.6f, 1.06f)];
        Limb[] joints = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[joints[i]] = tail[i];
            var d = Vector3.Normalize(tail[i + 1] - tail[i]);
            var thick = 0.1f - i * 0.025f;
            m.Beam(joints[i], tail[i] - d * 0.02f, tail[i + 1] + d * 0.02f, thick, thick, px => px.X % 4 == 0 ? Gold : px.Face == Face.Bottom ? Cream : Teal);
            var mid = Vector3.Lerp(tail[i], tail[i + 1], 0.45f);
            m.Flap(joints[i], mid, mid + At(0, 0.15f, 0.13f), Vector3.UnitZ, 0.1f, (t, _, edge) => edge < 0.02f ? new Paint(Turquoise, true) : Coral);
        }
        m.Box(Limb.Tail3, tail[3] + At(0, 0.02f, 0.02f), At(0.12f, 0.14f, 0.12f), px =>
            px.Face is Face.Top ? Coral : new Paint(px.X == px.Columns / 2 || px.Y == px.Rows / 2 ? Pale : Gold, true));
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Tail3, tail[3] + At(side * 0.03f, 0, 0.04f), tail[3] + At(side * 0.25f, 0.02f, 0.3f), At(1, 0.4f * side, -side * 0.6f), 0.14f,
                (t, w, edge) => edge < 0.02f ? new Paint(Turquoise, true) : t > 0.6f ? Mint : Teal);

        // Les pattes redescendent au ras du sol.
        var down = At(0, 0.22f, 0);
        for (var i = 0; i < m.Tris.Count; i++) m.Tris[i] = m.Tris[i] with { A = m.Tris[i].A - down, B = m.Tris[i].B - down, C = m.Tris[i].C - down };
        foreach (var limb in m.Pivots.Keys.ToList()) m.Pivots[limb] -= down;

        return new(Species.Ballonneau, "Ballonneau",
            "Flotte autour des îles, porté par sa poche d'air. Les Aïrans l'élèvent comme lanterne volante.", 0.7f, 2.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, t) => anim switch
            {
                Anim.Sommeil => 0.01f + MathF.Sin(t * 1.1f) * 0.012f,
                Anim.Fuite => 0.55f + MathF.Sin(t * 5) * 0.1f,
                Anim.Vol => 0.65f + MathF.Sin(t * 2.2f) * 0.12f,
                _ => 0.3f + MathF.Sin(t * 1.6f) * 0.1f,
            },
            Moves = (limb, anim, t) =>
            {
                var sleep = anim == Anim.Sommeil;
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    var rate = anim == Anim.Fuite ? 11f : anim is Anim.Vol or Anim.Marche ? 5f : 2.4f;
                    return sleep ? new(0, 0, side * -0.55f) : new(0, side * MathF.Cos(t * rate) * 0.2f, side * MathF.Sin(t * rate) * 0.42f);
                }
                if (limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR)
                {
                    var front = limb is Limb.LegFL or Limb.LegFR;
                    if (sleep) return new(front ? 1.25f : -1.25f, 0);
                    return new(MathF.Sin(t * (anim == Anim.Fuite ? 10 : 3) + (limb is Limb.LegFL or Limb.LegBR ? 0 : MathF.PI)) * (anim == Anim.Repos ? 0.12f : 0.4f), 0);
                }
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k >= 0)
                    return sleep ? new(k == 0 ? -0.1f : k == 1 ? 0 : 0.25f, k == 0 ? 0.35f : 0.55f)
                        : new((anim == Anim.Fuite && k > 0 ? 0.18f : 0) + MathF.Sin(t * 2 - k * 1.1f) * 0.14f, MathF.Sin(t * 1.3f - k * 0.9f) * 0.2f);
                if (limb == Limb.Head)
                    return sleep ? new(-0.2f, 0.25f)
                        : anim == Anim.Curieux ? new(MathF.Sin(t * 3) * 0.12f, MathF.Sin(t * 1.7f) * 0.3f, MathF.Sin(t * 2.2f) * 0.22f)
                        : new(MathF.Sin(t * 1.6f) * 0.04f, MathF.Sin(t * 0.7f) * 0.25f);
                return default(LimbPose);
            },
        };
    }

    // ====================================================================================
    // Phénix : l'oiseau de braise et d'aurore
    // ====================================================================================
    private static CreatureModel PhenixModel()
    {
        const int Crimson = 0xC41E3A, Deep = 0x86122E, Plum = 0x50102E, Orange = 0xFF6A1E, Amber = 0xFFA028, Gold = 0xFFD84A,
            White = 0xFFF6C8, Beak = 0xFFC030, BeakDark = 0x9A5018, Turquoise = 0x38E8D0, Violet = 0x9B6CFF;
        var m = new Model();
        var plumage = new CielPlumage(Crimson, Deep, Orange, Crimson, Amber, Gold, White, Crimson, Gold);

        // Des écailles de plumes : rouges au dos, qui s'embrasent vers le poitrail.
        Func<Pixel, Paint> Feathers(int salt) => px =>
        {
            var row = px.Y / 2;
            var at = (px.X + row % 2 * 2 + salt) % 4;
            if (px.Face == Face.Bottom) return at == 0 ? Orange : Amber;
            if (px.Face == Face.Top) return at == 0 ? Plum : px.Y % 2 == 0 ? Deep : Crimson;
            var low = (px.Y + 0.5f) / px.Rows;
            if (low < 0.2f) return at == 0 ? Amber : new Paint(Gold, at == 2);
            if (low < 0.45f) return at == 0 ? Crimson : px.Y % 2 == 0 ? Orange : Amber;
            return at == 0 ? Deep : px.Y % 2 == 0 ? Crimson : Pelt.Mix(Crimson, Orange, 0.45f);
        };

        // ---------- Corps dressé ----------
        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Beam(Limb.Body, At(0, 0.86f, 0.14f), At(0, 1.02f, -0.24f), 0.42f, 0.44f, Feathers(0));
        m.Beam(Limb.Body, At(0, 0.79f, 0.42f), At(0, 0.9f, 0.08f), 0.28f, 0.28f, Feathers(2));
        // Jabot de plumes d'or, avec le cœur de braise.
        for (var i = -2; i <= 2; i++)
            m.Flap(Limb.Body, At(i * 0.075f, 1.05f - Math.Abs(i) * 0.02f, -0.3f + Math.Abs(i) * 0.012f), At(i * 0.12f, 0.7f + Math.Abs(i) * 0.02f, -0.32f), Vector3.UnitX, 0.14f,
                CielPlume(Orange, Gold, White, 0.66f, true));
        m.Box(Limb.Body, At(0, 0.98f, -0.335f), At(0.09f, 0.11f, 0.06f), px => new Paint(px.X == 1 || px.Y is 1 or 2 ? White : Gold, true));

        // ---------- Cou en S, tête, bec crochu et aigrette ----------
        m.Pivots[Limb.Head] = At(0, 1.08f, -0.2f);
        m.Beam(Limb.Head, At(0, 1.04f, -0.18f), At(0, 1.34f, -0.42f), 0.2f, 0.2f, Feathers(1));
        m.Beam(Limb.Head, At(0, 1.29f, -0.41f), At(0, 1.53f, -0.37f), 0.15f, 0.155f, Feathers(3));
        m.Beam(Limb.Head, At(0, 1.57f, -0.29f), At(0, 1.56f, -0.55f), 0.215f, 0.2f, px =>
        {
            if (CielOeil(px, 3, 2, Turquoise, Plum) is { } eye) return eye;
            // Un masque d'or qui file derrière l'œil.
            if (px.Face is Face.Left or Face.Right)
                return px.Y is 2 or 3 && px.X < 3 ? new Paint(Gold, true) : px.Y < 2 ? Amber : px.Y > 4 ? Deep : Crimson;
            if (px.Face == Face.Far) return px.Y < 2 ? Amber : Crimson;
            return px.Face == Face.Bottom ? Amber : px.X % 3 == 0 ? Deep : Crimson;
        });
        m.Beam(Limb.Head, At(0, 1.55f, -0.54f), At(0, 1.53f, -0.68f), 0.1f, 0.095f, px => px.Face == Face.Bottom ? BeakDark : Beak);
        m.Beam(Limb.Head, At(0, 1.54f, -0.66f), At(0, 1.45f, -0.73f), 0.055f, 0.055f, _ => BeakDark);
        for (var i = 0; i < 5; i++)
        {
            var x = (i % 2 == 0 ? 0 : i == 1 ? -0.02f : 0.02f);
            var side = i switch { 1 => -0.11f, 3 => 0.11f, _ => 0 };
            m.Flap(Limb.Head, At(x, 1.65f - i * 0.008f, -0.44f + i * 0.028f), At(side, 2.02f - i * 0.085f, -0.3f + i * 0.085f), At(side == 0 ? 0 : 1, -0.3f, side == 0 ? 0.9f : 0.2f), 0.1f,
                (t, s, edge) => new(t > 0.72f ? White : t > 0.42f ? Gold : Orange, t > 0.42f));
        }

        // ---------- Pattes dorées à serres ----------
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegBL, -1), (Limb.LegBR, 1)])
        {
            m.Pivots[limb] = At(side * 0.13f, 0.8f, 0.04f);
            m.Beam(limb, At(side * 0.13f, 0.86f, 0.02f), At(side * 0.14f, 0.52f, 0.12f), 0.16f, 0.19f, Feathers(5));
            m.Beam(limb, At(side * 0.14f, 0.55f, 0.11f), At(side * 0.14f, 0.26f, 0.2f), 0.082f, 0.082f, px => px.X % 3 == 0 ? BeakDark : Beak);
            m.Beam(limb, At(side * 0.14f, 0.28f, 0.2f), At(side * 0.14f, 0.045f, 0.06f), 0.07f, 0.07f, px => px.X % 3 == 0 ? BeakDark : Beak);
            for (var toe = -1; toe <= 1; toe++)
                m.Beam(limb, At(side * 0.14f, 0.05f, 0.07f), At(side * 0.14f + toe * 0.09f, 0.022f, -0.14f + Math.Abs(toe) * 0.03f), 0.04f, 0.04f, px => px.X > 4 ? Plum : Beak);
            m.Beam(limb, At(side * 0.14f, 0.05f, 0.05f), At(side * 0.14f, 0.022f, 0.2f), 0.036f, 0.036f, _ => BeakDark);
        }

        // ---------- La traîne : un éventail et trois longues plumes à ocelles ----------
        m.Pivots[Limb.Tail] = At(0, 0.82f, 0.4f);
        for (var i = -3; i <= 3; i++)
            m.Flap(Limb.Tail, At(i * 0.028f, 0.82f + i * 0.005f, 0.34f), At(i * 0.16f, 0.66f + i * 0.005f, 0.95f - Math.Abs(i) * 0.06f), Vector3.UnitX, 0.17f,
                CielPlume(i % 2 == 0 ? Crimson : Orange, Gold, i % 2 == 0 ? Orange : Gold, 0.68f, true));
        foreach (var strand in (int[])[-1, 0, 1])
        {
            // Trois rubans qui se courbent : deux tronçons chacun, puis l'ocelle.
            float s = strand, high = strand == 0 ? 0.06f : 0;
            Vector3 a = At(s * 0.05f, 0.82f + high * 0.3f, 0.4f), b = At(s * 0.2f, 0.56f + high, 0.86f), c = At(s * 0.34f, 0.44f + high, 1.3f), d = At(s * 0.42f, 0.62f + high * 3, 1.72f);
            Limb mid = Limb.Tail2, end = Limb.Tail3;
            m.Pivots[mid] = At(0, 0.56f, 0.86f);
            m.Pivots[end] = At(0, 0.46f, 1.3f);
            m.Beam(Limb.Tail, a, b, 0.07f, 0.055f, px => px.X % 4 == 0 ? Gold : Crimson);
            m.Beam(mid, b - Vector3.Normalize(b - a) * 0.02f, c, 0.052f, 0.044f, px => px.X % 4 == 0 ? Gold : Orange);
            m.Beam(end, c - Vector3.Normalize(c - b) * 0.02f, d, 0.038f, 0.034f, _ => new Paint(Amber, true));
            // Barbes le long du ruban.
            for (var k = 0; k < 3; k++)
                foreach (var side in (float[])[-1, 1])
                {
                    var from = Vector3.Lerp(b, c, 0.1f + k * 0.34f);
                    m.Flap(mid, from, from + At(side * 0.14f, 0.015f + side * 0.004f, 0.2f), Vector3.UnitZ, 0.075f,
                        (t, _, _) => new(t > 0.6f ? Amber : Deep, t > 0.6f));
                }
            var tip = d + Vector3.Normalize(d - c) * 0.44f;
            m.Flap(end, d - Vector3.Normalize(d - c) * 0.04f, tip, new Vector3(1, s == 0 ? 0.9f : s * 0.9f, 0), 0.34f, (t, w, edge) =>
            {
                var eye = MathF.Sqrt((t - 0.55f) * (t - 0.55f) * 0.2f + w * w);
                if (eye < 0.035f) return new(Turquoise, true);
                if (eye < 0.065f) return new(Violet, true);
                if (eye < 0.095f) return new(White, true);
                return new(edge < 0.025f ? Gold : Orange, true);
            });
        }

        // ---------- Ailes : repliées au perchoir, immenses en vol ----------
        foreach (var (folded, open, side) in ((Limb, Limb, float)[])[(Limb.ArmL, Limb.WingL, -1), (Limb.ArmR, Limb.WingR, 1)])
        {
            CielAileRepliee(m, folded, side, At(side * 0.2f, 1.07f, -0.2f), 0.88f, plumage);
            CielAile(m, open, side, At(side * 0.18f, 1.08f, -0.14f), 1.05f, plumage);
        }

        return new(Species.Phenix, "Phénix",
            "Niche sur les plus hautes îles. Sa lumière réchauffe et chasse les ombres ; il sème des plumes de clarté.", 1.2f, 12f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.54f,
            // Endormi, il replie ses pattes sous ses plumes.
            Shows = (limb, anim) => limb switch
            {
                Limb.WingL or Limb.WingR => anim is Anim.Vol or Anim.Fuite,
                Limb.ArmL or Limb.ArmR => anim is not (Anim.Vol or Anim.Fuite),
                Limb.LegBL or Limb.LegBR => anim != Anim.Sommeil,
                _ => true,
            },
            Bob = (anim, t) => anim switch
            {
                Anim.Vol => 0.5f + MathF.Sin(t * 2.4f - 1.4f) * 0.13f,
                Anim.Fuite => 0.5f + MathF.Sin(t * 4 - 1.4f) * 0.15f,
                Anim.Marche => MathF.Abs(MathF.Sin(t * 6)) * 0.035f,
                _ => null,
            },
            Moves = (limb, anim, t) =>
            {
                var flying = anim is Anim.Vol or Anim.Fuite;
                if (limb is Limb.WingL or Limb.WingR)
                {
                    var side = limb == Limb.WingL ? -1 : 1;
                    var rate = anim == Anim.Fuite ? 4f : 2.4f;
                    return new(0, side * MathF.Cos(t * rate) * 0.12f, side * (0.14f + MathF.Sin(t * rate) * 0.52f));
                }
                if (limb is Limb.ArmL or Limb.ArmR)
                {
                    var side = limb == Limb.ArmL ? -1 : 1;
                    return new(0, 0, side * (anim == Anim.Curieux ? 0.14f + MathF.Sin(t * 4) * 0.07f : MathF.Sin(t * 1.6f) * 0.02f));
                }
                if (limb is Limb.LegBL or Limb.LegBR)
                    return flying ? new(-1.0f, 0) : anim == Anim.Marche ? new(MathF.Sin(t * 6) * 0.45f * (limb == Limb.LegBL ? -1 : 1), 0) : default(LimbPose);
                var k = limb switch { Limb.Tail => 0, Limb.Tail2 => 1, Limb.Tail3 => 2, _ => -1 };
                if (k >= 0)
                {
                    var wave = MathF.Sin(t * (flying ? 3.2f : 1.7f) - k * 0.9f);
                    if (flying) return new((k == 0 ? -0.14f : k == 1 ? -0.04f : 0.18f) + wave * 0.1f, MathF.Sin(t * 2 - k) * 0.06f);
                    // Couché, la traîne se pose à plat et s'enroule sur le côté.
                    return anim == Anim.Sommeil ? new(k == 0 ? -0.04f : k == 1 ? -0.14f : 0.1f, k == 0 ? 0.3f : 0.42f)
                        : new(wave * 0.04f, MathF.Sin(t * 1.4f - k * 0.8f) * 0.1f);
                }
                if (limb == Limb.Head)
                    return anim switch
                    {
                        // La tête se renverse sur le dos, comme un cygne endormi.
                        Anim.Sommeil => new(-1.25f + MathF.Sin(t * 1.2f) * 0.02f, 2.75f),
                        Anim.Vol or Anim.Fuite => new(-0.55f + MathF.Sin(t * 2.4f) * 0.05f, 0),
                        Anim.Curieux => new(MathF.Sin(t * 3) * 0.14f - 0.1f, MathF.Sin(t * 1.7f) * 0.3f, MathF.Sin(t * 1.2f) * 0.25f),
                        Anim.Marche => new(MathF.Sin(t * 12) * 0.07f, 0),
                        _ => new(MathF.Sin(t * 0.9f) * 0.06f, MathF.Sin(t * 0.55f) * 0.5f),
                    };
                return default(LimbPose);
            },
        };
    }
}
