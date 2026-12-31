namespace Lumera.Core;

public enum DwarfRole { Mineur, Wagonnier, Forgeron, Porteur, Marchand, Champignonnier, Tavernier }

/// <summary>Ce qu'un Martelin est en train de faire.</summary>
public enum DwarfDeed { Marche, Mine, Forge, Vend, Attend, Charge, Depose, Cultive, Repas, Taverne, Promenade, Dort }

/// <summary>Un habitant de la cité : qui il est, et où sont son poste, son lit et ses places à table.</summary>
public sealed record Citizen(
    int Index, string Name, DwarfRole Role, int Team, int Look, int Member,
    (int X, int Y, int Z) Post, (int X, int Y, int Z) Face, (int X, int Y, int Z) Drop,
    (int X, int Z) Bed, (int X, int Z) Seat, (int X, int Z) Stool, int Line = 0);

/// <summary>Où il est et ce qu'il fait à un instant. Carrying : l'objet qu'il a dans les bras (0 : rien).</summary>
public readonly record struct DwarfState(
    double X, double Y, double Z, float Yaw, DwarfDeed Deed, int Carrying, bool Walking, BlockPos? Bed);

public enum DwarfEventKind { Minerai, Forge, Etal }

/// <summary>Une charge qui arrive quelque part : au chariot, à la forge ou à la boutique.</summary>
public readonly record struct DwarfEvent(double Time, DwarfEventKind Kind, int Citizen, DwarfGoods Goods);

/// <summary>
/// La société des Forgefonds. Tout s'y déduit de la cité et de l'heure : où est chacun, ce qu'il porte,
/// ce que les boutiques ont en réserve. Rien ne tourne en fond : un Martelin qu'on ne voit pas ne coûte rien,
/// et tous les joueurs d'une partie voient la même chose sans rien s'envoyer de plus.
/// </summary>
public sealed class DwarfSociety
{
    /// <summary>La durée d'une journée de Martelin, en secondes.</summary>
    public const double Day = 1200, Speed = 3.2, Shift = Day / 3;
    /// <summary>Le travail, le repas, la taverne, puis le lit : le début de chaque moment dans la journée.</summary>
    public static readonly double[] Starts = [0, 600, 780, 930];
    public const int TeamSize = 29, Teams = 3, Count = TeamSize * Teams;
    /// <summary>Ce qu'on compte comme « livré récemment » pour la réserve des boutiques.</summary>
    public const double StockWindow = 420;
    /// <summary>Ce qu'un porteur apporte à chaque voyage.</summary>
    public const int PerCrate = 3;

    public DwarfCity City { get; }
    public DwarfStreets Streets { get; } = new();
    public IReadOnlyList<Citizen> Citizens { get; }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DwarfCity, DwarfSociety> Known = [];
    public static DwarfSociety Of(DwarfCity city) => Known.GetValue(city, c => new DwarfSociety(c));

    private static readonly string[] Men =
        ["Borin", "Durgan", "Thrain", "Bofur", "Grimm", "Orik", "Kazan", "Dolgrim", "Harbek", "Morgran", "Rurik", "Snorri", "Torvald", "Ulfar", "Vondal", "Brokk", "Eitri", "Fargrim", "Gunnar", "Halvar", "Ingvar", "Kettil", "Lodin", "Nori"];
    private static readonly string[] Women =
        ["Hilda", "Brunna", "Dagna", "Sigrun", "Gerda", "Torunn", "Ylva", "Runa", "Astrid", "Helga", "Mardred", "Vistra", "Kathra", "Audhild", "Ilde", "Liftrasa", "Gunnloda", "Amber", "Bardryn", "Riswynn", "Eldeth", "Falkrunn", "Orla", "Frida"];
    private static readonly string[] Clans =
        ["Barbe-de-Cuivre", "Poing-de-Fer", "Lanterne", "Marteau-Noir", "Fond-de-Puits", "Cuir-Épais", "Roc-Franc", "Braise", "Veine-d'Or", "Pioche-Sûre", "Enclume", "Sel-Gemme"];

