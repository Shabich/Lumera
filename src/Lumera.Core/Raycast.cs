using System.Numerics;

namespace Lumera.Core;

/// <summary><paramref name="Distance"/> : chemin parcouru le long du regard avant d'entrer dans le bloc.</summary>
public readonly record struct RayHit(BlockPos Block, BlockPos Previous, float Distance = 0);

public static class Raycast
{
    /// <summary>Premier bloc visé (hors air et eau), et la case vide juste avant lui.</summary>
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
            if (b is not (null or Block.Air or Block.Eau) && !Fluids.IsFlow(b) || water && b == Block.Eau) return new RayHit(pos, previous, t);
            previous = pos;
            if (tx <= ty && tx <= tz) { x += sx; t = tx; tx += Step(d.X); }
            else if (ty <= tz) { y += sy; t = ty; ty += Step(d.Y); }
            else { z += sz; t = tz; tz += Step(d.Z); }
        }
        return null;
    }
}
