using System.Collections.Concurrent;

namespace Lumera.Core;

/// <summary>Le sanctuaire d'une divinité : le sol de son parvis est à (X, Ground, Z), sa façade regarde le sud.</summary>
public sealed record Shrine(int X, int Ground, int Z, God God = God.Dorrun)
{
    /// <summary>L'autel.</summary>
    public BlockPos Altar => At(TerrainGenerator.ShrineAltar(God));

    /// <summary>D'où part la colonne de lumière.</summary>
    public BlockPos Summit => At(TerrainGenerator.ShrineBeacon(God));

    private BlockPos At((int X, int Y, int Z) p) => new(X + p.X, Ground + p.Y, Z + p.Z);
}

/// <summary>
/// Les sanctuaires : pour chaque divinité, au plus un par grande région, dans son biome, loin des villages
/// et des autres sanctuaires. Chacun est dessiné par son plan (voir <see cref="ShrinePlan"/>).
/// Le même monde sur toutes les machines.
/// </summary>
public sealed partial class TerrainGenerator
{
    public const int ShrineCell = 1536;
    private const int ShrineMargin = 224, ShrineTries = 1600;
    /// <summary>Une fois un lieu acceptable trouvé, on cherche encore un peu mieux.</summary>
    private const int ShrineBetter = 200;
    /// <summary>L'écart minimal entre les centres de deux sanctuaires.</summary>
    private const int ShrineApart = 420;
    /// <summary>Pendant la recherche, on ne regarde que le terrain naturel.</summary>
    [ThreadStatic] private static int _searching;

    private readonly ConcurrentDictionary<(int, int, God), Shrine?> _shrines = new();

    /// <summary>Le sanctuaire de cette divinité dans cette grande région, ou null.</summary>
    public Shrine? ShrineIn(int cx, int cz, God god = God.Dorrun) =>
        Options.Structures ? _shrines.GetOrAdd((cx, cz, god), c => FindShrine(c.Item1, c.Item2, PlanOf(c.Item3))) : null;

    private static int ShrineIndex(int a) => (int)Math.Floor(a / (double)ShrineCell);

    /// <summary>Les sanctuaires (de toutes les divinités, ou d'une seule) des régions voisines de ce point.</summary>
    public IEnumerable<Shrine> ShrinesNear(double x, double z, int cells = 1, God? only = null)
    {
        var (cx, cz) = (ShrineIndex((int)Math.Floor(x)), ShrineIndex((int)Math.Floor(z)));
        for (var dz = -cells; dz <= cells; dz++)
        for (var dx = -cells; dx <= cells; dx++)
            foreach (var deity in Gods.All)
                if ((only is null || only == deity.God) && ShrineIn(cx + dx, cz + dz, deity.God) is { } shrine)
                    yield return shrine;
    }

