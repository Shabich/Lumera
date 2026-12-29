namespace Lumera.Core;

/// <summary>
/// Lumière des lampes autour d'une section : elle part de chaque source et perd un niveau par bloc,
/// sans traverser les blocs pleins. La nuit, c'est elle qui éclaire.
/// </summary>
public sealed class LightField
{
    public const int Max = 14;
    private const int Reach = Max, Size = 16 + 2 * Reach;

    private readonly bool[] _opaque = new bool[Size * Size * Size];
    private readonly byte[] _level = new byte[Size * Size * Size];
    private readonly List<(int Index, byte Level)> _sources = [];
    private bool _spread;

    public static int Emission(Block b) => b switch
    {
        Block.Lanterne => Max,
        Block.Four or Block.FourOuest or Block.FourNord or Block.FourEst => 9,
        Block.Lueur => 12,
        Block.Autel => 8,
        Block.MousseLueur => 6,
        Block.ChapeauLueur => 9,
        Block.CristalAzur => 11,
        _ => (int)b >= Kit.FirstId ? Blocks.Get(b).Light : 0,
    };

    private static int Index(int x, int y, int z) => ((y + Reach) * Size + z + Reach) * Size + x + Reach;

    /// <summary>Null s'il n'y a aucune lampe à portée : le cas habituel ne coûte presque rien.</summary>
    public static LightField? Capture(Chunk[] around, int section)
    {
        var any = false;
        foreach (var chunk in around)
            for (var s = Math.Max(0, section - 1); s <= Math.Min(WorldConst.SectionCount - 1, section + 1); s++)
                any |= chunk.Section(s).HasLamp;
        if (!any) return null;

        var field = new LightField();
        var y0 = section * 16;
        for (var y = -Reach; y < 16 + Reach; y++)
        {
            if ((uint)(y0 + y) >= WorldConst.Height) continue;
            for (var z = -Reach; z < 16 + Reach; z++)
            for (var x = -Reach; x < 16 + Reach; x++)
            {
                var block = around[((z >> 4) + 1) * 3 + (x >> 4) + 1].Get(x & 15, y0 + y, z & 15);
                var i = Index(x, y, z);
                field._opaque[i] = Blocks.IsOpaque(block);
                if (Emission(block) is var e and > 0) field._sources.Add((i, (byte)e));
            }
        }
        return field._sources.Count == 0 ? null : field;
    }

    private void Spread()
    {
        _spread = true;
        var queues = new Queue<int>[Max + 1];
        for (var i = 0; i <= Max; i++) queues[i] = new Queue<int>();
        foreach (var (index, level) in _sources)
        {
            _level[index] = level;
            queues[level].Enqueue(index);
        }
        ReadOnlySpan<int> steps = [1, -1, Size, -Size, Size * Size, -Size * Size];
        for (var level = Max; level > 1; level--)
            while (queues[level].TryDequeue(out var from))
                foreach (var step in steps)
                {
                    var to = from + step;
                    if ((uint)to >= (uint)_level.Length || _opaque[to] || _level[to] >= level - 1) continue;
                    _level[to] = (byte)(level - 1);
                    queues[level - 1].Enqueue(to);
                }
    }

    /// <summary>Niveau à cet endroit, coordonnées dans la section (bordure d'un bloc permise).</summary>
    public int At(int x, int y, int z)
    {
        if (!_spread) Spread();
        return _level[Index(x, y, z)];
    }
}
