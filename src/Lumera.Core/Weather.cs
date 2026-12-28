namespace Lumera.Core;

/// <summary>Le temps qu'il fait : des averses de quelques minutes, décidées par l'hôte pour tous.</summary>
public static class Weather
{
    public const int Slot = 300;
    private const int Ramp = 30;

    /// <summary>De 0 (sec) à 1 (averse), à tel instant dans tel monde.</summary>
    public static float Rain(int seed, double seconds)
    {
        var slot = (long)Math.Floor(seconds / Slot);
        // Une tranche sur quatre environ est pluvieuse.
        if (Noise.Hash(seed + 50, (int)slot, 0, 0) % 4 != 0) return 0;
        var into = seconds - slot * (double)Slot;
        return (float)Math.Clamp(Math.Min(into, Slot - into) / Ramp, 0, 1);
    }
}
