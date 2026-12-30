using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// L'eau et la lave qui coulent. Une « source » est le bloc d'eau (ou de lave) ordinaire ; les blocs
/// « coulants » portent un niveau (1 près de la source, puis de plus en plus bas) ou « tombent ».
/// </summary>
public static class Fluids
{
    /// <summary>Jusqu'où le liquide s'étale depuis une source.</summary>
    public const int WaterReach = 7, LavaReach = 3;

    public static bool IsWaterFlow(Block? b) => b is >= Block.EauCoulante and <= Block.EauChute;
    public static bool IsLavaFlow(Block? b) => b is >= Block.LaveCoulante and <= Block.LaveChute;
    public static bool IsFlow(Block? b) => IsWaterFlow(b) || IsLavaFlow(b);
    public static bool IsLava(Block? b) => b == Block.Lave || IsLavaFlow(b);
    public static bool IsWaterSource(Block? b) => b == Block.Eau || Blocks.IsAquatic(b);

    /// <summary>Ce qu'un liquide peut envahir : l'air et les petites plantes. Cultures et torches l'arrêtent.</summary>
    public static bool Washable(Block? b) => b == Block.Air || b is { } x && Rules.IsDecor(x);

    /// <summary>Niveau d'un bloc coulant (1 = près de la source) ; 0 pour une source ou une chute.</summary>
    public static int Level(Block b) =>
        b >= Block.EauCoulante && b < Block.EauChute ? b - Block.EauCoulante + 1 :
        b >= Block.LaveCoulante && b < Block.LaveChute ? b - Block.LaveCoulante + 1 : 0;

    /// <summary>La part de la case remplie, de 0 à 1.</summary>
    public static float Height(Block? b)
    {
        if (b is not { } x || !Blocks.IsWater(x) && !IsLava(x)) return 0;
        var level = Level(x);
        return level == 0 ? 1 : 1 - level / (float)((IsLava(x) ? LavaReach : WaterReach) + 1);
    }

    /// <summary>Vrai si ce point (à la hauteur <paramref name="y"/>) est dans l'eau.</summary>
    public static bool Covers(Block? b, double y) => Blocks.IsWater(b) && y - Math.Floor(y) < Height(b);

    private static readonly (int X, int Z)[] Around = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    /// <summary>Le courant à cet endroit : vers l'eau plus basse. Nul dans une source ou une chute.</summary>
    public static Vector2 Current(Func<BlockPos, Block?> blockAt, BlockPos p)
    {
        if (blockAt(p) is not { } here || !IsWaterFlow(here) || here == Block.EauChute) return default;
        var flow = Vector2.Zero;
        foreach (var (x, z) in Around)
        {
            var there = blockAt(p.Offset(x, 0, z));
            var difference = IsWaterFlow(there) && there != Block.EauChute ? Level(there!.Value) - Level(here)
                : IsWaterSource(there) ? -Level(here) : 0;
            flow += new Vector2(x, z) * difference;
        }
        return flow == Vector2.Zero ? flow : Vector2.Normalize(flow);
    }

    internal static IEnumerable<BlockInfo> Build()
    {
        for (var b = Block.EauCoulante; b <= Block.EauChute; b++)
            yield return new(b, "Eau", "Elle coule.", Shape.Liquid, false, false, false, Tile.Eau, Tile.Eau, Tile.Eau);
        for (var b = Block.LaveCoulante; b <= Block.LaveChute; b++)
            yield return new(b, "Lave", "Elle coule. Brûlante.", Shape.Liquid, false, false, false, Tile.Lave, Tile.Lave, Tile.Lave);
    }
}

/// <summary>
/// Fait couler les liquides. Rien ne bouge tout seul : seules les cases touchées par un changement
/// (et de proche en proche) sont recalculées, si bien que les mers et les cascades d'origine restent en place.
/// Chaque case regarde ses voisines pour savoir ce qu'elle doit contenir.
/// </summary>
public sealed class FluidSim(World world)
{
    public const double WaterDelay = 0.25, LavaDelay = 1.5;
    /// <summary>Cases recalculées au plus à chaque appel : une grosse inondation s'étale sur plusieurs images.</summary>
    public const int PerTick = 96;
    private const int MaxPending = 20_000;

    private sealed class Line(double delay)
    {
        public readonly double Delay = delay;
        public readonly Queue<(double Due, BlockPos At)> Queue = new();
        public readonly HashSet<BlockPos> Waiting = [];
    }

