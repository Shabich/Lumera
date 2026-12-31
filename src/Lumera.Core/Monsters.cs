namespace Lumera.Core;

/// <summary>
/// Un monstre : à quelle distance il te repère, sa portée, ses dégâts par seconde, combien de coups
/// il encaisse, ce qu'il laisse, et s'il ne chasse que la nuit.
/// </summary>
public sealed record Menace(double Sight, double Reach, double Damage, int Health, int Drop, int Count, bool NightOnly = false)
{
    public Tactic Tactic { get; init; }
    /// <summary>Part de sa vitesse de course quand il approche.</summary>
    public double Pace { get; init; } = 0.75;
    /// <summary>Ta vitesse tant qu'il te tient (1 : normale, 0 : cloué sur place).</summary>
    public double Slow { get; init; } = 1;
    /// <summary>Secondes de venin après le dernier contact.</summary>
    public double Venom { get; init; }
    /// <summary>Points de faim creusés par seconde.</summary>
    public double Hunger { get; init; }
    /// <summary>Souffle coupé par seconde.</summary>
    public double Choke { get; init; }
    /// <summary>Blocs par seconde : positif il repousse, négatif il aspire.</summary>
    public double Push { get; init; }
    /// <summary>Soulève du sol.</summary>
    public bool Lift { get; init; }
    /// <summary>Cuirassé : à mains nues, les coups comptent moitié.</summary>
    public bool Armored { get; init; }
    /// <summary>Il chaparde dans le sac à chaque assaut réussi.</summary>
    public bool Steals { get; init; }
    /// <summary>Couleur de ce qu'il lance (pour les tireurs).</summary>
    public int Shot { get; init; } = 0x9B6CFF;
}

/// <summary>
/// La façon de chasser : au contact, tirer de loin, charger, avancer par à-coups,
/// piquer puis repartir, ou bondir.
/// </summary>
public enum Tactic { Contact, Shoot, Charge, Jerk, HitAndRun, Leap }

