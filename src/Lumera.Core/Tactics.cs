namespace Lumera.Core;

/// <summary>Comment les créatures chassent, et comment les paisibles réagissent quand on les frappe.</summary>
public sealed partial class Wildlife
{
    /// <summary>Les paisibles qui se défendent. Toutes les autres s'enfuient.</summary>
    public static readonly IReadOnlyDictionary<Species, Menace> Ripostes = new Dictionary<Species, Menace>
    {
        // Les dragons et les grandes bêtes magiques.
        [Species.Dragon] = Back(36, 4) with { Tactic = Tactic.Shoot, Venom = 3, Shot = 0xFF7830 },          // souffle de feu
        [Species.FeeDragon] = Back(9, 1.5) with { Tactic = Tactic.Shoot, Slow = 0.6, Shot = 0xD0F6FF },     // poussière qui éblouit, à sa couleur (voir ShotColor)
        [Species.Drake] = Back(1.8, 3) with { Tactic = Tactic.Leap },
        [Species.Basilic] = Back(8, 1) with { Tactic = Tactic.Shoot, Slow = 0, Shot = 0xFFD840 },           // regard qui fige
        [Species.Phenix] = Back(10, 2) with { Tactic = Tactic.Shoot, Venom = 4, Shot = 0xFFB030 },          // braises qui brûlent
        [Species.LionAile] = Back(2, 4) with { Tactic = Tactic.Leap, Push = 8 },
        [Species.AigleTonnerre] = Back(10, 3) with { Tactic = Tactic.Shoot, Lift = true, Shot = 0x9AE8FF }, // foudre
        [Species.RaieNuages] = Back(2.6, 1.5) with { Push = 10 },                                            // coup d'aile
        // Les bêtes à cornes chargent.
        [Species.CerfCerisier] = Back(2.2, 3.5) with { Tactic = Tactic.Charge, Push = 9 },
        [Species.BelierRoc] = Back(2, 3) with { Tactic = Tactic.Charge, Push = 13 },
        [Species.ChevreNuage] = Back(1.8, 1.5) with { Tactic = Tactic.Charge, Push = 8 },
        [Species.Cabri] = Back(1.6, 1) with { Tactic = Tactic.Charge, Push = 6 },
        // Chacun sa défense.
        [Species.OursRuche] = Back(2.4, 3) with { Venom = 3 },                                               // et ses abeilles
        [Species.YetiDoux] = Back(10, 1.5) with { Tactic = Tactic.Shoot, Slow = 0.4, Shot = 0xF8FCFF },     // boules de neige
        [Species.SalamandreBrume] = Back(6, 1) with { Tactic = Tactic.Shoot, Slow = 0.5, Shot = 0xB0D8D0 },
        [Species.SerpentPlumes] = Back(1.8, 2) with { Tactic = Tactic.Leap, Venom = 4 },
        [Species.CygneLune] = Back(2, 2) with { Push = 10 },
        [Species.Golem] = Back(2.4, 3) with { Pace = 0.45, Push = 8, Armored = true },
        [Species.FeuFollet] = Back(1.6, 0.5) with { Tactic = Tactic.HitAndRun, Hunger = 1.5 },
        // Dans l'eau.
        [Species.Orque] = Back(2.6, 3) with { Tactic = Tactic.HitAndRun, Push = 9 },
        [Species.Requin] = Back(1.8, 4) with { Tactic = Tactic.HitAndRun },
        [Species.Meduse] = Back(1.6, 0.8) with { Venom = 5 },
        [Species.PieuvrePeintre] = Back(7, 0.5) with { Tactic = Tactic.Shoot, Choke = 1, Shot = 0x301848 }, // jet d'encre
        [Species.RaieManteau] = Back(2.4, 1.5) with { Slow = 0.2 },                                          // décharge
    };

    private static Menace Back(double reach, double damage) => new(40, reach, damage, 0, 0, 0) { Pace = 0.85 };

    /// <summary>
    /// Tout se frappe, sauf les compagnons : le sien à pied (son numéro est négatif)
    /// et la bête qui porte quelqu'un.
    /// </summary>
    /// <summary>La couleur de ce qu'elle crache : la poussière d'une fée-dragon suit sa robe.</summary>
    public static int ShotColor(Creature c, Menace menace) => c.Species == Species.FeeDragon
        ? FairyPalette.All[Creatures.LookOf(c.Species, c.Id)].Colors.Spot : menace.Shot;

    public static bool CanBeStruck(Creature c) => c.Id >= 0 && c.Carry <= 0 && c.Species != Species.Martelin;

    private const double Grudge = 18, Fright = 6;

