namespace Lumera.Core;

/// <summary>Le pays d'un golem-montagne : de grands prés dégagés, où il tourne lentement.</summary>
public sealed record GolemSite(int X, int Z);

public sealed partial class TerrainGenerator
{
    private const int GolemCell = 640;
    /// <summary>Le rayon de sa ronde, et le terrain qu'il lui faut autour de son centre.</summary>
    public const int GolemRound = 28, GolemLand = 72;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), GolemSite?> _golems = new();

    /// <summary>Le golem de cette grande case, ou null s'il n'y a pas de terrain assez dégagé.</summary>
    public GolemSite? GolemIn(int gx, int gz) => _golems.GetOrAdd((gx, gz), c => SearchGolem(c.Item1, c.Item2));

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), Task> _golemSearches = new();

    /// <summary>
    /// La même réponse sans faire attendre le jeu : la recherche d'un terrain se fait à part, et l'on
    /// répond null tant qu'elle n'est pas finie.
    /// </summary>
    public GolemSite? GolemKnown(int gx, int gz)
    {
        if (_golems.TryGetValue((gx, gz), out var known)) return known;
        _golemSearches.GetOrAdd((gx, gz), c => Task.Run(() => GolemIn(c.Item1, c.Item2)));
        return null;
    }

    public static int GolemIndex(double a) => (int)Math.Floor(a / GolemCell);

    private GolemSite? SearchGolem(int gx, int gz)
    {
        for (var i = 0; i < 160; i++)
        {
            var h = Noise.Hash(Seed + 160, gx, i, gz);
            var x = gx * GolemCell + 110 + (int)(h % (GolemCell - 220));
            var z = gz * GolemCell + 110 + (int)((h >> 20) % (GolemCell - 220));
            if (GolemFits(x, z)) return new(x, z);
        }
        return null;
    }

    /// <summary>Un sol sec et à peu près plat, loin des villages, des sanctuaires et des lieux rares.</summary>
    private bool GolemFits(int x, int z)
    {
        var level = NaturalHeight(x, z);
        if (level <= WorldConst.SeaLevel + 2 || level >= 240) return false;
        // Un premier coup d'œil au loin écarte vite les mauvais endroits.
        foreach (var (ax, az) in (ReadOnlySpan<(int, int)>)[(-36, 0), (36, 0), (0, -36), (0, 36)])
            if (Math.Abs(NaturalHeight(x + ax, z + az) - level) > 14) return false;
        // Quelques arbres ou un coin de brume ne le gênent pas ; l'eau, les falaises et la jungle, si.
        var rough = 0;
        for (var dz = -GolemLand; dz <= GolemLand; dz += 18)
        for (var dx = -GolemLand; dx <= GolemLand; dx += 18)
        {
            int px = x + dx, pz = z + dz, h = NaturalHeight(px, pz);
            if (Math.Abs(h - level) > (Math.Max(Math.Abs(dx), Math.Abs(dz)) <= 54 ? 17 : 30) || h <= WorldConst.SeaLevel) return false;
            if (Canyon(px, pz) > 0.2 || Mist(px, pz) > 0.2 || Lake(px, pz) > 0.3 || IsJungle(px, pz, h)) rough++;
        }
        if (rough > 14) return false;
        if (!Options.Structures) return true;
        if (NearRare(x, z, GolemLand + 16) || Math.Abs(x - WorldTree.X) < 260 && Math.Abs(z - WorldTree.Z) < 260) return false;
        // Sa ronde ne traverse pas l'antre d'une légendaire.
        if (LegendLairs.Any(l => Math.Abs(l.X - x) < LegendEdge + GolemLand && Math.Abs(l.Z - z) < LegendEdge + GolemLand)) return false;
        const int clear = GolemLand + 48;
        if (ShrinesNear(x, z).Any(s => Math.Abs(s.X - x) < clear + 40 && Math.Abs(s.Z - z) < clear + 40)) return false;
        int vx = (int)Math.Floor(x / (double)VillageCell), vz = (int)Math.Floor(z / (double)VillageCell);
        for (var oz = -1; oz <= 1; oz++)
        for (var ox = -1; ox <= 1; ox++)
            if (VillageIn(vx + ox, vz + oz) is { } v && v.People != People.Airan && Math.Abs(v.X - x) < clear && Math.Abs(v.Z - z) < clear)
                return false;
        return true;
    }
}

