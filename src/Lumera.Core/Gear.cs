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
    public static readonly IReadOnlyList<IReadOnlyList<int>> Families = [Capes, Bootses, Talismans];

    public static Gear Of(IEnumerable<int> items)
    {
        int cape = 0, boots = 0, talisman = 0;
        foreach (var item in items)
        {
            cape = Math.Max(cape, RankIn(Capes, item));
            boots = Math.Max(boots, RankIn(Bootses, item));
            talisman = Math.Max(talisman, RankIn(Talismans, item));
        }
        return new(cape, boots, talisman);
    }

    private static int RankIn(IReadOnlyList<int> family, int item)
    {
        for (var i = 0; i < family.Count; i++)
            if (family[i] == item) return i + 1;
        return 0;
    }

    // ----- Cape : on plane plus lentement, et les coups font moins mal. -----
    private static readonly double[] Glides = [0, 3.5, 3, 2.5, 2];
    private static readonly double[] Armors = [0, 0.05, 0.10, 0.15, 0.25];

    /// <summary>Vitesse de descente en planant (0 : on ne plane pas).</summary>
    public static double GlideSpeed(int cape) => Glides[cape];
    /// <summary>Part des dégâts arrêtée par la cape (coups, morsures, lave, chutes, venin).</summary>
    public double Armor => Armors[Cape];

    // ----- Bottes : saut plus haut, chutes adoucies, puis un peu de vitesse (jamais plus de 10 %). -----
    private static readonly double[] Jumps = [8.6, 9.2, 10.2, 11.5, 12.6];
    private static readonly double[] Falls = [0, 0.35, 0.70, 1, 1];
    private static readonly double[] Paces = [1, 1, 1, 1.05, 1.10];

    public static double JumpSpeed(int boots) => Jumps[boots];
    /// <summary>Part des dégâts de chute arrêtée par les bottes (1 : les chutes ne font plus mal).</summary>
    public static double FallWard(int boots) => Falls[boots];
    public static double Pace(int boots) => Paces[boots];

    // ----- Talisman : la vie revient, la sève aussi, et il protège de la lave. -----
    private static readonly double[] Regens = [0, 0.1, 0.2, 0.3, 0.45];
    private static readonly double[] Saps = [0, 0, 0.25, 0.5, 1];
    private static readonly double[] Lavas = [0, 0, 0, 0.5, 1];

    /// <summary>Vie rendue par seconde (2 points = 1 cœur), tant qu'on n'a pas le ventre vide.</summary>
    public double Regen => Regens[Talisman];
    /// <summary>De combien la sève revient plus vite (0,5 : moitié plus vite).</summary>
    public double SapBonus => Saps[Talisman];
    /// <summary>Part de la brûlure de lave arrêtée par le talisman (1 : la lave ne fait rien).</summary>
    public double LavaWard => Lavas[Talisman];
}
