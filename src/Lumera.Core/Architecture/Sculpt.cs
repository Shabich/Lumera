namespace Lumera.Core;

/// <summary>
/// La glaise du sculpteur, pour les très grandes formes : on assemble des volumes arrondis, puis on les
/// taille en blocs. Une case dont une seule moitié est prise devient une dalle : les courbes s'adoucissent.
/// Les mesures sont en quarts de bloc et le calcul se fait en nombres entiers. La hauteur 0 est le dessus
/// du sol.
/// </summary>
internal sealed class Sculpt
{
    /// <summary>Un volume. <paramref name="Stuff"/> dit sa matière, <paramref name="Group"/> à quel membre il appartient.</summary>
    internal sealed class Part(int stuff, int group, int[] low, int[] high, Func<int, int, int, bool> has)
    {
        public int Stuff => stuff;
        public int Group => group;
        public int[] Low => low;
        public int[] High => high;

        public bool Has(int x, int y, int z) =>
            x >= low[0] && x <= high[0] && y >= low[1] && y <= high[1] && z >= low[2] && z <= high[2] && has(x, y, z);
    }

    private readonly List<Part> _parts = [];
    private readonly List<Part> _holes = [];

    private static int Q(double blocks) => (int)Math.Round(blocks * 4);

    /// <summary>Un membre : un fuseau du point a au point b, dont le rayon passe de ra à rb.</summary>
    public void Limb((double X, double Y, double Z) a, (double X, double Y, double Z) b, double ra, double rb, int stuff, int group = 0)
    {
        int ax = Q(a.X), ay = Q(a.Y), az = Q(a.Z), r0 = Q(ra), r1 = Q(rb), r = Math.Max(r0, r1);
        int dx = Q(b.X) - ax, dy = Q(b.Y) - ay, dz = Q(b.Z) - az;
        long length = Math.Max(1, (long)dx * dx + (long)dy * dy + (long)dz * dz);
        _parts.Add(new(stuff, group,
            [Math.Min(ax, ax + dx) - r, Math.Min(ay, ay + dy) - r, Math.Min(az, az + dz) - r],
            [Math.Max(ax, ax + dx) + r, Math.Max(ay, ay + dy) + r, Math.Max(az, az + dz) + r],
            (x, y, z) =>
            {
                long px = x - ax, py = y - ay, pz = z - az;
                var t = Math.Clamp(px * dx + py * dy + pz * dz, 0, length);
                long qx = px * length - dx * t, qy = py * length - dy * t, qz = pz * length - dz * t;
                var radius = r0 * length + (r1 - r0) * t;
                return qx * qx + qy * qy + qz * qz <= radius * radius;
            }));
    }

    /// <summary>Un bloc de pierre aux arêtes arrondies : centre, demi-dimensions et arrondi.</summary>
    public void Stone((double X, double Y, double Z) c, (double X, double Y, double Z) half, double round, int stuff, int group = 0)
    {
        int cx = Q(c.X), cy = Q(c.Y), cz = Q(c.Z), hx = Q(half.X), hy = Q(half.Y), hz = Q(half.Z), r = Q(round);
        _parts.Add(new(stuff, group, [cx - hx, cy - hy, cz - hz], [cx + hx, cy + hy, cz + hz], (x, y, z) =>
        {
            long dx = Math.Max(0, Math.Abs(x - cx) - (hx - r)), dy = Math.Max(0, Math.Abs(y - cy) - (hy - r)),
                dz = Math.Max(0, Math.Abs(z - cz) - (hz - r));
            return dx * dx + dy * dy + dz * dz <= (long)r * r;
        }));
    }

    private static Part Egg((double X, double Y, double Z) c, (double X, double Y, double Z) radius, int stuff, int group)
    {
        int cx = Q(c.X), cy = Q(c.Y), cz = Q(c.Z), rx = Q(radius.X), ry = Q(radius.Y), rz = Q(radius.Z);
        long a = (long)rx * rx, b = (long)ry * ry, d = (long)rz * rz;
        return new(stuff, group, [cx - rx, cy - ry, cz - rz], [cx + rx, cy + ry, cz + rz], (x, y, z) =>
        {
            long dx = x - cx, dy = y - cy, dz = z - cz;
            return dx * dx * b * d + dy * dy * a * d + dz * dz * a * b <= a * b * d;
        });
    }

    /// <summary>Une masse ovale.</summary>
    public void Mass((double X, double Y, double Z) c, (double X, double Y, double Z) radius, int stuff, int group = 0) =>
        _parts.Add(Egg(c, radius, stuff, group));

    /// <summary>Un vide ovale creusé dans la sculpture.</summary>
    public void Hole((double X, double Y, double Z) c, (double X, double Y, double Z) radius) => _holes.Add(Egg(c, radius, 0, 0));

    /// <summary>La hauteur (en blocs) du premier bloc libre au-dessus de la sculpture sur cette colonne, ou 0.</summary>
    public int Top(int x, int z)
    {
        var top = 0;
        foreach (var part in _parts)
            for (var y = part.High[1] / 4; y >= top; y--)
                if (part.Has(x * 4, y * 4 + 1, z * 4)) { top = y + 1; break; }
        return top;
    }

    /// <summary>Ce qu'on sait d'une case prise, pour choisir son bloc.</summary>
    public readonly record struct Cell(int X, int Y, int Z, int Stuff, bool Seam, bool Sky);

    /// <summary>
    /// Taille en blocs la partie qui tombe dans ce morceau de 16×16. La case (0,0,0) est à
    /// (<paramref name="px"/>, <paramref name="ground"/> + 1, <paramref name="pz"/>).
    /// <paramref name="paint"/> donne le bloc plein, la dalle basse et la dalle haute d'une case.
    /// </summary>
    public void Carve(Chunk chunk, int ox, int oz, int px, int ground, int pz, Func<Cell, (Block Full, Block Low, Block High)> paint)
    {
        var near = _parts.Where(p => p.High[0] >= (ox - px) * 4 && p.Low[0] <= (ox + 15 - px) * 4 &&
                                     p.High[2] >= (oz - pz) * 4 && p.Low[2] <= (oz + 15 - pz) * 4).ToArray();
        if (near.Length == 0) return;
        int bottom = (near.Min(p => p.Low[1]) - 3) >> 2, top = near.Max(p => p.High[1]) >> 2;
        for (var z = oz - pz; z <= oz + 15 - pz; z++)
        for (var x = ox - px; x <= ox + 15 - px; x++)
        for (var y = Math.Max(bottom, -ground); y <= Math.Min(top, WorldConst.Height - 2 - ground); y++)
        {
            Part? low = null, high = null;
            var seam = false;
            foreach (var part in near)
            {
                var a = part.Has(x * 4, y * 4 + 1, z * 4);
                var b = part.Has(x * 4, y * 4 + 3, z * 4);
                if (!a && !b) continue;
                var other = low ?? high;
                if (other is not null && other.Group != part.Group && other.Group != 0 && part.Group != 0) seam = true;
                if (a) low = part;
                if (b) high = part;
            }
            if (low is null && high is null) continue;
            var hole = false;
            foreach (var h in _holes) hole |= h.Has(x * 4, y * 4 + 2, z * 4);
            if (hole) continue;
            var sky = true;
            foreach (var part in near) sky &= !part.Has(x * 4, y * 4 + 5, z * 4);
            var (full, lower, upper) = paint(new(x, y, z, (high ?? low)!.Stuff, seam, sky));
            var block = low is not null && high is not null ? full : low is not null ? lower : upper;
            chunk.Set(px + x - ox, ground + 1 + y, pz + z - oz, block);
        }
    }
}
