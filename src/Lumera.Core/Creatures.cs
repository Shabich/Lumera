using System.Numerics;

namespace Lumera.Core;

public enum Species { CerfLanterne, Pelotin, Veilleur, FeeDragon, Drake, Balancin, Fouisseur, Rodeur, Kitsa, Orque, Basilic, Cabri, Dragon, Carpe, Neli }

public enum Limb { Body, Head, ArmL, ArmR, LegFL, LegFR, LegBL, LegBR, Tail, WingL, WingR }

public enum Anim { Repos, Marche, Fuite, Sommeil, Curieux, Vol }

/// <summary>Un pavé d'un modèle. Le modèle regarde vers -Z, les pieds à la hauteur 0.</summary>
public readonly record struct ModelPart(Limb Limb, Vector3 Center, Vector3 Size, int Color, bool Glow = false, Vector3 Tilt = default);

public sealed record CreatureModel(
    Species Species, string Name, string Role, float Walk, float Run,
    IReadOnlyDictionary<Limb, Vector3> Pivots, IReadOnlyList<ModelPart> Parts)
{
    /// <summary>Les formes courbes, déjà en triangles.</summary>
    public IReadOnlyList<Tri> Shapes { get; init; } = [];

    private IReadOnlyList<Tri>? _triangles;

    /// <summary>Tout le modèle en triangles : ses pavés et ses formes.</summary>
    public IReadOnlyList<Tri> Triangles
    {
        get
        {
            if (_triangles is not null) return _triangles;
            var all = new List<Tri>(Shapes);
            foreach (var part in Parts) Lumera.Core.Shapes.Box(all, part);
            return _triangles = all;
        }
    }
}

/// <summary>Rotation d'un membre : Pitch positif lève la tête ou avance un pied ; Roll bat des ailes.</summary>
public readonly record struct LimbPose(float Pitch, float Yaw, float Roll = 0);

/// <summary>Les modèles et leurs animations. Le jeu et la galerie lisent la même chose.</summary>
public static partial class Creatures
{
    public static readonly IReadOnlyList<CreatureModel> Models = [Deer(), Pelotin(), Watcher(), FairyDragon(), Drake(), Swinger(), Digger(), Prowler(), Kitsune(), Orca(), Basilisk(), Goat(), GreatDragon(), Koi(), Fisher()];

