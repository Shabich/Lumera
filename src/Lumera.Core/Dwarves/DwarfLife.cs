namespace Lumera.Core;

public sealed partial class Creature
{
    /// <summary>Un Martelin : le lieu de la cité où il travaille ou se promène.</summary>
    internal DwarfSpot? Post;
    /// <summary>Jusqu'à quand il en veut à celui qui casse sa cité (temps des chariots).</summary>
    internal double SulkUntil;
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
        if (city.Deep)
        {
            SettleSociety(world, city, near);
            return;
        }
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

    // ----- La cité cachée : ses habitants ont leur vie, on ne fait que montrer les plus proches. -----

    /// <summary>Les numéros réservés aux habitants : on en déduit, chez l'hôte comme chez l'invité, qui est qui.</summary>
    private const int CitizenBase = Martelins.Looks * 70_000_000;
    private const int Slots = 128;

    /// <summary>L'habitant que montre cette créature, ou -1 (un Martelin de la première cité, une bête).</summary>
    public static int CitizenOf(int creatureId) =>
        creatureId >= CitizenBase ? (creatureId - CitizenBase) / Martelins.Looks % Slots : -1;

    private static int CitizenId(DwarfCity city, Citizen c) =>
        CitizenBase + ((Noise.Hash(city.Key, 0, 0, 9) % 256 is var tag ? (int)tag : 0) * Slots + c.Index) * Martelins.Looks + c.Look;

    private void SettleSociety(World world, DwarfCity city, Presence near)
    {
        var society = DwarfSociety.Of(city);
        var time = world.SailTime;
        var room = MaxDwarvesNear - _creatures.Count(c => CitizenOf(c.Id) >= 0 && Distance2(c, near) < DwarfReach * DwarfReach);
        var around = new List<(double Far, Citizen Who, DwarfState State)>();
        foreach (var citizen in society.Citizens)
        {
            var state = society.At(citizen.Index, time);
            var far = (state.X - near.X) * (state.X - near.X) + (state.Z - near.Z) * (state.Z - near.Z);
            if (far < DwarfReach * DwarfReach && Math.Abs(state.Y - near.Y) < 24) around.Add((far, citizen, state));
        }
        foreach (var (_, citizen, state) in around.OrderBy(a => a.Far))
        {
            if (room <= 0) return;
            var id = CitizenId(city, citizen);
            if (_creatures.Any(c => c.Id == id)) continue;
            _creatures.Add(new Creature
            {
                Id = id, Species = Species.Martelin, X = state.X, Y = state.Y, Z = state.Z, Yaw = state.Yaw,
                Home = null,
            });
            room--;
        }
    }

    /// <summary>Un habitant suit sa journée ; il se tourne vers un visiteur, ou s'arrête pour se fâcher.</summary>
    private void LiveCitizen(World world, Creature c, int citizen, IReadOnlyList<Presence> players, double dt)
    {
        if (world.Generator.DwarfCityAt(c.X, c.Y, c.Z) is not { Deep: true } city) return;
        var state = DwarfSociety.Of(city).At(citizen, world.SailTime);
        var nearest = players.OrderBy(p => Distance2(c, p)).First();
        var close = Distance2(c, nearest) < 4.5 * 4.5 && Math.Abs(nearest.Y - c.Y) < 4;
        if (world.SailTime < c.SulkUntil)
        {
            (c.Anim, c.Yaw) = (Anim.Riposte, Facing(c, nearest.X, nearest.Z));
            return;
        }
        // Après une halte, il presse le pas pour rattraper sa journée ; trop loin, il y est déjà.
        double dx = state.X - c.X, dy = state.Y - c.Y, dz = state.Z - c.Z;
        var gap = Math.Sqrt(dx * dx + dz * dz);
        var step = DwarfSociety.Speed * 2 * dt;
        var behind = gap > step && gap < 24;
        if (behind) (c.X, c.Y, c.Z) = (c.X + dx / gap * step, c.Y + dy * step / gap, c.Z + dz / gap * step);
        else (c.X, c.Y, c.Z) = (state.X, state.Y, state.Z);
        c.Yaw = behind && !state.Walking ? (float)Math.Atan2(-dx, -dz) : state.Yaw;
        c.Anim = state.Walking || behind ? Anim.Marche : state.Deed switch
        {
            DwarfDeed.Mine or DwarfDeed.Forge or DwarfDeed.Cultive or DwarfDeed.Depose or DwarfDeed.Charge => Anim.Travail,
            DwarfDeed.Repas or DwarfDeed.Taverne => Anim.Sommeil,
            DwarfDeed.Promenade => Anim.Curieux,
            _ => Anim.Repos,
        };
        // Un visiteur : ceux qui ne sont pas à la peine le regardent.
        if (close && !state.Walking && !behind && state.Deed is DwarfDeed.Vend or DwarfDeed.Attend or DwarfDeed.Promenade)
            (c.Anim, c.Yaw) = (Anim.Curieux, Facing(c, nearest.X, nearest.Z));
    }

    /// <summary>Vrai pour les blocs qui sont l'ouvrage des Martelins : les casser les fâche.</summary>
    public static bool IsDwarfWork(Block b) =>
        b is >= Block.PierreForgee and <= Block.Cadran or >= Block.EtaiMine and <= Block.TasMinerai && b is not (Block.Houille or Block.FilonCuivre or Block.FilonOr or Block.TasMinerai)
        || Rails.Is(b) || Beds.IsPart(b);

    /// <summary>Quelqu'un casse la cité : ceux qui sont à portée de voix le prennent mal. Vrai si quelqu'un l'a vu.</summary>
    public bool Upset(World world, BlockPos at, Block broken)
    {
        if (!IsDwarfWork(broken) || world.Generator.DwarfCityAt(at.X, at.Y, at.Z) is not { Deep: true }) return false;
        var seen = false;
        foreach (var c in _creatures)
            if (CitizenOf(c.Id) >= 0 && Math.Abs(c.X - at.X) < 12 && Math.Abs(c.Z - at.Z) < 12 && Math.Abs(c.Y - at.Y) < 6)
            {
                c.SulkUntil = world.SailTime + 12;
                seen = true;
            }
        return seen;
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
