namespace Lumera.Core;

/// <summary>Le petit recul quand on reçoit un coup : bref, doux, sans jamais pousser dans le vide.</summary>
public sealed class Knockback
{
    /// <summary>Longueur totale du recul, en blocs.</summary>
    public const double Distance = 0.5, Duration = 0.18;

    private double _x, _z, _left;

    /// <summary>Repousse à l'opposé de l'endroit d'où vient le coup.</summary>
    public void Start(PlayerBody body, double fromX, double fromZ)
    {
        double dx = body.X - fromX, dz = body.Z - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
        if (far < 0.01) return;
        (_x, _z, _left) = (dx / far, dz / far, Duration);
    }

    public void Stop() => _left = 0;

    public void Step(PlayerBody body, Func<BlockPos, Block?> blockAt, double dt)
    {
        if (_left <= 0) return;
        var part = Math.Min(dt, _left) / Duration * Distance;
        _left -= dt;
        double x = body.X, z = body.Z;
        body.Shove(blockAt, _x * part, _z * part);
        // Au sol, on s'arrête au bord : un coup ne doit pas faire tomber d'une île.
        if (body.OnGround && !body.Flying && !Supported(body, blockAt))
        {
            (body.X, body.Z) = (x, z);
            _left = 0;
        }
    }

    private static bool Supported(PlayerBody body, Func<BlockPos, Block?> blockAt)
    {
        int x = (int)Math.Floor(body.X), y = (int)Math.Floor(body.Y - 0.05), z = (int)Math.Floor(body.Z);
        for (var down = 0; down < 2; down++)
            if (blockAt(new BlockPos(x, y - down, z)) is { } b && (Blocks.IsSolid(b) || Blocks.IsWater(b)))
                return true;
        return false;
    }
}
