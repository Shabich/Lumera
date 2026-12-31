namespace Lumera.Core;

public sealed partial class Creature
{
    /// <summary>Un Martelin : le lieu de la cité où il travaille ou se promène.</summary>
    internal DwarfSpot? Post;
    /// <summary>Où il va, quand il se promène.</summary>
    internal double GoalX, GoalZ;
}

/// <summary>La vie des Forgefonds : chacun à sa tâche, près des joueurs.</summary>
public sealed partial class Wildlife
{
    /// <summary>Plus loin, on ne les voit plus sous la montagne : inutile de les faire vivre.</summary>
    public const double DwarfReach = 64;

    /// <summary>Jamais plus de Martelins que cela autour d'un joueur, pour ménager les images par seconde.</summary>
    public const int MaxDwarvesNear = 22;

    /// <summary>L'apparence du Martelin qui tient ce lieu ; -1 : personne.</summary>
    public static int DwarfAt(DwarfSpot spot, int index) => spot.Kind switch
    {
        DwarfSpotKind.Mine => Martelins.Miners + index % 3,
        DwarfSpotKind.Forge => Martelins.Smiths + index % 2,
        DwarfSpotKind.Etal => Martelins.Merchants + (int)spot.Goods - (int)DwarfGoods.Minerais,
        DwarfSpotKind.Repos or DwarfSpotKind.Monument => Martelins.Citizens + index % 4,
        // Une maison sur quatre a quelqu'un devant sa porte.
        _ => index % 4 == 0 ? Martelins.Citizens + (index / 4) % 4 : -1,
    };

    /// <summary>Peuple la cité autour d'un joueur : les plus proches d'abord.</summary>
    private void SettleCity(World world, Presence near)
    {
        if (world.Generator.DwarfCityAt(near.X, near.Y, near.Z) is not { } city) return;
        double Far2(DwarfSpot s) => (s.Stand.X - near.X) * (s.Stand.X - near.X) + (s.Stand.Z - near.Z) * (s.Stand.Z - near.Z);
        var room = MaxDwarvesNear - _creatures.Count(c => c.Post is not null && Distance2(c, near) < DwarfReach * DwarfReach);
        foreach (var (spot, index) in city.Spots.Select((s, i) => (s, i))
            .Where(x => Far2(x.s) < DwarfReach * DwarfReach && Math.Abs(x.s.Stand.Y - near.Y) < 24).OrderBy(x => Far2(x.s)))
        {
            if (room <= 0) return;
            var look = DwarfAt(spot, index);
            if (look < 0 || _creatures.Any(c => c.Post == spot) || world.Peek(spot.Stand) is null) continue;
            var dwarf = AddDwarf(look, spot.Stand.X + 0.5, spot.Stand.Y, spot.Stand.Z + 0.5);
            dwarf.Post = spot;
            (dwarf.GoalX, dwarf.GoalZ) = (dwarf.X, dwarf.Z);
            dwarf.Yaw = Facing(dwarf, spot.Target.X + 0.5, spot.Target.Z + 0.5);
            dwarf.Timer = random.NextDouble() * 6;
            room--;
        }
    }

    /// <summary>Un Martelin de cette apparence : son numéro la dit, chez l'hôte comme chez les invités.</summary>
    public Creature AddDwarf(int look, double x, double y, double z)
    {
        while (_nextId % Martelins.Looks != look) _nextId++;
        return Add(Species.Martelin, x, y, z);
    }

    private static float Facing(Creature c, double x, double z) => (float)Math.Atan2(-(x - c.X), -(z - c.Z));

    /// <summary>Un Martelin vaque : il mine, forge, vend, boit ou se promène.</summary>
    private void Toil(World world, Creature c, DwarfSpot post, IReadOnlyList<Presence> players, double dt)
    {
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var visitor = Distance2(c, nearest) < 4.5 * 4.5 && Math.Abs(nearest.Y - c.Y) < 4;
        c.Timer -= dt;
        switch (post.Kind)
        {
            case DwarfSpotKind.Mine or DwarfSpotKind.Forge:
                // Au travail ; de temps en temps il souffle un peu.
                c.Yaw = Facing(c, post.Target.X + 0.5, post.Target.Z + 0.5);
                if (c.Timer <= 0)
                {
                    var rest = c.Anim == Anim.Travail && random.Next(3) == 0;
                    c.Anim = rest ? Anim.Repos : Anim.Travail;
                    c.Timer = rest ? 2 + random.NextDouble() * 3 : 6 + random.NextDouble() * 9;
                }
                break;
            case DwarfSpotKind.Etal:
                // Derrière son étal : il accueille le client, sinon il vante sa marchandise.
                c.Yaw = visitor ? Facing(c, nearest.X, nearest.Z) : Facing(c, post.Target.X + 0.5, post.Target.Z + 0.5);
                if (c.Timer <= 0)
                {
                    c.Anim = c.Anim == Anim.Repos && random.Next(2) == 0 ? Anim.Curieux : Anim.Repos;
                    c.Timer = c.Anim == Anim.Curieux ? 2 + random.NextDouble() * 2 : 3 + random.NextDouble() * 5;
                }
                break;
            case DwarfSpotKind.Repos:
                // Attablé à la taverne, une chope à la main, à causer.
                c.Yaw = Facing(c, post.Target.X + 0.5, post.Target.Z + 0.5);
                if (c.Timer <= 0)
                {
                    c.Anim = c.Anim == Anim.Sommeil && random.Next(3) == 0 ? Anim.Curieux : Anim.Sommeil;
                    c.Timer = c.Anim == Anim.Curieux ? 3 : 4 + random.NextDouble() * 8;
                }
                break;
            default:
                Wander(world, c, post, visitor ? nearest : null);
                break;
        }
        if (c.Anim != Anim.Marche) return;
        var speed = Creatures.Get(c.Species).Walk * dt;
        if (!Step(world, c, -Math.Sin(c.Yaw) * speed, -Math.Cos(c.Yaw) * speed)) (c.Anim, c.Timer) = (Anim.Repos, 1);
    }

    private void Wander(World world, Creature c, DwarfSpot post, Presence? visitor)
    {
        if (visitor is { } who)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Curieux, Facing(c, who.X, who.Z), 1.5);
            return;
        }
        double gx = c.GoalX - c.X, gz = c.GoalZ - c.Z;
        if (c.Anim == Anim.Marche)
        {
            c.Yaw = Facing(c, c.GoalX, c.GoalZ);
            if (gx * gx + gz * gz > 0.3 && c.Timer > 0) return;
            (c.Anim, c.Timer) = (Anim.Repos, 2 + random.NextDouble() * 4);
            return;
        }
        if (c.Timer > 0) return;
        // Un voisin désœuvré : on s'arrête pour parler.
        if (_creatures.FirstOrDefault(o => o != c && o.Post is not null && o.Anim != Anim.Marche && o.Anim != Anim.Travail &&
                (o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z) < 3 * 3 && Math.Abs(o.Y - c.Y) < 1) is { } friend && random.Next(2) == 0)
        {
            (c.Anim, c.Yaw, c.Timer) = (Anim.Curieux, Facing(c, friend.X, friend.Z), 3 + random.NextDouble() * 3);
            return;
        }
        c.GoalX = post.Stand.X + 0.5 + (random.NextDouble() - 0.5) * 8;
        c.GoalZ = post.Stand.Z + 0.5 + (random.NextDouble() - 0.5) * 8;
        (c.Anim, c.Timer) = (Anim.Marche, 6);
    }
}
