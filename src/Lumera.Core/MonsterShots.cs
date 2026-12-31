namespace Lumera.Core;

/// <summary>Ce que devient un projectile : il file encore, il touche, ou il s'écrase (mur ou fin de course).</summary>
public enum ShotFate { Flying, Hit, Gone }

/// <summary>
/// La boule lancée par un tireur : elle vole tout droit vers l'endroit visé au départ.
/// Un mur l'arrête, et un pas de côté suffit à l'éviter.
/// </summary>
public sealed class MonsterShot
{
    public const double Speed = 14, Touch = 0.7;
    /// <summary>Secondes entre deux tirs ; un tir qui touche fait les dégâts de tout cet intervalle.</summary>
    public const double Volley = 1.1;

    public double X { get; private set; }
    public double Y { get; private set; }
    public double Z { get; private set; }
    private readonly double _dx, _dy, _dz;
    private double _left;

    private MonsterShot(double x, double y, double z, double dx, double dy, double dz, double range) =>
        (X, Y, Z, _dx, _dy, _dz, _left) = (x, y, z, dx, dy, dz, range);

    /// <summary>Tire du point de départ vers la poitrine visée ; la course continue un peu au-delà.</summary>
    public static MonsterShot Aim((double X, double Y, double Z) from, (double X, double Y, double Z) to)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y, dz = to.Z - from.Z;
        var far = Math.Max(0.01, Math.Sqrt(dx * dx + dy * dy + dz * dz));
        return new(from.X, from.Y, from.Z, dx / far, dy / far, dz / far, far + 5);
    }

    /// <summary>Avance la boule. (px, py, pz) : les pieds de celui qu'elle peut toucher, là où il est maintenant.</summary>
    public ShotFate Fly(Func<BlockPos, Block?> blockAt, double px, double py, double pz, double dt)
    {
        for (var way = Speed * dt; way > 0; way -= 0.25)
        {
            var step = Math.Min(0.25, way);
            (X, Y, Z) = (X + _dx * step, Y + _dy * step, Z + _dz * step);
            double ux = X - px, uz = Z - pz, uy = Y - Math.Clamp(Y, py + 0.2, py + 1.6);
            if (ux * ux + uy * uy + uz * uz < Touch * Touch) return ShotFate.Hit;
            if (blockAt(new((int)Math.Floor(X), (int)Math.Floor(Y), (int)Math.Floor(Z))) is { } b && Blocks.IsSolid(b))
                return ShotFate.Gone;
            if ((_left -= step) <= 0) return ShotFate.Gone;
        }
        return ShotFate.Flying;
    }
}

public sealed partial class Wildlife
{
    /// <summary>L'attaque à distance en cours de cette créature ; null si elle ne tire pas.</summary>
    public static Menace? Shooting(Creature c)
    {
        var menace = c.Anim switch
        {
            Anim.Riposte when c.Legend != LegendState.Captured && Bosses.TryGetValue(c.Species, out var boss) => boss.Volley,
            Anim.Curieux => Monsters.GetValueOrDefault(c.Species),
            Anim.Riposte => Ripostes.GetValueOrDefault(c.Species),
            _ => null,
        };
        return menace is { Tactic: Tactic.Shoot } ? menace : null;
    }

    /// <summary>Où est sa gueule : de combien devant elle, et à quelle hauteur.</summary>
    private static (double Ahead, double High) Mouth(Species s)
    {
        // La boîte de visée du grand dragon ne va pas jusqu'à sa tête, loin devant.
        if (s == Species.Dragon) return (21, 18.5);
        var (half, _, top) = Hitbox(s);
        return (half, top * 0.65);
    }

    /// <summary>D'où part son tir : devant elle, à la hauteur de sa tête (haut pour un dragon, bas pour une salamandre).</summary>
    public static (double X, double Y, double Z) Muzzle(Creature c)
    {
        var (ahead, high) = Mouth(c.Species);
        return (c.X - Math.Sin(c.Yaw) * ahead, c.Y + high, c.Z - Math.Cos(c.Yaw) * ahead);
    }

    /// <summary>Vrai si la boule, partie de sa gueule tournée vers la cible, l'atteindrait sans rencontrer de mur.</summary>
    public static bool LineOfFire(Func<BlockPos, Block?> blockAt, Creature c, double x, double y, double z)
    {
        var (ahead, high) = Mouth(c.Species);
        double flat = Math.Max(0.01, Math.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)));
        double fx = c.X + (x - c.X) / flat * ahead, fy = c.Y + high, fz = c.Z + (z - c.Z) / flat * ahead;
        double dx = x - fx, dy = y + 1.1 - fy, dz = z - fz;
        var far = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        for (var t = 0.0; t < far - MonsterShot.Touch; t += 0.25)
            if (blockAt(new((int)Math.Floor(fx + dx * t / far), (int)Math.Floor(fy + dy * t / far), (int)Math.Floor(fz + dz * t / far))) is { } b &&
                Blocks.IsSolid(b))
                return false;
        return true;
    }

    /// <summary>Vrai si aucun bloc plein ne sépare la créature de la poitrine de sa victime.</summary>
    public static bool Sees(Func<BlockPos, Block?> blockAt, Creature c, double x, double y, double z)
    {
        double dx = x - c.X, dy = y + 1.2 - (c.Y + 0.8), dz = z - c.Z;
        var far = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        for (var t = 0.2; t < far - 0.2; t += 0.2)
            if (blockAt(new((int)Math.Floor(c.X + dx * t / far), (int)Math.Floor(c.Y + 0.8 + dy * t / far), (int)Math.Floor(c.Z + dz * t / far))) is { } b &&
                Blocks.IsOpaque(b))
                return false;
        return true;
    }
}
