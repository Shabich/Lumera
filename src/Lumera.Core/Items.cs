namespace Lumera.Core;

public enum ToolKind { None, Pickaxe, Axe, Hoe, Water, Sword, Weapon, Ranged, Shield }

/// <summary>Un objet. Les blocs gardent leur numéro ; les autres objets commencent à 1000.</summary>
public sealed record ItemInfo(
    int Id, string Name, string Role, Tile Icon, int MaxStack = 64, ToolKind Tool = ToolKind.None, int Tier = 0);

public static class Items
{
    /// <summary>L'arrosoir en volume (cube de 0 à 1, bec vers +x) : le même en main et dans le sac.</summary>
    public static readonly (int Color, float X0, float Y0, float Z0, float X1, float Y1, float Z1)[] WateringCan =
    [
        // La cuve, ses deux cercles et l'eau qu'on voit par le dessus.
        (0x4AA8FF, 0.18f, 0.08f, 0.28f, 0.66f, 0.56f, 0.72f),
        (0x2A6AA8, 0.16f, 0.12f, 0.26f, 0.68f, 0.18f, 0.74f),
        (0x2A6AA8, 0.16f, 0.48f, 0.26f, 0.68f, 0.54f, 0.74f),
        (0x1E4A78, 0.24f, 0.56f, 0.34f, 0.60f, 0.575f, 0.66f),
        // L'anse de bois au-dessus.
        (0x8A5A3C, 0.20f, 0.56f, 0.46f, 0.27f, 0.80f, 0.54f),
        (0x8A5A3C, 0.57f, 0.56f, 0.46f, 0.64f, 0.80f, 0.54f),
        (0x8A5A3C, 0.20f, 0.78f, 0.46f, 0.64f, 0.86f, 0.54f),
        // Le bec qui monte, et sa pomme percée.
        (0x2F6FAE, 0.66f, 0.18f, 0.44f, 0.76f, 0.30f, 0.56f),
        (0x2F6FAE, 0.74f, 0.26f, 0.45f, 0.84f, 0.40f, 0.56f),
        (0x2F6FAE, 0.80f, 0.36f, 0.44f, 0.90f, 0.50f, 0.56f),
        (0xBFE4F8, 0.84f, 0.46f, 0.38f, 0.98f, 0.60f, 0.62f),
    ];

    public const int Baton = 1000, PiocheBois = 1001, PiochePierre = 1002, PiocheLunargent = 1003,
        HacheBois = 1004, HachePierre = 1005, Houe = 1006, Arrosoir = 1007, Graines = 1008, Ble = 1009,
        Baie = 1010, Galette = 1011, Duvet = 1012, Nectar = 1013, Cape = 1014, Baume = 1015, Rappel = 1016, Ragout = 1017, Ecaille = 1018, Talisman = 1019, Poisson = 1020, PoissonGrille = 1021, Filet = 1022, Grappin = 1023, Bottes = 1024, Flute = 1025, Diapason = 1026, ViandeCrue = 1027, ViandeCuite = 1028, Cuir = 1029, Plume = 1030, Ecailles = 1031, Croc = 1032, EpeeBois = 1033, EpeePierre = 1034, EpeeLunargent = 1035;
    /// <summary>Les parures des autres rangs (voir <see cref="Gear"/>).</summary>
    public const int CapeLunargent = 1036, CapeCristal = 1037, CapeCarmine = 1038, BottesCuir = 1039, BottesLunargent = 1040,
        BottesCarmine = 1041, TalismanCuir = 1042, TalismanLunargent = 1043, TalismanAmbre = 1044;
    /// <summary>L'offrande du plus haut niveau d'enchantement ; ses gardiens viendront plus tard.</summary>
    public const int ReliqueDorrun = 1045, ReliqueYshael = 1046, ReliqueOume = 1047, ReliqueSeil = 1048;

    private static readonly Dictionary<int, ItemInfo> All = Build();

