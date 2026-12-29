using System.Numerics;

namespace Lumera.Core;

/// <summary>Bestiaire — Mers.</summary>
public static partial class Creatures
{
    private static CreatureModel[] DeepsBeasts() => [RaieManteauModel(), PieuvrePeintreModel(), MureneRubanModel(), TortueMarineModel(), DauphinCometeModel(), PoissonAbyssesModel(), HomardForteresseModel(), LeviathanModel()];

    // ---------- Outils des mers ----------

    /// <summary>Un pavé donné par ses bords (dans n'importe quel ordre).</summary>
    private static void MerBloc(Model m, Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, Func<Pixel, Paint> paint) =>
        m.Box(limb, At((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), At(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0), MathF.Abs(z1 - z0)), paint);

    /// <summary>Une voile à plat, à la hauteur y, éclairée par le dessus ; le contour est en (x, z).</summary>
    private static void MerPlat(Model m, Limb limb, float y, Vector2[] outline, Func<Vector2, float, Paint> paint) =>
        m.Sheet(limb, At(0, y, 0), Vector3.UnitZ, Vector3.UnitX, [.. outline.Select(v => new Vector2(v.Y, v.X))],
            (v, edge) => paint(new(v.Y, v.X), edge));

    /// <summary>Une voile debout, dans le plan x ; le contour est en (z, y).</summary>
    private static void MerDebout(Model m, Limb limb, float x, Vector2[] outline, Func<Vector2, float, Paint> paint) =>
        m.Sheet(limb, At(x, 0, 0), Vector3.UnitZ, Vector3.UnitY, outline, paint);

    /// <summary>
    /// Un petit œil : paupière sombre, iris coloré qui luit, pupille fine et reflet. x, y : le coin bas
    /// avant, en pixels, sur les faces de côté.
    /// </summary>
    private static Paint? MerOeil(Pixel px, int x, int y, int iris, int lid)
    {
        if (px.Face is not (Face.Left or Face.Right)) return null;
        int u = px.X - x, v = px.Y - y;
        if (v == 3 && u >= -1 && u <= 3 || v == 2 && u == 3) return lid;
        if (u < 0 || u > 2 || v < 0 || v > 2) return v == -1 && u is >= 0 and <= 2 ? new Paint(Pelt.Tone(iris, 0.55f)) : null;
        if (u == 0 && v == 2) return new Paint(0xFFFFFF, true);
        if (u == 1 && v is 0 or 1) return 0x0C0A18;
        return new Paint(v == 0 ? Pelt.Mix(iris, 0xFFFFFF, 0.3f) : iris, true);
    }

