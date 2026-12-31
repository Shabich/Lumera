namespace Lumera.Core;

public enum Station { Hand, Workbench, Furnace }

public sealed record Recipe(int Result, int Count, (int Item, int Count)[] Needs, Station Station);

public static class Recipes
{
    public static readonly IReadOnlyList<Recipe> List = [.. Basics(), .. Essential(), .. Kit.Recipes(), .. Arms.Recipes(), .. Abysses.Recipes(), .. Dwarves.Recipes()];

    private static IEnumerable<Recipe> Essential()
    {
        const Station Bench = Station.Workbench;
        const int Lunargent = (int)Block.Lunargent, Planches = (int)Block.Planches, Pierre = (int)Block.Pierre;
        Recipe R(int result, int count, Station station, params (int, int)[] needs) => new(result, count, needs, station);

        yield return R((int)Block.Torche, 4, Station.Hand, ((int)Block.AmbreBraise, 1), (Items.Baton, 1));
        yield return R(Items.Seau, 1, Bench, (Lunargent, 2));
        yield return R(Items.Boussole, 1, Bench, (Lunargent, 1), (Pierre, 4));
        yield return R(Items.Horloge, 1, Bench, (Lunargent, 1), ((int)Block.AmbreBraise, 2));
        yield return R(Items.LongueVue, 1, Bench, (Lunargent, 2), ((int)Block.Verre, 1));
        yield return R(Items.Cisailles, 1, Bench, (Lunargent, 1), (Pierre, 2));
        yield return R(Items.CanneAPeche, 1, Bench, (Items.Baton, 3), ((int)Block.Roseau, 2));
        yield return R(Items.CanneAPeche, 1, Bench, (Items.Baton, 3), ((int)Block.Liane, 2));
        yield return R(Items.PelleBois, 1, Bench, (Planches, 1), (Items.Baton, 2));
        yield return R(Items.PellePierre, 1, Bench, (Pierre, 1), (Items.Baton, 2));
        yield return R(Items.PelleLunargent, 1, Bench, (Lunargent, 1), (Items.Baton, 2));
        yield return R(Items.Rosee, 4, Station.Hand, ((int)Block.OsFossile, 1));
        yield return R(Items.Rosee, 3, Station.Hand, (Items.Croc, 1));
        yield return R(Items.Briquet, 1, Bench, (Lunargent, 1), (Pierre, 1), ((int)Block.AmbreBraise, 1));
        yield return R((int)Block.FeuDeCamp, 1, Bench, ((int)Block.Tronc, 3), (Items.Baton, 3));
        yield return R((int)Block.Echafaudage, 6, Bench, (Items.Baton, 6), ((int)Block.Roseau, 1));
        yield return R((int)Block.Echafaudage, 6, Bench, (Items.Baton, 6), ((int)Block.Liane, 1));
        yield return R((int)Block.Tonneau, 1, Bench, (Planches, 6), ((int)Block.Dalle, 2));
        yield return R((int)Block.Panneau, 3, Bench, (Planches, 6), (Items.Baton, 1));
        yield return R((int)Block.Cadre, 2, Bench, (Items.Baton, 8), (Items.Cuir, 1));
        yield return R((int)Essentials.Painting(0, 0), 1, Bench, (Items.Baton, 6), (Items.Duvet, 2));
        yield return R((int)Block.Gateau, 1, Bench, (Items.Ble, 3), (Items.Baie, 2), (Items.Nectar, 1));
        yield return R(Items.Pain, 1, Station.Furnace, (Items.Ble, 3));
        yield return R(Items.Confiture, 1, Station.Furnace, (Items.Baie, 4), (Items.Nectar, 1));
        yield return R(Items.Brochette, 1, Bench, (Items.ViandeCuite, 1), (Items.Baie, 1), (Items.Baton, 1));
        yield return R(Items.Soupe, 1, Station.Furnace, (Items.Poisson, 1), ((int)Block.ChampignonPhare, 1));
        // De quoi clôturer et grimper dès le début, avec le bois et la pierre des prés.
        yield return R((int)Kit.Find(0, "Clôture").First, 4, Bench, (Planches, 4), (Items.Baton, 2));
        yield return R((int)Kit.Find(0, "Portillon").First, 1, Bench, (Planches, 2), (Items.Baton, 4));
        yield return R((int)Kit.Find(0, "Échelle").First, 4, Bench, (Items.Baton, 7));

        (int Helmet, int Chest, int Legs, (int, int) Stuff)[] armors =
        [
            (Items.CasqueCuir, Items.PlastronCuir, Items.JambieresCuir, (Items.Cuir, 1)),
            (Items.CasqueLunargent, Items.PlastronLunargent, Items.JambieresLunargent, (Lunargent, 1)),
            (Items.CasqueEcaille, Items.PlastronEcaille, Items.JambieresEcaille, (Items.Ecailles, 2)),
        ];
        foreach (var (helmet, chest, legs, (stuff, unit)) in armors)
        {
            (int, int)[] heart = helmet == Items.CasqueEcaille ? [(Items.Ecaille, 1)] : [];
            yield return new(helmet, 1, [(stuff, 4 * unit)], Bench);
            yield return new(chest, 1, [(stuff, 7 * unit), .. heart], Bench);
            yield return new(legs, 1, [(stuff, 6 * unit)], Bench);
        }

        // Les couleurs : une plante ou une roche donne le pigment, puis on teint.
        int[] sources =
        [
            (int)Block.Coquillage, (int)Block.RocheBrume, (int)Block.Basalte, (int)Block.CorailBraise, (int)Block.SableAmbre, Items.Ble,
            (int)Block.HerbeHaute, (int)Block.HerbeMarine, (int)Block.FleurAzur, (int)Block.Mycene, (int)Block.Clochette, (int)Block.FeuillageRose,
        ];
        for (var c = 0; c < Essentials.Colors; c++)
        {
            var pigment = Items.Pigment + c;
            yield return R(pigment, 4, Station.Hand, (sources[c], 1));
            yield return R((int)Essentials.Plaster(c), 8, Bench, (Pierre, 8), (pigment, 1));
            yield return R((int)Essentials.Wool(c), 4, Bench, (Items.Duvet, 2), (pigment, 1));
            yield return R((int)Essentials.StainedGlass(c), 8, Bench, ((int)Block.Verre, 8), (pigment, 1));
            yield return R((int)Essentials.PlasterSlab(c), 6, Bench, ((int)Essentials.Plaster(c), 3));
            yield return R((int)Essentials.PlasterStair(c), 4, Bench, ((int)Essentials.Plaster(c), 6));
            yield return R((int)Essentials.Carpet(c), 3, Bench, ((int)Essentials.Wool(c), 2));
        }
        // Le premier pigment a d'autres sources : la clarté des fleurs-étoiles.
        yield return R(Items.Pigment, 4, Station.Hand, ((int)Block.FleurEtoile, 1));
    }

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