    public DwarfSociety(DwarfCity city)
    {
        City = city;
        var mines = Enumerable.Range(1, DwarfPlan.Lines.Length - 1).ToArray();
        var stations = DwarfPlan.Lines.Select(l =>
        {
            var cells = DwarfPlan.Trace(l.Corners, HiddenPlan.Floor);
            var at = cells.Select(c => new BlockPos(c.X, c.Y, c.Z)).ToList();
            return cells[CityCarts.Station(at)];
        }).ToArray();
        var seats = DwarfStreets.Seats(-38, -17, 3).ToArray();
        var stools = DwarfStreets.Seats(16, 32, 4).ToArray();
        const int F = HiddenPlan.Floor;
        var store = (HiddenPlan.ForgeStore.X, DwarfStreets.Walk, HiddenPlan.ForgeStore.Z);
        var list = new List<Citizen>(Count);
        DwarfRole[] roles =
        [
            .. Enumerable.Repeat(DwarfRole.Mineur, 9), .. Enumerable.Repeat(DwarfRole.Wagonnier, 4),
            .. Enumerable.Repeat(DwarfRole.Forgeron, 4), .. Enumerable.Repeat(DwarfRole.Porteur, 3),
            .. Enumerable.Repeat(DwarfRole.Marchand, 6), .. Enumerable.Repeat(DwarfRole.Champignonnier, 2), DwarfRole.Tavernier,
        ];
        var names = new HashSet<string>();
        for (var i = 0; i < Count; i++)
        {
            int team = i / TeamSize, member = i % TeamSize;
            var role = roles[member];
            var nth = roles.Take(member).Count(r => r == role);
            var roll = Noise.Hash(city.Key, i, 0, 77);
            var post = store;
            var face = store;
            var drop = store;
            var look = Martelins.Citizens + (int)(roll % 4);
            var line = 0;
            switch (role)
            {
                case DwarfRole.Mineur:
                    var f = DwarfPlan.Faces[(team * 6 + nth * 2 + team % 2) % DwarfPlan.Faces.Length];
                    post = (f.X + f.Dx * (DwarfPlan.FaceReach - 1), F + f.Up, f.Z + f.Dz * (DwarfPlan.FaceReach - 1));
                    face = (f.X + f.Dx * DwarfPlan.FaceReach, F + f.Up + 1, f.Z + f.Dz * DwarfPlan.FaceReach);
                    drop = (f.X, F + f.Up, f.Z);
                    look = Martelins.Miners + (i % 3);
                    break;
                case DwarfRole.Wagonnier:
                    line = mines[nth];
                    post = stations[line];
                    face = post;
                    look = Martelins.Miners + (i % 3);
                    break;
                case DwarfRole.Forgeron:
                    var (ax, az) = DwarfPlan.Anvils[nth];
                    post = (ax, DwarfStreets.Walk, az + 1);
                    face = (ax, DwarfStreets.Walk, az);
                    look = Martelins.Smiths + (i % 2);
                    break;
                case DwarfRole.Porteur:
                    face = (HiddenPlan.ForgeStore.X, DwarfStreets.Walk, HiddenPlan.ForgeStore.Z + 2);
                    break;
                case DwarfRole.Marchand:
                    // Douze comptoirs pour trois équipes : les huit étals de la place et les quatre boutiques.
                    var counter = (team * 4 + nth) % 12;
                    if (counter < DwarfPlan.Stalls.Length)
                    {
                        var s = DwarfPlan.Stalls[counter];
                        var (dx, dz) = Rails.Step(s.Back);
                        post = (s.X + dx, DwarfStreets.Walk, s.Z + dz);
                        face = (s.X - dx * 2, DwarfStreets.Walk, s.Z - dz * 2);
                        look = Martelins.Merchants + (int)s.Goods - (int)DwarfGoods.Minerais;
                    }
                    else
                    {
                        var (sx, goods) = HiddenPlan.ShopFronts[counter - DwarfPlan.Stalls.Length];
                        post = (sx, DwarfStreets.Walk, 155);
                        face = (sx, DwarfStreets.Walk, 152);
                        look = Martelins.Merchants + (int)goods - (int)DwarfGoods.Minerais;
                    }
                    break;
                case DwarfRole.Champignonnier:
                    post = (-24 + team * 16 + nth * 8, DwarfStreets.Walk, HiddenPlan.FarmLanes[(team + nth) % 3]);
                    face = (post.Item1, DwarfStreets.Walk, post.Item3 + 2);
                    drop = (-72, DwarfStreets.Walk, 115);
                    break;
                case DwarfRole.Tavernier:
                    post = (40, DwarfStreets.Walk, 108 + team * 8);
                    face = (32, DwarfStreets.Walk, 108 + team * 8);
                    look = Martelins.Merchants + 3;
                    break;
            }
            var pool = Creatures.IsDwarfWoman(look) ? Women : Men;
            var k = (int)(Noise.Hash(city.Key, i, 1, 77) % (uint)(pool.Length * Clans.Length));
            string name;
            do name = $"{pool[k % pool.Length]} {Clans[k / pool.Length % Clans.Length]}";
            while (!names.Add(name) && ++k > 0);
            list.Add(new(i, name, role, team, look, member, post, face, drop,
                HiddenPlan.Beds[i], (seats[member * 2 % seats.Length + member * 2 / seats.Length].X, seats[member * 2 % seats.Length + member * 2 / seats.Length].Z),
                (stools[member % stools.Length].X, stools[member % stools.Length].Z), line));
        }
        // Les tables : deux voisins de liste se font face.
        for (var i = 0; i < list.Count; i++) list[i] = list[i] with { Seat = (seats[list[i].Member].X, seats[list[i].Member].Z) };
        Citizens = list;
    }