    public static CreatureModel Get(Species s) => Models[(int)s];

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    private static CreatureModel Deer()
    {
        const int Coat = 0x6E5A7A, Dark = 0x4A3B55, Belly = 0xC9B8C9, Turquoise = 0x38E8D0, Violet = 0x9B6CFF;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.95f, 0), V(0.5f, 0.46f, 0.92f), Coat),
            new(Limb.Body, V(0, 0.73f, 0), V(0.4f, 0.06f, 0.7f), Belly),
            new(Limb.Body, V(0.26f, 1.02f, 0.1f), V(0.02f, 0.08f, 0.08f), Turquoise, true),
            new(Limb.Body, V(-0.26f, 1.02f, 0.1f), V(0.02f, 0.08f, 0.08f), Turquoise, true),
            new(Limb.Body, V(0.26f, 0.94f, 0.28f), V(0.02f, 0.06f, 0.06f), Turquoise, true),
            new(Limb.Body, V(-0.26f, 0.94f, 0.28f), V(0.02f, 0.06f, 0.06f), Turquoise, true),
            new(Limb.Head, V(0, 1.34f, -0.46f), V(0.2f, 0.46f, 0.2f), Coat),
            new(Limb.Head, V(0, 1.6f, -0.57f), V(0.3f, 0.27f, 0.38f), Coat),
            new(Limb.Head, V(0, 1.54f, -0.8f), V(0.18f, 0.15f, 0.1f), Dark),
            new(Limb.Head, V(0.155f, 1.64f, -0.66f), V(0.02f, 0.06f, 0.07f), Turquoise, true),
            new(Limb.Head, V(-0.155f, 1.64f, -0.66f), V(0.02f, 0.06f, 0.07f), Turquoise, true),
        };
        foreach (var side in (float[])[-1, 1])
        {
            parts.Add(new(Limb.Head, V(0.11f * side, 1.9f, -0.5f), V(0.06f, 0.34f, 0.06f), Turquoise, true));
            parts.Add(new(Limb.Head, V(0.22f * side, 1.93f, -0.5f), V(0.18f, 0.05f, 0.05f), Turquoise, true));
            parts.Add(new(Limb.Head, V(0.28f * side, 2.03f, -0.5f), V(0.05f, 0.17f, 0.05f), Turquoise, true));
        }
        parts.Add(new(Limb.Tail, V(0, 1.08f, 0.54f), V(0.14f, 0.16f, 0.18f), Violet, true));
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.17f, -0.33f), (Limb.LegFR, 0.17f, -0.33f), (Limb.LegBL, -0.17f, 0.33f), (Limb.LegBR, 0.17f, 0.33f)])
        {
            parts.Add(new(limb, V(x, 0.42f, z), V(0.13f, 0.62f, 0.13f), Coat));
            parts.Add(new(limb, V(x, 0.06f, z), V(0.14f, 0.12f, 0.14f), Dark));
        }
        return new(Species.CerfLanterne, "Cerf-lanterne",
            "Paisible et craintif. Approche-le en marchant. Ses bois éclairent les clairières.", 1.1f, 6.5f,
            new Dictionary<Limb, Vector3>
            {
                [Limb.Body] = V(0, 0.95f, 0), [Limb.Head] = V(0, 1.15f, -0.4f), [Limb.Tail] = V(0, 1.1f, 0.45f),
                [Limb.LegFL] = V(-0.17f, 0.74f, -0.33f), [Limb.LegFR] = V(0.17f, 0.74f, -0.33f),
                [Limb.LegBL] = V(-0.17f, 0.74f, 0.33f), [Limb.LegBR] = V(0.17f, 0.74f, 0.33f),
            }, parts);
    }

    private static CreatureModel Pelotin()
    {
        const int Down = 0xEDE3F2, Shade = 0xCBBBDD, Feet = 0x6E5A7A, Eye = 0x20243F, Blue = 0x4AA8FF;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.42f, 0), V(0.62f, 0.46f, 0.66f), Down),
            new(Limb.Body, V(0, 0.72f, 0.03f), V(0.44f, 0.16f, 0.46f), Shade),
            new(Limb.Head, V(0, 0.46f, -0.4f), V(0.32f, 0.3f, 0.18f), Shade),
            new(Limb.Head, V(0.08f, 0.5f, -0.495f), V(0.06f, 0.07f, 0.02f), Eye),
            new(Limb.Head, V(-0.08f, 0.5f, -0.495f), V(0.06f, 0.07f, 0.02f), Eye),
            new(Limb.Head, V(0.09f, 0.72f, -0.42f), V(0.03f, 0.22f, 0.03f), Feet),
            new(Limb.Head, V(-0.09f, 0.72f, -0.42f), V(0.03f, 0.22f, 0.03f), Feet),
            new(Limb.Head, V(0.09f, 0.86f, -0.42f), V(0.08f, 0.08f, 0.08f), Blue, true),
            new(Limb.Head, V(-0.09f, 0.86f, -0.42f), V(0.08f, 0.08f, 0.08f), Blue, true),
            new(Limb.Tail, V(0, 0.48f, 0.4f), V(0.2f, 0.2f, 0.16f), Shade),
        };
        var pivots = new Dictionary<Limb, Vector3>
        {
            [Limb.Body] = V(0, 0.42f, 0), [Limb.Head] = V(0, 0.44f, -0.3f), [Limb.Tail] = V(0, 0.48f, 0.33f),
        };
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.2f, -0.2f), (Limb.LegFR, 0.2f, -0.2f), (Limb.LegBL, -0.2f, 0.2f), (Limb.LegBR, 0.2f, 0.2f)])
        {
            parts.Add(new(limb, V(x, 0.11f, z), V(0.12f, 0.22f, 0.12f), Feet));
            pivots[limb] = V(x, 0.22f, z);
        }
        return new(Species.Pelotin, "Pelotin",
            "Boule de duvet curieuse. Vient vers qui tient du blé-lune.", 0.9f, 3.5f, pivots, parts);
    }

    private static CreatureModel Watcher()
    {
        const int Cloak = 0x2B2F55, Legs = 0x1E2140, Arms = 0x383D6B, Skin = 0xE8C9A8, Thread = 0x38E8D0;
        List<ModelPart> parts =
        [
            new(Limb.LegFL, V(-0.13f, 0.35f, 0), V(0.22f, 0.7f, 0.22f), Legs),
            new(Limb.LegFR, V(0.13f, 0.35f, 0), V(0.22f, 0.7f, 0.22f), Legs),
            new(Limb.Body, V(0, 1.02f, 0), V(0.55f, 0.65f, 0.3f), Cloak),
            new(Limb.ArmL, V(-0.36f, 1.02f, 0), V(0.14f, 0.65f, 0.2f), Arms),
            new(Limb.ArmR, V(0.36f, 1.02f, 0), V(0.14f, 0.65f, 0.2f), Arms),
            new(Limb.ArmL, V(-0.36f, 0.85f, 0), V(0.15f, 0.08f, 0.22f), Thread, true),
            new(Limb.ArmR, V(0.36f, 0.85f, 0), V(0.15f, 0.08f, 0.22f), Thread, true),
            new(Limb.Head, V(0, 1.58f, 0), V(0.45f, 0.45f, 0.45f), Skin),
            new(Limb.Head, V(-0.1f, 1.6f, -0.23f), V(0.09f, 0.06f, 0.02f), Thread, true),
            new(Limb.Head, V(0.1f, 1.6f, -0.23f), V(0.09f, 0.06f, 0.02f), Thread, true),
        ];
        return new(Species.Veilleur, "Veilleur", "Toi et tes amis, vus par les autres.", 4.3f, 6.8f,
            new Dictionary<Limb, Vector3>
            {
                [Limb.Body] = V(0, 1.02f, 0), [Limb.Head] = V(0, 1.36f, 0),
                [Limb.ArmL] = V(-0.36f, 1.32f, 0), [Limb.ArmR] = V(0.36f, 1.32f, 0),
                [Limb.LegFL] = V(-0.13f, 0.7f, 0), [Limb.LegFR] = V(0.13f, 0.7f, 0),
            }, parts);
    }

    private static CreatureModel Swinger()
    {
        const int Fur = 0x4C5AA8, Dark = 0x2F3670, Face = 0xD9C7E8, Eye = 0x141830, Turquoise = 0x38E8D0, Violet = 0x9B6CFF;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.55f, 0), V(0.34f, 0.34f, 0.46f), Fur),
            new(Limb.Body, V(0, 0.73f, 0.04f), V(0.06f, 0.04f, 0.32f), Violet, true),
            new(Limb.Head, V(0, 0.82f, -0.28f), V(0.38f, 0.32f, 0.3f), Fur),
            new(Limb.Head, V(0, 0.8f, -0.44f), V(0.26f, 0.22f, 0.04f), Face),
            new(Limb.Head, V(0.07f, 0.84f, -0.47f), V(0.08f, 0.09f, 0.02f), Eye),
            new(Limb.Head, V(-0.07f, 0.84f, -0.47f), V(0.08f, 0.09f, 0.02f), Eye),
            new(Limb.Head, V(0.25f, 0.98f, -0.24f), V(0.14f, 0.18f, 0.05f), Dark),
            new(Limb.Head, V(-0.25f, 0.98f, -0.24f), V(0.14f, 0.18f, 0.05f), Dark),
            // La longue queue remonte et finit en lanterne.
            new(Limb.Tail, V(0, 0.62f, 0.38f), V(0.09f, 0.09f, 0.36f), Dark),
            new(Limb.Tail, V(0, 0.86f, 0.56f), V(0.09f, 0.42f, 0.09f), Dark),
            new(Limb.Tail, V(0, 1.14f, 0.5f), V(0.16f, 0.16f, 0.16f), Turquoise, true),
        };
        var pivots = new Dictionary<Limb, Vector3>
        {
            [Limb.Body] = V(0, 0.55f, 0), [Limb.Head] = V(0, 0.7f, -0.2f), [Limb.Tail] = V(0, 0.62f, 0.22f),
        };
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.16f, -0.16f), (Limb.LegFR, 0.16f, -0.16f), (Limb.LegBL, -0.16f, 0.16f), (Limb.LegBR, 0.16f, 0.16f)])
        {
            parts.Add(new(limb, V(x, 0.2f, z), V(0.09f, 0.4f, 0.09f), Dark));
            pivots[limb] = V(x, 0.4f, z);
        }
        return new(Species.Balancin, "Balancin",
            "Acrobate de la jungle. Offre-lui une baie : il te rapporte du nectar.", 1.2f, 5f, pivots, parts);
    }

    private static CreatureModel Digger()
    {
        const int Shell = 0x9C4F4A, Plate = 0x6E3A40, Skin = 0xE0A878, Claw = 0xF2E4BC, Eye = 0x20243F, Ember = 0xFF8A4A;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.38f, 0), V(0.6f, 0.32f, 0.72f), Shell),
            new(Limb.Body, V(0, 0.6f, -0.18f), V(0.52f, 0.14f, 0.18f), Plate),
            new(Limb.Body, V(0, 0.62f, 0.08f), V(0.56f, 0.18f, 0.2f), Plate),
            new(Limb.Body, V(0, 0.73f, 0.08f), V(0.08f, 0.06f, 0.16f), Ember, true),
            new(Limb.Head, V(0, 0.36f, -0.47f), V(0.3f, 0.24f, 0.24f), Skin),
            new(Limb.Head, V(0, 0.31f, -0.65f), V(0.14f, 0.12f, 0.14f), Skin),
            new(Limb.Head, V(0.155f, 0.41f, -0.5f), V(0.02f, 0.06f, 0.06f), Eye),
            new(Limb.Head, V(-0.155f, 0.41f, -0.5f), V(0.02f, 0.06f, 0.06f), Eye),
            new(Limb.Head, V(0.11f, 0.55f, -0.42f), V(0.08f, 0.18f, 0.04f), Skin),
            new(Limb.Head, V(-0.11f, 0.55f, -0.42f), V(0.08f, 0.18f, 0.04f), Skin),
            new(Limb.Tail, V(0, 0.34f, 0.5f), V(0.18f, 0.14f, 0.3f), Plate),
            new(Limb.Tail, V(0, 0.33f, 0.72f), V(0.1f, 0.1f, 0.14f), Ember, true),
        };
        var pivots = new Dictionary<Limb, Vector3>
        {
            [Limb.Body] = V(0, 0.38f, 0), [Limb.Head] = V(0, 0.36f, -0.36f), [Limb.Tail] = V(0, 0.34f, 0.36f),
        };
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.24f, -0.22f), (Limb.LegFR, 0.24f, -0.22f), (Limb.LegBL, -0.24f, 0.22f), (Limb.LegBR, 0.24f, 0.22f)])
        {
            parts.Add(new(limb, V(x, 0.14f, z), V(0.14f, 0.22f, 0.14f), Skin));
            parts.Add(new(limb, V(x, 0.03f, z - 0.1f), V(0.14f, 0.06f, 0.08f), Claw));
            pivots[limb] = V(x, 0.25f, z);
        }
        return new(Species.Fouisseur, "Fouisseur d'ambre",
            "Creuseur des canyons. Offre-lui des graines : il déterre de l'ambre de braise.", 0.7f, 4f, pivots, parts);
    }

    private static CreatureModel Goat()
    {
        const int Coat = 0xDDE8F4, Shade = 0xA9BCD6, Horn = 0x8FFFF0, Hoof = 0x3A4466, Eye = 0x20243F;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.76f, 0), V(0.46f, 0.44f, 0.8f), Coat),
            new(Limb.Body, V(0, 1.0f, -0.12f), V(0.32f, 0.08f, 0.4f), Shade),
            new(Limb.Head, V(0, 1.14f, -0.54f), V(0.3f, 0.32f, 0.32f), Coat),
            new(Limb.Head, V(0, 1.06f, -0.74f), V(0.18f, 0.16f, 0.14f), Shade),
            new(Limb.Head, V(0, 0.9f, -0.66f), V(0.06f, 0.18f, 0.06f), Shade),
            new(Limb.Head, V(0.155f, 1.18f, -0.6f), V(0.02f, 0.06f, 0.08f), Eye),
            new(Limb.Head, V(-0.155f, 1.18f, -0.6f), V(0.02f, 0.06f, 0.08f), Eye),
            new(Limb.Head, V(0.1f, 1.4f, -0.48f), V(0.07f, 0.24f, 0.08f), Horn, true),
            new(Limb.Head, V(-0.1f, 1.4f, -0.48f), V(0.07f, 0.24f, 0.08f), Horn, true),
            new(Limb.Head, V(0.1f, 1.52f, -0.38f), V(0.07f, 0.07f, 0.18f), Horn, true),
            new(Limb.Head, V(-0.1f, 1.52f, -0.38f), V(0.07f, 0.07f, 0.18f), Horn, true),
            new(Limb.Tail, V(0, 0.92f, 0.46f), V(0.12f, 0.16f, 0.12f), Shade),
        };
        var pivots = new Dictionary<Limb, Vector3>
        {
            [Limb.Body] = V(0, 0.76f, 0), [Limb.Head] = V(0, 0.98f, -0.4f), [Limb.Tail] = V(0, 0.88f, 0.4f),
        };
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.16f, -0.28f), (Limb.LegFR, 0.16f, -0.28f), (Limb.LegBL, -0.16f, 0.28f), (Limb.LegBR, 0.16f, 0.28f)])
        {
            parts.Add(new(limb, V(x, 0.3f, z), V(0.11f, 0.5f, 0.12f), Shade));
            parts.Add(new(limb, V(x, 0.04f, z), V(0.13f, 0.08f, 0.15f), Hoof));
            pivots[limb] = V(x, 0.55f, z);
        }
        return new(Species.Cabri, "Cabri de brume",
            "Bouquetin des pics. Offre-lui une baie : il gratte la roche et trouve du lunargent.", 0.9f, 5.5f, pivots, parts);
    }

    private static CreatureModel Koi()
    {
        const int Scale = 0x9FD0F0, Back = 0x3A4A9C, Fin = 0xC89BFF, Spot = 0xFFB070, Eye = 0x141830;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.2f, 0), V(0.22f, 0.28f, 0.5f), Scale),
            new(Limb.Body, V(0, 0.34f, 0.02f), V(0.14f, 0.06f, 0.42f), Back),
            new(Limb.Body, V(0.115f, 0.24f, 0.08f), V(0.02f, 0.12f, 0.16f), Spot, true),
            new(Limb.Body, V(-0.115f, 0.2f, -0.06f), V(0.02f, 0.1f, 0.12f), Spot, true),
            new(Limb.Body, V(0, 0.43f, 0.04f), V(0.03f, 0.14f, 0.22f), Fin, true),
            new(Limb.Head, V(0, 0.2f, -0.33f), V(0.18f, 0.22f, 0.18f), Scale),
            new(Limb.Head, V(0.095f, 0.24f, -0.35f), V(0.02f, 0.06f, 0.06f), Eye),
            new(Limb.Head, V(-0.095f, 0.24f, -0.35f), V(0.02f, 0.06f, 0.06f), Eye),
            new(Limb.Tail, V(0, 0.2f, 0.32f), V(0.1f, 0.14f, 0.18f), Scale),
            new(Limb.Tail, V(0, 0.22f, 0.5f), V(0.03f, 0.34f, 0.2f), Fin, true),
        };
        return new(Species.Carpe, "Carpe-lune", "Poisson des Lacs Miroirs. S'attrape avec un filet de roseaux.", 0.8f, 3f,
            new Dictionary<Limb, Vector3>
            {
                [Limb.Body] = V(0, 0.2f, 0), [Limb.Head] = V(0, 0.2f, -0.25f), [Limb.Tail] = V(0, 0.2f, 0.25f),
            }, parts);
    }

    private static CreatureModel Fisher()
    {
        const int Skin = 0x7FB8B0, Cloth = 0x2F4A8C, Sash = 0xE8D6AC, Straw = 0xD9A95A, Dark = 0x243056, Eye = 0x141830,
            Glow = 0x8FFFF0;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.9f, 0), V(0.42f, 0.56f, 0.26f), Cloth),
            new(Limb.Body, V(0, 0.66f, 0), V(0.46f, 0.1f, 0.3f), Sash),
            new(Limb.Body, V(0.08f, 0.94f, -0.14f), V(0.06f, 0.4f, 0.02f), Sash),
            new(Limb.Head, V(0, 1.38f, 0), V(0.36f, 0.36f, 0.34f), Skin),
            new(Limb.Head, V(0.09f, 1.4f, -0.175f), V(0.06f, 0.06f, 0.02f), Eye),
            new(Limb.Head, V(-0.09f, 1.4f, -0.175f), V(0.06f, 0.06f, 0.02f), Eye),
            new(Limb.Head, V(0, 1.58f, 0), V(0.8f, 0.06f, 0.8f), Straw),
            new(Limb.Head, V(0, 1.66f, 0), V(0.46f, 0.12f, 0.46f), Straw),
            new(Limb.Head, V(0, 1.76f, 0), V(0.18f, 0.1f, 0.18f), Straw),
            new(Limb.Head, V(0.34f, 1.46f, 0), V(0.06f, 0.1f, 0.06f), Glow, true),
            new(Limb.Head, V(-0.19f, 1.34f, 0), V(0.03f, 0.14f, 0.1f), Glow, true),
            new(Limb.ArmL, V(-0.28f, 0.92f, 0), V(0.12f, 0.5f, 0.14f), Skin),
            new(Limb.ArmR, V(0.28f, 0.92f, 0), V(0.12f, 0.5f, 0.14f), Skin),
            new(Limb.LegFL, V(-0.11f, 0.3f, 0), V(0.15f, 0.62f, 0.17f), Dark),
            new(Limb.LegFR, V(0.11f, 0.3f, 0), V(0.15f, 0.62f, 0.17f), Dark),
        };
        return new(Species.Neli, "Nélis", "Peuple des lacs : pêche, herborise et vit sur pilotis.", 0.8f, 2f,
            new Dictionary<Limb, Vector3>
            {
                [Limb.Body] = V(0, 0.9f, 0), [Limb.Head] = V(0, 1.2f, 0),
                [Limb.ArmL] = V(-0.28f, 1.14f, 0), [Limb.ArmR] = V(0.28f, 1.14f, 0),
                [Limb.LegFL] = V(-0.11f, 0.6f, 0), [Limb.LegFR] = V(0.11f, 0.6f, 0),
            }, parts);
    }

    private static CreatureModel Prowler()
    {
        const int Shade = 0x14101F, Smoke = 0x241C34, Eye = 0xF2F0FF;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.72f, 0), V(0.46f, 0.4f, 0.8f), Shade),
            new(Limb.Body, V(0, 0.97f, 0.05f), V(0.12f, 0.14f, 0.5f), Smoke),
            new(Limb.Head, V(0, 0.86f, -0.56f), V(0.4f, 0.3f, 0.36f), Shade),
            new(Limb.Head, V(0.1f, 0.9f, -0.75f), V(0.09f, 0.04f, 0.02f), Eye, true),
            new(Limb.Head, V(-0.1f, 0.9f, -0.75f), V(0.09f, 0.04f, 0.02f), Eye, true),
            new(Limb.Head, V(0.17f, 1.1f, -0.5f), V(0.07f, 0.24f, 0.07f), Smoke),
            new(Limb.Head, V(-0.17f, 1.1f, -0.5f), V(0.07f, 0.24f, 0.07f), Smoke),
            new(Limb.Tail, V(0, 0.74f, 0.62f), V(0.2f, 0.16f, 0.48f), Smoke),
            new(Limb.Tail, V(0, 0.78f, 1.02f), V(0.09f, 0.08f, 0.36f), Smoke),
        };
        var pivots = new Dictionary<Limb, Vector3>
        {
            [Limb.Body] = V(0, 0.72f, 0), [Limb.Head] = V(0, 0.82f, -0.4f), [Limb.Tail] = V(0, 0.74f, 0.4f),
        };
        foreach (var (limb, x, z) in ((Limb, float, float)[])
                 [(Limb.LegFL, -0.27f, -0.28f), (Limb.LegFR, 0.27f, -0.28f), (Limb.LegBL, -0.27f, 0.28f), (Limb.LegBR, 0.27f, 0.28f)])
        {
            parts.Add(new(limb, V(x, 0.34f, z), V(0.09f, 0.68f, 0.09f), Shade));
            pivots[limb] = V(x, 0.68f, z);
        }
        return new(Species.Rodeur, "Rôdeur d'ombre",
            "Hante les profondeurs. Craint la lumière ; frappe-le pour le disperser.", 1.2f, 3.6f, pivots, parts);
    }

    private static CreatureModel Kitsune()
    {
        const int Fur = 0xE9E2F2, Robe = 0x5A3F8C, Dark = 0x3A2A5C, Mark = 0x38E8D0, Eye = 0x20243F;
        var parts = new List<ModelPart>
        {
            new(Limb.Body, V(0, 0.66f, 0), V(0.4f, 0.46f, 0.28f), Robe),
            new(Limb.Body, V(0, 0.68f, -0.15f), V(0.1f, 0.36f, 0.02f), Mark, true),
            new(Limb.Head, V(0, 1.1f, 0), V(0.42f, 0.36f, 0.34f), Fur),
            new(Limb.Head, V(0, 1.03f, -0.22f), V(0.18f, 0.14f, 0.14f), Fur),
            new(Limb.Head, V(0, 1.08f, -0.3f), V(0.06f, 0.05f, 0.04f), Eye),
            new(Limb.Head, V(0.11f, 1.16f, -0.175f), V(0.08f, 0.05f, 0.02f), Mark, true),
            new(Limb.Head, V(-0.11f, 1.16f, -0.175f), V(0.08f, 0.05f, 0.02f), Mark, true),
            new(Limb.Head, V(0.15f, 1.38f, 0), V(0.12f, 0.24f, 0.08f), Fur),
            new(Limb.Head, V(-0.15f, 1.38f, 0), V(0.12f, 0.24f, 0.08f), Fur),
            new(Limb.ArmL, V(-0.25f, 0.68f, 0), V(0.1f, 0.4f, 0.14f), Dark),
            new(Limb.ArmR, V(0.25f, 0.68f, 0), V(0.1f, 0.4f, 0.14f), Dark),
            new(Limb.LegFL, V(-0.11f, 0.22f, 0), V(0.14f, 0.44f, 0.16f), Dark),
            new(Limb.LegFR, V(0.11f, 0.22f, 0), V(0.14f, 0.44f, 0.16f), Dark),
            new(Limb.Tail, V(0, 0.6f, 0.28f), V(0.2f, 0.2f, 0.3f), Fur),
            new(Limb.Tail, V(0, 0.74f, 0.5f), V(0.26f, 0.3f, 0.22f), Fur),
            new(Limb.Tail, V(0, 0.94f, 0.54f), V(0.16f, 0.14f, 0.14f), Mark, true),
        };
        return new(Species.Kitsa, "Kitsa", "Esprit-renard des grands arbres. Tisse, cuisine et raconte.", 0.8f, 2f,
            new Dictionary<Limb, Vector3>
            {
                [Limb.Body] = V(0, 0.66f, 0), [Limb.Head] = V(0, 0.92f, 0), [Limb.Tail] = V(0, 0.55f, 0.14f),
                [Limb.ArmL] = V(-0.25f, 0.88f, 0), [Limb.ArmR] = V(0.25f, 0.88f, 0),
                [Limb.LegFL] = V(-0.11f, 0.44f, 0), [Limb.LegFR] = V(0.11f, 0.44f, 0),
            }, parts);
    }

    /// <summary>Hauteur du modèle entier : respiration, bonds, couché pour dormir.</summary>
    public static float Lift(Species s, Anim anim, double t)
    {
        var f = (float)t;
        return anim switch
        {
            Anim.Sommeil => s switch
                {
                    Species.CerfLanterne => -0.66f, Species.Pelotin => -0.18f, Species.FeeDragon => -0.56f,
                    Species.Drake => -0.46f, Species.Balancin => -0.3f, Species.Fouisseur => -0.16f, Species.Rodeur => -0.4f, Species.Kitsa => -0.3f, Species.Orque => -0.08f, Species.Basilic => -0.4f, Species.Cabri => -0.55f, Species.Dragon => -1.2f, Species.Carpe => -0.04f, Species.Neli => -0.42f, _ => -0.6f,
                }
                            + MathF.Sin(f * 1.2f) * 0.012f,
            Anim.Vol => MathF.Sin(f * 9) * 0.07f,
            Anim.Marche when s == Species.Pelotin => MathF.Abs(MathF.Sin(f * 6)) * 0.14f,
            Anim.Fuite when s == Species.Pelotin => MathF.Abs(MathF.Sin(f * 10)) * 0.3f,
            Anim.Marche => MathF.Abs(MathF.Sin(f * 6)) * 0.03f,
            Anim.Fuite => MathF.Abs(MathF.Sin(f * 11)) * 0.18f,
            _ => MathF.Sin(f * 2) * 0.012f,
        };
    }

    public static LimbPose Pose(Species s, Limb limb, Anim anim, double t)
    {
        var f = (float)t;
        var leg = limb is Limb.LegFL or Limb.LegFR or Limb.LegBL or Limb.LegBR;
        var front = limb is Limb.LegFL or Limb.LegFR;
        // Les pattes en diagonale avancent ensemble.
        var diagonal = limb is Limb.LegFL or Limb.LegBR ? 1f : -1f;
        var arm = limb == Limb.ArmL ? -1f : limb == Limb.ArmR ? 1f : 0;
        var wing = limb == Limb.WingL ? -1f : limb == Limb.WingR ? 1f : 0;
        if (s == Species.Carpe)
        {
            var rate = anim switch { Anim.Fuite => 14f, Anim.Sommeil => 1.5f, _ => 6f };
            return limb == Limb.Tail ? new(0, MathF.Sin(f * rate) * 0.5f)
                : limb == Limb.Head ? new(0, MathF.Sin(f * rate + 2) * 0.1f) : default;
        }
        if (s == Species.Orque)
        {
            // La queue bat de haut en bas, les nageoires rament doucement.
            var beat = anim switch { Anim.Fuite => 9f, Anim.Marche or Anim.Vol => 5f, Anim.Sommeil => 1f, _ => 2f };
            if (limb == Limb.Tail) return new(MathF.Sin(f * beat) * 0.3f, 0);
            if (wing != 0) return new(0, 0, wing * (-0.25f + MathF.Sin(f * beat * 0.5f) * 0.2f));
            return limb == Limb.Head ? new(MathF.Sin(f * beat * 0.5f) * (anim == Anim.Curieux ? 0.2f : 0.05f), 0) : default;
        }
        // Au repos, la fée-dragon garde ses voiles dressées.
        if (wing != 0 && s == Species.FeeDragon && anim is Anim.Repos or Anim.Marche or Anim.Curieux)
            return new(0, wing * -0.45f, wing * (0.85f + MathF.Sin(f * 1.8f) * 0.06f));
        // Les grandes ailes battent lentement.
        if (wing != 0 && s == Species.Dragon && anim is Anim.Vol or Anim.Fuite)
            return new(0, 0, wing * (0.1f + MathF.Sin(f * 3) * 0.55f));
        if (wing != 0)
            return anim switch
            {
                Anim.Vol or Anim.Fuite => new(0, 0, wing * (0.15f + MathF.Sin(f * 11) * 0.6f)),
                Anim.Sommeil => new(0, wing * -1.2f, wing * -0.25f), // repliées le long du dos
                Anim.Curieux => new(0, 0, wing * (0.4f + MathF.Sin(f * 4) * 0.1f)),
                _ => new(0, wing * -0.6f, wing * (0.25f + MathF.Sin(f * 2) * 0.05f)),
            };
        switch (anim)
        {
            case Anim.Vol:
                if (leg) return new(front ? 0.9f : -0.9f, 0);
                return limb == Limb.Tail ? new(MathF.Sin(f * 4) * 0.15f, MathF.Sin(f * 2.5f) * 0.2f) : default;
            case Anim.Marche:
                if (leg) return new(MathF.Sin(f * 6) * 0.5f * diagonal, 0);
                if (arm != 0) return new(MathF.Sin(f * 6) * 0.4f * arm, 0);
                if (limb == Limb.Head) return new(MathF.Sin(f * 12) * 0.04f, 0);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 6) * 0.2f) : default;
            case Anim.Fuite:
                // Au galop, les pattes avant puis les pattes arrière.
                if (leg) return new(MathF.Sin(f * 11 + (front ? 0 : 2.2f)) * 0.9f, 0);
                if (arm != 0) return new(MathF.Sin(f * 11) * 0.9f * arm, 0);
                if (limb == Limb.Head) return new(-0.25f, 0);
                return limb == Limb.Tail ? new(0.6f, 0) : default;
            case Anim.Sommeil:
                if (leg) return new(front || s is Species.Veilleur or Species.Kitsa or Species.Neli ? 1.45f : -1.45f, 0);
                return limb == Limb.Head ? new(-0.75f + MathF.Sin(f * 1.2f) * 0.03f, 0.25f) : default;
            case Anim.Curieux:
                if (limb == Limb.Head) return new(0.12f + MathF.Sin(f * 3) * 0.14f, MathF.Sin(f * 1.7f) * 0.12f);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 9) * 0.5f) : default;
            default:
                if (limb == Limb.Head) return new(MathF.Sin(f * 0.9f) * 0.08f, MathF.Sin(f * 0.55f) * 0.45f);
                if (arm != 0) return new(MathF.Sin(f * 2) * 0.04f * arm, 0);
                return limb == Limb.Tail ? new(0, MathF.Sin(f * 2.4f) * 0.25f) : default;
        }
    }
}

