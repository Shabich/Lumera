using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Bestiaire — Lacs Miroirs : le cygne-lune, la loutre-perle, la libellule géante, l'axolotl royal
/// et le héron-roseau. Des volumes droits, des textures en pixels, des voiles découpées.
/// </summary>
public static partial class Creatures
{
    private static CreatureModel[] MirrorsBeasts() => [CygneLuneModel(), LoutrePerleModel(), LibelluleModel(), AxolotlModel(), HeronRoseauModel()];

    // ------------------------------------------------------------------ Outils communs aux lacs

    /// <summary>
    /// Un petit œil sur un côté de tête : iris coloré, pupille fine, reflet et trait de paupière.
    /// x, y : le coin bas ; le museau est du côté des grandes colonnes.
    /// </summary>
    private static Paint? MirrorEye(Pixel px, int x, int y, int iris, int lid)
    {
        if (px.Face is not (Face.Left or Face.Right)) return null;
        int u = px.X - x, v = px.Y - y;
        if (v == 2 && u is >= -1 and <= 2 || v == 1 && u == -1) return lid;
        if (v is not (0 or 1) || u is < 0 or > 2) return null;
        if (u == 2 && v == 1) return new Paint(0xFFFFFF, true);
        return u == 1 ? (Paint)0x14101E : new Paint(v == 0 ? Pelt.Tone(iris, 0.75f) : iris, true);
    }

    /// <summary>Une plume : un rachis, un liseré, et un bout d'une autre couleur.</summary>
    private static Func<float, float, float, Paint> MirrorFeather(int main, int quill, int edgeColor, int tip, bool glowTip, float tipAt = 0.74f) =>
        (t, s, edge) =>
        {
            if (t > tipAt) return new(tip, glowTip && t > tipAt + 0.08f && edge >= 0.012f);
            if (MathF.Abs(s) < 0.014f) return quill;
            return edge < 0.022f ? edgeColor : main;
        };

    /// <summary>
    /// Une aile déployée : un bras épais près du corps, un avant-bras plus mince, des rangées de plumes
    /// secondaires vers l'arrière et de grandes plumes en éventail au bout.
    /// </summary>
    private static void MirrorWing(Model m, Limb limb, float side, Vector3 root, float size,
        Func<Pixel, Paint> arm, Func<Pixel, Paint> covert, Func<float, float, float, Paint> inner, Func<float, float, float, Paint> outer)
    {
        Vector3 W(float x, float y, float z) => root + new Vector3(side * x, y, z) * size;
        m.Pivots[limb] = root;
        // Trois épaisseurs décroissantes : le bord d'attaque reste plein.
        m.Beam(limb, W(-0.02f, 0, 0), W(0.42f, 0.07f, -0.05f), 0.3f * size, 0.11f * size, arm);
        m.Beam(limb, W(0.38f, 0.065f, -0.07f), W(0.82f, 0.1f, -0.04f), 0.21f * size, 0.072f * size, arm);
        m.Beam(limb, W(0.78f, 0.1f, -0.06f), W(1.06f, 0.11f, 0), 0.11f * size, 0.044f * size, arm);
        // La rangée de couvertures, posée sur le bras.
        for (var i = 0; i < 6; i++)
        {
            var x = 0.06f + i * 0.145f;
            m.Flap(limb, W(x, 0.135f - i * 0.006f, -0.06f), W(x + 0.07f + i * 0.012f, 0.085f - i * 0.004f, 0.3f), Vector3.UnitX, 0.19f * size,
                (t, s, edge) => edge < 0.02f ? covert(new(Face.Top, 0, 0, 1, 1, 0)) : covert(new(Face.Top, (int)(t * 12), (int)((s + 0.2f) * 32), 12, 6, t)));
        }
        for (var i = 0; i < 7; i++)
        {
            var x = 0.03f + i * 0.14f;
            m.Flap(limb, W(x, 0.012f + i * 0.009f, 0.05f), W(x + 0.04f + i * 0.035f, -0.03f + i * 0.012f, 0.55f + i * 0.02f), Vector3.UnitX, 0.19f * size, inner);
        }
        // Le bout de l'aile : des rémiges écartées comme des doigts.
        for (var i = 0; i < 6; i++)
        {
            var a = i * 0.26f;
            var len = 0.66f - MathF.Abs(i - 1.5f) * 0.035f;
            m.Flap(limb, W(1.0f - i * 0.022f, 0.115f - i * 0.008f, -0.02f + i * 0.015f),
                W(1.0f + MathF.Cos(a) * len, 0.17f - i * 0.02f, -0.06f + MathF.Sin(a) * len),
                new Vector3(-side * MathF.Sin(a), 0, MathF.Cos(a)), 0.15f * size, outer);
        }
    }

    // ------------------------------------------------------------------ Cygne-lune

    private static CreatureModel CygneLuneModel()
    {
        const int Snow = 0xF4F6FF, Pearl = 0xDCE4FA, Shade = 0xB4C0EC, Violet = 0x8C7AD8, Night = 0x232A66, Ink = 0x141838,
            Moon = 0xFFE27A, MoonPale = 0xFFF6C4, Gold = 0xF0A83C, Amber = 0xC8742C, Blue = 0x4AA8FF, Ice = 0xBDF2FF, Web = 0x3A3478;
        var m = new Model();
        var down = Craft.Fur(Pearl, Snow, Shade, Snow, 201);
        var white = Craft.Fur(Snow, 0xFFFFFF, Pearl, Snow, 202);

        // Le corps : une coque de barque, la poitrine haute et l'arrière relevé.
        m.Pivots[Limb.Body] = At(0, 0.55f, 0);
        m.Beam(Limb.Body, At(0, 0.6f, -0.46f), At(0, 0.53f, -0.08f), 0.48f, 0.44f, white);
        m.Beam(Limb.Body, At(0, 0.53f, -0.16f), At(0, 0.55f, 0.34f), 0.54f, 0.4f, down);
        m.Beam(Limb.Body, At(0, 0.55f, 0.27f), At(0, 0.68f, 0.62f), 0.38f, 0.27f, down);
        m.Beam(Limb.Body, At(0, 0.43f, -0.34f), At(0, 0.41f, 0.28f), 0.36f, 0.2f, white);
        // Un pendentif de lune sur la poitrine.
        m.Box(Limb.Body, At(0, 0.66f, -0.485f), At(0.12f, 0.12f, 0.05f), px =>
            px.Face == Face.Near && px.X is 1 or 2 && px.Y is 1 or 2 ? new Paint(Ice, true) : new Paint(Blue, true));
        foreach (var side in (float[])[-1, 0, 1])
            m.Tuft(Limb.Body, At(side * 0.13f, 0.58f, -0.47f), At(side * 0.19f, 0.34f, -0.5f), Vector3.UnitX, 0.17f, Snow, Shade);

        // La queue : un éventail de longues plumes relevées, comme un croissant.
        m.Pivots[Limb.Tail] = At(0, 0.68f, 0.56f);
        for (var i = -3; i <= 3; i++)
        {
            var a = Math.Abs(i);
            m.Flap(Limb.Tail, At(i * 0.04f, 0.68f - a * 0.012f, 0.54f), At(i * 0.15f, 1.12f - a * 0.085f, 1.02f - a * 0.035f),
                At(1, i * 0.12f, 0), 0.15f, MirrorFeather(a % 2 == 0 ? Snow : Pearl, Shade, Violet, Night, false, 0.68f));
            if (a % 2 == 1)
                m.Box(Limb.Tail, Vector3.Lerp(At(i * 0.04f, 0.68f - a * 0.012f, 0.54f), At(i * 0.15f, 1.12f - a * 0.085f, 1.02f - a * 0.035f), 0.82f),
                    At(0.05f, 0.05f, 0.05f), _ => new Paint(Moon, true));
        }

        // Les ailes repliées : épaisses contre les flancs, leurs plumes pointées vers l'arrière.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.26f, 0.7f, -0.24f);
            m.Beam(limb, At(side * 0.285f, 0.65f, -0.34f), At(side * 0.315f, 0.66f, 0.12f), 0.1f, 0.3f, px =>
            {
                if (px.Face is Face.Left or Face.Right or Face.Top)
                {
                    // Des écailles de plumes, et un croissant de lune peint sur l'épaule.
                    if (px.Face != Face.Top)
                    {
                        float dx = px.X - 6.5f, dy = px.Y - (px.Rows - 1) / 2f;
                        if (dx * dx + dy * dy < 14 && (dx - 2) * (dx - 2) + (dy - 1) * (dy - 1) > 8) return new(Moon, true);
                    }
                    return (px.X + px.Y / 3 * 2) % 4 == 0 && px.Y % 3 == 0 ? Shade : px.Y % 3 == 0 ? Pearl : Snow;
                }
                return Pearl;
            });
            m.Beam(limb, At(side * 0.3f, 0.63f, 0.05f), At(side * 0.25f, 0.71f, 0.48f), 0.075f, 0.2f, down);
            for (var i = 0; i < 4; i++)
            {
                var y = 0.73f - i * 0.075f;
                m.Flap(limb, At(side * (0.335f + i * 0.007f), y, 0.02f + i * 0.03f), At(side * (0.23f + i * 0.02f), y + 0.17f - i * 0.045f, 0.86f - i * 0.08f),
                    Vector3.UnitY, 0.13f, MirrorFeather(i % 2 == 0 ? Pearl : Snow, Shade, Violet, i < 3 ? Night : Violet, false, 0.7f));
            }
            m.Box(limb, At(side * 0.37f, 0.57f, -0.02f), At(0.03f, 0.045f, 0.045f), _ => new Paint(Ice, true));
        }