    /// <summary>On vient de frapper une bête paisible : elle se retourne (avec les siennes) ou s'enfuit.</summary>
    private Interaction Provoke(Creature c)
    {
        var name = Creatures.Get(c.Species).Name;
        c.Called = 0;
        if (IsBoss(c.Species)) return new(false, 0, 0, $"{name} : {Math.Ceiling(c.Vigor * 100)} % de vie.");
        if (!Ripostes.ContainsKey(c.Species))
        {
            c.Anger = Fright;
            return new(false, 0, 0, $"{name} s'enfuit.");
        }
        foreach (var kin in _creatures)
            if (kin.Species == c.Species && (kin.X - c.X) * (kin.X - c.X) + (kin.Z - c.Z) * (kin.Z - c.Z) < 100)
                kin.Anger = Grudge;
        return new(false, 0, 0, $"{name} se retourne contre toi !");
    }

    /// <summary>Comment se déplace une espèce quand elle chasse ou fuit.</summary>
    private static Motion WayOf(Species s) =>
        // Le golem suit son propre chemin : ni chute ni dégagement.
        s == Species.GolemMontagne ? Motion.Fly
        : Bosses.TryGetValue(s, out var boss) ? boss.Way
        : Homes.TryGetValue(s, out var home) ? home.Way
        : Saddles.All.TryGetValue(s, out var saddle) && saddle.Way != MountWay.Pied ? saddle.Way == MountWay.Vol ? Motion.Fly : Motion.Swim
        : s is Species.Dragon or Species.Meduse or Species.Chuchoteur or Species.Plumet or Species.Baleine ? Motion.Fly
        : s == Species.Crabe ? Motion.Seabed
        : s is Species.Carpe or Species.Aiguillette or Species.Requin or Species.Etincelle or Species.Hippocampe ? Motion.Swim
        : Motion.Walk;

    /// <summary>Une bête frappée : elle rend les coups un moment, ou prend la fuite.</summary>
    private void Enraged(World world, Creature c, IReadOnlyList<Presence> players, double dt)
    {
        c.Anger -= dt;
        var foe = players.OrderBy(p => Distance2(c, p)).First();
        var way = WayOf(c.Species);
        if (world.Generator.Options.Mode != GameMode.Creatif)
        {
            if (Ripostes.TryGetValue(c.Species, out var menace))
            {
                Chase(world, c, menace, way, foe, dt);
                if (c.Anim == Anim.Curieux) c.Anim = Anim.Riposte;
                return;
            }
            // Un chasseur de nuit frappé de jour : son attaque est déjà sa pose « Curieux ».
            if (Monsters.TryGetValue(c.Species, out menace))
            {
                Chase(world, c, menace, way, foe, dt);
                return;
            }
        }
        c.Yaw = (float)Math.Atan2(-(c.X - foe.X), -(c.Z - foe.Z));
        c.Anim = way == Motion.Fly ? Anim.Vol : Anim.Fuite;
        var step = Creatures.Get(c.Species).Run * dt;
        Advance(world, c, way, -Math.Sin(c.Yaw) * step, -Math.Cos(c.Yaw) * step, way == Motion.Fly ? 2 * dt : 0);
    }

