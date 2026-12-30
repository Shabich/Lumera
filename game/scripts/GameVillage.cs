using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Parler aux habitants des villages et les situer sur la carte.</summary>
public sealed partial class Game
{
    private void Talk(Creature kitsa)
    {
        if (_world.ShipNear(kitsa.X, kitsa.Y, kitsa.Z) is { Kind: not ShipKind.Pirate } ship)
        {
            var (u, v) = ship.PoseAt(_world.SailTime).Local(kitsa.X, kitsa.Z);
            var post = ship.Crew.MinBy(n => (n.X + 0.5 - u) * (n.X + 0.5 - u) + (n.Z + 0.5 - v) * (n.Z + 0.5 - v)).Job;
            var (role, greeting) = ship.Kind == ShipKind.Peche
                ? post == Job.Cuisine ? ("Pêcheur au large", "La mer a été généreuse. Du poisson ?") : ("Ramendeur de filets", "Un filet neuf ? Il m'en reste.")
                : post switch
                {
                    Job.Cuisine => ("Coq du navire", "Monte, monte ! Ça vient des îles."),
                    Job.Tissage => ("Maîtresse voilière", "Toiles, graines, duvet : tout se troque."),
                    _ => ("Capitaine marchand", "J'ai vu des rivages que tu rêves encore."),
                };
            Trade(kitsa, role, greeting, Ship.Offers(ship.Kind, post));
            return;
        }
        var (vx, vz) = ((int)Math.Floor(kitsa.X / 256), (int)Math.Floor(kitsa.Z / 256));
        if (_world.Generator.VillageIn(vx, vz) is not { } village) return;
        var job = village.NestAt(kitsa.X, kitsa.Z).Job;
        var (title, words) = village.People == People.Airan
            ? job switch
            {
                Job.Memoire => ("Cartographe aïrane", "Quelles nouvelles d'en bas ? Moi, je sais où Séïl fait tourner sa voile."),
                Job.Cuisine => ("Éleveur de montures", "Une monture bien nourrie ne te lâche pas. Et Séïl porte ceux qui lui offrent."),
                Job.Tissage => ("Voilière aïrane", "Nos voiles se recousent à la liane."),
                _ => ("Bâtisseur aïran", "De la pierre-plume, et nos tours tiendront une saison de plus."),
            }
            : village.People == People.Orune
            ? job switch
            {
                Job.Cuisine => ("Orune cantinière", "Ici, une assiette se compte par marmites."),
                Job.Tissage => ("Orune jardinier", "Un peu de blé, et je te rends des semis pour un champ."),
                Job.Memoire => ("Ancien orune", "Apporte la montagne. Dorrun dort dans la sienne, sous une colonne d'ambre."),
                _ => ("Orune maçon", "Beaucoup de pierre ! Dorrun, lui, fut taillé d'un seul bloc."),
            }
            : village.People == People.Neli
            ? job switch
            {
                Job.Cuisine => ("Pêcheur nélis", "Belle prise ? Oumé, la Mère des eaux calmes, veille sur nos filets."),
                Job.Tissage => ("Herboriste nélis", "L'herbe-lueur fait un bon baume."),
                Job.Memoire => ("Doyenne nélis", "Nos filets sont usés. Saurais-tu en tresser trois ? Oumé te le rendra."),
                _ => ("Batelier nélis", "Un filet contre deux carpes, ça te va ?"),
            }
            : job switch
            {
                Job.Cuisine => ("Kitsa cuisinière", "Ça mijote ! Qu'apportes-tu ?"),
                Job.Tissage => ("Kitsa tisserande", "Le duvet fait les meilleurs fils."),
                Job.Memoire => ("Kitsa conteuse", "Nos lanternes se sont perdues autour du village. En rapporterais-tu trois ?"),
                _ => ("Kitsa bâtisseur", "Le bois de voûte garde bien la lumière. Yshael en a rempli neuf lanternes."),
            };
        Trade(kitsa, title, words, Village.Offers(job, village.People), village.People);
    }

