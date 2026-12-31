using System.Numerics;

namespace Lumera.Core;

/// <summary>Le métier d'un Martelin.</summary>
public enum DwarfJob { Mineur, Forgeron, Marchand, Habitant }

/// <summary>
/// Les Martelins : treize apparences. Le numéro d'apparence dit le métier (et, pour un marchand, ce qu'il
/// vend) : l'hôte et les invités le tirent tous du numéro de la créature, sans rien envoyer de plus.
/// </summary>
public static class Martelins
{
    public const int Looks = 13;
    public const int Miners = 0, Smiths = 3, Merchants = 5, Citizens = 9;

    public static DwarfJob JobOf(int look) =>
        look < Smiths ? DwarfJob.Mineur : look < Merchants ? DwarfJob.Forgeron : look < Citizens ? DwarfJob.Marchand : DwarfJob.Habitant;

    /// <summary>Ce que vend ce marchand (Aucun pour les autres).</summary>
    public static DwarfGoods GoodsOf(int look) =>
        JobOf(look) == DwarfJob.Marchand ? (DwarfGoods)((int)DwarfGoods.Minerais + look - Merchants) : DwarfGoods.Aucun;

    public static string Title(int look) => JobOf(look) switch
    {
        DwarfJob.Mineur => "Mineur martelin",
        DwarfJob.Forgeron => "Forgeron martelin",
        DwarfJob.Marchand => GoodsOf(look) switch
        {
            DwarfGoods.Minerais => "Négociant en minerais", DwarfGoods.Outils => "Outilleuse",
            DwarfGoods.Lampes => "Lampiste", _ => "Tavernière",
        },
        _ => "Martelin",
    };

    /// <summary>La durée d'un coup de pioche ou de marteau, et l'instant (de 0 à 1) où il porte.</summary>
    public const double SwingSeconds = 1.3, Impact = 0.7;

    /// <summary>Vrai si le coup a porté entre ces deux instants de l'animation de travail.</summary>
    public static bool Struck(double before, double after) =>
        Math.Floor(after / SwingSeconds - Impact) > Math.Floor(before / SwingSeconds - Impact);
}

public static partial class Creatures
{
    private sealed record Dwarf(bool Woman, int Skin, int Hair, int Light, int Coat, int Trim, int Beard, int Headgear);

    // Barbe : 0 aucune, 1 deux tresses, 2 une grosse tresse, 3 fourchue, 4 courte.
    // Coiffe : 0 casque à lanterne, 1 bandeau, 2 chapeau, 3 capuchon, 4 nu (chignon ou crâne).
    private static Dwarf[] Dwarfs =>
    [
        // Les mineurs.
        new(false, 0xD8A880, 0x8A3A1C, 0xB0542C, 0x3E4A58, 0xC8703C, 1, 0),
        new(false, 0x9A6A4C, 0x1C1418, 0x342830, 0x4A4030, 0x8A8E98, 3, 0),
        new(true, 0xE8C0A0, 0xB8702C, 0xD89444, 0x4A3C4C, 0xC8703C, 0, 0),
        // Les forgerons.
        new(false, 0xC89070, 0x2C2228, 0x4A3C40, 0x5A2C22, 0x8A8E98, 2, 4),
        new(true, 0x8A5A40, 0x14121C, 0x2C2838, 0x6A3422, 0xC8703C, 0, 1),
        // Les marchands : minerais, outils, lampes, vivres.
        new(false, 0xE8C4A4, 0xA8A8B4, 0xD4D4DE, 0x2C3C66, 0xF0B840, 1, 2),
        new(true, 0xD8A880, 0x5A2814, 0x80401E, 0x2E5A44, 0xF0B840, 0, 1),
        new(false, 0xB87C58, 0x4A2E20, 0x6A4430, 0x5C2C5C, 0xF0B840, 2, 3),
        new(true, 0xF0CCB0, 0xC8983C, 0xE8BC5C, 0x8A2C34, 0xE8E0D0, 0, 4),
        // Les habitants.
        new(false, 0xD8A880, 0xD8D8E0, 0xF2F2F6, 0x44546C, 0x8A8E98, 3, 4),
        new(true, 0xC89470, 0x6A2C18, 0x944024, 0x1E5C68, 0xC8703C, 0, 4),
        new(false, 0xE8C9A8, 0x8A6A2C, 0xAC8C44, 0x3C5030, 0xC8703C, 4, 3),
        new(true, 0x7A4A34, 0x18101C, 0x2E2036, 0x6A4A28, 0xF0B840, 0, 2),
    ];

