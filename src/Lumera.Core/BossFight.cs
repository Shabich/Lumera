namespace Lumera.Core;

/// <summary>
/// Un boss : sa façon de se déplacer, à quelle distance il se réveille, jusqu'où il te suit, à quelle
/// hauteur il tourne (s'il vole ou nage), son coup au corps à corps et ce qu'il lance.
/// </summary>
public sealed record Guardian(Motion Way, double Wake, double Leash, double Height, double Circle, Menace Strike, Menace Volley,
    string Behaviour);

/// <summary>Ce que fait un boss à cet instant.</summary>
internal enum BossStep : byte { Unset, Asleep, Approach, Warn, Strike, Volley, Rest }

public sealed partial class Creature
{
    /// <summary>Ce qui lui reste de vie, de 1 à 0 (les invités le reçoivent de l'hôte, pour les boss).</summary>
    public float Vigor { get; set; } = 1;
    internal BossStep Step;
    internal double StepLeft, DenX, DenY, DenZ, AimX, AimY, AimZ;
    internal int Turn, Stage;
}

/// <summary>
/// Les combats de boss. Chaque attaque s'annonce (il se redresse et rugit), frappe ou tire, puis le
/// laisse un moment sans défense. Ils ne cassent aucun bloc.
/// </summary>
public sealed partial class Wildlife
{
    private static Menace Hit(double reach, double damage) => new(40, reach, damage, 0, 0, 0);
    private static Menace Spit(double damage, int color) => new(40, 30, damage, 0, 0, 0) { Tactic = Tactic.Shoot, Shot = color };

    public static readonly IReadOnlyDictionary<Species, Guardian> Bosses = new Dictionary<Species, Guardian>
    {
        [Species.HydreRoseaux] = new(Motion.Walk, 18, 34, 0, 0,
            Hit(6, 4) with { Venom = 3 }, Spit(2.5, 0x80E040) with { Venom = 4 },
            "boss : mord, puis crache du venin ; blessée, elle mord plus vite et se referme lentement"),
        [Species.GuivreCavernes] = new(Motion.Walk, 14, 34, 0, 0,
            Hit(6, 4) with { Push = 8 }, Spit(2.5, 0xB080FF) with { Slow = 0.5 },
            "boss : entend ta pioche de loin ; fonce la gueule ouverte, puis crache des éclats"),
        [Species.HarpieOrage] = new(Motion.Fly, 22, 44, 9, 11,
            Hit(4.5, 3.5) with { Push = 10 }, Spit(2.5, 0x9AE8FF),
            "boss : tourne en lançant la foudre, puis pique et se pose un instant : c'est là qu'il faut frapper"),
        [Species.LeviathanNuages] = new(Motion.Fly, 26, 50, 13, 15,
            Hit(5.5, 4) with { Push = 14 }, Spit(2.5, 0xD0E8FF) with { Push = 6 },
            "boss : lance des orages d'en haut, puis fond sur toi et reste au ras du sol un instant"),
        [Species.Leviathan] = new(Motion.Swim, 34, 56, 0, 13,
            Hit(5.5, 4.5) with { Push = 14, Lift = true }, Spit(2.5, 0x40C8E8) with { Choke = 1.5 },
            "boss : tourne dans les fonds, charge, puis remonte souffler près de la surface"),
        // Les légendaires : on ne les réveille pas en approchant (Wake négatif), seulement d'un coup d'arme.
        [Species.FeeDragonAncestrale] = new(Motion.Fly, -1, 60, 9, 16,
            Hit(13, 4) with { Push = 10 }, Spit(2.5, 0xFF9CE8) with { Slow = 0.6 },
            "légendaire : elle tourne en semant des pétales de lumière, puis fond sur toi et reste au sol"),
        [Species.DrakeAncestral] = new(Motion.Walk, -1, 60, 0, 0,
            Hit(13, 4.5) with { Push = 14 }, Spit(3, 0xFF9030),
            "légendaire : charge à toute allure, puis crache des braises ; de plus en plus vive"),
        [Species.BasilicAncestral] = new(Motion.Walk, -1, 60, 0, 0,
            Hit(13, 5) with { Push = 8, Lift = true }, Spit(2.5, 0x7CF8FF) with { Slow = 0.3 },
            "légendaire : lent et lourd, il soulève tout ce qu'il heurte ; son regard de cristal ralentit"),
        [Species.OrqueAncestrale] = new(Motion.Swim, -1, 60, 0, 18,
            Hit(13, 4.5) with { Push = 14, Lift = true }, Spit(2.5, 0x40E8FF) with { Choke = 1.5 },
            "légendaire : tourne autour de son anneau, charge, puis remonte souffler à la surface"),
    };

