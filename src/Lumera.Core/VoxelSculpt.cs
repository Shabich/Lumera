using System.Numerics;

namespace Lumera.Core;

/// <summary>Les cubes pleins d'un membre d'un géant sculpté : on s'y cogne et on marche dessus.</summary>
internal sealed class VoxelGrid(Limb limb, int x0, int y0, int z0, int width, int height, int depth)
{
    private readonly bool[] _cells = new bool[width * height * depth];
    public Limb Limb => limb;

    public void Fill(int x, int y, int z) => _cells[(x - x0) + width * ((y - y0) + height * (z - z0))] = true;

    /// <summary>Ce point du membre au repos est-il dans un cube ?</summary>
    public bool Solid(Vector3 p)
    {
        int x = (int)MathF.Floor(p.X) - x0, y = (int)MathF.Floor(p.Y) - y0, z = (int)MathF.Floor(p.Z) - z0;
        return (uint)x < (uint)width && (uint)y < (uint)height && (uint)z < (uint)depth && _cells[x + width * (y + height * z)];
    }
}

/// <summary>La matière d'un cube sculpté.</summary>
internal interface IVoxelStuff
{
    /// <summary>Vrai si le cube arrête le joueur (les lianes et les fleurs se traversent).</summary>
    bool Solid(byte stuff);
    /// <summary>La couleur d'un quart de face : le cube, la direction de la face, et la place du quart (0 ou 1).</summary>
    Paint Paint(VoxelArt.Part part, byte stuff, (int X, int Y, int Z) cell, (int X, int Y, int Z) normal, int u, int v);
}

/// <summary>
/// Un géant sculpté en cubes d'un bloc : on remplit des formes arrondies, on creuse, on repeint,
/// puis seules les faces visibles deviennent des triangles.
/// </summary>
internal sealed class VoxelArt
{
    internal sealed class Part
    {
        public readonly Dictionary<(int X, int Y, int Z), byte> Cells = [];
        public bool Has(int x, int y, int z) => Cells.ContainsKey((x, y, z));
    }

    private readonly Dictionary<Limb, Part> _parts = [];

    public Part Of(Limb limb) => _parts.TryGetValue(limb, out var part) ? part : _parts[limb] = new();

    public void Set(Limb limb, int x, int y, int z, byte stuff) => Of(limb).Cells[(x, y, z)] = stuff;

    /// <summary>Tous les cubes de la boîte dont le milieu est dans la forme.</summary>
    public void Fill(Limb limb, Vector3 min, Vector3 max, Func<Vector3, bool> inside, byte stuff)
    {
        var part = Of(limb);
        for (var x = (int)MathF.Floor(min.X); x <= (int)MathF.Ceiling(max.X); x++)
        for (var y = (int)MathF.Floor(min.Y); y <= (int)MathF.Ceiling(max.Y); y++)
        for (var z = (int)MathF.Floor(min.Z); z <= (int)MathF.Ceiling(max.Z); z++)
            if (inside(new(x + 0.5f, y + 0.5f, z + 0.5f))) part.Cells[(x, y, z)] = stuff;
    }

    public void Box(Limb limb, float x0, float x1, float y0, float y1, float z0, float z1, byte stuff) =>
        Fill(limb, new(x0, y0, z0), new(x1, y1, z1),
            p => p.X > x0 && p.X < x1 && p.Y > y0 && p.Y < y1 && p.Z > z0 && p.Z < z1, stuff);

    /// <summary>
    /// Un rocher : entre la boule (power 2) et la boîte arrondie (power 4), au bord un peu bosselé.
    /// </summary>
    public void Rock(Limb limb, Vector3 center, Vector3 radius, byte stuff, float power = 2.4f, float rough = 0.07f) =>
        Fill(limb, center - radius * (1 + rough), center + radius * (1 + rough), p =>
        {
            var d = Vector3.Abs(p - center) / radius;
            var far = MathF.Pow(MathF.Pow(d.X, power) + MathF.Pow(d.Y, power) + MathF.Pow(d.Z, power), 1 / power);
            return far <= 1 + rough * (Noise3(p, 4.5f, 7) * 2 - 1);
        }, stuff);