/// <summary>Une créature vivante dans le monde.</summary>
public sealed class Creature
{
    public required int Id { get; init; }
    public required Species Species { get; set; }
    public double X, Y, Z;
    public float Yaw;
    public Anim Anim;
    public bool Young;
    /// <summary>Identifiant d'élevage ; null pour un animal sauvage.</summary>
    public string? FarmId;
    internal double Timer;
    internal long NextGiftMs;
    internal int Wounds;
    internal bool Lit;
    internal Nest? Home;
    /// <summary>Le centre du vol d'un dragon.</summary>
    internal double AnchorX, AnchorZ;
}

/// <summary>Ce que donne un geste envers un animal.</summary>
public readonly record struct Interaction(bool Consumed, int Item, int Count, string Message);

/// <summary>Ce qu'une créature sait d'un joueur.</summary>
public readonly record struct Presence(int Id, double X, double Y, double Z, int Held);

/// <summary>
/// Les animaux sauvages autour des joueurs. Ils apparaissent et disparaissent avec la distance ;
/// ils ne sont pas enregistrés. En partie à plusieurs, seul l'hôte les fait vivre.
/// </summary>
public sealed class Wildlife(Random random, Livestock? livestock = null, Func<long>? clock = null)
{
    public const int PerPlayer = 7;
    /// <summary>Geste du basilic monté.</summary>
    public const int PetrifyGesture = -2;
    public const long GrowUpMs = 10 * 60_000, DownMs = 8 * 60_000, BreedMs = 5 * 60_000, FedMs = 2 * 60_000;