    private readonly Line _water = new(WaterDelay), _lava = new(LavaDelay);
    /// <summary>Cases en attente dans un chunk qui n'est pas chargé : elles reprendront à son retour.</summary>
    private readonly Dictionary<ChunkPos, List<(BlockPos At, bool Lava)>> _asleep = [];
    private readonly List<BlockPos> _changed = [];
    private double _now;

    /// <summary>Coupé chez un invité : c'est l'hôte qui fait couler l'eau.</summary>
    public bool Enabled { get; set; } = true;
    public int Pending => _water.Queue.Count + _lava.Queue.Count;

    /// <summary>Les cases encore à revoir (x, y, z, lave), à garder avec le monde.</summary>
    internal List<int[]> Unfinished() =>
    [
        .. _water.Queue.Select(q => Save(q.At, false)), .. _lava.Queue.Select(q => Save(q.At, true)),
        .. _asleep.Values.SelectMany(cells => cells).Select(c => Save(c.At, c.Lava)),
    ];

    private static int[] Save(BlockPos p, bool lava) => [p.X, p.Y, p.Z, lava ? 1 : 0];

    /// <summary>
    /// Reprend ce qui coulait quand le monde a été fermé. Seules ces cases sont réveillées : les mers et les
    /// cascades d'origine, que rien n'a touchées, restent immobiles.
    /// </summary>
    internal void Restore(IEnumerable<int[]> cells)
    {
        foreach (var c in cells)
            if (c is [var x, var y, var z, var lava]) Sleep(new BlockPos(x, y, z).Chunk, new BlockPos(x, y, z), lava == 1);
    }

    /// <summary>Le chunk pas encore chargé dont dépend cette case (le sien ou un voisin), s'il y en a un.</summary>
    private ChunkPos? Missing(BlockPos p)
    {
        foreach (var (x, z) in ((int, int)[])[(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)])
        {
            var chunk = p.Offset(x, 0, z).Chunk;
            if (chunk.InRange && !world.TryGet(chunk, out _)) return chunk;
        }
        return null;
    }

    private void Sleep(ChunkPos waitingFor, BlockPos p, bool lava)
    {
        if (!_asleep.TryGetValue(waitingFor, out var cells)) _asleep[waitingFor] = cells = [];
        if (cells.Count < MaxPending) cells.Add((p, lava));
    }

    /// <summary>Un chunk vient d'arriver : ses cases en attente repartent.</summary>
    internal void Loaded(ChunkPos chunk)
    {
        if (_asleep.Count == 0 || !Enabled || !_asleep.Remove(chunk, out var cells)) return;
        foreach (var (at, lava) in cells) Schedule(at, lava);
    }

    private static readonly (int X, int Y, int Z)[] Sides = [(1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, -1, 0), (0, 1, 0)];

    private Block? At(BlockPos p) => (uint)p.Y >= WorldConst.Height ? null : world.Peek(p);

    private void Schedule(BlockPos p, bool lava)
    {
        var line = lava ? _lava : _water;
        if ((uint)p.Y < WorldConst.Height && line.Queue.Count < MaxPending && line.Waiting.Add(p))
            line.Queue.Enqueue((_now + line.Delay, p));
    }

