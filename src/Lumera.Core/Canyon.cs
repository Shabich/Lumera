namespace Lumera.Core;

/// <summary>Les Canyons d'Ambre : plateaux en strates, gorges profondes, arches et ronces-braises.</summary>
public sealed partial class TerrainGenerator
{
    private const int ArchCell = 40;

    /// <summary>De 0 (ailleurs) à 1 (en plein canyon). Le bord monte en pente.</summary>
    private double Canyon(int x, int z) =>
        Math.Clamp((Noise.Fractal2(Seed + 25, x, z, 520, 2) - 40500) / 2500.0, 0, 1) *
        // Le départ reste dans les clairières.
        Math.Clamp((Math.Sqrt((double)x * x + (double)z * z) - 320) / 160, 0, 1);

    public bool IsCanyon(int x, int z) => Canyon(x, z) > 0.5 && HeightAt(x, z) > WorldConst.SeaLevel + 2;

    /// <summary>Soulève un plateau sur la terre ferme et y taille des gorges sinueuses.</summary>
    private int CarveCanyon(int x, int z, int height)
    {
        var strength = Canyon(x, z) * Math.Clamp((height - WorldConst.SeaLevel - 2) / 8.0, 0, 1);
        if (strength <= 0) return height;
        // Le plateau est plat par paliers ; la gorge suit la ligne médiane d'un bruit.
        var plateau = height + (int)(strength * 22);
        plateau -= (int)(strength * (((plateau % 6) + 6) % 6) * 0.7);
        var gorge = Math.Abs(Noise.Fractal2(Seed + 26, x, z, 170, 2) - 32768);
        var cut = Math.Clamp((3600 - gorge) / 1400.0, 0, 1) * strength;
        return plateau + (int)((WorldConst.SeaLevel + 3 - plateau) * cut);
    }

    /// <summary>La couleur d'une strate dépend seulement de la hauteur : elles s'alignent d'une paroi à l'autre.</summary>
    private static Block Stratum(int y) => ((y / 3) % 4) switch
    {
        0 => Block.GresRose,
        2 => Block.GresSombre,
        _ => Block.GresAmbre,
    };

    /// <summary>Une arche de grès dans certaines cases de 40×40 : centre, sol, rayon, sens.</summary>
    public (int X, int Ground, int Z, int Radius, bool AlongX)? ArchIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 27, cx, 0, cz);
        var x = cx * ArchCell + 12 + (int)(r % 16);
        var z = cz * ArchCell + 12 + (int)((r >> 8) % 16);
        if ((r >> 16) % 3 != 0 || !IsCanyon(x, z)) return null;
        return (x, HeightAt(x, z), z, 6 + (int)((r >> 20) % 4), (r >> 24) % 2 == 0);
    }

    private void PlaceArches(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)ArchCell);
        for (var cz = Cell(oz - 11); cz <= Cell(oz + 26); cz++)
        for (var cx = Cell(ox - 11); cx <= Cell(ox + 26); cx++)
        {
            if (ArchIn(cx, cz) is not { } arch) continue;
            var radius = arch.Radius;
            // Un demi-anneau épais, dont les pieds s'enfoncent dans le sol.
            for (var along = -radius - 1; along <= radius + 1; along++)
            for (var up = -8; up <= radius + 1; up++)
            {
                var d = Math.Sqrt(along * along + Math.Pow(Math.Max(up, 0), 2));
                if (d < radius - 1.5 || d > radius + 1) continue;
                var y = arch.Ground + up;
                for (var side = 0; side < 2; side++)
                    Put(chunk, arch.X - ox + (arch.AlongX ? along : side), y, arch.Z - oz + (arch.AlongX ? side : along), Stratum(y));
            }
        }
    }
}
