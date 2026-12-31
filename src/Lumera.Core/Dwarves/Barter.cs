namespace Lumera.Core;

/// <summary>Un article d'un étal : ce qu'on reçoit, et la renommée qu'il faut pour qu'on nous le propose.</summary>
public sealed record Ware(int Item, int Count, int Renown = 0);

public enum Verdict { Conclu, ContreOffre, Refus, Boude }

/// <summary>La réponse du marchand. « Count » : ce qu'il faut payer (conclu) ou ce qu'il propose.</summary>
public readonly record struct Answer(Verdict Verdict, int Count, string Words);

/// <summary>
/// Le marchandage chez les Martelins. Les prix bougent avec l'heure et avec ce qu'on achète ; chaque
/// marchand a son humeur ; la renommée dans la cité ouvre les belles pièces et adoucit les prix.
/// L'échange se fait dans le sac du joueur, d'un seul geste (comme une fabrication) : rien ne se double.
/// </summary>
public sealed class Barter
{
    private static readonly Dictionary<int, double> Values = new()
    {
        [(int)Block.Houille] = 2, [(int)Block.FilonCuivre] = 4, [(int)Block.FilonOr] = 12, [(int)Block.Lunargent] = 10,
        [(int)Block.Cristal] = 14, [(int)Block.Planches] = 0.5, [(int)Block.Tronc] = 2, [(int)Block.Rail] = 1,
        [(int)Block.Butoir] = 3, [(int)Block.LanterneMine] = 4, [(int)Block.CristalLampe] = 10, [(int)Block.Cadran] = 34,
        [Items.Pain] = 5, [Items.ViandeCuite] = 4, [Items.Galette] = 6, [Items.Cuir] = 4, [Items.Plume] = 2, [Items.Duvet] = 3,
        [Items.Ble] = 1.5, [Items.Baie] = 1, [Items.Ragout] = 10, [Items.BiereNoire] = 9, [Items.PiochePierre] = 14,
        [Items.PiocheLunargent] = 44, [Items.PiocheRunique] = 130, [Items.CasqueLanterne] = 70, [Items.Chariot] = 30,
    };

    private static readonly int[] Ores =
        [(int)Block.Houille, (int)Block.FilonCuivre, (int)Block.FilonOr, (int)Block.Lunargent, (int)Block.Cristal];

    /// <summary>Ce qu'un étal propose.</summary>
    public static IReadOnlyList<Ware> Wares(DwarfGoods goods) => goods switch
    {
        DwarfGoods.Minerais =>
        [
            new((int)Block.Houille, 8), new((int)Block.FilonCuivre, 4), new((int)Block.FilonOr, 2),
            new((int)Block.Lunargent, 2), new((int)Block.Cristal, 2),
        ],
        DwarfGoods.Outils =>
        [
            new((int)Block.Rail, 16), new((int)Block.Butoir, 2), new(Items.Chariot, 1), new(Items.PiochePierre, 1),
            new(Items.PiocheLunargent, 1), new(Items.PiocheRunique, 1, 15),
        ],
        DwarfGoods.Lampes =>
        [
            new((int)Block.LanterneMine, 4), new((int)Block.CristalLampe, 2), new((int)Block.Cadran, 1), new(Items.CasqueLanterne, 1, 5),
        ],
        DwarfGoods.Vivres => [new(Items.BiereNoire, 2), new(Items.Ragout, 2), new(Items.Galette, 3), new(Items.Pain, 3)],
        _ => [],
    };

    /// <summary>Avec quoi on peut payer cet article : des minerais ; le négociant, lui, prend aussi vivres et matières.</summary>
    public static IReadOnlyList<int> Payments(DwarfGoods goods, int ware) => (goods switch
    {
        DwarfGoods.Minerais => [Items.Pain, Items.ViandeCuite, Items.Galette, Items.Cuir, Items.Duvet, Items.Plume, (int)Block.Tronc, (int)Block.Planches, .. Ores],
        DwarfGoods.Vivres => [.. Ores, Items.Ble, Items.Baie],
        _ => (IEnumerable<int>)Ores,
    }).Where(p => p != ware).ToList();

    public static readonly (int From, string Name)[] Ranks = [(0, "Étranger"), (5, "Visage connu"), (15, "Ami de la forge"), (30, "Frère d'enclume")];
    public static int Rank(int renown) => Array.FindLastIndex(Ranks, r => renown >= r.From);

    private sealed class Stall
    {
        public double Mood = 60, SulkUntil, Seen;
        public readonly Dictionary<int, double> Demand = [];
    }

    private readonly Dictionary<(int City, DwarfGoods), Stall> _stalls = [];

    private Stall Of(int city, DwarfGoods goods, double time)
    {
        if (!_stalls.TryGetValue((city, goods), out var s)) _stalls[(city, goods)] = s = new Stall { Seen = time };
        // Avec le temps, l'humeur revient et la demande retombe.
        var passed = Math.Max(0, time - s.Seen);
        s.Seen = time;
        s.Mood += (60 - s.Mood) * Math.Min(1, passed / 240);
        foreach (var item in s.Demand.Keys.ToList()) s.Demand[item] *= Math.Exp(-passed / 600);
        return s;
    }

