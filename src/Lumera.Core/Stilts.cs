namespace Lumera.Core;

/// <summary>Le village nélis : des maisons sur pilotis reliées à un ponton, au milieu des lacs.</summary>
public sealed partial class TerrainGenerator
{
    private Village? LakeVillageAt(int x, int z, ulong r)
    {
        foreach (var (dx, dz) in ((int, int)[])[(0, 0), (20, 0), (-20, 0), (0, 20), (0, -20), (14, 14), (-14, -14), (14, -14), (-14, 14)])
            if (!IsLake(x + dx, z + dz))
                return null;
        var count = 4 + (int)((r >> 24) % 3);
        var turn = (r >> 27) % 16 / 16.0 * Math.Tau;
        var houses = new List<Nest>();
        for (var i = 0; i < count; i++)
        {
            var h = Noise.Hash(Seed + 43, x, i, z);
            var angle = turn + i * Math.Tau / count;
            var distance = 17 + (int)(h % 4);
            houses.Add(new Nest(x + (int)Math.Round(Math.Cos(angle) * distance), WorldConst.SeaLevel + 1,
                z + (int)Math.Round(Math.Sin(angle) * distance), i < 3 ? (Job)i : Job.Maison));
        }
        return new Village(x, WorldConst.SeaLevel, z, houses, [], People.Neli);
    }

}
