using System.Collections.Concurrent;

namespace Lumera.Core;

/// <summary>Le sanctuaire d'une divinité : le sol de son parvis est à (X, Ground, Z), sa façade regarde le sud.</summary>
public sealed record Shrine(int X, int Ground, int Z)
{
    /// <summary>L'autel, au fond de la grande salle.</summary>
    public BlockPos Altar => new(X + DorrunPlan.AltarX, Ground + DorrunPlan.AltarY, Z + DorrunPlan.AltarZ);

    /// <summary>D'où part la colonne de lumière : le cristal du sommet.</summary>
    public BlockPos Summit => new(X, Ground + DorrunPlan.SummitY, Z + DorrunPlan.SummitZ);
}

/// <summary>
/// Le sanctuaire de Dorrun, le Dormeur de pierre : au plus un par grande région, loin des villages,
/// posé sur un terrain sec et presque plat. Le même monde sur toutes les machines.
/// </summary>
public sealed partial class TerrainGenerator
{
    public const int ShrineCell = 1536;
    private const int ShrineMargin = 224, ShrineTries = 1600;
    /// <summary>Une fois un lieu acceptable trouvé, on cherche encore un peu mieux.</summary>
    private const int ShrineBetter = 200;
    /// <summary>Pendant la recherche, on ne regarde que le terrain naturel.</summary>
    [ThreadStatic] private static int _searching;

    private readonly ConcurrentDictionary<(int, int), Shrine?> _shrines = new();

    /// <summary>Le sanctuaire de cette grande région, ou null.</summary>
    public Shrine? ShrineIn(int cx, int cz) =>
        Options.Structures ? _shrines.GetOrAdd((cx, cz), c => FindShrine(c.Item1, c.Item2)) : null;

    private static int ShrineIndex(int a) => (int)Math.Floor(a / (double)ShrineCell);

    /// <summary>Les sanctuaires des régions voisines de ce point.</summary>
    public IEnumerable<Shrine> ShrinesNear(double x, double z, int cells = 1)
    {
        var (cx, cz) = (ShrineIndex((int)Math.Floor(x)), ShrineIndex((int)Math.Floor(z)));
        for (var dz = -cells; dz <= cells; dz++)
        for (var dx = -cells; dx <= cells; dx++)
            if (ShrineIn(cx + dx, cz + dz) is { } shrine)
                yield return shrine;
    }

