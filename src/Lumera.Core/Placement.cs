namespace Lumera.Core;

/// <summary>Où poser les constructions, et où la végétation doit leur laisser la place.</summary>
public sealed partial class TerrainGenerator
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), RarePlace?> _rare = new();

    /// <summary>
    /// Vrai sur l'emprise d'une construction, marge comprise. Rien n'y pousse : sinon le monument,
    /// dessiné après les arbres, leur couperait le pied.
    /// </summary>
    public bool Built(int x, int z)
    {
        if (InVillage(x, z) || NearRuin(x, z)) return true;

        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
        for (var j = Cell(z, DeepCell) - 1; j <= Cell(z, DeepCell) + 1; j++)
        for (var i = Cell(x, DeepCell) - 1; i <= Cell(x, DeepCell) + 1; i++)
        {
            var r = Noise.Hash(Seed + 110, i, 0, j);
            var px = i * DeepCell + 40 + (int)((r >> 8) % 112);
            var pz = j * DeepCell + 40 + (int)((r >> 20) % 112);
            if (Math.Abs(x - px) < 14 && Math.Abs(z - pz) < 14 && DeepIn(i, j) is not null) return true;
        }

        var (ax, az) = (Cell(x, AltarCell), Cell(z, AltarCell));
        var roll = Noise.Hash(Seed + 20, ax, 0, az);
        if (Math.Abs(x - (ax * AltarCell + 16 + (int)(roll % 128))) < 5 && Math.Abs(z - (az * AltarCell + 16 + (int)((roll >> 12) % 128))) < 5)
            return true;

        static bool Close(RarePlace p, int x, int z) => Math.Abs(x - p.X) < 40 && Math.Abs(z - p.Z) < 40;
        if (Close(WorldTree, x, z)) return true;
        var rare = _rare.GetOrAdd((Cell(x, RareCell), Cell(z, RareCell)), k => RareIn(k.Item1, k.Item2));
        return rare is not null && Close(rare, x, z);
    }

    /// <summary>Le terrain est-il assez plat autour de ce point pour y bâtir ?</summary>
    private bool Level(int x, int z, int reach, int most)
    {
        var ground = HeightAt(x, z);
        ReadOnlySpan<(int X, int Z)> ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)];
        foreach (var (wx, wz) in ways)
            if (Math.Abs(HeightAt(x + wx * reach, z + wz * reach) - ground) > most) return false;
        return true;
    }
}
