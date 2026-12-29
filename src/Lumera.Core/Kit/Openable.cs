using System.Numerics;

namespace Lumera.Core;

/// <summary>Un battant qui tourne autour d'une charnière (axe vertical, ou axe X pour une trappe).</summary>
public sealed record Leaf(Box[] Boxes, Vector3 Pivot, bool AroundX, int Quarter);

/// <summary>Comment un bloc s'ouvre : ce qui reste fixe, les battants, et de combien l'ensemble est tourné.</summary>
public sealed record Swing(Box[] Fixed, Leaf[] Leaves, int Turn, Block Closed, Block Open);

/// <summary>Trappes, volets et portillons : fermés et ouverts sont deux blocs du catalogue.</summary>
public static partial class Kit
{
    private const string Trap = "Trappe", Shutters = "Volets", Gate = "Portillon", Door = "Porte", Ladder = "Échelle";

    private static readonly Box[] GatePosts = [B(0, 0, 7, 2, 16, 9), B(14, 0, 7, 16, 16, 9)];

    private static Leaf[] TrapLeaves(bool top) =>
        [new(top ? Flip(TrapShape) : TrapShape, new(0.5f, top ? 1 - 1.5f / 16 : 1.5f / 16, 1.5f / 16), true, top ? 1 : -1)];

    private static readonly Leaf[] ShutterLeaves =
    [
        new([B(1, 1, 0, 3, 15, 2), B(3, 2, 0, 8, 4, 2), B(3, 5, 0, 8, 7, 2), B(3, 8, 0, 8, 10, 2), B(3, 11, 0, 8, 13, 2)], new(2 / 16f, 0, 1 / 16f), false, -1),
        new([B(13, 1, 0, 15, 15, 2), B(8, 2, 0, 13, 4, 2), B(8, 5, 0, 13, 7, 2), B(8, 8, 0, 13, 10, 2), B(8, 11, 0, 13, 13, 2)], new(14 / 16f, 0, 1 / 16f), false, 1),
    ];

    private static Leaf[] GateLeaves(int way) =>
    [
        new([B(2, 4, 7, 8, 7, 9), B(2, 11, 7, 8, 14, 9), B(7, 7, 7, 8, 11, 9)], new(1 / 16f, 0, 0.5f), false, way == 0 ? 1 : -1),
        new([B(8, 4, 7, 14, 7, 9), B(8, 11, 7, 14, 14, 9), B(8, 7, 7, 9, 11, 9)], new(15 / 16f, 0, 0.5f), false, way == 0 ? -1 : 1),
    ];

    // La porte : un panneau sur le bord sud de la case, en deux moitiés (le bas plein, le haut vitré).
    private static readonly Box[] DoorLow =
        [B(0, 0, 13, 16, 16, 16), B(2, 2, 12, 14, 7, 13), B(2, 9, 12, 14, 14, 13), B(12, 14, 12, 14, 16, 13, 1)];
    private static readonly Box[] DoorHigh =
        [B(0, 0, 13, 3, 16, 16), B(13, 0, 13, 16, 16, 16), B(3, 0, 13, 13, 4, 16), B(3, 13, 13, 13, 16, 16),
         B(7, 4, 13, 9, 13, 16), B(3, 8, 13, 13, 9, 16), B(3, 4, 14, 13, 13, 15, 2), B(12, 0, 12, 14, 1, 13, 1)];

    private static Leaf[] DoorLeaf(int half) => [new(half == 0 ? DoorLow : DoorHigh, new(2 / 16f, 0, 14 / 16f), false, 1)];

    /// <summary>Les deux moitiés de la porte, tournées des quatre côtés : le bas puis le haut.</summary>
    private static Box[][] DoorShapes(Func<int, Box[]> half) =>
        [.. Enumerable.Range(0, 8).Select(i => Turn(half(i / 4), i % 4))];

    /// <summary>Pour une porte du catalogue : où se trouve l'autre moitié (+1 au-dessus, -1 en dessous). Sinon null.</summary>
    public static int? DoorHalf(Block block)
    {
        if ((int)block < FirstId || Blocks.Get(block) is not { Family: { } family } info) return null;
        var closed = Find(family.Index, Door).First;
        if (info.Item != closed) return null;
        var open = Find(family.Index, Door + " ouverte").First;
        var index = (int)block >= (int)open && (int)block < (int)open + 8 ? (int)block - (int)open : (int)block - (int)closed;
        return index < 4 ? 1 : -1;
    }

    /// <summary>La porte entière, réduite pour tenir dans une case : pour les icônes et la galerie.</summary>
    public static Box[]? WholeDoor(Block item)
    {
        if (DoorHalf(item) != 1) return null;
        return [.. ((Box[][])[Blocks.BoxesOf(item), Blocks.BoxesOf((Block)((int)item + 4))])
            .SelectMany((half, i) => half.Select(b =>
                new Box(0.08f + b.X0 * 0.84f, (i + b.Y0) / 2, 0.45f + (b.Z0 - 0.75f) / 4, 0.08f + b.X1 * 0.84f, (i + b.Y1) / 2, 0.45f + (b.Z1 - 0.75f) / 4, b.Tile)))];
    }

