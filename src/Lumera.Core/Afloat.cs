namespace Lumera.Core;

/// <summary>Le monde vu avec ses navires, là où ils se trouvent en ce moment.</summary>
public static class Afloat
{
    /// <summary>Le navire à bord (ou tout contre la coque) duquel se trouve ce point, ou null.</summary>
    public static Ship? ShipNear(this World world, double x, double y, double z)
    {
        if (y < Ship.Deck - 8 || y > Ship.Deck + 24) return null;
        foreach (var ship in world.Generator.ShipsAround(x, z, 1))
        {
            var (u, v) = ship.PoseAt(world.SailTime).Local(x, z);
            if (ship.Near(u, v, y)) return ship;
        }
        return null;
    }

    /// <summary>Le bloc à cet endroit, en comptant ceux des navires.</summary>
    public static Block? PeekAfloat(this World world, BlockPos p) => world.PeekAt(p.X + 0.5, p.Y + 0.5, p.Z + 0.5);

    /// <summary>Comme <see cref="PeekAfloat"/>, mais en un point précis : une coque tournée ne laisse pas de trou.</summary>
    public static Block? PeekAt(this World world, double x, double y, double z)
    {
        var height = (int)Math.Floor(y);
        if (world.ShipNear(x, y, z) is { } ship)
        {
            var (u, v) = ship.PoseAt(world.SailTime).Local(x, z);
            var b = ShipHull.Of(ship).Get((int)Math.Floor(u), height, (int)Math.Floor(v));
            if (b != Block.Air) return b;
        }
        return world.Peek(new BlockPos((int)Math.Floor(x), height, (int)Math.Floor(z)));
    }

    /// <summary>Reste-t-il des écumeurs sur ce navire ? Ceux du navire voisin ne comptent pas.</summary>
    public static bool PiratesAboard(this World world, Ship ship, IEnumerable<Creature> creatures)
    {
        var pose = ship.PoseAt(world.SailTime);
        return creatures.Any(c =>
        {
            if (!Wildlife.IsPirate(c.Species)) return false;
            var (u, v) = pose.Local(c.X, c.Z);
            return ship.Near(u, v, c.Y);
        });
    }

    /// <summary>Le premier bloc de navire sur la ligne de visée, avec le navire ; null sinon.</summary>
    public static (Ship Ship, Block Block, float Distance)? AimAtShip(this World world, double x, double y, double z,
        System.Numerics.Vector3 direction, float reach)
    {
        if (world.ShipNear(x, y, z) is not { } ship) return null;
        var pose = ship.PoseAt(world.SailTime);
        var (u, v) = pose.Local(x, z);
        var (du, dv) = pose.Unturn(direction.X, direction.Z);
        var hull = ShipHull.Of(ship);
        return Raycast.Cast(p => hull.Get(p.X, p.Y, p.Z), new((float)u, (float)y, (float)v),
            new((float)du, direction.Y, (float)dv), reach) is { } hit
            ? (ship, hull.Get(hit.Block.X, hit.Block.Y, hit.Block.Z), hit.Distance) : null;
    }

    /// <summary>
    /// Une bête posée sur un pont voyage avec le navire : <paramref name="since"/> est le temps de navigation
    /// auquel sa place a été notée. Faux si elle n'est sur aucun navire.
    /// </summary>
    public static bool CarryAboard(this World world, Creature c, double since)
    {
        if (c.Y < Ship.Deck - 4 || c.Y > Ship.Deck + 24) return false;
        foreach (var ship in world.Generator.ShipsAround(c.X, c.Z, 1))
        {
            var before = ship.PoseAt(since);
            var (u, v) = before.Local(c.X, c.Z);
            if (!Blocks.IsSolid(ShipHull.Of(ship).Get((int)Math.Floor(u), (int)Math.Floor(c.Y - 0.5), (int)Math.Floor(v))))
                continue;
            var now = ship.PoseAt(world.SailTime);
            (c.X, c.Z) = now.World(u, v);
            c.Yaw += (float)(before.Heading - now.Heading);
            return true;
        }
        return false;
    }

    /// <summary>Le centre de ce coffre : ceux des navires voyagent avec eux.</summary>
    public static (double X, double Y, double Z) ChestSpot(this World world, BlockPos p)
    {
        if (p.Y == 1)
            foreach (var ship in world.Generator.ShipsAround(p.X, p.Z, 0))
                if (ship.Strongbox == p)
                {
                    var (x, z) = ship.PoseAt(world.SailTime).World(ship.Cabin.U + 0.5, ship.Cabin.V + 0.5);
                    return (x, ship.Cabin.Y + 0.5, z);
                }
        return (p.X + 0.5, p.Y + 0.5, p.Z + 0.5);
    }
}
