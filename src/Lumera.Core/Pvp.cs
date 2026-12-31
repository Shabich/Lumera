namespace Lumera.Core;

/// <summary>Un tir qui a touché un joueur : qui, par qui, avec quoi, combien de demi-coups, et d'où.</summary>
public readonly record struct PlayerHit(int Target, int By, int Weapon, int Halves, double FromX, double FromZ);

/// <summary>
/// Se taper entre joueurs. La machine de celui qui frappe décide qu'il a touché (ce qu'il voit compte),
/// l'hôte transmet, et la machine de la victime enlève la vie : armure, pavois et répit sont les siens.
/// </summary>
public static class Pvp
{
    /// <summary>Points de vie retirés par demi-coup d'arme (on en a 20).</summary>
    public const double HalfDamage = 0.35;
    /// <summary>Secondes sans reprendre de coup après en avoir reçu un, puis après être revenu à soi.</summary>
    public const double Respite = 0.5, Revival = 3;
    /// <summary>Marge de portée laissée par l'hôte : il voit les joueurs avec un peu de retard.</summary>
    public const double Slack = 4;

    /// <summary>La vie qu'enlève un coup, avant l'armure.</summary>
    public static double Damage(int held, bool behind, bool shielded)
    {
        var halves = Arms.Halves(held);
        if (behind && Arms.Of(held)?.Kind == ArmKind.Dagger) halves *= 3;
        return halves * HalfDamage * (shielded ? 1 - Arms.ShieldBlock : 1);
    }

    /// <summary>La vie qu'enlève un tir, avant l'armure.</summary>
    public static double ShotDamage(int halves, bool shielded) => halves * HalfDamage * (shielded ? 1 - Arms.ShieldBlock : 1);

    /// <summary>Le coup vient-il du dos de celui qui regarde avec ce cap ?</summary>
    public static bool Behind(float yaw, double x, double z, double fromX, double fromZ)
    {
        double dx = fromX - x, dz = fromZ - z, far = Math.Sqrt(dx * dx + dz * dz);
        return far > 0.05 && (-Math.Sin(yaw) * dx - Math.Cos(yaw) * dz) / far < -0.5;
    }

    /// <summary>L'hôte ne refuse que l'impossible : un coup donné de bien trop loin.</summary>
    public static bool Plausible(int held, double dx, double dy, double dz) =>
        Math.Sqrt(dx * dx + dy * dy + dz * dz) <= (Arms.Of(held)?.Reach ?? Arms.HandReach) + Slack;
}
