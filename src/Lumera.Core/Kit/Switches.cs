namespace Lumera.Core;

/// <summary>
/// Les lampes du catalogue s'éteignent et se rallument (clic droit, main vide). Éteinte et allumée sont deux blocs
/// qui rendent le même objet.
/// </summary>
public static partial class Kit
{
    private const string Unlit = " (sans flamme)";

    private static readonly string[] Lights = ["Lampadaire", "Lanterne suspendue", "Brasero", "Bougies", "Applique"];

    /// <summary>Ajoutés en toute fin de catalogue : les numéros déjà enregistrés ne bougent pas.</summary>
    private static List<Piece> UnlitPieces(List<Piece> list) =>
        [.. Lights.Select(name => list.First(p => p.Name == name)).Select(lit => lit with
        {
            Name = lit.Name + Unlit, Role = "Clic droit, main vide : la rallumer.", Mat = Mat.Verre, Light = 0, Opens = lit.Name,
        })];

    /// <summary>L'autre état de cette lampe du catalogue, ou null si ce n'en est pas une.</summary>
    public static Block? Switched(Block block)
    {
        if ((int)block < FirstId || Blocks.Get(block) is not { Family: { } family }) return null;
        foreach (var name in Lights)
        {
            var (lit, many) = Find(family.Index, name);
            var off = Find(family.Index, name + Unlit).First;
            if ((int)block >= (int)lit && (int)block < (int)lit + many) return (Block)((int)off + (int)block - (int)lit);
            if ((int)block >= (int)off && (int)block < (int)off + many) return (Block)((int)lit + (int)block - (int)off);
        }
        return null;
    }
}
