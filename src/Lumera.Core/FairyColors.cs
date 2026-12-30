namespace Lumera.Core;

/// <summary>
/// Les couleurs de la fée-dragon, du corps (Main à Seam) aux ailes et à la collerette (Bright à Edge,
/// du plus clair au plus sombre), puis les lucioles, les cornes, les yeux et la gueule.
/// </summary>
public sealed record FairyPalette(
    int Main, int Light, int Deep, int Night, int Ink, int Belly, int Cream, int Seam,
    int Bright, int Warm, int Blaze, int Accent, int Edge,
    int Spot, int Horn, int HornRing, int HornTip, int Claw,
    int Iris, int IrisShade, int Pupil, int Mouth, int FrillEdge, int FrillHeart)
{
    /// <summary>Les couleurs du jeu : sarcelle, or et corail.</summary>
    public static FairyPalette Original => new(
        0x1E8C8C, 0x35AE9E, 0x1A5A80, 0x123C5C, 0x0C2438, 0xD6F0B4, 0xF0FAD0, 0x8CC490,
        0xFFD658, 0xFF9A30, 0xF46A34, 0xE84660, 0xA8264A,
        0xFFF0A0, 0x5C3A58, 0x7E5470, 0xD8B4A8, 0xF2DEC0,
        0x8CFF4A, 0x3FC43A, 0x0A1A10, 0x8A2C48, 0xFF6A6E, 0xFFF08A);

    /// <summary>
    /// Les palettes proposées au joueur, sans rouge, jaune ni orange. Elles ne servent qu'à la galerie :
    /// le jeu garde <see cref="Original"/> tant que le choix n'est pas fait.
    /// </summary>
    public static IReadOnlyList<(string Name, string Role, FairyPalette Colors)> Proposals { get; } =
    [
        ("bleu glacier", "Une seule teinte : des bleus de glace, du givre au bleu nuit, les yeux bleu vif.", new(
            0x4E96C8, 0x74B8E0, 0x32689C, 0x23497A, 0x132A4C, 0xDCF2FC, 0xF0FAFF, 0x98C8E4,
            0xE4F8FF, 0xB4E4FA, 0x84C6F0, 0x549CD8, 0x2E62A8,
            0xD0F6FF, 0x3A5478, 0x5C7CA4, 0xBCD8EC, 0xE4F2FA,
            0x40E0FF, 0x1C9CD8, 0x08182C, 0x2C4880, 0x7CC0EC, 0xF0FCFF)),
        ("jade", "Une seule teinte : des verts de jade, du vert d'eau au vert forêt, les yeux menthe.", new(
            0x2E9C74, 0x4CBC90, 0x1E7058, 0x134C40, 0x0A2C26, 0xD4F4E0, 0xEAFCF0, 0x8CCCAC,
            0xCCFCE0, 0x92ECC0, 0x5CD0A0, 0x32A880, 0x17705A,
            0xC0FFE4, 0x2C5448, 0x4C7C6A, 0xB4DCC8, 0xE0F4E8,
            0x5CFFC8, 0x22C490, 0x06201A, 0x1C5448, 0x70DCB0, 0xE8FFF4)),
        ("améthyste", "Une seule teinte : des violets, du lilas clair à la prune profonde, les yeux mauves.", new(
            0x7C58B8, 0x9C78D4, 0x58408C, 0x3C2A66, 0x221640, 0xE8DCFA, 0xF6F0FF, 0xBCA4E0,
            0xEEDCFF, 0xD0ACFA, 0xAC80EC, 0x8658CC, 0x58309A,
            0xE8D0FF, 0x443264, 0x66508C, 0xCCBCE4, 0xEEE6FA,
            0xD49CFF, 0xA45CE8, 0x160A2A, 0x462468, 0xB890EE, 0xF8F0FF)),
        ("blanc nacré", "Une seule teinte : blanc de perle aux ombres lavande et bleutées, les yeux bleu-violet.", new(
            0xD4D8EA, 0xEEF0FA, 0xACB2D0, 0x8288AE, 0x484E72, 0xF8F8FF, 0xFFFFFF, 0xC8CCE4,
            0xFFFFFF, 0xEEF0FF, 0xD8DCF8, 0xB8BCE8, 0x8A8EC4,
            0xE0F4FF, 0x8C88AC, 0xAEAAC8, 0xE4E2F4, 0xF4F4FF,
            0x7C90FF, 0x5460D8, 0x141838, 0x6C5C90, 0xCCD0F4, 0xFFFFFF)),
        ("turquoise et violet", "Deux teintes : le corps turquoise, les ailes et la collerette violettes.", new(
            0x189CA4, 0x34C0C0, 0x147084, 0x104C64, 0x082C3C, 0xCCF4F0, 0xE6FCFA, 0x84CCCC,
            0xE8D4FF, 0xC89CFA, 0xA470EC, 0x8048D0, 0x52289C,
            0xB0FCFF, 0x46306C, 0x685094, 0xC8B8E8, 0xECE4FA,
            0x58FFF0, 0x1CC4C0, 0x061C22, 0x40246C, 0xB488F4, 0xF4ECFF)),
        ("bleu nuit et argent", "Deux teintes : le corps bleu nuit, les ailes et la collerette argentées.", new(
            0x28447E, 0x3C60A0, 0x1C3060, 0x132146, 0x0A1230, 0xC4D0E8, 0xDCE4F4, 0x8496BC,
            0xF4F8FF, 0xD4DCEC, 0xAEB8D0, 0x8C98B8, 0x4C5882,
            0xC8E4FF, 0x6C7490, 0x98A0B8, 0xDCE0EC, 0xF0F2FA,
            0x6CC8FF, 0x3488E0, 0x060C20, 0x26305C, 0xB8C4E0, 0xFFFFFF)),
        ("émeraude et blanc", "Deux teintes : le corps émeraude, les ailes et la collerette blanches, bordées de vert.", new(
            0x14884E, 0x28AC68, 0x0E643E, 0x08442E, 0x042818, 0xD8F6E4, 0xF0FFF6, 0x84C8A0,
            0xFFFFFF, 0xECFAF4, 0xCCEEDE, 0x54C490, 0x107450,
            0xC8FFE0, 0x8CA89C, 0xB4CCC2, 0xE8F4EE, 0xF6FCF8,
            0x6CFFB0, 0x20C878, 0x041C10, 0x14503A, 0x98DCBC, 0xFFFFFF)),
        ("prune et turquoise", "Deux teintes : le corps prune, les ailes et la collerette turquoise.", new(
            0x7A3A80, 0x9C54A0, 0x582A64, 0x3C1C48, 0x22102C, 0xF0DCF4, 0xFAF0FC, 0xC49CCC,
            0xD4FFF8, 0x8CF4E8, 0x4CD8D4, 0x22ACB4, 0x10707C,
            0xB8FFF4, 0x1C5864, 0x34808C, 0xACE0E0, 0xE0F6F4,
            0x48FFE4, 0x18C0B0, 0x14081A, 0x3C1650, 0x6CE4DC, 0xF0FFFC)),
    ];
}

public static partial class Creatures
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, CreatureModel> FairyTries = new();

    /// <summary>La fée-dragon dans la palette proposée n° <paramref name="index"/> (à partir de 0), pour la galerie.</summary>
    public static CreatureModel FairyProposal(int index) =>
        FairyTries.GetOrAdd(index, i => FairyDragon(FairyPalette.Proposals[i].Colors));
}