    /// <summary>Le plus proche, en élargissant la recherche ; null dans un monde sans constructions.</summary>
    public Shrine? NearestShrine(double x, double z, God god = God.Dorrun)
    {
        for (var cells = 1; cells <= 4; cells += 1)
            if (ShrinesNear(x, z, cells, god).MinBy(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)) is { } found)
                return found;
        return null;
    }

    /// <summary>Le sanctuaire de la région de cette colonne, avec son plan, pour chaque divinité.</summary>
    private IEnumerable<(ShrinePlan Plan, Shrine Shrine)> ShrinesAt(int x, int z)
    {
        foreach (var plan in Plans)
            if (ShrineIn(ShrineIndex(x), ShrineIndex(z), plan.God) is { } shrine)
                yield return (plan, shrine);
    }

    /// <summary>Vrai sur l'emprise d'un sanctuaire au sol, élargie de <paramref name="margin"/> blocs.</summary>
    public bool NearShrine(int x, int z, int margin) =>
        ShrinesAt(x, z).Any(a => a.Plan.OnLand && a.Plan.Footprint.Covers(x - a.Shrine.X, z - a.Shrine.Z, margin));

    private bool ShrineView(int x, int z, int extra = 0) =>
        ShrinesAt(x, z).Any(a => a.Plan.View(x - a.Shrine.X, z - a.Shrine.Z, extra));

    /// <summary>Là où aucun arbre ne pousse.</summary>
    private bool ShrineKeepsClear(int x, int z) =>
        ShrinesAt(x, z).Any(a => a.Plan.OnLand && a.Plan.KeepsClear(x - a.Shrine.X, z - a.Shrine.Z));

    private int ShrineSlope(int x, int z, int ground)
    {
        foreach (var (plan, s) in ShrinesAt(x, z))
            if (plan.Slope(this, s, x, z, ground) is > 0 and var slope) return slope;
        return 0;
    }

    private Shrine? FindShrine(int cx, int cz, ShrinePlan plan)
    {
        _searching++;
        try
        {
            Shrine? best = null;
            var bestScore = double.MinValue;
            var stop = ShrineTries;
            // Dorrun garde sa graine d'origine : ses sanctuaires ne bougent pas.
            var salt = plan.God == God.Dorrun ? 300 : 320 + 10 * (int)plan.God;
            for (var i = 0; i < stop; i++)
            {
                var r = Noise.Hash(Seed + salt, cx, i, cz);
                // La marge garde toute l'emprise dans sa région.
                var x = cx * ShrineCell + ShrineMargin + (int)(r % (ShrineCell - 2 * ShrineMargin));
                var z = cz * ShrineCell + ShrineMargin + (int)((r >> 16) % (ShrineCell - 2 * ShrineMargin));
                // Pas sous les pieds de ceux qui arrivent : le voyage fait partie du lieu.
                if ((long)x * x + (long)z * z < 500 * 500) continue;
                if (plan.Site(this, x, z) is not var (px, ground, pz, score) || score <= bestScore) continue;
                if (!ApartFromEarlier(cx, cz, plan.God, px, pz) || !plan.Accepts(this, px, ground, pz)) continue;
                if (best is null) stop = Math.Min(ShrineTries, i + ShrineBetter);
                (best, bestScore) = (new(px, ground, pz, plan.God), score);
                if (score > plan.GoodEnough) break;
            }
            return best;
        }
        finally { _searching--; }
    }

    /// <summary>Une divinité laisse la place à celles qui la précèdent : aucune ne se chevauche.</summary>
    private bool ApartFromEarlier(int cx, int cz, God god, int x, int z)
    {
        for (var other = God.Dorrun; other < god; other++)
            if (ShrineIn(cx, cz, other) is { } s && Math.Abs(s.X - x) < ShrineApart && Math.Abs(s.Z - z) < ShrineApart)
                return false;
        return true;
    }

    /// <summary>Ni village, ni lieu rare, ni profondeurs à proximité.</summary>
    private bool ShrineAlone(int x, int z, int villages = 190, int rare = 140, int deep = 80)
    {
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
        for (var vz = Cell(z - villages - 70, VillageCell); vz <= Cell(z + villages + 70, VillageCell); vz++)
        for (var vx = Cell(x - villages - 70, VillageCell); vx <= Cell(x + villages + 70, VillageCell); vx++)
            // Les villages du ciel sont bien au-dessus du sommet.
            if (VillageSite(vx, vz) is { People: not People.Airan } v && Math.Abs(v.X - x) < villages && Math.Abs(v.Z - z) < villages)
                return false;
        if (Math.Abs(x - WorldTree.X) < 240 && Math.Abs(z - WorldTree.Z) < 240) return false;
        for (var rz = Cell(z - rare - 20, RareCell); rz <= Cell(z + rare + 20, RareCell); rz++)
        for (var rx = Cell(x - rare - 20, RareCell); rx <= Cell(x + rare + 20, RareCell); rx++)
            if (RareIn(rx, rz) is { } place && Math.Abs(place.X - x) < rare && Math.Abs(place.Z - z) < rare)
                return false;
        return !NearLair(x, z, rare - LairReach) && !NearDeep(x, z, deep) && !NearDeep(x, z - 40, deep - 20);
    }

    private void DressShrineLands(Chunk chunk, int ox, int oz, int[] ground)
    {
        foreach (var (plan, s) in ShrinesAt(ox, oz))
        {
            var zone = plan.Zone;
            if (!plan.ShapesLand || ox + 15 < s.X + zone.MinX || ox > s.X + zone.MaxX ||
                oz + 15 < s.Z + zone.MinZ || oz > s.Z + zone.MaxZ) continue;
            plan.Dress(this, s, chunk, ox, oz, ground);
        }
    }

    private void PlaceShrines(Chunk chunk, int ox, int oz, int[] ground)
    {
        foreach (var (plan, s) in ShrinesAt(ox, oz))
            PlaceShrine(plan, s, chunk, ox, oz, ground);
    }

    private static void PlaceShrine(ShrinePlan plan, Shrine s, Chunk chunk, int ox, int oz, int[] ground)
    {
        var box = plan.Footprint;
        if (ox + 15 < s.X + box.MinX || ox > s.X + box.MaxX || oz + 15 < s.Z + box.MinZ || oz > s.Z + box.MaxZ) return;
        var g = s.Ground;
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int lx = ox + x - s.X, lz = oz + z - s.Z;
            if (!box.Covers(lx, lz)) continue;
            var terrain = ground[z * 16 + x];
            // Des fondations pleines jusqu'au terrain : rien ne flotte dans les creux.
            if (plan.Cell(lx, 0, lz) != ShrinePlan.Keep)
                for (var y = Math.Max(1, Math.Min(terrain, g) - 3); y < g; y++)
                    if (plan.Foundation(lx, y - g, lz) is { } under)
                        chunk.Set(x, y, z, under);
            for (var y = box.MinY; y <= box.MaxY; y++)
                if (plan.Cell(lx, y, lz) is var b and not ShrinePlan.Keep)
                    chunk.Set(x, g + y, z, (Block)b);
            plan.Column(chunk, x, z, lx, lz, terrain, g);
            ground[z * 16 + x] = plan.Shade(lx, lz, terrain, g);
        }
        foreach (var (lx, y, lz, loot) in plan.Chests)
            Treasure(chunk, ox, oz, s.X + lx, g + y, s.Z + lz, loot);
    }

    /// <summary>La hauteur sous laquelle il fait sombre : celle du terrain, ou la voûte d'un sanctuaire.</summary>
    public int ShadeHeightAt(int x, int z)
    {
        var height = HeightAt(x, z);
        foreach (var (plan, s) in ShrinesAt(x, z))
            if (plan.Footprint.Covers(x - s.X, z - s.Z))
                return plan.Shade(x - s.X, z - s.Z, height, s.Ground);
        return height;
    }
}
