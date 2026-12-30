namespace Lumera.Core;

/// <summary>
/// L'usure des armes et des outils. Une pile garde le nombre d'utilisations déjà faites (0 = neuf) ;
/// quand il atteint le maximum, l'objet se brise.
/// </summary>
public static class Durability
{
    /// <summary>Combien de fois l'objet sert avant de casser ; 0 : il ne s'use jamais.</summary>
    public static int MaxUses(int item) => item switch
    {
        Items.PiocheBois or Items.HacheBois or Items.EpeeBois => 150,
        Items.PiochePierre or Items.HachePierre or Items.EpeePierre => 350,
        Items.PiocheLunargent or Items.EpeeLunargent => 1200,
        Items.Houe => 250,
        Items.Arrosoir => 300,
        Items.Filet => 150,
        Items.Grappin => 200,
        Items.Flute => 100,
        Items.Diapason => 300,
        _ => 0,
    };

    /// <summary>Une usure reçue du réseau ou d'un fichier est-elle possible pour cet objet ?</summary>
    public static bool IsValid(int item, int wear) => wear == 0 || wear > 0 && wear < MaxUses(item);

    /// <summary>Ramène une usure impossible dans les limites (vieux fichier, fichier modifié à la main).</summary>
    public static int Clamp(int item, int wear) => Math.Clamp(wear, 0, Math.Max(0, MaxUses(item) - 1));

    /// <summary>Ce qu'il reste, de 1 (neuf) à presque 0.</summary>
    public static float Left(int item, int wear) => MaxUses(item) is > 0 and var max ? 1 - (float)wear / max : 1;

    /// <summary>Les outils qui s'usent en cassant un bloc ou en frappant une créature.</summary>
    public static bool Strikes(int item) =>
        Items.IsKnown(item) && Items.Get(item).Tool is ToolKind.Pickaxe or ToolKind.Axe or ToolKind.Sword or ToolKind.Hoe;
}
