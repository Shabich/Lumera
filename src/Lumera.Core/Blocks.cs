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
    Labour = 17,
    LabourHumide = 18,
    BleSauvage = 19,
    Pousse = 20,
    BleJeune = 21,
    BleMur = 22,
    Four = 23,
    Verre = 24,
    PorteFermee = 25,
    PorteOuverte = 26,
    BuissonBaies = 27,
}

public enum Shape { None, Cube, Cross, Liquid, Door }

/// <summary>Indices des textures 32×32, dans l'ordre des couches envoyées à la carte graphique.</summary>
public enum Tile
{
    HerbeDessus, HerbeCote, Terre, Pierre, Ardoise, Sable, Eau, TroncCote, TroncBout,
    Feuillage, Planches, HerbeLueur, CoeurDuMonde, PierrePlume, Lanterne,
    Lunargent, AmbreBraise, EtabliDessus, EtabliCote,
    // Icônes d'objets (ne sont pas des blocs).
    Baton, PiocheBois, PiochePierre, PiocheLunargent, HacheBois, HachePierre,
    Labour, LabourHumide, BleSauvage, Pousse, BleJeune, BleMur, FourCote, FourDessus, Verre, Porte, BuissonBaies,
    Houe, Arrosoir, Graines, Ble, Baie, Galette,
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
        Cube(Block.Labour, "Terre labourée", "On y sème des graines.", Tile.Labour, Tile.Terre, Tile.Terre),
        Cube(Block.LabourHumide, "Terre arrosée", "Les plantes y poussent plus vite.", Tile.LabourHumide, Tile.Terre, Tile.Terre),
        Plant(Block.BleSauvage, "Blé-lune sauvage", "Donne des graines.", Tile.BleSauvage),
        Plant(Block.Pousse, "Pousse de blé-lune", "Vient d'être semée.", Tile.Pousse),
        Plant(Block.BleJeune, "Blé-lune jeune", "Grandit encore.", Tile.BleJeune),
        Plant(Block.BleMur, "Blé-lune mûr", "Se récolte.", Tile.BleMur),
        Cube(Block.Four, "Four de pierre", "À côté de lui, on cuit la nourriture et le verre.", Tile.FourDessus, Tile.FourCote, Tile.FourDessus),
        new(Block.Verre, "Verre de sable", "Fenêtres.", Shape.Cube, true, false, true, Tile.Verre, Tile.Verre, Tile.Verre),
        new(Block.PorteFermee, "Porte", "Ferme la maison. Clic droit pour l'ouvrir.",
            Shape.Door, true, false, true, Tile.Porte, Tile.Porte, Tile.Porte),
        new(Block.PorteOuverte, "Porte ouverte", "Clic droit pour la refermer.",
            Shape.Door, false, false, true, Tile.Porte, Tile.Porte, Tile.Porte),
        Plant(Block.BuissonBaies, "Buisson de baies-lanternes", "Donne des baies à manger.", Tile.BuissonBaies),
    ];

    private static BlockInfo Plant(Block id, string name, string role, Tile tile) =>
        new(id, name, role, Shape.Cross, false, false, true, tile, tile, tile);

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