    /// <summary>Un pas vers sa proie, selon sa tactique.</summary>
    private void Chase(World world, Creature c, Menace menace, Motion way, Presence prey, double dt)
    {
        var towards = (float)Math.Atan2(-(prey.X - c.X), -(prey.Z - c.Z));
        var flat = Math.Sqrt((prey.X - c.X) * (prey.X - c.X) + (prey.Z - c.Z) * (prey.Z - c.Z));
        var close = flat <= menace.Reach - 0.2 && Math.Abs(prey.Y - c.Y) < (menace.Tactic == Tactic.Shoot ? 6 : 1.8);
        // Le grand dragon reste en vol stationnaire un peu au-dessus de sa proie.
        var above = c.Species == Species.Dragon ? 3 : 0.2;
        var pace = menace.Pace;
        var backwards = false;
        c.Yaw = towards;
        c.Cycle -= dt;
        switch (menace.Tactic)
        {
            case Tactic.Shoot:
                // Un mur entre eux : inutile de tirer dedans, il cherche un autre angle.
                if (!LineOfFire(world.Peek, c, prey.X, prey.Y, prey.Z))
                {
                    Flank(world, c, way, towards, flat > menace.Reach * 0.6, Creatures.Get(c.Species).Run * pace * dt, dt);
                    return;
                }
                // Il garde ses distances : il recule si on l'approche, et tire dès qu'on est à portée.
                if (flat < menace.Reach * 0.4) (backwards, pace) = (true, 0.6);
                else if (close) { c.Anim = Anim.Curieux; return; }
                break;
            case Tactic.Charge:
                // Il gratte le sol (on a le temps de s'écarter), puis fonce.
                if (close) { c.Anim = Anim.Curieux; c.Cycle = 0; return; }
                if (flat > 3 && c.Cycle <= -2.6) c.Cycle = 1.4;
                if (c.Cycle > 0) { c.Anim = Anim.Repos; return; }
                pace = c.Cycle > -1.6 ? 1.8 : 0.4;
                break;
            case Tactic.Jerk:
                // Immobile, puis une saccade très rapide.
                if (close) { c.Anim = Anim.Curieux; return; }
                if (c.Cycle <= -0.7) c.Cycle = 0.45;
                if (c.Cycle <= 0) { c.Anim = Anim.Repos; return; }
                pace = 2;
                break;
            case Tactic.HitAndRun:
                // Un contact bref, puis il s'écarte avant de revenir.
                if (c.Cycle > 0) { (backwards, pace) = (true, 0.9); break; }
                if (!close) break;
                c.Anim = Anim.Curieux;
                if ((c.Spent += dt) > 0.6) (c.Cycle, c.Spent) = (1.6, 0);
                return;
            case Tactic.Leap:
                if (close) { c.Anim = Anim.Curieux; return; }
                if (flat is > 2 and < 7 && c.Cycle <= -2) c.Cycle = 0.45;
                if (c.Cycle > 0) pace = 2.6;
                break;
            default:
                if (close && (menace.Push >= 0 || flat < 1.8)) { c.Anim = Anim.Curieux; return; }
                break;
        }
        // Celui qui aspire continue d'avancer tant qu'on n'est pas dans sa gueule.
        var pulling = menace.Push < 0 && close;
        c.Anim = pulling ? Anim.Curieux : way == Motion.Fly ? Anim.Vol : pace > 1.5 ? Anim.Fuite : Anim.Marche;
        var step = Math.Min(flat, Creatures.Get(c.Species).Run * pace * dt) * (backwards ? -1 : 1);
        Advance(world, c, way, -Math.Sin(towards) * step, -Math.Cos(towards) * step, Math.Clamp(prey.Y + above - c.Y, -3 * dt, 3 * dt));
    }

    /// <summary>Il contourne sa proie (en s'en approchant s'il est loin), et repart de l'autre côté s'il bute.</summary>
    private void Flank(World world, Creature c, Motion way, float towards, bool far, double step, double dt)
    {
        c.Anim = way == Motion.Fly ? Anim.Vol : Anim.Marche;
        if (c.Flank == 0) c.Flank = (sbyte)(c.Id % 2 == 0 ? 1 : -1);
        var heading = towards + c.Flank * (far ? 0.9f : 1.65f);
        // Un volant prend aussi de la hauteur, pour passer par-dessus.
        var climb = way == Motion.Fly ? 2 * dt : 0;
        double dx = -Math.Sin(heading) * step, dz = -Math.Cos(heading) * step;
        // Contre le mur, il glisse le long : un seul des deux côtés du pas, le plus grand d'abord.
        var alongX = Math.Abs(dx) > Math.Abs(dz);
        if (!Try(dx, dz) && !Try(alongX ? dx : 0, alongX ? 0 : dz) && !Try(alongX ? 0 : dx, alongX ? dz : 0))
            c.Flank = (sbyte)-c.Flank;

        bool Try(double mx, double mz)
        {
            // Un reste minuscule n'est pas un vrai pas.
            if (mx * mx + mz * mz < step * step * 0.04) return false;
            var (x, z) = (c.X, c.Z);
            Advance(world, c, way, mx, mz, climb);
            if (c.X == x && c.Z == z) return false;
            c.Yaw = (float)Math.Atan2(-mx, -mz);
            return true;
        }
    }

    private void Advance(World world, Creature c, Motion way, double dx, double dz, double climb)
    {
        switch (way)
        {
            case Motion.Walk:
                Step(world, c, dx, dz);
                break;
            case Motion.Seabed:
                var bed = world.Generator.HeightAt((int)Math.Floor(c.X + dx), (int)Math.Floor(c.Z + dz));
                if (Math.Abs(bed + 1 - c.Y) <= 1.5 && Water(world, c.X + dx, bed + 1.5, c.Z + dz)) (c.X, c.Y, c.Z) = (c.X + dx, bed + 1, c.Z + dz);
                break;
            case Motion.Float:
                // À la surface de l'eau, sans jamais monter en l'air ni gagner la berge.
                if (Water(world, c.X + dx, WorldConst.SeaLevel, c.Z + dz)) (c.X, c.Z) = (c.X + dx, c.Z + dz);
                break;
            default:
                var clear = way == Motion.Swim ? Water(world, c.X + dx, c.Y + climb, c.Z + dz) : world.Peek(Cell(c.X + dx, c.Y + climb, c.Z + dz)) == Block.Air;
                if (clear) (c.X, c.Y, c.Z, c.AnchorY) = (c.X + dx, c.Y + climb, c.Z + dz, c.Y + climb);
                break;
        }
    }
}
