namespace Lumera.Core;

/// <summary>
/// Les rues de la cité cachée : un réseau de cases voisines (les voies, les galeries, les allées). Les
/// Martelins y marchent de l'une à l'autre ; aucun chemin n'est cherché bloc par bloc dans le monde.
/// Les coordonnées sont celles de la case où l'on a les pieds, à partir de la grand-place.
/// </summary>
public sealed class DwarfStreets
{
    private readonly List<(int X, int Y, int Z)> _cells = [];
    private readonly Dictionary<(int, int, int), int> _ids = [];
    private readonly List<List<int>> _links = [];
    /// <summary>Pour chaque destination déjà demandée : la case suivante depuis chacune.</summary>
    private readonly Dictionary<int, int[]> _toward = [];
    private readonly Dictionary<(int, int), (int X, int Y, int Z)[]> _routes = [];

    public const int Walk = HiddenPlan.Floor + 1;

    public IReadOnlyList<(int X, int Y, int Z)> Cells => _cells;
    public IEnumerable<((int X, int Y, int Z) A, (int X, int Y, int Z) B)> Edges =>
        _links.SelectMany((l, a) => l.Where(b => b > a).Select(b => (_cells[a], _cells[b])));
    public bool Has((int X, int Y, int Z) cell) => _ids.ContainsKey(cell);

    private int Id((int, int, int) cell)
    {
        if (_ids.TryGetValue(cell, out var id)) return id;
        _ids[cell] = _cells.Count;
        _cells.Add(cell);
        _links.Add([]);
        return _cells.Count - 1;
    }

    private void Link((int, int, int) a, (int, int, int) b)
    {
        int i = Id(a), j = Id(b);
        if (i == j || _links[i].Contains(j)) return;
        _links[i].Add(j);
        _links[j].Add(i);
    }

    /// <summary>Une suite de tronçons droits, de plain-pied.</summary>
    private void Lane(params (int X, int Z)[] corners)
    {
        for (var c = 0; c + 1 < corners.Length; c++)
        {
            var (x, z) = corners[c];
            var (tx, tz) = corners[c + 1];
            while (x != tx || z != tz)
            {
                var (nx, nz) = x != tx ? (x + Math.Sign(tx - x), z) : (x, z + Math.Sign(tz - z));
                Link((x, Walk, z), (nx, Walk, nz));
                (x, z) = (nx, nz);
            }
        }
    }

    public DwarfStreets()
    {
        foreach (var (_, corners) in DwarfPlan.Lines)
        {
            var cells = DwarfPlan.Trace(corners, HiddenPlan.Floor);
            for (var i = 0; i < cells.Count; i++) Link(cells[i], cells[(i + 1) % cells.Count]);
        }
        // La grand-place : un tour de la tour, et les grandes rues vers les quatre côtés.
        Lane((-10, -10), (10, -10), (10, 10), (-10, 10), (-10, -10));
        // Les galeries sans rails qui relient les mines au grand circuit.
        foreach (var side in (int[])[-68, 68])
        {
            Lane((side, -43), (side, -62));
            Lane((side, 39), (side, side < 0 ? 72 : 58));
        }
        Lane((-10, 2), (-68, 2));
        Lane((10, 2), (68, 2));
        Lane((3, -10), (3, -76), (0, -76));
        Lane((3, 10), (3, 180));
        foreach (var z in (int[])[50, 74]) Lane((-9, z), (9, z));
        Lane((-68, 0), (-76, 0));
        // Les étals de la place, par derrière.
        foreach (var side in (int[])[-1, 1])
        {
            foreach (var z in (int[])[-14, 14]) Lane((side * 27, 2), (side * 27, z), (side * 24, z));
            Lane((3, -32), (side * 13, -32), (side * 13, -27));
            Lane((3, 32), (side * 13, 32), (side * 13, 27));
        }
        // La forge : on contourne les enclumes et les coulées.
        foreach (var x in (int[])[-78, -58])
        {
            Lane((-68, -9), (x, -9), (x, -11));
            Lane((-68, 15), (x, 15), (x, 13));
        }
        // Les tailles.
        foreach (var f in DwarfPlan.Faces)
            for (var k = 0; k < DwarfPlan.FaceReach - 1; k++)
                Link((f.X + f.Dx * k, HiddenPlan.Floor + f.Up, f.Z + f.Dz * k), (f.X + f.Dx * (k + 1), HiddenPlan.Floor + f.Up, f.Z + f.Dz * (k + 1)));
        // La salle commune et la taverne.
        foreach (var side in (int[])[-1, 1])
        {
            Lane((3, 117), (side * 12, 117));
            Lane((side * 12, 102), (side * 12, 131));
        }
        foreach (var lane in (int[])[102, 108, 116, 124, 131])
        {
            Lane((-12, lane), (-38, lane));
            Lane((12, lane), (32, lane));
        }
        foreach (var (x, z, lane) in Seats(-38, -17, 3)) Lane((x, lane), (x, z));
        foreach (var (x, z, lane) in Seats(16, 32, 4)) Lane((x, lane), (x, z));
        Lane((32, 131), (40, 131), (40, 104));
        // La rue du sud, les entrepôts, les dortoirs.
        Lane((-72, 140), (111, 140));
        Lane((-72, 140), (-72, 115));
        foreach (var z in (int[])[115, 123, 131]) Lane((-92, z), (-52, z));
        Lane((72, 140), (72, 115));
        foreach (var (x, z) in HiddenPlan.Beds) Lane((72, z + 3), (x, z + 3), (x, z + 2));
        // La champignonnière.
        foreach (var z in HiddenPlan.FarmLanes) Lane((-40, z), (40, z));
        // Les boutiques : le marchand derrière, le client devant.
        foreach (var (x, _) in HiddenPlan.ShopFronts)
        {
            Lane((x + 4, 140), (x + 4, 155), (x, 155));
            Lane((x + 4, 152), (x, 152));
        }
    }

    /// <summary>Les places autour des tables, deux par deux, face à face, et l'allée d'où l'on y vient.</summary>
    public static IEnumerable<(int X, int Z, int Lane)> Seats(int from, int to, int step)
    {
        (int, int)[] lanes = [(102, 108), (108, 116), (116, 124), (124, 131)];
        for (var t = 0; t < HiddenPlan.TableRows.Length; t++)
        for (var x = from; x <= to; x += step)
        {
            var z = HiddenPlan.TableRows[t];
            yield return (x, z - 1, lanes[t].Item1);
            yield return (x, z + 1, lanes[t].Item2);
        }
    }

    /// <summary>Le chemin de rue en rue, les deux bouts compris.</summary>
    public (int X, int Y, int Z)[] Route((int X, int Y, int Z) from, (int X, int Y, int Z) to)
    {
        int a = _ids[from], b = _ids[to];
        if (_routes.TryGetValue((a, b), out var known)) return known;
        if (!_toward.TryGetValue(b, out var next))
        {
            _toward[b] = next = new int[_cells.Count];
            Array.Fill(next, -1);
            next[b] = b;
            var queue = new Queue<int>([b]);
            while (queue.TryDequeue(out var at))
                foreach (var n in _links[at])
                    if (next[n] < 0)
                    {
                        next[n] = at;
                        queue.Enqueue(n);
                    }
        }
        if (next[a] < 0) throw new InvalidOperationException($"Pas de rue de {from} à {to}.");
        var path = new List<(int, int, int)> { _cells[a] };
        for (var at = a; at != b; at = next[at]) path.Add(_cells[next[at]]);
        return _routes[(a, b)] = [.. path];
    }
}