    private static CreatureModel Martelin(int variant = 0)
    {
        variant = Math.Abs(variant % Martelins.Looks);
        var d = Dwarfs[variant];
        var job = Martelins.JobOf(variant);
        const int Leather = 0x7A4E30, LeatherDark = 0x55341F, Iron = 0x5A5862, Steel = 0x9A9CA8, Wood = 0x8A5E38, Trousers = 0x2E2A32,
            Boot = 0x3A2A22, Sole = 0x1E1612;
        var shade = Pelt.Tone(d.Skin, 0.78f);
        var m = new Model();
        var coat = Cloth(d.Coat, Pelt.Tone(d.Coat, 0.8f), Pelt.Tone(d.Coat, 1.2f), 71);
        var leather = Pelt.Solid(Leather, LeatherDark, 72);
        var iron = Pelt.Solid(Iron, 0x45434E, 73);
        Func<Pixel, Paint> hair = px => Pelt.Grain(px.X + (int)px.Face * 7, px.Y / 2, 74, 3) == 0 ? d.Light : d.Hair;
        var metal = Pelt.Solid(d.Trim, Pelt.Tone(d.Trim, 0.75f), 75);

        // ----- Le corps : large, trapu, ceinturé. -----
        m.Pivots[Limb.Body] = At(0, 0.6f, 0);
        var wide = d.Woman ? 0.48f : 0.54f;
        m.Box(Limb.Body, At(0, 0.47f, 0), At(wide - 0.06f, 0.14f, 0.3f), coat);
        m.Box(Limb.Body, At(0, 0.76f, 0), At(wide, 0.44f, 0.33f), px =>
            px.Face == Face.Near && Math.Abs(px.X - (px.Columns - 1) / 2f) < 1 && px.Y % 4 == 1 ? d.Trim : coat(px));
        m.Box(Limb.Body, At(0, 0.56f, 0), At(wide + 0.02f, 0.09f, 0.35f), leather);
        m.Box(Limb.Body, At(0, 0.56f, -0.18f), At(0.13f, 0.11f, 0.03f), metal);
        foreach (var side in (float[])[-1, 1])
        {
            // Les épaules.
            m.Box(Limb.Body, At(side * wide / 2, 0.93f, 0), At(0.16f, 0.14f, 0.34f), job is DwarfJob.Mineur ? leather : coat);
            m.Box(Limb.Body, At(side * wide / 2, 1.005f, 0), At(0.1f, 0.025f, 0.2f), metal);
        }
        if (d.Woman && job is DwarfJob.Habitant or DwarfJob.Marchand)
        {
            // La jupe longue et son ourlet.
            m.Box(Limb.Body, At(0, 0.42f, 0), At(0.56f, 0.18f, 0.4f), coat);
            m.Box(Limb.Body, At(0, 0.29f, 0), At(0.6f, 0.1f, 0.43f), px => px.Y < 2 ? d.Trim : coat(px));
        }
        if (job is DwarfJob.Mineur or DwarfJob.Forgeron || variant == Martelins.Merchants + 3)
        {
            // Le tablier : de cuir à la mine et à la forge, de toile à la taverne.
            var apron = job == DwarfJob.Marchand ? Cloth(0xE4DCC8, 0xCCC2AC, 0xF4EEE0, 76) : job == DwarfJob.Forgeron ? Pelt.Solid(0x4A2E22, 0x341F16, 76) : leather;
            m.Box(Limb.Body, At(0, 0.6f, -0.18f), At(0.36f, 0.5f, 0.03f), px => px.Y is 6 or 7 && px.X > 1 && px.X < px.Columns - 2 ? LeatherDark : apron(px));
            foreach (var side in (float[])[-1, 1])
                m.Beam(Limb.Body, At(side * 0.14f, 0.84f, -0.175f), At(side * 0.2f, 1.0f, -0.12f), 0.045f, 0.025f, apron);
        }
        if (job == DwarfJob.Mineur)
        {
            // La hotte de minerai dans le dos.
            m.Box(Limb.Body, At(0, 0.76f, 0.27f), At(0.34f, 0.36f, 0.22f), px => px.Y >= px.Rows - 2 || px.X % 4 == 0 ? Iron : Wood);
            foreach (var (x, y, c) in ((float, float, int)[])[(-0.07f, 0.97f, 0x2A2830), (0.06f, 0.96f, 0xC8703C), (0.0f, 1.01f, 0xF0B840)])
                m.Box(Limb.Body, At(x, y, 0.27f), At(0.12f, 0.09f, 0.12f), Pelt.Solid(c, Pelt.Tone(c, 0.75f), 77));
        }
        if (variant == Martelins.Merchants + 1)
            // Les outils à la ceinture.
            foreach (var x in (float[])[-0.2f, 0.2f])
            {
                m.Box(Limb.Body, At(x, 0.44f, -0.19f), At(0.05f, 0.2f, 0.04f), _ => Wood);
                m.Box(Limb.Body, At(x, 0.53f, -0.19f), At(0.1f, 0.05f, 0.05f), _ => Steel);
            }
        if (job == DwarfJob.Marchand)
        {
            // La bourse et la chaîne d'or.
            m.Box(Limb.Body, At(0.24f, 0.46f, -0.14f), At(0.12f, 0.14f, 0.1f), leather);
            m.Beam(Limb.Body, At(-0.2f, 0.95f, -0.175f), At(0, 0.75f, -0.19f), 0.025f, 0.02f, _ => 0xF0B840);
            m.Beam(Limb.Body, At(0, 0.75f, -0.19f), At(0.2f, 0.95f, -0.175f), 0.025f, 0.02f, _ => 0xF0B840);
        }

        // ----- La tête. -----
        m.Pivots[Limb.Head] = At(0, 0.98f, 0);
        m.Box(Limb.Head, At(0, 1.15f, -0.01f), At(0.34f, 0.3f, 0.3f), px =>
        {
            if (px.Face == Face.Near)
            {
                var x = Math.Min(px.X, px.Columns - 1 - px.X);
                if (px.Y == 5 && x == 2) return 0xE4E0E2;
                if (px.Y == 5 && x == 3) return 0x2A2028;
                if (px.Y == 6 && x is >= 1 and <= 4) return Pelt.Tone(d.Hair, 0.8f);
                if (px.Y == 1 && x >= px.Columns / 2 - 2) return d.Woman ? Pelt.Mix(d.Skin, 0xA83848, 0.55f) : shade;
            }
            var haired = px.Face == Face.Far || px.Face == Face.Top || (px.Face is Face.Left or Face.Right && (px.X > px.Columns / 2 || px.Y > px.Rows - 3));
            return haired ? hair(px) : d.Skin;
        });
        // Un nez fort.
        m.Box(Limb.Head, At(0, 1.13f, -0.19f), At(d.Woman ? 0.06f : 0.085f, 0.085f, 0.07f), _ => shade);
        foreach (var side in (float[])[-1, 1])
            m.Box(Limb.Head, At(side * 0.18f, 1.14f, 0), At(0.035f, 0.08f, 0.07f), _ => d.Skin);
        Func<Pixel, Paint> braid = px => px.Y % 3 == 0 ? Pelt.Tone(d.Hair, 0.75f) : hair(px);
        void Plait(float x, float top, float z, int links, float width)
        {
            for (var i = 0; i < links; i++)
                m.Box(Limb.Head, At(x + (i % 2 * 2 - 1) * 0.012f, top - i * 0.065f, z - 0.004f * i), At(width - i * 0.008f, 0.072f, width * 0.7f), braid);
            m.Box(Limb.Head, At(x, top - links * 0.065f + 0.012f, z - 0.004f * links), At(width * 0.72f, 0.035f, width * 0.6f), metal);
            m.Box(Limb.Head, At(x, top - links * 0.065f - 0.035f, z - 0.004f * links), At(width * 0.55f, 0.06f, width * 0.45f), hair);
        }
        if (d.Woman)
        {
            // Deux grosses nattes par-devant les épaules.
            foreach (var side in (float[])[-1, 1])
            {
                m.Box(Limb.Head, At(side * 0.18f, 1.13f, 0.02f), At(0.06f, 0.26f, 0.2f), hair);
                Plait(side * 0.17f, 0.98f, -0.19f, 5, 0.09f);
            }
            m.Box(Limb.Head, At(0, 1.08f, 0.16f), At(0.34f, 0.3f, 0.07f), hair);
        }
        else
        {
            // La moustache, puis la barbe.
            foreach (var side in (float[])[-1, 1])
                m.Beam(Limb.Head, At(side * 0.015f, 1.085f, -0.19f), At(side * 0.16f, 1.02f, -0.17f), 0.05f, 0.05f, hair);
            m.Box(Limb.Head, At(0, 1.01f, -0.14f), At(0.34f, 0.12f, 0.09f), hair);
            foreach (var side in (float[])[-1, 1])
                m.Box(Limb.Head, At(side * 0.165f, 1.09f, -0.07f), At(0.04f, 0.17f, 0.14f), hair);
            switch (d.Beard)
            {
                case 1:
                    m.Box(Limb.Head, At(0, 0.91f, -0.19f), At(0.3f, 0.12f, 0.07f), hair);
                    Plait(-0.085f, 0.83f, -0.2f, 4, 0.1f);
                    Plait(0.085f, 0.83f, -0.2f, 4, 0.1f);
                    break;
                case 2:
                    m.Box(Limb.Head, At(0, 0.9f, -0.19f), At(0.3f, 0.14f, 0.08f), hair);
                    Plait(0, 0.8f, -0.205f, 5, 0.16f);
                    break;
                case 3:
                    m.Box(Limb.Head, At(0, 0.9f, -0.19f), At(0.32f, 0.14f, 0.08f), hair);
                    foreach (var side in (float[])[-1, 1])
                    {
                        m.Beam(Limb.Head, At(side * 0.07f, 0.87f, -0.2f), At(side * 0.12f, 0.64f, -0.22f), 0.14f, 0.08f, braid);
                        m.Beam(Limb.Head, At(side * 0.12f, 0.64f, -0.22f), At(side * 0.135f, 0.55f, -0.22f), 0.08f, 0.055f, hair);
                    }
                    break;
                default:
                    m.Box(Limb.Head, At(0, 0.93f, -0.17f), At(0.27f, 0.09f, 0.08f), hair);
                    break;
            }
        }
        switch (d.Headgear)
        {
            case 0:
                // Le casque de mine : une calotte de fer cerclée, et sa lanterne qui éclaire devant.
                m.Box(Limb.Head, At(0, 1.315f, 0), At(0.4f, 0.07f, 0.36f), metal);
                m.Box(Limb.Head, At(0, 1.375f, 0), At(0.33f, 0.07f, 0.3f), iron);
                m.Box(Limb.Head, At(0, 1.42f, 0), At(0.2f, 0.035f, 0.2f), iron);
                m.Box(Limb.Head, At(0, 1.385f, -0.175f), At(0.11f, 0.11f, 0.06f), metal);
                m.Box(Limb.Head, At(0, 1.385f, -0.212f), At(0.07f, 0.07f, 0.02f), _ => new Paint(0xFFE8A0, true));
                break;
            case 1:
                m.Box(Limb.Head, At(0, 1.29f, -0.005f), At(0.36f, 0.055f, 0.32f), Pelt.Solid(d.Trim, Pelt.Tone(d.Trim, 0.8f), 78));
                m.Box(Limb.Head, At(0, 1.33f, 0.05f), At(0.3f, 0.04f, 0.22f), hair);
                m.Box(Limb.Head, At(0, 1.23f, 0.19f), At(0.14f, 0.12f, 0.1f), hair);
                break;
            case 2:
                // Un grand chapeau à plume de cuivre.
                m.Box(Limb.Head, At(0, 1.31f, 0), At(0.52f, 0.035f, 0.46f), Pelt.Solid(Pelt.Tone(d.Coat, 0.7f), Pelt.Tone(d.Coat, 0.55f), 79));
                m.Box(Limb.Head, At(0, 1.385f, 0), At(0.3f, 0.13f, 0.28f), coat);
                m.Box(Limb.Head, At(0, 1.34f, 0), At(0.32f, 0.035f, 0.3f), _ => 0xF0B840);
                m.Beam(Limb.Head, At(0.15f, 1.36f, 0), At(0.28f, 1.56f, 0.08f), 0.035f, 0.09f, _ => 0xC8703C);
                break;
            case 3:
                m.Box(Limb.Head, At(0, 1.33f, 0.02f), At(0.4f, 0.08f, 0.36f), coat);
                m.Box(Limb.Head, At(0, 1.15f, 0.18f), At(0.4f, 0.32f, 0.06f), coat);
                foreach (var side in (float[])[-1, 1]) m.Box(Limb.Head, At(side * 0.19f, 1.16f, 0.04f), At(0.04f, 0.3f, 0.26f), coat);
                m.Beam(Limb.Head, At(0, 1.34f, 0.1f), At(0, 1.3f, 0.36f), 0.14f, 0.1f, coat);
                break;
            default:
                if (d.Woman)
                {
                    m.Box(Limb.Head, At(0, 1.33f, 0), At(0.36f, 0.06f, 0.32f), hair);
                    m.Box(Limb.Head, At(0, 1.39f, 0.07f), At(0.2f, 0.09f, 0.18f), braid);
                    m.Box(Limb.Head, At(0, 1.36f, 0.07f), At(0.22f, 0.025f, 0.2f), metal);
                }
                break;
        }

        // ----- Les jambes courtes, aux grosses bottes. -----
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.LegFL, -1), (Limb.LegFR, 1)])
        {
            var x = side * 0.13f;
            m.Pivots[limb] = At(x, 0.42f, 0);
            m.Box(limb, At(x, 0.29f, 0), At(0.19f, 0.28f, 0.2f), Pelt.Solid(Trousers, 0x242028, 80));
            m.Box(limb, At(x, 0.12f, -0.01f), At(0.23f, 0.2f, 0.25f), px => px.Y >= px.Rows - 2 ? d.Trim : Boot);
            m.Box(limb, At(x, 0.055f, -0.16f), At(0.21f, 0.11f, 0.1f), iron);
            m.Box(limb, At(x, 0.012f, -0.035f), At(0.24f, 0.024f, 0.33f), _ => Sole);
        }

        // ----- Les bras, et l'outil du métier. -----
        foreach (var (limb, side) in ((Limb, float)[])[(Limb.ArmL, -1), (Limb.ArmR, 1)])
        {
            var x = side * (wide / 2 + 0.08f);
            m.Pivots[limb] = At(x, 0.9f, 0);
            m.Beam(limb, At(x, 0.95f, 0), At(x + side * 0.03f, 0.72f, 0), 0.16f, 0.16f, coat);
            m.Beam(limb, At(x + side * 0.03f, 0.72f, 0), At(x + side * 0.03f, 0.55f, -0.02f), 0.14f, 0.14f, _ => d.Skin);
            m.Box(limb, At(x + side * 0.03f, 0.6f, -0.015f), At(0.16f, 0.07f, 0.16f), leather);
            m.Box(limb, At(x + side * 0.03f, 0.5f, -0.025f), At(0.11f, 0.11f, 0.12f), _ => shade);
        }
        var hand = At(wide / 2 + 0.11f, 0.5f, -0.03f);
        if (job == DwarfJob.Mineur)
        {
            // La pioche : le manche part en avant et vers le bas, le fer en travers.
            var along = Vector3.Normalize(At(0, -0.6f, -0.8f));
            var across = Vector3.Normalize(At(0, 0.8f, -0.6f));
            var head = hand + along * 0.44f;
            m.Beam(Limb.ArmR, hand - along * 0.1f, head + along * 0.04f, 0.05f, 0.05f, _ => Wood);
            m.Beam(Limb.ArmR, head - across * 0.22f, head + across * 0.22f, 0.07f, 0.08f, iron);
            foreach (var sign in (float[])[-1, 1])
                m.Beam(Limb.ArmR, head + across * sign * 0.22f, head + across * sign * 0.3f - along * 0.05f, 0.045f, 0.045f, _ => Steel);
        }
        else if (job == DwarfJob.Forgeron)
        {
            var along = Vector3.Normalize(At(0, -0.45f, -0.9f));
            var head = hand + along * 0.3f;
            m.Beam(Limb.ArmR, hand - along * 0.08f, head, 0.05f, 0.05f, _ => Wood);
            m.Box(Limb.ArmR, head, At(0.14f, 0.2f, 0.13f), iron);
            m.Box(Limb.ArmR, head, At(0.16f, 0.06f, 0.15f), _ => 0xC8703C);
        }
        else if (variant == Martelins.Merchants + 2)
        {
            // La lampiste tient sa lanterne.
            var at = hand + At(0, -0.13f, -0.06f);
            m.Box(Limb.ArmR, at, At(0.13f, 0.15f, 0.13f), px => px.Y == 0 || px.Y == px.Rows - 1 || px.X == 0 || px.X == px.Columns - 1 ? Iron : new Paint(0xFFC060, true));
            m.Box(Limb.ArmR, at + At(0, 0.1f, 0), At(0.05f, 0.05f, 0.05f), _ => Iron);
        }
        else if (variant == Martelins.Merchants + 3 || variant == Martelins.Citizens || variant == Martelins.Citizens + 2)
        {
            // Une chope cerclée de cuivre, à la mousse claire.
            var at = hand + At(0, 0, -0.1f);
            m.Box(Limb.ArmR, at, At(0.12f, 0.15f, 0.12f), px => px.Y is 1 or 5 ? 0xC8703C : Wood);
            m.Box(Limb.ArmR, at + At(0, 0.09f, 0), At(0.13f, 0.035f, 0.13f), _ => 0xF4ECD8);
        }

        // Un peu plus grands que leur dessin : le marchand se voit mieux derrière son comptoir.
        m.Scale(1.12f);
        return new(Species.Martelin, "Martelin", "Petit peuple des forges : mine, forge et marchande sous la montagne.", 0.9f, 1.8f, m.Pivots)
        {
            Triangles = m.Tris, Moves = DwarfMoves, Bob = DwarfBob,
        };
    }

    /// <summary>La montée lente puis le coup sec : l'angle du bras qui travaille.</summary>
    private static float Swing(float f)
    {
        var t = (float)(f / Martelins.SwingSeconds % 1);
        const float Low = 0.75f, High = 2.7f, Hit = (float)Martelins.Impact;
        static float Ease(float x) => x * x * (3 - 2 * x);
        return t < 0.55f ? Low + (High - Low) * Ease(t / 0.55f)
            : t < Hit ? High - (High - Low) * Ease((t - 0.55f) / (Hit - 0.55f))
            : t < Hit + 0.12f ? Low + MathF.Sin((t - Hit) / 0.12f * MathF.PI) * 0.25f
            : Low;
    }

    private static LimbPose? DwarfMoves(Limb limb, Anim anim, float f)
    {
        var side = limb is Limb.ArmL or Limb.LegFL ? -1f : 1f;
        var leg = limb is Limb.LegFL or Limb.LegFR;
        var arm = limb is Limb.ArmL or Limb.ArmR;
        switch (anim)
        {
            case Anim.Travail:
                if (limb == Limb.ArmR) return new(Swing(f), 0);
                // L'autre main accompagne le coup, le dos et la tête aussi.
                if (limb == Limb.ArmL) return new(0.35f + Swing(f) * 0.3f, 0);
                if (limb == Limb.Head) return new(-0.12f - (2.7f - Swing(f)) * 0.06f, 0);
                return leg ? new(side * 0.18f, 0) : default(LimbPose);
            case Anim.Marche or Anim.Fuite:
                var rate = anim == Anim.Fuite ? 11f : 7f;
                if (leg) return new(side * MathF.Sin(f * rate) * 0.55f, 0);
                if (arm) return new(-side * MathF.Sin(f * rate) * 0.4f, 0, side * 0.05f);
                return default(LimbPose);
            case Anim.Sommeil:
                // Assis, les jambes devant, à siroter.
                if (leg) return new(1.5f, side * 0.12f);
                if (limb == Limb.ArmR) return new(0.8f + MathF.Max(0, MathF.Sin(f * 0.9f) - 0.7f) * 3.5f, 0);
                if (limb == Limb.ArmL) return new(0.55f, 0);
                return limb == Limb.Head ? new(MathF.Sin(f * 0.7f) * 0.08f, MathF.Sin(f * 0.4f) * 0.25f) : default(LimbPose);
            case Anim.Curieux:
                // On parle avec les mains.
                if (limb == Limb.ArmL) return new(0.45f + MathF.Sin(f * 3.1f) * 0.35f, 0, -0.15f);
                if (limb == Limb.ArmR) return new(0.2f + MathF.Max(0, MathF.Sin(f * 2.3f + 2)) * 0.3f, 0);
                return limb == Limb.Head ? new(MathF.Sin(f * 4.2f) * 0.07f, MathF.Sin(f * 0.9f) * 0.18f) : default(LimbPose);
            default:
                if (arm) return new(MathF.Sin(f * 1.4f + side) * 0.05f, 0, side * 0.04f);
                return limb == Limb.Head ? new(0, MathF.Sin(f * 0.5f) * 0.3f) : default(LimbPose);
        }
    }

    private static float? DwarfBob(Anim anim, float f) => anim switch
    {
        Anim.Sommeil => -0.3f,
        Anim.Marche => MathF.Abs(MathF.Sin(f * 7)) * 0.025f,
        Anim.Fuite => MathF.Abs(MathF.Sin(f * 11)) * 0.06f,
        Anim.Travail => -MathF.Max(0, 1 - MathF.Abs((float)(f / Martelins.SwingSeconds % 1) - (float)Martelins.Impact) * 8) * 0.05f,
        _ => MathF.Sin(f * 1.8f) * 0.008f,
    };

    private static CreatureModel[] DwarfBeasts() => [Martelin()];
}

public static partial class Creatures
{
    /// <summary>Vrai si cette apparence de Martelin est celle d'une femme (pour son prénom).</summary>
    public static bool IsDwarfWoman(int look) => Dwarfs[look].Woman;
}