    private static Dictionary<int, ItemInfo> Build()
    {
        var items = Blocks.List
            .Where(b => b.Id == b.Item && b.Id is not (Block.Air or Block.Eau or Block.CoeurDuMonde or Block.Labour or Block.LabourHumide or
                Block.BleSauvage or Block.Pousse or Block.BleJeune or Block.BleMur or Block.PorteOuverte or
                Block.EscalierEst or Block.EscalierSud or Block.EscalierOuest or Block.Autel or Block.AutelDorrun or Block.AutelYshael or Block.AutelOume or Block.AutelSeil or Block.Lueur or Block.LanternePendante or Block.RonceBraise or Block.Lave or Block.LanterneEteinte))
            .Select(b => new ItemInfo((int)b.Id, b.Name, b.Role, b.Id switch
            {
                Block.Dalle => Tile.IconeDalle,
                Block.EscalierNord => Tile.IconeEscalier,
                Block.Table => Tile.IconeTable,
                Block.Chaise => Tile.IconeChaise,
                _ => b.Side,
            }))
            .ToList();
        items.AddRange(
        [
            new(Baton, "Bâton", "Manche des outils.", Tile.Baton),
            new(PiocheBois, "Pioche de bois clair", "Extrait la pierre.", Tile.PiocheBois, 1, ToolKind.Pickaxe, 1),
            new(PiochePierre, "Pioche de pierre", "Plus rapide ; extrait le lunargent et le cristal.", Tile.PiochePierre, 1, ToolKind.Pickaxe, 2),
            new(PiocheLunargent, "Pioche de lunargent", "La plus rapide.", Tile.PiocheLunargent, 1, ToolKind.Pickaxe, 3),
            new(HacheBois, "Hache de bois clair", "Coupe le bois plus vite.", Tile.HacheBois, 1, ToolKind.Axe, 1),
            new(HachePierre, "Hache de pierre", "Coupe encore plus vite.", Tile.HachePierre, 1, ToolKind.Axe, 2),
            new(EpeeBois, "Épée de bois clair", "Frappe bien plus fort qu'à la main.", Tile.EpeeBois, 1, ToolKind.Sword, 1),
            new(EpeePierre, "Épée de pierre", "Une lame solide.", Tile.EpeePierre, 1, ToolKind.Sword, 2),
            new(EpeeLunargent, "Épée de lunargent", "La meilleure lame.", Tile.EpeeLunargent, 1, ToolKind.Sword, 3),
            new(Houe, "Houe", "Clic droit sur l'herbe ou la terre pour labourer.", Tile.Houe, 1, ToolKind.Hoe, 1),
            new(Arrosoir, "Arrosoir", "Clic droit sur une terre labourée.", Tile.Arrosoir, 1, ToolKind.Water, 1),
            new(Graines, "Graines de blé-lune", "Clic droit sur une terre labourée pour semer.", Tile.Graines),
            new(Ble, "Blé-lune", "Se cuit en galette.", Tile.Ble),
            new(Baie, "Baie-lanterne", "Se mange (clic droit).", Tile.Baie),
            new(Galette, "Galette de lune", "Repas nourrissant (clic droit).", Tile.Galette),
            new(Duvet, "Duvet de lune", "Laine douce des pelotins ; sert au lit et à la cape.", Tile.Duvet),
            new(Nectar, "Nectar de lanterne", "Se boit (clic droit) : rend la sève des dons.", Tile.Nectar),
            new(Baume, "Baume de braise", "Suc de ronce : rend de la vie (clic droit).", Tile.Baume),
            new(Rappel, "Pierre de rappel", "Clic droit : te ramène chez toi, et se brise.", Tile.Rappel),
            new(Ragout, "Ragoût des profondeurs", "Plat chaud : faim et vie (clic droit).", Tile.Ragout),
            new(Ecaille, "Écaille carmine", "Présent du dragon des Pics ; encore tiède.", Tile.Ecaille),
            new(Poisson, "Carpe-lune", "Pêchée au filet ; à griller au four.", Tile.Poisson),
            new(PoissonGrille, "Carpe grillée", "Un bon repas.", Tile.PoissonGrille),
            new(Filet, "Filet de roseaux", "Tenu en main, attrape les poissons.", Tile.Filet, 1),
            new(TalismanCuir, "Talisman de cuir", "Commun. Dans ton sac : il brille et t'éclaire la nuit et sous terre, jusqu'à 6 blocs.", Tile.TalismanCuir, 1),
            new(TalismanLunargent, "Talisman de lunargent", "Peu commun. Dans ton sac : il brille et t'éclaire la nuit et sous terre, jusqu'à 9 blocs.", Tile.TalismanLunargent, 1),
            new(TalismanAmbre, "Talisman d'ambre", "Rare. Dans ton sac : il brille et t'éclaire la nuit et sous terre, jusqu'à 12 blocs.", Tile.TalismanAmbre, 1),
            new(Talisman, "Talisman de braise", "Très rare. Dans ton sac : il t'éclaire la nuit et sous terre jusqu'à 16 blocs, et la lave ne te fait plus rien.", Tile.Talisman),
            new(Grappin, "Grappin de lianes", "Clic droit sur un bloc au loin : il te tire jusqu'à lui.", Tile.Grappin, 1),
            new(BottesCuir, "Bottes de cuir", "Commun. Dans ton sac : tu peux courir 14 secondes d'affilée (8 sans bottes), et les dégâts que tu reçois baissent de 3 %.", Tile.BottesCuir, 1),
            new(BottesLunargent, "Bottes de lunargent", "Peu commun. Dans ton sac : tu peux courir 22 secondes d'affilée (8 sans bottes), et les dégâts que tu reçois baissent de 6 %.", Tile.BottesLunargent, 1),
            new(Bottes, "Bottes en pierre-plume", "Rare. Dans ton sac : tu peux courir 32 secondes d'affilée (8 sans bottes), et les dégâts que tu reçois baissent de 10 %.", Tile.BottesPlume, 1),
            new(BottesCarmine, "Bottes carmines", "Très rare. Dans ton sac : tu peux courir 45 secondes d'affilée (8 sans bottes), et les dégâts que tu reçois baissent de 15 %.", Tile.BottesCarmine, 1),
            new(Flute, "Flûte à dragon", "Clic droit : une fée-dragon sauvage vient à toi.", Tile.Flute, 1),
            new(Diapason, "Diapason", "Clic droit sur un appareil d'écho : change sa couleur.", Tile.Diapason, 1),
            new(ViandeCrue, "Viande crue", "Se mange (clic droit) ; bien meilleure cuite au four.", Tile.ViandeCrue),
            new(ViandeCuite, "Viande cuite", "Un repas solide (clic droit).", Tile.ViandeCuite),
            new(Cuir, "Cuir", "Peau laissée par certaines bêtes.", Tile.Cuir),
            new(Plume, "Plume", "Légère, laissée par les bêtes à ailes.", Tile.Plume),
            new(Ecailles, "Écaille", "Laissée par les reptiles et les poissons.", Tile.Ecailles),
            new(Croc, "Croc", "Une dent ou une corne, trophée de chasse.", Tile.Croc),
            new(ReliqueDorrun, "Relique de Dorrun", "Une tête de pierre qui dort depuis toujours. Offrande pour un enchantement de niveau III.", Tile.ReliqueDorrun, 16),
            new(ReliqueYshael, "Relique d'Yshael", "Une petite lanterne à queue de renard. Offrande pour un enchantement de niveau III.", Tile.ReliqueYshael, 16),
            new(ReliqueOume, "Relique d'Oumé", "Une perle qui garde l'eau calme. Offrande pour un enchantement de niveau III.", Tile.ReliqueOume, 16),
            new(ReliqueSeil, "Relique de Séïl", "Une plume qui ne retombe jamais. Offrande pour un enchantement de niveau III.", Tile.ReliqueSeil, 16),
            new(Cape, "Cape de veilleur", "Commun. Dans ton sac : tiens Espace en tombant pour planer jusqu'à 4 secondes ; les coups font 5 % moins mal.", Tile.Cape, 1),
            new(CapeLunargent, "Cape de lunargent", "Peu commun. Dans ton sac : tiens Espace en tombant pour planer jusqu'à 8 secondes ; les coups font 10 % moins mal.", Tile.CapeLunargent, 1),
            new(CapeCristal, "Cape de cristal", "Rare. Dans ton sac : tiens Espace en tombant pour planer jusqu'à 15 secondes ; les coups font 15 % moins mal.", Tile.CapeCristal, 1),
            new(CapeCarmine, "Cape carmine", "Très rare. Dans ton sac : tiens Espace en tombant pour planer jusqu'à 30 secondes ; les coups font 25 % moins mal.", Tile.CapeCarmine, 1),
        ]);
        items.AddRange(Arms.Items());
        return items.ToDictionary(i => i.Id);
    }

