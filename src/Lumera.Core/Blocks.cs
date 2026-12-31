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
    Coffre = 28,
    Dalle = 29,
    EscalierNord = 30,
    EscalierEst = 31,
    EscalierSud = 32,
    EscalierOuest = 33,
    Table = 34,
    Chaise = 35,
    Lit = 36,
    Autel = 37,
    Lueur = 38,
    TroncVoute = 39,
    FeuillageVoute = 40,
    Liane = 41,
    LanternePendante = 42,
    Mousse = 43,
    GresAmbre = 44,
    GresRose = 45,
    GresSombre = 46,
    SableAmbre = 47,
    RonceBraise = 48,
    Cristal = 49,
    ChampignonPhare = 50,
    Lave = 51,
    LanternePerdue = 52,
    HerbeBrume = 53,
    RocheBrume = 54,
    AiguillesPin = 55,
    Vase = 56,
    Nenuphar = 57,
    Roseau = 58,
    Fougere = 59,
    FleurEtoile = 60,
    Anemone = 61,
    Clochette = 62,
    GrandeFeuille = 63,
    Corolle = 64,
    Mycene = 65,
    HerbeHaute = 66,
    Racines = 67,
    FeuillageRose = 68,
    RocheCeleste = 69,
    Algue = 70,
    HerbeMarine = 71,
    CorailRose = 72,
    CorailBleu = 73,
    CorailBraise = 74,
    EtoileDeMer = 75,
    Coquillage = 76,
    Recif = 77,
    PierreSculptee = 78,
    PierreMoussue = 79,
    Glyphe = 80,
    Calcaire = 81,
    Basalte = 82,
    OsFossile = 83,
    RacineAncienne = 84,
    MousseLueur = 85,
    ChapeauLueur = 86,
    HerbeNuage = 87,
    FleurAzur = 88,
    CristalAzur = 89,
    PlanteMachoire = 90,
    TroncArgent = 91,
    FeuillageClair = 92,
    TroncSombre = 93,
    FeuillageDore = 94,
    // Coffres et fours tournés : la face avant regarde celui qui les a posés (sans suffixe : vers le sud).
    CoffreOuest = 95,
    CoffreNord = 96,
    CoffreEst = 97,
    FourOuest = 98,
    FourNord = 99,
    FourEst = 100,
    // Les appareils d'écho (Resonance.cs) : chacun occupe plusieurs numéros à la suite (couleur, état, sens).
    BourgeonChantant = 101,
    MousseEcho = 107,
    FleurVeilleuse = 113,
    CorolleEcho = 119,
    ClochetteEcho = 125,
    OreilleEcho = 131,
    SouffleEcho = 137,
    TisseurDePont = 143,
    RelaisEcho = 167,
    PontDeLumiere = 179,
    LanterneEteinte = 200,
    AutelDorrun = 201,
    AutelYshael = 202,
    AutelOume = 203,
    AutelSeil = 204,
    // Les objets indispensables (Essentials.cs) occupent 210 à 467.
    Torche = 210,
    Echafaudage = 211,
    Tonneau = 212,
    Panneau = 213, PanneauEst = 214, PanneauSud = 215, PanneauOuest = 216,
    Cadre = 217, CadreEst = 218, CadreSud = 219, CadreOuest = 220,
    FeuDeCamp = 221,
    FeuDeCampAllume = 222,
    Sentier = 223,
    // Six bouchées : le numéro monte à chaque part mangée.
    Gateau = 224,
    PousseArbre = 230, PousseArgent = 231, PousseSombre = 232,
    // L'eau et la lave qui coulent (Fluids.cs) : sept niveaux d'eau (480 à 486), trois de lave (490 à 492), et les chutes.
    // Les abysses (Abysses/AbyssBlocks.cs) : 500 à 529. D'abord ce qui vit dans l'eau.
    EventailAbyssal = 500, AnemoneMarine = 501, PlumeDeMer = 502, VersTubes = 503, FrondeVarech = 504,
    TigeVarech = 505, BulbeVarech = 506, CorailCerveau = 507, CorailLueur = 508, CorailTube = 509,
    Nacre = 510, NacreRose = 511, PerleGeante = 512, PaveNacre = 513, BriqueAbysse = 514, VerreDesFonds = 515,
    VoileDAir = 516, LampeNacre = 517, CheminéeThermale = 518, BoisEpave = 519,
    EauCoulante = 480, EauChute = 487,
    LaveCoulante = 490, LaveChute = 493,
    // Les Forgefonds, la cité des Martelins (Dwarves/DwarfBlocks.cs) : 600 à 649.
    PierreForgee = 600, PierreRunique = 601, DallageMartele = 602, BriqueSuie = 603, CuivreMartele = 604, CuivreOxyde = 605,
    Dorure = 606, FerForge = 607, GrilleFer = 608, Braises = 609, CristalLampe = 610, Houille = 611, FilonCuivre = 612,
    FilonOr = 613, Cadran = 614, EtaiMine = 615, ChapeauEtai = 616, ChapeauEtaiEO = 617, LanterneMine = 618,
    LanterneMineSuspendue = 619, ChaineFer = 620, Enclume = 621, EnclumeEO = 622, TasMinerai = 623,
    // Les rails (Dwarves/Rails.cs) : droits, courbes, pentes (nommées d'après le côté qui monte), butoirs.
    Rail = 630, RailEO = 631, RailNE = 632, RailES = 633, RailSO = 634, RailON = 635,
    PenteNord = 636, PenteEst = 637, PenteSud = 638, PenteOuest = 639,
    Butoir = 640, ButoirEst = 641, ButoirSud = 642, ButoirOuest = 643,
}

