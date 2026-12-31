using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Les quatre légendaires : la fée-dragon, le drake, le basilic et l'orque ancestraux. Vingt-deux blocs de
/// long, un dos plat où l'on marche, une queue qui fait escalier jusqu'au sol quand elles dorment, une
/// couronne, des motifs qui s'allument au réveil. Dessinées debout, en blocs ; endormies, elles se posent
/// sur le ventre.
/// </summary>
public static partial class Creatures
{
    /// <summary>Le dessus du dos, debout : c'est là qu'on marche.</summary>
    public const float LegendBack = 6;

    /// <summary>De combien son corps s'abaisse pour dormir : l'orque flotte, le dos hors de l'eau.</summary>
    public static float LegendDrop(Species s) => s == Species.OrqueAncestrale ? 1.5f : 2.6f;

    private static CreatureModel[] LegendBeasts() => [FairyElder(), DrakeElder(), BasiliskElder(), OrcaElder()];

    private static float Smooth(float u)
    {
        u = Math.Clamp(u, 0, 1);
        return u * u * (3 - 2 * u);
    }

    /// <summary>Le réveil, de 0 à 1, en trois temps : les yeux s'ouvrent…</summary>
    public static float EyesOpen(float wake) => Smooth(wake / 0.25f);
    /// <summary>… puis les motifs s'allument…</summary>
    public static float Kindled(float wake) => Smooth((wake - 0.15f) / 0.45f);
    /// <summary>… enfin elle se redresse.</summary>
    public static float Risen(float wake) => Smooth((wake - 0.4f) / 0.6f);

    /// <summary>La hauteur du corps : couchée ou dressée, avec sa respiration (plus ample dans le sommeil).</summary>
    public static float LegendLift(Species s, Anim anim, double t, float wake)
    {
        var rise = Risen(wake);
        var breath = MathF.Sin((float)t * 0.9f) * (0.08f - 0.05f * rise);
        var air = anim == Anim.Vol && s == Species.FeeDragonAncestrale ? MathF.Sin((float)t * 2) * 0.25f * rise : 0;
        return -LegendDrop(s) * (1 - rise) + breath + air;
    }

    /// <summary>La pose d'un membre, entre le sommeil (wake 0) et la veille (wake 1).</summary>
    public static LimbPose LegendPose(Species s, Limb limb, Anim anim, double t, float wake)
    {
        var f = (float)t;
        var rise = Risen(wake);
        var orca = s == Species.OrqueAncestrale;
        var walking = anim is Anim.Marche or Anim.Fuite;
        var pace = anim == Anim.Fuite ? 4.2f : 2.4f;
        static LimbPose Mix(LimbPose a, LimbPose b, float u) =>
            new(float.Lerp(a.Pitch, b.Pitch, u), float.Lerp(a.Yaw, b.Yaw, u), float.Lerp(a.Roll, b.Roll, u));

        switch (limb)
        {
            case Limb.Head:
            {
                var asleep = new LimbPose(orca ? -0.22f : -0.6f, 0.04f);
                var awake = anim switch
                {
                    Anim.Curieux => new LimbPose(0.22f + MathF.Sin(f * 2) * 0.05f, MathF.Sin(f * 1.1f) * 0.12f),
                    Anim.Riposte => new LimbPose(0.42f + MathF.Sin(f * 14) * 0.03f, 0),
                    Anim.Fuite => new LimbPose(-0.28f + MathF.Sin(f * pace * 2) * 0.05f, 0),
                    Anim.Marche => new LimbPose(MathF.Sin(f * pace * 2) * 0.07f, MathF.Sin(f * pace) * 0.08f),
                    Anim.Vol => new LimbPose(-0.08f + MathF.Sin(f * 2 - 0.8f) * 0.06f, 0),
                    _ => new LimbPose(MathF.Sin(f * 0.8f) * 0.06f, MathF.Sin(f * 0.37f) * 0.22f),
                };
                return Mix(asleep, awake, rise);
            }
            case Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR:
            {
                var front = limb is Limb.LegFL or Limb.LegFR;
                var side = limb is Limb.LegFL or Limb.LegBL ? -1f : 1f;
                var diagonal = limb is Limb.LegFL or Limb.LegBR ? 1f : -1f;
                if (orca)
                {
                    // Des nageoires : elles rament doucement, et s'étalent sur l'eau pour dormir.
                    var row = MathF.Sin(f * (anim == Anim.Fuite ? 3.4f : anim == Anim.Marche ? 2 : 0.9f) - (front ? 0 : 1));
                    var stroke = walking ? 0.34f : 0.14f;
                    return Mix(new(0, 0, side * 0.05f), new(walking ? row * 0.14f : 0, side * row * 0.12f, side * (row * stroke - 0.12f)), rise);
                }
                var folded = new LimbPose(1.38f, side * (front ? -0.06f : -0.16f));
                var standing = walking ? new LimbPose(diagonal * MathF.Sin(f * pace) * (anim == Anim.Fuite ? 0.42f : 0.28f), 0)
                    : anim == Anim.Vol ? new LimbPose(-0.55f + MathF.Sin(f * 2 - 1) * 0.08f, 0)
                    : anim == Anim.Riposte && front ? new LimbPose(0.18f, 0)
                    : new LimbPose(MathF.Sin(f * 0.6f + diagonal) * 0.015f, 0);
                return Mix(folded, standing, rise);
            }
            case Limb.WingL or Limb.WingR or Limb.WingTipL or Limb.WingTipR:
            {
                var side = limb is Limb.WingL or Limb.WingTipL ? -1f : 1f;
                var tip = limb is Limb.WingTipL or Limb.WingTipR;
                // Repliées le long du corps, le bout vers la queue.
                var folded = tip ? new LimbPose(0, -side * 0.12f, -side * 0.04f) : new LimbPose(0, -side * 1.4f, -side * 0.22f);
                var (speed, wide) = anim switch
                {
                    Anim.Vol => (2f, 0.42f), Anim.Fuite => (3.2f, 0.35f), Anim.Marche => (2.4f, 0.08f), Anim.Riposte => (6f, 0.12f), _ => (0.9f, 0.07f),
                };
                var beat = MathF.Sin(f * speed - (tip ? 0.9f : 0));
                var lift = anim is Anim.Curieux or Anim.Riposte ? 0.55f : anim == Anim.Vol ? 0.08f : 0.28f;
                var open = new LimbPose(0, 0, side * ((tip ? lift * 0.2f : lift) + beat * wide));
                return Mix(folded, open, rise);
            }
            case Limb.Tail or Limb.Tail2 or Limb.Tail3:
            {
                // Endormie, la queue ne bouge pas : c'est l'escalier qui monte sur son dos.
                var k = limb == Limb.Tail ? 0 : limb == Limb.Tail2 ? 1 : 2;
                var wave = MathF.Sin(f * (anim == Anim.Fuite ? 3.2f : walking ? 2.2f : 0.7f) - k * 1.1f);
                var wide = walking || anim == Anim.Vol ? 0.11f : 0.06f;
                return orca ? new LimbPose(wave * wide * rise, 0) : new LimbPose(0, wave * wide * rise);
            }
            default:
                return default;
        }
    }

