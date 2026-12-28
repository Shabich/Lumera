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

    private void PlaceHalls(Chunk chunk, int ox, int oz, Village v)
    {
        const int Reach = 22;
        if (ox + 15 < v.X - Reach || ox > v.X + Reach || oz + 15 < v.Z - Reach || oz > v.Z + Reach) return;
        var g = v.Ground;
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);

        // La place et les halles sont mises à niveau : on remblaie dessous, on dégage dessus.
        void Level(int x, int z, Block top)
        {
            for (var y = Math.Min(HeightAt(x, z), g) - 1; y < g; y++) Set(x, y, z, Block.Terre);
            Set(x, g, z, top);
            for (var y = g + 1; y <= g + 18; y++) Set(x, y, z, Block.Air);
        }

        for (var dz = -7; dz <= 7; dz++)
        for (var dx = -7; dx <= 7; dx++)
        {
            var d = dx * dx + dz * dz;
            Level(v.X + dx, v.Z + dz, d is >= 20 and <= 30 ? Block.PierreSculptee : (dx + dz) % 2 == 0 ? Block.Pierre : Block.Calcaire);
        }
        // Au centre, la pierre dressée.
        for (var y = 1; y <= 5; y++) Set(v.X, g + y, v.Z, y == 4 ? Block.Glyphe : Block.PierreSculptee);
        Set(v.X, g + 6, v.Z, Block.Lanterne);

        // Les potagers aux quatre coins.
        foreach (var (sx, sz) in ((int, int)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
        for (var dz = 8; dz <= 13; dz++)
        for (var dx = 8; dx <= 13; dx++)
        {
            int x = v.X + sx * dx, z = v.Z + sz * dz;
            var rim = dx is 8 or 13 || dz is 8 or 13;
            Level(x, z, rim ? Block.PierreMoussue : Block.Terre);
            if (!rim) Set(x, g + 1, z, sx * sz > 0 ? Block.BleMur : Block.BuissonBaies);
        }

        // Les halles. « a » court le long de la façade, « b » s'enfonce en s'éloignant de la place.
        for (var side = 0; side < 4; side++)
        {
            var (fx, fz) = side switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
            int X(int a, int b) => v.X + fx * (9 + b) - fz * a;
            int Z(int a, int b) => v.Z + fz * (9 + b) + fx * a;
            for (var b = 0; b <= 9; b++)
            for (var a = -6; a <= 6; a++)
            {
                Level(X(a, b), Z(a, b), Block.Calcaire);
                var wall = Math.Abs(a) == 6 || b is 0 or 9;
                var door = b == 0 && Math.Abs(a) <= 2;
                var corner = Math.Abs(a) == 6 && b is 0 or 9;
                var window = !corner && !door && (b == 4 || b == 5) && Math.Abs(a) == 6;
                for (var y = 1; y <= 7 && wall; y++)
                    Set(X(a, b), g + y, Z(a, b),
                        door && y <= 6 ? Block.Air : window && y is >= 3 and <= 5 ? Block.Verre
                        : corner || y == 7 || (b == 0 && Math.Abs(a) == 3) ? Block.PierreSculptee : Block.Pierre);
                // Le toit à deux pans, et son faîte.
                var roof = g + 8 + (6 - Math.Abs(a)) / 2;
                Set(X(a, b), roof, Z(a, b), a == 0 ? Block.PierreMoussue : Block.Ardoise);
                if (b is 0 or 9)
                    for (var y = g + 8; y < roof; y++) Set(X(a, b), y, Z(a, b), Block.Pierre);
            }
            Set(X(0, 0), g + 8, Z(0, 0), Block.Glyphe);
            foreach (var a in (int[])[-3, 3])
            {
                Set(X(a, -1), g + 1, Z(a, -1), Block.PierreSculptee);
                Set(X(a, -1), g + 2, Z(a, -1), Block.Lanterne);
            }
            // Le mobilier à la taille des géants.
            for (var b = 4; b <= 6; b++)
            for (var a = 2; a <= 4; a++)
            {
                Set(X(a, b), g + 2, Z(a, b), Block.Planches);
                if (a != 3 && b != 5) Set(X(a, b), g + 1, Z(a, b), Block.Tronc);
            }
            for (var b = 3; b <= 7; b++)
            for (var a = -5; a <= -3; a++)
                Set(X(a, b), g + 1, Z(a, b), b == 7 ? Block.Planches : Block.Mousse);
            Set(X(0, 8), g + 1, Z(0, 8), side switch { 0 => Block.Four, 1 => Block.Table, 2 => Block.Coffre, _ => Block.Etabli });
            Set(X(0, 4), g + 7, Z(0, 4), Block.Lanterne);
        }
    }
}
