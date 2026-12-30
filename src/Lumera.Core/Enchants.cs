namespace Lumera.Core;

/// <summary>
/// Les enchantements. Leur numéro est enregistré dans les sauvegardes : on ajoute à la fin,
/// sans jamais réordonner.
/// </summary>
public enum Enchantment
{
    Endurance, CreuseMontagne,
    // Yshael, Oumé, Séïl.
    ButinGenereux, MainHeureuse, SeveDouce, LongSouffle, PasDuVent, GrandeVoile,
}

/// <summary>Une partie d'une offrande : un nombre d'objets, pris parmi ceux de la liste.</summary>
public sealed record Offering(string Name, IReadOnlyList<int> Accepts, int Count)
{
    public int Owned(Bag bag) => Accepts.Sum(bag.Count);
}

/// <summary>
/// Les enchantements d'un objet tiennent dans un seul nombre : deux bits (niveau 0 à 3) par enchantement,
/// soit seize bits pour les huit (les coffres l'écrivent sur seize bits : pas de neuvième sans les élargir).
/// La divinité choisit : une offrande, et on sait ce qu'on obtient. C'est définitif.
/// </summary>
public static class Enchants
{
    public const int MaxLevel = 3, MaxPerItem = 2;

    public static readonly IReadOnlyList<Enchantment> All = Enum.GetValues<Enchantment>();

    public static string Name(Enchantment e) => e switch
    {
        Enchantment.Endurance => "Endurance",
        Enchantment.CreuseMontagne => "Creuse-montagne",
        Enchantment.ButinGenereux => "Butin généreux",
        Enchantment.MainHeureuse => "Main heureuse",
        Enchantment.SeveDouce => "Sève douce",
        Enchantment.LongSouffle => "Long souffle",
        Enchantment.PasDuVent => "Pas du vent",
        _ => "Grande voile",
    };

    public static string Roman(int level) => level switch { 1 => "I", 2 => "II", 3 => "III", _ => "" };

    public static string Effect(Enchantment e, int level) => e switch
    {
        Enchantment.Endurance => $"S'use {level + 1} fois moins vite.",
        Enchantment.CreuseMontagne => $"Casse la pierre et les minerais {level switch { 1 => "1,5", 2 => "2", _ => "2,5" }} fois plus vite.",
        Enchantment.ButinGenereux => $"Les créatures laissent plus d'objets (jusqu'à {level} de plus de chaque).",
        Enchantment.MainHeureuse => $"{level * 15} chances sur 100 de récolter en double (pas ce que tu as posé toi-même).",
        Enchantment.SeveDouce => $"Chaque coup te rend {level switch { 1 => "0,4", 2 => "0,8", _ => "1,2" }} point de vie.",
        Enchantment.LongSouffle => $"Sous l'eau, tu tiens {Vitals.Breath * (1 + 0.5 * level):0} secondes au lieu de {Vitals.Breath:0}.",
        Enchantment.PasDuVent => $"Tu sautes plus haut (environ {level switch { 1 => "1,8", 2 => "2,3", _ => "2,8" }} blocs).",
        _ => $"Tu planes {level switch { 1 => "1,5", 2 => "2", _ => "2,5" }} fois plus longtemps, et atterrir après avoir plané ne fait plus mal.",
    };

    /// <summary>Sur quoi il va, pour le dire au joueur.</summary>
    public static string Target(Enchantment e) => e switch
    {
        Enchantment.Endurance => "outils et armes",
        Enchantment.CreuseMontagne => "pioches",
        Enchantment.ButinGenereux => "épées et armes",
        Enchantment.SeveDouce => "épées et armes de mêlée",
        Enchantment.MainHeureuse => "pioches et haches",
        Enchantment.LongSouffle => "talismans",
        Enchantment.PasDuVent => "bottes",
        _ => "capes",
    };

    public static int Level(int packed, Enchantment e) => packed >> ((int)e * 2) & 3;

    public static int With(int packed, Enchantment e, int level) =>
        packed & ~(3 << ((int)e * 2)) | Math.Clamp(level, 0, MaxLevel) << ((int)e * 2);

    /// <summary>Cet enchantement peut-il aller sur cet objet ?</summary>
    public static bool Fits(int item, Enchantment e)
    {
        if (!Items.IsKnown(item)) return false;
        var tool = Items.Get(item).Tool;
        return e switch
        {
            Enchantment.Endurance => Durability.MaxUses(item) > 0,
            Enchantment.CreuseMontagne => tool == ToolKind.Pickaxe,
            Enchantment.ButinGenereux => tool is ToolKind.Sword or ToolKind.Weapon or ToolKind.Ranged,
            Enchantment.SeveDouce => tool is ToolKind.Sword or ToolKind.Weapon,
            Enchantment.MainHeureuse => tool is ToolKind.Pickaxe or ToolKind.Axe,
            Enchantment.LongSouffle => Gear.Talismans.Contains(item),
            Enchantment.PasDuVent => Gear.Bootses.Contains(item),
            _ => Gear.Capes.Contains(item),
        };
    }

    /// <summary>L'objet peut-il être présenté à l'autel de cette divinité ?</summary>
    public static bool Fits(int item, God god) => Gods.Of(god).Enchantments.Any(e => Fits(item, e));

