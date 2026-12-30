namespace Lumera.Core;

/// <summary>
/// Les enchantements. Leur numéro est enregistré dans les sauvegardes : on ajoute à la fin,
/// sans jamais réordonner.
/// </summary>
public enum Enchantment { Endurance, CreuseMontagne }

/// <summary>Une partie d'une offrande : un nombre d'objets, pris parmi ceux de la liste.</summary>
public sealed record Offering(string Name, IReadOnlyList<int> Accepts, int Count)
{
    public int Owned(Bag bag) => Accepts.Sum(bag.Count);
}

/// <summary>
/// Les enchantements d'un objet tiennent dans un seul nombre : deux bits (niveau 0 à 3) par enchantement.
/// La divinité choisit : une offrande, et on sait ce qu'on obtient. C'est définitif.
/// </summary>
public static class Enchants
{
    public const int MaxLevel = 3, MaxPerItem = 2;

    public static readonly IReadOnlyList<Enchantment> All = Enum.GetValues<Enchantment>();

    public static string Name(Enchantment e) => e == Enchantment.Endurance ? "Endurance" : "Creuse-montagne";

    public static string Roman(int level) => level switch { 1 => "I", 2 => "II", 3 => "III", _ => "" };

    public static string Effect(Enchantment e, int level) => e == Enchantment.Endurance
        ? $"S'use {level + 1} fois moins vite."
        : $"Casse la pierre et les minerais {level switch { 1 => "1,5", 2 => "2", _ => "2,5" }} fois plus vite.";

    public static int Level(int packed, Enchantment e) => packed >> ((int)e * 2) & 3;

    public static int With(int packed, Enchantment e, int level) =>
        packed & ~(3 << ((int)e * 2)) | Math.Clamp(level, 0, MaxLevel) << ((int)e * 2);

    /// <summary>Cet enchantement peut-il aller sur cet objet ?</summary>
    public static bool Fits(int item, Enchantment e) => e == Enchantment.Endurance
        ? Durability.MaxUses(item) > 0
        : Items.IsKnown(item) && Items.Get(item).Tool == ToolKind.Pickaxe;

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

    /// <summary>Ce que Dorrun demande pour atteindre ce niveau (les mêmes pour ses deux enchantements).</summary>
    public static IReadOnlyList<Offering> Cost(int level) => level switch
    {
        1 =>
        [
            new("Pierre ciselée", [.. Kit.Families.Select(f => (int)Kit.Find(f.Index, "Pierre ciselée").First)], 16),
            new("Lunargent", [(int)Block.Lunargent], 4),
        ],
        2 => [new("Cristal de mémoire", [(int)Block.Cristal], 8), new("Croc", [Items.Croc], 6)],
        3 => [new("Relique de Dorrun", [Items.ReliqueDorrun], 1)],
        _ => [],
    };

    /// <summary>Pourquoi Dorrun refuserait, en une phrase ; null : on peut offrir.</summary>
    public static string? Refusal(Bag bag, int slot, Enchantment e)
    {
        if (bag.Slots[slot] is not { } stack || !Fits(stack.Item, e))
            return e == Enchantment.CreuseMontagne ? "Réservé aux pioches." : "Réservé aux outils et aux armes.";
        var level = Level(stack.Enchant, e);
        if (level >= MaxLevel) return "Au plus haut : le Dormeur n'a rien de plus à donner.";
        if (level == 0 && Of(stack.Enchant).Count() >= MaxPerItem) return "Cet objet porte déjà deux enchantements.";
        if (level + 1 == 2 && !bag.Helped.Contains(People.Orune))
            return "Aide d'abord un village orune (fais un échange avec un habitant).";
        return Cost(level + 1).All(o => o.Owned(bag) >= o.Count) ? null : "Il te manque une partie de l'offrande.";
    }

    /// <summary>Consomme l'offrande et monte l'enchantement d'un niveau ; faux : rien n'a changé.</summary>
    public static bool Offer(Bag bag, int slot, Enchantment e)
    {
        if (Refusal(bag, slot, e) is not null) return false;
        var stack = bag.Slots[slot]!;
        var level = Level(stack.Enchant, e) + 1;
        foreach (var offering in Cost(level))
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