    private readonly Func<long> _clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    public Livestock Farm { get; } = livestock ?? new Livestock();
    private readonly List<Creature> _creatures = [];
    private readonly Dictionary<int, (double X, double Z, double Speed)> _players = [];
    private int _nextId = 1;
    private double _sinceSpawn = 10;

    public IReadOnlyList<Creature> All => _creatures;

    public Creature Add(Species species, double x, double y, double z)
    {
        var c = new Creature { Id = _nextId++, Species = species, X = x, Y = y, Z = z, Yaw = random.NextSingle() * MathF.Tau };
        _creatures.Add(c);
        return c;
    }

    private static double Distance2(Creature c, Presence p) => (c.X - p.X) * (c.X - p.X) + (c.Z - p.Z) * (c.Z - p.Z);

    public void Update(World world, IReadOnlyList<Presence> players, bool night, double dt)
    {
        if (dt <= 0 || players.Count == 0) return;
        dt = Math.Min(dt, 0.1);
        foreach (var p in players)
        {
            var speed = 0.0;
            if (_players.TryGetValue(p.Id, out var old))
            {
                var moved = Math.Sqrt((p.X - old.X) * (p.X - old.X) + (p.Z - old.Z) * (p.Z - old.Z));
                speed = old.Speed * 0.8 + moved / dt * 0.2;
            }
            _players[p.Id] = (p.X, p.Z, speed);
        }

        _creatures.RemoveAll(c => players.All(p => Distance2(c, p) > (c.Species == Species.Dragon ? 130 * 130 : 72 * 72)) ||
                                  world.Peek(Cell(c.X, c.Y, c.Z)) is null);
        Settle(world, players);
        foreach (var c in _creatures)
            if (c.Species == Species.Rodeur) Prowl(world, c, players, dt);
            else if (c.Species == Species.Dragon) Soar(world, c, dt);
            else if (c.Species is Species.Orque or Species.Carpe) Swim(world, c, players, dt);
            else if (c.Home is { } nest) Dwell(world, c, nest, players, night, dt);
            else Live(world, c, players, night, dt);

        _sinceSpawn += dt;
        if (_sinceSpawn < 2) return;
        _sinceSpawn = 0;
        foreach (var p in players)
        {
            SettleVillage(world, p);
            SummonDragon(world, p);
            if (IsDeep(world, p))
            {
                if (_creatures.Count(c => c.Species == Species.Rodeur && Distance2(c, p) < 40 * 40) < 2) SpawnShadow(world, p);
            }
            else if (_creatures.Count(c => c.FarmId is null && c.Home is null && Distance2(c, p) < 56 * 56) < PerPlayer)
                Spawn(world, p);
        }
    }

