namespace Lumera.Core;

/// <summary>Les foyers, dont le jeu fait danser les flammes quand on est à côté.</summary>
public static class Hearths
{
    public enum Kind { None, Camp, Brazier }

    private static Block[]? _braziers;

    public static Kind Of(Block? block)
    {
        if (block == Block.FeuDeCampAllume) return Kind.Camp;
        if (block is not { } b || (int)b < Kit.FirstId) return Kind.None;
        // Un brasero par pays ; les éteints (« sans flamme ») n'en font pas partie.
        _braziers ??= [.. Kit.Families.Select(f => Kit.Find(f.Index, "Brasero").First)];
        return Array.IndexOf(_braziers, b) >= 0 ? Kind.Brazier : Kind.None;
    }
}