    public static bool IsBoss(Species s) => Bosses.ContainsKey(s);

    /// <summary>
    /// De catégorie « boss » : les gardiens d'antre, et le dragon carmin. Lui garde sa vie à lui (il vole,
    /// se pose, accepte un ragoût), mais il a la barre de vie, l'éventail de tirs et la prime d'un boss.
    /// </summary>
    public static bool IsBossRank(Species s) => IsBoss(s) || s == Species.Dragon;

    /// <summary>La phase du combat : 1 au début, 2 sous les deux tiers de sa vie, 3 sous le tiers.</summary>
    public static int BossPhase(float vigor) => vigor > 2f / 3 ? 1 : vigor > 1f / 3 ? 2 : 3;

    /// <summary>Combien de boules il lance à chaque salve (en éventail à la dernière phase).</summary>
    public static int Fan(Creature c) => IsBossRank(c.Species) && BossPhase(c.Vigor) == 3 ? 3 : 1;

    /// <summary>Vrai si ce boss est en combat (éveillé, ou déjà blessé) : sa barre de vie s'affiche.</summary>
    public static bool Fighting(Creature c) => IsBoss(c.Species) && c.Legend == LegendState.Intact && (c.Anim is not Anim.Sommeil || c.Vigor < 1)
        // Le dragon carmin : seulement quand on l'a défié.
        || c.Species == Species.Dragon && (c.Vigor < 1 || c.Anim == Anim.Riposte);

    private readonly Dictionary<Species, long> _slain = [];

    /// <summary>Le boss dont l'antre est proche s'y trouve, sauf s'il a été vaincu il y a peu.</summary>
    private void SummonBosses(World world, Presence near)
    {
        foreach (var lair in world.Generator.Lairs)
        {
            double dx = lair.X - near.X, dz = lair.Z - near.Z;
            // La mer peut être très profonde : on compte alors depuis la surface.
            var level = lair.Boss == Species.Leviathan ? WorldConst.SeaLevel : lair.Ground;
            if (dx * dx + dz * dz > 60 * 60 || Math.Abs(near.Y - level) > 60) continue;
            if (_slain.TryGetValue(lair.Boss, out var since) && _clock() - since < ReturnMs) continue;
            if (_creatures.Any(c => c.Species == lair.Boss && c.FarmId is null)) continue;
            double x = lair.X + 0.5, z = lair.Z + 0.5;
            if (world.Peek(Cell(x, lair.Ground, z)) is null) continue;
            var way = Bosses[lair.Boss].Way;
            var ground = world.Generator.HeightAt(lair.X, lair.Z);
            double y;
            if (way == Motion.Swim) y = ground + 5;
            else
            {
                // Sur son aire ; si quelqu'un y a bâti, il se tient par-dessus.
                var at = Math.Max(ground, WorldConst.SeaLevel - 1) + 1;
                var tries = 0;
                while (tries++ < 40 && !Free(world, lair.X, at, lair.Z) && !Blocks.IsWater(world.Peek(Cell(x, at, z)))) at++;
                if (tries > 40) continue;
                y = at;
            }
            var boss = Add(lair.Boss, x, y, z);
            (boss.DenX, boss.DenY, boss.DenZ) = (x, y, z);
            boss.Step = BossStep.Asleep;
            boss.Anim = Anim.Sommeil;
        }
    }

