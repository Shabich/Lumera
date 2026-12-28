using System.Numerics;

namespace Lumera.Core;

/// <summary>
/// Une vraie marche : chaque pied reste posé pendant que le corps avance, puis se lève et repart.
/// Les angles des articulations sont calculés pour que le pied arrive exactement là où il faut.
/// </summary>
public static class Gait
{
    /// <summary>La part du temps où le pied reste à terre.</summary>
    public const float Stance = 0.65f;

    /// <summary>
    /// Où doit être un pied à un moment du pas (0 à 1) : décalage vers l'arrière (positif) et hauteur.
    /// </summary>
    public static (float Back, float Up) Foot(float phase, float stride, float height)
    {
        phase -= MathF.Floor(phase);
        if (phase < Stance) return (stride * (phase / Stance - 0.5f), 0);
        var u = (phase - Stance) / (1 - Stance);
        return (stride * (0.5f - u * u * (3 - 2 * u)), MathF.Sin(MathF.PI * u) * height);
    }

    /// <summary>
    /// Deux os articulés (haut puis bas) : les tangages qui amènent le bout sur la cible.
    /// Les points sont donnés de profil : (z, y). Le genou reste plié du même côté qu'au repos.
    /// </summary>
    public static (float Upper, float Lower) Reach(Vector2 root, Vector2 joint, Vector2 end, Vector2 target)
    {
        static float Angle(Vector2 v) => MathF.Atan2(v.Y, v.X);
        float a = Vector2.Distance(root, joint), b = Vector2.Distance(joint, end);
        var to = target - root;
        var d = Math.Clamp(to.Length(), MathF.Abs(a - b) + 0.001f, a + b - 0.001f);
        var side = MathF.Sign((joint.X - root.X) * (end.Y - joint.Y) - (joint.Y - root.Y) * (end.X - joint.X));
        var upper = Angle(to) - side * MathF.Acos(Math.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1));
        var knee = root + a * new Vector2(MathF.Cos(upper), MathF.Sin(upper));
        var reached = root + d * Vector2.Normalize(to);

        var turnUpper = MathF.IEEERemainder(upper - Angle(joint - root), MathF.Tau);
        var turnLower = MathF.IEEERemainder(Angle(reached - knee) - Angle(end - joint), MathF.Tau);
        // Un tangage positif tourne dans l'autre sens que l'angle mesuré de profil.
        return (-turnUpper, -(turnLower - turnUpper));
    }
}