    // ==================== Ce qu'elles ont en commun ====================

    /// <summary>Les couleurs d'une légendaire.</summary>
    private sealed record Hues(int Main, int Light, int Dark, int Night, int Belly, int Seam, int Mark, int Mark2, int Crown, int Crown2, int Eye);

    /// <summary>Une bête en cours de dessin : ses volumes, et ceux qu'on ne traverse pas.</summary>
    private sealed class Titan
    {
        public readonly Model M = new() { Dot = 1f / 8 };
        public readonly List<GiantDeck.Solid> Solids = [];

        public void Box(Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, Func<Pixel, Paint> paint, bool hard = false)
        {
            var center = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
            M.Box(limb, center, new(x1 - x0, y1 - y0, z1 - z0), paint);
            if (hard) Solids.Add(new(limb, center, Quaternion.Identity, new((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2)));
        }

        public void Bar(Limb limb, Vector3 from, Vector3 to, float width, float height, Func<Pixel, Paint> paint, bool hard = false)
        {
            M.Beam(limb, from, to, width, height, paint);
            if (!hard) return;
            var d = Vector3.Normalize(to - from);
            Solids.Add(new(limb, (from + to) / 2, Quaternion.CreateFromYawPitchRoll(MathF.Atan2(d.X, d.Z), -MathF.Asin(d.Y), 0),
                new(width / 2, height / 2, (to - from).Length() / 2)));
        }
    }

    /// <summary>Une peau d'écailles larges ; chaque espèce y trace ses motifs qui luisent.</summary>
    private static Func<Pixel, Paint> TitanHide(Hues h, int salt, Func<Pixel, Paint?> motif) => px =>
    {
        if (px.Face == Face.Bottom) return px.X % 7 == 0 ? h.Seam : h.Belly;
        if (motif(px) is { } mark) return mark;
        const int Size = 7;
        var row = px.Y / 5;
        var x = px.X + row % 2 * 3;
        int u = x % Size, v = px.Y % 5;
        var grain = Pelt.Grain(x / Size, row, salt, 6);
        if (px.Face == Face.Top)
        {
            if (v == 0 || u == 0) return h.Night;
            return grain == 0 ? h.Main : v == 4 ? Pelt.Mix(h.Dark, h.Main, 0.5f) : h.Dark;
        }
        var low = (px.Y + 0.5f) / px.Rows;
        if (low < 0.16f) return px.X % 6 == 0 ? h.Seam : h.Belly;
        if (v == 0) return h.Dark;
        if (u == 0 && v < 3) return h.Dark;
        var tone = low > 0.8f ? h.Dark : h.Main;
        return grain == 0 ? Pelt.Mix(tone, h.Night, 0.3f) : v == 4 ? Pelt.Mix(tone, h.Light, 0.55f) : tone;
    };

    private static Func<Pixel, Paint> Gem3(int color) => px => new Paint(
        px.Face == Face.Top || (px.X + px.Y) % 7 == 0 ? Pelt.Mix(color, 0xFFFFFF, 0.5f) : px.Face is Face.Left or Face.Bottom ? Pelt.Tone(color, 0.78f) : color, true);

    private static Func<Pixel, Paint> Horned(int color, int ring) => px => px.X % 6 == 0 ? ring : Pelt.Grain(px.X / 2, px.Y / 2, 311, 7) == 0 ? ring : color;

