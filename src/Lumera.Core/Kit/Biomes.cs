namespace Lumera.Core;

/// <summary>
/// Une famille de construction : la pierre, le bois, l'étoffe et les couleurs d'un biome.
/// Le numéro (Layout, Motif…) choisit un dessin différent : les familles ne diffèrent pas que par la couleur.
/// </summary>
public sealed record Family(
    string Key, string Stone, string Wood, string Cloth, string Nature,
    int Rock, int Joint, int Timber, int TimberDark, int Accent, int Fabric, int Trim, int Glass, int Glow,
    int Leaf, int Flower, int Index, Block Signature);

public static partial class Kit
{
    /// <summary>L'ordre est enregistré dans les sauvegardes : on ajoute à la fin, on ne réordonne jamais.</summary>
    public static readonly Family[] Families =
    [
        new("Pres", "pierre des prés", "bois clair", "lin des prés", "des prés",
            0xA9A294, 0x6E665A, 0xC79F74, 0x7C5D43, 0x6FBF8A, 0xD8C9A0, 0x4E8A6A, 0x9FE8C8, 0xFFD58A, 0x4FA870, 0xC79BFF, 0, Block.HerbeLueur),
        new("Jungle", "jaspe vert", "bois de voûte", "tisse de jungle", "de la jungle",
            0x4E7C68, 0x26443A, 0x6A4A68, 0x3C2A44, 0x58E0C0, 0x2E7A6E, 0xE88AC0, 0x58D8A0, 0x8FFFE0, 0x2F8A64, 0xF2708C, 1, Block.Mousse),
        new("Canyon", "terre cuite d'ambre", "bois de braise", "laine des canyons", "des canyons",
            0xC4784A, 0x7A4030, 0x9A4A34, 0x5C2A22, 0xF2B050, 0xB0442E, 0xF2D08A, 0xF2A040, 0xFF9A40, 0x9A8A3A, 0xFF7A4A, 2, Block.SableAmbre),
        new("Brume", "ardoise de brume", "pin de brume", "feutre de brume", "de la brume",
            0x8490A8, 0x4A5268, 0x8A8478, 0x4E4A48, 0xC0D0F0, 0x6A7898, 0xE0E8F8, 0xB8CCF0, 0xD0E8FF, 0x5A7A78, 0xE0E0FF, 3, Block.AiguillesPin),
        new("Lacs", "galet des lacs", "bambou-lune", "natte des lacs", "des lacs",
            0x8AA4A0, 0x4E6664, 0xC8C078, 0x8A8448, 0x6AD0E8, 0x3A6AA0, 0xE8D6AC, 0x70C8F0, 0x8FE8FF, 0x6AA858, 0xF8A8D0, 4, Block.Roseau),
        new("Fonds", "obsidienne violette", "bois de mycène", "soie des profondeurs", "des profondeurs",
            0x4A3A66, 0x1E1630, 0x58508A, 0x2E2850, 0xC080FF, 0x3A2A60, 0x70E0F0, 0xA070F0, 0xC890FF, 0x3A7A8A, 0x70C0FF, 5, Block.ChampignonPhare),
        new("Mer", "nacre", "bois flotté", "voile de mer", "des mers",
            0xD8D0DC, 0x9A90A8, 0x9A9488, 0x6A6458, 0xF8A0B0, 0xE8E4D8, 0x3A8AB0, 0xA0F0E8, 0xB0FFF0, 0x2F8A72, 0xF29060, 6, Block.Recif),
        new("Ciel", "marbre de nuage", "bois d'aile", "plume tissée", "des nuages",
            0xE4E8F4, 0xA8B0D0, 0xD8C8B8, 0xA89484, 0xE8C878, 0x5A8AE0, 0xFFF4D8, 0x8CD0FF, 0xBFF0FF, 0x8FC8C0, 0x6AB0FF, 7, Block.HerbeNuage),
        new("Vallees", "granit rose", "cèdre", "bure des vallées", "des vallées",
            0xB88A88, 0x7A5458, 0x8A5238, 0x56301E, 0xE0D0A0, 0x8A4E3A, 0xD8C090, 0xE89890, 0xFFC890, 0x3E7048, 0xFFD060, 8, Block.PierrePlume),
        new("Veilleurs", "pierre de lune", "bois d'encre", "brocart des veilleurs", "des veilleurs",
            0x9A94B8, 0x4C4668, 0x5A5482, 0x302C4C, 0x58F0E0, 0x3A2E6A, 0xD9C878, 0x8A7AF0, 0x9FFFF0, 0x5A6AA8, 0xB0A0FF, 9, Block.Glyphe),
    ];
}