    /// <summary>Un membre : un fût dont l'épaisseur change d'un bout à l'autre.</summary>
    public void Tube(Limb limb, Vector3 from, Vector3 to, float thickFrom, float thickTo, byte stuff, float rough = 0.06f)
    {
        var thick = new Vector3(MathF.Max(thickFrom, thickTo) * (1 + rough));
        var axis = to - from;
        Fill(limb, Vector3.Min(from, to) - thick, Vector3.Max(from, to) + thick, p =>
        {
            var t = Math.Clamp(Vector3.Dot(p - from, axis) / axis.LengthSquared(), 0, 1);
            var reach = thickFrom + (thickTo - thickFrom) * t;
            return Vector3.Distance(p, from + axis * t) <= reach * (1 + rough * (Noise3(p, 4f, 11) * 2 - 1));
        }, stuff);
    }

    /// <summary>Déplace tous les cubes d'un membre.</summary>
    public void Shift(Limb limb, int dx, int dy, int dz)
    {
        var cells = Of(limb).Cells;
        var moved = cells.Select(c => ((c.Key.X + dx, c.Key.Y + dy, c.Key.Z + dz), c.Value)).ToList();
        cells.Clear();
        foreach (var (key, what) in moved) cells[key] = what;
    }

    public void Carve(Limb limb, Func<Vector3, bool> where)
    {
        var cells = Of(limb).Cells;
        foreach (var c in cells.Keys.Where(c => where(Middle(c))).ToList()) cells.Remove(c);
    }

    /// <summary>Change la matière des cubes déjà là.</summary>
    public void Repaint(Limb limb, Func<Vector3, bool> where, byte stuff)
    {
        var cells = Of(limb).Cells;
        foreach (var c in cells.Keys.Where(c => where(Middle(c))).ToList()) cells[c] = stuff;
    }

    private static Vector3 Middle((int X, int Y, int Z) c) => new(c.X + 0.5f, c.Y + 0.5f, c.Z + 0.5f);

    /// <summary>Le dessus du plus haut cube de cette colonne (celui où l'on poserait un arbre), ou null.</summary>
    public int? Top(Limb limb, int x, int z)
    {
        var part = Of(limb);
        for (var y = 90; y >= -12; y--)
            if (part.Has(x, y, z)) return y + 1;
        return null;
    }

    public int? Bottom(Limb limb, int x, int z)
    {
        var part = Of(limb);
        for (var y = -12; y <= 90; y++)
            if (part.Has(x, y, z)) return y;
        return null;
    }

    /// <summary>Un nombre entre 0 et 1, toujours le même pour le même cube.</summary>
    public static float Hash(int x, int y, int z, int salt) => Noise.Hash(salt, x, y, z) % 4096 / 4096f;