/// <summary>Les créatures qui attaquent. Toutes les autres sont pacifiques.</summary>
public sealed partial class Wildlife
{
    public static readonly IReadOnlyDictionary<Species, Menace> Monsters = new Dictionary<Species, Menace>
    {
        // Pour les tireurs, la portée est la distance du tir.
        [Species.Rodeur] = new(16, 1.4, 2.5, 10, (int)Block.Cristal, 1) { Tactic = Tactic.Leap, Pace = 0.45 },
        // Les écumeurs, sur leurs navires : le sabreur pille, le capitaine tire de loin.
        [Species.Ecumeur] = new(18, 1.8, 2.5, 12, (int)Block.Cristal, 1) { Pace = 0.6, Steals = true },
        [Species.CapitaineEcumeur] = new(22, 14, 2, 32, (int)Block.Cristal, 6) { Tactic = Tactic.Shoot, Shot = 0x9040E0 },
        // Les cauchemars de la nuit.
        [Species.Songecreux] = new(18, 2.6, 3.5, 28, (int)Block.Cristal, 4) { Pace = 0.4, Slow = 0.45 },
        [Species.Chuchoteur] = new(20, 9, 0.8, 7, (int)Block.Cristal, 1) { Tactic = Tactic.Shoot, Shot = 0xC8C0F0, Hunger = 0.6 },
        [Species.Pantin] = new(16, 1.5, 2.5, 12, Items.Baton, 3) { Tactic = Tactic.Jerk },
        [Species.MangeReves] = new(14, 5, 2.5, 20, Items.Duvet, 3) { Pace = 0.5, Push = -2.2, Armored = true },
        [Species.BrameNuit] = new(20, 2.2, 5, 24, (int)Block.Lunargent, 1) { Tactic = Tactic.Charge, Push = 9 },
        [Species.MainRampante] = new(14, 1.2, 1, 4, (int)Block.Cristal, 1) { Pace = 1.2, Slow = 0.7 },
        [Species.Colosse] = new(16, 3, 5, 45, (int)Block.Cristal, 6) { Pace = 0.45, Push = 7, Armored = true },
        // Grottes.
        [Species.ChauveSouris] = new(12, 1.3, 1.5, 4, Items.Duvet, 1) { Tactic = Tactic.HitAndRun, Pace = 1.1 },
        [Species.AraigneeTisseuse] = new(13, 7, 0.7, 10, Items.Duvet, 2) { Tactic = Tactic.Shoot, Shot = 0xF4F4F4, Slow = 0.3 },
        // Canyons.
        [Species.ScorpionAmbre] = new(12, 1.6, 1.2, 12, (int)Block.AmbreBraise, 1) { Venom = 4, Armored = true },
        [Species.VerSables] = new(9, 2, 3, 20, (int)Block.AmbreBraise, 2) { Lift = true },
        // Chasseurs de nuit.
        [Species.LoupGivre] = new(16, 1.6, 2, 16, (int)Block.Cristal, 1, NightOnly: true) { Pace = 1, Slow = 0.6 },
        [Species.PanthereLiane] = new(16, 1.7, 2.8, 20, Items.Duvet, 2, NightOnly: true) { Tactic = Tactic.Leap },
        // Ne s'en prend qu'à qui vient trop près.
        [Species.GorilleMousse] = new(9, 8, 1.6, 40, (int)Block.Lunargent, 2) { Tactic = Tactic.Shoot, Shot = 0x8A8A80, Push = 3 },
        [Species.HomardForteresse] = new(5, 2, 2, 40, (int)Block.Coquillage, 3) { Slow = 0, Armored = true },
        // La mer : seulement si tu es dans l'eau.
        [Species.MureneRuban] = new(11, 1.6, 3, 12, Items.Poisson, 1) { Tactic = Tactic.HitAndRun },
        [Species.PoissonAbysses] = new(12, 7, 0.5, 8, (int)Block.Lunargent, 1) { Tactic = Tactic.Shoot, Shot = 0x4AA8FF, Choke = 1.2 },
        // Les abysses.
        [Species.OursinAstre] = new(9, 6, 1.2, 12, Abysses.Epine, 3) { Tactic = Tactic.Shoot, Shot = 0xF060C0, Armored = true },
        [Species.CalmarEncre] = new(13, 8, 1.0, 18, Abysses.Encre, 3) { Tactic = Tactic.Shoot, Shot = 0x180C28, Slow = 0.55 },
        [Species.AnguilleFoudre] = new(12, 1.8, 3.0, 14, Items.Ecailles, 3) { Tactic = Tactic.Charge, Push = 7, Slow = 0.6 },
        [Species.Scaphandrier] = new(11, 1.9, 3.2, 30, (int)Block.Lunargent, 2) { Pace = 0.6, Push = 4, Armored = true },
        [Species.VerCheminee] = new(9, 8, 1.6, 16, Abysses.Coeur, 1) { Tactic = Tactic.Shoot, Shot = 0xFF8828 },
        [Species.BaudroieLanterne] = new(11, 2.0, 3.4, 24, (int)Block.Lunargent, 2) { Tactic = Tactic.Leap, Pace = 0.5 },
        [Species.ChapeletGouffres] = new(8, 2.4, 0.8, 16, Abysses.Encre, 2) { Venom = 4, Pace = 0.5 },
        // Le bénitier ne bouge pas : il pince qui le touche.
        [Species.Benitier] = new(2.6, 1.7, 2.5, 28, Abysses.Perle, 2) { Slow = 0.25, Armored = true },
    };

    /// <summary>Ceux qui sortent à la nuit tombée, partout en surface.</summary>
    private static readonly Species[] Nightly =
    [
        Species.Rodeur, Species.Songecreux, Species.Chuchoteur, Species.Pantin, Species.MangeReves, Species.BrameNuit,
        Species.MainRampante,
    ];
    public const int NightmaresPerPlayer = 3;
    private readonly HashSet<int> _nightmares = [];

