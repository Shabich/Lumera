namespace Lumera.Core;

/// <summary>Le village orune : quatre halles de pierre aux portes immenses autour d'une place, dans une haute vallée.</summary>
public sealed partial class TerrainGenerator
{
    private Village? HighVillageAt(int x, int z, ulong r)
    {
        var ground = HeightAt(x, z);
        if (ground is < 208 or > 265) return null;
        foreach (var (dx, dz) in ((int, int)[])[(20, 0), (-20, 0), (0, 20), (0, -20), (15, 15), (-15, -15), (15, -15), (-15, 15)])
        {
            var around = HeightAt(x + dx, z + dz);
            if (Math.Abs(around - ground) > 9 || Canyon(x + dx, z + dz) > 0.3 || Mist(x + dx, z + dz) > 0.3 || IsLake(x + dx, z + dz))
                return null;
        }
        // Chaque habitant se tient devant sa halle, côté place.
        var homes = new List<Nest>
        {
            new(x, ground, z - 8, Job.Cuisine), new(x + 8, ground, z, Job.Tissage),
            new(x, ground, z + 8, Job.Memoire), new(x - 8, ground, z, Job.Maison),
        };
        return new Village(x, ground, z, homes, [], People.Orune);
    }
}
