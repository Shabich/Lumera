namespace Lumera.Core;

/// <summary>
/// Le village aïran, sur une grande île : une terrasse au-dessus des arbres, quatre tours à voiles et un
/// port où s'amarrent les montures.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int DeckLift = 9;

    private Village? SkyVillageIn(int vx, int vz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(vz * VillageCell); cz <= Cell(vz * VillageCell + VillageCell - 1); cz++)
        for (var cx = Cell(vx * VillageCell); cx <= Cell(vx * VillageCell + VillageCell - 1); cx++)
        {
            if (IslandIn(cx, cz) is not { } island || !HasSkyVillage(island)) continue;
            // Le village entier doit tenir dans sa case.
            if (island.X - vx * VillageCell is < 24 or > VillageCell - 24 || island.Z - vz * VillageCell is < 24 or > VillageCell - 24)
                continue;
            var deck = island.Top + DeckLift;
            var homes = new List<Nest>
            {
                new(island.X, deck, island.Z - 14, Job.Memoire), new(island.X + 14, deck, island.Z, Job.Cuisine),
                new(island.X, deck, island.Z + 14, Job.Tissage), new(island.X - 14, deck, island.Z, Job.Maison),
            };
            return new Village(island.X, deck, island.Z, homes, [], People.Airan);
        }
        return null;
    }

    /// <summary>Une grande île sur deux, à peu près, est habitée.</summary>
    public static bool HasSkyVillage(in Island island) =>
        island.Radius >= 27 && island.Seed % 3 != 0 && island.Top + DeckLift + 20 < WorldConst.Height;
}
