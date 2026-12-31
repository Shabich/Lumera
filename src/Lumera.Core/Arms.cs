namespace Lumera.Core;

/// <summary>La façon de se battre d'une arme.</summary>
public enum ArmKind { Dagger, Maul, Scythe, Harpoon, Whip, Shield, Bow, Sling, Blowpipe, Disc, Staff, Pot }

/// <summary>
/// Une arme de l'arsenal. Les dégâts sont en demi-coups (une main : 2 ; l'épée de lunargent : 10).
/// </summary>
public sealed record Arm(int Item, ArmKind Kind, int Melee, double Cooldown)
{
    /// <summary>Portée d'un coup au contact, en blocs (la main : 6).</summary>
    public float Reach { get; init; } = Arms.HandReach;
    /// <summary>Force du recul (1 : normal ; négatif : la créature est tirée vers soi).</summary>
    public double Knock { get; init; } = 1;

    // Ce qui part de la main (clic droit).
    /// <summary>L'objet dépensé à chaque tir ; 0 : aucun.</summary>
    public int Ammo { get; init; }
    /// <summary>Secondes à garder le clic pour la pleine puissance ; 0 : part tout de suite.</summary>
    public double Draw { get; init; }
    /// <summary>Dégâts au tir le plus faible, puis à pleine puissance.</summary>
    public int ShotMin { get; init; }
    public int ShotMax { get; init; }
    public double Speed { get; init; }
    public double Gravity { get; init; }

    public bool Shoots => Speed > 0;
}

/// <summary>Les armes du jeu, leurs chiffres et leurs règles.</summary>
public static class Arms
{
    public const int Fleche = 1100, Arc = 1101, Harpon = 1102, Dague = 1103, Masse = 1104, Pavois = 1105, Fronde = 1106,
        Galet = 1107, Sarbacane = 1108, Dard = 1109, Volant = 1110, BatonEclats = 1111, Eclat = 1112, PotBraise = 1113,
        Fouet = 1114, Faux = 1115;

    /// <summary>La portée de la main et des outils.</summary>
    public const float HandReach = 6;
    /// <summary>Le marteau frappe aussi autour de sa cible, et le pot éclate, dans ce rayon.</summary>
    public const double MaulRadius = 2.5, PotRadius = 3;
    /// <summary>Secondes de sommeil d'un dard, et part des coups que le pavois arrête de face.</summary>
    public const double SleepSeconds = 8, ShieldBlock = 0.75;

    public static readonly IReadOnlyList<Arm> All =
    [
        new(Arc, ArmKind.Bow, 2, 0.45) { Ammo = Fleche, Draw = 1, ShotMin = 4, ShotMax = 14, Speed = 34, Gravity = 14 },
        new(Harpon, ArmKind.Harpoon, 8, 0.6) { Reach = 8.5f, Draw = 0.7, ShotMin = 7, ShotMax = 12, Speed = 26, Gravity = 12 },
        new(Dague, ArmKind.Dagger, 5, 0.22) { Reach = 4.5f, Knock = 0.4 },
        new(Masse, ArmKind.Maul, 14, 1.1) { Knock = 2.6 },
        new(Pavois, ArmKind.Shield, 3, 0.6) { Knock = 1.6 },
        new(Fronde, ArmKind.Sling, 2, 0.35) { Ammo = Galet, Draw = 0.5, ShotMin = 3, ShotMax = 7, Speed = 26, Gravity = 18 },
        new(Sarbacane, ArmKind.Blowpipe, 2, 0.8) { Ammo = Dard, ShotMin = 2, ShotMax = 2, Speed = 38, Gravity = 6 },
        new(Volant, ArmKind.Disc, 3, 0.5) { ShotMin = 6, ShotMax = 6, Speed = 20 },
        new(BatonEclats, ArmKind.Staff, 3, 0.6) { Ammo = Eclat, ShotMin = 9, ShotMax = 9, Speed = 24 },
        new(PotBraise, ArmKind.Pot, 2, 0.8) { Ammo = PotBraise, ShotMin = 12, ShotMax = 12, Speed = 17, Gravity = 18 },
        new(Fouet, ArmKind.Whip, 5, 0.55) { Reach = 9, Knock = -1 },
        new(Faux, ArmKind.Scythe, 7, 0.75),
    ];

