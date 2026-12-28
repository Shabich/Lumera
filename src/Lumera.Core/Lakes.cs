namespace Lumera.Core;

/// <summary>Les Lacs Miroirs : des plaines d'eau peu profonde, des îlots, des nénuphars-lampes et des roseaux.</summary>
public sealed partial class TerrainGenerator
{
    /// <summary>De 0 (ailleurs) à 1 (en plein lac).</summary>
    private double Lake(int x, int z) =>
        Math.Clamp((Noise.Fractal2(Seed + 70, x, z, 520, 2) - 36500) / 6000.0, 0, 1) *
        Math.Clamp(1 - Canyon(x, z) * 4, 0, 1) * Math.Clamp(1 - Mist(x, z) * 4, 0, 1) *
        // Le départ reste dans les clairières.
        Math.Clamp((Math.Sqrt((double)x * x + (double)z * z) - 320) / 160, 0, 1);

    public bool IsLake(int x, int z) => Lake(x, z) > 0.5 && HeightAt(x, z) <= WorldConst.SeaLevel + 3;

    /// <summary>Aplanit les terres jusque sous le niveau de l'eau, en laissant des îlots.</summary>
    private int FloodLake(int x, int z, int height)
    {
        var strength = Lake(x, z);
        if (strength <= 0 || height <= WorldConst.SeaLevel - 4) return height;
        var islet = Math.Clamp((Noise.Value2(Seed + 71, x, z, 34) - 42000) / 3000.0, 0, 1);
        var bed = WorldConst.SeaLevel - 3 + islet * 4;
        return (int)Math.Round(height + (bed - height) * strength);
    }
}
