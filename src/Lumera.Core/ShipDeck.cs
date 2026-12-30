namespace Lumera.Core;

/// <summary>
/// Vivre à bord : les pas du joueur sont calculés dans le repère du navire (les murs et les mâts
/// arrêtent vraiment, même de travers), puis le navire l'emmène avec lui.
/// </summary>
public sealed class ShipDeck
{
    private Ship? _ship;
    private ShipPose _pose;

    /// <summary>Le navire qui nous porte, ou null.</summary>
    public Ship? Aboard => _ship;

    public void Step(World world, PlayerBody body, MoveInput input, double dt)
    {
        // Le grappin vise un point du monde : on le laisse finir sa course.
        var ship = body.Hooked ? null : _ship ?? world.ShipNear(body.X, body.Y, body.Z);
        if (ship is not null)
        {
            var now = ship.PoseAt(world.SailTime);
            var (u, v) = (_ship is null ? now : _pose).Local(body.X, body.Z);
            // Parti loin (retour chez soi, évanouissement) : le navire ne nous rattrape pas.
            if (ship.Near(u, v, body.Y))
            {
                Ride(world, ship, now, body, input, u, v, dt);
                return;
            }
        }
        _ship = null;
        body.Step(world.Peek, input, dt);
    }

    private void Ride(World world, Ship ship, ShipPose now, PlayerBody body, MoveInput input, double u, double v, double dt)
    {
        var hull = ShipHull.Of(ship);
        // Hors de la coque : le monde (la mer, le fond), lu à l'endroit où tombe cette case du navire.
        Block? At(BlockPos p)
        {
            if (hull.Get(p.X, p.Y, p.Z) is var b && b != Block.Air) return b;
            var (x, z) = now.World(p.X + 0.5, p.Z + 0.5);
            return world.Peek(new BlockPos((int)Math.Floor(x), p.Y, (int)Math.Floor(z)));
        }
        var (du, dv) = now.Unturn(input.X, input.Z);
        (body.X, body.Z) = (u, v);
        // La coque nous a rejoints dans l'eau : elle nous hisse au lieu de nous coincer.
        body.MoveToSafety(At, false);
        body.Step(At, input with { X = (float)du, Z = (float)dv }, dt);
        var wet = At(new BlockPos((int)Math.Floor(body.X), (int)Math.Floor(body.Y + 0.6), (int)Math.Floor(body.Z))) == Block.Eau;
        // Un saut sur le pont reste à bord ; s'envoler ou tomber à l'eau, non.
        _ship = !body.Flying && !wet && (body.OnGround || _ship == ship) ? ship : null;
        _pose = now;
        (body.X, body.Z) = now.World(body.X, body.Z);
    }
}