        // Les grandes ailes du vol.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
            MirrorWing(m, limb, side, At(side * 0.24f, 0.7f, -0.14f), 1f, white,
                px => px.X > 8 ? Shade : px.X % 4 == 3 ? Pearl : Snow,
                MirrorFeather(Pearl, Shade, Violet, Night, false, 0.72f),
                MirrorFeather(Snow, Shade, Violet, Night, false, 0.55f));

        // Le cou en S : trois tronçons et la tête.
        Vector3[] neck = [At(0, 0.68f, -0.4f), At(0, 0.93f, -0.64f), At(0, 1.21f, -0.6f), At(0, 1.45f, -0.46f)];
        float[] girth = [0.19f, 0.15f, 0.128f];
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            m.Pivots[Spine.NeckJoints[i]] = neck[i];
            var salt = i;
            m.Beam(Spine.NeckJoints[i], neck[i] - d * 0.045f, neck[i + 1] + d * 0.045f, girth[i], girth[i] * 1.12f, px =>
                // Une bague de nuit semée d'étoiles à la base de la tête.
                salt == 2 && px.Along is > 0.5f and < 0.72f ? (px.X + px.Y) % 4 == 0 ? new Paint(Ice, true) : Night : white(px));
        }
        m.Pivots[Limb.Skull] = neck[3];
        m.Beam(Limb.Skull, At(0, 1.5f, -0.4f), At(0, 1.48f, -0.68f), 0.2f, 0.19f, px =>
        {
            // Un masque de nuit qui file du bec à la nuque, et l'œil doré dedans.
            if (MirrorEye(px, 4, 2, Moon, Ink) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right && (px.X >= 3 && px.Y is >= 1 and <= 4 || px.X >= 1 && px.Y == 3)) return Night;
            if (px.Face == Face.Far) return px.Y <= 3 ? Night : Snow;
            return white(px);
        });
        // Le bec : doré, long, avec sa caroncule sombre.
        m.Beam(Limb.Skull, At(0, 1.47f, -0.66f), At(0, 1.41f, -0.86f), 0.11f, 0.085f, px =>
            px.Face == Face.Far ? Ink : px.Along < 0.25f ? Night : px.Y == 0 && px.Face is Face.Left or Face.Right ? Amber : Gold);
        m.Beam(Limb.Skull, At(0, 1.41f, -0.84f), At(0, 1.38f, -0.93f), 0.07f, 0.05f, _ => Ink);
        m.Box(Limb.Skull, At(0, 1.53f, -0.69f), At(0.075f, 0.065f, 0.07f), _ => Ink);
        // Le croissant de lune porté sur le front.
        m.Sheet(Limb.Skull, At(0, 1.57f, -0.56f), Vector3.UnitZ, Vector3.UnitY,
            [new(-0.04f, 0), new(-0.13f, 0.09f), new(-0.13f, 0.21f), new(-0.02f, 0.33f), new(0.1f, 0.34f), new(0.02f, 0.27f),
             new(-0.035f, 0.18f), new(-0.02f, 0.09f), new(0.06f, 0)],
            (p, edge) => new(edge < 0.02f ? Moon : MoonPale, true));
        // Deux longues plumes d'aigrette.
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Skull, At(side * 0.06f, 1.55f, -0.47f), At(side * 0.14f, 1.64f, -0.08f), Vector3.UnitY, 0.075f,
                MirrorFeather(Pearl, Shade, Violet, Blue, true, 0.66f));

        // Les pattes palmées.
        var rig = new Rig(new(0.06f, 0.4f), new(0.16f, 0.24f), new(0.05f, 0.07f), new(0.06f, 0.4f), new(0.16f, 0.24f), new(0.05f, 0.07f), 0.7f);
        foreach (var (thigh, shin, paw, side) in ((Limb, Limb, Limb, float)[])[(Limb.LegBL, Limb.KneeBL, Limb.PawBL, -1), (Limb.LegBR, Limb.KneeBR, Limb.PawBR, 1)])
        {
            var x = side * 0.17f;
            m.Pivots[thigh] = At(x, 0.4f, 0.06f);
            m.Pivots[shin] = At(x, 0.24f, 0.16f);
            m.Pivots[paw] = At(x, 0.07f, 0.05f);
            m.Beam(thigh, At(x, 0.46f, 0.03f), At(x, 0.23f, 0.17f), 0.11f, 0.12f, down);
            m.Beam(shin, At(x, 0.26f, 0.165f), At(x, 0.055f, 0.045f), 0.058f, 0.06f, Pelt.Solid(Web, Ink, 7));
            m.Box(paw, At(x, 0.045f, 0.03f), At(0.075f, 0.07f, 0.09f), Pelt.Solid(Web, Ink, 8));
            m.Sheet(paw, At(x, 0.018f, 0.03f), Vector3.UnitX, -Vector3.UnitZ,
                [new(-0.03f, -0.02f), new(-0.13f, 0.19f), new(-0.06f, 0.15f), new(0, 0.23f), new(0.06f, 0.15f), new(0.13f, 0.19f), new(0.03f, -0.02f)],
                (p, edge) => edge < 0.02f ? Ink : MathF.Abs(MathF.Abs(p.X) - p.Y * 0.55f) < 0.012f || MathF.Abs(p.X) < 0.012f ? Ink : Violet);
        }

        return new(Species.CygneLune, "Cygne-lune",
            "Glisse la nuit sur les Lacs Miroirs en éclairant l'eau. Offre-lui une baie : il te laisse une plume de lune.",
            0.7f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            Legs = rig,
            SleepLift = -0.23f,
            Shows = (limb, anim) =>
            {
                var flying = anim is Anim.Vol or Anim.Fuite;
                if (limb is Limb.WingL or Limb.WingR) return flying;
                if (limb is Limb.ArmL or Limb.ArmR) return !flying;
                // Couché, ses pattes sont rentrées sous lui.
                return anim != Anim.Sommeil || limb is not (Limb.LegBL or Limb.LegBR);
            },
            Bob = (anim, f) => anim switch
            {
                Anim.Vol => 0.25f + MathF.Sin(f * 5) * 0.06f,
                Anim.Fuite => 0.3f + MathF.Sin(f * 7) * 0.07f,
                _ => null,
            },
            Moves = (limb, anim, f) => MirrorBirdPose(limb, anim, f, false),
        };
    }

    /// <summary>Les gestes du cygne et du héron : cou articulé, grandes ailes, et pattes qui traînent en vol.</summary>
    private static LimbPose? MirrorBirdPose(Limb limb, Anim anim, float f, bool heron)
    {
        var flying = anim is Anim.Vol or Anim.Fuite;
        var beat = anim == Anim.Fuite ? 7f : 5f;
        var neck = limb switch { Limb.Head => 0, Limb.Neck2 => 1, Limb.Neck3 => 2, Limb.Skull => 3, _ => -1 };
        if (neck >= 0)
        {
            var wave = MathF.Sin(f * 2 - neck * 0.8f);
            if (flying)
            {
                // Le cygne tend le cou ; le héron le replie en S, tête rentrée.
                var fly = heron ? neck switch { 0 => 0.35f, 1 => -0.95f, 2 => -0.25f, _ => 0.85f } : neck switch { 0 => -0.55f, 1 => -0.5f, 2 => -0.15f, _ => 1.15f };
                return new(fly + MathF.Sin(f * beat - neck * 0.8f) * 0.04f, 0);
            }
            // La tête du cygne endormi se retourne et se pose sur son dos.
            if (!heron && anim == Anim.Sommeil && neck == 3) return new(1.7f + wave * 0.02f, MathF.PI);
            return anim switch
            {
                // Endormi : le cygne couche sa tête sur son dos, le héron la rentre dans les épaules.
                Anim.Sommeil => heron
                    ? new((neck switch { 0 => -0.35f, 1 => 1.35f, 2 => -1.1f, _ => -0.15f }) + wave * 0.015f, 0)
                    : new((neck switch { 0 => 0.2f, 1 => 0.95f, _ => 0.7f }) + wave * 0.02f, 0),
                Anim.Marche => new(MathF.Sin(f * Step * 2 - neck * 0.9f) * (neck == 3 ? -0.07f : 0.07f), 0),
                // Curieux : il plonge le bec vers l'eau.
                Anim.Curieux => new((neck switch { 0 => -0.55f, 1 => -0.45f, 2 => -0.35f, _ => 0.35f }) + MathF.Sin(f * 3 - neck) * 0.06f, MathF.Sin(f * 1.4f) * 0.1f),
                _ => new(wave * 0.05f, MathF.Sin(f * 0.6f - neck * 0.35f) * 0.17f),
            };
        }
        if (limb is Limb.WingL or Limb.WingR)
        {
            var side = limb == Limb.WingL ? -1f : 1f;
            return new(0, 0, side * (0.12f + MathF.Sin(f * beat + 1.2f) * 0.55f));
        }
        if (limb is Limb.ArmL or Limb.ArmR)
        {
            var side = limb == Limb.ArmL ? -1f : 1f;
            // Curieux, les ailes se soulèvent un peu.
            return anim == Anim.Curieux ? new(0, 0, side * (0.14f + MathF.Sin(f * 3) * 0.05f)) : default(LimbPose);
        }
        if (limb == Limb.Tail)
            return flying ? new(0.45f, 0) : new(MathF.Sin(f * 1.8f) * 0.05f, MathF.Sin(f * (anim == Anim.Curieux ? 8 : 1.3f)) * 0.1f);
        if (flying)
            return limb switch
            {
                // Les pattes filent vers l'arrière.
                Limb.LegBL or Limb.LegBR => new(heron ? -1.15f : -1.0f, 0),
                Limb.KneeBL or Limb.KneeBR => new(heron ? -0.1f : -0.2f, 0),
                Limb.PawBL or Limb.PawBR => new(-0.5f, 0),
                _ => null,
            };
        // Le héron dort sur une patte, l'autre ramenée sous le ventre.
        if (heron && anim == Anim.Sommeil)
            return limb switch
            {
                Limb.LegBL => new(0.85f, 0), Limb.KneeBL => new(-2.0f, 0), Limb.PawBL => new(0.3f, 0),
                Limb.LegBR or Limb.KneeBR or Limb.PawBR => default(LimbPose),
                _ => null,
            };
        return null;
    }

    // ------------------------------------------------------------------ Loutre-perle

    private static CreatureModel LoutrePerleModel()
    {
        const int Coat = 0x3D4C9E, Dark = 0x27306C, Light = 0x5A70C4, Cream = 0xFFE8CC, Peach = 0xF4C49C, Ink = 0x121430,
            Coral = 0xFF7E8E, Rose = 0xFFB8C8, Pearl = 0xFFF2FA, PearlBlue = 0xBCEBFF, Turquoise = 0x38E8D0, Gold = 0xFFD060;
        var m = new Model();
        var fur = Craft.Fur(Coat, Light, Dark, Cream, 211);
        var pale = Craft.Fur(Cream, 0xFFF8EC, Peach, Cream, 212, 0);
        Func<Pixel, Paint> pearl = px => new Paint(px.Face == Face.Top || px.X == 1 && px.Y >= px.Rows - 2 ? Pearl : PearlBlue, true);

        // Le corps long et souple, ventre crème, semé de points qui luisent sur le dos.
        Func<Pixel, Paint> Body(int salt) => px =>
        {
            if (px.Face is Face.Left or Face.Right)
            {
                var low = (px.Y + 0.5f) / px.Rows;
                if (low < 0.3f) return pale(px);
                if (low < 0.38f) return Peach;
                if (px.Y == px.Rows - 4 && (px.X + salt) % 5 == 1) return new(Turquoise, true);
            }
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1.5f) return Dark;
            return fur(px);
        };
        m.Pivots[Limb.Body] = At(0, 0.36f, 0);
        m.Beam(Limb.Body, At(0, 0.42f, -0.4f), At(0, 0.36f, -0.06f), 0.36f, 0.36f, Body(0));
        m.Beam(Limb.Body, At(0, 0.36f, -0.12f), At(0, 0.37f, 0.24f), 0.31f, 0.31f, Body(2));
        m.Beam(Limb.Body, At(0, 0.37f, 0.18f), At(0, 0.39f, 0.48f), 0.35f, 0.34f, Body(4));

        // La collerette : un grand coquillage en éventail autour du cou.
        foreach (var side in (float[])[-1, 1])
        {
            var centre = new Vector2(0, -0.06f);
            m.Sheet(Limb.Body, At(side * 0.14f, 0.5f, -0.36f), Vector3.Normalize(At(side * 0.85f, 0, 0.5f)), Vector3.UnitY,
                [new(-0.01f, -0.16f), new(0.14f, -0.15f), new(0.2f, -0.08f), new(0.25f, -0.02f), new(0.23f, 0.06f), new(0.27f, 0.13f),
                 new(0.19f, 0.17f), new(0.18f, 0.25f), new(0.08f, 0.22f), new(0, 0.27f)],
                (p, edge) =>
                {
                    var from = p - centre;
                    if (edge < 0.028f) return new(Rose, true);
                    return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(from.Y, from.X), 0.36f)) * from.Length() < 0.014f ? Pearl : from.Length() < 0.13f ? Gold : Coral;
                });
        }
        // Un collier de perles sur la gorge.
        for (var i = -2; i <= 2; i++)
            m.Box(Limb.Body, At(i * 0.074f, 0.34f + i * i * 0.022f, -0.43f + Math.Abs(i) * 0.008f), At(0.07f, 0.07f, 0.07f), pearl);

        // La tête : ronde et plate, joues crème, petites moustaches.
        m.Pivots[Limb.Head] = At(0, 0.52f, -0.38f);
        m.Beam(Limb.Head, At(0, 0.48f, -0.34f), At(0, 0.63f, -0.47f), 0.22f, 0.22f, px => px.Face == Face.Bottom ? Cream : fur(px));
        m.Beam(Limb.Head, At(0, 0.66f, -0.39f), At(0, 0.65f, -0.67f), 0.34f, 0.25f, px =>
        {
            if (MirrorEye(px, 4, 4, Turquoise, Ink) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right) return px.Y < 3 || px.X > 6 && px.Y < 4 ? pale(px) : px.Y == 7 && px.X is >= 3 and <= 6 ? Light : fur(px);
            if (px.Face == Face.Bottom) return Cream;
            // Une perle sertie au front.
            if (px.Face == Face.Top) return px.X is >= 5 and <= 6 && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1 ? new(Pearl, true) : fur(px);
            return fur(px);
        });
        m.Beam(Limb.Head, At(0, 0.615f, -0.65f), At(0, 0.6f, -0.77f), 0.21f, 0.13f, px =>
        {
            if (px.Face == Face.Far && px.Y == 1 && px.X >= 1 && px.X <= px.Columns - 2) return Dark;
            if (px.Face is Face.Left or Face.Right && px.Y == 1) return Peach;
            return pale(px);
        });
        m.Box(Limb.Head, At(0, 0.668f, -0.775f), At(0.085f, 0.055f, 0.05f), px => px.Face == Face.Top ? Coral : Ink);
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 3; i++)
                m.Beam(Limb.Head, At(side * 0.09f, 0.61f - i * 0.012f, -0.72f), At(side * (0.27f - i * 0.015f), 0.66f - i * 0.06f, -0.69f + i * 0.02f), 0.011f, 0.011f, _ => Pearl);
            // Des oreilles en petite nageoire.
            m.Flap(Limb.Head, At(side * 0.14f, 0.74f, -0.47f), At(side * 0.33f, 0.9f, -0.34f), At(-side * 0.6f, 0.8f, 0), 0.15f,
                (t, s, edge) => edge < 0.022f ? new Paint(Turquoise, true) : t < 0.7f && MathF.Abs(s) < 0.03f ? Coral : Dark);
        }
        foreach (var x in (float[])[-1, 0, 1])
            m.Tuft(Limb.Head, At(x * 0.05f, 0.76f, -0.47f), At(x * 0.11f, 0.89f - MathF.Abs(x) * 0.04f, -0.32f), Vector3.UnitX, 0.09f, Light, PearlBlue);

        // La queue épaisse, en deux tronçons, avec sa rame et sa grosse perle.
        m.Pivots[Limb.Tail] = At(0, 0.38f, 0.44f);
        m.Pivots[Limb.Tail2] = At(0, 0.24f, 0.74f);
        m.Beam(Limb.Tail, At(0, 0.39f, 0.43f), At(0, 0.23f, 0.77f), 0.22f, 0.2f, Body(1));
        m.Beam(Limb.Tail2, At(0, 0.245f, 0.72f), At(0, 0.22f, 1.04f), 0.15f, 0.13f, px => px.Face == Face.Bottom ? Cream : px.X % 4 == 3 ? Light : fur(px));
        foreach (var side in (float[])[-1, 1])
            m.Sheet(Limb.Tail2, At(0, 0.222f, 0.8f), Vector3.UnitZ, At(side, 0, 0),
                [new(0, 0.05f), new(0.14f, 0.16f), new(0.3f, 0.2f), new(0.46f, 0.17f), new(0.38f, 0.08f), new(0.3f, 0.05f)],
                (p, edge) => edge < 0.024f ? new Paint(Turquoise, true) : MathF.Abs(MathF.IEEERemainder(p.X - p.Y * 0.9f, 0.08f)) < 0.012f ? Light : Coat);
        // Une coquille ouverte tient la perle au bout de la queue.
        m.Box(Limb.Tail2, At(0, 0.23f, 1.06f), At(0.19f, 0.07f, 0.09f), px => px.X % 2 == 0 ? Coral : Rose);
        m.Box(Limb.Tail2, At(0, 0.32f, 1.1f), At(0.13f, 0.13f, 0.13f), pearl);
        foreach (var x in (float[])[-1, 0, 1])
            m.Flap(Limb.Tail2, At(x * 0.05f, 0.24f, 1.09f), At(x * 0.2f, 0.45f - MathF.Abs(x) * 0.07f, 1.22f), Vector3.UnitX, 0.13f,
                (t, s, edge) => edge < 0.02f ? Pearl : MathF.Abs(s) < 0.015f ? Rose : Coral);

        // Quatre pattes courtes et palmées.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            float x = side * 0.18f, z = front ? -0.27f : 0.34f;
            m.Pivots[limb] = At(side * 0.15f, 0.32f, z);
            m.Beam(limb, At(side * 0.14f, 0.36f, z), At(x, 0.17f, z + (front ? 0.02f : 0.05f)), 0.13f, 0.15f, fur);
            m.Beam(limb, At(x, 0.2f, z + (front ? 0.02f : 0.05f)), At(x, 0.04f, z - 0.02f), 0.085f, 0.09f, Pelt.Solid(Dark, Ink, 3));
            m.Box(limb, At(x, 0.035f, z - 0.04f), At(0.11f, 0.065f, 0.12f), Pelt.Solid(Dark, Ink, 4));
            m.Sheet(limb, At(x, 0.015f, z - 0.05f), Vector3.UnitX, -Vector3.UnitZ,
                [new(-0.05f, 0), new(-0.11f, 0.13f), new(-0.05f, 0.11f), new(0, 0.17f), new(0.05f, 0.11f), new(0.11f, 0.13f), new(0.05f, 0)],
                (p, edge) => edge < 0.02f ? Peach : Coral);
        }

        return new(Species.LoutrePerle, "Loutre-perle",
            "Joueuse des rives et des eaux claires. Offre-lui un poisson : elle plonge et te rapporte une perle.",
            1.3f, 4.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => anim switch
            {
                Anim.Sommeil => -0.19f + MathF.Sin(f * 1.2f) * 0.008f,
                Anim.Vol => 0.12f + MathF.Sin(f * 3) * 0.08f,
                Anim.Fuite => MathF.Abs(MathF.Sin(f * 10)) * 0.12f,
                _ => null,
            },
            Moves = (limb, anim, f) =>
            {
                var leg = limb is >= Limb.LegFL and <= Limb.LegBR;
                var front = limb is Limb.LegFL or Limb.LegFR;
                var side = limb is Limb.LegFL or Limb.LegBL ? -1f : 1f;
                if (anim == Anim.Vol)
                {
                    // La nage : les pattes rament le long du corps, la queue ondule.
                    if (leg) return new((front ? -0.6f : -1.1f) + MathF.Sin(f * 6 + (front ? 0 : 1.6f)) * 0.35f, 0, side * 0.3f);
                    if (limb == Limb.Head) return new(0.08f + MathF.Sin(f * 3) * 0.05f, 0);
                    if (limb is Limb.Tail or Limb.Tail2) return new(MathF.Sin(f * 6 - (limb == Limb.Tail ? 0 : 1.2f)) * 0.3f, 0);
                }
                if (anim == Anim.Sommeil)
                {
                    // À plat ventre, les pattes écartées, la queue enroulée sur le côté.
                    if (leg) return new(front ? 1.35f : -1.35f, 0, side * 0.25f);
                    if (limb == Limb.Head) return new(-0.28f + MathF.Sin(f * 1.2f) * 0.02f, 0.45f);
                    if (limb == Limb.Tail) return new(0, 0.7f);
                    if (limb == Limb.Tail2) return new(0, 0.9f);
                }
                if (limb == Limb.Tail2) return new(MathF.Sin(f * (anim == Anim.Fuite ? 11 : 2.4f) - 1) * 0.16f, MathF.Sin(f * 1.6f - 1) * 0.2f);
                return null;
            },
        };
    }

    // ------------------------------------------------------------------ Libellule géante

    private static CreatureModel LibelluleModel()
    {
        const int Emerald = 0x14B48C, Jade = 0x5AF0B8, Deep = 0x0C5C68, Night = 0x0A2C40, Magenta = 0xE0369C, Pink = 0xFF82CC,
            Gold = 0xFFCC40, Glass = 0xBCEEFF, GlassShade = 0x80C8F4, Lilac = 0xB48CFF, Glow = 0x8CFFE8;
        var m = new Model();
        Func<Pixel, Paint> armour = px =>
        {
            if (px.Face == Face.Bottom) return px.X % 3 == 0 ? Gold : Deep;
            if (px.Face == Face.Top) return Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1 ? Night : (px.X + px.Y) % 5 == 0 ? Jade : Emerald;
            return px.Y == 0 ? Gold : px.Y == 1 ? Night : (px.X + px.Y * 2) % 7 == 0 ? Jade : px.Y >= px.Rows - 2 ? Emerald : Deep;
        };

        // Le thorax : bombé, avec ses bandes dorées et son cœur lumineux.
        m.Pivots[Limb.Body] = At(0, 0.52f, 0);
        m.Beam(Limb.Body, At(0, 0.52f, -0.34f), At(0, 0.55f, 0.1f), 0.28f, 0.3f, px =>
            px.Face is Face.Left or Face.Right && px.X % 5 == 2 && px.Y is >= 2 and <= 7 ? Gold
            : px.Face is Face.Left or Face.Right && px.X % 5 == 3 && px.Y is >= 2 and <= 7 ? Night : armour(px));
        m.Beam(Limb.Body, At(0, 0.68f, -0.24f), At(0, 0.69f, 0.04f), 0.19f, 0.11f, armour);
        m.Box(Limb.Body, At(0, 0.755f, -0.1f), At(0.07f, 0.05f, 0.1f), _ => new Paint(Glow, true));
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 4; i++)
                m.Tuft(Limb.Body, At(side * 0.11f, 0.66f, -0.27f + i * 0.09f), At(side * 0.21f, 0.71f, -0.16f + i * 0.1f), Vector3.UnitZ, 0.08f, Lilac, Pink);

        // La tête : deux yeux à facettes de part et d'autre, des mandibules et des antennes en plume.
        m.Pivots[Limb.Head] = At(0, 0.54f, -0.34f);
        m.Box(Limb.Head, At(0, 0.54f, -0.45f), At(0.19f, 0.2f, 0.2f), px =>
            px.Face == Face.Near ? px.Y <= 1 ? Gold : px.Y == 2 ? Night : px.X is 2 or 3 && px.Y == 4 ? new Paint(Glow, true) : Emerald : armour(px));
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.135f, 0.575f, -0.465f), At(0.11f, 0.16f, 0.17f), px =>
            {
                // Des facettes en damier, un reflet net et une paupière sombre.
                if (px.Face == Face.Top || px.Face is not Face.Bottom && px.Y == px.Rows - 1) return Night;
                if (px.Y == px.Rows - 2 && px.X == (px.Face is Face.Left or Face.Right ? px.Columns - 2 : 1)) return new(0xFFFFFF, true);
                return new((px.X + px.Y) % 2 == 0 ? Magenta : px.Y >= 2 ? Pink : Lilac, px.Y >= 2);
            });
            m.Beam(Limb.Head, At(side * 0.05f, 0.45f, -0.53f), At(side * 0.025f, 0.38f, -0.62f), 0.045f, 0.04f, _ => Night);
            Vector3 a = At(side * 0.06f, 0.63f, -0.53f), b = At(side * 0.15f, 0.85f, -0.66f), c = At(side * 0.26f, 0.9f, -0.82f);
            m.Beam(Limb.Head, a, b, 0.024f, 0.024f, _ => Night);
            m.Beam(Limb.Head, b, c, 0.02f, 0.02f, _ => Night);
            m.Box(Limb.Head, c, At(0.055f, 0.055f, 0.055f), _ => new Paint(Gold, true));
        }

        // L'abdomen : trois articulations de segments bagués, puis une lanterne et ses deux plumes.
        m.Pivots[Limb.Tail] = At(0, 0.55f, 0.08f);
        m.Pivots[Limb.Tail2] = At(0, 0.56f, 0.55f);
        m.Pivots[Limb.Tail3] = At(0, 0.6f, 0.99f);
        (Limb Limb, float From, float To, float Y0, float Y1, float Thick)[] segments =
        [
            (Limb.Tail, 0.08f, 0.32f, 0.55f, 0.55f, 0.17f), (Limb.Tail, 0.31f, 0.56f, 0.55f, 0.56f, 0.145f),
            (Limb.Tail2, 0.55f, 0.78f, 0.56f, 0.575f, 0.128f), (Limb.Tail2, 0.77f, 1.0f, 0.575f, 0.6f, 0.112f),
            (Limb.Tail3, 0.99f, 1.2f, 0.6f, 0.64f, 0.1f), (Limb.Tail3, 1.19f, 1.34f, 0.64f, 0.67f, 0.138f),
        ];
        for (var i = 0; i < segments.Length; i++)
        {
            var (limb, from, to, y0, y1, thick) = segments[i];
            var last = i == segments.Length - 1;
            m.Beam(limb, At(0, y0, from), At(0, y1, to), thick, thick, px =>
            {
                if (px.Face is Face.Near or Face.Far) return Night;
                if (last) return new(px.X % 2 == 0 ? Glow : Jade, true);
                if (px.X == 0 || px.X == px.Columns - 1) return Gold;
                if (px.X == 1) return Night;
                if (px.Face == Face.Bottom) return Deep;
                if (px.Face == Face.Top) return Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1 ? new Paint(Glow, true) : Emerald;
                return px.Y >= px.Rows - 1 ? Jade : px.X >= px.Columns - 3 ? Magenta : i % 2 == 0 ? Emerald : Deep;
            });
        }
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Tail3, At(side * 0.04f, 0.665f, 1.31f), At(side * 0.19f, 0.74f, 1.6f), At(1, 0, -side * 0.5f), 0.11f,
                (t, s, edge) => edge < 0.02f ? new Paint(Pink, true) : MathF.Abs(s) < 0.012f ? Gold : Magenta);

        // Les quatre ailes de vitrail : ArmL/ArmR portent la paire arrière.
        foreach (var (limb, side, rear) in ((Limb, float, bool)[])
                 [(Limb.WingL, -1, false), (Limb.WingR, 1, false), (Limb.ArmL, -1, true), (Limb.ArmR, 1, true)])
        {
            var z = rear ? 0.02f : -0.2f;
            var y = rear ? 0.69f : 0.73f;
            var sweep = rear ? 0.26f : -0.13f;
            m.Pivots[limb] = At(side * 0.09f, y, z);
            // Une racine épaisse, puis la nervure du bord d'attaque.
            m.Beam(limb, At(side * 0.07f, y - 0.005f, z), At(side * 0.33f, y + 0.02f, z + sweep * 0.2f), 0.14f, 0.07f, armour);
            m.Beam(limb, At(side * 0.31f, y + 0.02f, z + sweep * 0.18f - 0.04f), At(side * 0.74f, y + 0.018f, z + sweep * 0.55f - 0.06f), 0.05f, 0.042f, _ => Night);
            m.Beam(limb, At(side * 0.72f, y + 0.018f, z + sweep * 0.53f - 0.06f), At(side * 1.12f, y + 0.015f, z + sweep - 0.045f), 0.03f, 0.028f, _ => Night);
            var length = 1.36f;
            var wide = rear ? 0.25f : 0.21f;
            var across = Vector3.Normalize(At(-side * sweep, 0, length));
            var along = Vector3.Normalize(At(side * length, 0, sweep));
            Vector2[] outline = rear
                ? [new(0, -0.05f), new(0.45f, -0.08f), new(1.0f, -0.08f), new(1.27f, -0.03f), new(1.36f, 0.06f), new(1.22f, 0.17f), new(0.86f, 0.26f), new(0.46f, 0.34f), new(0.16f, 0.31f), new(0, 0.09f)]
                : [new(0, -0.05f), new(0.4f, -0.08f), new(1.05f, -0.07f), new(1.3f, -0.02f), new(1.36f, 0.07f), new(1.2f, 0.16f), new(0.8f, 0.21f), new(0.4f, 0.18f), new(0, 0.07f)];
            m.Sheet(limb, At(side * 0.1f, y + 0.008f, z), along, across, outline, (p, edge) =>
            {
                if (edge < 0.022f) return Deep;
                // Une tache colorée près du bout, comme une gemme.
                if (p.X is > 1.02f and < 1.19f && p.Y < 0.035f) return new(Magenta, true);
                // Des nervures en éventail depuis la racine, et des traverses.
                var vein = MathF.Abs(MathF.IEEERemainder(p.Y - p.X * p.Y * 0.35f - p.X * 0.02f, 0.085f)) < 0.011f;
                if (vein || MathF.Abs(MathF.IEEERemainder(p.X + p.Y * 0.6f, 0.19f)) < 0.011f) return Deep;
                var far = p.X / length;
                if (p.Y > wide * 0.55f && edge < 0.07f) return new(Pink, true);
                var cell = (int)((p.X + p.Y * 0.6f) / 0.19f) + (int)(p.Y / 0.085f);
                return far < 0.2f ? Gold : far > 0.72f ? (cell % 2 == 0 ? Lilac : Pink) : new Paint(cell % 3 == 0 ? Glass : GlassShade, cell % 3 == 0);
            });
        }

        // Six pattes fines : quatre qui bougent, deux fixes au milieu.
        foreach (var side in (float[])[-1, 1])
        foreach (var (limb, z, reach) in ((Limb, float, float)[])
                 [(side < 0 ? Limb.LegFL : Limb.LegFR, -0.27f, -0.24f), (Limb.Body, -0.12f, 0.02f), (side < 0 ? Limb.LegBL : Limb.LegBR, 0.03f, 0.27f)])
        {
            if (limb != Limb.Body) m.Pivots[limb] = At(side * 0.11f, 0.42f, z);
            Vector3 hip = At(side * 0.1f, 0.43f, z), knee = At(side * 0.34f, 0.39f, z + reach * 0.45f), foot = At(side * 0.43f, 0.025f, z + reach);
            m.Beam(limb, hip, knee, 0.055f, 0.055f, px => px.Along > 0.75f ? Gold : Deep);
            m.Beam(limb, knee, foot, 0.038f, 0.038f, _ => Night);
            m.Beam(limb, foot, foot + At(side * 0.07f, -0.008f, -0.04f), 0.028f, 0.028f, _ => Gold);
        }

        return new(Species.Libellule, "Libellule géante",
            "Vole au ras des roseaux et ne se pose que sur les nénuphars-lampes. Les Nélis suivent son éclat pour trouver les plantes rares.",
            2.2f, 7.5f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => anim switch
            {
                Anim.Sommeil => -0.1f,
                Anim.Repos => MathF.Sin(f * 1.6f) * 0.01f,
                Anim.Fuite => 0.55f + MathF.Sin(f * 8) * 0.07f,
                _ => 0.35f + MathF.Sin(f * 4) * 0.06f,
            },
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.WingL or Limb.ArmL or Limb.LegFL or Limb.LegBL ? -1f : 1f;
                var flying = anim is Anim.Marche or Anim.Vol or Anim.Fuite or Anim.Curieux;
                if (limb is Limb.WingL or Limb.WingR or Limb.ArmL or Limb.ArmR)
                {
                    var rear = limb is Limb.ArmL or Limb.ArmR;
                    // Les deux paires battent à contretemps.
                    if (flying) return new(0, 0, side * (0.08f + MathF.Sin(f * (anim == Anim.Fuite ? 30 : 22) + (rear ? MathF.PI * 0.7f : 0)) * 0.42f));
                    if (anim == Anim.Sommeil) return new(0, side * (rear ? -0.75f : -1.05f), side * -0.12f);
                    return new(0, 0, side * (0.1f + MathF.Sin(f * 2 + (rear ? 1 : 0)) * 0.06f));
                }
                if (limb is >= Limb.LegFL and <= Limb.LegBR)
                    return flying ? new(limb is Limb.LegFL or Limb.LegFR ? 0.35f : -0.45f, 0, side * -0.55f) : default(LimbPose);
                if (limb == Limb.Head)
                    return anim == Anim.Sommeil ? new(-0.25f, 0) : new(MathF.Sin(f * 1.3f) * 0.07f, MathF.Sin(f * 0.8f) * (anim == Anim.Curieux ? 0.4f : 0.2f));
                if (limb is Limb.Tail or Limb.Tail2 or Limb.Tail3)
                {
                    var i = limb == Limb.Tail ? 0 : limb == Limb.Tail2 ? 1 : 2;
                    return anim == Anim.Sommeil ? new(i == 0 ? 0.05f : 0.08f, 0)
                        : new(MathF.Sin(f * (flying ? 5 : 1.8f) - i * 0.9f) * (flying ? 0.09f : 0.05f) - (i == 2 && !flying ? 0.08f : 0), 0);
                }
                return default(LimbPose);
            },
        };
    }

    // ------------------------------------------------------------------ Axolotl royal

    private static CreatureModel AxolotlModel()
    {
        const int Rose = 0xFF9CC0, Light = 0xFFC8DC, Deep = 0xE86898, Cream = 0xFFF0E4, Plum = 0x6A2868, Magenta = 0xD8289C,
            Gill = 0xFF4CA8, Gold = 0xFFD24A, Amber = 0xE09828, Turquoise = 0x38E8D0, Pale = 0xC8FFF4, Violet = 0x9B6CFF;
        var m = new Model();
        var skin = Craft.Fur(Rose, Light, Rose, Cream, 221, 0.3f);
        // La peau lisse : ventre crème, dos tacheté de prune, une ligne de points qui luisent.
        Func<Pixel, Paint> Hide(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Cream;
            if (px.Face == Face.Top)
                return Pelt.Grain(px.X / 2, px.Y / 2, salt, 6) == 0 ? Deep : skin(px);
            if (px.Face is Face.Left or Face.Right)
            {
                if (px.Y < px.Rows * 0.26f) return Cream;
                if (px.Y == (int)(px.Rows * 0.5f) && (px.X + salt) % 4 == 1) return new(Turquoise, true);
                if (px.Y >= px.Rows - 2 && Pelt.Grain(px.X / 2, px.Y, salt + 1, 3) == 0) return Deep;
            }
            return skin(px);
        };

        m.Pivots[Limb.Body] = At(0, 0.32f, 0);
        m.Beam(Limb.Body, At(0, 0.33f, -0.34f), At(0, 0.32f, 0.08f), 0.4f, 0.3f, Hide(1));
        m.Beam(Limb.Body, At(0, 0.32f, 0.02f), At(0, 0.3f, 0.4f), 0.34f, 0.27f, Hide(3));

        // La large tête plate, son sourire et ses petits yeux dorés écartés.
        m.Pivots[Limb.Head] = At(0, 0.36f, -0.32f);
        m.Beam(Limb.Head, At(0, 0.39f, -0.28f), At(0, 0.38f, -0.64f), 0.54f, 0.29f, px =>
        {
            if (MirrorEye(px, 7, 5, Gold, Plum) is { } eye) return eye;
            if (px.Face is Face.Left or Face.Right)
            {
                if (px.Y == 2 && px.X >= 5 || px.Y == 3 && px.X is 4) return Plum;
                if (px.Y is 3 or 4 && px.X is >= 7 and <= 8) return Deep;
                return px.Y < 2 ? Cream : skin(px);
            }
            if (px.Face == Face.Far)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (px.Y == 2 && x >= 2 || px.Y == 3 && x is 1) return Plum;
                if (px.Y == 6 && x == 5) return Deep;
                if (px.Y is 4 && x is 1 or 2) return Deep;
                return px.Y < 2 ? Cream : skin(px);
            }
            if (px.Face == Face.Bottom) return Cream;
            return Pelt.Grain(px.X / 2, px.Y / 2, 5, 7) == 0 ? Deep : skin(px);
        });
        // La couronne : un bandeau d'or et trois pointes à gemmes.
        m.Box(Limb.Head, At(0, 0.548f, -0.42f), At(0.25f, 0.06f, 0.17f), px =>
            px.Face == Face.Near && px.X is 3 or 4 ? new Paint(Turquoise, true) : px.Y == 0 ? Amber : Gold);
        foreach (var (x, tall) in ((float, float)[])[(-0.09f, 0.13f), (0, 0.19f), (0.09f, 0.13f)])
        {
            m.Beam(Limb.Head, At(x, 0.56f, -0.45f), At(x * 1.45f, 0.56f + tall, -0.45f), 0.045f, 0.045f, _ => Gold);
            m.Box(Limb.Head, At(x * 1.45f, 0.575f + tall, -0.45f), At(0.065f, 0.065f, 0.065f), px => new Paint(px.Face == Face.Top ? Pale : x == 0 ? Turquoise : Violet, true));
        }

        // Les branchies : trois panaches de chaque côté, sur ArmL/ArmR pour qu'ils ondulent.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.25f, 0.42f, -0.35f);
            (Vector3 Root, Vector3 Tip)[] stalks =
            [
                (At(side * 0.22f, 0.49f, -0.37f), At(side * 0.5f, 0.82f, -0.22f)),
                (At(side * 0.25f, 0.42f, -0.34f), At(side * 0.66f, 0.55f, -0.14f)),
                (At(side * 0.24f, 0.33f, -0.33f), At(side * 0.58f, 0.25f, -0.13f)),
            ];
            foreach (var (root, tip) in stalks)
            {
                var d = Vector3.Normalize(tip - root);
                m.Beam(limb, root, tip, 0.055f, 0.055f, px => px.Along > 0.6f ? Gill : Deep);
                var normal = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitZ));
                // Des filaments en plume de chaque côté de la tige.
                for (var i = 0; i < 4; i++)
                foreach (var up in (float[])[-1, 1])
                {
                    var from = Vector3.Lerp(root, tip, 0.34f + i * 0.2f);
                    var to = from + normal * up * (0.14f - i * 0.012f) + d * 0.07f + At(0, 0, 0.03f);
                    m.Flap(limb, from, to, d, 0.07f, (t, _, edge) => new(t > 0.55f ? Gill : Magenta, t > 0.55f));
                }
                m.Box(limb, tip, At(0.07f, 0.07f, 0.07f), _ => new Paint(Pale, true));
            }
        }

        // La queue en deux tronçons, bordée d'une grande nageoire translucide dessus et dessous.
        m.Pivots[Limb.Tail] = At(0, 0.31f, 0.38f);
        m.Pivots[Limb.Tail2] = At(0, 0.29f, 0.74f);
        m.Beam(Limb.Tail, At(0, 0.31f, 0.36f), At(0, 0.29f, 0.76f), 0.2f, 0.21f, Hide(2));
        m.Beam(Limb.Tail2, At(0, 0.29f, 0.72f), At(0, 0.29f, 1.08f), 0.09f, 0.13f, Hide(4));
        Paint Veil(Vector2 p, float edge, bool joint) =>
            edge < 0.024f && !joint ? new(Gill, true)
            : MathF.Abs(MathF.IEEERemainder(p.X - MathF.Abs(p.Y) * 0.8f, 0.09f)) < 0.012f ? Deep
            : MathF.Abs(p.Y) > 0.17f ? new Paint(Violet) : Light;
        m.Sheet(Limb.Body, At(0, 0, -0.06f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0.44f), new(0.14f, 0.56f), new(0.2f, 0.51f), new(0.3f, 0.6f), new(0.37f, 0.53f), new(0.46f, 0.59f), new(0.45f, 0.42f)],
            (p, edge) => Veil(new(p.X, p.Y - 0.36f), edge, p.X > 0.43f));
        m.Sheet(Limb.Tail, At(0, 0, 0.4f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0.38f), new(0.02f, 0.57f), new(0.14f, 0.55f), new(0.24f, 0.64f), new(0.34f, 0.59f), new(0.34f, 0.38f)],
            (p, edge) => Veil(new(p.X, p.Y - 0.36f), edge, p.X is < 0.03f or > 0.31f));
        m.Sheet(Limb.Tail, At(0, 0, 0.4f), Vector3.UnitZ, Vector3.UnitY,
            [new(0.02f, 0.23f), new(0.34f, 0.23f), new(0.34f, 0.07f), new(0.2f, 0.09f)],
            (p, edge) => Veil(new(p.X, p.Y - 0.22f), edge, p.X > 0.31f));
        m.Sheet(Limb.Tail2, At(0, 0, 0.74f), Vector3.UnitZ, Vector3.UnitY,
            [new(0, 0.33f), new(0, 0.59f), new(0.12f, 0.57f), new(0.22f, 0.62f), new(0.4f, 0.52f), new(0.56f, 0.31f), new(0.42f, 0.14f), new(0.24f, 0.05f), new(0.12f, 0.1f), new(0, 0.07f), new(0, 0.24f)],
            (p, edge) => Veil(new(p.X + 0.02f, p.Y - 0.3f), edge, p.X < 0.03f));

        // Quatre petites pattes écartées, à doigts fins.
        foreach (var (limb, side, front) in FourLegs.Select(Foot))
        {
            var z = front ? -0.21f : 0.28f;
            m.Pivots[limb] = At(side * 0.17f, 0.27f, z);
            var elbow = At(side * 0.34f, 0.17f, z + (front ? 0.03f : -0.02f));
            var wrist = At(side * 0.36f, 0.04f, z - 0.03f);
            m.Beam(limb, At(side * 0.14f, 0.28f, z), elbow, 0.11f, 0.11f, skin);
            m.Beam(limb, elbow, wrist, 0.082f, 0.082f, skin);
            m.Box(limb, At(side * 0.36f, 0.035f, z - 0.045f), At(0.1f, 0.06f, 0.1f), _ => Rose);
            for (var toe = -1; toe <= 2; toe++)
            {
                var a = (toe - 0.5f) * 0.55f * side;
                var tip = At(side * 0.36f + MathF.Sin(a) * 0.16f, 0.022f, z - 0.06f - MathF.Cos(a) * 0.13f);
                m.Beam(limb, At(side * 0.36f, 0.03f, z - 0.06f), tip, 0.03f, 0.03f, _ => Light);
                m.Box(limb, tip, At(0.042f, 0.042f, 0.042f), _ => new Paint(Magenta));
            }
        }

        return new(Species.Axolotl, "Axolotl royal",
            "Sommeille dans la vase des eaux peu profondes. Reste près de lui : sa couronne veille et ta sève revient plus vite.",
            0.6f, 2.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Bob = (anim, f) => anim switch
            {
                Anim.Sommeil => -0.13f + MathF.Sin(f * 1.2f) * 0.008f,
                Anim.Vol => 0.25f + MathF.Sin(f * 2.4f) * 0.07f,
                Anim.Fuite => 0.08f + MathF.Sin(f * 9) * 0.04f,
                _ => null,
            },
            Moves = (limb, anim, f) =>
            {
                var side = limb is Limb.ArmL or Limb.LegFL or Limb.LegBL ? -1f : 1f;
                var swim = anim is Anim.Vol or Anim.Fuite;
                var rate = anim switch { Anim.Fuite => 11f, Anim.Vol => 5f, Anim.Marche => 6f, Anim.Sommeil => 1f, _ => 2f };
                if (limb is Limb.ArmL or Limb.ArmR)
                    return new(0, side * (swim ? -0.35f : 0) + side * MathF.Sin(f * rate * 0.7f) * 0.09f, side * MathF.Sin(f * rate) * (anim == Anim.Curieux ? 0.2f : 0.1f));
                if (limb is Limb.Tail or Limb.Tail2)
                {
                    var i = limb == Limb.Tail ? 0 : 1;
                    if (anim == Anim.Sommeil) return new(0, 0.6f + i * 0.35f);
                    return new(0, MathF.Sin(f * rate - i * 1.3f) * (swim ? 0.38f : 0.17f));
                }
                if (limb is >= Limb.LegFL and <= Limb.LegBR)
                {
                    var diagonal = limb is Limb.LegFL or Limb.LegBR ? 1f : -1f;
                    if (swim) return new(0, side * (limb is Limb.LegFL or Limb.LegFR ? -0.9f : -1.0f), side * -0.1f);
                    if (anim == Anim.Marche) return new(0, side * MathF.Sin(f * 6) * 0.4f * diagonal, side * MathF.Max(0, MathF.Cos(f * 6) * diagonal) * 0.25f);
                    if (anim == Anim.Sommeil) return new(0, 0, side * 0.3f);
                    return default(LimbPose);
                }
                if (limb == Limb.Head)
                    return anim switch
                    {
                        Anim.Sommeil => new(-0.12f, 0.2f),
                        Anim.Curieux => new(0.1f, MathF.Sin(f * 1.7f) * 0.1f, MathF.Sin(f * 2.3f) * 0.2f),
                        _ => new(MathF.Sin(f * 1.4f) * 0.04f, MathF.Sin(f * rate * 0.6f) * (swim ? 0.1f : 0.14f)),
                    };
                return null;
            },
        };
    }

    // ------------------------------------------------------------------ Héron-roseau

    private static CreatureModel HeronRoseauModel()
    {
        const int Reed = 0x5E9A52, Leaf = 0x8CC85A, Moss = 0x35663E, Straw = 0xE4D488, Cream = 0xF6EFD0, Slate = 0x2E4A66,
            Ink = 0x14202C, Cattail = 0x8A4A24, CattailDark = 0x602E18, Orange = 0xF08A28, Gold = 0xFFD050, Glow = 0xE8FF8A, Ochre = 0xB89038;
        var m = new Model();
        var plume = Craft.Fur(Reed, Leaf, Moss, Straw, 231);
        var pale = Craft.Fur(Cream, 0xFFFCEC, Straw, Cream, 232, 0);
        Func<float, float, float, Paint> Blade(int main) => (t, s, edge) =>
            t > 0.8f ? Straw : MathF.Abs(s) < 0.013f ? Straw : edge < 0.02f ? Moss : main;
        // Une massette : une tige, un épi brun et une pointe qui luit comme une luciole.
        void Bulrush(Limb limb, Vector3 root, Vector3 top, float size)
        {
            var d = Vector3.Normalize(top - root);
            m.Beam(limb, root, top, 0.022f * size, 0.022f * size, _ => Straw);
            m.Beam(limb, top - d * 0.02f, top + d * 0.15f * size, 0.062f * size, 0.062f * size,
                px => px.Face is Face.Near or Face.Far ? CattailDark : Pelt.Grain(px.X, px.Y, 233, 3) == 0 ? CattailDark : Cattail);
            m.Beam(limb, top + d * 0.14f * size, top + d * 0.22f * size, 0.02f * size, 0.02f * size, _ => new Paint(Glow, true));
        }

        // Le corps : une goutte penchée, poitrail pâle rayé.
        m.Pivots[Limb.Body] = At(0, 1.05f, 0);
        m.Beam(Limb.Body, At(0, 1.17f, -0.3f), At(0, 1.06f, 0.08f), 0.33f, 0.36f, px =>
            px.Face == Face.Near || px.Face == Face.Bottom ? px.Y % 4 == 0 && px.X % 3 == 1 ? Slate : Cream : plume(px));
        m.Beam(Limb.Body, At(0, 1.07f, 0.01f), At(0, 0.95f, 0.38f), 0.28f, 0.27f, plume);
        m.Beam(Limb.Body, At(0, 0.97f, 0.31f), At(0, 0.9f, 0.53f), 0.17f, 0.15f, plume);
        // De longues plumes du poitrail.
        foreach (var x in (float[])[-1, 0, 1])
            m.Flap(Limb.Body, At(x * 0.09f, 1.12f, -0.31f), At(x * 0.13f, 0.74f + MathF.Abs(x) * 0.05f, -0.36f), Vector3.UnitX, 0.11f, Blade(Cream));
        // Un bouquet de roseaux pousse sur son dos.
        Bulrush(Limb.Body, At(0.05f, 1.13f, 0.1f), At(0.1f, 1.48f, 0.36f), 1f);
        Bulrush(Limb.Body, At(-0.06f, 1.12f, 0.14f), At(-0.14f, 1.35f, 0.47f), 0.9f);
        Bulrush(Limb.Body, At(0, 1.1f, 0.2f), At(0.02f, 1.24f, 0.57f), 0.75f);
        foreach (var side in (float[])[-1, 1])
            for (var i = 0; i < 3; i++)
                m.Flap(Limb.Body, At(side * 0.07f, 1.14f - i * 0.05f, 0.02f + i * 0.11f), At(side * (0.14f + i * 0.02f), 1.37f - i * 0.09f, 0.4f + i * 0.14f),
                    At(1, side * 0.4f, 0), 0.075f, Blade(i == 1 ? Leaf : Reed));

        // La queue : des feuilles de roseau retombantes.
        m.Pivots[Limb.Tail] = At(0, 0.93f, 0.48f);
        for (var i = -2; i <= 2; i++)
            m.Flap(Limb.Tail, At(i * 0.03f, 0.93f - Math.Abs(i) * 0.008f, 0.47f), At(i * 0.11f, 0.62f + Math.Abs(i) * 0.05f, 0.9f - Math.Abs(i) * 0.03f),
                At(1, i * 0.1f, 0), 0.1f, Blade(i % 2 == 0 ? Moss : Reed));

        // Les ailes repliées : trois rangs de feuilles sur un épaulement épais.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            m.Pivots[limb] = At(side * 0.17f, 1.18f, -0.2f);
            m.Beam(limb, At(side * 0.19f, 1.14f, -0.27f), At(side * 0.19f, 1.02f, 0.16f), 0.08f, 0.24f, px =>
            {
                if (px.Face == Face.Top) return Slate;
                if (px.Face is Face.Left or Face.Right)
                    return px.Y >= px.Rows - 2 ? Slate : px.Y == px.Rows - 3 ? Straw : px.Y % 3 == 0 && px.X % 4 != 0 ? Moss : Reed;
                return Reed;
            });
            for (var i = 0; i < 4; i++)
            {
                var y = 1.15f - i * 0.065f;
                m.Flap(limb, At(side * (0.238f + i * 0.008f), y, -0.1f + i * 0.03f), At(side * (0.14f + i * 0.02f), y - 0.21f, 0.74f - i * 0.07f),
                    Vector3.UnitY, 0.11f, Blade(i == 0 ? Slate : i % 2 == 0 ? Moss : Leaf));
            }
            m.Box(limb, At(side * 0.238f, 1.14f, -0.17f), At(0.025f, 0.05f, 0.05f), _ => new Paint(Glow, true));
        }

        // Les grandes ailes du vol.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
            MirrorWing(m, limb, side, At(side * 0.16f, 1.14f, -0.12f), 1.02f, plume,
                px => px.X > 8 ? Straw : px.X % 4 == 3 ? Moss : Reed,
                Blade(Leaf),
                (t, s, edge) => t > 0.62f ? t > 0.86f ? Straw : Ink : MathF.Abs(s) < 0.014f ? Straw : edge < 0.02f ? Ink : Slate);

        // Le très long cou en S et la tête en fer de lance.
        Vector3[] neck = [At(0, 1.2f, -0.24f), At(0, 1.42f, -0.52f), At(0, 1.66f, -0.4f), At(0, 1.9f, -0.46f)];
        float[] girth = [0.145f, 0.11f, 0.095f];
        for (var i = 0; i < 3; i++)
        {
            var d = Vector3.Normalize(neck[i + 1] - neck[i]);
            m.Pivots[Spine.NeckJoints[i]] = neck[i];
            m.Beam(Spine.NeckJoints[i], neck[i] - d * 0.035f, neck[i + 1] + d * 0.035f, girth[i], girth[i] * 1.1f, px =>
                // La gorge claire est mouchetée, la nuque reste verte.
                px.Face == Face.Bottom ? px.X % 3 == 0 && px.Y % 2 == 0 ? Slate : Cream
                : px.Face is Face.Left or Face.Right && px.Y < px.Rows * 0.4f ? pale(px) : plume(px));
        }
        // Les plumes ébouriffées au bas du cou.
        foreach (var x in (float[])[-1, 1])
            m.Flap(Limb.Head, At(x * 0.05f, 1.34f, -0.47f), At(x * 0.11f, 1.08f, -0.54f), Vector3.UnitX, 0.075f, Blade(Straw));
        m.Pivots[Limb.Skull] = neck[3];
        m.Beam(Limb.Skull, At(0, 1.93f, -0.39f), At(0, 1.92f, -0.66f), 0.17f, 0.17f, px =>
        {
            if (MirrorEye(px, 4, 1, Orange, Ink) is { } eye) return eye;
            // Un sourcil sombre qui file vers la nuque.
            if (px.Face is Face.Left or Face.Right) return px.Y == 4 ? Slate : px.Y > 4 ? Reed : pale(px);
            if (px.Face == Face.Top) return Math.Abs(px.Y - (px.Rows - 1) / 2f) < 1 ? Straw : Slate;
            return pale(px);
        });
        m.Beam(Limb.Skull, At(0, 1.91f, -0.64f), At(0, 1.875f, -0.92f), 0.082f, 0.075f, px =>
            px.Face == Face.Top ? Ochre : px.Face is Face.Left or Face.Right && px.Y == 0 ? Ink : Gold);
        m.Beam(Limb.Skull, At(0, 1.877f, -0.9f), At(0, 1.85f, -1.09f), 0.044f, 0.04f, px => px.Along > 0.8f ? Ink : Orange);
        // La huppe : des massettes couchées vers l'arrière.
        Bulrush(Limb.Skull, At(0, 1.99f, -0.47f), At(0, 2.17f, -0.25f), 0.95f);
        Bulrush(Limb.Skull, At(0.045f, 1.98f, -0.45f), At(0.13f, 2.06f, -0.16f), 0.7f);
        Bulrush(Limb.Skull, At(-0.045f, 1.98f, -0.45f), At(-0.13f, 2.06f, -0.16f), 0.7f);
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.Skull, At(side * 0.07f, 1.97f, -0.45f), At(side * 0.13f, 1.86f, -0.08f), Vector3.UnitY, 0.06f, Blade(Slate));

        // Les échasses : genou tourné vers l'arrière, longs doigts.
        var rig = new Rig(new(0.04f, 0.94f), new(0.18f, 0.52f), new(0.03f, 0.09f), new(0.04f, 0.94f), new(0.18f, 0.52f), new(0.03f, 0.09f), 0.9f);
        foreach (var (thigh, shin, paw, side) in ((Limb, Limb, Limb, float)[])[(Limb.LegBL, Limb.KneeBL, Limb.PawBL, -1), (Limb.LegBR, Limb.KneeBR, Limb.PawBR, 1)])
        {
            var x = side * 0.12f;
            m.Pivots[thigh] = At(x, 0.94f, 0.04f);
            m.Pivots[shin] = At(x, 0.52f, 0.18f);
            m.Pivots[paw] = At(x, 0.09f, 0.03f);
            m.Beam(thigh, At(x, 1.03f, 0.01f), At(x, 0.78f, 0.095f), 0.12f, 0.13f, plume);
            m.Beam(thigh, At(x, 0.82f, 0.08f), At(x, 0.51f, 0.183f), 0.052f, 0.056f, Pelt.Solid(Ochre, Cattail, 9));
            m.Box(thigh, At(x, 0.52f, 0.18f), At(0.07f, 0.07f, 0.07f), _ => Gold);
            m.Beam(shin, At(x, 0.53f, 0.177f), At(x, 0.065f, 0.022f), 0.046f, 0.048f, px => px.X % 4 == 0 ? Cattail : Ochre);
            m.Box(paw, At(x, 0.055f, 0.02f), At(0.07f, 0.075f, 0.08f), _ => Ochre);
            foreach (var (dx, dz) in ((float, float)[])[(-0.11f, -0.17f), (0, -0.23f), (0.11f, -0.17f), (0, 0.14f)])
                m.Beam(paw, At(x, 0.04f, 0.02f), At(x + dx, 0.015f, 0.02f + dz), 0.032f, 0.03f, px => px.Along > 0.8f ? Ink : Gold);
        }

        return new(Species.HeronRoseau, "Héron-roseau",
            "Immobile parmi les roseaux, il guette les poissons. Là où il pêche, ton filet se remplit : suis-le.",
            0.9f, 4.2f, m.Pivots)
        {
            Triangles = m.Tris,
            Legs = rig,
            SleepLift = 0,
            Shows = (limb, anim) =>
            {
                var flying = anim is Anim.Vol or Anim.Fuite;
                if (limb is Limb.WingL or Limb.WingR) return flying;
                return !flying || limb is not (Limb.ArmL or Limb.ArmR);
            },
            Bob = (anim, f) => anim switch
            {
                Anim.Vol => 0.25f + MathF.Sin(f * 5) * 0.07f,
                Anim.Fuite => 0.3f + MathF.Sin(f * 7) * 0.08f,
                Anim.Sommeil => MathF.Sin(f * 1.2f) * 0.008f,
                _ => null,
            },
            Moves = (limb, anim, f) => MirrorBirdPose(limb, anim, f, true),
        };
    }
}