    private static readonly Dictionary<int, Arm> ByItem = All.ToDictionary(a => a.Item);

    /// <summary>Le crachat de la fée-dragon qu'on monte : pas un objet, seulement un tir faible.</summary>
    public const int Breath = 1;
    public const int BreathDamage = 2;
    public const double BreathCooldown = 1.2;

    public static Arm? Of(int item) => ByItem.GetValueOrDefault(item);

    public static float ReachOf(int item) => Of(item)?.Reach ?? HandReach;
    public static double CooldownOf(int item) => Of(item)?.Cooldown ?? 0.45;

    /// <summary>Le harpon et le volant reviennent d'eux-mêmes : un seul en vol à la fois.</summary>
    public static bool Returns(ArmKind kind) => kind is ArmKind.Harpoon or ArmKind.Disc;

    /// <summary>
    /// La force d'un coup au contact, en demi-coups : un outil vaut le double d'une main, une épée bien davantage.
    /// </summary>
    public static int Halves(int held, bool armored = false)
    {
        if (Of(held) is { } arm) return arm.Melee;
        if (Lumera.Core.Items.IsKnown(held) && Lumera.Core.Items.Get(held) is { Tool: ToolKind.Sword, Tier: > 0 } sword) return 4 + 2 * sword.Tier;
        return held is >= Lumera.Core.Items.PiocheBois and <= Lumera.Core.Items.HachePierre ? 4 : armored ? 1 : 2;
    }

    /// <summary>Les dégâts d'un tir selon la puissance (0 à 1).</summary>
    public static int ShotDamage(Arm arm, double charge) =>
        (int)Math.Round(arm.ShotMin + (arm.ShotMax - arm.ShotMin) * Math.Clamp(charge, 0, 1));

    /// <summary>En dessous, l'arc n'est pas assez tendu : rien ne part.</summary>
    public const double MinCharge = 0.2;

    public static bool Behind(Creature c, double x, double z)
    {
        double dx = x - c.X, dz = z - c.Z, far = Math.Sqrt(dx * dx + dz * dz);
        // Une créature regarde vers (-sin, -cos) de son cap.
        return far > 0.05 && (-Math.Sin(c.Yaw) * dx - Math.Cos(c.Yaw) * dz) / far < -0.5;
    }

    /// <summary>Ce qui vient de là est-il devant celui qui regarde avec ce cap ?</summary>
    public static bool Faces(float yaw, double x, double z, double fromX, double fromZ)
    {
        double dx = fromX - x, dz = fromZ - z, far = Math.Sqrt(dx * dx + dz * dz);
        return far < 0.05 || (-Math.Sin(yaw) * dx - Math.Cos(yaw) * dz) / far > 0.2;
    }

    /// <summary>L'attaque d'un monstre arrêtée par le pavois : peu de dégâts, plus de venin ni de poussée.</summary>
    public static Menace Shielded(Menace m) => m with
    {
        Damage = m.Damage * (1 - ShieldBlock), Venom = 0, Push = m.Push * 0.25, Lift = false, Slow = Math.Max(m.Slow, 0.8),
        Choke = m.Choke * (1 - ShieldBlock), Hunger = m.Hunger * (1 - ShieldBlock), Steals = false,
    };