    /// <summary>Fait apparaître les animaux d'élevage proches, et retire ceux qui n'existent plus.</summary>
    private void Settle(World world, IReadOnlyList<Presence> players)
    {
        var now = _clock();
        _creatures.RemoveAll(c => c.FarmId is { } id && Farm.Find(id) is null);
        foreach (var a in Farm.All)
        {
            var live = _creatures.FirstOrDefault(c => c.FarmId == a.Id);
            if (live is null)
            {
                if (!players.Any(p => (a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z) < 60 * 60) ||
                    world.Peek(Cell(a.X, a.Y, a.Z)) is null)
                    continue;
                live = Add(a.Species, a.X, a.Y, a.Z);
                live.FarmId = a.Id;
            }
            live.Young = now - a.BornMs < GrowUpMs;
        }
    }

    /// <summary>Un geste envers un animal : le nourrir avec du blé, ou ramasser son duvet.</summary>
    public Interaction Interact(int creatureId, int held)
    {
        if (_creatures.FirstOrDefault(c => c.Id == creatureId) is not { } c) return default;
        if (held == PetrifyGesture)
        {
            if (c.Species != Species.Rodeur) return default;
            _creatures.Remove(c);
            return new(false, (int)Block.Cristal, 2, "Le rôdeur est changé en pierre et se brise.");
        }
        if (c.Species == Species.Dragon)
        {
            if (c.Anim == Anim.Vol) return new(false, 0, 0, "Il file trop haut.");
            if (held != Items.Ragout) return new(false, 0, 0, "Il te toise. Une odeur de ragoût, peut-être ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il t'a déjà fait ce présent.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, Items.Ecaille, 1, "Le dragon carmin te laisse une écaille.");
        }
        if (c.Species == Species.Carpe)
        {
            if (held != Items.Filet) return new(false, 0, 0, "Elle te file entre les doigts : il faut un filet.");
            _creatures.Remove(c);
            return new(false, Items.Poisson, 1, "Une carpe-lune dans le filet !");
        }
        if (c.Species is Species.Kitsa or Species.Neli) return new(false, 0, 0, "Un salut de la main.");
        if (c.Species == Species.Rodeur)
        {
            // Un outil compte double.
            c.Wounds += held is >= Items.PiocheBois and <= Items.HachePierre ? 2 : 1;
            c.Timer = 0;
            if (c.Wounds < 4) return new(false, 0, 0, "Le rôdeur recule.");
            _creatures.Remove(c);
            return new(false, (int)Block.Cristal, 1, "Le rôdeur se dissipe et laisse un cristal.");
        }
        if (c.Species == Species.Fouisseur)
        {
            if (held != Items.Graines) return new(false, 0, 0, "Il renifle : des graines ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a rien trouvé de plus pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, (int)Block.AmbreBraise, 1, "Le fouisseur déterre un morceau d'ambre.");
        }
        if (c.Species == Species.Cabri)
        {
            if (held != Items.Baie) return new(false, 0, 0, "Il renifle tes poches : une baie ?");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a rien trouvé de plus pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, (int)Block.Lunargent, 1, "Le cabri gratte la roche et déterre un éclat de lunargent.");
        }
        if (c.Species == Species.Balancin)
        {
            if (held != Items.Baie) return new(false, 0, 0, "Il lorgne les baies-lanternes.");
            if (_clock() < c.NextGiftMs) return new(false, 0, 0, "Il n'a plus de nectar pour le moment.");
            c.NextGiftMs = _clock() + DownMs;
            return new(true, Items.Nectar, 1, "Le balancin te rapporte du nectar.");
        }
        if (c.Species != Species.Pelotin)
            return new(false, 0, 0, "Il ne se laisse pas apprivoiser.");
        var now = _clock();
        var known = c.FarmId is { } id ? Farm.Find(id) : null;

        if (held != Items.Ble)
        {
            if (known is null) return new(false, 0, 0, "Donne-lui du blé-lune pour l'apprivoiser.");
            if (c.Young) return new(false, 0, 0, "Ce petit n'a pas encore de duvet.");
            if (now < known.NextDownMs) return new(false, 0, 0, "Son duvet n'a pas encore repoussé.");
            Farm.Put(known with { NextDownMs = now + DownMs, UpdatedUtcMs = now });
            return new(false, Items.Duvet, 1 + random.Next(2), "Tu récoltes un duvet de lune.");
        }

        if (known is null)
        {
            if (Farm.Full) return new(false, 0, 0, "Ton élevage est complet.");
            var tamed = new FarmAnimal(Guid.NewGuid().ToString("N"), c.Species, c.X, c.Y, c.Z,
                now - GrowUpMs, now, now + DownMs, now, now);
            if (!Farm.Put(tamed)) return default;
            c.FarmId = tamed.Id;
            return new(true, 0, 0, "Le pelotin reste près d'ici désormais.");
        }

        known = known with { X = c.X, Y = c.Y, Z = c.Z, FedMs = now, UpdatedUtcMs = now };
        var message = "Il se régale.";
        var mate = c.Young || now < known.NextBreedMs ? null : _creatures
            .Where(o => o != c && !o.Young && o.FarmId is not null && (o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z) < 36)
            .Select(o => Farm.Find(o.FarmId!))
            .FirstOrDefault(a => a is not null && now - a.FedMs < FedMs && now >= a.NextBreedMs);
        if (mate is not null && !Farm.Full)
        {
            known = known with { NextBreedMs = now + BreedMs };
            Farm.Put(mate with { NextBreedMs = now + BreedMs, UpdatedUtcMs = now });
            Farm.Put(new FarmAnimal(Guid.NewGuid().ToString("N"), c.Species, c.X, c.Y, c.Z,
                now, 0, now + GrowUpMs, now + GrowUpMs, now));
            message = "Un petit pelotin est né !";
        }
        Farm.Put(known);
        return new(true, 0, 0, message);
    }

    private static bool Water(World world, double x, double y, double z) => world.Peek(Cell(x, y, z)) == Block.Eau;

    /// <summary>Une orque sauvage au large, là où l'eau est assez profonde.</summary>
    private bool SpawnOrca(World world, Presence near)
    {
        if (_creatures.Any(c => c.Species == Species.Orque && Distance2(c, near) < 90 * 90)) return false;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 14 + random.NextDouble() * 22;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        double y = WorldConst.SeaLevel - 3;
        if (!Water(world, x, y - 2, z) || !Water(world, x, y + 2, z)) return false;
        Add(Species.Orque, x, y, z);
        return true;
    }

    /// <summary>Un banc de carpes dans les lacs.</summary>
    private bool SpawnFish(World world, Presence near)
    {
        var angle = random.NextDouble() * Math.Tau;
        var distance = 8 + random.NextDouble() * 24;
        double x = near.X + Math.Cos(angle) * distance, z = near.Z + Math.Sin(angle) * distance;
        if (!world.Generator.IsLake((int)Math.Floor(x), (int)Math.Floor(z)) ||
            !Water(world, x, WorldConst.SeaLevel - 1, z) || !Water(world, x, WorldConst.SeaLevel, z)) return false;
        for (var i = random.Next(2, 5); i > 0; i--)
            Add(Species.Carpe, x + random.NextDouble() - 0.5, WorldConst.SeaLevel - 0.4, z + random.NextDouble() - 0.5);
        return true;
    }

    private void Swim(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        c.Timer -= dt;
        if (nearest.Held == CompanionData.FavoriteFood(c.Species) && distance < 10)
        {
            c.Yaw = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));
            (c.Anim, c.Timer) = (distance > 3 ? Anim.Marche : Anim.Curieux, 0.5);
        }
        else if (c.Timer <= 0)
        {
            c.Anim = random.Next(4) == 0 ? Anim.Repos : Anim.Marche;
            c.Yaw = random.NextSingle() * MathF.Tau;
            c.Timer = 3 + random.NextDouble() * 5;
        }
        if (c.Anim != Anim.Marche) return;
        var speed = Creatures.Get(c.Species).Walk * dt;
        double x = c.X - Math.Sin(c.Yaw) * speed, z = c.Z - Math.Cos(c.Yaw) * speed;
        // Le museau reste dans l'eau.
        if (Water(world, x - Math.Sin(c.Yaw) * 1.5, c.Y + 0.5, z - Math.Cos(c.Yaw) * 1.5)) (c.X, c.Z) = (x, z);
        else c.Yaw += 2.4f;
    }

    /// <summary>Rare : un seul dragon carmin à la ronde, au-dessus des Pics de Brume.</summary>
    private void SummonDragon(World world, Presence near)
    {
        if (random.Next(40) != 0 || !world.Generator.IsMist((int)Math.Floor(near.X), (int)Math.Floor(near.Z)) ||
            _creatures.Any(c => c.Species == Species.Dragon))
            return;
        var angle = random.NextDouble() * Math.Tau;
        var dragon = Add(Species.Dragon, near.X + Math.Cos(angle) * 56, 300, near.Z + Math.Sin(angle) * 56);
        (dragon.AnchorX, dragon.AnchorZ, dragon.Anim, dragon.Timer) = (near.X, near.Z, Anim.Vol, 30);
    }

    /// <summary>Il tourne en rond dans le ciel, puis se pose un moment sur un sommet.</summary>
    private void Soar(World world, Creature c, double dt)
    {
        c.Timer -= dt;
        var model = Creatures.Get(c.Species);
        var ground = world.Generator.HeightAt((int)Math.Floor(c.X), (int)Math.Floor(c.Z)) + 1.0;
        if (c.Anim != Anim.Vol)
        {
            if (c.Timer <= 0) (c.Anim, c.Timer) = (Anim.Vol, 35 + random.NextDouble() * 20);
            return;
        }
        double dx = c.X - c.AnchorX, dz = c.Z - c.AnchorZ, radius = Math.Max(1, Math.Sqrt(dx * dx + dz * dz));
        // La tangente du cercle, ramenée vers un rayon de 40 blocs.
        var pull = Math.Clamp((radius - 40) / 30, -1, 1);
        double vx = -dz / radius - dx / radius * pull, vz = dx / radius - dz / radius * pull;
        var length = Math.Sqrt(vx * vx + vz * vz);
        c.Yaw = (float)Math.Atan2(-vx, -vz);
        var landing = c.Timer <= 0;
        var speed = model.Run * dt * (landing ? 0.35 : 1);
        c.X += vx / length * speed;
        c.Z += vz / length * speed;
        var wanted = landing ? ground : Math.Min(330, Math.Max(ground + 25, 285));
        c.Y += Math.Clamp(wanted - c.Y, -10 * dt, 10 * dt);
        if (landing && Math.Abs(c.Y - ground) < 0.5)
            (c.Y, c.Anim, c.Timer) = (ground, random.Next(2) == 0 ? Anim.Repos : Anim.Sommeil, 25);
    }

    /// <summary>Chaque maison d'un village proche a son habitant.</summary>
    private void SettleVillage(World world, Presence near)
    {
        var (vx, vz) = ((int)Math.Floor(near.X / 256), (int)Math.Floor(near.Z / 256));
        if (world.Generator.VillageIn(vx, vz) is not { } village) return;
        foreach (var nest in village.Nests)
        {
            if ((nest.X - near.X) * (nest.X - near.X) + (nest.Z - near.Z) * (nest.Z - near.Z) > 60 * 60 ||
                _creatures.Any(c => c.Home == nest) || world.Peek(new BlockPos(nest.X, nest.Y, nest.Z)) is null)
                continue;
            Add(village.People == People.Neli ? Species.Neli : Species.Kitsa, nest.X + 0.5, nest.Y + 1, nest.Z + 0.5).Home = nest;
        }
    }

    /// <summary>Un Kitsa vaque autour de son nid et se tourne vers les visiteurs.</summary>
    private void Dwell(World world, Creature c, Nest home, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        double hx = home.X + 0.5 - c.X, hz = home.Z + 0.5 - c.Z;
        c.Timer -= dt;
        if (distance < 4)
            (c.Anim, c.Yaw, c.Timer) = (Anim.Curieux, (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z)), 1);
        else if (hx * hx + hz * hz > 2)
            (c.Anim, c.Yaw, c.Timer) = (Anim.Marche, (float)Math.Atan2(-hx, -hz), 0.5);
        else if (c.Timer <= 0)
        {
            c.Anim = night && random.NextDouble() < 0.7 ? Anim.Sommeil : random.Next(3) == 0 ? Anim.Marche : Anim.Repos;
            c.Yaw = random.NextSingle() * MathF.Tau;
            c.Timer = c.Anim == Anim.Marche ? 1 : 3 + random.NextDouble() * 5;
        }
        if (c.Anim != Anim.Marche) return;
        var speed = Creatures.Get(c.Species).Walk * dt;
        if (!Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed)) c.Anim = Anim.Repos;
    }

    private static bool IsDeep(World world, Presence p) =>
        p.Y < world.Generator.HeightAt((int)Math.Floor(p.X), (int)Math.Floor(p.Z)) - 14;

    /// <summary>Vrai si une lumière posée ou un champignon éclaire à moins de six blocs.</summary>
    public static bool NearLight(World world, double x, double y, double z)
    {
        var at = Cell(x, y + 0.5, z);
        for (var dy = -3; dy <= 3; dy++)
        for (var dz = -6; dz <= 6; dz++)
        for (var dx = -6; dx <= 6; dx++)
            if (world.Peek(at.Offset(dx, dy, dz)) is { } b && LightField.Emission(b) > 0)
                return true;
        return false;
    }

    /// <summary>Un rôdeur sort de l'ombre, sur un sol libre et jamais dans la lumière.</summary>
    private void SpawnShadow(World world, Presence near)
    {
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var angle = random.NextDouble() * Math.Tau;
            var distance = 10 + random.NextDouble() * 12;
            var x = (int)Math.Floor(near.X + Math.Cos(angle) * distance);
            var z = (int)Math.Floor(near.Z + Math.Sin(angle) * distance);
            for (var y = (int)near.Y + 3; y > (int)near.Y - 6; y--)
            {
                if (world.Peek(new BlockPos(x, y - 1, z)) is not { } floor || !Blocks.IsSolid(floor) || !Free(world, x, y, z))
                    continue;
                if (NearLight(world, x, y, z)) break;
                Add(Species.Rodeur, x + 0.5, y, z + 0.5);
                return;
            }
        }
    }

    /// <summary>Le rôdeur s'approche dans le noir et fuit la lumière.</summary>
    private void Prowl(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        var towards = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));
        c.Timer -= dt;
        if (c.Timer <= 0)
        {
            c.Timer = 0.6;
            c.Lit = NearLight(world, c.X, c.Y, c.Z);
        }
        var model = Creatures.Get(c.Species);
        var speed = 0.0;
        if (c.Lit) (c.Anim, c.Yaw, speed) = (Anim.Fuite, towards + MathF.PI, model.Run);
        else if (distance < 1.3) (c.Anim, c.Yaw) = (Anim.Curieux, towards);
        else if (distance < 16 && Math.Abs(c.Y - nearest.Y) < 8) (c.Anim, c.Yaw, speed) = (Anim.Marche, towards, model.Run * 0.8);
        else c.Anim = Anim.Repos;
        if (speed > 0) Step(world, c, -Math.Sin(c.Yaw) * speed * dt, -Math.Cos(c.Yaw) * speed * dt);
    }

    private static BlockPos Cell(double x, double y, double z) =>
        new((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z));

    /// <summary>Un petit groupe de la même espèce, sur l'herbe, pas trop près.</summary>
    private void Spawn(World world, Presence near)
    {
        if (random.Next(5) == 0 && SpawnMount(world, near)) return;
        if (random.Next(4) == 0 && SpawnOrca(world, near)) return;
        if (SpawnFish(world, near)) return;
        var angle = random.NextDouble() * Math.Tau;
        var distance = 18 + random.NextDouble() * 24;
        double cx = near.X + Math.Cos(angle) * distance, cz = near.Z + Math.Sin(angle) * distance;
        var species = random.Next(2) == 0 ? Species.CerfLanterne : Species.Pelotin;
        for (var i = random.Next(2, 4); i > 0; i--)
        {
            double x = cx + random.NextDouble() * 6 - 3, z = cz + random.NextDouble() * 6 - 3;
            int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z), y = world.Generator.HeightAt(bx, bz);
            var ground = world.Peek(new BlockPos(bx, y, bz));
            if (ground is Block.Herbe or Block.Mousse or Block.SableAmbre or Block.HerbeBrume && Free(world, bx, y + 1, bz))
                Add(ground switch { Block.Mousse => Species.Balancin, Block.SableAmbre => Species.Fouisseur, Block.HerbeBrume => Species.Cabri, _ => species },
                    x, y + 1, z);
        }
    }

    /// <summary>Une seule monture sauvage de chaque sorte à la fois près d'un joueur.</summary>
    private bool SpawnMount(World world, Presence near)
    {
        var species = random.Next(2) == 0 ? Species.FeeDragon : Species.Drake;
        if (_creatures.Any(c => c.Species == species && Distance2(c, near) < 90 * 90)) return false;
        var angle = random.NextDouble() * Math.Tau;
        var x = (int)Math.Floor(near.X + Math.Cos(angle) * 36);
        var z = (int)Math.Floor(near.Z + Math.Sin(angle) * 36);
        var y = world.Generator.HeightAt(x, z);
        var ground = world.Peek(new BlockPos(x, y, z));
        if (ground is not (Block.Herbe or Block.Mousse or Block.SableAmbre or Block.HerbeBrume) || !Free(world, x, y + 1, z)) return false;
        // Le basilic vit dans les canyons, et nulle part ailleurs.
        if (ground == Block.SableAmbre) species = Species.Basilic;
        if (_creatures.Any(c => c.Species == species && Distance2(c, near) < 90 * 90)) return false;
        Add(species, x + 0.5, y + 1, z + 0.5);
        return true;
    }

    private static bool Free(World world, int x, int y, int z) =>
        world.Peek(new BlockPos(x, y, z)) is { } a && !Blocks.IsSolid(a) && a is not (Block.Eau or Block.Lave) &&
        world.Peek(new BlockPos(x, y + 1, z)) is { } b && !Blocks.IsSolid(b) && b is not (Block.Eau or Block.Lave);

    private void Live(World world, Creature c, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var model = Creatures.Get(c.Species);
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, nearest));
        var running = _players[nearest.Id].Speed > 5.2;
        var towards = (float)Math.Atan2(-(nearest.X - c.X), -(nearest.Z - c.Z));

        var mount = CompanionData.IsMount(c.Species);
        var tempted = (c.Species == Species.Pelotin && nearest.Held is Items.Ble or Items.Graines && distance < 10) ||
                      (c.Species is Species.Balancin or Species.Cabri && nearest.Held == Items.Baie && distance < 10) ||
                      (c.Species == Species.Fouisseur && nearest.Held == Items.Graines && distance < 10) ||
                      (mount && nearest.Held == CompanionData.FavoriteFood(c.Species) && !running && distance < 8);
        // Le cerf et les montures se méfient de qui court ; le cerf, aussi de qui s'approche trop.
        var scared = !tempted && ((c.Species == Species.CerfLanterne && distance < 2.5) ||
                                  ((c.Species == Species.CerfLanterne || mount) && running && distance < 11));

        c.Timer -= dt;
        var home = c.FarmId is { } farm ? Farm.Find(farm) : null;
        if (!tempted && home is not null && (c.X - home.X) * (c.X - home.X) + (c.Z - home.Z) * (c.Z - home.Z) > 16)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Marche, (float)Math.Atan2(-(home.X - c.X), -(home.Z - c.Z)), 1);
        }
        else if (scared)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Fuite, towards + MathF.PI, 2.5);
        }
        else if (tempted)
        {
            c.Yaw = towards;
            (c.Anim, c.Timer) = (distance > 2 ? Anim.Marche : Anim.Curieux, 0.5);
        }
        else if (c.Timer <= 0)
        {
            var roll = random.NextDouble();
            c.Anim = night && roll < 0.7 ? Anim.Sommeil
                : distance < 7 && roll < 0.5 ? Anim.Curieux
                : roll < 0.6 ? Anim.Repos : Anim.Marche;
            c.Timer = c.Anim == Anim.Sommeil ? 8 + random.NextDouble() * 10 : 2 + random.NextDouble() * 4;
            if (c.Anim == Anim.Marche) c.Yaw = random.NextSingle() * MathF.Tau;
            if (c.Anim == Anim.Curieux) c.Yaw = towards;
        }

        if (c.Anim is Anim.Marche or Anim.Fuite)
        {
            var speed = (c.Anim == Anim.Fuite ? model.Run : model.Walk) * dt;
            if (!Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed))
            {
                // Obstacle : on tourne et on réessaie.
                c.Yaw += 1.1f + random.NextSingle();
            }
        }
    }

    /// <summary>Avance d'un pas : monte d'un bloc, descend de trois au plus, évite l'eau.</summary>
    internal static bool Step(World world, Creature c, double dx, double dz, int climb = 1)
    {
        // On regarde un peu plus loin que le pas, pour ne pas entrer la tête dans un mur.
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length <= 0) return true;
        int ax = (int)Math.Floor(c.X + dx + dx / length * 0.4), az = (int)Math.Floor(c.Z + dz + dz / length * 0.4);
        var y = (int)Math.Floor(c.Y + 0.01);
        if (!Free(world, ax, y, az))
        {
            var up = 1;
            while (up <= climb && !Free(world, ax, y + up, az)) up++;
            if (up > climb) return false;
            y += up;
        }
        else
        {
            var drop = 0;
            while (world.Peek(new BlockPos(ax, y - 1, az)) is { } below && !Blocks.IsSolid(below))
            {
                if (below is Block.Eau or Block.Lave || ++drop > 3) return false;
                y--;
            }
        }
        (c.X, c.Y, c.Z) = (c.X + dx, y, c.Z + dz);
        return true;
    }
}
