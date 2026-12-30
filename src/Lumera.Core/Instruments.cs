namespace Lumera.Core;

/// <summary>Ce que disent la boussole et le sablier quand on les tient.</summary>
public static class Instruments
{
    /// <summary>La direction et la distance jusqu'au lit (ou au point d'arrivée).</summary>
    public static string Compass(double dx, double dz, double yaw, bool home)
    {
        var distance = Math.Sqrt(dx * dx + dz * dz);
        var (goal, near) = home ? ("ton lit", "de ton lit") : ("le point d'arrivée", "du point d'arrivée");
        return distance < 4 ? $"Boussole : tu es près {near}."
            : $"Boussole : {Friends.Arrow(dx, dz, (float)yaw)}  {goal} à {distance:F0} blocs";
    }

    /// <summary>L'heure du jour (0,25 = 6 h) et le temps avant que la lumière change.</summary>
    public static string Clock(double time, double daySeconds)
    {
        var minutes = (int)(time * 24 * 60) % (24 * 60);
        static bool Night(double t) => Math.Sin((t - 0.25) * Math.Tau) < -0.1;
        var night = Night(time);
        var ahead = 0.0;
        while (ahead < 1 && Night(time + ahead) == night) ahead += 0.002;
        var seconds = ahead * daySeconds;
        var left = seconds >= 90 ? $"{seconds / 60:F0} min" : $"{seconds:F0} s";
        return $"Sablier : {minutes / 60} h {minutes % 60:00} — {(night ? "l'aube" : "la nuit")} dans {left}";
    }
}
