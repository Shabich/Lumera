namespace Lumera.Core;

public enum GameMode { Survie, Creatif }

public enum ReliefStyle { Plat, Normal, Accidente }

public enum Amount { Aucun, Peu, Normal, Beaucoup }

/// <summary>
/// Ce qu'on choisit à la création d'un monde. Enregistré avec lui et envoyé aux amis :
/// tous doivent générer le même paysage. Les mondes d'avant n'en ont pas et ne changent pas.
/// </summary>
public sealed record WorldOptions(
    GameMode Mode = GameMode.Survie, ReliefStyle Relief = ReliefStyle.Normal, Amount Forests = Amount.Normal,
    bool Structures = true, bool Islands = true, bool Caves = true,
    Amount Creatures = Amount.Normal, bool Animals = true, bool Beasts = true, bool Dragons = true,
    bool SeaLife = true, bool Shadows = true,
    // En survie, à la mort, le sac tombe au sol. Absent des mondes d'avant : ils gardent leur sac.
    bool DropOnDeath = false)
{
    /// <summary>Le nombre de bêtes voulues autour d'un joueur, à partir du nombre habituel.</summary>
    public int Crowd(int usual) => Creatures switch
    {
        Amount.Aucun => 0,
        Amount.Peu => Math.Max(1, usual / 2),
        Amount.Beaucoup => usual * 9 / 5,
        _ => usual,
    };

    /// <summary>Une valeur inconnue (fichier abîmé, version plus récente) revient à la normale.</summary>
    public WorldOptions Checked() => this with
    {
        Mode = Enum.IsDefined(Mode) ? Mode : GameMode.Survie,
        Relief = Enum.IsDefined(Relief) ? Relief : ReliefStyle.Normal,
        Forests = Enum.IsDefined(Forests) ? Forests : Amount.Normal,
        Creatures = Enum.IsDefined(Creatures) ? Creatures : Amount.Normal,
    };
}
