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
        (_ship, body.Carried) = (null, null);
        body.Step(world.Peek, input, dt);
    }

    private void Ride(World world, Ship ship, ShipPose now, PlayerBody body, MoveInput input, double u, double v, double dt)
    {
        var hull = ShipHull.Of(ship);
        var At = Frame(world, hull, now);
        var (du, dv) = now.Unturn(input.X, input.Z);
        (body.X, body.Z) = (u, v);
        // La coque nous a rejoints dans l'eau : elle nous hisse au lieu de nous coincer.
        body.MoveToSafety(At, false);
        body.Step(At, input with { X = (float)du, Z = (float)dv }, dt);
        var wet = At(new BlockPos((int)Math.Floor(body.X), (int)Math.Floor(body.Y + 0.6), (int)Math.Floor(body.Z))) == Block.Eau;
        // Un saut sur le pont reste à bord ; s'envoler ou tomber à l'eau, non.
        // Au-dessus du navire, il nous emporte aussi : au rechargement d'une partie, le monde n'est pas
        // encore là, et le navire ne doit pas filer sous nos pieds.
        var soaring = Saddles.Flies(body.Mount);
        var carried = soaring
            ? body.OnGround || Over(hull, body, 0.2)
            : body.OnGround || _ship == ship || Over(hull, body, 3);
        _ship = !body.Flying && !wet && carried ? ship : null;
        _pose = now;
        (body.X, body.Z) = now.World(body.X, body.Z);
        body.Carried = _ship is null ? null : (dx, dz) => Push(world, hull, body, dx, dz);
    }

    /// <summary>Un recul reçu à bord : il bute contre la coque telle qu'elle est tournée.</summary>
    private void Push(World world, ShipHull hull, PlayerBody body, double dx, double dz)
    {
        var (du, dv) = _pose.Unturn(dx, dz);
        (body.X, body.Z) = _pose.Local(body.X, body.Z);
        body.Slide(Frame(world, hull, _pose), du, dv);
        (body.X, body.Z) = _pose.World(body.X, body.Z);
    }

    /// <summary>Un morceau du navire sous les pieds (le corps est ici dans le repère du navire).</summary>
    private static bool Over(ShipHull hull, PlayerBody body, double depth)
    {
        int u = (int)Math.Floor(body.X), v = (int)Math.Floor(body.Z);
        for (var y = (int)Math.Floor(body.Y - 0.05); y >= (int)Math.Floor(body.Y - depth); y--)
            if (Blocks.IsSolid(hull.Get(u, y, v))) return true;
        return false;
    }

    /// <summary>Hors de la coque : le monde (la mer, le fond), lu à l'endroit où tombe cette case du navire.</summary>
    private static Func<BlockPos, Block?> Frame(World world, ShipHull hull, ShipPose pose) => p =>
    {
        if (hull.Get(p.X, p.Y, p.Z) is var b && b != Block.Air) return b;
        var (x, z) = pose.World(p.X + 0.5, p.Z + 0.5);
        return world.Peek(new BlockPos((int)Math.Floor(x), p.Y, (int)Math.Floor(z)));
    };
}

