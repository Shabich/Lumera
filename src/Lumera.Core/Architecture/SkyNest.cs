namespace Lumera.Core;

/// <summary>Les nids de dragons, au sommet des grandes îles restées sauvages.</summary>
public sealed partial class TerrainGenerator
{
    private const int NestReach = 8;

    /// <summary>Le centre du nid de cette île (hauteur de son sol), s'il y en a un.</summary>
    public (int X, int Y, int Z)? DragonNestOn(in Island island) =>
        island.Radius >= 16 && island.Seed % 3 == 1 && !HasSkyVillage(island) && ObservatoryOn(island) is null
            ? (island.X, IslandTopAt(island, island.X, island.Z), island.Z)
            : null;

    private void PlaceSkyNests(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)IslandCell);
        for (var cz = Cell(oz - NestReach); cz <= Cell(oz + 15 + NestReach); cz++)
        for (var cx = Cell(ox - NestReach); cx <= Cell(ox + 15 + NestReach); cx++)
            if (IslandIn(cx, cz) is { } island && DragonNestOn(island) is { } nest && Near(nest.X, nest.Z, ox, oz, NestReach))
                SkyNest(chunk, ox, oz, island, nest);
    }

    private void SkyNest(Chunk chunk, int ox, int oz, in Island island, (int X, int Y, int Z) nest)
    {
        void Set(int x, int y, int z, Block b) => Put(chunk, nest.X + x - ox, nest.Y + y, nest.Z + z - oz, b);
        for (var z = -NestReach; z <= NestReach; z++)
        for (var x = -NestReach; x <= NestReach; x++)
        {
            var flat = x * x + z * z;
            if (flat > NestReach * NestReach) continue;
            var roll = Noise.Hash(Seed + 120, nest.X + x, 0, nest.Z + z);
            for (var y = 1; y <= 11; y++) Set(x, y, z, Block.Air);
            // Un sol de niveau, porté jusqu'à la roche de l'île.
            for (var y = 0; y >= -4; y--)
                Set(x, y, z, flat < 30 && y == 0 ? Block.SableAmbre : Block.RocheCeleste);
            // La couronne : des troncs et des racines enchevêtrés.
            if (flat is >= 30 and <= 52)
            {
                Set(x, 1, z, Block.RacineAncienne);
                if (roll % 3 != 0) Set(x, 2, z, roll % 5 == 0 ? Block.OsFossile : Block.RacineAncienne);
                if (roll % 7 == 0) Set(x, 3, z, Block.RacineAncienne);
            }
        }
        // Les œufs, d'une couleur tirée au sort pour chaque île.
        var family = (int)(island.Seed / 7 % (uint)Kit.Families.Length);
        foreach (var (x, z) in new[] { (0, 0), (-2, 1), (1, -2), (2, 2) })
            Set(x, 1, z, Decor(family, "Œuf de dragon"));
        var a = DeepPlan(chunk, ox, oz, SkyKit, nest.X, nest.Y, nest.Z);
        foreach (var (x, z) in new[] { (7, 2), (-7, -2), (2, -7), (-2, 7) }) a.Put(x, 1, z, "Grappe de cristaux");
        Treasure(chunk, ox, oz, nest.X - 3, nest.Y + 1, nest.Z - 2, (Items.Ecaille, 3), ((int)Block.PierrePlume, 8), (Items.Baie, 6));
    }
}