    internal static ItemInfo[] Items() =>
    [
        new(Fleche, "Flèche", "Pour l'arc. On la ramasse là où elle s'est plantée.", Tile.Fleche),
        new(Arc, "Arc de veilleur", "Garde le clic droit pour le bander, relâche pour tirer une flèche.", Tile.ArcVeilleur, 1, ToolKind.Ranged, 1),
        new(Harpon, "Harpon à liane", "Longue portée au contact. Garde le clic droit puis relâche : la liane le ramène.", Tile.Harpon, 1, ToolKind.Weapon, 2),
        new(Dague, "Dague de croc", "Très rapide, mais courte. Trois fois plus forte dans le dos.", Tile.Dague, 1, ToolKind.Weapon, 1),
        new(Masse, "Masse d'Orune", "Lente. Elle envoie loin et blesse aussi les monstres autour.", Tile.Masse, 1, ToolKind.Weapon, 3),
        new(Pavois, "Pavois de planches", "Garde le clic droit : il arrête les trois quarts des coups venus de face.", Tile.Pavois, 1, ToolKind.Shield, 1),
        new(Fronde, "Fronde kitsa", "Garde le clic droit, relâche : lance un galet en cloche.", Tile.Fronde, 1, ToolKind.Ranged, 1),
        new(Galet, "Galet de fronde", "Pour la fronde.", Tile.Galet),
        new(Sarbacane, "Sarbacane nélis", "Clic droit : un dard qui endort la créature quelques secondes.", Tile.Sarbacane, 1, ToolKind.Ranged, 1),
        new(Dard, "Dard de sommeil", "Pour la sarbacane.", Tile.Dard),
        new(Volant, "Volant aïran", "Clic droit : il file, traverse les créatures, et revient dans ta main.", Tile.Volant, 1, ToolKind.Ranged, 2),
        new(BatonEclats, "Bâton d'éclats", "Clic droit : un trait de lumière, droit devant. Use un éclat de cristal.", Tile.BatonEclats, 1, ToolKind.Ranged, 3),
        new(Eclat, "Éclat de cristal", "Pour le bâton d'éclats.", Tile.Eclat),
        new(PotBraise, "Pot de braise", "Clic droit : on le jette, il éclate en lumière et blesse tout ce qui menace autour.", Tile.PotBraise, 16),
        new(Fouet, "Fouet de liane", "Longue portée : il tire la créature vers toi.", Tile.Fouet, 1, ToolKind.Weapon, 1),
        new(Faux, "Faux des blés-lune", "Un grand arc : elle fauche tous les monstres devant toi.", Tile.Faux, 1, ToolKind.Weapon, 2),
    ];

    internal static int Uses(int item) => item switch
    {
        Arc => 250, Harpon => 300, Dague => 250, Masse => 500, Pavois => 300, Fronde => 200, Sarbacane => 200,
        Volant => 250, BatonEclats => 400, Fouet => 250, Faux => 350,
        _ => 0,
    };

    internal static Recipe[] Recipes() =>
    [
        new(Fleche, 6, [(Core.Items.Baton, 1), (Core.Items.Plume, 1), ((int)Block.Pierre, 1)], Station.Workbench),
        new(Arc, 1, [(Core.Items.Baton, 3), ((int)Block.Liane, 3)], Station.Workbench),
        new(Harpon, 1, [(Core.Items.Baton, 2), ((int)Block.Lunargent, 1), ((int)Block.Liane, 2)], Station.Workbench),
        new(Dague, 1, [(Core.Items.Croc, 2), (Core.Items.Baton, 1)], Station.Workbench),
        new(Masse, 1, [((int)Block.Pierre, 6), ((int)Block.Lunargent, 1), (Core.Items.Baton, 2)], Station.Workbench),
        new(Pavois, 1, [((int)Block.Planches, 6), ((int)Block.Liane, 1)], Station.Workbench),
        new(Fronde, 1, [((int)Block.Liane, 3), (Core.Items.Cuir, 1)], Station.Workbench),
        new(Galet, 8, [((int)Block.Pierre, 1)], Station.Hand),
        new(Sarbacane, 1, [((int)Block.Roseau, 3)], Station.Workbench),
        new(Dard, 6, [((int)Block.Roseau, 1), ((int)Block.HerbeLueur, 1)], Station.Workbench),
        new(Volant, 1, [(Core.Items.Plume, 2), ((int)Block.PierrePlume, 2), ((int)Block.Planches, 1)], Station.Workbench),
        new(BatonEclats, 1, [(Core.Items.Baton, 2), ((int)Block.Cristal, 3), ((int)Block.Lunargent, 1)], Station.Workbench),
        new(Eclat, 8, [((int)Block.Cristal, 1)], Station.Hand),
        new(PotBraise, 3, [((int)Block.AmbreBraise, 1), ((int)Block.ChampignonPhare, 1)], Station.Workbench),
        new(Fouet, 1, [((int)Block.Liane, 4), (Core.Items.Baton, 1)], Station.Workbench),
        new(Faux, 1, [((int)Block.Pierre, 3), (Core.Items.Croc, 1), (Core.Items.Baton, 2)], Station.Workbench),
    ];
}