    /// <summary>Le corps, le dos plat, les trois sièges du lien, et la queue en escalier.</summary>
    private static void TitanBody(Titan t, Hues h, Func<Pixel, Paint?> motif, bool fluke)
    {
        var hide = TitanHide(h, 301, motif);
        var top = LegendBack;
        t.M.Pivots[Limb.Body] = new(0, 4, 0);
        t.Box(Limb.Body, -2.9f, 2.9f, 2.9f, 5.5f, -5, 5, hide, true);
        // Le dos plat, large de cinq blocs : on s'y promène.
        t.Box(Limb.Body, -2.5f, 2.5f, 5.4f, top, -4.8f, 4.8f, hide, true);
        t.Box(Limb.Body, -2.3f, 2.3f, 2.6f, 3.1f, -4.4f, 4.4f, px => px.Y % 7 == 0 ? h.Seam : h.Belly);
        // Les épaules et les hanches, renflées.
        foreach (var side in (float[])[-1, 1])
        {
            t.Box(Limb.Body, side * 3.05f - 0.45f, side * 3.05f + 0.45f, 3.4f, 5.2f, -4.6f, -2.2f, TitanHide(h, 303, motif));
            t.Box(Limb.Body, side * 3.0f - 0.4f, side * 3.0f + 0.4f, 3.3f, 5.0f, 2.3f, 4.5f, TitanHide(h, 305, motif));
            // Une rangée de crêtes au bord du dos.
            for (var i = 0; i < 6; i++)
            {
                var z = -4.2f + i * 1.65f;
                t.Bar(Limb.Body, new(side * 2.55f, 5.6f, z), new(side * 3.25f, 6.5f + (i % 2) * 0.35f, z + 0.55f), 0.42f, 0.42f, Horned(h.Crown2, h.Night));
                t.Box(Limb.Body, side * 2.95f - 0.16f, side * 2.95f + 0.16f, 4.3f, 4.65f, z + 0.6f, z + 0.95f, Gem3(h.Mark2));
            }
        }
        // Les trois places du lien : diriger, lier, attaquer. Un anneau de lumière et son signe.
        var seats = new[] { (LegendSeats.Pilot, 0x48F0E0), (LegendSeats.Link, 0xC080FF), (LegendSeats.Strike, 0xFFB040) };
        foreach (var (z, color) in seats)
            t.M.Sheet(Limb.Body, new(0, top + 0.02f, z), Vector3.UnitX, Vector3.UnitZ,
                [new(-0.6f, -1.3f), new(0.6f, -1.3f), new(1.3f, -0.6f), new(1.3f, 0.6f), new(0.6f, 1.3f), new(-0.6f, 1.3f), new(-1.3f, 0.6f), new(-1.3f, -0.6f)],
                (p, edge) => edge < 0.14f ? new Paint(color, true)
                    : MathF.Abs(p.Length() - 0.62f) < 0.09f ? new Paint(color, true)
                    : p.Length() < 0.2f ? new Paint(0xFFFFFF, true)
                    : (MathF.Abs(p.X) < 0.07f || MathF.Abs(p.Y) < 0.07f) && p.Length() < 1 ? new Paint(color, true)
                    : h.Night);
        // Le fil du lien court d'une place à l'autre.
        t.M.Sheet(Limb.Body, new(0, top + 0.015f, 0), Vector3.UnitX, Vector3.UnitZ, [new(-0.14f, -3), new(0.14f, -3), new(0.14f, 3), new(-0.14f, 3)],
            (p, _) => new Paint(MathF.Sin(p.Y * 5) > 0 ? h.Mark : h.Mark2, true));

        // ---------- La queue : trois marches, du dos jusqu'au sol ----------
        (Limb Limb, float Z0, float Z1, float Half, float Top)[] steps =
            [(Limb.Tail, 4.8f, 7.8f, 2.0f, 5), (Limb.Tail2, 7.7f, 10.6f, 1.55f, 4), (Limb.Tail3, 10.5f, 13.4f, 1.15f, 2.75f)];
        foreach (var s in steps)
        {
            t.M.Pivots[s.Limb] = new(0, s.Top - 0.6f, s.Z0);
            t.Box(s.Limb, -s.Half, s.Half, s.Top - 1.6f, s.Top, s.Z0, s.Z1, TitanHide(h, 307 + (int)s.Z0, motif), true);
            t.Box(s.Limb, -s.Half * 0.7f, s.Half * 0.7f, s.Top - 2.1f, s.Top - 1.5f, s.Z0, s.Z1, px => h.Belly);
            foreach (var side in (float[])[-1, 1])
                for (var i = 0; i < 2; i++)
                {
                    var z = s.Z0 + 0.6f + i * 1.3f;
                    t.Bar(s.Limb, new(side * s.Half, s.Top - 0.5f, z), new(side * (s.Half + 0.55f), s.Top + 0.15f, z + 0.6f), 0.3f, 0.3f, Horned(h.Crown2, h.Night));
                }
        }
        if (fluke)
        {
            foreach (var side in (float[])[-1, 1])
                t.M.Sheet(Limb.Tail3, new(0, 2.2f, 13), new(side, 0, 0), Vector3.UnitZ,
                    [new(0, -0.6f), new(1.6f, 0.1f), new(4.2f, 1.7f), new(4.8f, 3.2f), new(2.6f, 2.5f), new(0.7f, 2.9f), new(0, 1.7f)],
                    (p, edge) => edge < 0.18f ? new Paint(h.Mark, true)
                        : MathF.Abs(MathF.IEEERemainder(p.X + p.Y * 0.7f, 0.9f)) < 0.07f ? h.Light : p.X > 2.6f ? h.Dark : h.Main);
        }
    }

    /// <summary>La tête : large, avec ses grands yeux, leurs paupières (Neck2) et la mâchoire.</summary>
    private static void TitanHead(Titan t, Hues h, Func<Pixel, Paint?> motif, float muzzle)
    {
        var hide = TitanHide(h, 331, motif);
        t.M.Pivots[Limb.Head] = new(0, 4.8f, -4.8f);
        t.Bar(Limb.Head, new(0, 4.5f, -4.4f), new(0, 6.0f, -6.7f), 2.7f, 2.4f, TitanHide(h, 333, motif));
        // La nuque n'est solide qu'en son cœur : en se relevant, elle ne bouscule pas celui qui dirige.
        t.Solids.Add(new(Limb.Head, new(0, 5.3f, -5.9f), Quaternion.Identity, new(1.1f, 0.6f, 0.5f)));
        t.Box(Limb.Head, -1.65f, 1.65f, 5.1f, 7.4f, -9.1f, -6.3f, hide, true);
        t.Box(Limb.Head, -1.2f, 1.2f, 5.3f, 6.5f, -9.1f - muzzle, -9, TitanHide(h, 335, motif), true);
        // La mâchoire et ses dents.
        t.Box(Limb.Head, -1.1f, 1.1f, 4.75f, 5.3f, -9.0f - muzzle * 0.85f, -7.2f, px => px.Face == Face.Top ? 0x6A2050 : h.Belly);
        foreach (var side in (float[])[-1, 1])
        {
            for (var i = 0; i < 4; i++)
            {
                var z = -9.0f - muzzle + 0.3f + i * muzzle * 0.3f;
                t.Box(Limb.Head, side * 1.05f - 0.09f, side * 1.05f + 0.09f, 4.95f, 5.4f, z, z + 0.18f, px => 0xFFF8E8);
            }
            // Les narines.
            t.Box(Limb.Head, side * 0.55f - 0.18f, side * 0.55f + 0.18f, 6.45f, 6.55f, -9.0f - muzzle, -8.7f - muzzle, Gem3(h.Mark));
            // Le grand œil : un globe qui luit, la pupille fendue, l'arcade au-dessus.
            t.Box(Limb.Head, side * 1.66f - 0.08f, side * 1.66f + 0.08f, 6.0f, 6.9f, -8.7f, -7.6f, px =>
            {
                if (px.Face is not (Face.Left or Face.Right)) return h.Night;
                var u = (px.X + 0.5f) / px.Columns - 0.5f;
                var v = (px.Y + 0.5f) / px.Rows - 0.5f;
                if (MathF.Abs(u) < 0.09f && MathF.Abs(v) < 0.42f) return 0x140820;
                if (u is > 0.14f and < 0.3f && v is > 0.14f and < 0.34f) return new(0xFFFFFF, true);
                return new(u * u + v * v > 0.17f ? Pelt.Tone(h.Eye, 0.7f) : h.Eye, true);
            });
            t.Box(Limb.Head, side * 1.68f - 0.22f, side * 1.68f + 0.22f, 6.95f, 7.3f, -8.95f, -7.35f, Horned(h.Dark, h.Night));
        }
        // Les paupières pendent du haut de l'œil : elles se relèvent au réveil.
        t.M.Pivots[Limb.Neck2] = new(0, 6.93f, -8.15f);
        foreach (var side in (float[])[-1, 1])
            t.Box(Limb.Neck2, side * 1.78f - 0.06f, side * 1.78f + 0.06f, 5.95f, 6.93f, -8.75f, -7.55f, px => px.Y <= 1 ? h.Night : h.Dark);
    }