    /// <summary>Descend (ou remonte) tout le modèle pour que son point le plus bas soit à la hauteur 0.</summary>
    private static void MerAuSol(Model m)
    {
        var drop = At(0, m.Tris.Min(t => MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y))), 0);
        for (var i = 0; i < m.Tris.Count; i++) m.Tris[i] = m.Tris[i] with { A = m.Tris[i].A - drop, B = m.Tris[i].B - drop, C = m.Tris[i].C - drop };
        foreach (var limb in m.Pivots.Keys.ToList()) m.Pivots[limb] -= drop;
    }

    /// <summary>Des taches de quelques pixels, différentes sur chaque face.</summary>
    private static bool MerTache(Pixel px, int salt, int size, int of) =>
        Pelt.Grain(px.X / size, px.Y / size + (int)px.Face * 41, salt, of) == 0;

    // ---------- Raie-manteau ----------

    private static CreatureModel RaieManteauModel()
    {
        const int Night = 0x26307A, Blue = 0x3656B4, Violet = 0x7A48D0, Cyan = 0x58F0E0, Gold = 0xFFC848,
            Cape = 0xC8287C, Rose = 0xF260A0, Cream = 0xF6E4EC, Blush = 0xE4B4D0, Ink = 0x0A0C24, Lagon = 0x2C8CB8;
        var m = new Model();

        Func<Pixel, Paint> Dos(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return MerTache(px, salt + 3, 2, 14) ? Blush : Cream;
            if (MerTache(px, salt, 1, 70)) return new Paint(Cyan, true);
            return MerTache(px, salt + 1, 3, 5) ? Blue : Night;
        };

        m.Pivots[Limb.Body] = At(0, 0.45f, 0);
        Func<Pixel, Paint> Raie(int salt) => px =>
        {
            if (px.Face == Face.Top)
            {
                // La raie du dos : une couture d'or bordée de lueurs.
                var mid = Math.Abs(px.Y - (px.Rows - 1) / 2f);
                if (mid < 1) return px.X % 5 < 3 ? Gold : Cape;
                if (mid < 3 && mid >= 2 && px.X % 6 == 1) return new Paint(Cyan, true);
            }
            return Dos(salt)(px);
        };
        MerBloc(m, Limb.Body, -0.42f, 0.42f, 0.28f, 0.64f, -0.8f, 0.7f, Raie(2));
        MerBloc(m, Limb.Body, -0.3f, 0.3f, 0.22f, 0.74f, -0.66f, 0.45f, Raie(4));
        MerBloc(m, Limb.Body, -0.17f, 0.17f, 0.7f, 0.83f, -0.45f, 0.24f, Raie(6));
        MerBloc(m, Limb.Body, -0.24f, 0.24f, 0.32f, 0.56f, 0.66f, 0.98f, Raie(8));

        // La tête, ses deux cornes enroulées et ses yeux.
        m.Pivots[Limb.Head] = At(0, 0.45f, -0.75f);
        MerBloc(m, Limb.Head, -0.34f, 0.34f, 0.31f, 0.6f, -1.14f, -0.74f, px =>
        {
            if (MerOeil(px, 3, 3, Gold, Ink) is { } eye) return eye;
            if (px.Face == Face.Near)
            {
                if (px.Y <= 3 && px.X > 1 && px.X < px.Columns - 2) return px.Y == 3 ? Rose : Ink;
                return px.Y == px.Rows - 3 && px.X % 4 == 1 ? new Paint(Cyan, true) : Blue;
            }
            return Raie(10)(px);
        });
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.27f, 0.45f, -1.08f), At(side * 0.4f, 0.42f, -1.46f), 0.13f, 0.17f, Dos(12));
            m.Beam(Limb.Head, At(side * 0.4f, 0.42f, -1.43f), At(side * 0.29f, 0.4f, -1.66f), 0.09f, 0.12f, px => px.Along > 0.4f ? Cape : Violet);
            m.Beam(Limb.Head, At(side * 0.3f, 0.4f, -1.65f), At(side * 0.15f, 0.39f, -1.62f), 0.065f, 0.07f, _ => new Paint(Gold, true));
        }

        // Les ailes-manteau : neuf lames de plus en plus fines, en trois tronçons qui ondulent.
        float[] front = [-0.72f, -0.67f, -0.58f, -0.47f, -0.34f, -0.2f, -0.05f, 0.11f, 0.28f];
        float[] back = [0.66f, 0.63f, 0.58f, 0.52f, 0.49f, 0.5f, 0.54f, 0.6f, 0.62f];
        float[] thick = [0.3f, 0.26f, 0.22f, 0.185f, 0.155f, 0.125f, 0.1f, 0.08f, 0.055f];
        foreach (var side in (float[])[-1, 1])
        {
            Limb[] chain = side < 0 ? [Limb.LegFL, Limb.KneeFL, Limb.PawFL] : [Limb.LegFR, Limb.KneeFR, Limb.PawFR];
            for (var s = 0; s < 3; s++) m.Pivots[chain[s]] = At(side * (0.4f + s * 0.69f), 0.45f, 0);
            for (var i = 0; i < 9; i++)
            {
                var k = i;
                var x0 = 0.4f + i * 0.23f - (i % 3 == 0 ? 0.04f : 0);
                Func<Pixel, Paint> Aile = px =>
                {
                    if (px.Face == Face.Bottom)
                        return px.X >= px.Columns - 4 ? Rose : MerTache(px, 17 + k, 2, 12) ? Blush : Cream;
                    if (px.Face == Face.Top)
                    {
                        // Liseré de lumière devant, ourlet d'or derrière, et une grande arabesque.
                        if (px.X < 2) return new Paint(Cyan, true);
                        if (px.X >= px.Columns - 2) return Gold;
                        if (px.X >= px.Columns - 6) return Cape;
                        var wave = (int)(px.Columns * 0.42f + MathF.Sin(k * 0.8f) * 6);
                        if (Math.Abs(px.X - wave) <= 1) return Violet;
                        if (k is 3 or 4 && Math.Abs(px.X - wave + 8) <= 2 && px.Y is >= 2 and <= 5) return new Paint(Cyan, true);
                        if (MerTache(px, 21 + k, 1, 55)) return new Paint(k % 2 == 0 ? Gold : Cyan, true);
                        return k > 6 ? Lagon : px.X < px.Columns * 0.3f || k > 4 ? Blue : Night;
                    }
                    return px.Face == Face.Near ? px.Y == px.Rows / 2 ? new Paint(Cyan, true) : Blue : Night;
                };
                MerBloc(m, chain[i / 3], side * x0, side * (0.4f + (i + 1) * 0.23f), 0.45f - thick[i] * 0.45f, 0.45f + thick[i] * 0.55f, front[i], back[i], Aile);
            }
            // La traîne festonnée du manteau, cousue au bord arrière de chaque tronçon.
            for (var s = 0; s < 3; s++)
            {
                var from = s * 3;
                var outline = new List<Vector2>();
                for (var i = from; i < from + 3; i++) outline.Add(new(side * (0.4f + i * 0.23f), back[i] - 0.04f));
                outline.Add(new(side * (0.4f + (from + 3) * 0.23f), back[from + 2] - 0.04f));
                for (var i = from + 2; i >= from; i--)
                {
                    var x = 0.4f + i * 0.23f;
                    var deep = 0.34f - i * 0.018f;
                    outline.Add(new(side * (x + 0.23f), back[i] + deep * 0.45f));
                    outline.Add(new(side * (x + 0.15f), back[i] + deep));
                    outline.Add(new(side * x, back[i] + deep * 0.5f));
                }
                MerPlat(m, chain[s], 0.45f, [.. outline], (p, edge) =>
                {
                    if (edge < 0.035f) return new Paint(Gold, true);
                    var rib = MathF.Abs(MathF.IEEERemainder(MathF.Abs(p.X) - 0.4f, 0.23f));
                    return rib < 0.02f ? Violet : edge < 0.09f ? Rose : Cape;
                });
            }
        }

        // La longue queue et sa lanterne en pointe de flèche.
        Vector3[] tail = [At(0, 0.44f, 0.92f), At(0, 0.42f, 1.42f), At(0, 0.4f, 1.92f), At(0, 0.41f, 2.4f)];
        for (var i = 0; i < 3; i++)
        {
            var limb = Spine.TailJoint(i == 0 ? 0 : i + 2);
            m.Pivots[limb] = tail[i];
            var w = 0.18f - i * 0.04f;
            m.Beam(limb, tail[i] - At(0, 0, 0.04f), tail[i + 1] + At(0, 0, 0.03f), w, w, px => (int)(px.Along * 9) % 3 == 2 ? new Paint(Cyan, true) : (Paint)Blue);
        }
        MerBloc(m, Limb.Tail3, -0.07f, 0.07f, 0.34f, 0.48f, 2.36f, 2.52f, _ => new Paint(Gold, true));
        MerPlat(m, Limb.Tail3, 0.41f, [new(0, 2.38f), new(0.24f, 2.62f), new(0.06f, 2.58f), new(0, 2.82f), new(-0.06f, 2.58f), new(-0.24f, 2.62f)],
            (_, edge) => edge < 0.025f ? new Paint(Gold, true) : (Paint)Rose);

        MerAuSol(m);
        return new(Species.RaieManteau, "Raie-manteau",
            "Plane au large des récifs en déployant son manteau étoilé. On s'accroche à ses cornes pour traverser l'océan.", 1.4f, 4.5f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 5f, Anim.Marche or Anim.Vol => 2.8f, Anim.Sommeil => 0.8f, _ => 1.6f };
                var amp = anim switch { Anim.Fuite => 0.32f, Anim.Marche or Anim.Vol => 0.24f, Anim.Sommeil => 0.04f, _ => 0.13f };
                var (joint, side) = limb switch
                {
                    Limb.LegFL => (0, -1), Limb.KneeFL => (1, -1), Limb.PawFL => (2, -1),
                    Limb.LegFR => (0, 1), Limb.KneeFR => (1, 1), Limb.PawFR => (2, 1), _ => (-1, 0),
                };
                if (joint >= 0) return new LimbPose(0, 0, side * (MathF.Sin(f * rate - joint * 0.8f) * amp + (anim == Anim.Sommeil ? -0.06f : 0)));
                if (limb is Limb.Tail or Limb.Tail2 or Limb.Tail3)
                    return new LimbPose(MathF.Sin(f * rate - 1 - (int)limb % 3) * amp * 0.25f, MathF.Sin(f * 0.9f - (int)limb) * 0.06f);
                if (limb == Limb.Head) return new LimbPose(MathF.Sin(f * rate + 1) * 0.04f + (anim == Anim.Curieux ? 0.18f : 0), 0);
                return default(LimbPose);
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.05f + MathF.Sin(f * 1.2f) * 0.02f : 0.35f + MathF.Sin(f * (anim == Anim.Fuite ? 5 : 1.6f) + 1.8f) * 0.1f,
        };
    }

    // ---------- Pieuvre-peintre ----------

    private static CreatureModel PieuvrePeintreModel()
    {
        const int Coral = 0xF0644E, Deep = 0xB83A52, Peach = 0xFFA878, Cream = 0xFFE6C8, Ink = 0x2A1030,
            Turquoise = 0x2CE0D0, Yellow = 0xFFD830, Violet = 0x8A50F0, Blue = 0x3490FF, Pink = 0xFF4CB0, Green = 0x7CE04A,
            Beret = 0x2E3C9C, BeretDark = 0x1E2868;
        var m = new Model();
        int[] paints = [Turquoise, Yellow, Violet, Blue, Pink, Green];

        // La peau corail, éclaboussée de taches de peinture de toutes les couleurs.
        Func<Pixel, Paint> Peau(int salt) => px =>
        {
            int gx = px.X + (int)px.Face * 37, gy = px.Y;
            // De grandes éclaboussures aux bords irréguliers.
            var cell = Pelt.Grain(gx / 10, gy / 10, salt, 9);
            if (cell < 3)
            {
                float dx = gx % 10 - 4.5f, dy = gy % 10 - 4.5f;
                if (dx * dx + dy * dy < 7 + Pelt.Grain(gx, gy, salt + 1, 3) * 5) return paints[Pelt.Grain(gx / 10, gy / 10, salt + 2, 6)];
            }
            if (MerTache(px, salt + 3, 1, 60)) return paints[Pelt.Grain(px.X, px.Y, salt + 4, 6)];
            return MerTache(px, salt + 5, 3, 6) ? Peach : Coral;
        };

        m.Pivots[Limb.Body] = At(0, 0.6f, 0);
        MerBloc(m, Limb.Body, -0.46f, 0.46f, 0.55f, 1.34f, -0.34f, 0.52f, Peau(31));
        MerBloc(m, Limb.Body, -0.56f, 0.56f, 0.7f, 1.2f, -0.24f, 0.44f, Peau(37));
        MerBloc(m, Limb.Body, -0.36f, 0.36f, 0.44f, 1.52f, -0.24f, 0.46f, Peau(43));
        m.Beam(Limb.Body, At(0, 1.12f, 0.36f), At(0, 1.36f, 0.86f), 0.56f, 0.5f, Peau(47));
        // La bouche : un petit sourire et des joues roses.
        MerBloc(m, Limb.Body, -0.24f, 0.24f, 0.55f, 0.74f, -0.38f, -0.33f, px =>
            px.Face != Face.Near ? Peach
            : px.Y == 1 && px.X >= 5 && px.X <= px.Columns - 6 || px.Y == 2 && (px.X == 4 || px.X == px.Columns - 5) ? Ink
            : px.Y is 2 or 3 && (px.X < 3 || px.X > px.Columns - 4) ? Pink : Peach);

        // Les yeux, posés sur deux bosses, sous une paupière lourde de rêveuse.
        foreach (var side in (float[])[-1, 1])
        {
            MerBloc(m, Limb.Body, side * 0.13f, side * 0.4f, 0.79f, 1.06f, -0.45f, -0.3f, px =>
            {
                if (px.Face == Face.Near)
                {
                    int u = px.X - 2, v = px.Y - 1;
                    if (v == 5 && u is >= -1 and <= 4 || v == 4 && u is -1 or 4) return Ink;
                    if (u is >= 0 and <= 3 && v is >= 0 and <= 4)
                        return u == 1 && v == 3 ? new Paint(0xFFFFFF, true) : u is 1 or 2 && v is 1 or 2 ? Ink : v == 4 ? Deep : new Paint(Yellow, true);
                    return Peach;
                }
                return px.Face == Face.Top ? Deep : Coral;
            });
            MerBloc(m, Limb.Body, side * 0.11f, side * 0.42f, 1.055f, 1.12f, -0.49f, -0.3f, _ => Deep);
        }

        // Le béret, penché, avec son pompon d'or, et un pinceau coincé dedans.
        m.Beam(Limb.Body, At(-0.5f, 1.5f, 0.06f), At(0.16f, 1.66f, 0.06f), 0.7f, 0.11f, px => MerTache(px, 51, 2, 6) ? BeretDark : Beret);
        m.Beam(Limb.Body, At(-0.42f, 1.6f, 0.06f), At(0.04f, 1.71f, 0.06f), 0.5f, 0.1f, px => MerTache(px, 53, 2, 6) ? BeretDark : Beret);
        MerBloc(m, Limb.Body, -0.26f, -0.14f, 1.68f, 1.8f, 0f, 0.12f, _ => new Paint(Yellow, true));
        m.Beam(Limb.Body, At(0.18f, 1.46f, -0.2f), At(0.62f, 1.82f, -0.3f), 0.055f, 0.055f, px => px.Along > 0.82f ? Cream : (int)(px.Along * 12) % 4 == 0 ? Yellow : 0x8A5A3A);
        m.Flap(Limb.Body, At(0.6f, 1.805f, -0.295f), At(0.86f, 2.02f, -0.34f), At(-1, 1, 0), 0.19f,
            (t, _, edge) => t > 0.5f || edge < 0.02f ? new Paint(Turquoise, true) : (Paint)Cream);

        // Huit bras : chacun finit en pinceau trempé d'une couleur.
        void Bras(Limb[] limbs, Vector3[] points, int color, Vector3 across)
        {
            for (var i = 0; i < points.Length - 1; i++)
            {
                var limb = limbs[Math.Min(i, limbs.Length - 1)];
                if (i < limbs.Length) m.Pivots[limb] = points[i];
                var d = Vector3.Normalize(points[i + 1] - points[i]);
                var w = 0.25f - i * 0.055f;
                var last = i == points.Length - 2;
                var part = i;
                m.Beam(limb, points[i] - d * w * 0.3f, points[i + 1] + d * w * 0.3f, w, w, px =>
                {
                    // Dessous : des ventouses claires ; au bout, la peinture a déteint.
                    if (px.Face == Face.Bottom) return px.X % 4 is 1 or 2 && px.Y > 0 && px.Y < px.Rows - 1 ? Cream : Peach;
                    if (last && px.Along > 0.35f + Pelt.Grain(px.Y, (int)px.Face, 61, 4) * 0.08f) return new Paint(color, true);
                    if (px.Face is Face.Left or Face.Right && px.Y == 0) return px.X % 4 is 1 or 2 ? Cream : Peach;
                    if (px.Face == Face.Top && px.X % 7 == 3 && px.Y == px.Rows / 2) return new Paint(color, true);
                    return Peau(63 + part)(px);
                });
            }
            var end = points[^1];
            var dir = Vector3.Normalize(end - points[^2]);
            var tip = limbs[Math.Min(points.Length - 2, limbs.Length - 1)];
            m.Box(tip, end, At(0.11f, 0.11f, 0.11f), _ => Cream);
            m.Flap(tip, end, end + dir * 0.3f, across, 0.2f, (t, _, edge) => t > 0.3f || edge < 0.02f ? new Paint(color, true) : (Paint)Cream);
        }

        foreach (var side in (float[])[-1, 1])
        {
            var left = side < 0;
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            // Les deux bras de devant se lèvent comme pour peindre.
            Bras([left ? Limb.ArmL : Limb.ArmR], [P(0.24f, 0.6f, -0.22f), P(0.52f, 0.28f, -0.66f), P(0.7f, 0.34f, -1.02f), P(0.66f, 0.72f, -1.14f)],
                left ? Turquoise : Pink, Vector3.UnitX);
            Bras([left ? Limb.WingL : Limb.WingR], [P(0.34f, 0.62f, 0.08f), P(0.8f, 0.3f, 0f), P(1.18f, 0.14f, -0.2f), P(1.46f, 0.36f, -0.34f)],
                left ? Yellow : Violet, Vector3.UnitZ);
            Bras(left ? [Limb.LegFL, Limb.KneeFL, Limb.PawFL] : [Limb.LegFR, Limb.KneeFR, Limb.PawFR],
                [P(0.3f, 0.58f, 0.28f), P(0.66f, 0.2f, 0.52f), P(1.04f, 0.1f, 0.56f), P(1.24f, 0.3f, 0.34f)], left ? Blue : Green, Vector3.UnitZ);
            Bras(left ? [Limb.LegBL, Limb.KneeBL, Limb.PawBL] : [Limb.LegBR, Limb.KneeBR, Limb.PawBR],
                [P(0.16f, 0.58f, 0.36f), P(0.34f, 0.2f, 0.82f), P(0.4f, 0.1f, 1.24f), P(0.66f, 0.3f, 1.38f)], left ? Pink : Turquoise, Vector3.UnitX);
        }

        MerAuSol(m);
        return new(Species.PieuvrePeintre, "Pieuvre-peintre",
            "Décore les rochers des hauts-fonds. Apporte-lui des coquillages : elle offre des teintures.", 0.5f, 3f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 7f, Anim.Marche or Anim.Vol => 4f, Anim.Sommeil => 0.8f, _ => 1.8f };
                var amp = anim == Anim.Sommeil ? 0.03f : anim == Anim.Repos ? 0.09f : 0.18f;
                var (arm, joint) = limb switch
                {
                    Limb.ArmL => (0, 0), Limb.ArmR => (1, 0), Limb.WingL => (2, 0), Limb.WingR => (3, 0),
                    >= Limb.LegFL and <= Limb.LegBR => (4 + (limb - Limb.LegFL), 0),
                    >= Limb.KneeFL and <= Limb.KneeBR => (4 + (limb - Limb.KneeFL), 1),
                    >= Limb.PawFL and <= Limb.PawBR => (4 + (limb - Limb.PawFL), 2),
                    _ => (-1, 0),
                };
                if (arm < 0) return default(LimbPose);
                var wave = MathF.Sin(f * rate - arm * 1.7f - joint * 1.2f);
                var side = arm % 2 == 0 ? -1 : 1;
                // En fuite, les bras se rassemblent derrière et poussent l'eau.
                if (anim == Anim.Fuite)
                {
                    var trail = arm < 2 ? -0.5f : arm < 4 ? 0 : 0.15f;
                    return new LimbPose(trail * (joint == 0 ? 1 : 0) + wave * 0.12f, (arm < 4 ? side * 0.5f : -side * 0.15f) * (joint == 0 ? 1 : 0.3f));
                }
                // Les bras de devant donnent de petits coups de pinceau.
                if (arm < 2 && anim is Anim.Repos or Anim.Curieux)
                    return new LimbPose(MathF.Sin(f * 3 + arm * 3) * 0.14f, MathF.Sin(f * 1.9f + arm) * 0.18f);
                return new LimbPose(arm < 2 ? wave * amp : wave * amp * 0.4f, wave * amp * 0.5f, side * wave * amp * (joint == 0 ? 0.35f : 0.8f));
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.012f + MathF.Sin(f * 1.2f) * 0.012f
                : anim is Anim.Fuite or Anim.Vol ? 0.4f + MathF.Sin(f * 7) * 0.12f : MathF.Abs(MathF.Sin(f * (anim == Anim.Marche ? 4 : 1.6f))) * 0.05f,
        };
    }

    // ---------- Murène-ruban ----------

    private static CreatureModel MureneRubanModel()
    {
        const int Blue = 0x1C62F0, Deep = 0x12308C, Light = 0x3CA0FF, Yellow = 0xFFD626, Amber = 0xF59A1C,
            Magenta = 0xFF48C0, Ink = 0x0C0E2C, Mouth = 0xA01C58, Tooth = 0xFFF8E8, Cyan = 0x70FFF0;
        var m = new Model();

        // Le ruban : bleu électrique, chevrons sombres, une ligne de perles et le ventre d'or.
        Func<Pixel, Paint> Peau(int k) => px =>
        {
            if (px.Face == Face.Bottom) return Amber;
            if (px.Face == Face.Top) return Yellow;
            var gx = px.X + k * 13;
            var mid = px.Rows / 2;
            if (px.Y < px.Rows / 5) return Yellow;
            if (px.Y == mid && gx % 6 < 2) return new Paint(Magenta, true);
            if ((gx + Math.Abs(px.Y - mid)) % 9 < 3) return Deep;
            return Pelt.Grain(gx / 2, px.Y / 2, 71, 7) == 0 ? Light : Blue;
        };

        Vector3[] spine =
        [
            At(0, 0.98f, -1.92f), At(0, 0.68f, -1.6f), At(0.08f, 0.42f, -1.22f), At(0.22f, 0.34f, -0.78f), At(0.18f, 0.34f, -0.32f),
            At(-0.08f, 0.34f, 0.12f), At(-0.24f, 0.34f, 0.56f), At(-0.16f, 0.36f, 1f), At(0.1f, 0.38f, 1.4f), At(0.22f, 0.44f, 1.8f),
            At(0.1f, 0.54f, 2.16f), At(-0.08f, 0.64f, 2.46f),
        ];
        float[] high = [0.4f, 0.42f, 0.44f, 0.43f, 0.41f, 0.38f, 0.34f, 0.3f, 0.25f, 0.2f, 0.15f];
        Limb[] limbs = [Limb.Body, Limb.Body, Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4, Limb.Tail5, Limb.Tail6, Limb.Tail7, Limb.Tail8, Limb.Tail9];
        m.Pivots[Limb.Body] = At(0, 0.5f, -1.4f);
        for (var i = 0; i < limbs.Length; i++)
        {
            var limb = limbs[i];
            Vector3 a = spine[i], b = spine[i + 1];
            if (i >= 2) m.Pivots[limb] = a;
            var d = Vector3.Normalize(b - a);
            var h = high[i];
            m.Beam(limb, a - d * 0.07f, b + d * 0.07f, h * 0.48f, h, Peau(i));

            // Le voile du dos, festonné, et celui du ventre, plus petit.
            var length = (b - a).Length();
            var flat = Vector3.Normalize(new Vector3(d.X, 0, d.Z));
            var run = new Vector2(length * MathF.Sqrt(d.X * d.X + d.Z * d.Z), d.Y * length).X;
            var up = d.Y * length;
            var tall = 0.12f + h * 0.42f;
            m.Sheet(limb, a, flat, Vector3.UnitY,
                [new(-0.02f, h * 0.3f), new(run * 0.2f, h * 0.5f + tall), new(run * 0.45f, h * 0.5f + up * 0.45f + tall * 0.6f),
                 new(run * 0.78f, h * 0.5f + up * 0.78f + tall * 1.12f), new(run + 0.06f, h * 0.5f + up + tall * 0.55f), new(run + 0.03f, up + h * 0.3f)],
                (p, edge) => edge < 0.03f ? new Paint(Yellow, true) : (int)MathF.Floor((p.X + i) * 14) % 3 == 0 ? Magenta : Deep);
            if (i is >= 1 and <= 9)
                m.Sheet(limb, a, flat, Vector3.UnitY,
                    [new(0, -h * 0.3f), new(run * 0.6f, -h * 0.5f + up * 0.6f - tall * 0.45f), new(run, up - h * 0.3f)],
                    (_, edge) => edge < 0.022f ? Yellow : Amber);
        }
        // La queue s'épanouit en éventail.
        m.Sheet(Limb.Tail9, spine[^1], Vector3.Normalize(At(-0.45f, 0, 1)), Vector3.UnitY,
            [new(-0.08f, 0.05f), new(0.2f, 0.34f), new(0.44f, 0.4f), new(0.34f, 0.18f), new(0.58f, 0.04f), new(0.36f, -0.08f), new(0.42f, -0.28f), new(0.16f, -0.2f), new(-0.08f, -0.05f)],
            (p, edge) => edge < 0.03f ? new Paint(Yellow, true) : MathF.Abs(MathF.IEEERemainder(MathF.Atan2(p.Y, p.X + 0.1f), 0.4f)) < 0.07f ? new Paint(Magenta, true) : (Paint)Blue);

        // La tête : un long museau d'or, la gueule ouverte et deux plumeaux au nez.
        m.Pivots[Limb.Head] = spine[0];
        MerBloc(m, Limb.Head, -0.16f, 0.16f, 0.88f, 1.22f, -2.28f, -1.86f, px =>
        {
            if (MerOeil(px, 2, 5, Cyan, Ink) is { } eye) return eye;
            if (px.Face == Face.Top) return px.Y is 0 || px.Y == px.Rows - 1 ? Yellow : Blue;
            if (px.Face == Face.Bottom) return Mouth;
            if (px.Face == Face.Near) return Blue;
            if (px.Y < 3) return Yellow;
            if (px.X > 8 && px.X % 3 == 0 && px.Y is > 3 and < 8) return Ink;
            return px.X > 8 && px.Y == 9 ? new Paint(Magenta, true) : (Paint)Blue;
        });
        MerBloc(m, Limb.Head, -0.11f, 0.11f, 0.96f, 1.13f, -2.6f, -2.25f, px =>
            px.Face == Face.Bottom ? Mouth : px.Face is Face.Left or Face.Right && px.Y <= 1 ? Amber : px.Face == Face.Top && px.Y == px.Rows / 2 ? Blue : Yellow);
        MerBloc(m, Limb.Head, -0.08f, 0.08f, 1f, 1.11f, -2.72f, -2.56f, _ => Yellow);
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var z in (float[])[-2.6f, -2.48f, -2.36f])
                m.Beam(Limb.Head, At(side * 0.075f, 0.98f, z), At(side * 0.085f, 0.89f, z + 0.015f), 0.032f, 0.032f, _ => Tooth);
            m.Flap(Limb.Head, At(side * 0.05f, 1.09f, -2.68f), At(side * 0.22f, 1.3f, -2.84f), At(side, 0, 0.6f), 0.14f,
                (t, _, edge) => edge < 0.018f || t > 0.7f ? new Paint(Yellow, true) : (Paint)Amber);
            m.Flap(Limb.Head, At(side * 0.14f, 1.14f, -1.96f), At(side * 0.4f, 1.36f, -1.58f), At(0, 1, 0), 0.22f,
                (t, s, edge) => edge < 0.025f ? new Paint(Yellow, true) : MathF.Abs(s) < 0.02f ? Yellow : Magenta);
        }
        // La mâchoire du bas, entrouverte, et sa barbiche.
        m.Pivots[Limb.Neck2] = At(0, 0.9f, -2.1f);
        m.Beam(Limb.Neck2, At(0, 0.9f, -2.04f), At(0, 0.78f, -2.62f), 0.19f, 0.1f, px => px.Face == Face.Top ? Mouth : Yellow);
        foreach (var side in (float[])[-1, 1])
            foreach (var t in (float[])[0.6f, 0.82f, 0.98f])
            {
                var at = Vector3.Lerp(At(side * 0.07f, 0.92f, -2.04f), At(side * 0.07f, 0.8f, -2.62f), t);
                m.Beam(Limb.Neck2, at, at + At(0, 0.11f, 0), 0.03f, 0.03f, _ => Tooth);
            }
        m.Beam(Limb.Neck2, At(0, 0.79f, -2.56f), At(0, 0.6f, -2.64f), 0.04f, 0.04f, _ => new Paint(Yellow, true));

        MerAuSol(m);
        return new(Species.MureneRuban, "Murène-ruban",
            "Ondule hors des crevasses des récifs. Vive et curieuse, elle indique les grottes sous-marines.", 1.2f, 4f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 9f, Anim.Marche or Anim.Vol => 4.5f, Anim.Sommeil => 0.8f, _ => 1.8f };
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
                if (k >= 0)
                {
                    // Endormie, elle s'enroule sur elle-même.
                    if (anim == Anim.Sommeil) return new LimbPose(0, 0.4f + MathF.Sin(f * 1.2f - k) * 0.015f);
                    var amp = anim == Anim.Fuite ? 0.22f : anim is Anim.Marche or Anim.Vol ? 0.16f : 0.08f;
                    return new LimbPose(0, MathF.Sin(f * rate - k * 0.85f) * amp);
                }
                if (limb == Limb.Head)
                    return new LimbPose(anim == Anim.Curieux ? 0.15f + MathF.Sin(f * 2) * 0.1f : anim == Anim.Sommeil ? -0.12f : 0, MathF.Sin(f * rate + 1) * 0.1f);
                if (limb == Limb.Neck2) return new LimbPose(anim == Anim.Sommeil ? 0.2f : -MathF.Max(0, MathF.Sin(f * 2.2f)) * 0.22f, 0);
                return default(LimbPose);
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0 : 0.15f + MathF.Sin(f * 1.7f) * 0.06f,
        };
    }

    // ---------- Tortue marine ----------

    private static CreatureModel TortueMarineModel()
    {
        const int Jade = 0x1FA878, Emerald = 0x0E6A5C, Mint = 0x66DCA8, Gold = 0xF4C446, Rim = 0xF07848, Cream = 0xFBEFC4,
            Skin = 0x5CB8D0, Spot = 0x2A6C9C, Pearl = 0xC8FFF4, Ink = 0x0A1830, Beak = 0xD8C078;
        var m = new Model();

        // La carapace : des écailles à six pans, cernées d'or, au cœur de nacre.
        Func<Pixel, Paint> Ecaille(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 8 == 0 || px.Y % 8 == 0 ? Gold : Cream;
            if (px.Face is not Face.Top) return px.Y == 0 ? Rim : px.X % 9 == 0 ? Gold : Pelt.Grain(px.X / 3, px.Y / 2, salt, 4) == 0 ? Jade : Emerald;
            var col = px.X / 11;
            int u = px.X % 11, v = (px.Y + col % 2 * 5) % 11;
            var corner = Math.Min(u, 10 - u) + Math.Min(v, 10 - v);
            if (u == 0 || v == 0 || corner < 3) return Gold;
            int du = Math.Abs(u - 5), dv = Math.Abs(v - 5);
            if (du + dv == 0) return new Paint(Pearl, true);
            if (du + dv <= 2) return Mint;
            return du + dv <= 4 ? Jade : Emerald;
        };
        Func<Pixel, Paint> Peau(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return Cream;
            int gx = px.X + (int)px.Face * 29, row = px.Y / 4;
            // Des écailles en mosaïque : des plaques sombres séparées de clair.
            if ((gx + row % 2 * 2) % 5 == 0 || px.Y % 4 == 0) return Skin;
            return Pelt.Grain((gx + row % 2 * 2) / 5, row, salt, 4) == 0 ? Skin : Spot;
        };

        m.Pivots[Limb.Body] = At(0, 0.5f, 0);
        MerBloc(m, Limb.Body, -0.6f, 0.6f, 0.24f, 0.45f, -0.62f, 0.66f, px => px.Face is Face.Bottom or Face.Left or Face.Right or Face.Near or Face.Far ? px.X % 8 == 0 ? Gold : Cream : Cream);
        // Le bourrelet de corail, puis la coque en goutte, étage par étage.
        Func<Pixel, Paint> Bord = px => px.Face == Face.Top ? (px.X % 7 == 0 ? Gold : Emerald) : px.Face == Face.Bottom ? Cream : px.X % 7 is 3 ? new Paint(Pearl, true) : (Paint)Rim;
        MerBloc(m, Limb.Body, -0.8f, 0.8f, 0.43f, 0.54f, -0.56f, 0.4f, Bord);
        MerBloc(m, Limb.Body, -0.66f, 0.66f, 0.425f, 0.545f, -0.8f, 0.72f, Bord);
        MerBloc(m, Limb.Body, -0.4f, 0.4f, 0.415f, 0.535f, 0.7f, 1.04f, Bord);
        MerBloc(m, Limb.Body, -0.16f, 0.16f, 0.43f, 0.52f, 1.02f, 1.22f, Bord);
        MerBloc(m, Limb.Body, -0.66f, 0.66f, 0.52f, 0.72f, -0.62f, 0.52f, Ecaille(81));
        MerBloc(m, Limb.Body, -0.5f, 0.5f, 0.53f, 0.7f, -0.74f, 0.82f, Ecaille(83));
        MerBloc(m, Limb.Body, -0.46f, 0.46f, 0.7f, 0.87f, -0.52f, 0.44f, Ecaille(85));
        MerBloc(m, Limb.Body, -0.26f, 0.26f, 0.85f, 0.97f, -0.36f, 0.26f, Ecaille(87));
        // Une arête de perles et de petits coraux lumineux.
        foreach (var (z, y, h) in ((float, float, float)[])[(-0.3f, 0.95f, 0.12f), (-0.02f, 0.95f, 0.17f), (0.34f, 0.85f, 0.13f), (0.64f, 0.68f, 0.1f)])
        {
            m.Beam(Limb.Body, At(0, y, z - 0.03f), At(0, y + h * 0.7f, z + 0.1f), 0.13f, 0.17f, px => px.Along > 0.6f ? Mint : Jade);
            m.Beam(Limb.Body, At(0, y + h * 0.55f, z + 0.07f), At(0, y + h, z + 0.19f), 0.07f, 0.09f, _ => new Paint(Pearl, true));
        }

        // La tête au bec crochu.
        m.Pivots[Limb.Head] = At(0, 0.46f, -0.7f);
        m.Beam(Limb.Head, At(0, 0.44f, -0.64f), At(0, 0.55f, -1.02f), 0.3f, 0.26f, Peau(91));
        MerBloc(m, Limb.Head, -0.22f, 0.22f, 0.45f, 0.78f, -1.34f, -0.95f, px =>
        {
            if (MerOeil(px, 3, 4, Gold, Ink) is { } eye) return eye;
            if (px.Face == Face.Bottom) return Cream;
            if (px.Face is Face.Left or Face.Right && px.Y < 3) return Cream;
            if (px.Face == Face.Top && px.Y == px.Rows / 2 && px.X is 2 or 3) return new Paint(Pearl, true);
            return Peau(93)(px);
        });
        MerBloc(m, Limb.Head, -0.13f, 0.13f, 0.48f, 0.66f, -1.5f, -1.32f, px => px.Face == Face.Bottom || px.Y == 0 ? 0xA88848 : px.Face == Face.Top && px.Y is 2 or 5 && px.X == 1 ? Ink : Beak);
        MerBloc(m, Limb.Head, -0.07f, 0.07f, 0.42f, 0.56f, -1.56f, -1.46f, _ => Beak);

        m.Pivots[Limb.Tail] = At(0, 0.42f, 0.95f);
        m.Beam(Limb.Tail, At(0, 0.36f, 0.6f), At(0, 0.38f, 1.34f), 0.15f, 0.11f, Peau(95));

        // Les longues nageoires : épaisses à l'épaule, fines au bout, ourlées de corail.
        foreach (var side in (float[])[-1, 1])
        {
            var left = side < 0;
            Limb arm = left ? Limb.LegFL : Limb.LegFR, hand = left ? Limb.KneeFL : Limb.KneeFR, rear = left ? Limb.LegBL : Limb.LegBR;
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            m.Pivots[arm] = P(0.55f, 0.4f, -0.42f);
            m.Pivots[hand] = P(1.14f, 0.32f, -0.28f);
            m.Beam(arm, P(0.45f, 0.4f, -0.46f), P(1.18f, 0.32f, -0.26f), 0.46f, 0.17f, Peau(97));
            m.Beam(hand, P(1.08f, 0.32f, -0.3f), P(1.56f, 0.24f, 0.02f), 0.34f, 0.11f, Peau(99));
            m.Beam(hand, P(1.48f, 0.245f, -0.03f), P(1.84f, 0.2f, 0.34f), 0.2f, 0.07f, Peau(101));
            MerPlat(m, arm, 0.36f, [new(side * 0.55f, -0.28f), new(side * 1.12f, -0.1f), new(side * 1.0f, 0.12f), new(side * 0.8f, 0.06f), new(side * 0.62f, 0.14f)],
                (_, edge) => edge < 0.035f ? Rim : Skin);
            MerPlat(m, hand, 0.29f, [new(side * 1.06f, -0.16f), new(side * 1.6f, 0f), new(side * 1.9f, 0.5f), new(side * 1.6f, 0.34f), new(side * 1.52f, 0.42f), new(side * 1.32f, 0.2f), new(side * 1.2f, 0.26f), new(side * 1.04f, 0.02f)],
                (_, edge) => edge < 0.035f ? Rim : edge < 0.07f ? Gold : Skin);
            m.Pivots[rear] = P(0.42f, 0.36f, 0.62f);
            m.Beam(rear, P(0.34f, 0.36f, 0.56f), P(0.78f, 0.3f, 1.02f), 0.3f, 0.11f, Peau(103));
            MerPlat(m, rear, 0.32f, [new(side * 0.62f, 0.72f), new(side * 0.96f, 1.0f), new(side * 0.98f, 1.3f), new(side * 0.78f, 1.16f), new(side * 0.6f, 1.2f), new(side * 0.54f, 0.9f)],
                (_, edge) => edge < 0.035f ? Rim : Skin);
        }

        MerAuSol(m);
        return new(Species.TortueMarine, "Tortue marine",
            "Broute les prairies sous-marines. Nage à côté d'elle : ses écailles tombées donnent de la nacre.", 0.9f, 2.6f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 5.5f, Anim.Marche or Anim.Vol => 2.8f, Anim.Sommeil => 0.8f, _ => 1.4f };
                var amp = anim switch { Anim.Sommeil => 0.03f, Anim.Repos or Anim.Curieux => 0.16f, Anim.Fuite => 0.55f, _ => 0.4f };
                var beat = MathF.Sin(f * rate);
                var tired = anim == Anim.Sommeil ? 1f : 0;
                return limb switch
                {
                    Limb.LegFL => new LimbPose(0, -beat * amp * 0.4f + tired * 0.55f, -beat * amp),
                    Limb.LegFR => new LimbPose(0, beat * amp * 0.4f - tired * 0.55f, beat * amp),
                    Limb.KneeFL => new LimbPose(0, tired * 0.4f, -MathF.Sin(f * rate - 0.9f) * amp * 0.6f),
                    Limb.KneeFR => new LimbPose(0, -tired * 0.4f, MathF.Sin(f * rate - 0.9f) * amp * 0.6f),
                    Limb.LegBL => new LimbPose(0, MathF.Sin(f * rate + 2) * amp * 0.5f, 0),
                    Limb.LegBR => new LimbPose(0, -MathF.Sin(f * rate + 2) * amp * 0.5f, 0),
                    Limb.Head => new LimbPose(anim == Anim.Sommeil ? -0.2f : anim == Anim.Curieux ? 0.2f + MathF.Sin(f * 2) * 0.1f : MathF.Sin(f * rate + 1) * 0.05f, anim == Anim.Repos ? MathF.Sin(f * 0.6f) * 0.25f : 0),
                    Limb.Tail => new LimbPose(0, MathF.Sin(f * rate) * 0.15f),
                    _ => default,
                };
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.02f + MathF.Sin(f * 1.2f) * 0.012f : 0.18f + MathF.Sin(f * (anim == Anim.Fuite ? 5.5f : 1.8f) + 2) * 0.07f,
        };
    }

    // ---------- Dauphin-comète ----------

    private static CreatureModel DauphinCometeModel()
    {
        const int Night = 0x2A3E9E, Back = 0x3860D0, Side = 0x62A0FA, Sky = 0xA8DCFF, Belly = 0xFFFFFF, Shade = 0xE4F0FF,
            Gold = 0xFFD24C, Orange = 0xFF8A34, Rose = 0xFF6CA8, White = 0xFFF8D8, Ink = 0x0C1030, Cyan = 0x64F4F0;
        var m = new Model();

        // La peau, continue d'un tronçon à l'autre : dos de nuit, flancs dégradés en pointillé,
        // ventre nacré qui remonte en vague, ruban d'or et poussière d'étoiles. from, to : place (0 à 1) sur le corps.
        Func<Pixel, Paint> Peau(float from, float to, int salt) => px =>
        {
            var t = float.Lerp(from, to, px.Along);
            var check = (px.X + px.Y) % 2 == 0;
            if (px.Face == Face.Bottom) return MerTache(px, salt, 2, 9) ? Shade : Belly;
            if (px.Face == Face.Top)
            {
                if (MerTache(px, salt + 1, 1, 40)) return new Paint(MerTache(px, salt + 2, 1, 2) ? Cyan : White, true);
                return MerTache(px, salt + 3, 2, 5) ? Back : Night;
            }
            if (px.Face is Face.Near or Face.Far) return px.Y < px.Rows / 4 ? Belly : Side;
            var y = (px.Y + 0.5f) / px.Rows;
            var belly = 0.36f + MathF.Sin(t * 8.5f) * 0.05f - t * 0.1f;
            if (y < belly) return new Paint(y < 0.12f ? 0xC4D8FF : 0xE4F0FF, true);
            if (y < belly + 0.08f) return Sky;
            // Le ruban de comète, qui monte et s'élargit vers la queue.
            var line = 0.52f + t * 0.12f + MathF.Sin(t * 7) * 0.05f;
            var wide = 0.05f + t * 0.09f;
            if (y > line && y < line + wide) return new Paint(t < 0.3f ? White : t < 0.6f ? Gold : t < 0.85f ? Orange : Rose, true);
            if (y > line - 0.09f && y <= line && (px.X * 3 + px.Y * 5) % 11 == 0) return new Paint(Gold, true);
            if (MerTache(px, salt + 4, 1, 34) && y > belly + 0.12f) return new Paint(White, true);
            if (y > 0.84f) return Night;
            if (y > 0.76f) return check ? Night : Back;
            if (y > line + wide) return Back;
            return Side;
        };

        // Un tronçon penché, à section arrondie : un cœur haut et étroit, des flancs larges et plus bas.
        void Troncon(Limb limb, Vector3 a, Vector3 b, float width, float height, float t0, float t1, int salt)
        {
            var d = Vector3.Normalize(b - a);
            m.Beam(limb, a, b, width * 0.72f, height, Peau(t0, t1, salt));
            m.Beam(limb, a + d * 0.035f, b - d * 0.035f, width, height * 0.86f, Peau(t0, t1, salt + 7));
        }

        m.Pivots[Limb.Body] = At(0, 0.9f, 0);
        m.Pivots[Limb.Head] = At(0, 0.86f, -0.66f);
        m.Pivots[Limb.Tail] = At(0, 0.9f, 0.34f);
        m.Pivots[Limb.Tail2] = At(0, 0.74f, 0.9f);
        // Le dos arqué : on monte jusqu'à l'aileron, puis on redescend en s'affinant.
        Troncon(Limb.Body, At(0, 0.84f, -0.74f), At(0, 0.93f, -0.28f), 0.6f, 0.76f, 0.14f, 0.34f, 111);
        Troncon(Limb.Body, At(0, 0.935f, -0.36f), At(0, 0.91f, 0.14f), 0.66f, 0.84f, 0.3f, 0.5f, 113);
        Troncon(Limb.Body, At(0, 0.92f, 0.04f), At(0, 0.86f, 0.46f), 0.55f, 0.7f, 0.46f, 0.62f, 115);
        Troncon(Limb.Tail, At(0, 0.89f, 0.34f), At(0, 0.74f, 0.94f), 0.4f, 0.52f, 0.58f, 0.82f, 117);
        Troncon(Limb.Tail2, At(0, 0.76f, 0.86f), At(0, 0.63f, 1.34f), 0.24f, 0.31f, 0.8f, 0.95f, 119);
        m.Beam(Limb.Tail2, At(0, 0.65f, 1.26f), At(0, 0.61f, 1.6f), 0.12f, 0.13f, Peau(0.93f, 1f, 121));

        // La tête : un front bombé, un petit œil vif et un rostre fin qui sourit.
        Func<Pixel, Paint> Tete = px =>
        {
            if (MerOeil(px, 5, 8, Cyan, Ink) is { } eye) return eye;
            // Trois ouïes de lumière derrière la joue.
            if (px.Face is Face.Left or Face.Right && px.X is 11 or 13 && px.Y is >= 6 and <= 10) return new Paint(Sky, true);
            return Peau(0.04f, 0.16f, 123)(px);
        };
        m.Beam(Limb.Head, At(0, 0.76f, -1.12f), At(0, 0.85f, -0.66f), 0.5f, 0.64f, Tete);
        m.Beam(Limb.Head, At(0, 0.75f, -1.08f), At(0, 0.84f, -0.7f), 0.56f, 0.5f, Tete);
        Func<Pixel, Paint> Front = px =>
        {
            if (px.Face == Face.Top)
            {
                var du = (int)MathF.Abs(px.Y - (px.Rows - 1) / 2f);
                var dv = Math.Abs(px.X - px.Columns / 2);
                // L'étoile du front.
                if (du + dv <= 1 || du == 0 && dv <= 5 || dv == 0 && du <= 4) return new Paint(du + dv <= 1 ? White : Gold, true);
                return Back;
            }
            return Side;
        };
        m.Beam(Limb.Head, At(0, 0.84f, -1.21f), At(0, 1.15f, -0.86f), 0.38f, 0.2f, Front);
        m.Beam(Limb.Head, At(0, 1.14f, -0.92f), At(0, 1.18f, -0.58f), 0.33f, 0.14f, px => px.Face == Face.Top ? Night : Back);
        m.Beam(Limb.Head, At(0, 0.73f, -1.06f), At(0, 0.67f, -1.48f), 0.2f, 0.11f, px =>
            px.Face == Face.Bottom ? Shade : px.Face is Face.Left or Face.Right && px.Y == 0 ? Ink : px.Face == Face.Top ? Back : Side);
        m.Beam(Limb.Head, At(0, 0.675f, -1.44f), At(0, 0.655f, -1.7f), 0.12f, 0.075f, px => px.Face == Face.Bottom ? Shade : px.Face == Face.Top ? Side : Sky);
        m.Beam(Limb.Head, At(0, 0.64f, -1.02f), At(0, 0.6f, -1.56f), 0.16f, 0.07f, px => px.Face == Face.Top ? Ink : Belly);

        // L'aileron : épais à la base, puis une voile en faucille.
        Func<Vector2, float, Paint> Aileron = (p, edge) =>
            edge < 0.03f ? new Paint(Gold, true) : p.X > 0.36f ? new Paint(Orange, true) : p.Y > 1.58f ? Sky : p.Y > 1.42f ? Side : Back;
        m.Beam(Limb.Body, At(0, 1.24f, -0.2f), At(0, 1.5f, 0.08f), 0.11f, 0.28f, px => px.Face == Face.Top ? Night : Back);
        MerDebout(m, Limb.Body, 0, [new(-0.42f, 1.27f), new(-0.1f, 1.62f), new(0.24f, 1.86f), new(0.66f, 1.94f), new(0.42f, 1.77f), new(0.3f, 1.57f), new(0.3f, 1.25f)], Aileron);

        // Les nageoires de côté, épaisses à l'épaule, effilées en faucille.
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            m.Pivots[limb] = P(0.26f, 0.7f, -0.46f);
            m.Beam(limb, P(0.22f, 0.72f, -0.52f), P(0.58f, 0.48f, -0.3f), 0.28f, 0.13f, px => px.Face == Face.Bottom ? Belly : Back);
            var out_ = Vector3.Normalize(P(0.62f, -0.4f, 0.5f));
            var rear = At(0, 0, 1) - out_ * out_.Z;
            m.Sheet(limb, P(0.32f, 0.65f, -0.44f), out_, Vector3.Normalize(rear),
                [new(0, -0.15f), new(0.28f, -0.17f), new(0.54f, -0.08f), new(0.78f, 0.22f), new(0.5f, 0.1f), new(0.28f, 0.15f), new(0, 0.13f)],
                (p, edge) => edge < 0.028f ? new Paint(p.X > 0.4f ? Gold : Sky, true) : p.X > 0.5f ? Side : Back);
        }

        // La caudale, à plat : deux lobes en croissant, et de longues traînes finies par des étoiles.
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Tail2, At(side * 0.02f, 0.62f, 1.44f), At(side * 0.34f, 0.62f - side * 0.002f, 1.7f), 0.2f, 0.075f + side * 0.004f, px => px.Face == Face.Bottom ? Sky : Back);
            MerPlat(m, Limb.Tail2, 0.62f, [new(0, 1.48f), new(side * 0.26f, 1.52f), new(side * 0.6f, 1.74f), new(side * 0.78f, 2.08f), new(side * 0.46f, 1.9f), new(side * 0.2f, 1.82f), new(0, 1.7f)],
                (p, edge) => edge < 0.028f ? new Paint(Gold, true) : p.Y > 1.86f ? Sky : MathF.Abs(MathF.IEEERemainder(MathF.Abs(p.X) - p.Y * 0.8f, 0.16f)) < 0.02f ? Sky : Side);
            MerPlat(m, Limb.Tail2, 0.62f, [new(side * 0.66f, 1.92f), new(side * 0.8f, 2.34f), new(side * 0.76f, 2.62f), new(side * 0.84f, 2.72f), new(side * 0.98f, 2.76f), new(side * 0.84f, 2.82f), new(side * 0.79f, 2.98f), new(side * 0.74f, 2.82f), new(side * 0.6f, 2.76f), new(side * 0.72f, 2.7f), new(side * 0.67f, 2.36f), new(side * 0.52f, 1.9f)],
                (p, _) => new Paint(p.Y > 2.6f ? White : p.Y > 2.3f ? Orange : Gold, true));
        }
        // La traîne du milieu, qui ondoie.
        MerDebout(m, Limb.Tail2, 0, [new(1.5f, 0.66f), new(1.9f, 0.8f), new(2.3f, 0.74f), new(2.74f, 0.9f), new(2.82f, 1.06f), new(2.9f, 0.92f), new(3.08f, 0.86f), new(2.9f, 0.8f), new(2.84f, 0.66f), new(2.76f, 0.8f), new(2.32f, 0.64f), new(1.92f, 0.68f), new(1.54f, 0.56f)],
            (p, edge) => new Paint(p.X > 2.6f ? White : edge < 0.025f ? Gold : p.X > 2.1f ? Rose : Orange, true));

        // La crinière de comète : deux rangs de mèches de lumière, écartés l'un de l'autre.
        foreach (var side in (float[])[-1, 1])
        {
            var up = Vector3.Normalize(At(side * 0.55f, 1, 0));
            void Meche(Limb limb, float z, float y, float reach, float rise)
            {
                m.Sheet(limb, At(side * 0.09f, y, z), Vector3.UnitZ, up,
                    [new(-0.05f, -0.07f), new(reach * 0.45f, rise * 0.75f), new(reach, rise), new(reach * 0.7f, rise * 0.55f), new(reach * 0.92f, rise * 0.32f), new(reach * 0.5f, rise * 0.22f), new(0.2f, -0.06f)],
                    (p, edge) => new Paint(p.X > reach * 0.68f ? (side < 0 ? Rose : Orange) : edge < 0.025f ? White : p.X > reach * 0.36f ? Gold : Cyan, true));
            }
            Meche(Limb.Head, -0.8f, 1.17f, 0.5f, 0.24f);
            Meche(Limb.Body, -0.52f, 1.27f, 0.54f, 0.3f);
            Meche(Limb.Body, -0.18f, 1.32f, 0.62f, 0.26f);
            Meche(Limb.Body, 0.16f, 1.25f, 0.6f, 0.22f);
            Meche(Limb.Tail, 0.48f, 1.07f, 0.56f, 0.2f);
        }

        MerAuSol(m);
        return new(Species.DauphinComete, "Dauphin-comète",
            "Bondit au-dessus des vagues en laissant une traînée d'étoiles. Il guide les barques vers les îles.", 2f, 7f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 11f, Anim.Marche or Anim.Vol => 6f, Anim.Sommeil => 0.9f, _ => 2.2f };
                var amp = anim switch { Anim.Sommeil => 0.03f, Anim.Repos or Anim.Curieux => 0.09f, Anim.Fuite => 0.26f, _ => 0.18f };
                return limb switch
                {
                    Limb.Tail => new LimbPose(MathF.Sin(f * rate) * amp, 0),
                    Limb.Tail2 => new LimbPose(MathF.Sin(f * rate - 1) * amp * 1.3f, 0),
                    Limb.Head => new LimbPose(MathF.Sin(f * rate + 1.5f) * amp * 0.2f + (anim == Anim.Curieux ? 0.14f : 0), anim == Anim.Curieux ? MathF.Sin(f * 1.7f) * 0.15f : 0),
                    Limb.WingL => new LimbPose(0, 0, -MathF.Sin(f * rate * 0.5f) * amp * 0.8f),
                    Limb.WingR => new LimbPose(0, 0, MathF.Sin(f * rate * 0.5f) * amp * 0.8f),
                    _ => default,
                };
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.02f + MathF.Sin(f * 1.2f) * 0.012f
                : anim == Anim.Fuite ? 0.4f + MathF.Sin(f * 5.5f) * 0.3f : 0.2f + MathF.Sin(f * 2.2f) * 0.08f,
        };
    }

    // ---------- Poisson-lanterne des abysses ----------

    private static CreatureModel PoissonAbyssesModel()
    {
        const int Coal = 0x2A2048, Plum = 0x45306E, Dark = 0x1A1230, Magenta = 0xE83CA8, Violet = 0x8C54F0,
            Cyan = 0x54F8EC, Pale = 0xD8FFF8, Tooth = 0xF2EEDC, Mouth = 0x6A1040, Belly = 0x6E528C, Ink = 0x0A0614, Amber = 0xFFB030;
        var m = new Model();

        Func<Pixel, Paint> Peau(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return MerTache(px, salt, 2, 6) ? Plum : Belly;
            if (px.Face == Face.Top) return MerTache(px, salt, 3, 5) ? Plum : Dark;
            // Deux rangées de perles de lumière sur les flancs.
            if (px.Face is Face.Left or Face.Right && px.Y == 4 && px.X % 5 == 2) return new Paint(Cyan, true);
            if (px.Face is Face.Left or Face.Right && px.Y == 8 && px.X % 8 == 5) return new Paint(Magenta, true);
            if (px.Y < px.Rows / 4) return Belly;
            return MerTache(px, salt + 1, 2, 5) ? Plum : MerTache(px, salt + 2, 2, 6) ? Dark : Coal;
        };

        m.Pivots[Limb.Body] = At(0, 0.8f, 0);
        // Le crâne énorme, au-dessus de la gueule.
        MerBloc(m, Limb.Body, -0.48f, 0.48f, 0.78f, 1.34f, -0.52f, 0.3f, px =>
        {
            if (MerOeil(px, 4, 9, Amber, Ink) is { } eye) return eye;
            if (px.Face == Face.Near) return px.Y < 3 ? Mouth : MerTache(px, 131, 2, 5) ? Plum : Coal;
            if (px.Face == Face.Bottom) return Mouth;
            return Peau(131)(px);
        });
        MerBloc(m, Limb.Body, -0.38f, 0.38f, 1.3f, 1.46f, -0.36f, 0.18f, Peau(133));
        MerBloc(m, Limb.Body, -0.56f, 0.56f, 0.8f, 1.14f, -0.24f, 0.22f, Peau(135));
        // Le gosier : rouge sombre, avec une lueur au fond.
        MerBloc(m, Limb.Body, -0.44f, 0.44f, 0.34f, 0.8f, -0.22f, 0.34f, px =>
            px.Face == Face.Near ? Math.Abs(px.X - (px.Columns - 1) / 2f) < 3 && px.Y is > 4 and < 10 ? new Paint(Magenta, true) : (Paint)Mouth : Peau(137)(px));
        // Le corps qui s'affine.
        MerBloc(m, Limb.Body, -0.34f, 0.34f, 0.52f, 1.18f, 0.28f, 0.64f, Peau(139));
        // La lèvre du haut, les sourcils lourds et les crocs.
        MerBloc(m, Limb.Body, -0.5f, 0.5f, 0.76f, 0.91f, -0.74f, -0.5f, px => px.Face == Face.Bottom ? Mouth : px.Y == 0 ? Magenta : Plum);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(side * 0.46f, 1.24f, -0.56f), At(side * 0.52f, 1.36f, -0.14f), 0.14f, 0.1f, _ => Plum);
            m.Beam(Limb.Body, At(side * 0.34f, 1.36f, -0.34f), At(side * 0.5f, 1.66f, -0.12f), 0.08f, 0.08f, px => px.Along > 0.6f ? new Paint(Violet, true) : (Paint)Dark);
        }
        foreach (var (x, len) in ((float, float)[])[(-0.42f, 0.34f), (-0.27f, 0.17f), (-0.12f, 0.26f), (0.12f, 0.26f), (0.27f, 0.17f), (0.42f, 0.34f)])
        {
            var mid = At(x, 0.8f - len * 0.55f, -0.705f);
            m.Beam(Limb.Body, At(x, 0.8f, -0.69f), mid, 0.062f, 0.062f, _ => Tooth);
            m.Beam(Limb.Body, mid + At(0, 0.02f, 0), At(x * 0.97f, 0.8f - len, -0.72f), 0.031f, 0.031f, _ => 0xFFFFFF);
        }

        // La mâchoire du bas, avancée, hérissée de crocs.
        m.Pivots[Limb.ArmL] = At(0, 0.42f, -0.14f);
        MerBloc(m, Limb.ArmL, -0.53f, 0.53f, 0.2f, 0.4f, -0.94f, -0.18f, px =>
            px.Face == Face.Top ? px.Y > 2 && px.Y < px.Rows - 3 ? Mouth : Plum
            : px.Face == Face.Bottom ? (px.X % 6 == 0 ? Plum : Belly)
            : px.Y == px.Rows - 1 ? Magenta : px.Y == 2 && px.X % 6 == 2 ? new Paint(Cyan, true) : (Paint)Coal);
        foreach (var (x, z, len) in ((float, float, float)[])
                 [(-0.45f, -0.88f, 0.4f), (-0.3f, -0.9f, 0.2f), (-0.14f, -0.89f, 0.3f), (0.02f, -0.9f, 0.14f), (0.18f, -0.89f, 0.28f), (0.32f, -0.9f, 0.19f), (0.46f, -0.87f, 0.42f),
                  (-0.47f, -0.66f, 0.2f), (-0.47f, -0.45f, 0.24f), (0.47f, -0.66f, 0.2f), (0.47f, -0.45f, 0.24f)])
        {
            var mid = At(x, 0.36f + len * 0.55f, z + 0.01f);
            m.Beam(Limb.ArmL, At(x, 0.36f, z), mid, 0.06f, 0.06f, _ => Tooth);
            m.Beam(Limb.ArmL, mid - At(0, 0.02f, 0), At(x * 0.96f, 0.36f + len, z + 0.02f), 0.03f, 0.03f, _ => 0xFFFFFF);
        }
        foreach (var side in (float[])[-1, 1])
            m.Flap(Limb.ArmL, At(side * 0.2f, 0.24f, -0.82f), At(side * 0.3f, -0.02f, -0.72f), At(1, 0, 0), 0.12f,
                (t, _, edge) => t > 0.6f || edge < 0.018f ? new Paint(Cyan, true) : (Paint)Violet);

        // La tige de la lanterne : trois articulations, puis la lampe dans sa corolle.
        Vector3[] stalk = [At(0, 1.42f, -0.14f), At(0, 1.86f, -0.24f), At(0, 2.02f, -0.66f), At(0, 1.82f, -1.06f)];
        Limb[] joints = [Limb.Head, Limb.Neck2, Limb.Neck3];
        for (var i = 0; i < 3; i++)
        {
            m.Pivots[joints[i]] = stalk[i];
            var d = Vector3.Normalize(stalk[i + 1] - stalk[i]);
            var w = 0.15f - i * 0.025f;
            m.Beam(joints[i], stalk[i] - d * 0.04f, stalk[i + 1] + d * 0.03f, w, w, px => (int)(px.Along * 8) % 4 == 3 ? new Paint(Cyan, true) : (Paint)Violet);
        }
        MerBloc(m, Limb.Neck3, -0.09f, 0.09f, 1.76f, 1.86f, -1.15f, -0.97f, _ => Violet);
        MerBloc(m, Limb.Neck3, -0.15f, 0.15f, 1.48f, 1.78f, -1.21f, -0.91f, px =>
            px.X is 0 || px.Y is 0 || px.X == px.Columns - 1 ? new Paint(Cyan, true) : (Paint)new Paint(Pale, true));
        MerBloc(m, Limb.Neck3, -0.07f, 0.07f, 1.4f, 1.5f, -1.13f, -0.99f, _ => new Paint(Cyan, true));
        foreach (var side in (float[])[-1, 1])
        {
            m.Flap(Limb.Neck3, At(side * 0.08f, 1.82f, -1.06f), At(side * 0.38f, 1.62f, -1.1f), At(0, 1, 0.3f), 0.17f,
                (_, _, edge) => edge < 0.022f ? new Paint(Cyan, true) : (Paint)Magenta);
            m.Beam(Limb.Neck3, At(side * 0.06f, 1.45f, -1.06f), At(side * 0.14f, 1.2f, -1.04f), 0.03f, 0.03f, px => px.Along > 0.7f ? new Paint(Pale, true) : (Paint)Violet);
        }

        // Les voiles : crête, nageoires en éventail et queue.
        Func<Vector2, float, Paint> Voile = (p, edge) =>
            edge < 0.028f ? new Paint(Magenta, true) : MathF.Abs(MathF.IEEERemainder(p.X * 1.4f + p.Y, 0.17f)) < 0.022f ? Violet : Plum;
        MerDebout(m, Limb.Body, 0, [new(-0.02f, 1.4f), new(0.14f, 1.74f), new(0.24f, 1.52f), new(0.46f, 1.68f), new(0.48f, 1.4f), new(0.76f, 1.38f), new(0.56f, 1.14f), new(0.3f, 1.14f)], Voile);
        MerDebout(m, Limb.Body, 0, [new(0.1f, 0.42f), new(0.3f, 0.12f), new(0.42f, 0.36f), new(0.7f, 0.24f), new(0.56f, 0.56f), new(0.3f, 0.56f)], Voile);
        m.Pivots[Limb.Tail] = At(0, 0.85f, 0.6f);
        m.Beam(Limb.Tail, At(0, 0.85f, 0.58f), At(0, 0.86f, 0.98f), 0.2f, 0.34f, Peau(141));
        MerDebout(m, Limb.Tail, 0, [new(0.86f, 0.94f), new(1.2f, 1.34f), new(1.54f, 1.4f), new(1.36f, 1.1f), new(1.6f, 0.92f), new(1.36f, 0.78f), new(1.52f, 0.36f), new(1.18f, 0.42f), new(0.86f, 0.76f)], Voile);
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.WingL, -1), (Limb.WingR, 1)])
        {
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            m.Pivots[limb] = P(0.5f, 0.85f, 0.02f);
            m.Beam(limb, P(0.46f, 0.85f, -0.02f), P(0.66f, 0.8f, 0.16f), 0.16f, 0.13f, Peau(143));
            m.Sheet(limb, P(0.62f, 0.81f, 0.12f), Vector3.Normalize(P(0.65f, 0, 0.76f)), Vector3.UnitY,
                [new(-0.04f, 0.06f), new(0.22f, 0.36f), new(0.46f, 0.32f), new(0.36f, 0.14f), new(0.54f, 0.02f), new(0.36f, -0.08f), new(0.42f, -0.3f), new(0.18f, -0.24f), new(-0.04f, -0.06f)], Voile);
        }

        MerAuSol(m);
        return new(Species.PoissonAbysses, "Poisson-lanterne des abysses",
            "Veille dans le noir des fosses. Sa lampe éclaire les épaves et les souvenirs engloutis.", 0.7f, 2.8f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 10f, Anim.Marche or Anim.Vol => 5f, Anim.Sommeil => 0.9f, _ => 1.8f };
                var still = anim == Anim.Sommeil;
                return limb switch
                {
                    // La gueule s'ouvre et se referme ; elle claque quand il fuit.
                    Limb.ArmL => new LimbPose(still ? 0.04f : anim == Anim.Fuite ? -0.15f - MathF.Sin(f * 9) * 0.2f : -MathF.Max(0, MathF.Sin(f * 1.4f)) * 0.3f, 0),
                    Limb.Head => new LimbPose(still ? -0.25f : MathF.Sin(f * 1.6f) * 0.12f - (anim == Anim.Fuite ? 0.4f : 0), MathF.Sin(f * 0.9f) * 0.08f),
                    Limb.Neck2 => new LimbPose(still ? -0.3f : MathF.Sin(f * 1.6f - 1) * 0.14f, MathF.Sin(f * 0.9f - 0.8f) * 0.1f),
                    Limb.Neck3 => new LimbPose(still ? -0.2f : MathF.Sin(f * 1.6f - 2) * 0.16f - (anim == Anim.Curieux ? 0.25f : 0), MathF.Sin(f * 0.9f - 1.6f) * 0.12f),
                    Limb.Tail => new LimbPose(0, MathF.Sin(f * rate) * (still ? 0.06f : 0.4f)),
                    Limb.WingL => new LimbPose(0, MathF.Sin(f * rate * 0.8f) * (still ? 0.05f : 0.35f)),
                    Limb.WingR => new LimbPose(0, -MathF.Sin(f * rate * 0.8f) * (still ? 0.05f : 0.35f)),
                    _ => default,
                };
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.02f + MathF.Sin(f * 1.2f) * 0.012f : 0.2f + MathF.Sin(f * 1.5f) * 0.1f,
        };
    }

    // ---------- Homard-forteresse ----------

    private static CreatureModel HomardForteresseModel()
    {
        const int Red = 0xC8283C, Crimson = 0x8E142E, Orange = 0xF4602E, Ivory = 0xFFE2B8, Gold = 0xFFC44A, Ink = 0x1A0814,
            Pink = 0xFF7CA8, Turquoise = 0x2CD8C8, Violet = 0x9A68EE, Stone = 0xEADCD0, Shade = 0xB8A0A8, Lamp = 0xFFF090, Cyan = 0x60F8F0;
        var m = new Model();

        // La carapace : des plaques bombées, lisérées d'ivoire.
        Func<Pixel, Paint> Coque(int salt) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 7 == 0 ? Orange : Ivory;
            if (px.Face is Face.Left or Face.Right && px.Y == 0) return Ivory;
            if (px.Face is Face.Left or Face.Right && px.Y == 1) return Orange;
            if (MerTache(px, salt, 1, 60)) return Gold;
            if (MerTache(px, salt + 1, 3, 5)) return Crimson;
            return MerTache(px, salt + 2, 2, 11) ? Orange : Red;
        };
        Func<Pixel, Paint> Patte(int salt) => px =>
            px.Along < 0.14f || px.Along > 0.9f ? Ivory : px.Along > 0.8f ? Orange : MerTache(px, salt, 2, 5) ? Crimson : Red;

        m.Pivots[Limb.Body] = At(0, 1f, 0);
        MerBloc(m, Limb.Body, -0.82f, 0.82f, 0.74f, 1.5f, -1.1f, 0.66f, Coque(151));
        MerBloc(m, Limb.Body, -0.94f, 0.94f, 0.82f, 1.28f, -0.9f, 0.5f, Coque(153));
        MerBloc(m, Limb.Body, -0.66f, 0.66f, 1.44f, 1.66f, -0.98f, 0.56f, Coque(155));
        MerBloc(m, Limb.Body, -0.56f, 0.56f, 0.55f, 0.78f, -1f, 0.66f, px => px.X % 6 == 0 ? Orange : Ivory);

        // Le museau, avec sa visière à pointes.
        MerBloc(m, Limb.Body, -0.52f, 0.52f, 0.84f, 1.36f, -1.42f, -1.06f, px =>
            px.Face == Face.Near ? px.Y < 4 ? (px.X % 4 < 2 ? Ink : Orange) : px.Y == 5 ? Ivory : Red : Coque(157)(px));
        m.Beam(Limb.Body, At(0, 1.34f, -1.3f), At(0, 1.52f, -1.9f), 0.24f, 0.15f, px => px.Along > 0.7f ? Ivory : Red);
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Body, At(side * 0.34f, 1.34f, -1.3f), At(side * 0.46f, 1.46f, -1.62f), 0.12f, 0.1f, px => px.Along > 0.6f ? Ivory : Crimson);

        // Les yeux sur leurs tiges et les longues antennes rabattues.
        m.Pivots[Limb.Head] = At(0, 1.2f, -1.36f);
        MerBloc(m, Limb.Head, -0.4f, 0.4f, 1.1f, 1.24f, -1.48f, -1.36f, _ => Crimson);
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Head, At(side * 0.3f, 1.17f, -1.44f), At(side * 0.46f, 1.34f, -1.66f), 0.1f, 0.1f, _ => Orange);
            MerBloc(m, Limb.Head, side * 0.36f, side * 0.6f, 1.28f, 1.5f, -1.82f, -1.6f, px =>
            {
                if (MerOeil(px, 2, 2, Cyan, Ink) is { } eye) return eye;
                if (px.Face == Face.Near)
                {
                    int u = px.X - 2, v = px.Y - 1;
                    if (v == 4 && u is >= -1 and <= 3) return Ink;
                    if (u is >= 0 and <= 2 && v is >= 0 and <= 3) return u == 0 && v == 3 ? new Paint(0xFFFFFF, true) : u == 1 && v is 1 or 2 ? Ink : new Paint(Cyan, true);
                }
                return px.Face == Face.Top ? Crimson : Red;
            });
            Vector3[] feeler = [At(side * 0.16f, 1.2f, -1.46f), At(side * 0.4f, 1.9f, -2.1f), At(side * 0.95f, 2.55f, -1.9f), At(side * 1.3f, 2.8f, -1.1f), At(side * 1.46f, 2.66f, -0.4f)];
            for (var i = 0; i < 4; i++)
            {
                var w = 0.085f - i * 0.015f;
                var part = i;
                m.Beam(Limb.Head, feeler[i], feeler[i + 1], w, w, px => part == 3 && px.Along > 0.6f ? new Paint(Lamp, true) : (int)(px.Along * 6) % 3 == 0 ? Ivory : Orange);
            }
        }

        // ---------- La forteresse de corail ----------
        Func<Pixel, Paint> Mur(int tone) => px =>
        {
            var row = px.Y / 4;
            if (px.Face is Face.Top or Face.Bottom) return Shade;
            if (px.Y % 4 == 0 || (px.X + row * 3) % 7 == 0) return Pelt.Tone(tone, 0.72f);
            return Pelt.Grain((px.X + row * 3) / 7, row, 161, 4) == 0 ? Pelt.Tone(tone, 1.12f) : tone;
        };
        void Tour(float x, float z, float half, float ground, float top, int roof)
        {
            MerBloc(m, Limb.Body, x - half, x + half, ground, top, z - half, z + half, px =>
            {
                // Une fenêtre éclairée sur chaque face.
                var mid = Math.Abs(px.X - (px.Columns - 1) / 2f);
                var h = px.Rows - px.Y;
                if (px.Face is not (Face.Top or Face.Bottom) && mid < 2 && h is >= 4 and <= 9)
                    return h == 4 && mid > 1 ? Mur(Stone)(px) : h == 6 ? Crimson : new Paint(Lamp, true);
                return Mur(Stone)(px);
            });
            var out_ = half + 0.07f;
            MerBloc(m, Limb.Body, x - out_, x + out_, top, top + 0.1f, z - out_, z + out_, Mur(Pink));
            foreach (var dx in (float[])[-1, 1])
            foreach (var dz in (float[])[-1, 1])
                MerBloc(m, Limb.Body, x + dx * (out_ - 0.13f), x + dx * out_, top + 0.1f, top + 0.24f, z + dz * (out_ - 0.13f), z + dz * out_, _ => Pink);
            // Le toit en étages, et sa perle.
            Func<Pixel, Paint> tile = px => px.Y % 3 == 0 ? Pelt.Tone(roof, 0.75f) : px.X % 5 == 0 ? Pelt.Tone(roof, 1.2f) : roof;
            MerBloc(m, Limb.Body, x - half * 0.82f, x + half * 0.82f, top + 0.1f, top + 0.32f, z - half * 0.82f, z + half * 0.82f, tile);
            MerBloc(m, Limb.Body, x - half * 0.55f, x + half * 0.55f, top + 0.32f, top + 0.52f, z - half * 0.55f, z + half * 0.55f, tile);
            MerBloc(m, Limb.Body, x - half * 0.28f, x + half * 0.28f, top + 0.52f, top + 0.74f, z - half * 0.28f, z + half * 0.28f, tile);
            MerBloc(m, Limb.Body, x - 0.06f, x + 0.06f, top + 0.74f, top + 0.86f, z - 0.06f, z + 0.06f, _ => new Paint(Cyan, true));
        }
        // Le donjon, deux tours devant, une tour de guet derrière, et les remparts entre elles.
        Tour(0, 0.06f, 0.33f, 1.6f, 2.55f, Turquoise);
        Tour(-0.52f, -0.66f, 0.21f, 1.6f, 2.12f, Violet);
        Tour(0.52f, -0.66f, 0.21f, 1.6f, 2.12f, Violet);
        Tour(-0.46f, 0.34f, 0.17f, 1.6f, 1.98f, Orange);
        MerBloc(m, Limb.Body, -0.32f, 0.32f, 1.62f, 1.92f, -0.72f, -0.6f, Mur(Stone));
        for (var i = -1; i <= 1; i++)
            MerBloc(m, Limb.Body, i * 0.22f - 0.06f, i * 0.22f + 0.06f, 1.92f, 2.02f, -0.73f, -0.59f, _ => Pink);
        // Les coraux qui poussent entre les murs.
        void Corail(Vector3 root, Vector3 top, int color)
        {
            m.Beam(Limb.Body, root, top, 0.11f, 0.11f, px => px.Along > 0.8f ? new Paint(color, true) : (Paint)Pelt.Tone(color, 0.8f));
            var mid = Vector3.Lerp(root, top, 0.45f);
            var side = At(top.X > 0 ? 0.22f : -0.22f, 0.24f, 0.06f);
            m.Beam(Limb.Body, mid, mid + side, 0.075f, 0.075f, px => px.Along > 0.7f ? new Paint(color, true) : (Paint)Pelt.Tone(color, 0.8f));
            var high = Vector3.Lerp(root, top, 0.65f);
            var other = At(side.X * -0.6f, 0.2f, -0.1f);
            m.Beam(Limb.Body, high, high + other, 0.065f, 0.065f, px => px.Along > 0.7f ? new Paint(color, true) : (Paint)Pelt.Tone(color, 0.8f));
        }
        Corail(At(0.6f, 1.55f, 0.28f), At(0.82f, 2.34f, 0.44f), Pink);
        Corail(At(-0.62f, 1.55f, -0.14f), At(-0.88f, 2.18f, -0.2f), Turquoise);
        Corail(At(0.22f, 1.6f, 0.5f), At(0.3f, 2.2f, 0.66f), Violet);
        Corail(At(0.66f, 1.55f, -0.24f), At(0.9f, 1.98f, -0.28f), Orange);
        // Une bannière au sommet.
        m.Beam(Limb.Body, At(0.26f, 2.6f, 0.32f), At(0.26f, 3.62f, 0.32f), 0.05f, 0.05f, _ => Ivory);
        MerDebout(m, Limb.Body, 0.26f, [new(0.33f, 3.6f), new(0.98f, 3.5f), new(0.74f, 3.38f), new(0.98f, 3.22f), new(0.33f, 3.24f)],
            (p, edge) => edge < 0.03f ? new Paint(Gold, true) : (Paint)Crimson);

        // ---------- La queue en anneaux ----------
        Limb[] tail = [Limb.Tail, Limb.Tail2, Limb.Tail3];
        (float Z0, float Z1, float Half, float Low, float High)[] rings = [(0.62f, 1.24f, 0.7f, 0.8f, 1.44f), (1.18f, 1.72f, 0.56f, 0.82f, 1.32f), (1.66f, 2.14f, 0.43f, 0.84f, 1.2f)];
        for (var i = 0; i < 3; i++)
        {
            var (z0, z1, half, low, high) = rings[i];
            var k = i;
            m.Pivots[tail[i]] = At(0, 1.05f, z0 + 0.04f);
            MerBloc(m, tail[i], -half, half, low, high, z0, z1, px => px.Face is Face.Top or Face.Left or Face.Right && px.X >= px.Columns - 3 ? Ivory : Coque(163 + k)(px));
            MerBloc(m, tail[i], -half * 0.6f, half * 0.6f, high - 0.02f, high + 0.09f, z0 + 0.08f, z1 - 0.12f, Coque(167 + i));
            foreach (var side in (float[])[-1, 1])
                m.Beam(tail[i], At(side * (half - 0.08f), low + 0.1f, z0 + 0.3f), At(side * (half + 0.24f), low - 0.06f, z0 + 0.52f), 0.2f, 0.09f, px => px.Along > 0.65f ? Ivory : Orange);
        }
        foreach (var dx in (float[])[-1, -0.5f, 0, 0.5f, 1])
            m.Flap(Limb.Tail3, At(dx * 0.26f, 1f + MathF.Abs(dx) * 0.012f, 2.06f), At(dx * 0.95f, 0.94f + MathF.Abs(dx) * 0.012f, 2.86f - MathF.Abs(dx) * 0.2f), Vector3.UnitX, 0.44f,
                (t, s, edge) => edge < 0.035f ? Ivory : t > 0.7f ? Orange : MathF.Abs(s) < 0.025f ? Crimson : Red);

        // ---------- Les pinces énormes ----------
        foreach (var side in (float[])[-1, 1])
        {
            var left = side < 0;
            Limb arm = left ? Limb.LegFL : Limb.LegFR, claw = left ? Limb.KneeFL : Limb.KneeFR, thumb = left ? Limb.PawFL : Limb.PawFR;
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            // La pince de droite est la plus grosse.
            var big = left ? 1f : 1.16f;
            m.Pivots[arm] = P(0.74f, 0.96f, -0.92f);
            m.Pivots[claw] = P(1.42f, 0.9f, -1.48f);
            m.Beam(arm, P(0.66f, 0.96f, -0.86f), P(1.46f, 0.9f, -1.52f), 0.34f, 0.32f, Patte(171));
            m.Beam(claw, P(1.38f, 0.9f, -1.44f), P(1.5f, 0.98f, -2f), 0.4f, 0.4f, Patte(173));
            var cx = 1.52f;
            MerBloc(m, claw, side * (cx - 0.38f * big), side * (cx + 0.38f * big), 1f - 0.32f * big, 1f + 0.32f * big, -2.8f, -1.94f, px =>
                px.Face == Face.Top && MerTache(px, 175, 4, 5) ? Gold : px.Face == Face.Near ? Crimson : Coque(175)(px));
            // Le doigt fixe (en bas) et le pouce mobile (en haut), dentés.
            m.Beam(claw, P(cx + 0.06f, 0.82f, -2.7f), P(cx - 0.08f, 0.76f, -3.56f * (left ? 0.98f : 1.03f)), 0.36f * big, 0.2f * big, px => px.Along > 0.75f ? Ivory : px.Face == Face.Top ? Orange : Red);
            m.Pivots[thumb] = P(cx, 1.14f, -2.72f);
            m.Beam(thumb, P(cx, 1.16f, -2.68f), P(cx - 0.02f, 1.4f, -3.14f), 0.34f * big, 0.22f * big, px => px.Face == Face.Bottom ? Orange : Red);
            m.Beam(thumb, P(cx - 0.02f, 1.39f, -3.1f), P(cx - 0.08f, 1.08f, -3.52f), 0.24f * big, 0.15f * big, px => px.Along > 0.5f ? Ivory : Red);
            foreach (var z in (float[])[-2.96f, -3.22f])
            {
                m.Beam(claw, P(cx, 0.86f, z), P(cx, 1.01f, z), 0.08f, 0.08f, _ => Ivory);
                m.Beam(thumb, P(cx - 0.02f, 1.26f, z - 0.05f), P(cx - 0.02f, 1.12f, z - 0.05f), 0.07f, 0.07f, _ => Ivory);
            }
        }

        // ---------- Six pattes de marche ----------
        Limb[] legs = [Limb.ArmL, Limb.LegBL, Limb.WingL, Limb.ArmR, Limb.LegBR, Limb.WingR];
        for (var i = 0; i < 6; i++)
        {
            var side = i < 3 ? -1f : 1f;
            var z = -0.62f + i % 3 * 0.52f;
            var spread = (i % 3 - 1) * 0.36f;
            var limb = legs[i];
            Vector3 hip = At(side * 0.68f, 0.84f, z), knee = At(side * 1.42f, 1.1f, z + spread * 0.55f), foot = At(side * 1.68f, 0.04f, z + spread);
            m.Pivots[limb] = hip;
            m.Beam(limb, hip, knee + Vector3.Normalize(knee - hip) * 0.05f, 0.21f, 0.2f, Patte(181 + i));
            m.Beam(limb, knee, Vector3.Lerp(knee, foot, 0.72f), 0.17f, 0.17f, Patte(191 + i));
            m.Beam(limb, Vector3.Lerp(knee, foot, 0.68f), foot, 0.1f, 0.1f, px => px.Along > 0.55f ? Ivory : Crimson);
        }

        MerAuSol(m);
        return new(Species.HomardForteresse, "Homard-forteresse",
            "Géant paisible des bas-fonds qui porte une cité de corail. Qui le nourrit peut s'abriter dans ses tours.", 0.6f, 2.2f, m.Pivots)
        {
            Triangles = m.Tris,
            SleepLift = -0.5f,
            Moves = (limb, anim, f) =>
            {
                var rate = anim == Anim.Fuite ? 10f : 5f;
                var walk = anim is Anim.Marche or Anim.Fuite or Anim.Vol;
                var still = anim == Anim.Sommeil;
                var leg = limb switch { Limb.ArmL => 0, Limb.LegBL => 1, Limb.WingL => 2, Limb.ArmR => 3, Limb.LegBR => 4, Limb.WingR => 5, _ => -1 };
                if (leg >= 0)
                {
                    var side = leg < 3 ? -1 : 1;
                    // Endormi, les pattes s'écartent pour poser le ventre au sol.
                    if (still) return new LimbPose(0, 0, side * 0.34f);
                    if (!walk) return default(LimbPose);
                    var phase = f * rate + (leg % 3 + (leg < 3 ? 0 : 1)) % 2 * MathF.PI + leg % 3 * 0.4f;
                    return new LimbPose(0, side * MathF.Cos(phase) * 0.2f, side * MathF.Max(0, MathF.Sin(phase)) * 0.22f);
                }
                if (limb is Limb.LegFL or Limb.LegFR)
                {
                    var side = limb == Limb.LegFL ? -1 : 1;
                    return new LimbPose(still ? -0.18f : MathF.Sin(f * 1.3f + side) * 0.05f, side * (anim == Anim.Curieux ? 0.15f : 0), 0);
                }
                if (limb is Limb.KneeFL or Limb.KneeFR)
                    return new LimbPose(still ? 0.06f : anim == Anim.Curieux ? 0.14f : MathF.Sin(f * 1.3f + 1) * 0.04f, 0);
                if (limb is Limb.PawFL or Limb.PawFR)
                {
                    // Clac ! La pince s'ouvre puis se referme.
                    var open = MathF.Max(0, MathF.Sin(f * (anim == Anim.Curieux ? 4 : 1.2f) + (limb == Limb.PawFL ? 0 : 2)));
                    return new LimbPose(still ? 0 : open * 0.38f, 0);
                }
                if (limb == Limb.Head) return new LimbPose(still ? -0.12f : MathF.Sin(f * 1.4f) * 0.06f, MathF.Sin(f * 0.8f) * 0.08f);
                if (limb is Limb.Tail or Limb.Tail2 or Limb.Tail3)
                {
                    var k = limb == Limb.Tail ? 0 : limb - Limb.Tail2 + 1;
                    return new LimbPose(still ? 0.08f : anim == Anim.Fuite ? 0.2f + MathF.Sin(f * 8 - k) * 0.18f : MathF.Sin(f * 1.5f - k * 0.8f) * 0.04f, 0);
                }
                return default(LimbPose);
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? -0.44f + MathF.Sin(f * 1.2f) * 0.012f
                : anim is Anim.Marche or Anim.Fuite ? MathF.Abs(MathF.Sin(f * (anim == Anim.Fuite ? 10 : 5))) * 0.04f : MathF.Sin(f * 1.4f) * 0.012f,
        };
    }

    // ---------- Léviathan ----------

    private static CreatureModel LeviathanModel()
    {
        const int Abyss = 0x0E2246, Sea = 0x145878, Teal = 0x1E8C92, Ivory = 0xEADFC0, Bone = 0xC4AE8C, Cyan = 0x58FFE8,
            Violet = 0x9A58F8, Magenta = 0xE83C9C, Gold = 0xFFC24A, Ink = 0x060C1C, Mouth = 0x781848, Coral = 0xF4685C;
        var m = new Model();
        // Dessiné au quart puis agrandi : huit pixels de texture par bloc, comme la baleine céleste.

        // De grandes écailles sombres, un ventre en plaques d'ivoire, des runes qui luisent.
        Func<Pixel, Paint> Peau(int k) => px =>
        {
            if (px.Face == Face.Bottom) return px.X % 7 < 2 ? Bone : Ivory;
            var gx = px.X + k * 17;
            var y = px.Rows == 0 ? 0 : (px.Y + 0.5f) / px.Rows;
            if (px.Face is Face.Left or Face.Right)
            {
                if (y < 0.2f) return gx % 7 < 2 ? Bone : Ivory;
                if (y < 0.27f) return Gold;
                // La rune : un zigzag de lumière le long du flanc.
                var zig = Math.Abs(gx % 16 - 8) / 2;
                var row = (int)(px.Rows * 0.45f);
                if (px.Y == row + zig || px.Y == row + zig - 1) return new Paint(Cyan, true);
                if (px.Y == row + 7 && gx % 16 is 0 or 1) return new Paint(Violet, true);
            }
            var scaleRow = px.Y / 4;
            var at = (gx + scaleRow % 2 * 3) % 6;
            var tone = px.Face == Face.Top || y > 0.72f ? Abyss : Sea;
            if (px.Y % 4 == 0) return at is 0 or 5 ? Abyss : Pelt.Tone(tone, 1.45f);
            if (at == 0) return Pelt.Tone(tone, 0.7f);
            return Pelt.Grain((gx + scaleRow % 2 * 3) / 6, scaleRow, 201, 7) == 0 ? Teal : tone;
        };
        Func<Vector2, float, Paint> Voile = (p, edge) =>
            edge < 0.045f ? new Paint(Cyan, true)
            : MathF.Abs(MathF.IEEERemainder(p.X - p.Y * 0.6f, 0.26f)) < 0.028f ? Violet
            : edge < 0.12f ? Magenta : Pelt.Mix(0x3A1C78, 0x6A2A9C, (int)(p.Y * 6) % 2);

        // ---------- Le corps : un long serpent qui ondule de haut en bas ----------
        Vector3[] spine =
        [
            At(0, 2.62f, -3.3f), At(0, 1.86f, -2.56f), At(0, 1.12f, -1.74f), At(0, 0.84f, -0.84f), At(0, 1.02f, 0.06f), At(0, 1.42f, 0.86f),
            At(0, 1.46f, 1.72f), At(0, 1.08f, 2.48f), At(0, 0.74f, 3.22f), At(0, 0.78f, 3.98f), At(0, 1.16f, 4.6f), At(0, 1.62f, 5.06f),
        ];
        float[] thick = [1.22f, 1.44f, 1.5f, 1.34f, 1.18f, 1.02f, 0.86f, 0.7f, 0.54f, 0.4f, 0.27f];
        Limb[] limbs = [Limb.Body, Limb.Body, Limb.Tail, Limb.Tail2, Limb.Tail3, Limb.Tail4, Limb.Tail5, Limb.Tail6, Limb.Tail7, Limb.Tail8, Limb.Tail9];
        m.Pivots[Limb.Body] = spine[1];
        for (var i = 0; i < limbs.Length; i++)
        {
            var limb = limbs[i];
            Vector3 a = spine[i], b = spine[i + 1];
            if (i >= 2) m.Pivots[limb] = a;
            var d = Vector3.Normalize(b - a);
            var t = thick[i];
            var w = t * 0.82f;
            m.Beam(limb, a - d * t * 0.2f, b + d * t * 0.2f, w, t, Peau(i));
            // Un bourrelet de flanc pour arrondir.
            m.Beam(limb, Vector3.Lerp(a, b, 0.08f), Vector3.Lerp(a, b, 0.92f), w * 1.2f, t * 0.56f, Peau(i + 3));

            // La voile du dos : de hautes épines reliées par une membrane.
            var up = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitX));
            if (up.Y < 0) up = -up;
            var length = (b - a).Length();
            var tall = t * 0.78f;
            var root = t * 0.4f;
            m.Sheet(limb, a, d, up,
                [new(-0.02f, root), new(length * 0.3f, root + tall), new(length * 0.34f, root + tall * 0.45f), new(length * 0.58f, root + tall * 0.62f),
                 new(length * 0.92f, root + tall * 0.96f), new(length * 0.86f, root + tall * 0.35f), new(length + 0.03f, root)], Voile);
            m.Beam(limb, a + d * length * 0.1f + up * root * 0.9f, a + d * length * 0.31f + up * (root + tall * 1.04f), t * 0.09f, t * 0.09f,
                px => px.Along > 0.8f ? new Paint(Gold, true) : (Paint)Bone);
            // Des cristaux de mémoire poussés sur l'échine.
            if (i is 1 or 2 or 4 or 6)
                foreach (var side in (float[])[-1, 1])
                {
                    var from = Vector3.Lerp(a, b, 0.55f) + up * t * 0.36f + At(side * w * 0.36f, 0, 0);
                    m.Beam(limb, from, from + up * t * 0.42f + At(side * t * 0.2f, 0, 0.1f), t * 0.13f, t * 0.13f, _ => new Paint(i % 2 == 0 ? Cyan : Violet, true));
                    m.Beam(limb, from + At(0, 0, 0.12f), from + up * t * 0.24f + At(side * t * 0.34f, 0, 0.22f), t * 0.09f, t * 0.09f, _ => new Paint(i % 2 == 0 ? Violet : Cyan, true));
                }
        }
        // La queue : deux grandes palmes.
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Tail9, At(side * 0.04f, 1.6f, 5.0f), At(side * 0.6f, 1.82f, 5.55f), 0.26f, 0.13f, Peau(20));
            m.Sheet(Limb.Tail9, At(0, 1.6f, 5.0f), Vector3.Normalize(At(side, 0.26f, 0)), Vector3.UnitZ,
                [new(0, -0.05f), new(0.55f, 0.28f), new(1.5f, 0.66f), new(1.14f, 0.82f), new(1.3f, 1.34f), new(0.72f, 1.0f), new(0.62f, 1.3f), new(0.34f, 0.86f), new(0, 0.62f)], Voile);
        }

        // ---------- Les nageoires avant, comme deux ailes d'eau ----------
        foreach (var side in (float[])[-1, 1])
        {
            Limb arm = side < 0 ? Limb.LegFL : Limb.LegFR, hand = side < 0 ? Limb.KneeFL : Limb.KneeFR;
            Vector3 P(float x, float y, float z) => At(side * x, y, z);
            m.Pivots[arm] = P(0.45f, 1.02f, -1.66f);
            m.Pivots[hand] = P(1.34f, 0.78f, -1.36f);
            m.Beam(arm, P(0.34f, 1.04f, -1.7f), P(1.4f, 0.76f, -1.34f), 0.62f, 0.3f, Peau(30));
            m.Beam(hand, P(1.26f, 0.79f, -1.4f), P(2.2f, 0.66f, -0.8f), 0.42f, 0.18f, Peau(33));
            m.Beam(hand, P(2.1f, 0.67f, -0.86f), P(2.9f, 0.62f, -0.02f), 0.22f, 0.1f, px => px.Along > 0.75f ? new Paint(Gold, true) : (Paint)Abyss);
            MerPlat(m, arm, 0.91f, [new(side * 0.4f, -1.5f), new(side * 1.34f, -1.24f), new(side * 1.3f, -0.66f), new(side * 1.0f, -0.82f), new(side * 0.86f, -0.4f), new(side * 0.62f, -0.82f), new(side * 0.36f, -0.7f)], Voile);
            MerPlat(m, hand, 0.69f, [new(side * 1.26f, -1.3f), new(side * 2.2f, -0.82f), new(side * 2.92f, 0f), new(side * 2.4f, -0.1f), new(side * 2.5f, 0.6f), new(side * 1.98f, 0.04f), new(side * 1.86f, 0.46f), new(side * 1.54f, -0.3f), new(side * 1.24f, -0.66f)], Voile);
        }

        // ---------- La tête couronnée ----------
        m.Pivots[Limb.Head] = spine[0];
        MerBloc(m, Limb.Head, -0.62f, 0.62f, 2.42f, 3.28f, -4.02f, -3.08f, px =>
        {
            if (px.Face == Face.Bottom) return Mouth;
            // Un œil ancien, petit pour sa taille, serti de bronze.
            if (px.Face is Face.Left or Face.Right)
            {
                int u = px.X - 6, v = px.Y - 11;
                if (MerOeil(px, 7, 12, Gold, Ink) is { } eye) return eye;
                if (u >= -1 && u <= 5 && v is >= -1 and <= 6) return (u is -1 or 5) && (v is -1 or 6) ? Sea : v == -1 ? Bone : Ink;
                if (px.X > 18 && px.X % 4 == 1 && px.Y is > 4 and < 18) return new Paint(Cyan, true);
            }
            if (px.Face == Face.Top)
            {
                var mid = Math.Abs(px.Y - (px.Rows - 1) / 2f);
                if (mid + Math.Abs(px.X - 9) < 5) return new Paint(mid + Math.Abs(px.X - 9) < 2 ? 0xE8FFFC : Cyan, true);
            }
            return Peau(40)(px);
        });
        // Les arcades, le chanfrein et le museau.
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Head, At(side * 0.56f, 3.16f, -4.1f), At(side * 0.68f, 3.34f, -3.24f), 0.26f, 0.2f, px => px.Face == Face.Top ? Bone : Abyss);
        MerBloc(m, Limb.Head, -0.44f, 0.44f, 2.46f, 2.98f, -4.72f, -3.98f, px =>
        {
            if (px.Face == Face.Bottom) return Mouth;
            if (px.Face is Face.Left or Face.Right && px.Y < 3) return Gold;
            if (px.Face == Face.Top && Math.Abs(px.Y - (px.Rows - 1) / 2f) < 2) return px.X % 6 < 3 ? Bone : Teal;
            return Peau(43)(px);
        });
        MerBloc(m, Limb.Head, -0.32f, 0.32f, 2.5f, 2.84f, -5.14f, -4.7f, px =>
            px.Face == Face.Bottom ? Mouth : px.Face == Face.Top && px.X is 3 or 4 && (px.Y is 3 or 4 || px.Y == px.Rows - 4 || px.Y == px.Rows - 5) ? new Paint(Cyan, true)
            : px.Y == 0 && px.Face is Face.Left or Face.Right or Face.Near ? Gold : Peau(45)(px));
        m.Beam(Limb.Head, At(0, 2.9f, -5f), At(0, 3.3f, -5.22f), 0.14f, 0.18f, px => px.Along > 0.6f ? new Paint(Gold, true) : (Paint)Bone);
        // Les crocs du haut.
        foreach (var side in (float[])[-1, 1])
        foreach (var (x, z, len) in ((float, float, float)[])[(0.27f, -5.04f, 0.46f), (0.28f, -4.78f, 0.22f), (0.39f, -4.52f, 0.34f), (0.39f, -4.26f, 0.2f), (0.4f, -4.02f, 0.28f)])
            m.Beam(Limb.Head, At(side * x, 2.54f, z), At(side * (x + 0.02f), 2.54f - len, z - 0.02f), 0.1f, 0.1f, px => px.Along > 0.75f ? 0xFFFFFF : Ivory);

        // La mâchoire du bas, entrouverte.
        m.Pivots[Limb.Neck2] = At(0, 2.34f, -3.28f);
        m.Beam(Limb.Neck2, At(0, 2.3f, -3.16f), At(0, 1.86f, -4.3f), 0.86f, 0.28f, px =>
            px.Face == Face.Top ? Mouth : px.Face == Face.Bottom ? (px.X % 7 < 2 ? Bone : Ivory) : px.Y < 3 ? Ivory : px.Y == 3 ? Gold : Sea);
        m.Beam(Limb.Neck2, At(0, 1.9f, -4.2f), At(0, 1.74f, -4.92f), 0.52f, 0.22f, px => px.Face == Face.Top ? Mouth : px.Y < 3 ? Ivory : Sea);
        // La langue qui luit.
        m.Beam(Limb.Neck2, At(0, 2.42f, -3.3f), At(0, 2.06f, -4.3f), 0.3f, 0.1f, px => px.Along > 0.5f && px.Face == Face.Top && px.X % 3 == 0 ? new Paint(Magenta, true) : (Paint)Coral);
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var (x, y, z, len) in ((float, float, float, float)[])[(0.22f, 1.82f, -4.8f, 0.48f), (0.34f, 1.96f, -4.24f, 0.3f), (0.37f, 2.1f, -3.86f, 0.38f), (0.37f, 2.24f, -3.5f, 0.2f)])
                m.Beam(Limb.Neck2, At(side * x, y, z), At(side * (x + 0.02f), y + len, z - 0.02f), 0.09f, 0.09f, px => px.Along > 0.75f ? 0xFFFFFF : Ivory);
            // La barbe de filaments lumineux.
            Vector3[] beard = [At(side * 0.2f, 1.66f, -4.7f), At(side * 0.42f, 1.14f, -4.46f), At(side * 0.62f, 0.86f, -3.96f)];
            m.Beam(Limb.Neck2, At(side * 0.18f, 1.82f, -4.74f), beard[1], 0.09f, 0.09f, _ => Bone);
            m.Beam(Limb.Neck2, beard[1], beard[2], 0.065f, 0.065f, px => px.Along > 0.55f ? new Paint(Cyan, true) : (Paint)Teal);
        }

        // La couronne : de longues cornes d'ivoire, la collerette et les longues moustaches.
        foreach (var side in (float[])[-1, 1])
        {
            Func<Pixel, Paint> Corne = px => (int)(px.Along * 7) % 3 == 2 ? Gold : Ivory;
            void Cornes(Vector3[] points, float size)
            {
                for (var i = 0; i + 1 < points.Length; i++)
                    m.Beam(Limb.Head, points[i], points[i + 1], size * (1 - i * 0.27f), size * (1 - i * 0.27f), i == points.Length - 2 ? px => px.Along > 0.5f ? new Paint(Cyan, true) : (Paint)Ivory : Corne);
            }
            Cornes([At(side * 0.38f, 3.2f, -3.5f), At(side * 0.72f, 3.86f, -3.14f), At(side * 0.92f, 4.28f, -2.52f), At(side * 0.96f, 4.42f, -1.86f)], 0.3f);
            Cornes([At(side * 0.56f, 3.0f, -3.24f), At(side * 1.08f, 3.34f, -2.76f), At(side * 1.34f, 3.4f, -2.14f)], 0.22f);
            Cornes([At(side * 0.16f, 3.24f, -3.86f), At(side * 0.3f, 3.76f, -3.82f), At(side * 0.34f, 4.06f, -3.56f)], 0.16f);
            m.Sheet(Limb.Head, At(side * 0.56f, 2.6f, -3.3f), Vector3.Normalize(At(side * 0.55f, 0, 0.83f)), Vector3.UnitY,
                [new(-0.06f, 0.5f), new(0.5f, 1.12f), new(0.66f, 0.66f), new(1.3f, 0.66f), new(0.94f, 0.24f), new(1.36f, -0.2f), new(0.82f, -0.2f), new(0.86f, -0.74f), new(0.42f, -0.46f), new(-0.06f, -0.18f)], Voile);
            Vector3[] whisker = [At(side * 0.3f, 2.74f, -5.06f), At(side * 0.92f, 2.9f, -5.1f), At(side * 1.56f, 2.54f, -4.52f), At(side * 1.82f, 2.04f, -3.7f), At(side * 2.0f, 2.06f, -2.86f)];
            for (var i = 0; i < 4; i++)
                m.Beam(Limb.Head, whisker[i], whisker[i + 1], 0.11f - i * 0.02f, 0.11f - i * 0.02f, i == 3 ? px => px.Along > 0.5f ? new Paint(Gold, true) : (Paint)Coral : _ => Coral);
        }

        // La tête, dessinée à part, est grossie autour du cou ; puis tout est posé à la hauteur 0.
        for (var i = 0; i < m.Tris.Count; i++)
        {
            var tri = m.Tris[i];
            if (tri.Limb is not (Limb.Head or Limb.Neck2)) continue;
            Vector3 Grand(Vector3 v) => spine[0] + (v - spine[0]) * 1.24f;
            m.Tris[i] = tri with { A = Grand(tri.A), B = Grand(tri.B), C = Grand(tri.C) };
        }
        m.Pivots[Limb.Neck2] = spine[0] + (m.Pivots[Limb.Neck2] - spine[0]) * 1.24f;
        MerAuSol(m);
        m.Scale(4);
        return new(Species.Leviathan, "Léviathan",
            "Maître des grands fonds, gardien d'un souvenir de Lumera. Il ne s'affronte qu'avec les trois dons.", 2.4f, 6f, m.Pivots)
        {
            Triangles = m.Tris,
            Moves = (limb, anim, f) =>
            {
                var rate = anim switch { Anim.Fuite => 2.6f, Anim.Marche or Anim.Vol => 1.5f, Anim.Sommeil => 0.4f, _ => 0.8f };
                var amp = anim switch { Anim.Fuite => 0.14f, Anim.Marche or Anim.Vol => 0.1f, Anim.Sommeil => 0.015f, _ => 0.05f };
                var k = limb == Limb.Tail ? 0 : limb is >= Limb.Tail2 and <= Limb.Tail9 ? limb - Limb.Tail2 + 1 : -1;
                if (k >= 0) return new LimbPose(MathF.Sin(f * rate - k * 0.75f) * amp, MathF.Sin(f * rate * 0.5f - k * 0.55f) * amp * 0.9f);
                var side = limb is Limb.LegFL or Limb.KneeFL ? -1 : 1;
                if (limb is Limb.LegFL or Limb.LegFR) return new LimbPose(0, 0, side * MathF.Sin(f * rate) * amp * 2.4f);
                if (limb is Limb.KneeFL or Limb.KneeFR) return new LimbPose(0, 0, side * MathF.Sin(f * rate - 0.9f) * amp * 2.2f);
                if (limb == Limb.Head)
                    return new LimbPose(anim == Anim.Sommeil ? -0.16f : MathF.Sin(f * rate + 1) * amp * 0.6f, MathF.Sin(f * rate * 0.5f + 1) * (anim == Anim.Curieux ? 0.25f : amp));
                if (limb == Limb.Neck2)
                    // Il rugit quand il charge.
                    return new LimbPose(anim == Anim.Sommeil ? 0.32f : anim == Anim.Fuite ? -0.2f - MathF.Sin(f * 2) * 0.12f : -MathF.Max(0, MathF.Sin(f * 0.7f)) * 0.14f, 0);
                return default(LimbPose);
            },
            Bob = (anim, f) => anim == Anim.Sommeil ? 0.1f + MathF.Sin(f * 0.8f) * 0.1f : 0.6f + MathF.Sin(f * 0.8f) * 0.5f,
        };
    }
}
