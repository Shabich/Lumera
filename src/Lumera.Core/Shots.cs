using System.Numerics;

namespace Lumera.Core;

/// <summary>Un projectile en vol, ou planté. <see cref="Weapon"/> dit ce qui l'a lancé.</summary>
public sealed class Shot
{
    public required int Id { get; init; }
    public required int Weapon { get; init; }
    public required int Owner { get; init; }
    public double X, Y, Z;
    public float VX, VY, VZ;
    public bool Stuck, Returning;
    public double Age;
    internal int Damage, Looting;
    internal readonly HashSet<int> Touched = [];
}

/// <summary>Ce qu'un projectile rapporte à son tireur (ou à qui le ramasse).</summary>
public readonly record struct ShotGain(int Owner, int Item, Interaction Result);

/// <summary>Les projectiles : l'hôte (ou le joueur seul) les fait voler et juge ce qu'ils touchent.</summary>
public sealed partial class Wildlife
{
    public const int MaxShots = 64;
    public const double ArrowSeconds = 60, TetherSeconds = 1, DiscOut = 0.55;
    /// <summary>La liane du harpon n'est pas sans fin : passé ce temps de vol, elle le ramène (une trentaine de blocs).</summary>
    public const double HarpoonOut = 1.2;

    private readonly List<Shot> _shots = [];
    private readonly Dictionary<int, double> _reload = [];
    private readonly List<ShotGain> _gains = [];
    private int _nextShot = 1;
    private double _shotClock;

    public IReadOnlyList<Shot> Shots => _shots;

    /// <summary>Ce que les projectiles ont rapporté depuis le dernier appel.</summary>
    public List<ShotGain> TakeGains()
    {
        var taken = _gains.ToList();
        _gains.Clear();
        return taken;
    }

    /// <summary>Lance un projectile depuis les yeux du tireur. Faux : arme inconnue, trop tôt, ou déjà en vol.</summary>
    public bool Fire(Presence shooter, int weapon, Vector3 direction, double charge, int enchant = 0)
    {
        if (weapon == Arms.Breath) return Spit(shooter, direction);
        if (Arms.Of(weapon) is not { Shoots: true } arm || _shots.Count >= MaxShots) return false;
        var length = direction.Length();
        if (!float.IsFinite(length) || length < 1e-3f || !double.IsFinite(charge)) return false;
        charge = Math.Clamp(charge, 0, 1);
        if (arm.Draw > 0 && charge < Arms.MinCharge) return false;
        // Une marge : le réseau peut rapprocher deux tirs.
        if (_reload.TryGetValue(shooter.Id, out var last) && _shotClock - last < arm.Cooldown * 0.7) return false;
        if (Arms.Returns(arm.Kind) && _shots.Any(s => s.Owner == shooter.Id && s.Weapon == weapon)) return false;
        _reload[shooter.Id] = _shotClock;
        var d = direction / length;
        var speed = (float)(arm.Speed * (arm.Draw > 0 ? 0.35 + 0.65 * charge : 1));
        _shots.Add(new Shot
        {
            Id = _nextShot++, Weapon = weapon, Owner = shooter.Id,
            X = shooter.X, Y = shooter.Y + PlayerBody.EyeHeight - 0.15, Z = shooter.Z,
            VX = d.X * speed, VY = d.Y * speed, VZ = d.Z * speed,
            Damage = Arms.ShotDamage(arm, charge), Looting = Enchants.Level(enchant, Enchantment.ButinGenereux),
        });
        return true;
    }

    /// <summary>Le trait craché par la monture, depuis sa tête : court, lent et peu fort.</summary>
    private bool Spit(Presence rider, Vector3 direction)
    {
        var length = direction.Length();
        if (_shots.Count >= MaxShots || !float.IsFinite(length) || length < 1e-3f) return false;
        if (_reload.TryGetValue(rider.Id, out var last) && _shotClock - last < Arms.BreathCooldown * 0.7) return false;
        _reload[rider.Id] = _shotClock;
        var d = direction / length;
        var flat = new Vector2(d.X, d.Z);
        if (flat.Length() > 0.01f) flat = Vector2.Normalize(flat);
        // L'éclat du bâton, en bien plus faible.
        _shots.Add(new Shot
        {
            Id = _nextShot++, Weapon = Arms.BatonEclats, Owner = rider.Id,
            X = rider.X + flat.X * 3.6, Y = rider.Y + 3.7, Z = rider.Z + flat.Y * 3.6,
            VX = d.X * 22, VY = d.Y * 22, VZ = d.Z * 22,
            Damage = Arms.BreathDamage,
        });
        return true;
    }

