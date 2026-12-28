namespace Lumera.Core;

/// <summary>Identifiants des blocs. Les valeurs sont écrites dans les sauvegardes : ne jamais les renuméroter.</summary>
public enum Block : ushort
{
    Air = 0,
    Herbe = 1,
    Terre = 2,
    Pierre = 3,
    Ardoise = 4,
    Sable = 5,
    Eau = 6,
    Tronc = 7,
    Feuillage = 8,
    Planches = 9,
    HerbeLueur = 10,
    CoeurDuMonde = 11,
    PierrePlume = 12,
    Lanterne = 13,
    Lunargent = 14,
    AmbreBraise = 15,
    Etabli = 16,
}

public enum Shape { None, Cube, Cross, Liquid }

/// <summary>Indices des textures 32×32, dans l'ordre des couches envoyées à la carte graphique.</summary>
public enum Tile
{
    HerbeDessus, HerbeCote, Terre, Pierre, Ardoise, Sable, Eau, TroncCote, TroncBout,
    Feuillage, Planches, HerbeLueur, CoeurDuMonde, PierrePlume, Lanterne,
    Lunargent, AmbreBraise, EtabliDessus, EtabliCote,
    // Icônes d'objets (ne sont pas des blocs).
    Baton, PiocheBois, PiochePierre, PiocheLunargent, HacheBois, HachePierre,
}

public sealed record BlockInfo(
    Block Id, string Name, string Role, Shape Shape, bool Solid, bool Opaque, bool Breakable,
    Tile Top, Tile Side, Tile Bottom);

public static class Blocks
{
    private static readonly BlockInfo[] All =
    [
        new(Block.Air, "Air", "Le vide.", Shape.None, false, false, false, 0, 0, 0),
        Cube(Block.Herbe, "Herbe des clairières", "Sol vivant des clairières.", Tile.HerbeDessus, Tile.HerbeCote, Tile.Terre),
        Cube(Block.Terre, "Terre", "Sous l'herbe ; servira à cultiver.", Tile.Terre),
        Cube(Block.Pierre, "Pierre", "Roche du sous-sol ; matériau de construction.", Tile.Pierre),
        Cube(Block.Ardoise, "Ardoise profonde", "Roche des profondeurs.", Tile.Ardoise),
        Cube(Block.Sable, "Sable", "Plages et fonds marins.", Tile.Sable),
        new(Block.Eau, "Eau", "Mers et lacs.", Shape.Liquid, false, false, false, Tile.Eau, Tile.Eau, Tile.Eau),
        Cube(Block.Tronc, "Bois clair", "Tronc des arbres des clairières.", Tile.TroncBout, Tile.TroncCote, Tile.TroncBout),
        Cube(Block.Feuillage, "Feuillage", "Couronne des arbres.", Tile.Feuillage),
        Cube(Block.Planches, "Planches", "Pour bâtir sa base.", Tile.Planches),
        new(Block.HerbeLueur, "Herbe-lueur", "Plante signature des clairières ; brille la nuit.",
            Shape.Cross, false, false, true, Tile.HerbeLueur, Tile.HerbeLueur, Tile.HerbeLueur),
        new(Block.CoeurDuMonde, "Cœur du monde", "Fond du monde, incassable.",
            Shape.Cube, true, true, false, Tile.CoeurDuMonde, Tile.CoeurDuMonde, Tile.CoeurDuMonde),
        Cube(Block.PierrePlume, "Pierre-plume", "Roche claire des îles flottantes.", Tile.PierrePlume),
        Cube(Block.Lanterne, "Lanterne de veilleur", "Brille la nuit. N'éclaire pas encore les alentours.", Tile.Lanterne),
        Cube(Block.Lunargent, "Lunargent", "Métal qui luit dans le noir ; meilleurs outils.", Tile.Lunargent),
        Cube(Block.AmbreBraise, "Ambre de braise", "Résine chaude ; allume les lanternes.", Tile.AmbreBraise),
        Cube(Block.Etabli, "Établi", "À côté de lui, on fabrique outils et lanternes.", Tile.EtabliDessus, Tile.EtabliCote, Tile.Planches),
    ];

    private static BlockInfo Cube(Block id, string name, string role, Tile all) => Cube(id, name, role, all, all, all);

    private static BlockInfo Cube(Block id, string name, string role, Tile top, Tile side, Tile bottom) =>
        new(id, name, role, Shape.Cube, true, true, true, top, side, bottom);

    public static int Count => All.Length;
    public static IReadOnlyList<BlockInfo> List => All;
    public static bool IsKnown(ushort id) => id < All.Length;
    public static BlockInfo Get(Block id) => All[(int)id];
    public static bool IsSolid(Block id) => All[(int)id].Solid;
    public static bool IsOpaque(Block id) => All[(int)id].Opaque;
}