    public static IEnumerable<ItemInfo> List => All.Values;
    public static bool IsKnown(int id) => All.ContainsKey(id);
    public static ItemInfo Get(int id) => All[id];

    /// <summary>Le bloc que cet objet pose, ou null si ce n'est pas un bloc.</summary>
    public static Block? AsBlock(int id) =>
        (id < 1000 || id >= Kit.FirstId) && All.ContainsKey(id) ? (Block)id : null;

    /// <summary>Dureté (secondes à la main), outil efficace, et niveau de pioche exigé pour récupérer le bloc.</summary>
    private static (double Hardness, ToolKind Tool, int Required) Mining(Block block) => block switch
    {
        >= (Block)Kit.FirstId => Kit.Mining(Blocks.Get(block)),
        Block.Pierre or Block.PierrePlume or Block.RocheCeleste or Block.Recif or Block.PierreSculptee or Block.PierreMoussue or Block.Glyphe or Block.Calcaire or Block.Basalte or Block.CristalAzur => (2.5, ToolKind.Pickaxe, 1),
        Block.GresAmbre or Block.GresRose or Block.GresSombre => (2, ToolKind.Pickaxe, 1),
        Block.Cristal => (2.5, ToolKind.Pickaxe, 2),
        Block.RocheBrume => (2.5, ToolKind.Pickaxe, 1),
        Block.OsFossile => (2, ToolKind.Pickaxe, 1),
        Block.Ardoise => (3.5, ToolKind.Pickaxe, 1),
        Block.AmbreBraise => (3, ToolKind.Pickaxe, 1),
        Block.Lunargent => (4, ToolKind.Pickaxe, 2),
        Block.Four or (>= Block.FourOuest and <= Block.FourEst) => (3, ToolKind.Pickaxe, 1),
        >= Block.CoffreOuest and <= Block.CoffreEst => (1.5, ToolKind.Axe, 0),
        Block.Tronc or Block.TroncVoute or Block.TroncArgent or Block.TroncSombre or Block.Planches or Block.Etabli or Block.PorteFermee or Block.PorteOuverte => (1.8, ToolKind.Axe, 0),
        Block.Labour or Block.LabourHumide => (0.6, ToolKind.None, 0),
        >= Block.Coffre and <= Block.Lit => (1.5, ToolKind.Axe, 0),
        >= (Block)Resonance.FirstId and < (Block)Resonance.EndId => (0.4, ToolKind.None, 0),
        Block.Verre => (0.4, ToolKind.None, 0),
        Block.Herbe or Block.Mousse or Block.Terre or Block.Sable or Block.SableAmbre or Block.HerbeBrume => (0.6, ToolKind.None, 0),
        Block.Feuillage or Block.FeuillageVoute or Block.FeuillageClair or Block.FeuillageDore => (0.3, ToolKind.None, 0),
        Block.Lanterne or Block.LanterneEteinte => (0.5, ToolKind.None, 0),
        _ => (0.05, ToolKind.None, 0),
    };