    /// <summary>Un bruit doux, de 0 à 1, dont les taches font environ « size » blocs.</summary>
    public static float Noise3(Vector3 p, float size, int salt)
    {
        p /= size;
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z);
        var f = p - new Vector3(x, y, z);
        f = f * f * (new Vector3(3) - 2 * f);
        float At(int i, int j, int k) => Hash(x + i, y + j, z + k, salt);
        var low = float.Lerp(float.Lerp(At(0, 0, 0), At(1, 0, 0), f.X), float.Lerp(At(0, 1, 0), At(1, 1, 0), f.X), f.Y);
        var high = float.Lerp(float.Lerp(At(0, 0, 1), At(1, 0, 1), f.X), float.Lerp(At(0, 1, 1), At(1, 1, 1), f.X), f.Y);
        return float.Lerp(low, high, f.Z);
    }

    private static readonly (int, int, int)[] Faces = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    /// <summary>
    /// Les triangles des faces visibles. Chaque face est peinte en quatre quarts, et les quarts voisins
    /// de même couleur sont réunis en un seul rectangle.
    /// </summary>
    public void Emit(IVoxelStuff stuff, List<Tri> tris)
    {
        foreach (var (limb, part) in _parts)
        foreach (var (nx, ny, nz) in Faces)
        {
            var axis = nx != 0 ? 0 : ny != 0 ? 1 : 2;
            // Les deux directions de la face, dans l'ordre qui fait sortir la normale.
            var sign = nx + ny + nz;
            var (au, av) = ((axis + 1) % 3, (axis + 2) % 3);
            if (sign < 0) (au, av) = (av, au);
            var slices = new Dictionary<int, Dictionary<(int U, int V), Paint>>();
            foreach (var (cell, what) in part.Cells)
            {
                if (part.Has(cell.X + nx, cell.Y + ny, cell.Z + nz)) continue;
                ReadOnlySpan<int> at = [cell.X, cell.Y, cell.Z];
                if (!slices.TryGetValue(at[axis], out var slice)) slices[at[axis]] = slice = [];
                // Pour la peinture, « v » monte sur les côtés (et suit z sur les dessus), « u » est l'autre sens.
                var turned = au == 1 || axis == 1 && au == 2;
                for (var u = 0; u < 2; u++)
                for (var v = 0; v < 2; v++)
                    slice[(at[au] * 2 + u, at[av] * 2 + v)] = stuff.Paint(part, what, cell, (nx, ny, nz), turned ? v : u, turned ? u : v);
            }
            foreach (var (depth, slice) in slices.OrderBy(s => s.Key))
            {
                var done = new HashSet<(int, int)>();
                foreach (var (start, paint) in slice.OrderBy(s => s.Key.V).ThenBy(s => s.Key.U))
                {
                    if (done.Contains(start)) continue;
                    bool Same(int u, int v) => !done.Contains((u, v)) && slice.TryGetValue((u, v), out var p) && p == paint;
                    var w = 1;
                    while (Same(start.U + w, start.V)) w++;
                    var h = 1;
                    while (Row(start.V + h)) h++;
                    bool Row(int v)
                    {
                        for (var u = start.U; u < start.U + w; u++)
                            if (!Same(u, v)) return false;
                        return true;
                    }
                    for (var u = 0; u < w; u++)
                    for (var v = 0; v < h; v++)
                        done.Add((start.U + u, start.V + v));

                    Vector3 Point(int u, int v)
                    {
                        Span<float> p = [0, 0, 0];
                        p[axis] = depth + (sign > 0 ? 1 : 0);
                        p[au] = u / 2f;
                        p[av] = v / 2f;
                        return new(p[0], p[1], p[2]);
                    }
                    Vector3 a = Point(start.U, start.V), b = Point(start.U + w, start.V), c = Point(start.U + w, start.V + h), d = Point(start.U, start.V + h);
                    tris.Add(new(limb, a, b, c, paint.Color, paint.Glow));
                    tris.Add(new(limb, a, c, d, paint.Color, paint.Glow));
                }
            }
        }
    }

    /// <summary>Les grilles où l'on se cogne, une par membre qui a des cubes pleins.</summary>
    public List<VoxelGrid> Grids(IVoxelStuff stuff)
    {
        var grids = new List<VoxelGrid>();
        foreach (var (limb, part) in _parts)
        {
            var solid = part.Cells.Where(c => stuff.Solid(c.Value)).Select(c => c.Key).ToList();
            if (solid.Count == 0) continue;
            int x0 = solid.Min(c => c.X), y0 = solid.Min(c => c.Y), z0 = solid.Min(c => c.Z);
            var grid = new VoxelGrid(limb, x0, y0, z0, solid.Max(c => c.X) - x0 + 1, solid.Max(c => c.Y) - y0 + 1, solid.Max(c => c.Z) - z0 + 1);
            foreach (var (x, y, z) in solid) grid.Fill(x, y, z);
            grids.Add(grid);
        }
        return grids;
    }
}