    /// <summary>Le cours du moment : il monte et descend doucement, à sa façon pour chaque article.</summary>
    public static double Course(int item, double time) =>
        1 + 0.14 * Math.Sin(time / 210 + item * 1.7) + 0.06 * Math.Sin(time / 83 + item * 0.9);

    public double Mood(int city, DwarfGoods goods, double time) => Of(city, goods, time).Mood;
    public bool Sulking(int city, DwarfGoods goods, double time) => time < Of(city, goods, time).SulkUntil;

    private double Worth(Stall s, Ware ware, double time) =>
        Values[ware.Item] * ware.Count * Course(ware.Item, time) * (1 + s.Demand.GetValueOrDefault(ware.Item));

    /// <summary>Les achats récents : ils vident la réserve jusqu'aux livraisons suivantes.</summary>
    private readonly List<(int City, DwarfGoods Goods, double Time)> _taken = [];

    /// <summary>Ce qui reste en boutique, quand la cité tient un compte (<paramref name="delivered"/> : ce qui a été livré).</summary>
    public int Left(int city, DwarfGoods goods, int delivered, double time) =>
        Math.Max(0, delivered - _taken.Count(t => t.City == city && t.Goods == goods && time - t.Time is >= 0 and < DwarfSociety.StockWindow));

    /// <summary>Boutique presque vide : le prix monte.</summary>
    public static double Scarcity(int? left) => left is { } n && n < 5 ? 1 + (5 - n) * 0.06 : 1;

    /// <summary>Le prix demandé : ce qu'il faut de cet objet-là pour l'article.</summary>
    public int Asked(int city, DwarfGoods goods, Ware ware, int pay, int renown, double time, int? left = null)
    {
        var s = Of(city, goods, time);
        var margin = 1.35 - 0.05 * Rank(renown) + (s.Mood < 35 ? 0.15 : s.Mood > 80 ? -0.05 : 0);
        return Math.Max(1, (int)Math.Ceiling(Worth(s, ware, time) * margin * Scarcity(left) / (Values[pay] * Course(pay, time)) - 1e-9));
    }

    /// <summary>En dessous, il ne vendra jamais : il y perdrait.</summary>
    private int Floor(Stall s, Ware ware, int pay, double time) =>
        Math.Max(1, (int)Math.Ceiling(Worth(s, ware, time) * 1.03 / (Values[pay] * Course(pay, time)) - 1e-9));

    /// <summary>On propose tant de <paramref name="pay"/> pour cet article.</summary>
    public Answer Offer(int city, DwarfGoods goods, Ware ware, int pay, int count, int renown, double time, int? left = null)
    {
        var s = Of(city, goods, time);
        if (time < s.SulkUntil) return new(Verdict.Boude, 0, "« Reviens quand tu sauras compter. »");
        if (renown < ware.Renown || !Wares(goods).Contains(ware) || !Payments(goods, ware.Item).Contains(pay) || count < 0)
            return new(Verdict.Refus, 0, "« Ça, pas pour toi. Pas encore. »");
        if (left is 0) return new(Verdict.Refus, 0, "« Plus rien en réserve. Attends que les porteurs passent. »");
        var asked = Asked(city, goods, ware, pay, renown, time, left);
        var give = 0.05 + s.Mood / 1000 + 0.04 * Rank(renown);
        var least = Math.Min(asked, Math.Max(Floor(s, ware, pay, time), (int)Math.Ceiling(asked * (1 - give) - 1e-9)));
        if (count >= least)
            return new(Verdict.Conclu, Math.Min(count, asked), count >= asked ? "« Marché conclu ! »" : "« Tope là. Tu sais marchander. »");
        if (count >= asked * 0.6)
        {
            s.Mood -= 7;
            if (s.Mood >= 15)
                return new(Verdict.ContreOffre, Math.Max(least, (asked + count + 1) / 2), "« Hm… coupons la barbe en deux. »");
        }
        else s.Mood -= 18;
        if (s.Mood < 15)
        {
            (s.Mood, s.SulkUntil) = (35, time + 45);
            return new(Verdict.Boude, 0, "« Assez ! Va voir ailleurs si le cuivre pousse sur les arbres. »");
        }
        return new(Verdict.Refus, asked, "« Pour ce prix, je te vends l'ombre du caillou. »");
    }

    /// <summary>L'affaire est faite (le sac a changé) : le marchand est content, l'article renchérit un peu.</summary>
    public void Sold(int city, DwarfGoods goods, Ware ware, double time)
    {
        var s = Of(city, goods, time);
        _taken.Add((city, goods, time));
        _taken.RemoveAll(t => time - t.Time >= DwarfSociety.StockWindow);
        s.Mood = Math.Min(100, s.Mood + 6);
        s.Demand[ware.Item] = Math.Min(0.5, s.Demand.GetValueOrDefault(ware.Item) + 0.07);
    }

    public static string MoodName(double mood) => mood > 80 ? "réjoui" : mood > 55 ? "bien disposé" : mood > 35 ? "bougon" : "fâché";
}
