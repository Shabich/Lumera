namespace Lumera.Core;

/// <summary>
/// Bruit de valeur entièrement en nombres entiers : le même résultat sur toute machine.
/// Les valeurs vont de 0 à 65535.
/// </summary>
public static class Noise
{
    public static uint Hash(long seed, int x, int y, int z)
    {
        unchecked
        {
            var h = (ulong)seed ^ 0x9E3779B97F4A7C15UL;
            h = (h ^ (uint)x) * 0xBF58476D1CE4E5B9UL;
            h = (h ^ (uint)y) * 0x94D049BB133111EBUL;
            h = (h ^ (uint)z) * 0xD6E8FEB86659FD93UL;
            h ^= h >> 32;
            return (uint)h;
        }
    }

    private static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

    private static long Smooth(long t) => (t * t * (3 * 65536 - 2 * t)) >> 32;

    private static long Lerp(long a, long b, long t) => a + (((b - a) * t) >> 16);

    public static int Value2(long seed, int x, int z, int scale)
    {
        int cx = FloorDiv(x, scale), cz = FloorDiv(z, scale);
        long tx = Smooth((long)(x - cx * scale) * 65536 / scale);
        long tz = Smooth((long)(z - cz * scale) * 65536 / scale);
        long V(int i, int k) => Hash(seed, cx + i, 0, cz + k) >> 16;
        return (int)Lerp(Lerp(V(0, 0), V(1, 0), tx), Lerp(V(0, 1), V(1, 1), tx), tz);
    }

    public static int Value3(long seed, int x, int y, int z, int scale)
    {
        int cx = FloorDiv(x, scale), cy = FloorDiv(y, scale), cz = FloorDiv(z, scale);
        long tx = Smooth((long)(x - cx * scale) * 65536 / scale);
        long ty = Smooth((long)(y - cy * scale) * 65536 / scale);
        long tz = Smooth((long)(z - cz * scale) * 65536 / scale);
        long V(int i, int j, int k) => Hash(seed, cx + i, cy + j, cz + k) >> 16;
        var low = Lerp(Lerp(V(0, 0, 0), V(1, 0, 0), tx), Lerp(V(0, 0, 1), V(1, 0, 1), tx), tz);
        var high = Lerp(Lerp(V(0, 1, 0), V(1, 1, 0), tx), Lerp(V(0, 1, 1), V(1, 1, 1), tx), tz);
        return (int)Lerp(low, high, ty);
    }

    /// <summary>Plusieurs couches de bruit superposées, de plus en plus fines.</summary>
    public static int Fractal2(long seed, int x, int z, int scale, int octaves)
    {
        long sum = 0, total = 0;
        var weight = 1 << (octaves - 1);
        for (var i = 0; i < octaves; i++)
        {
            sum += (long)Value2(seed + i * 1013, x, z, Math.Max(1, scale >> i)) * weight;
            total += weight;
            weight >>= 1;
        }
        return (int)(sum / total);
    }
}