    /// <summary>Quatre pattes épaisses, griffues ; elles s'allongent devant elle pour dormir.</summary>
    private static void TitanLegs(Titan t, Hues h, Func<Pixel, Paint?> motif)
    {
        foreach (var (limb, side, z) in ((Limb, float, float)[])[(Limb.LegFL, -1, -3.6f), (Limb.LegFR, 1, -3.6f), (Limb.LegBL, -1, 3.4f), (Limb.LegBR, 1, 3.4f)])
        {
            var x = side * 3.55f;
            t.M.Pivots[limb] = new(x, 3.4f, z);
            t.Bar(limb, new(x, 3.9f, z - 0.1f), new(x + side * 0.15f, 1.7f, z + 0.35f), 1.35f, 1.5f, TitanHide(h, 341, motif));
            t.Bar(limb, new(x + side * 0.15f, 2.0f, z + 0.35f), new(x + side * 0.15f, 0.35f, z - 0.2f), 1.05f, 1.1f, TitanHide(h, 343, motif));
            t.Box(limb, x + side * 0.15f - 0.8f, x + side * 0.15f + 0.8f, 0, 0.65f, z - 1.25f, z + 0.5f, TitanHide(h, 345, motif));
            for (var i = -1; i <= 1; i++)
                t.Bar(limb, new(x + side * 0.15f + i * 0.5f, 0.35f, z - 1.15f), new(x + side * 0.15f + i * 0.55f, 0.1f, z - 1.8f), 0.24f, 0.24f, Horned(h.Crown, h.Crown2));
            t.Box(limb, x + side * 0.75f - 0.08f, x + side * 0.75f + 0.08f, 2.7f, 3.1f, z - 0.2f, z + 0.2f, Gem3(h.Mark));
        }
    }

    private static CreatureModel TitanModel(Titan t, Species species, string name, string role, float walk, float run)
    {
        // La tête, dessinée à part, est grossie autour du cou : on la reconnaît de loin.
        var neck = t.M.Pivots[Limb.Head];
        Vector3 Grand(Vector3 v) => neck + (v - neck) * 1.25f;
        for (var i = 0; i < t.M.Tris.Count; i++)
            if (t.M.Tris[i].Limb is Limb.Head or Limb.Neck2)
                t.M.Tris[i] = t.M.Tris[i] with { A = Grand(t.M.Tris[i].A), B = Grand(t.M.Tris[i].B), C = Grand(t.M.Tris[i].C) };
        t.M.Pivots[Limb.Neck2] = Grand(t.M.Pivots[Limb.Neck2]);
        for (var i = 0; i < t.Solids.Count; i++)
            if (t.Solids[i].Limb == Limb.Head)
                t.Solids[i] = t.Solids[i] with { Center = Grand(t.Solids[i].Center), Half = t.Solids[i].Half * 1.25f };
        return new(species, name, role, walk, run, t.M.Pivots)
        {
            Triangles = t.M.Tris,
            Solids = t.Solids,
            // Sans indication de réveil (la galerie), elle est couchée quand elle dort, debout sinon.
            Bob = (anim, f) => LegendLift(species, anim, f, anim == Anim.Sommeil ? 0 : 1),
            Moves = (limb, anim, f) => LegendPose(species, limb, anim, f, anim == Anim.Sommeil ? 0 : 1),
            Shows = (limb, anim) => limb != Limb.Neck2 || anim == Anim.Sommeil,
        };
    }

    // ==================== Aubéclose, la fée-dragon ====================

