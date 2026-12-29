namespace Lumera.Core;

/// <summary>
/// L'apparence composée par un joueur. Elle tient dans un seul nombre, gardé dans les réglages
/// et envoyé aux amis. Sous 1000, le nombre désigne un des modèles tout faits.
/// </summary>
public sealed record Skin(
    bool Woman = false, int Tone = 0, int Hair = 0, int Style = 0, bool Beard = false,
    int Eyes = 0, int Outfit = 0, int Extra = 0, int Accent = 0)
{
    private const int Flag = 1 << 30;

    public static readonly string[] Tones = ["Porcelaine", "Claire", "Pêche", "Dorée", "Hâlée", "Ambrée", "Brune", "Profonde"];
    public static readonly string[] HairColors =
        ["Prune", "Noir", "Roux", "Châtain", "Argent", "Acajou", "Ébène", "Blond", "Encre", "Lilas", "Azur", "Menthe"];
    public static readonly string[] Styles =
        ["Courts", "Mi-longs", "Volumineux", "Longs", "En arrière", "Attachés", "Ras", "Tressés"];
    public static readonly string[] EyeColors = ["Turquoise", "Ambre", "Bleu", "Vert", "Violet", "Rose", "Noisette", "Océan"];
    public static readonly string[] Outfits =
        ["Nuit", "Sapin", "Grenat", "Ocre", "Ardoise", "Lagon", "Prune", "Feuille", "Framboise", "Brume", "Charbon", "Ivoire"];
    public static readonly string[] Extras = ["Rien", "Écharpe", "Capuche", "Bandeau", "Chapeau", "Fleur", "Lunettes"];
    public static readonly string[] Accents = ["Or", "Braise", "Turquoise", "Rose", "Violet", "Encre", "Feuille", "Neige"];

    public int Code => Flag | (Woman ? 1 : 0) | Tone << 1 | Hair << 4 | Style << 8 | (Beard ? 1 : 0) << 11 |
        Eyes << 12 | Outfit << 15 | Extra << 19 | Accent << 22;

    /// <summary>Le skin que décrit ce nombre, ou null si c'est un modèle tout fait. Les valeurs hors liste sont ramenées dedans.</summary>
    public static Skin? From(int code)
    {
        if ((code & Flag) == 0) return null;
        static int In(int value, string[] list) => value % list.Length;
        return new Skin(
            (code & 1) != 0, In(code >> 1 & 7, Tones), In(code >> 4 & 15, HairColors), In(code >> 8 & 7, Styles),
            (code >> 11 & 1) != 0, In(code >> 12 & 7, EyeColors), In(code >> 15 & 15, Outfits), In(code >> 19 & 7, Extras),
            In(code >> 22 & 7, Accents));
    }

    /// <summary>Les dix modèles tout faits, décrits avec les mêmes choix : on part de l'un et on le change.</summary>
    public static readonly Skin[] Presets =
    [
        new(false, 1, 0, 0, false, 0, 0),
        new(false, 6, 1, 6, true, 1, 1),
        new(false, 0, 2, 4, false, 2, 2),
        new(false, 4, 3, 5, false, 3, 3, 1, 1),
        new(false, 2, 4, 0, true, 4, 4, 2),
        new(true, 1, 5, 1, false, 7, 5),
        new(true, 7, 6, 2, false, 5, 6, 3, 2),
        new(true, 0, 7, 3, false, 2, 7, 5, 3),
        new(true, 3, 8, 7, false, 6, 8, 6),
        new(true, 2, 9, 4, false, 0, 9, 4, 5),
    ];
}