    /// <summary>En survie, la nuit amène des cauchemars loin des lumières ; l'aube les emporte.</summary>
    private void Haunt(World world, IReadOnlyList<Presence> players, bool night)
    {
        var options = world.Generator.Options;
        if (!night || options.Mode == GameMode.Creatif)
        {
            if (_nightmares.Count == 0) return;
            _creatures.RemoveAll(c => _nightmares.Contains(c.Id));
            _nightmares.Clear();
            return;
        }
        _nightmares.IntersectWith(_creatures.Select(c => c.Id));
        if (!options.Shadows || options.Creatures == Amount.Aucun) return;
        foreach (var p in players)
        {
            if (IsDeep(world, p) || _creatures.Count(c => _nightmares.Contains(c.Id) && Distance2(c, p) < 40 * 40) >= options.Crowd(NightmaresPerPlayer))
                continue;
            var angle = random.NextDouble() * Math.Tau;
            var distance = 11 + random.NextDouble() * 4;
            double x = p.X + Math.Cos(angle) * distance, z = p.Z + Math.Sin(angle) * distance;
            int bx = (int)Math.Floor(x), bz = (int)Math.Floor(z), y = world.Generator.HeightAt(bx, bz) + 1;
            if (world.Peek(new BlockPos(bx, y - 1, bz)) is not { } floor || !Blocks.IsSolid(floor) || !Free(world, bx, y, bz) ||
                NearLamp(world, x, y, z) || NearLamp(world, p.X, p.Y, p.Z))
                continue;
            var kind = Nightly[random.Next(Nightly.Length)];
            // Les mains courent en bande.
            for (var i = kind == Species.MainRampante ? 3 : 1; i > 0; i--)
                _nightmares.Add(Add(kind, bx + 0.5 + (i - 1) * 0.7, y, bz + 0.5).Id);
        }
    }

    /// <summary>Une lampe posée par quelqu'un à moins de six blocs ; la flore qui luit ne protège pas.</summary>
    public static bool NearLamp(World world, double x, double y, double z)
    {
        var at = Cell(x, y + 0.5, z);
        for (var dy = -3; dy <= 3; dy++)
        for (var dz = -6; dz <= 6; dz++)
        for (var dx = -6; dx <= 6; dx++)
            if (world.Peek(at.Offset(dx, dy, dz)) is { } b &&
                (b == Block.Lanterne || Blocks.IsFurnace(b) || Blocks.Get(b).Lamp))
                return true;
        return false;
    }

    /// <summary>Les rôdeurs, le colosse et les cauchemars : ils traquent, et le basilic les change en pierre.</summary>
    public static bool IsShadow(Species s) => s is Species.Colosse || Nightly.Contains(s);

    public static bool IsMonster(Species s) => Monsters.ContainsKey(s);

    /// <summary>Un coup donné avec l'objet tenu : un nombre négatif à part des autres gestes.</summary>
    /// <summary>Un coup, avec l'objet tenu et le niveau de « Butin généreux » de l'arme.</summary>
    public static int Strike(int held, int looting = 0) => -1000 - held - looting * LootingStep;

    private const int LootingStep = 100_000;

    /// <summary>Un habitant vaincu ne revient qu'après un long moment (rien n'est enregistré).</summary>
    public const long ReturnMs = 30 * 60_000;
    private static string BossName(Species s) => $"boss {s}";
    private static string NestName(Ship? ship, Nest nest) => $"nid {ship?.X},{ship?.Z} {nest.X},{nest.Y},{nest.Z}";
    private static string ShipName(Ship ship) => $"navire {ship.X},{ship.Z}";

    private bool Mourned(Ship? ship, Nest nest) => _graves.Since(NestName(ship, nest)) is { } since && _clock() - since < ReturnMs;