    // ----- L'emploi du temps -----

    /// <summary>L'heure de l'équipe, dans sa journée (0 à <see cref="Day"/>).</summary>
    public static double Hour(int team, double time) => Mod(time + team * Shift, Day);

    private static double Mod(double a, double m) => a - Math.Floor(a / m) * m;

    /// <summary>Le moment de la journée : 0 travail, 1 repas, 2 taverne, 3 sommeil.</summary>
    public static int Moment(double hour) => hour < Starts[1] ? 0 : hour < Starts[2] ? 1 : hour < Starts[3] ? 2 : 3;

    /// <summary>L'endroit où le mène ce moment de la journée.</summary>
    public (int X, int Y, int Z) Place(Citizen c, int moment, long day)
    {
        const int W = DwarfStreets.Walk;
        switch (moment)
        {
            case 0: return c.Post;
            case 1: return (c.Seat.X, W, c.Seat.Z);
            case 3: return (c.Bed.X, W, c.Bed.Z + 2);
        }
        // Après le repas : deux sur trois vont à la taverne, les autres flânent.
        if (Mod(c.Index + day, 3) != 0) return (c.Stool.X, W, c.Stool.Z);
        (int, int, int)[] strolls =
        [
            (0, W, 10), (-9, W, 50), (9, W, 74), (0, W, -76), (-76, W, 0), (58, W, 152), (74, W, 152), (90, W, 152), (106, W, 152),
        ];
        return strolls[(int)Mod(c.Index / 3 + day * 4, strolls.Length)];
    }

    /// <summary>La part de la journée qui commence : d'où il part, où il va, et quand.</summary>
    private readonly record struct Leg(int Moment, double Start, double End, (int X, int Y, int Z)[] Path, double Arrival);

    private Leg LegAt(Citizen c, double time)
    {
        var local = time + c.Team * Shift;
        var day = (long)Math.Floor(local / Day);
        var hour = local - day * Day;
        var moment = Moment(hour);
        var start = time - hour + Starts[moment];
        var end = time - hour + (moment == 3 ? Day : Starts[moment + 1]);
        var from = moment == 0 ? Place(c, 3, day - 1) : Place(c, moment - 1, day);
        var path = Streets.Route(from, Place(c, moment, day));
        // Chacun se lève à son tour : on ne part pas en file indienne.
        return new(moment, start, end, path, start + c.Index % 9 + (path.Length - 1) / Speed);
    }

