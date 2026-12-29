namespace Lumera.Core;

/// <summary>Les premiers pas d'un veilleur en survie : une seule chose à faire à la fois.</summary>
public static class Guide
{
    private sealed record Step(string Text, int[] Proof);

    private static readonly Step[] Steps =
    [
        new("Coupe du bois : maintiens le clic gauche sur un tronc.",
            [(int)Block.Tronc, (int)Block.TroncVoute, (int)Block.TroncArgent, (int)Block.TroncSombre]),
        new("Ouvre ton sac (E) et fabrique des planches.", [(int)Block.Planches]),
        new("Fabrique un établi, puis pose-le au sol.", [(int)Block.Etabli]),
        new("Près de l'établi, fabrique des bâtons et une pioche de bois.", [Items.PiocheBois, Items.PiochePierre, Items.PiocheLunargent]),
        new("Avec ta pioche, ramasse de la pierre.", [(int)Block.Pierre]),
        new("Fabrique une pioche de pierre.", [Items.PiochePierre, Items.PiocheLunargent]),
        new("Cueille des baies sur un buisson de baies-lanternes.", [Items.Baie]),
    ];

    private const string Companion = "Offre des baies à une fée-dragon pour vous lier.";

    /// <summary>La prochaine chose à faire, ou null quand les premiers pas sont finis.</summary>
    public static string? Next(IReadOnlySet<int> discovered, bool hasCompanion)
    {
        if (hasCompanion) return null;
        // Qui a déjà fait une étape plus loin n'est pas renvoyé en arrière.
        var next = 0;
        for (var i = 0; i < Steps.Length; i++)
            if (Steps[i].Proof.Any(discovered.Contains)) next = i + 1;
        return next < Steps.Length ? Steps[next].Text : Companion;
    }
}