    private Interaction Fight(Creature c, int blow, Presence? by)
    {
        var (looting, held) = (Math.Min(Enchants.MaxLevel, blow / LootingStep), blow % LootingStep);
        var name = Creatures.Get(c.Species).Name;
        if (!CanBeStruck(c)) return new(false, 0, 0, $"{name} accompagne quelqu'un.");
        var armored = Monsters.TryGetValue(c.Species, out var menace) ? menace.Armored : Ripostes.TryGetValue(c.Species, out var back) && back.Armored;
        var arm = Arms.Of(held);
        var halves = Arms.Halves(held, armored);
        if (arm?.Kind == ArmKind.Dagger && by is { } from && Arms.Behind(c, from.X, from.Z)) halves *= 3;
        // Les autres touchés sont choisis avant que le recul ne déplace la cible.
        var others = arm is { Kind: ArmKind.Maul or ArmKind.Scythe } ? Around(c, arm, by) : [];
        var result = Damage(c, halves, looting, by, arm?.Knock ?? 1);
        foreach (var other in others)
        {
            // By = -1 : celui qui frappe n'a pas encore montré ce coup chez lui.
            var also = Damage(other, arm!.Kind == ArmKind.Maul ? halves / 2 : halves, looting, by is { } b ? b with { Id = -1 } : null, arm.Knock);
            if (also.Loot is { Length: > 0 } loot) result = result with { Loot = [.. result.Loot ?? [], .. loot], Message = also.Message, At = result.At ?? also.At };
        }
        return result;
    }

    /// <summary>Ceux que touchent aussi la masse (autour de la cible) et la faux (devant soi) : les monstres, ou ses semblables.</summary>
    private List<Creature> Around(Creature target, Arm arm, Presence? by) => _creatures
        .Where(o => o != target && CanBeStruck(o) && (IsMonster(o.Species) || o.Species == target.Species) && Math.Abs(o.Y - target.Y) < 2.5 &&
            (arm.Kind == ArmKind.Maul
                ? (o.X - target.X) * (o.X - target.X) + (o.Z - target.Z) * (o.Z - target.Z) < Arms.MaulRadius * Arms.MaulRadius
                : by is { } p && InArc(p, target, o, arm.Reach)))
        .Take(6).ToList();

    private static bool InArc(Presence from, Creature target, Creature other, float reach)
    {
        double ax = target.X - from.X, az = target.Z - from.Z, bx = other.X - from.X, bz = other.Z - from.Z;
        double a = Math.Sqrt(ax * ax + az * az), b = Math.Sqrt(bx * bx + bz * bz);
        // Un arc de 70° de chaque côté de la cible.
        return b <= reach && a > 0.05 && b > 0.05 && (ax * bx + az * bz) / (a * b) > 0.34;
    }

    /// <summary>Inflige des demi-coups : recul, puis mort, fuite ou riposte.</summary>
    private Interaction Damage(Creature c, int halves, int looting, Presence? by, double knock)
    {
        var name = Creatures.Get(c.Species).Name;
        var monster = IsMonster(c.Species);
        // Un coup réveille.
        c.Dozing = 0;
        c.Wounds += halves;
        c.Vigor = Math.Max(0, 1 - c.Wounds / (2f * Health(c.Species)));
        var dies = c.Wounds >= Health(c.Species) * 2;
        // Une légendaire vaincue ne disparaît pas, et rien ne la fait reculer.
        var legend = Creatures.IsLegend(c.Species);
        Struck(c, by, dies && !legend, legend || c.Species == Species.Dragon ? 0 : knock);
        // Les chasseurs de nuit, paisibles de jour, se défendent quand on les frappe.
        if (!dies && Monsters.TryGetValue(c.Species, out var menace) && menace.NightOnly) c.Anger = Grudge;
        if (!dies) return monster ? new(false, 0, 0, $"{name} encaisse le coup.") : Provoke(c);
        return Slay(c, name, looting);
    }

    /// <summary>Née au hasard dans la nature : ni élevée, ni habitante, ni gardienne, ni ombre de la nuit.</summary>
    private static bool IsWildGame(Creature c) =>
        c.FarmId is null && c.Home is null && c.Post is null && c.Aboard is null && !IsBoss(c.Species) && !IsShadow(c.Species) &&
        !IsPirate(c.Species) && !Creatures.IsLegend(c.Species) && c.Species is not (Species.GolemMontagne or Species.Martelin);