    /// <summary>Le plus proche, en élargissant la recherche ; null dans un monde sans constructions.</summary>
    public Shrine? NearestShrine(double x, double z)
    {
        for (var cells = 1; cells <= 4; cells += 1)
            if (ShrinesNear(x, z, cells).MinBy(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)) is { } found)
                return found;
        return null;
    }

    /// <summary>Vrai sur l'emprise d'un sanctuaire, élargie de <paramref name="margin"/> blocs.</summary>
    public bool NearShrine(int x, int z, int margin) =>
        ShrineIn(ShrineIndex(x), ShrineIndex(z)) is { } s &&
        x - s.X >= DorrunPlan.MinX - margin && x - s.X <= DorrunPlan.MaxX + margin &&
        z - s.Z >= DorrunPlan.MinZ - margin && z - s.Z <= DorrunPlan.MaxZ + margin;

    /// <summary>La longue trouée devant le parvis : aucun arbre ne cache le géant à qui arrive par le sud.</summary>
    private bool ShrineView(int x, int z, int extra = 0) =>
        ShrineIn(ShrineIndex(x), ShrineIndex(z)) is { } s &&
        z - s.Z > DorrunPlan.MaxZ && z - s.Z < 150 + extra * 3 && Math.Abs(x - s.X) < 22 + extra + (z - s.Z - DorrunPlan.MaxZ) / 5;

    private Shrine? FindShrine(int cx, int cz)
    {
        _searching++;
        try
        {
            Shrine? best = null;
            var bestScore = double.MinValue;
            var stop = ShrineTries;
            for (var i = 0; i < stop; i++)
            {
                var r = Noise.Hash(Seed + 300, cx, i, cz);
                // La marge garde toute l'emprise dans sa région.
                var x = cx * ShrineCell + ShrineMargin + (int)(r % (ShrineCell - 2 * ShrineMargin));
                var z = cz * ShrineCell + ShrineMargin + (int)((r >> 16) % (ShrineCell - 2 * ShrineMargin));
                // Pas sous les pieds de ceux qui arrivent : le voyage fait partie du lieu.
                if ((long)x * x + (long)z * z < 500 * 500) continue;
                if (ShrineGround(x, z) is not var (ground, score) || score <= bestScore) continue;
                if (!OpenSky(x, ground, z) || !Alone(x, z)) continue;
                if (best is null) stop = Math.Min(ShrineTries, i + ShrineBetter);
                (best, bestScore) = (new(x, ground, z), score);
                // Une vraie montagne derrière et un parvis presque plat : inutile de chercher plus.
                if (score > 14) break;
            }
            return best;
        }
        finally { _searching--; }
    }

    /// <summary>
    /// La hauteur du parvis si le terrain s'y prête (sec, sans ravin ni brume) et l'intérêt du lieu :
    /// mieux vaut un relief qui monte déjà derrière et un devant peu accidenté.
    /// </summary>
    private (int Ground, double Score)? ShrineGround(int x, int z)
    {
        // Le devant d'abord, là où l'on marche : on rejette vite la plupart des essais.
        int sum = 0, low = int.MaxValue, high = int.MinValue, count = 0;
        for (var dz = 10; dz <= 46; dz += 18)
        for (var dx = -28; dx <= 28; dx += 14)
        {
            var h = NaturalHeight(x + dx, z + dz);
            (sum, low, high, count) = (sum + h, Math.Min(low, h), Math.Max(high, h), count + 1);
            if (high - low > 30) return null;
        }
        var ground = sum / count;
        // Le sommet (105 blocs au-dessus) reste sous les îles du ciel.
        if (ground is < 195 or > 222) return null;
        if (low < ground - 17 || high > ground + 17) return null;
        double behind = 0, rough = 0;
        int far = 0, near = 0;
        for (var dz = -88; dz <= 108; dz += 14)
        for (var dx = -70; dx <= 70; dx += 14)
        {
            int px = x + dx, pz = z + dz, h = NaturalHeight(px, pz), rel = h - ground;
            var court = dz >= -16 && dz <= DorrunPlan.MaxZ && Math.Abs(dx) <= 48;
            if (rel > 66 || court && rel is < -24 or > 38 || Math.Abs(dx) <= 48 && dz >= -60 && dz <= DorrunPlan.MaxZ && rel < -36) return null;
            // L'eau, les canyons, la brume et la jungle : seulement là où l'on bâtit.
            if (Math.Abs(dx) <= 56 && dz >= -74 && dz <= 66 &&
                (h <= WorldConst.SeaLevel + 1 || Canyon(px, pz) > 0.3 || Mist(px, pz) > 0.3 || Lake(px, pz) > 0.3 || IsJungle(px, pz)))
                return null;
            if (dz < -30) (behind, far) = (behind + rel, far + 1);
            else if (court) (rough, near) = (rough + Math.Abs(rel), near + 1);
        }
        return (ground, behind / far - 1.5 * rough / near);
    }

    /// <summary>Aucune île du ciel au-dessus des pics.</summary>
    private bool OpenSky(int x, int ground, int z)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(z - 140); cz <= Cell(z + 120); cz++)
        for (var cx = Cell(x - 120); cx <= Cell(x + 120); cx++)
            if (IslandIn(cx, cz) is { } i && i.Top - i.Depth - 10 < ground + DorrunPlan.MaxY + 4 &&
                Math.Abs(i.X - x) < i.Radius + 66 && Math.Abs(i.Z - z) < i.Radius + 78)
                return false;
        return true;
    }

    /// <summary>Ni village, ni lieu rare, ni profondeurs à proximité.</summary>
    private bool Alone(int x, int z)
    {
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
        for (var vz = Cell(z - 260, VillageCell); vz <= Cell(z + 260, VillageCell); vz++)
        for (var vx = Cell(x - 260, VillageCell); vx <= Cell(x + 260, VillageCell); vx++)
            // Les villages du ciel sont bien au-dessus du sommet.
            if (VillageIn(vx, vz) is { People: not People.Airan } v && Math.Abs(v.X - x) < 190 && Math.Abs(v.Z - z) < 190)
                return false;
        if (Math.Abs(x - WorldTree.X) < 240 && Math.Abs(z - WorldTree.Z) < 240) return false;
        for (var rz = Cell(z - 160, RareCell); rz <= Cell(z + 160, RareCell); rz++)
        for (var rx = Cell(x - 160, RareCell); rx <= Cell(x + 160, RareCell); rx++)
            if (RareIn(rx, rz) is { } rare && Math.Abs(rare.X - x) < 140 && Math.Abs(rare.Z - z) < 140)
                return false;
        return !NearDeep(x, z, 80) && !NearDeep(x, z - 40, 60);
    }

    private void PlaceShrine(Chunk chunk, int ox, int oz, int[] ground)
    {
        if (ShrineIn(ShrineIndex(ox), ShrineIndex(oz)) is not { } s) return;
        if (ox + 15 < s.X + DorrunPlan.MinX || ox > s.X + DorrunPlan.MaxX ||
            oz + 15 < s.Z + DorrunPlan.MinZ || oz > s.Z + DorrunPlan.MaxZ) return;
        var plan = DorrunPlan.Instance;
        var g = s.Ground;
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int lx = ox + x - s.X, lz = oz + z - s.Z;
            if (!DorrunPlan.Covers(lx, lz)) continue;
            var terrain = ground[z * 16 + x];
            // Des fondations pleines jusqu'au terrain : rien ne flotte dans les creux.
            if (plan[lx, 0, lz] != DorrunPlan.Keep)
                for (var y = Math.Max(1, Math.Min(terrain, g) - 3); y < g; y++)
                    chunk.Set(x, y, z, DorrunPlan.Rock(lx, y - g, lz));
            for (var y = DorrunPlan.MinY; y <= DorrunPlan.MaxY; y++)
                if (plan[lx, y, lz] is var b and not DorrunPlan.Keep)
                    chunk.Set(x, g + y, z, (Block)b);
            // Le puits de lumière perce la montagne jusqu'au jour, couvert d'une verrière.
            if (plan.IsShaft(lx, lz))
            {
                for (var y = g + 20; y < terrain; y++) chunk.Set(x, y, z, Block.Air);
                if (terrain > g + 26) chunk.Set(x, terrain, z, Block.Verre);
            }
            // Sous la montagne, le jour n'entre pas : les lampes font la lumière.
            ground[z * 16 + x] = plan.Shade(lx, lz, terrain, g);
        }
        foreach (var (lx, y, lz, loot) in DorrunPlan.Chests)
            Treasure(chunk, ox, oz, s.X + lx, g + y, s.Z + lz, loot);
    }

    /// <summary>La hauteur sous laquelle il fait sombre : celle du terrain, ou la voûte d'un sanctuaire.</summary>
    public int ShadeHeightAt(int x, int z)
    {
        var height = HeightAt(x, z);
        if (ShrineIn(ShrineIndex(x), ShrineIndex(z)) is not { } s) return height;
        int lx = x - s.X, lz = z - s.Z;
        return DorrunPlan.Covers(lx, lz) ? DorrunPlan.Instance.Shade(lx, lz, height, s.Ground) : height;
    }
}