    public void StepShots(World world, IReadOnlyList<Presence> players, double dt)
    {
        _lastWorld = world;
        _shotClock += dt;
        for (var i = _shots.Count - 1; i >= 0; i--)
            if (!Fly(world, _shots[i], players, dt))
                _shots.RemoveAt(i);
    }

    /// <summary>Un instant de vol ; faux quand le projectile disparaît.</summary>
    private bool Fly(World world, Shot s, IReadOnlyList<Presence> players, double dt)
    {
        var arm = Arms.Of(s.Weapon)!;
        s.Age += dt;
        Presence? owner = null;
        foreach (var p in players)
            if (p.Id == s.Owner)
                owner = p;
        if (s.Returning || s.Stuck && Arms.Returns(arm.Kind))
        {
            if (owner is not { } o) return false;
            // Planté, il attend un instant avant que la liane ne tire.
            if (s.Stuck && s.Age < TetherSeconds) return true;
            (s.Stuck, s.Returning) = (false, true);
            var to = new Vector3((float)(o.X - s.X), (float)(o.Y + 1.2 - s.Y), (float)(o.Z - s.Z));
            var far = to.Length();
            var step = (float)(Math.Max(arm.Speed, 22) * dt);
            if (far <= step + 0.8f || s.Age > 12) return false;
            var back = to / far;
            (s.VX, s.VY, s.VZ) = (back.X * step / (float)dt, back.Y * step / (float)dt, back.Z * step / (float)dt);
            (s.X, s.Y, s.Z) = (s.X + back.X * step, s.Y + back.Y * step, s.Z + back.Z * step);
            // Le volant coupe aussi au retour.
            if (arm.Kind == ArmKind.Disc) Cut(s, arm, players);
            return true;
        }
        if (s.Stuck)
        {
            if (s.Age > 0.4)
                foreach (var p in players)
                    if (Math.Abs(p.X - s.X) < 1.3 && Math.Abs(p.Z - s.Z) < 1.3 && s.Y > p.Y - 1 && s.Y < p.Y + 2.2)
                    {
                        _gains.Add(new(p.Id, Arms.Fleche, new(false, Arms.Fleche, 1, null!)));
                        return false;
                    }
            return s.Age < ArrowSeconds;
        }
        if (arm.Kind == ArmKind.Disc && s.Age > DiscOut || arm.Kind == ArmKind.Harpoon && s.Age > HarpoonOut) { s.Returning = true; return true; }
        if (s.Age > 8) return Lost(s, arm);

        // Par petits pas : rien n'est traversé.
        var speed = Math.Sqrt(s.VX * s.VX + s.VY * s.VY + s.VZ * s.VZ);
        var steps = Math.Clamp((int)Math.Ceiling(speed * dt / 0.25), 1, 40);
        var part = dt / steps;
        for (var n = 0; n < steps; n++)
        {
            s.VY -= (float)(arm.Gravity * part);
            double x = s.X + s.VX * part, y = s.Y + s.VY * part, z = s.Z + s.VZ * part;
            if (world.PeekAt(x, y, z) is not { } block) return Lost(s, arm);
            if (Blocks.IsSolid(block))
            {
                if (arm.Kind == ArmKind.Pot) { Burst(s, arm, players, null); return false; }
                if (arm.Kind == ArmKind.Disc) { s.Returning = true; return true; }
                if (arm.Kind is not (ArmKind.Bow or ArmKind.Harpoon)) return false;
                (s.Stuck, s.Age) = (true, 0);
                (s.X, s.Y, s.Z) = (s.X + s.VX * part * 0.5, s.Y + s.VY * part * 0.5, s.Z + s.VZ * part * 0.5);
                return true;
            }
            (s.X, s.Y, s.Z) = (x, y, z);
            if (s.Damage <= 0) continue;
            if (arm.Kind == ArmKind.Disc)
            {
                // Le volant passe à travers et continue.
                if (Caught(s, players) is { } passed) Pierce(s, passed);
                Cut(s, arm, players);
                continue;
            }
            if (Caught(s, players) is { } friend)
            {
                if (arm.Kind == ArmKind.Pot) { Burst(s, arm, players, null); return false; }
                Pierce(s, friend);
                if (arm.Kind == ArmKind.Harpoon) { s.Returning = true; return true; }
                return false;
            }
            if (Touching(s) is not { } hit) continue;
            if (arm.Kind == ArmKind.Pot) { Burst(s, arm, players, hit); return false; }
            Wound(s, hit, s.Damage, arm.Kind == ArmKind.Blowpipe);
            if (arm.Kind == ArmKind.Harpoon) { s.Returning = true; return true; }
            // La flèche retombe souvent, à ramasser.
            if (arm.Kind == ArmKind.Bow && random.NextDouble() < 0.6)
            {
                (s.VX, s.VY, s.VZ, s.Damage) = (0, 0, 0, 0);
                return true;
            }
            return false;
        }
        return true;
    }