    private Interaction Slay(Creature c, string name, int looting)
    {
        if (Creatures.IsLegend(c.Species)) return Fall(c, looting);
        _creatures.Remove(c);
        if (IsBoss(c.Species)) _graves.Bury(BossName(c.Species), _clock());
        // Une bête d'élevage ne revient pas.
        if (c.FarmId is { } id) Farm.Bury(id, _clock());
        if (c.Home is { } nest && !IsPirate(c.Species)) _graves.Bury(NestName(c.Aboard, nest), _clock());
        // Une bête sauvage laisse sa place vide un moment (les ombres, elles, reviennent chaque nuit).
        if (IsWildGame(c)) _graves.Hunt(c.Species, c.AnchorX, c.AnchorZ, _clock());
        // Le dernier écumeur tombé, le navire reste libre.
        if (c.Aboard is { } ship && IsPirate(c.Species) && !_creatures.Any(o => IsPirate(o.Species) && o.Aboard == ship))
            _graves.Bury(ShipName(ship), _clock());
        var loot = Roll(c.Species, random, looting);
        var named = loot.Length == 0 ? "Rien à ramasser."
            : "Butin : " + string.Join(", ", loot.Select(l => $"{l.Count} × {Items.Get(l.Item).Name}")) + ".";
        return new(false, 0, 0, $"{name} est vaincu. {named}") { Loot = loot, At = new((float)c.X, (float)c.Y + 0.4f, (float)c.Z) };
    }

    /// <summary>Vrai si ce monstre atteint quelqu'un qui se trouve là (chacun le calcule chez soi).</summary>
    public static bool Assails(Creature c, double x, double y, double z, out Menace menace)
    {
        var flat = (c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z);
        // Un boss frappe pendant son élan, et de plus haut : il est grand.
        if (Bosses.TryGetValue(c.Species, out var boss))
        {
            menace = boss.Strike;
            return c.Anim == Anim.Fuite && flat < menace.Reach * menace.Reach && Math.Abs(c.Y - y) < 3.5;
        }
        return (c.Anim == Anim.Curieux && Monsters.TryGetValue(c.Species, out menace!) ||
                c.Anim == Anim.Riposte && Ripostes.TryGetValue(c.Species, out menace!) || (menace = null!) is not null) &&
            flat < menace.Reach * menace.Reach && Math.Abs(c.Y - y) < (menace.Tactic == Tactic.Shoot ? 6 : 1.8);
    }

    /// <summary>Les effets d'un monstre sur sa victime, pendant ce temps.</summary>
    public static void Afflict(Creature c, Menace menace, Vitals vitals, PlayerBody body, Func<BlockPos, Block?> blockAt, double dt)
    {
        vitals.Hurt(dt * menace.Damage);
        vitals.Weaken(dt * menace.Hunger, dt * menace.Choke, menace.Venom);
        body.Hamper(menace.Slow);
        double dx = body.X - c.X, dz = body.Z - c.Z, far = Math.Max(0.3, Math.Sqrt(dx * dx + dz * dz));
        if (menace.Push != 0 && (menace.Push > 0 || far > 1.2))
            body.Shove(blockAt, dx / far * menace.Push * dt, dz / far * menace.Push * dt);
        if (menace.Lift) body.Toss(7);
    }

    /// <summary>Un monstre qui a repéré quelqu'un s'approche et attaque ; faux s'il vaque à ses affaires.</summary>
    private bool Stalk(World world, Creature c, Habitat home, IReadOnlyList<Presence> players, bool night, double dt)
    {
        if (!Monsters.TryGetValue(c.Species, out var menace)) return false;
        if (world.Generator.Options.Mode == GameMode.Creatif || menace.NightOnly && !night) return false;
        var prey = players.OrderBy(p => Distance2(c, p)).First();
        var distance = Math.Sqrt(Distance2(c, prey));
        if (distance > menace.Sight) return false;
        // Ce qu'il aime, tenu en main, le calme ; la lumière d'une lanterne tient les monstres à distance.
        if (Gifts.TryGetValue(c.Species, out var gift) && gift.Want != 0 && prey.Held == gift.Want) return false;
        if (home.Land != Land.Cave && NearLamp(world, prey.X, prey.Y, prey.Z)) return false;
        if (CompanionData.IsMount(c.Species) && prey.Held == CompanionData.FavoriteFood(c.Species)) return false;
        var sea = home.Way is Motion.Swim or Motion.Seabed;
        if (sea && !Water(world, prey.X, prey.Y + 0.4, prey.Z)) return false;

        Chase(world, c, menace, home.Way, prey, dt);
        return true;
    }
}
