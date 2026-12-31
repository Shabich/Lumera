namespace Lumera.Core;

/// <summary>
/// Le plan d'une cité, en coordonnées à partir de la grand-place (z négatif : nord). Le même dessin
/// sert à bâtir et à dire aux autres où sont les voies, les veines, les enclumes, les étals et les maisons.
/// </summary>
internal static class DwarfPlan
{
    public const int Floor = 64;
    public const int HalfWidth = 114, North = -112, South = 132;
    /// <summary>La porte et son puits sont au sud.</summary>
    public const int GateZ = 98;

    /// <summary>Les sommets d'une voie : x, z et la hauteur du rail au-dessus du sol de la place (1 : de plain-pied).</summary>
    public static readonly (string Name, (int X, int Z, int Up)[] Corners)[] Lines =
    [
        ("Grand circuit", [(-68, -43, 1), (68, -43, 1), (68, 39, 1), (-68, 39, 1)]),
        // La mine du nord-ouest descend de six blocs et remonte.
        ("Mine profonde", [(-56, -62, 1), (-56, -102, -5), (-104, -102, -5), (-104, -62, 1)]),
        ("Mine du levant", [(52, -62, 1), (104, -62, 1), (104, -100, 1), (52, -100, 1)]),
        ("Mine du couchant", [(38, 58, 1), (100, 58, 1), (100, 96, 1), (38, 96, 1)]),
        ("Pont du gouffre", [(-38, 72, 1), (-100, 72, 1), (-100, 96, 1), (-38, 96, 1)]),
    ];

    /// <summary>Les galeries sans rails qui relient les mines au reste : toutes de plain-pied.</summary>
    public static readonly (int X0, int Z0, int X1, int Z1)[] Links =
    [
        (-68, -62, -68, -24), (68, -62, 68, -28), (68, 28, 68, 58), (-68, 24, -68, 72), (-7, -48, 7, -36), (-48, -3, -36, 3), (36, -3, 50, 3),
    ];

    /// <summary>
    /// Les veines : au bout d'une courte taille qui part d'une voie. (x, z) est le départ sur la voie,
    /// (dx, dz) la direction, Up la hauteur de la voie à cet endroit, Ore le minerai.
    /// </summary>
    public static readonly (int X, int Z, int Dx, int Dz, int Up, Block Ore)[] Faces =
    [
        (-56, -68, 1, 0, 1, Block.Houille), (-66, -102, 0, -1, -5, Block.FilonOr), (-80, -102, 0, -1, -5, Block.FilonCuivre),
        (-94, -102, 0, -1, -5, Block.Lunargent), (-104, -90, -1, 0, -5, Block.Houille), (-104, -68, -1, 0, 1, Block.FilonCuivre),
        (64, -100, 0, -1, 1, Block.FilonCuivre), (80, -100, 0, -1, 1, Block.FilonOr), (94, -100, 0, -1, 1, Block.Houille),
        (104, -80, 1, 0, 1, Block.Houille),
        (52, 96, 0, 1, 1, Block.FilonCuivre), (82, 96, 0, 1, 1, Block.Lunargent), (100, 70, 1, 0, 1, Block.Houille), (100, 86, 1, 0, 1, Block.FilonOr),
        (-100, 80, -1, 0, 1, Block.FilonOr), (-100, 90, -1, 0, 1, Block.FilonCuivre), (-52, 96, 0, 1, 1, Block.Houille), (-84, 96, 0, 1, 1, Block.Lunargent),
    ];

    /// <summary>La longueur d'une taille, de la voie à la veine.</summary>
    public const int FaceReach = 7;

    /// <summary>Les enclumes de la forge.</summary>
    public static readonly (int X, int Z)[] Anvils = [(-78, -12), (-78, 12), (-58, -12), (-58, 12)];

    /// <summary>Les étals de la grand-place : leur comptoir, de quel côté se tient le marchand, et ce qu'ils vendent.</summary>
    public static readonly (int X, int Z, int Back, DwarfGoods Goods)[] Stalls =
    [
        (-23, -14, 3, DwarfGoods.Minerais), (-23, 14, 3, DwarfGoods.Outils), (23, -14, 1, DwarfGoods.Lampes), (23, 14, 1, DwarfGoods.Vivres),
        (-13, -26, 0, DwarfGoods.Outils), (13, -26, 0, DwarfGoods.Minerais), (-13, 26, 2, DwarfGoods.Vivres), (13, 26, 2, DwarfGoods.Lampes),
    ];

    /// <summary>Les maisons : le seuil, de quel côté est la façade (1 est, 3 ouest), et leur étage.</summary>
    public static readonly (int X, int Z, int Front, int Storey)[] Houses = BuildHouses();

