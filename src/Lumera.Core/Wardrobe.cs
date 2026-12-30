using System.Numerics;

namespace Lumera.Core;

/// <summary>Ce qu'on voit porté sur un Veilleur : le rang de chaque pièce (0 : rien).</summary>
public readonly record struct Worn(int Helmet, int Chest, int Legs, int Boots, int Cape, int Talisman)
{
    /// <summary>Tient dans un seul nombre, envoyé aux amis.</summary>
    public int Code => Helmet | Chest << 2 | Legs << 4 | Boots << 6 | Cape << 9 | Talisman << 12;

    /// <summary>Le contraire de <see cref="Code"/> ; un rang hors liste est ramené dedans.</summary>
    public static Worn From(int code) => new(
        code & 3, code >> 2 & 3, code >> 4 & 3,
        Math.Min(code >> 6 & 7, Gear.Bootses.Count), Math.Min(code >> 9 & 7, Gear.Capes.Count),
        Math.Min(code >> 12 & 7, Gear.Talismans.Count));

    public static Worn Of(Gear g) => new(g.Helmet, g.Chest, g.Legs, g.Boots, g.Cape, g.Talisman);
}

/// <summary>
/// Les parures portées : armures, bottes, capes et talismans en volumes, par-dessus la tenue du Veilleur.
/// Chaque pièce suit son membre ; la cape est en trois pans (Tail, Tail2, Tail3) qui volent.
/// </summary>
public static partial class Creatures
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), CreatureModel> Wardrobes = new();

    /// <summary>Le Veilleur de cette apparence, avec ce qu'il porte.</summary>
    public static CreatureModel Dressed(int look, Worn worn)
    {
        var v = Skin.From(look) is not null ? look : Math.Abs(look % Looks.Length);
        return worn.Code == 0 ? Get(Species.Veilleur, v) : Wardrobes.GetOrAdd((v, worn.Code), k => Watcher(k.Item1, Worn.From(k.Item2)));
    }

    /// <summary>Une pièce seule, sans veilleur dedans : pour l'icône du sac et l'objet tenu en main.</summary>
    public static IReadOnlyList<Tri> Piece(int item)
    {
        var m = new Model();
        var g = Gear.Of([item]);
        if (g.Helmet > 0)
        {
            WearHelmet(m, g.Helmet);
            // L'intérieur sombre : sans lui, le casque vide ressemble à un tabouret.
            m.Box(Limb.Head, At(0, 1.655f, 0.02f), At(0.375f, 0.18f, 0.31f), _ => 0x241820);
        }
        if (g.Chest > 0) WearChest(m, g.Chest, 0.46f, 1.3f, 0.3f);
        if (g.Legs > 0)
        {
            WearLegs(m, g.Legs, 0.46f, belted: false);
            // Le bassin, qui relie la ceinture aux deux jambes.
            m.Box(Limb.Body, At(0, 0.765f, 0), At(0.45f, 0.155f, 0.23f), Stuff(g.Legs));
            // Le cuir ne couvre que les cuisses : un pantalon sombre porte ses brides.
            if (g.Legs == 1)
                foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
                    m.Box(limb, At(side * 0.115f, 0.365f, 0), At(0.17f, 0.23f, 0.18f), Pelt.Solid(0x46291A, 0x341E12, 134));
        }
        if (g.Boots > 0)
        {
            WearBoots(m, g.Boots);
            // Sans jambe dedans, on voit l'entrée de la botte.
            var top = g.Boots switch { 1 => 0.282f, 2 => 0.3095f, 3 => 0.334f, _ => 0.372f };
            foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
                m.Box(limb, At(side * 0.115f, top, -0.005f), At(0.15f, 0.008f, 0.165f), _ => 0x241820);
        }
        if (g.Cape > 0) WearCape(m, g.Cape, armored: false);
        // Cordon raccourci : la pierre occupe presque toute l'image.
        if (g.Talisman > 0) WearTalisman(m, g.Talisman, armored: false, cordTop: 1.27f);
        // Les deux bottes s'écartent et se décalent d'un pas ; les jambières s'ouvrent un peu.
        var (apart, step) = g.Boots > 0 ? (0.05f, -0.11f) : g.Legs > 0 ? (0.022f, 0f) : (0f, 0f);
        if (apart == 0) return m.Tris;
        return [.. m.Tris.Select(t =>
        {
            var move = t.Limb == Limb.LegFL ? At(-apart, 0, step) : t.Limb == Limb.LegFR ? At(apart, 0, -step) : Vector3.Zero;
            return t with { A = t.A + move, B = t.B + move, C = t.C + move };
        })];
    }

    /// <summary>La cape qui vole et le vol plané ; null pour les gestes communs.</summary>
    private static LimbPose? WatcherPose(Limb limb, Anim anim, float f)
    {
        if (limb is Limb.Tail or Limb.Tail2 or Limb.Tail3)
        {
            var part = limb == Limb.Tail ? 0 : limb == Limb.Tail2 ? 1 : 2;
            // Une valeur négative soulève le pan vers l'arrière ; l'onde descend d'un pan à l'autre.
            var (lift, wave, speed) = anim switch
            {
                Anim.Marche => (part == 0 ? -0.26f : -0.05f, 0.04f + part * 0.02f, 6f),
                Anim.Fuite => (part == 0 ? -0.72f : -0.14f, 0.07f + part * 0.05f, 11f),
                Anim.Vol => (part == 0 ? -0.32f : -0.08f, 0.05f + part * 0.06f, 9f),
                _ => (part == 0 ? -0.02f : 0f, 0.012f + part * 0.006f, 1.4f),
            };
            return new(lift + MathF.Sin(f * speed - part * 1.2f) * wave, 0);
        }
        if (anim != Anim.Vol) return null;
        // En planant : les bras s'ouvrent, les jambes suivent.
        return limb switch
        {
            Limb.ArmL or Limb.ArmR => new(0.15f, 0, (limb == Limb.ArmL ? -1 : 1) * (1.15f + MathF.Sin(f * 3) * 0.05f)),
            Limb.LegFL or Limb.LegFR => new(-0.22f + MathF.Sin(f * 3 + (limb == Limb.LegFL ? 0 : 1.5f)) * 0.07f, 0),
            Limb.Head => new(0.5f, 0),
            _ => default(LimbPose),
        };
    }

    // ----- Les matières : 1 cuir cousu, 2 lunargent poli, 3 écaille rouge et or. -----

    private const int Brass = 0xD9B060, Stitch = 0xE0C088, SilverRim = 0xEEF6FF, ScaleGold = 0xE0AC48, Ember = 0xFF8A3A, SilverGem = 0x6CC8FF;

    private static Func<Pixel, Paint> Stuff(int rank, bool trim = true) => px =>
    {
        var rim = trim && (px.Y == 0 || px.Y == px.Rows - 1);
        switch (rank)
        {
            case 1:
                if (rim) return 0x5C3822;
                if (trim && px.Y == 1 && px.X % 3 == 1 && px.Face is not (Face.Top or Face.Bottom)) return Stitch;
                return Pelt.Grain(px.X + (int)px.Face * 11, px.Y, 131, 6) switch { 0 => 0x724628, 1 => 0x9C6842, _ => 0x8A5834 };
            case 2:
                if (rim) return SilverRim;
                var high = (px.Y + 0.5f) / px.Rows;
                if (px.Face == Face.Top) return 0xC4D8F0;
                if (px.Face == Face.Bottom) return 0x4E6288;
                if (px.X == px.Columns / 4 && px.Columns > 3) return 0xDCEAFA;
                return high > 0.68f ? 0xB6CCE8 : high < 0.3f ? 0x6C86AE : 0x8EA8CC;
            default:
                if (rim) return ScaleGold;
                return Pelt.Scales(px.X + (int)px.Face * 3, px.Y, 0xA42434, 0xD0444A, 0x68121E);
        }
    };

    /// <summary>La couleur d'un métal de bordure, assortie à la matière.</summary>
    private static int Edge(int rank) => rank switch { 1 => Brass, 2 => SilverRim, _ => ScaleGold };

    // ----- La tête -----

    private static void WearHelmet(Model m, int rank)
    {
        var stuff = Stuff(rank);
        var plain = Stuff(rank, trim: false);
        var edge = Edge(rank);
        m.Box(Limb.Head, At(0, 1.79f, 0.015f), At(0.445f, 0.09f, 0.43f), plain);
        m.Box(Limb.Head, At(0, 1.645f, 0.21f), At(0.445f, 0.22f, 0.06f), stuff);
        foreach (var side in (float[])[-1, 1])
        {
            m.Box(Limb.Head, At(side * 0.212f, 1.645f, 0.045f), At(0.045f, 0.22f, 0.33f), stuff);
            // Les pattes qui descendent devant l'oreille.
            m.Box(Limb.Head, At(side * 0.205f, rank == 1 ? 1.52f : 1.525f, -0.1f), At(0.045f, rank == 1 ? 0.09f : 0.14f, rank == 1 ? 0.1f : 0.12f), stuff);
        }
        switch (rank)
        {
            case 1: // La capuche : une pointe souple, un ourlet cousu et sa lanière.
                m.Box(Limb.Head, At(0, 1.845f, 0.09f), At(0.3f, 0.045f, 0.3f), plain);
                m.Box(Limb.Head, At(0, 1.82f, 0.25f), At(0.16f, 0.09f, 0.05f), plain);
                m.Box(Limb.Head, At(0, 1.755f, -0.205f), At(0.45f, 0.055f, 0.035f), stuff);
                m.Box(Limb.Head, At(0.13f, 1.755f, -0.228f), At(0.045f, 0.045f, 0.015f), _ => Brass);
                break;
            case 2: // Le heaume : un bandeau clair, une crête et une pierre bleue.
                m.Box(Limb.Head, At(0, 1.845f, 0.015f), At(0.34f, 0.04f, 0.33f), plain);
                m.Box(Limb.Head, At(0, 1.755f, -0.205f), At(0.455f, 0.055f, 0.035f), stuff);
                m.Box(Limb.Head, At(0, 1.885f, 0.035f), At(0.045f, 0.075f, 0.34f), px => px.Y >= px.Rows - 1 ? SilverRim : 0x8EA8CC);
                m.Box(Limb.Head, At(0, 1.76f, -0.228f), At(0.075f, 0.075f, 0.015f), _ => edge);
                m.Box(Limb.Head, At(0, 1.76f, -0.238f), At(0.04f, 0.045f, 0.012f), _ => new Paint(SilverGem, true));
                m.Box(Limb.Head, At(0, 1.515f, 0.205f), At(0.4f, 0.055f, 0.075f), stuff);
                break;
            default: // Le heaume d'écaille : front d'or, braise, deux cornes couchées.
                m.Box(Limb.Head, At(0, 1.755f, -0.205f), At(0.46f, 0.05f, 0.035f), _ => ScaleGold);
                m.Box(Limb.Head, At(0, 1.715f, -0.215f), At(0.07f, 0.05f, 0.02f), _ => ScaleGold);
                m.Box(Limb.Head, At(0, 1.762f, -0.23f), At(0.05f, 0.05f, 0.015f), _ => new Paint(Ember, true));
                foreach (var side in (float[])[-1, 1])
                {
                    m.Box(Limb.Head, At(side * 0.232f, 1.765f, 0.02f), At(0.05f, 0.11f, 0.11f), _ => ScaleGold);
                    m.Beam(Limb.Head, At(side * 0.24f, 1.765f, 0.02f), At(side * 0.29f, 1.87f, 0.13f), 0.075f, 0.075f, Pelt.Solid(0x5A1824, 0x3C0E18, 61));
                    m.Beam(Limb.Head, At(side * 0.29f, 1.87f, 0.13f), At(side * 0.3f, 1.92f, 0.27f), 0.05f, 0.05f, Pelt.Solid(0xF0D8B0, 0xC8A878, 62));
                    m.Beam(Limb.Head, At(side * 0.3f, 1.92f, 0.27f), At(side * 0.29f, 2.0f, 0.34f), 0.028f, 0.028f, _ => ScaleGold);
                }
                for (var i = 0; i < 4; i++)
                    m.Box(Limb.Head, At(0, 1.855f - i * 0.012f, -0.13f + i * 0.1f), At(0.035f, 0.065f, 0.06f), px => px.Y >= px.Rows - 1 ? ScaleGold : 0x7A1624);
                break;
        }
    }

    // ----- Le torse et les bras -----

    private static void WearChest(Model m, int rank, float width, float shoulderY, float shoulderX)
    {
        var stuff = Stuff(rank);
        var plain = Stuff(rank, trim: false);
        var edge = Edge(rank);
        var w = width + 0.035f;
        m.Box(Limb.Body, At(0, 1.13f, 0), At(w, 0.47f, 0.305f), px =>
        {
            var middle = Math.Abs(px.X - (px.Columns - 1) / 2f);
            // Le gilet reste ouvert sur la tunique, lacé en bas.
            if (rank == 1 && px.Face == Face.Near)
            {
                var opening = 0.6f + Math.Max(0, px.Y - px.Rows + 8) * 0.55f;
                if (middle < opening) return px.Y % 3 == 1 && px.Y < px.Rows - 8 ? Stitch : Paint.Empty;
                if (middle < opening + 1) return Stitch;
            }
            if (rank == 3 && px.Face == Face.Near && px.Y is > 1 and < 9 && middle < 4.5f && px.Y % 3 == (int)middle % 3) return new(Ember, true);
            return stuff(px);
        });
        // La taille : ceinture de cuir, ou lames qui se recouvrent.
        if (rank == 1)
        {
            m.Box(Limb.Body, At(0, 0.865f, 0), At(w + 0.02f, 0.085f, 0.32f), Pelt.Solid(0x5C3822, 0x46291A, 132));
            m.Box(Limb.Body, At(0, 0.865f, -0.168f), At(0.11f, 0.09f, 0.022f), px => px.X is > 0 and < 3 && px.Y is > 0 and < 2 ? 0x5C3822 : Brass);
        }
        else
        {
            m.Box(Limb.Body, At(0, 0.875f, 0), At(w + 0.01f, 0.065f, 0.318f), stuff);
            m.Box(Limb.Body, At(0, 0.815f, 0), At(w + 0.04f, 0.075f, 0.335f), stuff);
            m.Box(Limb.Body, At(0, 0.875f, -0.17f), At(0.09f, 0.07f, 0.022f), _ => edge);
            // Le gorgerin.
            m.Box(Limb.Body, At(0, 1.375f, 0), At(0.29f, 0.05f, 0.31f), stuff);
        }
        if (rank == 2)
        {
            m.Box(Limb.Body, At(0, 1.11f, -0.166f), At(0.045f, 0.34f, 0.028f), px => px.X == 0 ? SilverRim : 0x8EA8CC);
            m.Box(Limb.Body, At(0, 1.25f, -0.178f), At(0.085f, 0.085f, 0.015f), _ => SilverRim);
            m.Box(Limb.Body, At(0, 1.25f, -0.19f), At(0.045f, 0.045f, 0.012f), _ => new Paint(SilverGem, true));
        }
        if (rank == 3)
        {
            // Un col en V d'or qui porte le cœur de braise.
            foreach (var side in (float[])[-1, 1])
                m.Beam(Limb.Body, At(side * 0.17f, 1.34f, -0.163f), At(0, 1.21f, -0.17f), 0.045f, 0.025f, _ => ScaleGold);
            m.Box(Limb.Body, At(0, 1.2f, -0.175f), At(0.095f, 0.095f, 0.025f), _ => ScaleGold);
            m.Box(Limb.Body, At(0, 1.2f, -0.192f), At(0.055f, 0.055f, 0.015f), px => new Paint(px.X == 0 && px.Y == 1 ? 0xFFE9A8 : Ember, true));
        }

        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var x = side * shoulderX;
            Vector3 elbow = At(x * 1.1f, shoulderY - 0.23f, 0.01f), wrist = At(x * 1.19f, shoulderY - 0.45f, -0.01f);
            // La manche de la pièce, du coude au poignet : brassard.
            m.Beam(limb, Vector3.Lerp(elbow, wrist, 0.2f), Vector3.Lerp(elbow, wrist, 0.88f), 0.152f, 0.152f, stuff);
            if (rank == 1)
            {
                m.Box(limb, At(x * 1.02f, 1.355f, 0), At(0.175f, 0.085f, 0.315f), stuff);
                m.Box(limb, At(x * 1.02f, 1.402f, 0), At(0.05f, 0.015f, 0.05f), _ => Brass);
                continue;
            }
            // Le haut du bras, le coude et l'épaulière à lames.
            m.Beam(limb, At(x, shoulderY - 0.02f, 0), Vector3.Lerp(At(x, shoulderY - 0.02f, 0), elbow, 0.8f), 0.154f, 0.154f, plain);
            m.Box(limb, elbow + At(side * 0.01f, 0, 0.015f), At(0.168f, 0.075f, 0.168f), stuff);
            m.Box(limb, At(x * 1.04f, 1.375f, 0), At(0.2f, 0.095f, 0.335f), stuff);
            m.Box(limb, At(x * 1.14f, 1.3f, 0), At(0.18f, 0.075f, 0.3f), stuff);
            if (rank == 2)
            {
                m.Box(limb, At(x * 1.02f, 1.43f, 0), At(0.13f, 0.03f, 0.23f), plain);
                continue;
            }
            m.Box(limb, At(x * 1.2f, 1.23f, 0), At(0.15f, 0.07f, 0.25f), stuff);
            m.Box(limb, At(x * 1.04f, 1.43f, 0), At(0.15f, 0.035f, 0.26f), _ => ScaleGold);
            // Trois pointes relevées sur chaque épaule.
            for (var i = -1; i <= 1; i++)
            {
                var foot = At(x * 1.12f, 1.42f, i * 0.09f);
                var tip = foot + At(side * 0.07f, 0.1f - Math.Abs(i) * 0.025f, i * 0.02f);
                m.Beam(limb, foot, Vector3.Lerp(foot, tip, 0.6f), 0.048f, 0.048f, Pelt.Solid(0x5A1824, 0x3C0E18, 63 + i));
                m.Beam(limb, Vector3.Lerp(foot, tip, 0.6f), tip, 0.028f, 0.028f, _ => 0xF0D8B0);
            }
        }
    }

    // ----- Les jambes -----

    private static void WearLegs(Model m, int rank, float width, bool belted)
    {
        var stuff = Stuff(rank);
        var plain = Stuff(rank, trim: false);
        var edge = Edge(rank);
        var w = width + 0.04f;
        if (!belted) m.Box(Limb.Body, At(0, 0.865f, 0), At(w, 0.075f, 0.3f), Pelt.Solid(0x46291A, 0x341E12, 133));
        // Deux basques courtes sur les hanches, qui ne gênent pas le pas.
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Body, At(side * (w / 2), 0.755f, 0), At(0.05f, 0.155f, 0.22f), stuff);
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.115f;
            m.Box(limb, At(x, 0.58f, 0), At(0.198f, 0.21f, 0.212f), stuff);
            if (rank == 1)
            {
                m.Box(limb, At(x, 0.43f, -0.1f), At(0.13f, 0.11f, 0.045f), stuff);
                m.Box(limb, At(x, 0.43f, -0.128f), At(0.035f, 0.035f, 0.015f), _ => Brass);
                m.Box(limb, At(x, 0.43f, 0), At(0.182f, 0.035f, 0.192f), _ => 0x46291A);
                m.Box(limb, At(x, 0.29f, 0), At(0.182f, 0.035f, 0.192f), _ => 0x46291A);
                continue;
            }
            m.Box(limb, At(x, 0.33f, 0), At(0.2f, 0.25f, 0.214f), stuff);
            m.Box(limb, At(x, 0.335f, -0.112f), At(0.035f, 0.2f, 0.018f), _ => edge);
            // La genouillère.
            m.Box(limb, At(x, 0.45f, -0.115f), At(0.15f, 0.115f, 0.055f), rank == 3 ? _ => ScaleGold : plain);
            m.Box(limb, At(x, 0.45f, -0.148f), At(0.07f, 0.06f, 0.022f), _ => rank == 3 ? 0x7A1624 : SilverRim);
            if (rank == 3)
            {
                m.Beam(limb, At(x, 0.47f, -0.15f), At(x, 0.54f, -0.21f), 0.035f, 0.035f, _ => 0xF0D8B0);
                m.Box(limb, At(x + side * 0.102f, 0.58f, 0), At(0.012f, 0.035f, 0.13f), _ => new Paint(Ember, true));
            }
        }
    }

    // ----- Les bottes -----

    private static void WearBoots(Model m, int rank)
    {
        var (main, shade, sole, trim, top) = rank switch
        {
            1 => (0x9A5E34, 0x7C4A28, 0x3A2416, 0xD9B878, 0.27f),
            2 => (0x8FB4E0, 0x6C8CBC, 0x3A5A90, 0xF5FAFF, 0.3f),
            3 => (0x6C8CC8, 0x54709C, 0x38486C, 0xF5ECD9, 0.3f),
            _ => (0xB0202C, 0x841420, 0x2A0C14, 0xFFB648, 0.35f),
        };
        var skin = Pelt.Solid(main, shade, 140 + rank);
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.115f;
            m.Box(limb, At(x, (top + 0.03f) / 2, -0.005f), At(0.215f, top - 0.03f, 0.232f), skin);
            m.Box(limb, At(x, 0.078f, -0.148f), At(0.195f, 0.095f, 0.095f), skin);
            m.Box(limb, At(x, 0.018f, -0.045f), At(0.222f, 0.036f, 0.32f), _ => sole);
            switch (rank)
            {
                case 1: // Revers cousu et bride à boucle.
                    m.Box(limb, At(x, top - 0.02f, -0.005f), At(0.228f, 0.06f, 0.245f), px => px.Y == 0 && px.X % 3 == 1 ? trim : 0xB07844);
                    m.Box(limb, At(x, 0.125f, -0.005f), At(0.225f, 0.035f, 0.242f), _ => sole);
                    m.Box(limb, At(x + side * 0.115f, 0.125f, -0.04f), At(0.015f, 0.05f, 0.05f), _ => Brass);
                    break;
                case 2: // Des lames de métal jusqu'au bout pointu.
                    m.Box(limb, At(x, top - 0.01f, -0.005f), At(0.228f, 0.035f, 0.245f), _ => trim);
                    foreach (var z in (float[])[-0.135f, -0.175f]) m.Box(limb, At(x, 0.128f, z), At(0.2f, 0.018f, 0.022f), _ => trim);
                    m.Box(limb, At(x, 0.058f, -0.215f), At(0.11f, 0.055f, 0.05f), _ => trim);
                    m.Box(limb, At(x, top - 0.07f, -0.126f), At(0.045f, 0.045f, 0.016f), _ => new Paint(SilverGem, true));
                    break;
                case 3: // Col de fourrure claire et petites ailes de pierre-plume.
                    m.Box(limb, At(x, top, -0.005f), At(0.245f, 0.065f, 0.26f), Pelt.Solid(trim, 0xD4C8AC, 144));
                    for (var i = 0; i < 3; i++)
                    {
                        var from = At(x + side * 0.115f, 0.1f + i * 0.045f, -0.03f + i * 0.01f);
                        m.Beam(limb, from, from + At(side * 0.04f, 0.07f + i * 0.02f, 0.11f + i * 0.02f), 0.018f, 0.038f, _ => new Paint(0xE4F4FF, true));
                    }
                    m.Box(limb, At(x, 0.075f, -0.198f), At(0.1f, 0.05f, 0.015f), _ => trim);
                    break;
                default: // Carmines : ganse d'or, filet de braise, bout ferré et ergot.
                    m.Box(limb, At(x, top - 0.005f, -0.005f), At(0.232f, 0.04f, 0.248f), _ => trim);
                    m.Box(limb, At(x, top - 0.075f, -0.005f), At(0.224f, 0.02f, 0.242f), _ => new Paint(Ember, true));
                    m.Box(limb, At(x, 0.062f, -0.2f), At(0.165f, 0.062f, 0.035f), _ => trim);
                    m.Box(limb, At(x, 0.17f, -0.126f), At(0.05f, 0.11f, 0.016f), _ => trim);
                    m.Beam(limb, At(x, 0.09f, 0.11f), At(x, 0.19f, 0.2f), 0.04f, 0.035f, _ => trim);
                    break;
            }
        }
    }

    // ----- La cape -----

    /// <summary>Le bas de chaque cape, de gauche à droite : de plus en plus long et découpé.</summary>
    private static Vector2[] Hem(int rank) => rank switch
    {
        1 => [new(-0.36f, 0.45f), new(-0.22f, 0.52f), new(-0.11f, 0.44f), new(0, 0.52f), new(0.11f, 0.44f), new(0.22f, 0.52f), new(0.36f, 0.45f)],
        2 => [new(-0.37f, 0.45f), new(-0.24f, 0.36f), new(-0.12f, 0.43f), new(0, 0.33f), new(0.12f, 0.43f), new(0.24f, 0.36f), new(0.37f, 0.45f)],
        3 => [new(-0.38f, 0.33f), new(-0.29f, 0.5f), new(-0.18f, 0.27f), new(-0.09f, 0.45f), new(0, 0.22f), new(0.09f, 0.45f), new(0.18f, 0.27f),
              new(0.29f, 0.5f), new(0.38f, 0.33f)],
        _ => [new(-0.42f, 0.24f), new(-0.31f, 0.4f), new(-0.22f, 0.21f), new(-0.12f, 0.37f), new(0, 0.16f), new(0.12f, 0.37f), new(0.22f, 0.21f),
              new(0.31f, 0.4f), new(0.42f, 0.24f)],
    };

    private static float CapeHalf(float y) => 0.25f + (1.37f - y) * 0.135f;

    /// <summary>La profondeur de la cape à cette hauteur : elle s'écarte un peu du dos en descendant.</summary>
    private static float CapeDepth(float y) => 0.2f + (1.37f - y) * 0.11f;

    private static float HemAt(Vector2[] hem, float x)
    {
        for (var i = 1; i < hem.Length; i++)
            if (x <= hem[i].X)
                return float.Lerp(hem[i - 1].Y, hem[i].Y, Math.Clamp((x - hem[i - 1].X) / (hem[i].X - hem[i - 1].X), 0, 1));
        return hem[^1].Y;
    }

    /// <summary>La couleur d'un point de la cape ; « side » et « low » : sa distance au côté et au bas.</summary>
    private static Paint CapeCloth(int rank, Vector2 p, float side, float low)
    {
        var fold = (int)MathF.Floor((p.X / (1.75f - p.Y) + 1) * 12);
        var grain = Pelt.Grain((int)MathF.Floor(p.X * 32), (int)MathF.Floor(p.Y * 32), 150 + rank, 9) == 0;
        var emblem = Vector2.Distance(p, new(0, 1.02f));
        var edge = MathF.Min(side, low);
        switch (rank)
        {
            case 1: // De nuit, bordée du fil des Veilleurs.
                if (edge < 0.033f) return new(0x38E8D0, true);
                if (emblem < 0.03f || emblem is > 0.072f and < 0.1f) return new(0x8FFFF0, true);
                return fold % 3 == 0 ? 0x223C62 : grain ? 0x3A5A8C : 0x2B4A78;
            case 2: // Lunargent : large galon clair et croissant de lune.
                if (edge < 0.04f) return 0xE4F0FF;
                if (edge < 0.062f) return 0x4A68A0;
                if (emblem < 0.11f && Vector2.Distance(p, new(0.045f, 1.06f)) > 0.092f) return new(0xF5FAFF, true);
                if (Vector2.Distance(p, new(0.06f, 1.08f)) < 0.024f) return new(SilverGem, true);
                return fold % 3 == 0 ? 0x7294C4 : grain ? 0xB0CCEC : 0x8FB4E0;
            case 3: // Cristal : des facettes, et des éclats qui luisent vers le bas.
                if (edge < 0.028f) return new(0xC8FFFF, true);
                var facet = ((int)MathF.Floor((p.X + p.Y) * 8) + (int)MathF.Floor((p.X - p.Y) * 8) & 3);
                if (MathF.Abs(p.X) * 1.5f + MathF.Abs(p.Y - 1.02f) < 0.15f)
                    return new(MathF.Abs(p.X) * 1.5f + MathF.Abs(p.Y - 1.02f) < 0.08f ? 0xC8FFFF : 0x58E8F8, true);
                if (low < 0.3f && facet == 1 && Pelt.Grain((int)MathF.Floor(p.X * 14), (int)MathF.Floor(p.Y * 14), 155, 2) == 0) return new(0x58E8F8, true);
                return facet switch { 0 => 0x4E2A84, 1 => 0x8250C4, 2 => 0x6A3AA8, _ => 0x5C3296 };
            default: // Carmine : galon d'or, ailes de feu et flammes qui montent de l'ourlet.
                var flame = 0.1f + 0.075f * MathF.Abs(MathF.Sin(p.X * 19)) + 0.03f * MathF.Sin(p.X * 53);
                if (low < 0.035f) return new(0xFFE9A8, true);
                if (low < flame * 0.6f) return new(0xFFB040, true);
                if (low < flame) return new(0xE8601C, true);
                if (side < 0.025f) return 0x7C1422;
                if (side < 0.058f) return (int)MathF.Floor(p.Y * 16) % 3 == 0 ? 0x9A7030 : ScaleGold;
                if (emblem < 0.045f) return new(emblem < 0.022f ? 0xFFE9A8 : Ember, true);
                var ax = MathF.Abs(p.X);
                if (ax is > 0.03f and < 0.2f && (MathF.Abs(p.Y - (0.99f + ax * 0.85f)) < 0.019f ||
                    MathF.Abs(p.Y - (0.93f + ax * 0.6f)) < 0.016f && ax < 0.16f)) return ScaleGold;
                return fold % 3 == 0 ? 0x841622 : grain ? 0xC83038 : 0xB0202C;
        }
    }

    private static void WearCape(Model m, int rank, bool armored)
    {
        var hem = Hem(rank);
        var up = Vector3.Normalize(At(0, 1, -0.11f));
        // Trois pans, qui se recouvrent un peu pour ne pas s'ouvrir aux pliures.
        foreach (var (limb, top, bottom) in ((Limb, float, float)[])[(Limb.Tail, 1.37f, 1.03f), (Limb.Tail2, 1.06f, 0.72f), (Limb.Tail3, 0.75f, 0f)])
        {
            m.Pivots[limb] = At(0, top == 1.37f ? top : top - 0.03f, CapeDepth(top));
            List<Vector2> outline = [new(-CapeHalf(top), top), new(CapeHalf(top), top)];
            if (bottom > 0) outline.AddRange([new(CapeHalf(bottom), bottom), new(-CapeHalf(bottom), bottom)]);
            else
                for (var i = hem.Length - 1; i >= 0; i--) outline.Add(hem[i]);
            m.Sheet(limb, At(0, 0, CapeDepth(0)), Vector3.UnitX, up, [.. outline],
                (p, _) => CapeCloth(rank, p, CapeHalf(p.Y) - MathF.Abs(p.X), p.Y - HemAt(hem, p.X)));
        }
        var (main, shade, clasp) = rank switch
        {
            1 => (0x2B4A78, 0x223C62, 0xD9C878), 2 => (0x8FB4E0, 0x7294C4, 0xF5FAFF),
            3 => (0x6A3AA8, 0x4E2A84, 0xC8FFFF), _ => (0xB0202C, 0x841622, ScaleGold),
        };
        var cloth = Pelt.Solid(main, shade, 156);
        // Le col roulé, les deux agrafes et les brides par-dessus les épaules.
        m.Beam(Limb.Body, At(-0.22f, 1.365f, 0.185f), At(0.22f, 1.365f, 0.185f), 0.085f, 0.075f, cloth);
        var front = armored ? -0.168f : -0.15f;
        foreach (var side in (float[])[-1, 1])
        {
            m.Beam(Limb.Body, At(side * 0.175f, 1.4f, 0.19f), At(side * 0.175f, 1.4f, front + 0.01f), 0.05f, 0.022f, cloth);
            m.Box(Limb.Body, At(side * 0.175f, 1.36f, front - 0.008f), At(0.07f, 0.07f, 0.022f), _ => clasp);
            m.Box(Limb.Body, At(side * 0.175f, 1.36f, front - 0.022f), At(0.03f, 0.03f, 0.012f),
                _ => new Paint(rank switch { 1 => 0x38E8D0, 2 => SilverGem, 3 => 0x58E8F8, _ => Ember }, true));
        }
    }

    // ----- Le talisman -----

    private static void WearTalisman(Model m, int rank, bool armored, float cordTop = 1.385f)
    {
        var z = armored ? -0.2f : -0.165f;
        var cord = rank switch { 1 => 0x5A3820, 2 => 0xD8E8FF, 3 => 0xD8A838, _ => 0xC8B058 };
        foreach (var side in (float[])[-1, 1])
            m.Beam(Limb.Body, At(side * (cordTop > 1.3f ? 0.1f : 0.06f), cordTop, z + 0.012f), At(side * 0.012f, 1.19f, z), 0.016f, 0.016f, _ => cord);
        void Stone(float x, float y, float deep, float w, float h, int color, bool glow = false) =>
            m.Box(Limb.Body, At(x, y, z - deep), At(w, h, 0.022f), _ => new Paint(color, glow));
        const float Y = 1.14f;
        switch (rank)
        {
            case 1: // Un disque de cuir et son croc.
                Stone(0, Y, 0, 0.1f, 0.1f, 0xA86C3C);
                Stone(0, Y, 0.008f, 0.066f, 0.066f, 0x6A422C);
                m.Beam(Limb.Body, At(0.01f, Y + 0.025f, z - 0.024f), At(-0.012f, Y - 0.05f, z - 0.024f), 0.024f, 0.018f, _ => 0xF0E4C8);
                break;
            case 2: // Un losange d'argent à pierre bleue.
                m.Beam(Limb.Body, At(0, Y + 0.08f, z), At(0, Y - 0.08f, z), 0.045f, 0.022f, _ => 0xC8D8F4);
                Stone(0, Y, 0.002f, 0.11f, 0.05f, 0xE4F0FF);
                Stone(0, Y, 0.016f, 0.055f, 0.06f, 0x2A8AE8, true);
                Stone(-0.012f, Y + 0.013f, 0.028f, 0.018f, 0.018f, 0xD8F4FF, true);
                break;
            case 3: // L'ambre dans sa couronne de perles.
                for (var i = 0; i < 8; i++)
                {
                    var a = i / 8f * MathF.Tau;
                    Stone(MathF.Cos(a) * 0.062f, Y + MathF.Sin(a) * 0.062f, 0, 0.034f, 0.034f, i % 2 == 0 ? 0xFFD658 : 0x58E8F8, i % 2 == 1);
                }
                Stone(0, Y, 0.006f, 0.092f, 0.092f, 0xD87818);
                Stone(0, Y, 0.018f, 0.058f, 0.058f, 0xFFA828, true);
                Stone(-0.014f, Y + 0.014f, 0.03f, 0.022f, 0.022f, 0xFFF0B0, true);
                break;
            default: // La braise : une grande monture d'or à quatre griffes.
                Stone(0, Y, 0, 0.135f, 0.095f, 0xC8B058);
                Stone(0, Y, -0.001f, 0.095f, 0.135f, 0xC8B058);
                Stone(0, Y, 0.012f, 0.09f, 0.09f, 0xA82430);
                Stone(0, Y, 0.024f, 0.052f, 0.052f, Ember, true);
                Stone(-0.011f, Y + 0.011f, 0.035f, 0.02f, 0.02f, 0xFFE9A8, true);
                foreach (var (x, y) in ((float, float)[])[(0, 0.082f), (0, -0.082f), (0.082f, 0), (-0.082f, 0)])
                    Stone(x, Y + y, 0.008f, 0.032f, 0.032f, 0xF5ECD9);
                break;
        }
    }
}

/// <summary>Les tenues complètes, une par rang : pour la galerie et les essais.</summary>
public static class Outfits
{
    public static readonly IReadOnlyList<(string Name, Worn Worn)> Sets =
    [
        ("de cuir", new(1, 1, 1, 1, 1, 1)),
        ("de lunargent", new(2, 2, 2, 2, 2, 2)),
        ("de cristal et d'ambre", new(2, 2, 2, 3, 3, 3)),
        ("d'écaille et carmine", new(3, 3, 3, 4, 4, 4)),
    ];
}