    private static CreatureModel FairyElder()
    {
        var h = new Hues(0x5E6CC8, 0xA8C8FF, 0x3C3C90, 0x24205C, 0xF4E4FA, 0xC8A8DC, 0x8CF8FF, 0xFFA8F0, 0xF4F0FF, 0xC8B8F0, 0x60FFF0);
        var t = new Titan();
        // Des constellations de fleurs : cinq pétales de lumière semés sur les flancs.
        Func<Pixel, Paint?> motif = px =>
        {
            if (px.Face is not (Face.Left or Face.Right) || px.Rows < 12) return null;
            int cx = (px.X + 9) % 18 - 9, cy = px.Y - px.Rows / 2 - ((px.X + 9) / 18 % 2 * 6 - 3);
            var d = cx * cx + cy * cy;
            if (d <= 1) return new Paint(0xFFFFFF, true);
            if (d is >= 6 and <= 13 && (cx == 0 || Math.Abs(cy - cx) <= 1 || Math.Abs(cy + cx) <= 1)) return new Paint((px.X / 18) % 2 == 0 ? h.Mark : h.Mark2, true);
            return null;
        };
        TitanBody(t, h, motif, false);
        TitanHead(t, h, motif, 1.1f);
        TitanLegs(t, h, motif);

        // Sa couronne : un diadème de pétales de cristal autour d'une étoile.
        t.M.Sheet(Limb.Head, new(0, 8.6f, -7.0f), Vector3.UnitX, Vector3.UnitY, Star(0.85f, 0.34f, 8),
            (p, edge) => new Paint(p.Length() < 0.28f ? 0xFFFFFF : edge < 0.09f ? h.Mark2 : h.Mark, true));
        for (var i = -3; i <= 3; i++)
        {
            var a = i * 0.42f;
            var root = new Vector3(MathF.Sin(a) * 1.3f, 7.25f, -7.3f + MathF.Abs(i) * 0.22f);
            var tip = root + new Vector3(MathF.Sin(a) * 1.6f, 2.5f - MathF.Abs(i) * 0.3f, 0.9f);
            t.Bar(Limb.Head, root, Vector3.Lerp(root, tip, 0.75f), 0.34f, 0.2f, Horned(h.Crown, h.Crown2));
            t.Bar(Limb.Head, Vector3.Lerp(root, tip, 0.72f), tip, 0.5f, 0.24f, Gem3(i % 2 == 0 ? h.Mark : h.Mark2));
        }
        // Deux longues antennes qui finissent en lanternes, et la collerette.
        foreach (var side in (float[])[-1, 1])
        {
            t.Bar(Limb.Head, new(side * 1.3f, 7.3f, -7.2f), new(side * 2.8f, 9.4f, -6.2f), 0.18f, 0.18f, Horned(h.Crown2, h.Crown));
            t.Bar(Limb.Head, new(side * 2.8f, 9.4f, -6.2f), new(side * 4.0f, 9.0f, -4.6f), 0.14f, 0.14f, Horned(h.Crown2, h.Crown));
            t.Box(Limb.Head, side * 4.0f - 0.28f, side * 4.0f + 0.28f, 8.6f, 9.15f, -4.75f, -4.2f, Gem3(h.Mark2));
            t.M.Sheet(Limb.Head, new(side * 1.5f, 5.9f, -6.5f), new(side * 0.55f, 0, 0.83f), Vector3.UnitY,
                [new(0, -0.7f), new(1.5f, -1.5f), new(1.4f, -0.4f), new(2.5f, -0.1f), new(1.5f, 0.4f), new(2.2f, 1.6f), new(0, 0.9f)],
                (p, edge) => edge < 0.1f ? new Paint(h.Mark, true) : MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.3f, 0.5f)) < 0.06f ? h.Light : h.Mark2 & 0xD0B0E0);
        }