public sealed partial class Wildlife
{
    /// <summary>Jusqu'où on voit (et fait vivre) un golem.</summary>
    public const int GolemSight = 420;

    /// <summary>La distance d'où l'on voit une bête : les géants se voient de loin.</summary>
    public static int SeenFrom(Species s) => s switch
    {
        Species.GolemMontagne => GolemSight + 30, _ when Creatures.IsLegend(s) => LegendSight + 20, Species.Dragon => (int)GreatSight + 20, Species.Baleine => 190, Species.TortueMontagne => 110, _ => IsBoss(s) ? 100 : 72,
    };

    /// <summary>Un golem par pays de golem, à sa place d'après l'heure : la même d'une partie à l'autre.</summary>
    private void SummonGolem(World world, Presence near)
    {
        var generator = world.Generator;
        int gx = TerrainGenerator.GolemIndex(near.X), gz = TerrainGenerator.GolemIndex(near.Z);
        for (var oz = -1; oz <= 1; oz++)
        for (var ox = -1; ox <= 1; ox++)
        {
            if (generator.GolemKnown(gx + ox, gz + oz) is not { } site ||
                Math.Abs(site.X - near.X) > GolemSight - 60 || Math.Abs(site.Z - near.Z) > GolemSight - 60 ||
                _creatures.Any(c => c.Species == Species.GolemMontagne && c.AnchorX == site.X && c.AnchorZ == site.Z)) continue;
            AddGolem(generator, site, _clock() / 1000.0 * Creatures.Get(Species.GolemMontagne).Walk / TerrainGenerator.GolemRound % Math.Tau);
        }
    }

    /// <summary>Pose un golem sur sa ronde, à cet angle.</summary>
    public Creature AddGolem(TerrainGenerator generator, GolemSite site, double angle)
    {
        var c = Add(Species.GolemMontagne, site.X, 0, site.Z);
        (c.AnchorX, c.AnchorZ, c.Cycle, c.Anim, c.Timer) = (site.X, site.Z, angle, Anim.Marche, 60 + random.NextDouble() * 60);
        Round(c, angle);
        c.Y = Footing(generator, c);
        return c;
    }

    private static void Round(Creature c, double angle)
    {
        c.X = c.AnchorX + Math.Cos(angle) * TerrainGenerator.GolemRound;
        c.Z = c.AnchorZ + Math.Sin(angle) * TerrainGenerator.GolemRound;
        // La tête (vers -Z) dans le sens de la marche.
        c.Yaw = (float)Math.IEEERemainder(Math.PI - angle, Math.Tau);
    }

    /// <summary>La hauteur moyenne du sol sous ses deux poings et ses deux pieds.</summary>
    private static double Footing(TerrainGenerator generator, Creature c)
    {
        double cos = Math.Cos(c.Yaw), sin = Math.Sin(c.Yaw), sum = 0;
        foreach (var (x, z) in (ReadOnlySpan<(int, int)>)[(-27, -24), (27, -24), (-16, 29), (16, 29)])
            sum += generator.HeightAt((int)Math.Floor(c.X + x * cos + z * sin), (int)Math.Floor(c.Z - x * sin + z * cos)) + 1;
        return sum / 4;
    }

    /// <summary>
    /// Sa ronde : il marche une minute ou deux, puis s'arrête et regarde. Il ne se heurte à rien et rien
    /// ne le bloque ; son sol est celui du relief, même là où le monde n'est pas encore chargé.
    /// </summary>
    private void Stroll(World world, Creature c, double dt)
    {
        c.Timer -= dt;
        if (c.Timer <= 0)
        {
            c.Anim = c.Anim == Anim.Marche ? Anim.Repos : Anim.Marche;
            c.Timer = c.Anim == Anim.Marche ? 60 + random.NextDouble() * 60 : 20 + random.NextDouble() * 20;
        }
        if (c.Anim != Anim.Marche) return;
        c.Cycle += dt * Creatures.Get(c.Species).Walk / TerrainGenerator.GolemRound;
        Round(c, c.Cycle);
        // Il monte et descend sans à-coups.
        var ground = Footing(world.Generator, c);
        c.Y += Math.Clamp(ground - c.Y, -0.4 * dt, 0.4 * dt);
    }
}