    /// <summary>Un aller-retour au travail : ce qu'on fait à un bout, ce qu'on porte, ce qu'on fait à l'autre.</summary>
    private readonly record struct Round((int X, int Y, int Z)[] Way, double Here, double There, double Period, double First,
        DwarfDeed AtHome, DwarfDeed AtOther, int Out, int Back);

    private static int Crate(DwarfGoods goods) => goods switch
    {
        DwarfGoods.Outils => Items.PiochePierre, DwarfGoods.Lampes => (int)Block.LanterneMine,
        DwarfGoods.Vivres => Items.Pain, _ => (int)Block.TasMinerai,
    };

    /// <summary>La durée entre deux arrêts de chariot sur cette voie.</summary>
    public double CartBeat(int line)
    {
        var track = City.Tracks[line];
        return (track.Cells.Count / CityCarts.Speed + CityCarts.Halt) / CityCarts.CountFor(track);
    }

    /// <summary>Les tournées de ce Martelin pendant cette séance de travail ; null s'il reste à son poste.</summary>
    private Round? RoundOf(Citizen c, Leg leg, int trip)
    {
        (int X, int Y, int Z)[] Way((int X, int Y, int Z) to) => Streets.Route(c.Post, to);
        double Travel((int, int, int)[] way) => (way.Length - 1) / Speed;
        switch (c.Role)
        {
            case DwarfRole.Mineur:
            {
                var way = Way(c.Drop);
                return new(way, 30, 3, 33 + 2 * Travel(way), leg.Arrival, DwarfDeed.Mine, DwarfDeed.Depose, (int)Block.TasMinerai, 0);
            }
            case DwarfRole.Forgeron:
            {
                var way = Way((HiddenPlan.ForgeStore.X, DwarfStreets.Walk, HiddenPlan.ForgeStore.Z));
                return new(way, 40, 3, 43 + 2 * Travel(way), leg.Arrival, DwarfDeed.Forge, DwarfDeed.Depose, Items.PiochePierre, 0);
            }
            case DwarfRole.Champignonnier:
            {
                var way = Way(c.Drop);
                return new(way, 25, 3, 28 + 2 * Travel(way), leg.Arrival, DwarfDeed.Cultive, DwarfDeed.Depose, (int)Block.ChampignonPhare, 0);
            }
            case DwarfRole.Wagonnier:
            {
                // Il charge pendant que le chariot est à l'arrêt, puis porte le minerai à la forge.
                var way = Way((HiddenPlan.ForgeStore.X, DwarfStreets.Walk, HiddenPlan.ForgeStore.Z));
                var beat = CartBeat(c.Line);
                var period = Math.Ceiling((9 + 2 * Travel(way)) / beat) * beat;
                // L'heure du premier arrêt après son arrivée.
                var first = Math.Ceiling((leg.Arrival + c.Line * 3.1) / beat) * beat - c.Line * 3.1;
                return new(way, 5, 4, period, first, DwarfDeed.Charge, DwarfDeed.Depose, (int)Block.TasMinerai, 0);
            }
            case DwarfRole.Porteur:
            {
                // Il prend une caisse à la forge et la porte à une boutique, chacune à son tour.
                var goods = (DwarfGoods)(1 + (int)Mod(c.Member + trip, 4));
                var shops = HiddenPlan.ShopFronts.Select(s => (s.X, DwarfStreets.Walk, 152)).ToArray();
                var longest = shops.Max(s => Travel(Way(s)));
                var way = Way(shops[(int)goods - 1]);
                return new(way, 4, 4, 14 + 2 * longest, leg.Arrival, DwarfDeed.Charge, DwarfDeed.Depose, Crate(goods), 0);
            }
            default: return null;
        }
    }

    // ----- Où en est chacun -----

