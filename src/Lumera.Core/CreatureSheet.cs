using System.Globalization;

namespace Lumera.Core;

/// <summary>La fiche d'une créature, comme la galerie et le bestiaire la montrent.</summary>
public sealed record CreatureSheet(int Health, double Damage, float Walk, float Run, string Where, string When, string Behaviour, string Loot)
{
    /// <summary>Les gardiens de boss : modélisés, mais leur combat n'est pas encore dans le monde.</summary>
    public static readonly IReadOnlyList<Species> Legendaries =
        [];

    /// <summary>Le Veilleur, c'est le joueur (et ses amis) : il n'apparaît pas seul.</summary>
    public static bool IsWild(Species s) => s != Species.Veilleur && !Legendaries.Contains(s);

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static CreatureSheet Of(Species s)
    {
        var model = Creatures.Get(s);
        var menace = Wildlife.Monsters.GetValueOrDefault(s) ?? Wildlife.Ripostes.GetValueOrDefault(s) ?? Wildlife.Bosses.GetValueOrDefault(s)?.Strike;
        var loot = string.Join(", ", Wildlife.Table(s).Select(l =>
            $"{Items.Get(l.Item).Name} ×{(l.Min == l.Max ? $"{l.Max}" : $"{l.Min}-{l.Max}")} ({(l.Chance >= 1 ? "toujours" : $"{Math.Round(l.Chance * 100)} %")})"));
        return new(Wildlife.Health(s), Legendaries.Contains(s) ? 0 : menace?.Damage ?? 0, model.Walk, model.Run,
            Place(s), Moment(s), Manner(s), loot);
    }

    /// <summary>Les lignes de la fiche, prêtes à afficher.</summary>
    public IReadOnlyList<string> Lines() =>
    [
        $"Vie : {Health}",
        Damage > 0 ? $"Dégâts : {Damage.ToString("0.#", French)} par seconde" : "Dégâts : aucun",
        Run > 0 ? $"Vitesse : {Walk.ToString("0.#", French)} au pas, {Run.ToString("0.#", French)} en courant (blocs par seconde)"
            : "Vitesse : immobile",
        $"Lieu : {Where}",
        $"Moment : {When}",
        $"Comportement : {Behaviour}",
        $"Butin : {Loot}",
    ];

    private static string Zone(SeaZone zone) => zone switch
    {
        SeaZone.Corail => "récifs de corail", SeaZone.Varech => "forêts de varech", SeaZone.Coquilles => "champs de coquilles",
        SeaZone.Jardins => "jardins des fonds", _ => "fosses",
    };

    private static string Place(Species s)
    {
        if (Legendaries.Contains(s)) return "pas encore dans le monde (boss)";
        if (Wildlife.Homes.TryGetValue(s, out var home))
        {
            var land = home.Land switch
            {
                Land.Meadow => "prés", Land.Jungle => "jungle", Land.Canyon => "canyons d'ambre", Land.Mist => "pics de brume",
                Land.Lake => "lacs", Land.Sea => "mer", Land.Sky => "ciel", Land.Cave => "grottes",
                _ => "grands fonds : " + string.Join(", ", Wildlife.ZonesOf(s).Select(Zone)),
            };
            if (s == Species.Scaphandrier) land = "grands fonds, près des épaves";
            return home.Rare ? land + " (rare)" : land;
        }
        return s switch
        {
            Species.FeeDragonAncestrale => "son antre : le jardin de cristal, très loin (voir la carte)",
            Species.DrakeAncestral => "son antre : le cirque de basalte, très loin (voir la carte)",
            Species.BasilicAncestral => "son antre : la cour des statues, très loin (voir la carte)",
            Species.OrqueAncestrale => "son antre : l'anneau des marées, en pleine mer (voir la carte)",
            Species.HydreRoseaux => "son antre : le marais de l'hydre, dans un lac (voir la carte)",
            Species.GuivreCavernes => "son antre : la fosse de la guivre (voir la carte)",
            Species.HarpieOrage => "son antre : l'aire d'orage (voir la carte)",
            Species.LeviathanNuages => "au-dessus de l'autel des nuées (voir la carte)",
            Species.Leviathan => "son antre : le cercle englouti, au fond de la mer (voir la carte)",
            Species.Veilleur => "c'est toi, et tes amis",
            Species.GolemMontagne => "grands prés dégagés (très rare) ; on le voit de loin",
            Species.CerfLanterne or Species.Pelotin => "prés",
            Species.FeeDragon => "prés, jungle et pics (rare) ; la flûte à dragon l'appelle",
            Species.Drake => "prés, jungle et pics (rare)",
            Species.Balancin => "mousse de la jungle",
            Species.Fouisseur => "sable des canyons",
            Species.Rodeur => "sous terre ; en surface la nuit",
            Species.Kitsa => "villages dans les arbres, navires marchands",
            Species.Neli => "villages lacustres, bateaux de pêche",
            Species.Orune => "villages des vallées",
            Species.Airan => "villages du ciel",
            Species.Martelin => "les Forgefonds, la cité sous la terre",
            Species.Orque => "au large",
            Species.Basilic => "canyons d'ambre",
            Species.Cabri => "herbe des pics de brume",
            Species.Dragon => "ciel des pics de brume (très rare)",
            Species.Carpe => "lacs, en banc",
            Species.Meduse => "en l'air, au-dessus des prés, de la jungle et de l'eau",
            Species.Tortue => "prés (rare)",
            Species.Golem => "jungle (rare)",
            Species.Baleine => "très haut dans le ciel (rare)",
            Species.Colosse => "grandes salles sous terre (rare)",
            Species.Etincelle or Species.Hippocampe => "mer",
            Species.Aiguillette or Species.Requin => "mer profonde",
            Species.Crabe => "fond de la mer et des lacs",
            Species.Plumet => "haut dans le ciel, près des îles",
            Species.Ecumeur or Species.CapitaineEcumeur => "navires pirates, loin du départ",
            _ => "en surface, loin des lampes",
        };
    }