public enum Shape { None, Cube, Cross, Liquid, Door, Boxes }

/// <summary>Un pavé à l'intérieur d'une case, coordonnées de 0 à 1.</summary>
public readonly record struct Box(float X0, float Y0, float Z0, float X1, float Y1, float Z1, int Tile = -1);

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
    CoffreCote, CoffreDessus, LitDessus, IconeDalle, IconeEscalier, IconeTable, IconeChaise, Duvet, Autel, Lueur,
    Mousse, MousseCote, VouteCote, VouteBout, FeuillageVoute, Liane, LanternePendante, Nectar, Cape,
    GresAmbre, GresRose, GresSombre, SableAmbre, RonceBraise, Baume,
    Cristal, ChampignonPhare, Lave, Rappel, Ragout, LanternePerdue,
    HerbeBrume, BrumeCote, RocheBrume, AiguillesPin, Ecaille, Talisman,
    Vase, Nenuphar, Roseau, Poisson, PoissonGrille, Filet,
    // Plantes de décor puis roche des îles (dessinées dans FloraTextures).
    Fougere, FleurEtoile, Anemone, Clochette, GrandeFeuille, Corolle, Mycene, HerbeHaute, Racines, FeuillageRose, RocheCeleste,
    // La vie des mers (FloraTextures).
    Algue, HerbeMarine, CorailRose, CorailBleu, CorailBraise, EtoileDeMer, Coquillage, Recif,
    // Les ruines.
    PierreSculptee, PierreMoussue, Glyphe,
    // Le sous-sol.
    Calcaire, Basalte, OsFossile, RacineAncienne, MousseLueur, ChapeauLueur,
    // Le ciel.
    HerbeNuage, FleurAzur, CristalAzur,
    Grappin, BottesPlume, PlanteMachoire, Flute,
    // Les grandes forêts.
    TroncArgentCote, TroncSombreCote, FeuillageClair, FeuillageDore,
    CoffreDroite, FourFlanc,
    // La résonance : cristaux endormis, éveillés, et ponts, dans l'ordre turquoise, violet, bleu.
    EchoTurquoiseEteint, EchoVioletEteint, EchoBleuEteint, EchoTurquoise, EchoViolet, EchoBleu,
    PontTurquoise, PontViolet, PontBleu, Diapason, CoffreGauche, CoffreDos,
    LanterneEteinte,
    // Le butin des créatures.
    ViandeCrue, ViandeCuite, Cuir, Plume, Ecailles, Croc,
    EpeeBois, EpeePierre, EpeeLunargent,
    // Les parures des autres rangs (les trois premières sont Cape, BottesPlume et Talisman).
    CapeLunargent, CapeCristal, CapeCarmine, BottesCuir, BottesLunargent, BottesCarmine,
    TalismanCuir, TalismanLunargent, TalismanAmbre,
    ReliqueDorrun,
    AutelDorrun,
    AutelYshael, AutelOume, AutelSeil,
    ReliqueYshael, ReliqueOume, ReliqueSeil,
    // Les objets indispensables.
    Seau, SeauEau, SeauLave, Boussole, Horloge, LongueVue, Cisailles, CanneAPeche, PelleBois, PellePierre, PelleLunargent, Rosee, Briquet, Pain, Confiture, Brochette, Soupe, CasqueCuir, PlastronCuir, JambieresCuir, CasqueLunargent, PlastronLunargent, JambieresLunargent, CasqueEcaille, PlastronEcaille, JambieresEcaille,
    PigmentBlanc, PigmentGris, PigmentNoir, PigmentBraise, PigmentOrange, PigmentMiel, PigmentMousse, PigmentLagon, PigmentAzur, PigmentNuit, PigmentViolet, PigmentRose,
    TorcheIcone, TorcheBois, TorcheFlamme, EchafaudageBois, TonneauCote, TonneauDessus, PanneauBois, CadreBois, FeuBois, FeuBraise, FeuFlamme, SentierDessus, GateauDessus, GateauCote, PousseArbre, PousseArgent, PousseSombre,
    Tableau0, Tableau1, Tableau2, Tableau3, Tableau4, Tableau5,
    EnduitBlanc, EnduitGris, EnduitNoir, EnduitBraise, EnduitOrange, EnduitMiel, EnduitMousse, EnduitLagon, EnduitAzur, EnduitNuit, EnduitViolet, EnduitRose,
    LaineBlanc, LaineGris, LaineNoir, LaineBraise, LaineOrange, LaineMiel, LaineMousse, LaineLagon, LaineAzur, LaineNuit, LaineViolet, LaineRose,
    VerreTeintBlanc, VerreTeintGris, VerreTeintNoir, VerreTeintBraise, VerreTeintOrange, VerreTeintMiel, VerreTeintMousse, VerreTeintLagon, VerreTeintAzur, VerreTeintNuit, VerreTeintViolet, VerreTeintRose,
    // L'arsenal (icônes dans ArmIcons.cs).
    ArcVeilleur, Fleche, Harpon, Dague, Masse, Pavois, Fronde, Galet, Sarbacane, Dard, Volant, BatonEclats, Eclat, PotBraise, Fouet, Faux,
    // Les abysses (AbyssTextures.cs) : les blocs, puis les icônes des objets.
    EventailAbyssal, AnemoneMarine, PlumeDeMer, VersTubes, FrondeVarech, TigeVarech, TigeVarechBout, BulbeVarech, CorailCerveau, CorailLueur,
    CorailTube, Nacre, NacreRose, PerleGeante, PaveNacre, BriqueAbysse, VerreDesFonds, VoileDAir, LampeNacre, Cheminee, ChemineeBouche, BoisEpave,
    IconePerle, IconeEncre, IconeEpine, IconeCoeur, IconeConque, IconeGrandeConque, IconeDoublon, IconeSalade,
    // Les Forgefonds (Dwarves/DwarfTextures.cs).
    PierreForgee, PierreRunique, DallageMartele, BriqueSuie, CuivreMartele, CuivreOxyde, Dorure, FerForge, GrilleFer, Braises,
    CristalLampe, Houille, FilonCuivre, FilonOr, Cadran, BoisEtai, VerreAmbre, TasMinerai,
    IconeChariot, IconePiocheRunique, IconeCasqueLanterne, IconeBiereNoire,
}

