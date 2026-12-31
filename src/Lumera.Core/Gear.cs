namespace Lumera.Core;

/// <summary>
/// Les parures (cape, bottes, talisman) : quatre rangs chacune, de commun à très rare. Elles agissent
/// dès qu'elles sont dans le sac, et seule la meilleure de chaque sorte compte (rien ne s'additionne).
/// Ici, le rang va de 1 à 4 ; 0 veut dire « aucune ».
/// </summary>
public readonly record struct Gear(int Cape, int Boots, int Talisman)
{
    /// <summary>Les trois familles, du rang 1 au rang 4. Les trois anciens objets gardent leur numéro.</summary>
    public static readonly IReadOnlyList<int> Capes = [Items.Cape, Items.CapeLunargent, Items.CapeCristal, Items.CapeCarmine];
    public static readonly IReadOnlyList<int> Bootses = [Items.BottesCuir, Items.BottesLunargent, Items.Bottes, Items.BottesCarmine];
    public static readonly IReadOnlyList<int> Talismans = [Items.TalismanCuir, Items.TalismanLunargent, Items.TalismanAmbre, Items.Talisman];
    /// <summary>Les pièces d'armure : trois rangs (cuir, lunargent, écaille).</summary>
    public static readonly IReadOnlyList<int> Helmets = [Items.CasqueCuir, Items.CasqueLunargent, Items.CasqueEcaille];
    public static readonly IReadOnlyList<int> Chestplates = [Items.PlastronCuir, Items.PlastronLunargent, Items.PlastronEcaille];
    public static readonly IReadOnlyList<int> Leggings = [Items.JambieresCuir, Items.JambieresLunargent, Items.JambieresEcaille];
    public static readonly IReadOnlyList<IReadOnlyList<int>> Families = [Capes, Bootses, Talismans];
    public static readonly IReadOnlyList<IReadOnlyList<int>> Armors = [Helmets, Chestplates, Leggings];

    public int Helmet { get; init; }
    public int Chest { get; init; }
    public int Legs { get; init; }

    /// <summary>Les conques de souffle (rang 1 et 2) : on reste bien plus longtemps sous l'eau.</summary>
    public static readonly IReadOnlyList<int> Conches = [Abysses.Conque, Abysses.GrandeConque];
    private static readonly double[] ConchAir = [1, 3, 8];
    public int Conch { get; init; }
    public double AirFactor => ConchAir[Conch];

    public static Gear Of(IEnumerable<int> items)
    {
        int cape = 0, boots = 0, talisman = 0;
        items = items as ICollection<int> ?? [.. items];
        foreach (var item in items)
        {
            cape = Math.Max(cape, RankIn(Capes, item));
            boots = Math.Max(boots, RankIn(Bootses, item));
            talisman = Math.Max(talisman, RankIn(Talismans, item));
        }
        // Le casque à lanterne éclaire comme un talisman de lunargent.
        if (items.Contains(Items.CasqueLanterne)) talisman = Math.Max(talisman, 2);
        var conch = 0;
        foreach (var item in items) conch = Math.Max(conch, RankIn(Conches, item));
        int helmet = 0, chest = 0, legs = 0;
        foreach (var item in items)
        {
            helmet = Math.Max(helmet, RankIn(Helmets, item));
            chest = Math.Max(chest, RankIn(Chestplates, item));
            legs = Math.Max(legs, RankIn(Leggings, item));
        }
        return new(cape, boots, talisman) { Helmet = helmet, Chest = chest, Legs = legs, Conch = conch };
    }

    /// <summary>« Long souffle » (talisman), « Pas du vent » (bottes) et « Grande voile » (cape) : niveaux 0 à 3.</summary>
    public int Breath { get; init; }
    public int Leap { get; init; }
    public int Sail { get; init; }

    /// <summary>
    /// Les parures d'un sac : le meilleur rang de chaque sorte, et le meilleur enchantement possédé dans
    /// cette sorte, même s'il est porté par une autre parure que la mieux classée.
    /// </summary>
    public static Gear Of(IEnumerable<Stack?> slots)
    {
        var owned = slots.OfType<Stack>().ToList();
        int Best(Enchantment e) => owned.Where(s => Enchants.Fits(s.Item, e)).Select(s => Enchants.Level(s.Enchant, e)).DefaultIfEmpty().Max();
        return Of(owned.Select(s => s.Item)) with
        {
            Breath = Best(Enchantment.LongSouffle), Leap = Best(Enchantment.PasDuVent), Sail = Best(Enchantment.GrandeVoile),
        };
    }

    private static int RankIn(IReadOnlyList<int> family, int item)
    {
        for (var i = 0; i < family.Count; i++)
            if (family[i] == item) return i + 1;
        return 0;
    }

    // ----- Cape : on plane de plus en plus longtemps, et les coups font moins mal. -----
    /// <summary>Vitesse de descente en planant, la même pour toutes les capes (et pour le drake).</summary>
    public const double GlideSpeed = 3.5;
    private static readonly double[] GlideTimes = [0, 4, 8, 15, 30];
    private static readonly double[] CapeArmors = [0, 0.05, 0.10, 0.15, 0.25];

    /// <summary>Combien de secondes on peut planer avant de toucher le sol (0 : on ne plane pas).</summary>
    public static double GlideTime(int cape) => GlideTimes[cape];

    // ----- Bottes : elles font courir plus longtemps, et arrêtent une petite part des dégâts. -----
    private static readonly double[] RunTimes = [8, 14, 22, 32, 45];

    /// <summary>Combien de secondes on peut courir à pied avant d'être essoufflé (0 : sans bottes).</summary>
    public static double RunTime(int boots) => RunTimes[boots];

    /// <summary>Secondes pour retrouver toute son endurance, en marchant puis à l'arrêt.</summary>
    public const double RestWalking = 6, RestStill = 3;
    /// <summary>Essoufflé, on ne recourt qu'après avoir retrouvé cette part (pas de marche-course saccadée).</summary>
    public const double SecondWind = 0.3;

    private static readonly double[] BootsArmors = [0, 0.03, 0.06, 0.10, 0.15];

    /// <summary>
    /// Part des dégâts arrêtée par la cape et les bottes (coups, morsures, lave, chutes, venin).
    /// Les deux se multiplient : chacune agit sur ce que l'autre a laissé passer.
    /// </summary>
    public double Armor => 1 - (1 - CapeArmors[Cape]) * (1 - BootsArmors[Boots])
        * (1 - HelmetArmors[Helmet]) * (1 - ChestArmors[Chest]) * (1 - LegArmors[Legs]);

    private static readonly double[] HelmetArmors = [0, 0.04, 0.07, 0.10];
    private static readonly double[] ChestArmors = [0, 0.08, 0.14, 0.20];
    private static readonly double[] LegArmors = [0, 0.06, 0.10, 0.14];

    // ----- Talisman : il brille autour de soi ; le dernier protège aussi de la lave. -----
    private static readonly float[] Lights = [0, 6, 9, 12, 16];

    /// <summary>Jusqu'où le talisman éclaire, en blocs (0 : il n'y en a pas).</summary>
    public float LightRadius => Lights[Talisman];
    /// <summary>Part de la brûlure de lave arrêtée par le talisman (1 : la lave ne fait rien).</summary>
    public double LavaWard => Talisman == 4 ? 1 : 0;
}