    private bool Lost(Shot s, Arm arm)
    {
        if (!Arms.Returns(arm.Kind)) return false;
        s.Returning = true;
        return true;
    }

    private Creature? Touching(Shot s)
    {
        foreach (var c in _creatures)
        {
            if (!CanBeStruck(c) || s.Touched.Contains(c.Id)) continue;
            var (half, bottom, top) = Hitbox(c.Species);
            var scale = c.Young ? 0.6f : 1;
            var wide = half * scale + 0.15;
            if (Math.Abs(s.X - c.X) < wide && Math.Abs(s.Z - c.Z) < wide &&
                s.Y > c.Y + bottom * scale - 0.15 && s.Y < c.Y + top * scale + 0.15)
                return c;
        }
        return null;
    }

    private void Cut(Shot s, Arm arm, IReadOnlyList<Presence> players)
    {
        if (s.Touched.Count < 4 && Touching(s) is { } hit) Wound(s, hit, s.Damage, false);
    }

    private readonly List<PlayerHit> _friendHits = [];

    /// <summary>Les joueurs touchés par des tirs depuis le dernier appel : à chacun d'enlever sa vie.</summary>
    public IReadOnlyList<PlayerHit> TakeFriendHits()
    {
        var taken = _friendHits.ToList();
        _friendHits.Clear();
        return taken;
    }

    /// <summary>Un autre joueur que le tireur sur la route du projectile, pas encore touché par lui.</summary>
    private static Presence? Caught(Shot s, IReadOnlyList<Presence> players)
    {
        foreach (var p in players)
            if (p.Id != s.Owner && !s.Touched.Contains(Mark(p)) && Math.Abs(s.X - p.X) < 0.45 && Math.Abs(s.Z - p.Z) < 0.45 &&
                s.Y > p.Y - 0.15 && s.Y < p.Y + 1.95)
                return p;
        return null;
    }

    /// <summary>Les joueurs se notent avec des numéros négatifs, à part de ceux des créatures.</summary>
    private static int Mark(Presence p) => -1 - p.Id;

    private void Pierce(Shot s, Presence p)
    {
        s.Touched.Add(Mark(p));
        // « D'où » : en arrière dans le sens du tir, pour le pavois et le recul.
        var speed = Math.Max(1e-3, Math.Sqrt(s.VX * s.VX + s.VZ * s.VZ));
        _friendHits.Add(new(p.Id, s.Owner, s.Weapon, s.Damage, p.X - s.VX / speed * 2, p.Z - s.VZ / speed * 2));
    }

    private void Burst(Shot s, Arm arm, IReadOnlyList<Presence> players, Creature? direct)
    {
        foreach (var p in players)
            if (p.Id != s.Owner &&
                (p.X - s.X) * (p.X - s.X) + (p.Y + 0.9 - s.Y) * (p.Y + 0.9 - s.Y) + (p.Z - s.Z) * (p.Z - s.Z) < Arms.PotRadius * Arms.PotRadius)
                Pierce(s, p);
        var caught = _creatures.Where(c => CanBeStruck(c) && (c == direct || IsMonster(c.Species)) &&
            (c.X - s.X) * (c.X - s.X) + (c.Y + 0.8 - s.Y) * (c.Y + 0.8 - s.Y) + (c.Z - s.Z) * (c.Z - s.Z) < Arms.PotRadius * Arms.PotRadius ||
            c == direct).ToList();
        foreach (var c in caught)
            // Le recul part du point d'éclatement.
            Wound(s, c, s.Damage, false, new Presence(-1, s.X, s.Y, s.Z, 0));
    }

    /// <summary>À partir de cette vie (les colosses et les grands dragons), un dard n'endort pas.</summary>
    public const int SleepResist = 60;

    private void Wound(Shot s, Creature c, int damage, bool sleep, Presence? from = null)
    {
        s.Touched.Add(c.Id);
        // « De qui » : derrière la créature dans le sens du tir, pour le recul. -1 : personne ne l'a encore montré chez soi.
        var push = from ?? new Presence(-1, c.X - s.VX, c.Y, c.Z - s.VZ, 0);
        var result = Damage(c, damage, s.Looting, push, sleep ? 0.2 : 1);
        _gains.Add(new(s.Owner, 0, result));
        if (sleep && _creatures.Contains(c) && Health(c.Species) < SleepResist && c.Aboard is null)
            (c.Dozing, c.Anger, c.Anim) = (Arms.SleepSeconds, 0, Anim.Repos);
    }
}

public sealed partial class Creature
{
    /// <summary>Secondes de sommeil qui restent (dard de sarbacane).</summary>
    internal double Dozing;
    public bool Asleep => Dozing > 0;
}