public sealed record BlockInfo(
    Block Id, string Name, string Role, Shape Shape, bool Solid, bool Opaque, bool Breakable,
    Tile Top, Tile Side, Tile Bottom)
{
    // Ce qui suit ne sert qu'aux blocs du catalogue de construction (Kit).
    public Box[]? Shapes { get; init; }
    public Connect Connect { get; init; }
    /// <summary>Le bloc « objet » : celui qu'on tient en main, quelle que soit son orientation.</summary>
    public Block Item { get; init; } = Id;
    public int Facings { get; init; } = 1;
    public int Light { get; init; }
    /// <summary>Une lampe fabriquée (et non une plante qui luit) : elle tient les monstres à distance.</summary>
    public bool Lamp { get; init; }
    /// <summary>Pour un bloc qui a un avant : la face du maillage (2 est, 3 ouest, 4 sud, 5 nord) et sa texture.</summary>
    public int FrontFace { get; init; } = -1;
    public Tile Front { get; init; }
    /// <summary>Quand les trois autres côtés diffèrent : le dos, la droite et la gauche de qui regarde l'avant.</summary>
    public Tile[]? Around { get; init; }

    /// <summary>La texture d'un côté (2 est, 3 ouest, 4 sud, 5 nord).</summary>
    public Tile SideTile(int face)
    {
        if (face == FrontFace) return Front;
        if (Around is null) return Side;
        if (face == (FrontFace ^ 1)) return Around[0];
        var right = FrontFace switch { 4 => 2, 3 => 4, 5 => 3, _ => 5 };
        return face == right ? Around[1] : Around[2];
    }
    /// <summary>Les autres textures de la famille, désignées par Box.Tile = 1, 2 ou 3.</summary>
    public Tile[]? Extra { get; init; }
    public Family? Family { get; init; }
    /// <summary>On y grimpe, comme à une liane.</summary>
    public bool Climbable { get; init; }
}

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
        Cube(Block.Lanterne, "Lanterne de veilleur", "Éclaire les alentours ; clic droit, main vide : l'éteindre.", Tile.Lanterne),
        Cube(Block.LanterneEteinte, "Lanterne éteinte", "Clic droit, main vide : la rallumer.", Tile.LanterneEteinte),
        Cube(Block.Lunargent, "Lunargent", "Métal qui luit dans le noir ; meilleurs outils.", Tile.Lunargent),
        Cube(Block.AmbreBraise, "Ambre de braise", "Résine chaude ; allume les lanternes.", Tile.AmbreBraise),
        Cube(Block.Etabli, "Établi", "À côté de lui, on fabrique outils et lanternes.", Tile.EtabliDessus, Tile.EtabliCote, Tile.Planches),
        Cube(Block.Labour, "Terre labourée", "On y sème des graines.", Tile.Labour, Tile.Terre, Tile.Terre),
        Cube(Block.LabourHumide, "Terre arrosée", "Les plantes y poussent plus vite.", Tile.LabourHumide, Tile.Terre, Tile.Terre),
        Plant(Block.BleSauvage, "Blé-lune sauvage", "Donne des graines.", Tile.BleSauvage),
        Plant(Block.Pousse, "Pousse de blé-lune", "Vient d'être semée.", Tile.Pousse),
        Plant(Block.BleJeune, "Blé-lune jeune", "Grandit encore.", Tile.BleJeune),
        Plant(Block.BleMur, "Blé-lune mûr", "Se récolte.", Tile.BleMur),
        .. Fronted(Block.Four, Block.FourOuest, "Four de pierre", "À côté de lui, on cuit la nourriture et le verre.", Tile.FourDessus, Tile.FourFlanc, Tile.FourCote),
        new(Block.Verre, "Verre de sable", "Fenêtres.", Shape.Cube, true, false, true, Tile.Verre, Tile.Verre, Tile.Verre),
        new(Block.PorteFermee, "Porte", "Ferme la maison. Clic droit pour l'ouvrir.",
            Shape.Door, true, false, true, Tile.Porte, Tile.Porte, Tile.Porte),
        new(Block.PorteOuverte, "Porte ouverte", "Clic droit pour la refermer.",
            Shape.Door, false, false, true, Tile.Porte, Tile.Porte, Tile.Porte),
        Plant(Block.BuissonBaies, "Buisson de baies-lanternes", "Donne des baies à manger.", Tile.BuissonBaies),
        .. Fronted(Block.Coffre, Block.CoffreOuest, "Coffre", "Range des objets. Clic droit pour l'ouvrir.", Tile.CoffreDessus, Tile.CoffreDroite, Tile.CoffreCote,
            [Tile.CoffreDos, Tile.CoffreDroite, Tile.CoffreGauche]),
        Shaped(Block.Dalle, "Dalle de planches", "Demi-bloc pour les toits et les marches.", Tile.Planches),
        Shaped(Block.EscalierNord, "Escalier de planches", "Toits et escaliers.", Tile.Planches),
        Shaped(Block.EscalierEst, "Escalier de planches", "Toits et escaliers.", Tile.Planches),
        Shaped(Block.EscalierSud, "Escalier de planches", "Toits et escaliers.", Tile.Planches),
        Shaped(Block.EscalierOuest, "Escalier de planches", "Toits et escaliers.", Tile.Planches),
        Shaped(Block.Table, "Table", "Meuble.", Tile.Planches),
        Shaped(Block.Chaise, "Chaise", "Meuble.", Tile.Planches),
        Shaped(Block.Lit, "Lit de veilleur", "Clic droit : ton rêve te ramènera ici.", Tile.LitDessus),
        new(Block.Autel, "Autel des veilleurs", "Clic droit : il enseigne un don. Incassable.",
            Shape.Boxes, true, false, false, Tile.Autel, Tile.Autel, Tile.Autel),
        new(Block.AutelDorrun, "Autel de Dorrun", "Clic droit : le Dormeur de pierre enchante contre une offrande. Incassable.",
            Shape.Boxes, true, false, false, Tile.AutelDorrun, Tile.AutelDorrun, Tile.AutelDorrun)
        {
            Shapes = DorrunAltarBoxes,
            Extra = [Kit.TileOf(Kit.Families[2], Mat.Cristal), Kit.TileOf(Kit.Families[8], Mat.GrandesDalles)],
            Light = 12,
        },
        ShrineAltarBlock(Block.AutelYshael, "Autel d'Yshael", "la Renarde aux neuf lanternes enchante", Tile.AutelYshael, 1, Mat.GrandesDalles),
        ShrineAltarBlock(Block.AutelOume, "Autel d'Oumé", "la Mère des eaux calmes enchante", Tile.AutelOume, 4, Mat.Polie),
        ShrineAltarBlock(Block.AutelSeil, "Autel de Séïl", "Celle qui porte le vent enchante", Tile.AutelSeil, 7, Mat.Polie),
        new(Block.Lueur, "Flamme de clarté", "Née du don de Clarté ; éclaire la nuit.",
            Shape.Boxes, false, false, true, Tile.Lueur, Tile.Lueur, Tile.Lueur),
        Cube(Block.TroncVoute, "Bois de voûte", "Arbres colossaux de la jungle ; arme la cape de veilleur.",
            Tile.VouteBout, Tile.VouteCote, Tile.VouteBout),
        Cube(Block.FeuillageVoute, "Feuillage de voûte", "Couronne des arbres colossaux.", Tile.FeuillageVoute),
        Plant(Block.Liane, "Liane", "S'escalade : Espace pour monter, C pour descendre.", Tile.Liane),
        Plant(Block.LanternePendante, "Lanterne pendante", "Fruit lumineux de la jungle ; donne du nectar.", Tile.LanternePendante),
        Cube(Block.Mousse, "Mousse de voûte", "Sol de la Jungle-Cathédrale.", Tile.Mousse, Tile.MousseCote, Tile.Terre),
        Cube(Block.GresAmbre, "Grès d'ambre", "Strates des canyons ; pierre à bâtir chaude.", Tile.GresAmbre),
        Cube(Block.GresRose, "Grès rose", "Strates des canyons.", Tile.GresRose),
        Cube(Block.GresSombre, "Grès sombre", "Strates des canyons, veinées de braise.", Tile.GresSombre),
        Cube(Block.SableAmbre, "Sable d'ambre", "Sol des plateaux des canyons.", Tile.SableAmbre),
        Plant(Block.RonceBraise, "Ronce-braise", "Plante des canyons ; son suc soigne.", Tile.RonceBraise),
        new(Block.Cristal, "Cristal de mémoire", "Luit au fond des cavernes ; sert à la pierre de rappel.",
            Shape.Boxes, true, false, true, Tile.Cristal, Tile.Cristal, Tile.Cristal),
        Plant(Block.ChampignonPhare, "Champignon-phare", "Éclaireur des profondeurs ; se cuisine en ragoût.", Tile.ChampignonPhare),
        new(Block.Lave, "Lave", "Brûlante. Ne pas s'y baigner.", Shape.Cube, false, true, false, Tile.Lave, Tile.Lave, Tile.Lave),
        new(Block.LanternePerdue, "Lanterne perdue", "Égarée par les Kitsas ; rapporte-la à leur conteuse.",
            Shape.Boxes, false, false, true, Tile.LanternePerdue, Tile.LanternePerdue, Tile.LanternePerdue),
        Cube(Block.HerbeBrume, "Herbe de brume", "Sol pâle des Pics de Brume.", Tile.HerbeBrume, Tile.BrumeCote, Tile.RocheBrume),
        Cube(Block.RocheBrume, "Roche de brume", "Pierre bleutée des aiguilles.", Tile.RocheBrume),
        Cube(Block.AiguillesPin, "Aiguilles de pin penché", "Feuillage des pins des pics.", Tile.AiguillesPin),
        Cube(Block.Vase, "Vase des lacs", "Fond sombre des Lacs Miroirs.", Tile.Vase),
        new(Block.Nenuphar, "Nénuphar-lampe", "Flotte sur les lacs et luit la nuit.",
            Shape.Boxes, false, false, true, Tile.Nenuphar, Tile.Nenuphar, Tile.Nenuphar),
        Plant(Block.Roseau, "Roseau des lacs", "Se tresse en filet.", Tile.Roseau),
        Plant(Block.Fougere, "Fougère-plume", "Sous-bois des clairières et de la jungle.", Tile.Fougere),
        Plant(Block.FleurEtoile, "Fleur-étoile", "Constellations de fleurs ; luit la nuit.", Tile.FleurEtoile),
        Plant(Block.Anemone, "Anémone de terre", "Bouquet de filaments lumineux.", Tile.Anemone),
        Plant(Block.Clochette, "Clochette-veilleuse", "Lampions violets des prés.", Tile.Clochette),
        Plant(Block.GrandeFeuille, "Grande feuille", "Large feuillage de la jungle.", Tile.GrandeFeuille),
        Plant(Block.Corolle, "Corolle pourpre", "Haute fleur-palme au cœur de braise.", Tile.Corolle),
        Plant(Block.Mycene, "Mycène bleue", "Petits champignons qui éclairent le sol.", Tile.Mycene),
        Plant(Block.HerbeHaute, "Herbe haute", "Ondule au vent.", Tile.HerbeHaute),
        Plant(Block.Racines, "Racines pendantes", "Pendent sous les îles flottantes.", Tile.Racines),
        Cube(Block.FeuillageRose, "Feuillage rose", "Arbres de certaines îles flottantes.", Tile.FeuillageRose),
        Cube(Block.RocheCeleste, "Roche céleste", "Falaises des îles flottantes ; pierre à bâtir.", Tile.RocheCeleste),
        Plant(Block.Algue, "Grande algue", "Forêts ondulantes des fonds marins.", Tile.Algue),
        Plant(Block.HerbeMarine, "Herbe marine", "Prairies sous l'eau.", Tile.HerbeMarine),
        Plant(Block.CorailRose, "Corail rose", "Éventail des récifs.", Tile.CorailRose),
        Plant(Block.CorailBleu, "Corail bleu", "Ses pointes luisent sous l'eau.", Tile.CorailBleu),
        Plant(Block.CorailBraise, "Corail de braise", "Orange et doré, au creux des récifs.", Tile.CorailBraise),
        new(Block.EtoileDeMer, "Étoile de mer", "Posée sur le sable.", Shape.Boxes, false, false, true, Tile.EtoileDeMer, Tile.EtoileDeMer, Tile.EtoileDeMer),
        new(Block.Coquillage, "Coquillage nacré", "Une perle luit entre ses valves.", Shape.Boxes, false, false, true, Tile.Coquillage, Tile.Coquillage, Tile.Coquillage),
        Cube(Block.Recif, "Roche de récif", "Pierre vivante des mers ; colorée pour bâtir.", Tile.Recif),
        Cube(Block.PierreSculptee, "Pierre sculptée", "Taillée par les anciens veilleurs ; se trouve dans les ruines.", Tile.PierreSculptee),
        Cube(Block.PierreMoussue, "Pierre moussue", "Les ruines que la mousse a reprises.", Tile.PierreMoussue),
        Cube(Block.Glyphe, "Pierre à glyphe", "Son signe luit encore la nuit.", Tile.Glyphe),
        Cube(Block.Calcaire, "Calcaire", "Roche claire, en strates sous la terre.", Tile.Calcaire),
        Cube(Block.Basalte, "Basalte", "Roche sombre des grandes profondeurs.", Tile.Basalte),
        Cube(Block.OsFossile, "Os fossile", "Les côtes d'une très vieille bête, prises dans les cavernes.", Tile.OsFossile),
        Cube(Block.RacineAncienne, "Racine ancienne", "Descend des vieux arbres jusqu'au fond du monde.", Tile.RacineAncienne),
        Cube(Block.MousseLueur, "Mousse-lueur", "Tapisse les grottes à champignons et les éclaire doucement.", Tile.MousseLueur),
        Cube(Block.ChapeauLueur, "Chapeau-lueur", "Chair d'un champignon géant ; elle éclaire.", Tile.ChapeauLueur),
        Plant(Block.HerbeNuage, "Herbe-nuage", "Duveteuse et pâle ; ne pousse que sur les îles flottantes.", Tile.HerbeNuage),
        Plant(Block.FleurAzur, "Fleur d'azur", "Ses pétales bleus luisent, tout là-haut.", Tile.FleurAzur),
        Cube(Block.CristalAzur, "Cristal d'azur", "Pend sous les îles ; une belle lampe bleue pour la maison.", Tile.CristalAzur),
        Plant(Block.PlanteMachoire, "Plante-mâchoire", "Elle claque des dents : casse-la de loin, ou passe au large.", Tile.PlanteMachoire),
        Cube(Block.TroncArgent, "Bois argenté", "Tronc clair des bouleaux-lune.", Tile.TroncBout, Tile.TroncArgentCote, Tile.TroncBout),
        Cube(Block.FeuillageClair, "Feuillage tendre", "Vert clair des bouleaux et des saules.", Tile.FeuillageClair),
        Cube(Block.TroncSombre, "Bois sombre", "Tronc des grands sapins.", Tile.TroncBout, Tile.TroncSombreCote, Tile.TroncBout),
        Cube(Block.FeuillageDore, "Feuillage doré", "Les arbres qui gardent la couleur du soir.", Tile.FeuillageDore),
    ];

    private static BlockInfo Shaped(Block id, string name, string role, Tile tile) =>
        new(id, name, role, Shape.Boxes, true, false, true, tile, tile, tile);

    private static readonly Box[] Full = [new(0, 0, 0, 1, 1, 1)];
    private static readonly Box Half = new(0, 0, 0, 1, 0.5f, 1);
    private static readonly Box[] Slab = [Half];
    // Le nom de l'escalier dit de quel côté se trouve la marche haute (nord = z négatif).
    private static readonly Box[] StairN = [Half, new(0, 0.5f, 0, 1, 1, 0.5f)];
    private static readonly Box[] StairE = [Half, new(0.5f, 0.5f, 0, 1, 1, 1)];
    private static readonly Box[] StairS = [Half, new(0, 0.5f, 0.5f, 1, 1, 1)];
    private static readonly Box[] StairW = [Half, new(0, 0.5f, 0, 0.5f, 1, 1)];
    private static readonly Box[] TableBoxes =
        [new(0, 0.8f, 0, 1, 0.94f, 1), new(0.42f, 0, 0.42f, 0.58f, 0.8f, 0.58f)];
    private static readonly Box[] ChairBoxes =
        [new(0.18f, 0.4f, 0.18f, 0.82f, 0.52f, 0.82f), new(0.42f, 0, 0.42f, 0.58f, 0.4f, 0.58f),
         new(0.18f, 0.52f, 0.72f, 0.82f, 1, 0.82f)];
    private static readonly Box[] BedBoxes = [new(0, 0.15f, 0, 1, 0.5f, 1)];

    /// <summary>L'autel d'une divinité : la même forme, sa texture et ses matières.</summary>
    private static BlockInfo ShrineAltarBlock(Block id, string name, string god, Tile tile, int family, Mat foot) =>
        new(id, name, $"Clic droit : {god} contre une offrande. Incassable.", Shape.Boxes, true, false, false, tile, tile, tile)
        {
            Shapes = DorrunAltarBoxes,
            Extra = [Kit.TileOf(Kit.Families[family], Mat.Cristal), Kit.TileOf(Kit.Families[family], foot)],
            Light = 12,
        };

    // L'autel de Dorrun : des degrés de granit, un bloc trapu, une large table et quatre cristaux aux angles.
    private static readonly Box[] DorrunAltarBoxes =
    [
        new(0, 0, 0, 1, 0.14f, 1, 2), new(0.08f, 0.14f, 0.08f, 0.92f, 0.26f, 0.92f, 2), new(0.2f, 0.26f, 0.2f, 0.8f, 0.66f, 0.8f),
        new(0.04f, 0.66f, 0.04f, 0.96f, 0.86f, 0.96f),
        new(0.06f, 0.86f, 0.06f, 0.2f, 1.18f, 0.2f, 1), new(0.8f, 0.86f, 0.06f, 0.94f, 1.18f, 0.2f, 1),
        new(0.06f, 0.86f, 0.8f, 0.2f, 1.18f, 0.94f, 1), new(0.8f, 0.86f, 0.8f, 0.94f, 1.18f, 0.94f, 1),
        new(0.4f, 0.86f, 0.4f, 0.6f, 1.32f, 0.6f, 1),
    ];

    private static readonly Box[] AltarBoxes =
        [new(0.1f, 0, 0.1f, 0.9f, 0.3f, 0.9f), new(0.3f, 0.3f, 0.3f, 0.7f, 0.8f, 0.7f), new(0.15f, 0.8f, 0.15f, 0.85f, 1, 0.85f)];
    private static readonly Box[] GlowBoxes = [new(0.35f, 0.35f, 0.35f, 0.65f, 0.65f, 0.65f)];

    // La feuille à fleur d'eau, et la lampe de la fleur.
    private static readonly Box[] LilyBoxes = [new(0.08f, 0, 0.08f, 0.92f, 0.07f, 0.92f), new(0.36f, 0.07f, 0.36f, 0.64f, 0.36f, 0.64f)];

    /// <summary>Le panneau d'une porte, plaqué au bord quand elle est ouverte.</summary>
    public static Box DoorBox(Block block, bool wallAlongX)
    {
        var open = block == Block.PorteOuverte;
        var offset = open ? 0.02f : 0.44f;
        return wallAlongX != open ? new(0, 0, offset, 1, 1, offset + 0.12f) : new(offset, 0, 0, offset + 0.12f, 1, 1);
    }

    /// <summary>La forme d'un bloc, pour le dessin et les collisions.</summary>
    public static Box[] BoxesOf(Block id) => id switch
    {
        Block.Cristal => CrystalUp,
        Block.Dalle => Slab,
        Block.EscalierNord => StairN,
        Block.EscalierEst => StairE,
        Block.EscalierSud => StairS,
        Block.EscalierOuest => StairW,
        Block.Table => TableBoxes,
        Block.Chaise => ChairBoxes,
        Block.Lit => BedBoxes,
        Block.Autel => AltarBoxes,
        Block.Lueur => GlowBoxes,
        Block.LanternePerdue => GlowBoxes,
        Block.Nenuphar => LilyBoxes,
        Block.EtoileDeMer or Block.Coquillage => SeabedBoxes,
        _ => Get(id).Shapes ?? Full,
    };

    /// <summary>Une grappe de pointes posée au sol : une grande et trois petites.</summary>
    private static readonly Box[] CrystalUp =
    [
        new(0.30f, 0, 0.30f, 0.64f, 0.60f, 0.64f), new(0.35f, 0.60f, 0.35f, 0.57f, 0.83f, 0.57f), new(0.41f, 0.83f, 0.41f, 0.50f, 1, 0.50f),
        new(0.09f, 0, 0.52f, 0.30f, 0.40f, 0.73f), new(0.14f, 0.40f, 0.57f, 0.25f, 0.56f, 0.68f),
        new(0.63f, 0, 0.12f, 0.84f, 0.28f, 0.33f), new(0.68f, 0.28f, 0.17f, 0.79f, 0.44f, 0.28f),
        new(0.62f, 0, 0.64f, 0.76f, 0.20f, 0.78f),
    ];
    private static readonly Box[] CrystalDown = [.. CrystalUp.Select(b => new Box(b.X0, 1 - b.Y1, b.Z0, b.X1, 1 - b.Y0, b.Z1))];
    private static readonly Box[] CrystalShaft =
    [
        new(0.28f, 0, 0.28f, 0.68f, 1, 0.68f),
        new(0.64f, 0.18f, 0.38f, 0.82f, 0.56f, 0.56f), new(0.16f, 0.46f, 0.36f, 0.32f, 0.80f, 0.52f),
    ];

    /// <summary>Le dessin d'un cristal selon ses voisins : une pointe en haut, en bas, ou le milieu d'une colonne.</summary>
    public static Box[] Crystal(Block below, Block above)
    {
        bool Holds(Block b) => b != Block.Cristal && IsOpaque(b);
        if (Holds(above) && !Holds(below)) return below == Block.Cristal ? CrystalShaft : CrystalDown;
        if (above == Block.Cristal) return Holds(below) || below == Block.Cristal ? CrystalShaft : CrystalDown;
        return CrystalUp;
    }

    /// <summary>La forme à cet endroit : les clôtures, murets et vitres tendent des bras vers leurs voisins.</summary>
    public static IEnumerable<Box> BoxesAt(Block id, Func<int, int, Block> neighbor)
    {
        var info = Get(id);
        var boxes = BoxesOf(id);
        return info.Connect == Connect.None ? boxes : boxes.Concat(Kit.Arms(info, neighbor));
    }

    private static readonly Box[] SeabedBoxes = [new(0.08f, 0, 0.08f, 0.92f, 0.07f, 0.92f)];

    /// <summary>Ce qui vit sous l'eau : la case reste une case d'eau pour le reste du jeu.</summary>
    public static bool IsAquatic(Block? b) => b is >= Block.Algue and <= Block.Coquillage or >= Block.EventailAbyssal and <= Block.FrondeVarech
        or Block.CorailTube or Block.PerleGeante;

    public static bool IsWater(Block? b) => b == Block.Eau || IsAquatic(b) || Fluids.IsWaterFlow(b);

    public static bool IsStair(Block b) => b is >= Block.EscalierNord and <= Block.EscalierOuest;

    /// <summary>Les quatre orientations d'un bloc qui a un avant : sud (l'objet), puis ouest, nord, est.</summary>
    private static IEnumerable<BlockInfo> Fronted(Block item, Block west, string name, string role, Tile top, Tile side, Tile front, Tile[]? around = null)
    {
        ReadOnlySpan<int> faces = [4, 3, 5, 2];
        var all = new BlockInfo[4];
        for (var i = 0; i < 4; i++)
            all[i] = Cube(i == 0 ? item : (Block)((int)west + i - 1), name, role, top, side, top) with { Item = item, FrontFace = faces[i], Front = front, Around = around };
        return all;
    }

    /// <summary>Tout ce qui garde des objets : coffres, tonneaux, et les cadres (une seule case).</summary>
    public static bool IsChest(Block? b) => b == Block.Coffre || b is >= Block.CoffreOuest and <= Block.CoffreEst
        || b == Block.Tonneau || Essentials.IsFrame(b);

    public static bool IsFurnace(Block? b) => b == Block.Four || b is >= Block.FourOuest and <= Block.FourEst;

    private static BlockInfo Plant(Block id, string name, string role, Tile tile) =>
        new(id, name, role, Shape.Cross, false, false, true, tile, tile, tile);

    private static BlockInfo Cube(Block id, string name, string role, Tile all) => Cube(id, name, role, all, all, all);

    private static BlockInfo Cube(Block id, string name, string role, Tile top, Tile side, Tile bottom) =>
        new(id, name, role, Shape.Cube, true, true, true, top, side, bottom);

    /// <summary>Tous les blocs, ceux du jeu puis ceux du catalogue ; la table est creuse.</summary>
    private static readonly BlockInfo[] Registered = [.. All, .. Resonance.Build(), .. Essentials.Build(), .. Fluids.Build(), .. Abysses.Build(), .. Beds.Parts(), .. Dwarves.Build(), .. Kit.Build()];
    private static readonly BlockInfo?[] Table = BuildTable();

    private static BlockInfo?[] BuildTable()
    {
        var table = new BlockInfo?[Registered.Max(b => (int)b.Id) + 1];
        foreach (var b in Registered) table[(int)b.Id] = b;
        return table;
    }

    public static int Count => Registered.Length;
    public static IReadOnlyList<BlockInfo> List => Registered;
    public static bool IsKnown(ushort id) => id < Table.Length && Table[id] is not null;
    public static BlockInfo Get(Block id) => Table[(int)id]!;
    public static bool IsSolid(Block id) => Table[(int)id]!.Solid;
    public static bool IsOpaque(Block id) => Table[(int)id]!.Opaque;
}