    public static double BreakSeconds(Block block, int heldItem, int enchant = 0)
    {
        var (hardness, tool, required) = Mining(block);
        var held = All.GetValueOrDefault(heldItem);
        var tier = held is not null && held.Tool == tool && tool != ToolKind.None ? held.Tier : 0;
        // Sans l'outil nécessaire, c'est long et on ne récupère rien.
        var seconds = tier < required ? hardness * 3 : hardness / (1 + tier * 1.5);
        // « Creuse-montagne » : sur ce qui se creuse à la pioche.
        return tool == ToolKind.Pickaxe && tier > 0 ? seconds / Enchants.MiningSpeed(enchant) : seconds;
    }

    /// <summary>L'outil en main est-il celui qui convient à ce bloc (pioche sur la pierre, hache sur le bois) ?</summary>
    public static bool UsesTool(Block block, int heldItem) =>
        All.GetValueOrDefault(heldItem) is { Tool: ToolKind.Pickaxe or ToolKind.Axe } held && Mining(block).Tool == held.Tool;

    /// <summary>Ce que l'on récupère en cassant ce bloc avec cet objet en main.</summary>
    public static (int Item, int Count)[] Drops(Block block, int heldItem)
    {
        var (_, _, required) = Mining(block);
        var held = All.GetValueOrDefault(heldItem);
        var tier = held is { Tool: ToolKind.Pickaxe } ? held.Tier : 0;
        if (tier < required) return [];
        return block switch
        {
            Block.Labour or Block.LabourHumide => [((int)Block.Terre, 1)],
            Block.BleSauvage or Block.Pousse or Block.BleJeune => [(Graines, 1)],
            Block.BleMur => [(Ble, 1), (Graines, 2)],
            Block.BuissonBaies => [(Baie, 2)],
            Block.PorteOuverte => [((int)Block.PorteFermee, 1)],
            Block.Lueur => [],
            // Tourné d'un côté ou de l'autre, c'est le même objet.
            // Un pont de lumière ne laisse rien ; un appareil rend le même objet, quel que soit son réglage.
            _ when Resonance.Is(block) => Resonance.Read(block).Kind == Echo.Pont ? [] : [((int)Blocks.Get(block).Item, 1)],
            _ when Blocks.IsChest(block) => [((int)Block.Coffre, 1)],
            _ when Blocks.IsFurnace(block) => [((int)Block.Four, 1)],
            Block.LanternePendante => [(Nectar, 1)],
            Block.LanterneEteinte => [((int)Block.Lanterne, 1)],
            Block.RonceBraise => [(Baume, 1)],
            >= Block.EscalierEst and <= Block.EscalierOuest => [((int)Block.EscalierNord, 1)],
            >= (Block)Kit.FirstId => [((int)Blocks.Get(block).Item, 1)],
            _ => IsKnown((int)block) ? [((int)block, 1)] : [],
        };
    }
}