        // Quatre ailes de libellule, veinées de lumière, dressées vers l'arrière.
        var sail = Vector3.Normalize(new(0, 0.72f, 0.7f));
        foreach (var side in (float[])[-1, 1])
        {
            var wing = side < 0 ? Limb.WingL : Limb.WingR;
            var tip = side < 0 ? Limb.WingTipL : Limb.WingTipR;
            t.M.Pivots[wing] = new(side * 2.8f, 5.3f, -2.6f);
            t.M.Pivots[tip] = new(side * 6.8f, 5.3f, -2.6f);
            t.Bar(wing, new(side * 2.6f, 5.3f, -2.8f), new(side * 6.8f, 5.4f, -3.0f), 0.42f, 0.34f, Horned(h.Crown, h.Crown2));
            t.Bar(tip, new(side * 6.8f, 5.4f, -3.0f), new(side * 10.4f, 5.4f, -2.2f), 0.3f, 0.24f, Horned(h.Crown, h.Crown2));
            Func<Vector2, float, Paint> Veil(float from) => (p, edge) =>
            {
                if (edge < 0.13f) return new Paint(h.Mark, true);
                var x = p.X + from;
                var angle = MathF.Atan2(p.Y + 1.2f, x + 0.6f);
                if (MathF.Abs(MathF.IEEERemainder(angle, 0.3f)) * (x + 1) < 0.07f) return new Paint(h.Mark2, true);
                var cell = Pelt.Grain((int)MathF.Floor(x * 2.2f), (int)MathF.Floor(p.Y * 2.2f), 351, 9);
                if (cell == 0 && edge > 0.4f) return new Paint(0xFFFFFF, true);
                return x > 5.4f ? 0xF0A8E8 : x > 3.4f ? 0xC0A8F8 : cell < 4 ? 0x90C8F8 : 0xA8E0FF;
            };
            t.M.Sheet(wing, new(side * 2.8f, 5.32f, -2.8f), new(side, 0, 0), sail,
                [new(0, -0.1f), new(4, -0.3f), new(4.1f, 4.4f), new(3.0f, 3.4f), new(2.0f, 4.6f), new(1.0f, 3.0f), new(0.1f, 3.3f)], Veil(0));
            t.M.Sheet(tip, new(side * 6.8f, 5.34f, -2.8f), new(side, 0, 0), sail,
                [new(0, -0.3f), new(3.6f, 0.4f), new(4.3f, 2.2f), new(2.9f, 2.4f), new(3.0f, 4.2f), new(1.4f, 3.4f), new(0.6f, 4.8f), new(0.1f, 4.4f)], Veil(4));
            // La petite aile arrière, attachée au même bras.
            t.M.Sheet(wing, new(side * 2.8f, 5.22f, 0.2f), new(side, 0, 0), sail,
                [new(0, 0), new(3.4f, 0.8f), new(5.0f, 3.0f), new(3.6f, 3.0f), new(3.0f, 4.2f), new(1.6f, 2.6f), new(0, 2.2f)],
                (p, edge) => edge < 0.12f ? new Paint(h.Mark2, true) : Pelt.Grain((int)(p.X * 3), (int)(p.Y * 3), 353, 7) == 0 ? new Paint(0xFFFFFF, true) : p.X > 3 ? 0xF4B8E8 : 0xB8D0FF);
        }
        // Au bout de la queue, un éventail de pétales.
        for (var i = -2; i <= 2; i++)
        {
            var root = new Vector3(i * 0.3f, 2.4f, 13.2f);
            var end = root + new Vector3(i * 1.0f, 1.6f - Math.Abs(i) * 0.3f, 2.6f - Math.Abs(i) * 0.25f);
            t.Bar(Limb.Tail3, root, Vector3.Lerp(root, end, 0.65f), 0.3f, 0.16f, Horned(h.Crown2, h.Crown));
            t.Bar(Limb.Tail3, Vector3.Lerp(root, end, 0.6f), end, 0.75f, 0.14f, Gem3(i % 2 == 0 ? h.Mark2 : h.Mark));
        }
        return TitanModel(t, Species.FeeDragonAncestrale, "Aubéclose, la fée-dragon ancestrale",
            "Légendaire : elle dort dans le jardin de cristal, ses quatre ailes repliées. Une par monde.", 4f, 9f);
    }

    /// <summary>Une étoile à plat.</summary>
    private static Vector2[] Star(float outer, float inner, int points) => Enumerable.Range(0, points * 2).Select(i =>
    {
        var a = i * MathF.PI / points + MathF.PI / 2;
        var r = i % 2 == 0 ? outer : inner;
        return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
    }).ToArray();

    // ==================== Cendrepic, le drake ====================

    private static CreatureModel DrakeElder()
    {
        var h = new Hues(0x2E8C86, 0x74D4B8, 0x1C5660, 0x10303C, 0xF0D8A0, 0xC09A60, 0xFF9030, 0xFFE060, 0xF0E4C8, 0x3A2A34, 0xFFB020);
        var t = new Titan();
        // Des failles de braise qui zèbrent les flancs.
        Func<Pixel, Paint?> motif = px =>
        {
            if (px.Face is not (Face.Left or Face.Right) || px.Rows < 12) return null;
            var zig = Math.Abs(px.X % 12 - 6);
            var line = px.Rows * 0.62f - zig;
            if (px.X % 36 < 26 && MathF.Abs(px.Y - line) < 1) return new Paint(px.X % 12 is 5 or 6 or 7 ? h.Mark2 : h.Mark, true);
            if (px.X % 24 is 2 or 3 && px.Y > line - 7 && px.Y < line - 2) return new Paint(h.Mark, true);
            return null;
        };
        TitanBody(t, h, motif, false);
        TitanHead(t, h, motif, 1.0f);
        TitanLegs(t, h, motif);

        // Sa couronne : sept cornes noires aux pointes de braise.
        for (var i = -3; i <= 3; i++)
        {
            var a = i * 0.5f;
            var root = new Vector3(MathF.Sin(a) * 1.45f, 7.2f - MathF.Abs(i) * 0.12f, -7.0f + MathF.Abs(i) * 0.25f);
            var mid = root + new Vector3(MathF.Sin(a) * 1.0f, 1.3f - MathF.Abs(i) * 0.12f, 0.8f);
            var tip = mid + new Vector3(MathF.Sin(a) * 0.3f, 0.9f - MathF.Abs(i) * 0.1f, 1.0f);
            t.Bar(Limb.Head, root, mid, 0.58f, 0.58f, Horned(h.Crown2, h.Night));
            t.Bar(Limb.Head, mid, Vector3.Lerp(mid, tip, 0.6f), 0.38f, 0.38f, Horned(h.Crown, h.Crown2));
            t.Bar(Limb.Head, Vector3.Lerp(mid, tip, 0.55f), tip, 0.24f, 0.24f, Gem3(h.Mark));
        }
        t.Bar(Limb.Head, new(0, 6.3f, -9.75f), new(0, 7.5f, -10.25f), 0.42f, 0.42f, Horned(h.Crown, h.Crown2));

        // Pas d'ailes : deux grandes membranes de planeur, comme de larges voiles de cuir, sur les flancs.
        foreach (var side in (float[])[-1, 1])
        {
            var wing = side < 0 ? Limb.WingL : Limb.WingR;
            t.M.Pivots[wing] = new(side * 2.9f, 4.7f, -2.4f);
            var bones = new Vector3[] { new(side * 6.6f, 4.8f, -2.6f), new(side * 6.0f, 4.75f, 0.4f), new(side * 4.8f, 4.7f, 2.6f) };
            foreach (var end in bones)
            {
                t.Bar(wing, new(side * 2.7f, 4.8f, -2.4f), end, 0.3f, 0.3f, Horned(h.Crown2, h.Night));
                t.Bar(wing, end, end + new Vector3(side * 0.8f, 0, 0.6f), 0.18f, 0.18f, Horned(h.Crown, h.Crown2));
            }
            t.M.Sheet(wing, new(side * 2.8f, 4.68f, -2.4f), new(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.2f), new(3.8f, -0.2f), new(2.7f, 1.0f), new(3.2f, 2.8f), new(1.8f, 3.2f), new(2.0f, 5.0f), new(0.8f, 4.4f), new(0, 4.8f)],
                (p, edge) => edge < 0.12f ? h.Night
                    : MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.6f, 1.1f)) < 0.07f ? new Paint(h.Mark, true)
                    : p.X > 2 ? 0xD86040 : p.X > 1 ? 0xA04038 : h.Dark);
        }
        // Une collerette à la nuque et la massue d'épines au bout de la queue.
        foreach (var side in (float[])[-1, 1])
            t.M.Sheet(Limb.Head, new(side * 1.45f, 6.2f, -6.4f), new(side * 0.4f, 0, 0.92f), Vector3.UnitY,
                [new(0, -1.1f), new(2.3f, -1.4f), new(1.4f, -0.4f), new(2.9f, 0.2f), new(1.5f, 0.5f), new(2.3f, 1.8f), new(0, 1.0f)],
                (p, edge) => edge < 0.11f ? h.Night : MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.2f, 0.7f)) < 0.07f ? new Paint(h.Mark, true) : p.X > 1.4f ? 0xD86040 : h.Dark);
        foreach (var (x, y, z) in ((float, float, float)[])[(1.6f, 2.8f, 14.6f), (-1.6f, 2.8f, 14.6f), (0, 4.4f, 14.8f), (0, 2.4f, 16), (1.0f, 3.8f, 15.4f), (-1.0f, 3.8f, 15.4f)])
        {
            t.Bar(Limb.Tail3, new(0, 2.4f, 13.2f), new(x * 0.7f, 2.4f + (y - 2.4f) * 0.7f, 13.2f + (z - 13.2f) * 0.7f), 0.5f, 0.5f, Horned(h.Crown2, h.Night));
            t.Bar(Limb.Tail3, new(x * 0.6f, 2.4f + (y - 2.4f) * 0.6f, 13.2f + (z - 13.2f) * 0.6f), new(x, y, z), 0.28f, 0.28f, Gem3(h.Mark));
        }
        return TitanModel(t, Species.DrakeAncestral, "Cendrepic, le drake ancestral",
            "Légendaire : sans ailes, il veille dans son cirque de basalte, entre les braises. Un par monde.", 4f, 11f);
    }

    // ==================== Ocrelune, le basilic ====================

    private static CreatureModel BasiliskElder()
    {
        var h = new Hues(0x5A50B8, 0x8C7CE0, 0x322C78, 0x1A1644, 0xF4CCE8, 0xD09CCC, 0x7CF8FF, 0xFFE868, 0xFFD050, 0xC08820, 0x90FFE8);
        var t = new Titan();
        // Des losanges de rune, ceints de rose.
        Func<Pixel, Paint?> motif = px =>
        {
            if (px.Face is not (Face.Left or Face.Right) || px.Rows < 12) return null;
            int cx = Math.Abs((px.X + 8) % 16 - 8), cy = Math.Abs(px.Y - px.Rows / 2);
            var d = cx + cy;
            if (d <= 1) return new Paint(h.Mark2, true);
            if (d == 5) return new Paint((px.X + 8) / 16 % 2 == 0 ? h.Mark : 0xFF8CE0, true);
            return null;
        };
        TitanBody(t, h, motif, false);
        TitanHead(t, h, motif, 0.8f);
        TitanLegs(t, h, motif);

        void Crystal(Limb limb, Vector3 from, Vector3 to, float r, int color)
        {
            t.Bar(limb, from, Vector3.Lerp(from, to, 0.68f), r * 2, r * 2, Gem3(color));
            t.Bar(limb, Vector3.Lerp(from, to, 0.64f), Vector3.Lerp(from, to, 0.86f), r * 1.3f, r * 1.3f, Gem3(color));
            t.Bar(limb, Vector3.Lerp(from, to, 0.82f), to, r * 0.65f, r * 0.65f, Gem3(Pelt.Mix(color, 0xFFFFFF, 0.5f)));
        }
        // La couronne du roi : un cercle d'or et de hauts cristaux.
        t.Box(Limb.Head, -1.75f, 1.75f, 7.3f, 7.7f, -8.0f, -6.3f, px => px.X % 6 == 3 && px.Y % 4 == 1 ? new Paint(0xFF5C9C, true) : px.Y == 0 ? h.Crown2 : h.Crown);
        foreach (var (x, z, tall) in ((float, float, float)[])[(0, -7.9f, 2.9f), (1.4f, -7.8f, 2.0f), (-1.4f, -7.8f, 2.0f), (1.5f, -6.6f, 1.6f), (-1.5f, -6.6f, 1.6f), (0, -6.5f, 2.2f)])
            Crystal(Limb.Head, new(x, 7.6f, z), new(x * 1.45f, 7.6f + tall, z + tall * 0.25f), 0.26f, x == 0 ? h.Mark2 : h.Mark);
        // Des cornes de bélier en nacre, enroulées.
        foreach (var side in (float[])[-1, 1])
        {
            Vector3[] horn =
            [
                new(side * 1.5f, 7.0f, -7.0f), new(side * 2.9f, 8.1f, -6.3f), new(side * 4.0f, 7.6f, -5.7f),
                new(side * 4.2f, 6.2f, -6.0f), new(side * 3.7f, 5.3f, -7.1f), new(side * 3.2f, 5.7f, -8.1f),
            ];
            for (var i = 0; i < 5; i++)
                t.Bar(Limb.Head, horn[i], horn[i + 1], 1.0f - i * 0.17f, 1.0f - i * 0.17f, Horned(0xF4ECFF, 0xC0A8E4));
            // De longues moustaches de pierre rose.
            t.Bar(Limb.Head, new(side * 1.1f, 5.5f, -9.7f), new(side * 2.8f, 4.6f, -9.9f), 0.24f, 0.24f, Horned(0xFF8CB8, 0xD8489C));
            t.Bar(Limb.Head, new(side * 2.8f, 4.6f, -9.9f), new(side * 3.6f, 3.2f, -8.9f), 0.16f, 0.16f, Horned(0xFF8CB8, 0xD8489C));
        }
        // Des grappes de cristaux sur les épaules et les hanches, à la place des ailes.
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var (dx, dy, dz, r, color) in ((float, float, float, float, int)[])
                     [(2.6f, 2.6f, 0.6f, 0.4f, 0x7CF8FF), (3.4f, 1.4f, -0.6f, 0.3f, 0xFFE868), (1.8f, 3.0f, 1.8f, 0.3f, 0xFF9CE8), (3.2f, 1.0f, 2.0f, 0.24f, 0x7CF8FF)])
                Crystal(Limb.Body, new(side * 3.0f, 4.8f, -2.6f), new(side * (3.0f + dx), 4.8f + dy, -2.6f + dz), r, color);
            foreach (var (dy, dz, r) in ((float, float, float)[])[(2.0f, 1.2f, 0.34f), (1.0f, 2.2f, 0.22f)])
                Crystal(Limb.Body, new(side * 3.1f, 4.6f, 3.4f), new(side * 4.8f, 4.6f + dy, 3.4f + dz), r, side < 0 ? 0xFFE868 : 0x7CF8FF);
        }
        // La massue de cristaux au bout de la queue.
        foreach (var (x, y, z, color) in ((float, float, float, int)[])[(2.0f, 3.6f, 14.4f, 0x7CF8FF), (-2.0f, 3.6f, 14.4f, 0xFFE868), (0, 5.2f, 14.8f, 0x7CF8FF),
                     (1.2f, 4.6f, 15.6f, 0xFF9CE8), (-1.2f, 4.6f, 15.6f, 0xFF9CE8), (0, 2.8f, 16.4f, 0xFFE868)])
            Crystal(Limb.Tail3, new(0, 2.4f, 13.2f), new(x, y, z), 0.36f, color);
        return TitanModel(t, Species.BasilicAncestral, "Ocrelune, le basilic ancestral",
            "Légendaire : le roi couronné de cristal dort parmi les statues qu'il a changées en pierre. Un par monde.", 3f, 8f);
    }

    // ==================== Nacrélia, l'orque ====================

    private static CreatureModel OrcaElder()
    {
        var h = new Hues(0x1E3A68, 0x4C7CB8, 0x122448, 0x0A1430, 0xEEF6FF, 0xB0CCE4, 0x40E8FF, 0xC8A0FF, 0xFF7CA0, 0xC8486C, 0x80F0FF);
        var t = new Titan();
        // La grande selle blanche de l'orque, et des vagues de lumière.
        Func<Pixel, Paint?> motif = px =>
        {
            if (px.Face is not (Face.Left or Face.Right) || px.Rows < 12) return null;
            var wave = px.Rows * 0.58f + MathF.Sin(px.X * 0.24f) * 3;
            if (MathF.Abs(px.Y - wave) < 0.8f) return new Paint(h.Mark, true);
            if (MathF.Abs(px.Y - wave - 4) < 0.6f && px.X % 9 < 5) return new Paint(h.Mark2, true);
            if (px.Y < wave - 5 - MathF.Sin(px.X * 0.11f) * 4) return new Paint(h.Belly);
            if (px.Y > wave + 6 && Pelt.Grain(px.X / 2, px.Y / 2, 361, 37) == 0) return new Paint(h.Mark, true);
            return null;
        };
        TitanBody(t, h, motif, true);
        TitanHead(t, h, motif, 0.9f);
        // Les taches blanches derrière les yeux.
        foreach (var side in (float[])[-1, 1])
            t.M.Sheet(Limb.Head, new(side * 1.69f, 6.35f, -7.0f), Vector3.UnitZ, Vector3.UnitY,
                [new(-0.45f, -0.1f), new(-0.1f, 0.45f), new(0.5f, 0.3f), new(0.65f, -0.15f), new(0.1f, -0.4f)], (_, _) => h.Belly);

        // Sa couronne : du corail vif et des perles.
        foreach (var (x, z, tall, lean) in ((float, float, float, float)[])[(0, -7.6f, 2.6f, 0), (0.9f, -7.3f, 2.0f, 0.8f), (-0.9f, -7.3f, 2.0f, -0.8f), (1.45f, -6.7f, 1.4f, 1.2f), (-1.45f, -6.7f, 1.4f, -1.2f)])
        {
            var root = new Vector3(x, 7.3f, z);
            var tip = root + new Vector3(lean, tall, 0.5f);
            t.Bar(Limb.Head, root, tip, 0.38f, 0.38f, Horned(h.Crown, h.Crown2));
            foreach (var (at, side) in ((float, float)[])[(0.45f, 1), (0.7f, -1)])
            {
                var from = Vector3.Lerp(root, tip, at);
                var to = from + new Vector3(side * 0.7f, 0.6f, 0.1f);
                t.Bar(Limb.Head, from, to, 0.24f, 0.24f, Horned(h.Crown, h.Crown2));
                t.Box(Limb.Head, to.X - 0.2f, to.X + 0.2f, to.Y - 0.1f, to.Y + 0.3f, to.Z - 0.2f, to.Z + 0.2f, Gem3(0xFFF4FC));
            }
            t.Box(Limb.Head, tip.X - 0.3f, tip.X + 0.3f, tip.Y - 0.1f, tip.Y + 0.45f, tip.Z - 0.3f, tip.Z + 0.3f, Gem3(x == 0 ? h.Mark : 0xFFF4FC));
        }

        // Deux voiles jumelles sur les bords du dos : la place reste libre au milieu.
        foreach (var side in (float[])[-1, 1])
            t.M.Sheet(Limb.Body, new(side * 2.8f, 5.4f, -1.6f), new(0, 0, 1), new(side * 0.34f, 0.94f, 0),
                [new(-0.6f, 0), new(1.0f, 2.6f), new(2.4f, 4.6f), new(3.2f, 4.9f), new(2.7f, 3.0f), new(2.9f, 1.2f), new(3.8f, 0)],
                (p, edge) => edge < 0.12f ? new Paint(h.Mark, true)
                    : MathF.Abs(MathF.IEEERemainder(p.X - p.Y * 0.45f, 0.8f)) < 0.07f ? h.Light : p.Y > 3.2f ? h.Main : h.Dark);

        // De grandes nageoires en guise de pattes ; la paire avant est immense.
        foreach (var (limb, side, z, size) in ((Limb, float, float, float)[])[(Limb.LegFL, -1, -3.2f, 1), (Limb.LegFR, 1, -3.2f, 1), (Limb.LegBL, -1, 3.0f, 0.55f), (Limb.LegBR, 1, 3.0f, 0.55f)])
        {
            var root = new Vector3(side * 2.9f, 3.5f, z);
            t.M.Pivots[limb] = root;
            t.Bar(limb, root, root + new Vector3(side * 4.4f, -0.2f, 1.2f) * size, 1.0f * size, 0.5f * size, TitanHide(h, 363, motif));
            t.M.Sheet(limb, new(root.X, root.Y - 0.05f, root.Z), new(side, 0, 0), Vector3.UnitZ,
                [new(0, -0.9f * size), new(3.0f * size, -0.5f * size), new(5.6f * size, 1.2f * size), new(6.4f * size, 3.0f * size), new(3.4f * size, 2.4f * size), new(0, 1.8f * size)],
                (p, edge) => edge < 0.14f ? new Paint(h.Mark, true) : MathF.Abs(MathF.IEEERemainder(p.Y - p.X * 0.35f, 0.8f)) < 0.07f ? h.Light : p.X > 3.6f * size ? h.Belly : h.Main);
        }
        return TitanModel(t, Species.OrqueAncestrale, "Nacrélia, l'orque ancestrale",
            "Légendaire : couronnée de corail, elle flotte endormie au milieu de son anneau de colonnes. Une par monde.", 5f, 11f);
    }
}
