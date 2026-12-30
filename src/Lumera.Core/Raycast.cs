using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// <paramref name="Distance"/> : chemin parcouru le long du regard avant de toucher le bloc.
/// <paramref name="Previous"/> : la case contre la face touchée.
/// </summary>
public readonly record struct RayHit(BlockPos Block, BlockPos Previous, float Distance = 0);

public static class Raycast
{
    /// <summary>
    /// Premier bloc visé (hors air et eau), et la case vide contre la face touchée. Les blocs fins (torche,
    /// échelle, tapis, cadre…) se visent sur leur vraie forme : le regard passe à côté.
    /// </summary>
    public static RayHit? Cast(Func<BlockPos, Block?> blockAt, Vector3 origin, Vector3 direction, float maxDistance, bool water = false)
    {
        var d = Vector3.Normalize(direction);
        int x = (int)MathF.Floor(origin.X), y = (int)MathF.Floor(origin.Y), z = (int)MathF.Floor(origin.Z);
        int sx = MathF.Sign(d.X), sy = MathF.Sign(d.Y), sz = MathF.Sign(d.Z);
        static float First(float o, int cell, float dir) =>
            dir == 0 ? float.PositiveInfinity : (dir > 0 ? cell + 1 - o : o - cell) / MathF.Abs(dir);
        static float Step(float dir) => dir == 0 ? float.PositiveInfinity : 1 / MathF.Abs(dir);
        float tx = First(origin.X, x, d.X), ty = First(origin.Y, y, d.Y), tz = First(origin.Z, z, d.Z);
        var previous = new BlockPos(x, y, z);

        for (var t = 0f; t <= maxDistance;)
        {
            var pos = new BlockPos(x, y, z);
            var b = blockAt(pos);
            if (b is not (null or Block.Air or Block.Eau) && !Fluids.IsFlow(b) || water && b == Block.Eau)
            {
                // Au seau, une plante des mers compte comme la case d'eau où elle vit.
                if (Whole(b!.Value) || water && Blocks.IsAquatic(b)) return new RayHit(pos, previous, t);
                if (Touch(blockAt, pos, b.Value, origin, d) is { } touched && touched.Distance <= maxDistance)
                {
                    var side = pos.Offset(touched.X, touched.Y, touched.Z);
                    // Si la case contre la face est occupée, on garde la dernière case traversée.
                    var free = blockAt(side) is not { } there || there is Block.Air || Blocks.IsWater(there) || Fluids.IsFlow(there);
                    return new RayHit(pos, side != pos && free ? side : previous, touched.Distance);
                }
            }
            previous = pos;
            if (tx <= ty && tx <= tz) { x += sx; t = tx; tx += Step(d.X); }
            else if (ty <= tz) { y += sy; t = ty; ty += Step(d.Y); }
            else { z += sz; t = tz; tz += Step(d.Z); }
        }
        return null;
    }

    private static bool Whole(Block b) => Blocks.Get(b).Shape is Shape.Cube or Shape.Liquid;

    /// <summary>En dessous de cette largeur (torche, tige), un volume est épaissi pour rester facile à viser.</summary>
    private const float Thinnest = 6 / 16f;

    private static readonly Box[] PlantBoxes = [new(0.15f, 0, 0.15f, 0.85f, 1, 0.85f)];

    /// <summary>Les volumes qu'on peut viser dans cette case (coordonnées de 0 à 1).</summary>
    public static IEnumerable<Box> Targets(Func<BlockPos, Block?> blockAt, BlockPos pos, Block block)
    {
        // L'échafaudage est ajouré, et le gâteau rapetisse à chaque part : on les vise toujours au même endroit.
        if (block == Block.Echafaudage) return [new(0, 0, 0, 1, 1, 1)];
        if (Essentials.IsCake(block)) return Blocks.BoxesOf(Block.Gateau);
        var info = Blocks.Get(block);
        Block At(int dx, int dy, int dz) => blockAt(pos.Offset(dx, dy, dz)) ?? Block.Air;
        switch (info.Shape)
        {
            case Shape.Cross:
                return PlantBoxes;
            case Shape.Door:
                return [Blocks.DoorBox(block, Blocks.IsOpaque(At(-1, 0, 0)) || Blocks.IsOpaque(At(1, 0, 0)))];
            case Shape.Boxes:
                if (block == Block.Cristal && info.Shapes is null)
                {
                    var open = 0;
                    foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(1, 0), (-1, 0), (0, 1), (0, -1)])
                        if (!Blocks.IsOpaque(At(dx, 0, dz))) open++;
                    return open >= 3 ? Blocks.Crystal(At(0, -1, 0), At(0, 1, 0)).Select(Thicken) : [new(0, 0, 0, 1, 1, 1)];
                }
                return Blocks.BoxesAt(block, (dx, dz) => At(dx, 0, dz)).Select(Thicken);
            default:
                return [new(0, 0, 0, 1, 1, 1)];
        }
    }

    private static Box Thicken(Box box)
    {
        if (box.X1 - box.X0 >= Thinnest || box.Z1 - box.Z0 >= Thinnest) return box;
        float cx = (box.X0 + box.X1) / 2, cz = (box.Z0 + box.Z1) / 2, half = Thinnest / 2;
        return box with { X0 = cx - half, X1 = cx + half, Z0 = cz - half, Z1 = cz + half };
    }

    /// <summary>Le premier volume touché : la distance, et la direction de la face touchée (nulle si l'œil est dedans).</summary>
    private static (float Distance, int X, int Y, int Z)? Touch(
        Func<BlockPos, Block?> blockAt, BlockPos pos, Block block, Vector3 origin, Vector3 d)
    {
        var o = origin - new Vector3(pos.X, pos.Y, pos.Z);
        (float Distance, int X, int Y, int Z)? best = null;
        foreach (var box in Targets(blockAt, pos, block))
        {
            float enter = 0, leave = float.PositiveInfinity;
            var face = (X: 0, Y: 0, Z: 0);
            if (!Slab(o.X, d.X, box.X0, box.X1, ref enter, ref leave, out var onX)) continue;
            if (onX) face = (-MathF.Sign(d.X), 0, 0);
            if (!Slab(o.Y, d.Y, box.Y0, box.Y1, ref enter, ref leave, out var onY)) continue;
            if (onY) face = (0, -MathF.Sign(d.Y), 0);
            if (!Slab(o.Z, d.Z, box.Z0, box.Z1, ref enter, ref leave, out var onZ)) continue;
            if (onZ) face = (0, 0, -MathF.Sign(d.Z));
            if (best is null || enter < best.Value.Distance) best = (enter, face.X, face.Y, face.Z);
        }
        return best;
    }

    /// <summary>Resserre le passage du regard entre deux plans ; <paramref name="entered"/> : c'est par ce côté qu'il entre.</summary>
    private static bool Slab(float o, float d, float low, float high, ref float enter, ref float leave, out bool entered)
    {
        entered = false;
        if (MathF.Abs(d) < 1e-6f) return o >= low && o <= high;
        float a = (low - o) / d, b = (high - o) / d;
        if (a > b) (a, b) = (b, a);
        if (a > enter) { enter = a; entered = true; }
        leave = MathF.Min(leave, b);
        return enter <= leave;
    }
}
