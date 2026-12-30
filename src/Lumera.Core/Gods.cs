namespace Lumera.Core;

/// <summary>
/// Les divinités. Leur numéro est enregistré dans les sauvegardes : on ajoute à la fin, sans réordonner.
/// </summary>
public enum God { Dorrun, Yshael, Oume, Seil }

/// <summary>Ce qui distingue une divinité : son peuple, son autel, sa relique, sa couleur et ses enchantements.</summary>
public sealed record Deity(
    God God, string Name, string Title, People People, string PeopleName, int Relic, Block Altar,
    string Color, IReadOnlyList<Enchantment> Enchantments);

public static class Gods
{
    public static readonly IReadOnlyList<Deity> All =
    [
        new(God.Dorrun, "Dorrun", "le Dormeur de pierre", People.Orune, "orune", Items.ReliqueDorrun, Block.AutelDorrun,
            "ffa832", [Enchantment.Endurance, Enchantment.CreuseMontagne]),
        new(God.Yshael, "Yshael", "la Renarde aux neuf lanternes", People.Kitsa, "kitsa", Items.ReliqueYshael, Block.AutelYshael,
            "ff5a9c", [Enchantment.ButinGenereux, Enchantment.MainHeureuse]),
        new(God.Oume, "Oumé", "la Mère des eaux calmes", People.Neli, "nélis", Items.ReliqueOume, Block.AutelOume,
            "3cb4ff", [Enchantment.SeveDouce, Enchantment.LongSouffle]),
        new(God.Seil, "Séïl", "Celle qui porte le vent", People.Airan, "aïran", Items.ReliqueSeil, Block.AutelSeil,
            "c8ffe4", [Enchantment.PasDuVent, Enchantment.GrandeVoile]),
    ];

    public static Deity Of(God god) => All[(int)god];

    /// <summary>La divinité de cet enchantement.</summary>
    public static Deity Of(Enchantment e) => All.First(d => d.Enchantments.Contains(e));

    /// <summary>La divinité que prie ce peuple.</summary>
    public static Deity Of(People people) => All.First(d => d.People == people);

    /// <summary>La divinité de cet autel, ou null si ce bloc n'en est pas un.</summary>
    public static Deity? FromAltar(Block block) => All.FirstOrDefault(d => d.Altar == block);

    /// <summary>Par son nom, sans tenir compte des accents ni des majuscules (« --dieu=Seil »).</summary>
    public static Deity? Named(string name) =>
        All.FirstOrDefault(d => d.God.ToString().Equals(name, StringComparison.OrdinalIgnoreCase)
            || d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