    public DwarfState At(int citizen, double time)
    {
        var c = Citizens[citizen];
        var leg = LegAt(c, time);
        if (time < leg.Arrival)
        {
            var walked = Math.Max(0, (time - leg.Start - c.Index % 9) * Speed);
            // Celui qui va travailler à la forge ou aux caisses ne porte encore rien.
            return Along(leg.Path, walked, 0, walked <= 0 ? Idle(leg.Moment) : DwarfDeed.Marche, walked > 0);
        }
        if (leg.Moment == 0) return Working(c, leg, time);
        var here = leg.Path[^1];
        return leg.Moment switch
        {
            1 => Still(here, Facing(0, c.Seat.Z % 2 == 0 ? 1 : -1, c, true), DwarfDeed.Repas),
            2 when (c.Stool.X, c.Stool.Z) == (here.X, here.Z) => Still(here, Facing(0, 1, c, false), DwarfDeed.Taverne),
            2 => Still(here, Facing(0, -1, c, false), DwarfDeed.Promenade),
            _ => Still(here, 0, DwarfDeed.Dort) with { Bed = new BlockPos(City.X + c.Bed.X, DwarfStreets.Walk, City.Z + c.Bed.Z) },
        };
    }

    /// <summary>Avant de se mettre en route, il finit ce qu'il faisait.</summary>
    private static DwarfDeed Idle(int moment) => moment switch { 1 => DwarfDeed.Attend, 2 => DwarfDeed.Repas, 3 => DwarfDeed.Taverne, _ => DwarfDeed.Attend };

    /// <summary>À table, on se tourne vers la table (au nord ou au sud de sa place).</summary>
    private float Facing(int dx, int dz, Citizen c, bool meal)
    {
        var z = meal ? c.Seat.Z : c.Stool.Z;
        var south = HiddenPlan.TableRows.Contains(z + 1);
        return south ? MathF.PI : 0;
    }

    private DwarfState Still((int X, int Y, int Z) cell, float yaw, DwarfDeed deed, int carrying = 0) =>
        new(City.X + cell.X + 0.5, cell.Y, City.Z + cell.Z + 0.5, yaw, deed, carrying, false, null);

    private DwarfState Along((int X, int Y, int Z)[] path, double walked, int carrying, DwarfDeed deed, bool walking)
    {
        var i = Math.Clamp((int)walked, 0, path.Length - 1);
        var j = Math.Min(i + 1, path.Length - 1);
        var t = i == j ? 0 : walked - i;
        var (a, b) = (path[i], path[j]);
        var (dx, dz) = i == j && i > 0 ? (a.X - path[i - 1].X, a.Z - path[i - 1].Z) : (b.X - a.X, b.Z - a.Z);
        return new(City.X + a.X + (b.X - a.X) * t + 0.5, a.Y + (b.Y - a.Y) * t, City.Z + a.Z + (b.Z - a.Z) * t + 0.5,
            (float)Math.Atan2(-dx, -dz), deed, carrying, walking, null);
    }

    private DwarfState Working(Citizen c, Leg leg, double time)
    {
        var look = (float)Math.Atan2(-(c.Face.X - c.Post.X), -(c.Face.Z - c.Post.Z));
        var idle = c.Role switch
        {
            DwarfRole.Mineur => DwarfDeed.Mine, DwarfRole.Forgeron => DwarfDeed.Forge, DwarfRole.Marchand or DwarfRole.Tavernier => DwarfDeed.Vend,
            DwarfRole.Champignonnier => DwarfDeed.Cultive, _ => DwarfDeed.Attend,
        };
        var trip = TripAt(c, leg, time, out var round, out var t);
        if (trip < 0) return Still(c.Post, look, idle);
        var way = round.Way;
        var walk = (way.Length - 1) / Speed;
        if (t < round.Here) return Still(c.Post, look, round.AtHome);
        t -= round.Here;
        if (t < walk) return Along(way, t * Speed, round.Out, DwarfDeed.Marche, true);
        t -= walk;
        if (t < round.There) return Still(way[^1], Along(way, way.Length, 0, idle, false).Yaw, round.AtOther, round.Out);
        t -= round.There;
        if (t < walk)
        {
            var back = way.Reverse().ToArray();
            return Along(back, t * Speed, round.Back, DwarfDeed.Marche, true);
        }
        return Still(c.Post, look, c.Role is DwarfRole.Mineur or DwarfRole.Forgeron or DwarfRole.Champignonnier ? idle : DwarfDeed.Attend);
    }