    private void Guard(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        var boss = Bosses[c.Species];
        if (c.Step == BossStep.Unset)
            (c.DenX, c.DenY, c.DenZ, c.Step) = (c.X, c.Y, c.Z, BossStep.Asleep);
        c.Reeling = 0;
        c.Dozing = 0;
        var model = Creatures.Get(c.Species);
        var phase = BossPhase(c.Vigor);
        var haste = 1 + (phase - 1) * 0.3;

        static double Flat(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        var creative = world.Generator.Options.Mode == GameMode.Creatif;
        Presence? found = null;
        foreach (var p in players)
            if (!creative && Flat(p.X, p.Z, c.DenX, c.DenZ) <= boss.Leash && Math.Abs(p.Y - (boss.Way == Motion.Swim ? WorldConst.SeaLevel : c.DenY)) < 40 &&
                (found is not { } best || Distance2(c, p) < Distance2(c, best)))
                found = p;

        // Personne : il rentre chez lui, se rendort et guérit.
        if (found is not { } prey)
        {
            if (Flat(c.X, c.Z, c.DenX, c.DenZ) > 1.5 || Math.Abs(c.Y - c.DenY) > 2)
            {
                Go(c.DenX, c.DenY, c.DenZ, model.Walk);
                c.Anim = Moving();
            }
            else (c.Anim, c.Step) = (Anim.Sommeil, BossStep.Asleep);
            (c.Wounds, c.Vigor, c.Stage) = (0, 1, 0);
            return;
        }

        var flat = Flat(c.X, c.Z, prey.X, prey.Z);
        var towards = (float)Math.Atan2(-(prey.X - c.X), -(prey.Z - c.Z));
        if (c.Step == BossStep.Asleep)
        {
            var wake = boss.Wake;
            // La guivre n'a pas d'yeux : c'est la pioche qu'elle entend.
            if (c.Species == Species.GuivreCavernes && prey.Held is >= Items.PiocheBois and <= Items.PiocheLunargent) wake *= 2;
            if (Flat(prey.X, prey.Z, c.DenX, c.DenZ) > wake && c.Vigor >= 1)
            {
                c.Anim = Anim.Sommeil;
                return;
            }
            c.Yaw = towards;
            (c.Stage, c.Turn) = (1, 0);
            Begin(BossStep.Warn, 1.8);
        }
        // Une nouvelle phase : il rugit avant de repartir.
        else if (phase > c.Stage)
        {
            c.Stage = phase;
            Begin(BossStep.Warn, 1.6);
        }
        // L'hydre blessée se referme : un demi-coup par seconde à la dernière phase.
        if (c.Species == Species.HydreRoseaux && phase == 3 && (c.Spent += dt) >= 1 && c.Wounds > 0)
        {
            c.Spent = 0;
            c.Wounds--;
            c.Vigor = 1 - c.Wounds / (2f * Health(c.Species));
        }

        c.StepLeft -= dt;
        switch (c.Step)
        {
            case BossStep.Approach:
                c.Yaw = towards;
                if (boss.Way == Motion.Walk)
                {
                    if (flat > boss.Strike.Reach - 1) Go(prey.X, prey.Y, prey.Z, model.Run * 0.55 * haste);
                    c.Anim = flat > boss.Strike.Reach - 1 ? Anim.Marche : Anim.Repos;
                    if (c.StepLeft <= 0 || flat <= boss.Strike.Reach - 0.5) Begin(BossStep.Warn, 1.1 / haste);
                }
                else
                {
                    // Il tourne autour de son antre, à sa hauteur.
                    var angle = Math.Atan2(c.Z - c.DenZ, c.X - c.DenX) + 0.6;
                    var high = boss.Way == Motion.Fly ? c.DenY + boss.Height
                        : Math.Clamp(prey.Y - 1, c.DenY, WorldConst.SeaLevel - 2);
                    Go(c.DenX + Math.Cos(angle) * boss.Circle, high, c.DenZ + Math.Sin(angle) * boss.Circle, model.Run * 0.6 * haste);
                    c.Anim = Moving();
                    if (c.StepLeft <= 0) Begin(BossStep.Warn, 1.1 / haste);
                }
                break;
            case BossStep.Warn:
                c.Anim = Anim.Curieux;
                c.Yaw = towards;
                if (c.StepLeft > 0) break;
                // Il tire un tour sur deux dès la deuxième phase ; les volants aussi à la première.
                var shoots = (phase > 1 || boss.Way != Motion.Walk) && c.Turn % 2 == 0;
                // Un marcheur trop loin ne frappe pas dans le vide : il tire ou se rapproche.
                if (boss.Way == Motion.Walk && flat > 12) shoots = true;
                c.Turn++;
                (c.AimX, c.AimY, c.AimZ) = (prey.X, prey.Y, prey.Z);
                if (shoots) Begin(BossStep.Volley, phase == 3 ? 3.2 : 2.4);
                else Begin(BossStep.Strike, boss.Way == Motion.Walk ? 1.1 : 2.6);
                break;
            case BossStep.Strike:
                // La cible est fixée au rugissement : un pas de côté suffit à l'éviter.
                c.Anim = Anim.Fuite;
                var left = Flat(c.X, c.Z, c.AimX, c.AimZ);
                // Il s'arrête à portée de gueule, sans se poser sur sa cible.
                if (left > boss.Strike.Reach * 0.6 || Math.Abs(c.Y - c.AimY) > 1.5)
                {
                    if (left > 0.1) c.Yaw = (float)Math.Atan2(-(c.AimX - c.X), -(c.AimZ - c.Z));
                    Go(c.AimX, c.AimY, c.AimZ, (boss.Way == Motion.Walk ? model.Run * 1.2 : model.Run * 1.5) * haste);
                }
                if (c.StepLeft <= 0) Begin(BossStep.Rest, boss.Way == Motion.Walk ? 2.8 / haste : 4.5 / haste);
                break;
            case BossStep.Volley:
                c.Anim = Anim.Riposte;
                c.Yaw = towards;
                if (c.StepLeft <= 0) Begin(BossStep.Rest, 1.8 / haste);
                break;
            default:
                // Sans défense : le moment de frapper. Le léviathan monte alors souffler à la surface.
                c.Anim = Anim.Repos;
                if (boss.Way == Motion.Swim) Go(c.X, WorldConst.SeaLevel - 2, c.Z, 4);
                if (c.StepLeft <= 0) Begin(BossStep.Approach, (boss.Way == Motion.Walk ? 4 : 5) / haste);
                break;
        }

        Anim Moving() => boss.Way == Motion.Fly ? Anim.Vol : Anim.Marche;

        void Begin(BossStep step, double seconds)
        {
            (c.Step, c.StepLeft) = (step, seconds);
            if (step == BossStep.Warn) c.Anim = Anim.Curieux;
        }

        // Un pas vers un point, sans entrer dans la roche (ni sortir de l'eau pour le léviathan).
        void Go(double x, double y, double z, double speed)
        {
            double dx = x - c.X, dz = z - c.Z, far = Math.Sqrt(dx * dx + dz * dz), most = speed * dt;
            var part = far <= most || far < 1e-6 ? 1 : most / far;
            double nx = c.X + dx * part, nz = c.Z + dz * part;
            if (boss.Way == Motion.Walk)
            {
                // Une marche à la fois vers le haut, trois vers le bas ; l'eau peu profonde se traverse.
                var feet = (int)Math.Floor(c.Y + 0.01);
                for (var at = feet + 1; at >= feet - 3; at--)
                {
                    if (world.Peek(Cell(nx, at, nz)) is not { } here || world.Peek(Cell(nx, at - 1, nz)) is not { } below) return;
                    if (Blocks.IsSolid(here) || !Blocks.IsSolid(below) && !Blocks.IsWater(below)) continue;
                    (c.X, c.Y, c.Z) = (nx, at > feet ? at : c.Y, nz);
                    return;
                }
                return;
            }
            var ny = c.Y + Math.Clamp(y - c.Y, -most, most);
            bool Open(double px, double py, double pz) => boss.Way == Motion.Swim
                ? Water(world, px, py, pz)
                : world.Peek(Cell(px, py, pz)) is { } b && !Blocks.IsSolid(b);
            if (Open(nx, ny, nz)) (c.X, c.Y, c.Z) = (nx, ny, nz);
            // Bloqué devant : il monte par-dessus.
            else if (Open(c.X, c.Y + most, c.Z)) c.Y += most;
        }
    }
}