    private static (int, int, int, int)[] BuildHouses()
    {
        var list = new List<(int, int, int, int)>();
        for (var storey = 0; storey < 3; storey++)
        {
            foreach (var z in (int[])[-22, -11, 11, 22]) list.Add((84, z, 3, storey));
            foreach (var z in (int[])[-18, 18]) list.Add((54, z, 1, storey));
        }
        return [.. list];
    }

    public const int StoreyHeight = 7;

    /// <summary>Les cases d'une voie fermée, coins compris, dans l'ordre.</summary>
    public static List<(int X, int Y, int Z)> Trace((int X, int Z, int Up)[] corners, int floor = Floor)
    {
        var cells = new List<(int, int, int)>();
        for (var i = 0; i < corners.Length; i++)
        {
            var a = corners[i];
            var b = corners[(i + 1) % corners.Length];
            var length = Math.Abs(b.X - a.X) + Math.Abs(b.Z - a.Z);
            int dx = Math.Sign(b.X - a.X), dz = Math.Sign(b.Z - a.Z), rise = b.Up - a.Up;
            // La pente est au milieu du côté : les coins restent à plat.
            var from = (length - Math.Abs(rise)) / 2;
            for (var k = 0; k < length; k++)
                cells.Add((a.X + dx * k, floor + a.Up + Math.Sign(rise) * Math.Clamp(k - from, 0, Math.Abs(rise)), a.Z + dz * k));
        }
        return cells;
    }

    private static int Way(int dx, int dz) => dz < 0 ? 0 : dx > 0 ? 1 : dz > 0 ? 2 : 3;

    /// <summary>Les rails d'une voie, chacun avec sa forme.</summary>
    public static IEnumerable<(int X, int Y, int Z, Block Block)> Laid((int X, int Z, int Up)[] corners, int floor = Floor)
    {
        var cells = Trace(corners, floor);
        for (var i = 0; i < cells.Count; i++)
        {
            var (x, y, z) = cells[i];
            var (px, py, pz) = cells[(i + cells.Count - 1) % cells.Count];
            var (nx, ny, nz) = cells[(i + 1) % cells.Count];
            int before = Way(px - x, pz - z), after = Way(nx - x, nz - z);
            yield return (x, y, z,
                ny > y ? Rails.Slope(after) : py > y ? Rails.Slope(before)
                : (before ^ after) == 2 ? Rails.Straight(after) : Rails.Curve(before, after));
        }
    }

    public static (IReadOnlyList<DwarfTrack>, IReadOnlyList<DwarfSpot>) Places(int cx, int floor, int cz)
    {
        BlockPos At(int x, int y, int z) => new(cx + x, y, cz + z);
        var tracks = Lines.Select(l => new DwarfTrack(l.Name, Trace(l.Corners, floor).Select(c => At(c.X, c.Y, c.Z)).ToList())).ToList();
        var spots = new List<DwarfSpot>();
        foreach (var f in Faces)
            spots.Add(new(DwarfSpotKind.Mine, At(f.X + f.Dx * (FaceReach - 1), floor + f.Up, f.Z + f.Dz * (FaceReach - 1)),
                At(f.X + f.Dx * FaceReach, floor + f.Up + 1, f.Z + f.Dz * FaceReach)));
        foreach (var (x, z) in Anvils)
            spots.Add(new(DwarfSpotKind.Forge, At(x, floor + 1, z + 1), At(x, floor + 1, z)));
        foreach (var (x, z, back, goods) in Stalls)
        {
            var (dx, dz) = Rails.Step(back);
            spots.Add(new(DwarfSpotKind.Etal, At(x + dx, floor + 1, z + dz), At(x - dx * 2, floor + 1, z - dz * 2), goods));
        }
        foreach (var (x, z, front, storey) in Houses)
        {
            var inward = front == 3 ? 1 : -1;
            var y = floor + 1 + storey * StoreyHeight;
            spots.Add(new(DwarfSpotKind.Maison, At(x + inward * 2, y, z), At(x + inward * 4, y, z + 1)));
        }
        // La cloche, les quatre Anciens, l'enclume-autel et la Gueule de forge.
        spots.Add(new(DwarfSpotKind.Monument, At(0, floor + 1, 10), At(0, floor + 20, 0)));
        foreach (var z in (int[])[50, 74])
        foreach (var side in (int[])[-1, 1])
            spots.Add(new(DwarfSpotKind.Monument, At(side * 9, floor + 1, z), At(side * 19, floor + 20, z)));
        spots.Add(new(DwarfSpotKind.Monument, At(0, floor + 1, -76), At(0, floor + 8, -88)));
        spots.Add(new(DwarfSpotKind.Monument, At(-76, floor + 1, 0), At(-92, floor + 8, 0)));
        // La taverne, au nord-est de la place.
        foreach (var (x, z) in ((int, int)[])[(22, -28), (26, -24), (18, -30)])
            spots.Add(new(DwarfSpotKind.Repos, At(x, floor + 1, z), At(x + 1, floor + 1, z - 1)));
        return (tracks, spots);
    }
}
