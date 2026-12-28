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

    private void PlaceSkyTowers(Chunk chunk, int ox, int oz, Village v)
    {
        const int Reach = 23;
        if (ox + 15 < v.X - Reach || ox > v.X + Reach || oz + 15 < v.Z - Reach || oz > v.Z + Reach) return;
        var deck = v.Ground;
        var ground = deck - DeckLift;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        void Disc(int cx, int y, int cz, int radius, Block b)
        {
            for (var dz = -radius; dz <= radius; dz++)
            for (var dx = -radius; dx <= radius; dx++)
                if (dx * dx + dz * dz <= radius * radius + 1)
                    Set(cx + dx, y, cz + dz, b);
        }

        // La terrasse centrale sur ses pilotis, dégagée au-dessus des arbres.
        for (var y = deck + 1; y <= deck + 7; y++) Disc(v.X, y, v.Z, 9, Block.Air);
        Disc(v.X, deck, v.Z, 8, Block.Planches);
        foreach (var (dx, dz) in ((int, int)[])[(-6, -5), (6, -5), (-6, 5), (6, 5)])
            for (var y = ground - 3; y < deck; y++) Set(v.X + dx, y, v.Z + dz, Block.Tronc);
        // Une rose des vents gravée, et le mât central aux fanions.
        for (var k = -6; k <= 6; k++)
        {
            Set(v.X + k, deck, v.Z, Block.PierreSculptee);
            Set(v.X, deck, v.Z + k, Block.PierreSculptee);
        }
        for (var y = 1; y <= 12; y++) Set(v.X, deck + y, v.Z, Block.Tronc);
        Set(v.X, deck + 13, v.Z, Block.CristalAzur);
        for (var k = 1; k <= 4; k++)
        {
            Set(v.X + k, deck + 12, v.Z, Block.FeuillageRose);
            if (k <= 2) Set(v.X + k, deck + 11, v.Z, Block.FeuillageRose);
        }

        foreach (var home in v.Nests)
        {
            int sx = Math.Sign(home.X - v.X), sz = Math.Sign(home.Z - v.Z);
            for (var y = deck + 1; y <= deck + 16; y++) Disc(home.X, y, home.Z, 5, Block.Air);
            // La tour : un fût sous la terrasse, une pièce ronde, un toit pointu.
            for (var y = ground - 3; y < deck; y++) Disc(home.X, y, home.Z, 1, Block.Calcaire);
            Disc(home.X, deck, home.Z, 4, Block.Planches);
            for (var y = 1; y <= 5; y++)
            for (var dz = -4; dz <= 4; dz++)
            for (var dx = -4; dx <= 4; dx++)
            {
                var d = dx * dx + dz * dz;
                if (d is < 10 or > 17) continue;
                // La porte regarde la terrasse.
                var door = y <= 3 && (sx != 0 ? dx * sx < 0 && Math.Abs(dz) <= 1 : dz * sz < 0 && Math.Abs(dx) <= 1);
                var window = y is 3 or 4 && (dx == 0 || dz == 0);
                Set(home.X + dx, deck + y, home.Z + dz, door ? Block.Air : window ? Block.Verre : y == 5 ? Block.PierreSculptee : Block.Calcaire);
            }
            for (var k = 0; k <= 4; k++) Disc(home.X, deck + 6 + k, home.Z, 4 - k, k % 2 == 0 ? Block.Ardoise : Block.RocheCeleste);
            Set(home.X, deck + 5, home.Z, Block.Lanterne);
            // La voile, tendue sur une vergue à côté de la tour.
            for (var y = deck + 11; y <= deck + 16; y++) Set(home.X, y, home.Z, Block.Tronc);
            for (var k = 1; k <= 5; k++)
            for (var y = deck + 11; y <= deck + 16 - (k + 1) / 2; y++)
                Set(home.X - sz * k, y, home.Z + sx * k, (y + k) % 5 == 0 ? Block.Calcaire : Block.PierrePlume);

            var (first, second) = home.Job switch
            {
                Job.Cuisine => (Block.Four, Block.Table),
                Job.Tissage => (Block.Table, Block.Chaise),
                Job.Memoire => (Block.Coffre, Block.Table),
                _ => (Block.Lit, Block.Etabli),
            };
            Set(home.X + sx * 2 + sz, deck + 1, home.Z + sz * 2 + sx, first);
            Set(home.X + sx * 2 - sz, deck + 1, home.Z + sz * 2 - sx, second);

            // La passerelle depuis la terrasse.
            for (var k = 8; k <= 10; k++)
            for (var side = -1; side <= 1; side++)
            {
                int x = v.X + sx * k - sz * side, z = v.Z + sz * k + sx * side;
                Set(x, deck, z, Block.Planches);
                for (var up = 1; up <= 3; up++) Set(x, deck + up, z, Block.Air);
            }
        }

        // Le port : une jetée en diagonale, ses bornes et ses lampes d'azur.
        for (var k = 5; k <= 19; k++)
        for (var side = 0; side <= 2; side++)
        {
            int x = v.X + k + side, z = v.Z + k - side + 1;
            Set(x, deck, z, Block.Planches);
            for (var up = 1; up <= 3; up++) Set(x, deck + up, z, Block.Air);
            if (side != 1 && k % 5 == 4)
            {
                Set(x, deck + 1, z, Block.Tronc);
                Set(x, deck + 2, z, Block.CristalAzur);
            }
        }
        // La liane pour monter depuis le sol de l'île.
        for (var y = ground - 4; y <= deck + 1; y++) Set(v.X - 9, y, v.Z, Block.Liane);
    }
}