    /// <summary>Faut-il récolter en double (« Main heureuse ») ? <paramref name="roll"/> : un tirage de 0 à 1.</summary>
    public static bool Doubles(int enchant, int held, Block block, double roll) =>
        roll < 0.15 * Level(enchant, Enchantment.MainHeureuse) && Items.UsesTool(block, held);

    /// <summary>La vie rendue par un coup (« Sève douce »).</summary>
    public static double Sap(int enchant) => 0.4 * Level(enchant, Enchantment.SeveDouce);

    /// <summary>Les enchantements d'un objet, avec leur niveau.</summary>
    public static IEnumerable<(Enchantment Kind, int Level)> Of(int packed) =>
        All.Select(e => (e, Level(packed, e))).Where(x => x.Item2 > 0);

    /// <summary>Un nombre reçu du réseau ou d'un fichier est-il possible pour cet objet ?</summary>
    public static bool IsValid(int item, int packed) => packed == Clamp(item, packed);

    /// <summary>Retire ce qui est impossible (fichier modifié à la main, objet disparu).</summary>
    public static int Clamp(int item, int packed)
    {
        var kept = 0;
        foreach (var (e, level) in Of(packed).Where(x => Fits(item, x.Kind)).Take(MaxPerItem))
            kept = With(kept, e, level);
        return kept;
    }

    /// <summary>« Creuse-montagne » : par combien la pierre casse plus vite.</summary>
    public static double MiningSpeed(int packed) => 1 + 0.5 * Level(packed, Enchantment.CreuseMontagne);

    private static int[] Kits(string piece) => [.. Kit.Families.Select(f => (int)Kit.Find(f.Index, piece).First)];

    /// <summary>Ce que la divinité demande pour atteindre ce niveau (les mêmes pour ses deux enchantements).</summary>
    public static IReadOnlyList<Offering> Cost(God god, int level)
    {
        if (level == 3)
        {
            var relic = Gods.Of(god).Relic;
            return [new(Items.Get(relic).Name, [relic], 1)];
        }
        if (level is not (1 or 2)) return [];
        static Offering One(int item, int count) => new(Items.Get(item).Name, [item], count);
        static Offering Of(Block block, int count) => One((int)block, count);
        return (god, level) switch
        {
            (God.Dorrun, 1) => [new("Pierre ciselée", Kits("Pierre ciselée"), 16), new("Lunargent", [(int)Block.Lunargent], 4)],
            (God.Dorrun, _) => [new("Cristal de mémoire", [(int)Block.Cristal], 8), new("Croc", [Items.Croc], 6)],
            (God.Yshael, 1) => [Of(Block.TroncVoute, 16), One(Items.Baie, 12)],
            (God.Yshael, _) => [Of(Block.Lanterne, 9), One(Items.Duvet, 8)],
            (God.Oume, 1) => [Of(Block.Roseau, 16), One(Items.Poisson, 6)],
            (God.Oume, _) => [One(Items.Baume, 6), One(Items.Ecailles, 8)],
            (God.Seil, 1) => [Of(Block.PierrePlume, 12), One(Items.Plume, 8)],
            (God.Seil, _) => [Of(Block.CristalAzur, 6), One(Items.Duvet, 8)],
            _ => [],
        };
    }

    /// <summary>Pourquoi la divinité refuserait, en une phrase ; null : on peut offrir.</summary>
    public static string? Refusal(Bag bag, int slot, Enchantment e)
    {
        var deity = Gods.Of(e);
        if (bag.Slots[slot] is not { } stack || !Fits(stack.Item, e))
            return $"Réservé aux {Target(e)}.";
        if (stack.Count > 1) return "Présente un seul objet : sépare la pile.";
        var level = Level(stack.Enchant, e);
        if (level >= MaxLevel) return $"Au plus haut : {deity.Name} n'a rien de plus à donner.";
        if (level == 0 && Of(stack.Enchant).Count() >= MaxPerItem) return "Cet objet porte déjà deux enchantements.";
        if (level + 1 == 2 && !bag.Helped.Contains(deity.People))
            return $"Aide d'abord un village {deity.PeopleName} (fais un échange avec un habitant).";
        return Cost(deity.God, level + 1).All(o => o.Owned(bag) >= o.Count) ? null : "Il te manque une partie de l'offrande.";
    }

    /// <summary>Consomme l'offrande et monte l'enchantement d'un niveau ; faux : rien n'a changé.</summary>
    public static bool Offer(Bag bag, int slot, Enchantment e)
    {
        if (Refusal(bag, slot, e) is not null) return false;
        var stack = bag.Slots[slot]!;
        var level = Level(stack.Enchant, e) + 1;
        foreach (var offering in Cost(Gods.Of(e).God, level))
        {
            var left = offering.Count;
            foreach (var item in offering.Accepts) left -= bag.Remove(item, left);
        }
        var enchant = With(stack.Enchant, e, level);
        // Endurance : la barre reste à la même hauteur, l'usure suit la nouvelle longueur.
        var wear = e == Enchantment.Endurance ? stack.Wear * (level + 1) / level : stack.Wear;
        bag.Slots[slot] = stack with { Enchant = enchant, Wear = Durability.Clamp(stack.Item, wear, enchant) };
        return true;
    }
}