    private static string Moment(Species s)
    {
        if (Legendaries.Contains(s)) return "—";
        if (Wildlife.IsShadow(s) && s is not (Species.Rodeur or Species.Colosse)) return "la nuit seulement";
        if (s == Species.FeuFollet) return "jour et nuit dans les grottes, la nuit dans les prés";
        return Wildlife.Monsters.GetValueOrDefault(s) is { NightOnly: true } ? "jour et nuit, ne chasse que la nuit" : "jour et nuit";
    }

    private static string Manner(Species s)
    {
        if (Legendaries.Contains(s)) return "gardien, son combat viendra";
        if (Wildlife.Bosses.TryGetValue(s, out var guardian)) return guardian.Behaviour;
        if (s == Species.GolemMontagne) return "paisible, marche très lentement ; on grimpe sur son dos par la traîne de roches";
        if (s == Species.Dragon)
            return "boss : paisible tant qu'on le laisse ; défié, il souffle le feu de loin (trois boules sous le tiers de sa vie) ; " +
                $"posé, offre {Items.Get(Items.Ecaille).Name} contre {Items.Get(Items.Ragout).Name}";
        var monster = Wildlife.Monsters.GetValueOrDefault(s);
        var back = Wildlife.Ripostes.GetValueOrDefault(s);
        var text = monster is not null ? "attaque " + Attack(monster)
            : back is not null ? "paisible, mais se défend " + Attack(back)
            : s == Species.Martelin ? "habitant : mine, forge, marchande ; on ne peut pas le frapper"
            : s is Species.Kitsa or Species.Neli or Species.Orune or Species.Airan ? "habitant, propose des échanges"
            : "paisible, s'enfuit si on la frappe";
        if (CompanionData.IsMount(s)) text += $" ; monture (aime : {Items.Get(CompanionData.FavoriteFood(s)).Name})";
        if (Wildlife.Gifts.TryGetValue(s, out var gift))
            text += $" ; offre {Items.Get(gift.Item).Name}" + (gift.Want == 0 ? " à la main vide" : $" contre {Items.Get(gift.Want).Name}");
        return text;
    }

    private static string Attack(Menace m)
    {
        var parts = new List<string>
        {
            m.Tactic switch
            {
                Tactic.Shoot => "en tirant de loin", Tactic.Charge => "en chargeant", Tactic.Jerk => "par à-coups",
                Tactic.HitAndRun => "en piquant puis repartant", Tactic.Leap => "en bondissant", _ => "au contact",
            },
        };
        if (m.Slow < 1) parts.Add("ralentit");
        if (m.Venom > 0) parts.Add("venin");
        if (m.Hunger > 0) parts.Add("affame");
        if (m.Choke > 0) parts.Add("coupe le souffle");
        if (m.Push > 0) parts.Add("repousse");
        if (m.Push < 0) parts.Add("aspire");
        if (m.Lift) parts.Add("soulève");
        if (m.Steals) parts.Add("vole dans le sac");
        if (m.Armored) parts.Add("cuirassé");
        return string.Join(", ", parts);
    }
}
