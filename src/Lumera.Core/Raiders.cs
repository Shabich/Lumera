namespace Lumera.Core;

/// <summary>Les écumeurs : ils gardent le pont de leur navire et n'en descendent pas.</summary>
public sealed partial class Wildlife
{
    public static bool IsPirate(Species s) => s is Species.Ecumeur or Species.CapitaineEcumeur;

    private readonly HashSet<Nest> _fallen = [];

    private static bool SameShip(Nest a, Nest b) => Math.Abs(a.X - b.X) <= 30 && Math.Abs(a.Z - b.Z) <= 12;

    private void Muster(World world, Ship ship, Presence near)
    {
        if (world.Generator.Options.Mode == GameMode.Creatif || _fallen.Any(n => SameShip(n, ship.Posts[0])) ||
            _creatures.Any(c => IsPirate(c.Species) && c.Home is { } n && SameShip(n, ship.Posts[0]))) return;
        double dx = ship.X - near.X, dz = ship.Z - near.Z;
        if (dx * dx + dz * dz > 55 * 55 || world.Peek(new BlockPos(ship.X, Ship.Deck, ship.Z)) is null) return;
        for (var i = 0; i < ship.Posts.Count; i++)
        {
            var post = ship.Posts[i];
            Add(i == 0 ? Species.CapitaineEcumeur : Species.Ecumeur, post.X + 0.5, post.Y + 1, post.Z + 0.5).Home = post;
        }
    }

    private void Guard(World world, Creature c, Nest post, IReadOnlyList<Presence> players, bool night, double dt)
    {
        var menace = Monsters[c.Species];
        var prey = players.OrderBy(p => Distance2(c, p)).First();
        if (world.Generator.Options.Mode == GameMode.Creatif || Math.Sqrt(Distance2(c, prey)) > menace.Sight)
        {
            Dwell(world, c, post, players, night, dt);
            return;
        }
        var (x, y, z) = (c.X, c.Y, c.Z);
        Chase(world, c, menace, Motion.Walk, prey, dt);
        // Par-dessus bord : jamais. Il reste au bastingage.
        if (world.Generator.ShipAt(c.X, c.Z) is null || c.Y < Ship.Deck + 0.5) (c.X, c.Y, c.Z) = (x, y, z);
    }
}
