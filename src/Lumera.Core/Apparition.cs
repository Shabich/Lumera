namespace Lumera.Core;

/// <summary>
/// Quand le visage de Lumera paraît dans le ciel. Rare : certaines nuits seulement, autour de minuit,
/// et le même pour tous les joueurs d'un monde.
/// </summary>
public static class Apparition
{
    /// <summary>Une nuit sur trois environ.</summary>
    private const int OneIn = 3;

    /// <param name="time">Heure du monde : 0 et 1 à minuit.</param>
    /// <param name="utcSeconds">L'heure réelle, qui désigne la nuit en cours.</param>
    /// <returns>De 0 (absent) à 1.</returns>
    public static double Glow(long seed, double time, long utcSeconds)
    {
        var fromMidnight = Math.Min(time, 1 - time);
        if (fromMidnight >= 0.09) return 0;
        // Des tranches de 7 minutes : une apparition ne dure jamais plus longtemps.
        if (Noise.Hash(seed + 300, (int)(utcSeconds / 420), 0, 0) % OneIn != 0) return 0;
        return Math.Clamp((0.09 - fromMidnight) / 0.05, 0, 1);
    }
}
