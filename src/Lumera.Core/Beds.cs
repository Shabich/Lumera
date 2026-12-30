namespace Lumera.Core;

/// <summary>
/// Les lits. Un lit tient sur deux blocs, le pied et la tête, tournés dans le sens où l'on regardait en
/// le posant. L'ancien lit d'un seul bloc (<see cref="Block.Lit"/>) reste utilisable dans les mondes
/// d'avant ; c'est aussi l'objet qu'on tient en main.
/// </summary>
public static class Beds
{
    /// <summary>540 à 543 : le pied ; 544 à 547 : la tête. Vers le nord, l'est, le sud, l'ouest.</summary>
    public const int FirstId = 540, EndId = 548;

    private static readonly (int X, int Z)[] Ways = [(0, -1), (1, 0), (0, 1), (-1, 0)];

    public static bool IsPart(Block? b) => b is { } x && (int)x >= FirstId && (int)x < EndId;
    public static bool IsBed(Block? b) => b == Block.Lit || IsPart(b);
    public static bool IsHead(Block b) => IsPart(b) && (int)b >= FirstId + 4;
    public static Block Foot(int facing) => (Block)(FirstId + (facing & 3));
    public static Block Head(int facing) => (Block)(FirstId + 4 + (facing & 3));

    /// <summary>Du pied vers la tête (l'ancien lit : vers le nord).</summary>
    public static (int X, int Z) Toward(Block b) => Ways[IsPart(b) ? ((int)b - FirstId) & 3 : 0];

    /// <summary>La tête du lit est du côté vers lequel on regarde.</summary>
    public static int FacingOf(float yaw)
    {
        double x = -Math.Sin(yaw), z = -Math.Cos(yaw);
        return Math.Abs(x) > Math.Abs(z) ? x > 0 ? 1 : 3 : z > 0 ? 2 : 0;
    }

    /// <summary>L'autre moitié du lit dont un morceau est ici, si elle y est bien ; null sinon.</summary>
    public static BlockPos? Partner(Func<BlockPos, Block?> at, BlockPos p, Block block)
    {
        if (!IsPart(block)) return null;
        var (x, z) = Toward(block);
        var sign = IsHead(block) ? -1 : 1;
        var other = p.Offset(x * sign, 0, z * sign);
        var wanted = (Block)((int)block + (IsHead(block) ? -4 : 4));
        return at(other) == wanted ? other : null;
    }

    /// <summary>La case du pied d'un lit entier dont un morceau est ici ; null : pas de lit, ou lit cassé.</summary>
    public static BlockPos? FootOf(Func<BlockPos, Block?> at, BlockPos p)
    {
        if (at(p) is not { } block) return null;
        if (block == Block.Lit) return p;
        if (Partner(at, p, block) is not { } other) return null;
        return IsHead(block) ? other : p;
    }

    public static bool IsNight(double time) => Math.Sin((time - 0.25) * Math.Tau) < -0.1;

    public static string Status(int asleep, int total) => $"{asleep}/{total} joueurs dorment.";

    private static Box Turn(Box b, int facing) => (facing & 3) switch
    {
        1 => new(1 - b.Z1, b.Y0, b.X0, 1 - b.Z0, b.Y1, b.X1, b.Tile),
        2 => new(1 - b.X1, b.Y0, 1 - b.Z1, 1 - b.X0, b.Y1, 1 - b.Z0, b.Tile),
        3 => new(b.Z0, b.Y0, 1 - b.X1, b.Z1, b.Y1, 1 - b.X0, b.Tile),
        _ => b,
    };

    /// <summary>Les huit morceaux. Dessinés la tête au nord, puis tournés.</summary>
    internal static IEnumerable<BlockInfo> Parts()
    {
        // Texture 0 : la couverture ; 1 : le bois ; 2 : le drap blanc de l'oreiller.
        Box[] foot =
        [
            new(0, 0.15f, 0, 1, 0.3f, 1, 1), new(0, 0.3f, 0, 1, 0.5f, 0.94f),
            new(0.02f, 0, 0.82f, 0.18f, 0.15f, 0.98f, 1), new(0.82f, 0, 0.82f, 0.98f, 0.15f, 0.98f, 1),
            new(0, 0.3f, 0.94f, 1, 0.56f, 1, 1),
        ];
        Box[] head =
        [
            new(0, 0.15f, 0, 1, 0.3f, 1, 1), new(0, 0.3f, 0.06f, 1, 0.5f, 1),
            new(0.14f, 0.5f, 0.12f, 0.86f, 0.62f, 0.5f, 2),
            new(0.02f, 0, 0.02f, 0.18f, 0.15f, 0.18f, 1), new(0.82f, 0, 0.02f, 0.98f, 0.15f, 0.18f, 1),
            new(0, 0.3f, 0, 1, 0.82f, 0.06f, 1),
        ];
        for (var i = 0; i < 8; i++)
        {
            var facing = i & 3;
            var id = (Block)(FirstId + i);
            yield return new BlockInfo(id, "Lit de veilleur", "Clic droit : s'allonger ; ton rêve te ramènera ici.",
                Shape.Boxes, true, false, true, Tile.LaineBraise, Tile.LaineBraise, Tile.LaineBraise)
            {
                Item = Block.Lit,
                Shapes = [.. (i < 4 ? foot : head).Select(b => Turn(b, facing))],
                Extra = [Tile.Planches, Tile.LaineBlanc],
            };
        }
    }
}
