namespace Lumera.Core;

public enum Station { Hand, Workbench, Furnace }

public sealed record Recipe(int Result, int Count, (int Item, int Count)[] Needs, Station Station);

public static class Recipes
{
    public static readonly IReadOnlyList<Recipe> List = [.. Basics(), .. Kit.Recipes(), .. Arms.Recipes()];

    private static Recipe[] Basics() =>
    [
        new((int)Block.Planches, 4, [((int)Block.Tronc, 1)], Station.Hand),
        new((int)Block.Planches, 4, [((int)Block.TroncVoute, 1)], Station.Hand),
        new((int)Block.Planches, 4, [((int)Block.TroncArgent, 1)], Station.Hand),
        new((int)Block.Planches, 4, [((int)Block.TroncSombre, 1)], Station.Hand),
        new(Items.Cape, 1, [((int)Block.Liane, 6), (Items.Duvet, 3), ((int)Block.TroncVoute, 2)], Station.Workbench),
        new(Items.Baton, 4, [((int)Block.Planches, 2)], Station.Hand),
        new((int)Block.Etabli, 1, [((int)Block.Planches, 4)], Station.Hand),
        new(Items.PiocheBois, 1, [((int)Block.Planches, 3), (Items.Baton, 2)], Station.Workbench),
        new(Items.HacheBois, 1, [((int)Block.Planches, 3), (Items.Baton, 2)], Station.Workbench),
        new(Items.PiochePierre, 1, [((int)Block.Pierre, 3), (Items.Baton, 2)], Station.Workbench),
        new(Items.HachePierre, 1, [((int)Block.Pierre, 3), (Items.Baton, 2)], Station.Workbench),
        new(Items.EpeeBois, 1, [((int)Block.Planches, 2), (Items.Baton, 1)], Station.Workbench),
        new(Items.EpeePierre, 1, [((int)Block.Pierre, 2), (Items.Baton, 1)], Station.Workbench),
        new(Items.EpeeLunargent, 1, [((int)Block.Lunargent, 2), (Items.Baton, 1)], Station.Workbench),
        new(Items.PiocheLunargent, 1, [((int)Block.Lunargent, 3), (Items.Baton, 2)], Station.Workbench),
        new((int)Block.Lanterne, 2, [((int)Block.Planches, 4), ((int)Block.AmbreBraise, 1)], Station.Workbench),
        new(Items.Houe, 1, [((int)Block.Planches, 2), (Items.Baton, 2)], Station.Workbench),
        new(Items.Arrosoir, 1, [((int)Block.Planches, 3), ((int)Block.Lunargent, 1)], Station.Workbench),
        new((int)Block.Four, 1, [((int)Block.Pierre, 8)], Station.Workbench),
        new((int)Block.PorteFermee, 1, [((int)Block.Planches, 6)], Station.Workbench),
        new((int)Block.Coffre, 1, [((int)Block.Planches, 8)], Station.Workbench),
        new((int)Block.Dalle, 6, [((int)Block.Planches, 3)], Station.Workbench),
        new((int)Block.EscalierNord, 4, [((int)Block.Planches, 4)], Station.Workbench),
        new((int)Block.Table, 1, [((int)Block.Planches, 3), (Items.Baton, 2)], Station.Workbench),
        new((int)Block.Chaise, 1, [((int)Block.Planches, 2), (Items.Baton, 2)], Station.Workbench),
        new((int)Block.Lit, 1, [((int)Block.Planches, 3), (Items.Duvet, 3)], Station.Workbench),
        new(Items.Talisman, 1, [(Items.Ecaille, 1), ((int)Block.Lunargent, 2)], Station.Workbench),
        new(Items.Filet, 1, [((int)Block.Roseau, 4)], Station.Workbench),
        new(Items.Grappin, 1, [((int)Block.Liane, 6), ((int)Block.Lunargent, 1), (Items.Baton, 2)], Station.Workbench),
        new(Items.Flute, 1, [((int)Block.Roseau, 3), ((int)Block.Lunargent, 1)], Station.Workbench),
        new(Items.Bottes, 1, [((int)Block.PierrePlume, 4), (Items.Duvet, 2)], Station.Workbench),
        // Le butin de chasse sert aussi : d'autres façons de fabriquer quelques objets.
        new(Items.Cape, 1, [(Items.Cuir, 4), (Items.Plume, 6)], Station.Workbench),
        // Les parures des autres rangs : du cuir de chasse jusqu'à l'écaille du dragon.
        new(Items.CapeLunargent, 1, [((int)Block.Lunargent, 3), (Items.Cuir, 4), (Items.Duvet, 3)], Station.Workbench),
        new(Items.CapeCristal, 1, [((int)Block.Cristal, 4), ((int)Block.Lunargent, 2), (Items.Plume, 8), ((int)Block.Liane, 4)], Station.Workbench),
        new(Items.CapeCarmine, 1, [(Items.Ecaille, 2), ((int)Block.Cristal, 4), (Items.Plume, 10), ((int)Block.PierrePlume, 4)], Station.Workbench),
        new(Items.BottesCuir, 1, [(Items.Cuir, 4)], Station.Workbench),
        new(Items.BottesLunargent, 1, [((int)Block.Lunargent, 3), (Items.Cuir, 3)], Station.Workbench),
        new(Items.BottesCarmine, 1, [(Items.Ecaille, 1), ((int)Block.PierrePlume, 6), ((int)Block.AmbreBraise, 3), (Items.Cuir, 4)], Station.Workbench),
        new(Items.TalismanCuir, 1, [(Items.Cuir, 2), (Items.Croc, 1)], Station.Workbench),
        new(Items.TalismanLunargent, 1, [((int)Block.Lunargent, 3), (Items.Croc, 2), (Items.Ecailles, 3)], Station.Workbench),
        new(Items.TalismanAmbre, 1, [((int)Block.AmbreBraise, 4), ((int)Block.Cristal, 3), ((int)Block.Lunargent, 1)], Station.Workbench),
        new(Items.Grappin, 1, [(Items.Cuir, 3), (Items.Croc, 2), (Items.Baton, 2)], Station.Workbench),
        new(Items.Filet, 1, [(Items.Cuir, 2), (Items.Ecailles, 4)], Station.Workbench),
        new(Items.PoissonGrille, 1, [(Items.Poisson, 1)], Station.Furnace),
        new(Items.ViandeCuite, 1, [(Items.ViandeCrue, 1)], Station.Furnace),
        new(Items.Rappel, 1, [((int)Block.Cristal, 4), ((int)Block.Lunargent, 1)], Station.Workbench),
        new(Items.Ragout, 1, [((int)Block.ChampignonPhare, 2), (Items.Baie, 1)], Station.Furnace),
        new(Items.Galette, 1, [(Items.Ble, 3), ((int)Block.Tronc, 1)], Station.Furnace),
        new(Items.Diapason, 1, [((int)Block.Lunargent, 1), (Items.Baton, 1)], Station.Workbench),
        new((int)Block.BourgeonChantant, 2, [((int)Block.Cristal, 1), ((int)Block.Planches, 2)], Station.Workbench),
        new((int)Block.MousseEcho, 2, [((int)Block.Cristal, 1), ((int)Block.Mousse, 3)], Station.Workbench),
        new((int)Block.FleurVeilleuse, 2, [((int)Block.Cristal, 1), ((int)Block.HerbeLueur, 2)], Station.Workbench),
        new((int)Block.CorolleEcho, 2, [((int)Block.Cristal, 1), ((int)Block.Verre, 2)], Station.Workbench),
        new((int)Block.ClochetteEcho, 2, [((int)Block.Cristal, 1), ((int)Block.Lunargent, 1), (Items.Baton, 2)], Station.Workbench),
        new((int)Block.OreilleEcho, 2, [((int)Block.Cristal, 1), ((int)Block.Planches, 3)], Station.Workbench),
        new((int)Block.SouffleEcho, 1, [((int)Block.Cristal, 1), ((int)Block.PierrePlume, 3)], Station.Workbench),
        new((int)Block.TisseurDePont, 1, [((int)Block.Cristal, 2), ((int)Block.Lunargent, 1), ((int)Block.Liane, 2)], Station.Workbench),
        new((int)Block.RelaisEcho, 2, [((int)Block.Cristal, 2), ((int)Block.Pierre, 2)], Station.Workbench),
        new((int)Block.Verre, 2, [((int)Block.Sable, 2), ((int)Block.Tronc, 1)], Station.Furnace),
    ];
}
