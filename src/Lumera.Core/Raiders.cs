namespace Lumera.Core;

public sealed partial class Creature
{
    /// <summary>Le navire à bord duquel il vit, et sa place sur le pont (repère du navire).</summary>
    public Ship? Aboard { get; internal set; }
    internal double DeckU, DeckV;
    internal float DeckYaw;
}

/// <summary>Les équipages et les écumeurs : ils vivent sur le pont de leur navire et voyagent avec lui.</summary>
public sealed partial class Wildlife
{
    public static bool IsPirate(Species s) => s is Species.Ecumeur or Species.CapitaineEcumeur;

    private readonly HashSet<Ship> _fallen = [];

    /// <summary>Les navires proches : marchands kitsas, pêcheurs nélis, ou écumeurs.</summary>
    private void SettleShips(World world, Presence near)
    {
        foreach (var ship in world.Generator.ShipsAround(near.X, near.Z, 1))
        {
            var pose = ship.PoseAt(world.SailTime);
            double dx = pose.X - near.X, dz = pose.Z - near.Z;
            if (dx * dx + dz * dz > 55 * 55 || world.Peek(new BlockPos((int)Math.Floor(pose.X), Ship.Deck, (int)Math.Floor(pose.Z))) is null)
                continue;
            if (ship.Kind != ShipKind.Pirate)
            {
                foreach (var nest in ship.Crew)
                    if (!_creatures.Any(c => c.Aboard == ship && c.Home == nest) && !Mourned(ship, nest))
                        Embark(ship.Kind == ShipKind.Peche ? Species.Neli : Species.Kitsa, ship, nest, pose);
            }
            else if (world.Generator.Options.Mode != GameMode.Creatif && !_fallen.Contains(ship) &&
                     !_creatures.Any(c => c.Aboard == ship && IsPirate(c.Species)))
                for (var i = 0; i < ship.Posts.Count; i++)
                    Embark(i == 0 ? Species.CapitaineEcumeur : Species.Ecumeur, ship, ship.Posts[i], pose);
        }
    }

    private void Embark(Species species, Ship ship, Nest nest, ShipPose pose)
    {
        var (x, z) = pose.World(nest.X + 0.5, nest.Z + 0.5);
        var c = Add(species, x, nest.Y + 1, z);
        (c.Aboard, c.Home, c.DeckU, c.DeckV, c.DeckYaw) = (ship, nest, nest.X + 0.5, nest.Z + 0.5, c.Yaw);
    }

    /// <summary>La vie à bord, calculée dans le repère du navire puis replacée dans le monde.</summary>
    private void Sail(World world, Ship ship, Creature c, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var pose = ship.PoseAt(world.SailTime);
        var (prey, pu, pv) = players.Select(p =>
        {
            var (u, v) = pose.Local(p.X, p.Z);
            return (p, u, v);
        }).MinBy(p => (p.u - c.DeckU) * (p.u - c.DeckU) + (p.v - c.DeckV) * (p.v - c.DeckV));
        double du = pu - c.DeckU, dv = pv - c.DeckV, far = Math.Sqrt(du * du + dv * dv);
        var home = c.Home!.Value;
        var menace = IsPirate(c.Species) && world.Generator.Options.Mode != GameMode.Creatif ? Monsters[c.Species] : null;

        if (menace is not null && far <= menace.Sight && prey.Y > Ship.Deck - 3)
        {
            var shoots = menace.Tactic == Tactic.Shoot;
            var close = far <= menace.Reach - 0.2 && Math.Abs(prey.Y - c.Y) < (shoots ? 6 : 1.8);
            c.DeckYaw = (float)Math.Atan2(-du, -dv);
            // Le tireur garde ses distances.
            var back = shoots && far < menace.Reach * 0.4;
            if (close && !back) c.Anim = Anim.Curieux;
            else
            {
                c.Anim = Anim.Marche;
                var step = 3 * menace.Pace * dt * (back ? -0.8 : 1) / Math.Max(0.1, far);
                Pace(ship, c, du * step, dv * step);
            }
        }
        else if (menace is null && c.Anger > 0)
        {
            // Frappé : il s'écarte à l'autre bout du pont.
            c.Anger -= dt;
            c.Anim = Anim.Fuite;
            c.DeckYaw = (float)Math.Atan2(du, dv);
            var step = 3 * dt / Math.Max(0.1, far);
            Pace(ship, c, -du * step, -dv * step);
        }
        else
        {
            double hu = home.X + 0.5 - c.DeckU, hv = home.Z + 0.5 - c.DeckV;
            c.Timer -= dt;
            if (menace is null && far < 4)
                (c.Anim, c.DeckYaw, c.Timer) = (Anim.Curieux, (float)Math.Atan2(-du, -dv), 1);
            else if (hu * hu + hv * hv > 2)
                (c.Anim, c.DeckYaw, c.Timer) = (Anim.Marche, (float)Math.Atan2(-hu, -hv), 0.5);
            else if (c.Timer <= 0)
            {
                c.Anim = night && random.NextDouble() < 0.7 ? Anim.Sommeil : random.Next(3) == 0 ? Anim.Marche : Anim.Repos;
                c.DeckYaw = random.NextSingle() * MathF.Tau;
                c.Timer = c.Anim == Anim.Marche ? 1 : 3 + random.NextDouble() * 5;
            }
            if (c.Anim == Anim.Marche) Pace(ship, c, -Math.Sin(c.DeckYaw) * dt, -Math.Cos(c.DeckYaw) * dt);
        }

        (c.X, c.Z) = pose.World(c.DeckU, c.DeckV);
        (c.Y, c.Yaw) = (Ship.Deck + 1, pose.WorldYaw(c.DeckYaw));
    }

    /// <summary>Un pas sur le pont : jamais par-dessus bord ni à travers une caisse ou une cloison.</summary>
    private static void Pace(Ship ship, Creature c, double du, double dv)
    {
        var hull = ShipHull.Of(ship);
        bool Free(double u, double v)
        {
            int x = (int)Math.Floor(u), z = (int)Math.Floor(v);
            return Blocks.IsSolid(hull.Get(x, Ship.Deck, z)) && !Blocks.IsSolid(hull.Get(x, Ship.Deck + 1, z)) &&
                   !Blocks.IsSolid(hull.Get(x, Ship.Deck + 2, z));
        }
        if (Free(c.DeckU + du, c.DeckV)) c.DeckU += du;
        if (Free(c.DeckU, c.DeckV + dv)) c.DeckV += dv;
    }
}