    /// <summary>Vrai si l'on passe de l'un à l'autre en ouvrant ou en fermant.</summary>
    public static bool Toggles(Block current, Block wanted) =>
        (int)current >= FirstId && (int)wanted >= FirstId &&
        Blocks.Get(current).Item == Blocks.Get(wanted).Item && SwingOf(current, 0) is not null;

    /// <summary>La position ouverte d'un battant, calculée par la même rotation que l'animation.</summary>
    private static IEnumerable<Box> Opened(Leaf leaf)
    {
        foreach (var b in leaf.Boxes)
        {
            var p = Rotate(new Vector3(b.X0, b.Y0, b.Z0) - leaf.Pivot, leaf) + leaf.Pivot;
            var q = Rotate(new Vector3(b.X1, b.Y1, b.Z1) - leaf.Pivot, leaf) + leaf.Pivot;
            var low = Vector3.Min(p, q);
            var high = Vector3.Max(p, q);
            yield return new Box(low.X, low.Y, low.Z, high.X, high.Y, high.Z, b.Tile);
        }
    }

    private static Vector3 Rotate(Vector3 v, Leaf leaf) =>
        leaf.AroundX ? new(v.X, -v.Z * leaf.Quarter, v.Y * leaf.Quarter) : new(v.Z * leaf.Quarter, v.Y, -v.X * leaf.Quarter);

    /// <summary>Ajoutés en fin de catalogue : les états ouverts, qui rendent l'objet fermé quand on les casse.</summary>
    private static IEnumerable<Piece> OpenPieces()
    {
        Piece Make(string name, string closed, Mat mat, Box[][] variants) =>
            new(name, "Ouvert.", KitKind.Wood, mat, variants[0], variants.Length, Opens: closed, Variants: variants);

        // Trappe : quatre côtés pour la charnière, en bas puis en haut.
        yield return Make("Trappe ouverte", Trap, Mat.Lambris,
            [.. Enumerable.Range(0, 8).Select(i => Turn([.. TrapLeaves(i >= 4).SelectMany(Opened)], i % 4))]);
        yield return Make("Volets ouverts", Shutters, Mat.Planches,
            [.. Enumerable.Range(0, 4).Select(i => Turn([.. ShutterLeaves.SelectMany(Opened)], i))]);
        // Portillon : deux sens de barrière, deux sens d'ouverture.
        yield return Make("Portillon ouvert", Gate, Mat.Planches,
            [.. Enumerable.Range(0, 4).Select(i => Turn([.. GatePosts, .. GateLeaves(i / 2).SelectMany(Opened)], i % 2))]);
    }

    /// <summary>
    /// Ce que devient ce bloc quand on clique dessus, vu par quelqu'un qui regarde dans la direction
    /// <paramref name="yaw"/> : le battant s'écarte du joueur. Null si le bloc ne s'ouvre pas.
    /// </summary>
    public static Swing? SwingOf(Block block, double yaw)
    {
        if ((int)block < FirstId) return null;
        var info = Blocks.Get(block);
        var family = info.Family!.Index;
        double fx = -Math.Sin(yaw), fz = -Math.Cos(yaw);
        var look = Math.Abs(fx) > Math.Abs(fz) ? fx > 0 ? 1 : 3 : fz > 0 ? 2 : 0;
        foreach (var name in (string[])[Trap, Shutters, Gate, Door])
        {
            var closed = Find(family, name).First;
            var (open, many) = Find(family, name + (name == Shutters ? " ouverts" : name is Trap or Door ? " ouverte" : " ouvert"));
            var opened = (int)block >= (int)open && (int)block < (int)open + many;
            var shut = info.Item == closed && !opened;
            if (!shut && !opened) continue;
            var index = (int)block - (int)(opened ? open : closed);
            if (name == Trap)
            {
                var top = opened ? index / 4 : index;
                var side = opened ? index % 4 : look;
                return new([], TrapLeaves(top == 1), side, (Block)((int)closed + top), (Block)((int)open + side + 4 * top));
            }
            if (name == Door)
                return new([], DoorLeaf(index / 4), index % 4, (Block)((int)closed + index), (Block)((int)open + index));
            if (name == Shutters) return new([], ShutterLeaves, index, (Block)((int)closed + index), (Block)((int)open + index));
            var axis = opened ? index % 2 : index;
            var way = opened ? index / 2 : look == (axis == 0 ? 2 : 3) ? 1 : 0;
            return new(GatePosts, GateLeaves(way), axis, (Block)((int)closed + axis), (Block)((int)open + axis + 2 * way));
        }
        return null;
    }
}