    /// <summary>Un bloc vient de changer : on note les cases à revoir.</summary>
    internal void Changed(BlockPos p, Block before, Block after)
    {
        if (!Enabled) return;
        var fluid = Blocks.IsWater(after) || Fluids.IsLava(after);
        // Arracher une plante des mers ne verse pas d'eau nouvelle.
        var poured = fluid && !(Blocks.IsAquatic(before) && after == Block.Eau);
        if (fluid || Fluids.Washable(after)) Schedule(p, Fluids.IsLava(after) || Fluids.IsLava(before));
        foreach (var (x, y, z) in Sides)
        {
            var q = p.Offset(x, y, z);
            if (At(q) is not { } there) continue;
            if (Fluids.IsFlow(there) || Fluids.IsLava(there)) Schedule(q, Fluids.IsLava(there));
            else if (poured && y <= 0 && Fluids.Washable(there)) Schedule(q, Fluids.IsLava(after));
        }
        // Ce qui coule au-dessus s'étale ou non selon ce qu'il a sous lui.
        var above = p.Offset(0, 1, 0);
        if (At(above) is not { } over || !Fluids.IsFlow(over)) return;
        foreach (var (x, z) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
        {
            var q = above.Offset(x, 0, z);
            if (At(q) is { } there && (Fluids.IsFlow(there) || Fluids.Washable(there))) Schedule(q, Fluids.IsLava(over));
        }
    }

    /// <summary>Fait avancer le temps ; renvoie les cases qui ont changé (liste réutilisée à chaque appel).</summary>
    public IReadOnlyList<BlockPos> Tick(double dt)
    {
        _changed.Clear();
        _now += dt;
        var left = PerTick;
        Run(_water, false, ref left);
        Run(_lava, true, ref left);
        return _changed;
    }

    private void Run(Line line, bool slow, ref int left)
    {
        while (left > 0 && line.Queue.TryPeek(out var next) && next.Due <= _now)
        {
            line.Queue.Dequeue();
            line.Waiting.Remove(next.At);
            left--;
            // Tant qu'une case voisine manque, on ne peut pas savoir ce qui l'alimente : elle attend.
            if (Missing(next.At) is { } chunk) Sleep(chunk, next.At, slow);
            else Update(next.At, slow);
        }
    }

    private void Put(BlockPos p, Block block)
    {
        if (world.SetBlock(p, block)) _changed.Add(p);
    }

    private void Update(BlockPos p, bool slow)
    {
        if (At(p) is not { } here) return;
        var below = p.Offset(0, -1, 0);
        if (Fluids.IsLava(here))
        {
            // L'eau et la lave qui se touchent font de la roche.
            foreach (var (x, y, z) in Sides)
                if (y >= 0 && Blocks.IsWater(At(p.Offset(x, y, z))))
                {
                    Put(p, here == Block.Lave ? Block.Basalte : Block.Pierre);
                    return;
                }
            if (Blocks.IsWater(At(below))) Put(below, Block.Pierre);
            if (here == Block.Lave) return;
            if (!slow) { Schedule(p, true); return; }
        }
        if (Blocks.IsWater(here) && At(below) == Block.FeuDeCampAllume) Put(below, Block.FeuDeCamp);
        if (!Fluids.IsFlow(here) && !Fluids.Washable(here)) return;

        var water = Fluids.IsLavaFlow(here) ? null : Supply(p, lava: false);
        var lava = Fluids.IsWaterFlow(here) ? null : Supply(p, lava: true);
        var next = water ?? lava ?? (Fluids.IsFlow(here) ? Block.Air : here);
        // La lave ne coule qu'à son rythme, même si l'eau a réveillé la case.
        if (Fluids.IsLava(next) && !slow) { Schedule(p, true); return; }
        if (next != here) Put(p, next);
    }

    /// <summary>Ce que les voisines apportent à cette case, ou null si rien n'y arrive.</summary>
    private Block? Supply(BlockPos p, bool lava)
    {
        bool Same(Block? b) => lava ? Fluids.IsLava(b) : Blocks.IsWater(b);
        if (Same(At(p.Offset(0, 1, 0)))) return lava ? Block.LaveChute : Block.EauChute;

        var best = 99;
        var sources = 0;
        foreach (var (x, y, z) in Sides)
        {
            if (y != 0) continue;
            var q = p.Offset(x, 0, z);
            if (At(q) is not { } there || !Same(there)) continue;
            // Un liquide qui peut encore descendre ne s'étale pas sur les côtés.
            var floor = At(q.Offset(0, -1, 0));
            if (there == Block.Lave || Fluids.IsWaterSource(there))
            {
                sources++;
                // Une source s'étale aussi à la surface d'une eau dormante.
                if (!Fluids.Washable(floor) && !Fluids.IsFlow(floor)) best = 0;
            }
            else if (Holds(floor)) best = Math.Min(best, Fluids.Level(there));
        }
        // Deux sources d'eau côte à côte en créent une troisième.
        var under = At(p.Offset(0, -1, 0));
        if (!lava && sources >= 2 && (Holds(under) || Fluids.IsWaterSource(under))) return Block.Eau;
        var level = best + 1;
        if (level > (lava ? Fluids.LavaReach : Fluids.WaterReach)) return null;
        return (lava ? Block.LaveCoulante : Block.EauCoulante) + (ushort)(level - 1);
    }

    private static bool Holds(Block? b) => b is not { } x || !Fluids.Washable(x) && !Blocks.IsWater(x) && !Fluids.IsLava(x);
}