    /// <summary>La tournée en cours (-1 : aucune). On n'en entame pas une qu'on ne finirait pas avant la relève.</summary>
    private int TripAt(Citizen c, Leg leg, double time, out Round round, out double into)
    {
        (round, into) = (default, 0);
        if (RoundOf(c, leg, 0) is not { } first || time < first.First) return -1;
        var trip = (int)((time - first.First) / first.Period);
        var start = first.First + trip * first.Period;
        if (start + first.Period > leg.End) return -1;
        round = c.Role == DwarfRole.Porteur ? RoundOf(c, leg, trip)!.Value : first;
        into = time - start;
        return trip;
    }

    // ----- Du front de taille à l'étal -----

    /// <summary>Les charges arrivées entre ces deux instants (le second compris), dans l'ordre.</summary>
    public IEnumerable<DwarfEvent> Events(double from, double to)
    {
        var events = new List<DwarfEvent>();
        foreach (var c in Citizens)
        {
            var kind = c.Role switch
            {
                DwarfRole.Mineur => DwarfEventKind.Minerai, DwarfRole.Wagonnier => DwarfEventKind.Forge,
                DwarfRole.Porteur => DwarfEventKind.Etal, _ => (DwarfEventKind?)null,
            };
            if (kind is not { } k) continue;
            var offset = c.Team * Shift;
            for (var day = (long)Math.Floor((from + offset) / Day) - 1; day * Day - offset <= to; day++)
            {
                var leg = LegAt(c, day * Day - offset + 1);
                var first = RoundOf(c, leg, 0)!.Value;
                for (var trip = 0; first.First + (trip + 1) * first.Period <= leg.End; trip++)
                {
                    var round = c.Role == DwarfRole.Porteur ? RoundOf(c, leg, trip)!.Value : first;
                    var at = first.First + trip * first.Period + round.Here + (round.Way.Length - 1) / Speed;
                    if (at > to) break;
                    if (at > from)
                        events.Add(new(at, k, c.Index, c.Role == DwarfRole.Porteur ? (DwarfGoods)(1 + (int)Mod(c.Member + trip, 4)) : DwarfGoods.Aucun));
                }
            }
        }
        return events.OrderBy(e => e.Time);
    }

    private (long Slot, int[] Stock) _stock = (long.MinValue, []);

    /// <summary>La réserve d'une boutique : ce que les porteurs y ont livré récemment.</summary>
    public int Stock(DwarfGoods goods, double time)
    {
        var slot = (long)Math.Floor(time / 5);
        if (_stock.Slot != slot)
        {
            var stock = new int[5];
            foreach (var e in Events(slot * 5 - StockWindow, slot * 5))
                if (e.Kind == DwarfEventKind.Etal) stock[(int)e.Goods] += PerCrate;
            _stock = (slot, stock);
        }
        return _stock.Stock[(int)goods];
    }

    public static string Trade(Citizen c) => c.Role switch
    {
        DwarfRole.Mineur => Creatures.IsDwarfWoman(c.Look) ? "mineuse" : "mineur",
        DwarfRole.Wagonnier => "aux chariots",
        DwarfRole.Forgeron => Creatures.IsDwarfWoman(c.Look) ? "forgeronne" : "forgeron",
        DwarfRole.Porteur => Creatures.IsDwarfWoman(c.Look) ? "porteuse" : "porteur",
        DwarfRole.Marchand => Martelins.Title(c.Look).ToLowerInvariant(),
        DwarfRole.Champignonnier => "aux champignons",
        _ => "à la taverne",
    };
}