    private void Trade(Creature who, string title, string words, IReadOnlyList<Recipe> offers, People? people = null)
    {
        _sounds.PlayAt(Sounds.Voice(who.Species), new Vector3((float)who.X, (float)who.Y + 1, (float)who.Z));
        _hud.Announce(words);
        _chest = null;
        _hud.ShowChest(null);
        _hud.ShowOffers($"Échanges · {title}", offers, people);
        // Un service rendu à un habitant : il montre où est le sanctuaire de son peuple.
        _hud.Traded = people is { } folk ? () => TellShrine(folk) : null;
        _hud.TogglePanel();
        Pointer.Mode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Les villages déjà vus : leur centre figure sur la carte explorée.</summary>
    private IEnumerable<MapMark> VillageMarks()
    {
        var (vx, vz) = ((int)Math.Floor(_body.X / 256), (int)Math.Floor(_body.Z / 256));
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            if (_world.Generator.VillageIn(vx + dx, vz + dz) is { } v && _map.ColorAt(v.X, v.Z) != WorldMap.Unknown)
                yield return new($"village:{v.X}:{v.Z}", v.People switch
                {
                    People.Kitsa => "Village des Kitsas",
                    People.Neli => "Village des Nélis",
                    People.Orune => "Village des Orunes",
                    _ => "Village des Airans",
                }, v.X, v.Z, new Color("f2a446"));
    }

    /// <summary>Les navires déjà vus : bleu pour les marchands et les pêcheurs, rouge pour les pirates.</summary>
    private IEnumerable<MapMark> ShipMarks()
    {
        foreach (var s in _world.Generator.ShipsAround(_body.X, _body.Z, 4))
        {
            var pose = s.PoseAt(_world.SailTime);
            if (_map.ColorAt((int)pose.X, (int)pose.Z) != WorldMap.Unknown)
                yield return new($"navire:{s.X}:{s.Z}", s.Kind switch
                {
                    ShipKind.Pirate => "Navire pirate",
                    ShipKind.Marchand => "Navire marchand",
                    _ => "Bateau de pêche",
                }, pose.X, pose.Z, s.Kind == ShipKind.Pirate ? new Color("ff4040") : new Color("6ad0ff"));
        }
    }

    private List<(int X, int Z, bool Nest)> _secrets = [];
    private (int, int) _secretsAt = (int.MinValue, 0);

    /// <summary>Les lieux cachés apparaissent une fois leur terrain vu : violet sous terre, rose pour un nid.</summary>
    private IEnumerable<MapMark> SecretMarks()
    {
        var here = ((int)Math.Floor(_body.X / 96), (int)Math.Floor(_body.Z / 96));
        if (here != _secretsAt)
            (_secretsAt, _secrets) = (here, _world.Generator.SecretsNear(_body.X, _body.Z).ToList());
        foreach (var (x, z, nest) in _secrets)
            if (_map.ColorAt(x, z) != WorldMap.Unknown)
                yield return new($"secret:{x}:{z}", nest ? "Nid caché" : "Lieu souterrain", x, z, nest ? new Color("ff6a9c") : new Color("9b6cff"));
    }

    /// <summary>Test : se place au bord du village le plus proche du départ, ou devant un Kitsa.</summary>
    public void GoToVillage(double distance, People people = People.Kitsa)
    {
        var spawn = _world.Generator.FindSpawn();
        var v = Enumerable.Range(-12, 25).SelectMany(z => Enumerable.Range(-12, 25)
                .Select(x => _world.Generator.VillageIn(x + spawn.X / 256, z + spawn.Z / 256)))
            .Where(v => v?.People == people)
            .MinBy(v => Math.Pow(v!.X - spawn.X, 2) + Math.Pow(v!.Z - spawn.Z, 2))!;
        (_body.X, _body.Y, _body.Z) = (v.X + 0.5, v.Ground + (people == People.Kitsa ? 18 : distance * 0.45), v.Z + distance);
        _body.Flying = true;
    }

    /// <summary>Test : ouvre les échanges d'un habitant.</summary>
    public void TestTalk()
    {
        if (_wildlife.All.FirstOrDefault(c => c.Species is Species.Kitsa or Species.Neli or Species.Orune or Species.Airan) is { } kitsa) Talk(kitsa);
    }
}
