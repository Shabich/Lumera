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
            var distance = 14 + (int)(h % 4);
            houses.Add(new Nest(x + (int)Math.Round(Math.Cos(angle) * distance), WorldConst.SeaLevel + 1,
                z + (int)Math.Round(Math.Sin(angle) * distance), i < 3 ? (Job)i : Job.Maison));
        }
        return new Village(x, WorldConst.SeaLevel, z, houses, [], People.Neli);
    }

    private void PlaceStilts(Chunk chunk, int ox, int oz, Village v)
    {
        void Set(int x, int y, int z, Block b) => Put(chunk, x - ox, y, z - oz, b);
        const int deck = WorldConst.SeaLevel + 1;
        void Stilt(int x, int z)
        {
            for (var y = deck - 8; y < deck; y++) Set(x, y, z, Block.Tronc);
        }

        foreach (var house in v.Nests)
        {
            for (var y = deck + 1; y <= deck + 7; y++)
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
                Set(house.X + dx, y, house.Z + dz, Block.Air);
            // La porte regarde le ponton.
            int toX = v.X - house.X, toZ = v.Z - house.Z;
            var (doorX, doorZ) = Math.Abs(toX) > Math.Abs(toZ) ? (Math.Sign(toX), 0) : (0, Math.Sign(toZ));
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
            {
                Set(house.X + dx, deck, house.Z + dz, Block.Planches);
                var wall = Math.Max(Math.Abs(dx), Math.Abs(dz)) == 2;
                if (!wall) continue;
                var corner = Math.Abs(dx) == 2 && Math.Abs(dz) == 2;
                var door = dx == doorX * 2 && dz == doorZ * 2;
                var window = !corner && (dx == 0 || dz == 0) && !door;
                for (var y = 1; y <= 3; y++)
                    Set(house.X + dx, deck + y, house.Z + dz,
                        door && y < 3 ? Block.Air : corner ? Block.Tronc : window && y == 2 ? Block.Verre : Block.Planches);
            }
            // Toit de roseaux séchés, en gradins.
            for (var step = 0; step < 3; step++)
            for (var dz = -3 + step; dz <= 3 - step; dz++)
            for (var dx = -3 + step; dx <= 3 - step; dx++)
                Set(house.X + dx, deck + 4 + step, house.Z + dz, Block.SableAmbre);
            foreach (var (cx, cz) in ((int, int)[])[(-3, -3), (3, -3), (-3, 3), (3, 3)]) Stilt(house.X + cx, house.Z + cz);
            Set(house.X, deck + 3, house.Z, Block.Lanterne);
            var (first, second) = house.Job switch
            {
                Job.Cuisine => (Block.Four, Block.Table),
                Job.Tissage => (Block.Table, Block.Chaise),
                Job.Memoire => (Block.Coffre, Block.Chaise),
                _ => (Block.Lit, Block.Table),
            };
            Set(house.X - doorX + doorZ, deck + 1, house.Z - doorZ + doorX, first);
            Set(house.X - doorX - doorZ, deck + 1, house.Z - doorZ - doorX, second);
        }

        // Le ponton central, puis les passerelles jusqu'aux portes.
        for (var dz = -5; dz <= 5; dz++)
        for (var dx = -5; dx <= 5; dx++)
        {
            for (var y = deck + 1; y <= deck + 4; y++) Set(v.X + dx, y, v.Z + dz, Block.Air);
            Set(v.X + dx, deck, v.Z + dz, Block.Planches);
            if (Math.Abs(dx) == 5 && Math.Abs(dz) == 5)
            {
                Stilt(v.X + dx, v.Z + dz);
                Set(v.X + dx, deck + 1, v.Z + dz, Block.Tronc);
                Set(v.X + dx, deck + 2, v.Z + dz, Block.Lanterne);
            }
        }
        foreach (var house in v.Nests)
        {
            int toX = v.X - house.X, toZ = v.Z - house.Z;
            var (doorX, doorZ) = Math.Abs(toX) > Math.Abs(toZ) ? (Math.Sign(toX), 0) : (0, Math.Sign(toZ));
            double sx = house.X + doorX * 3, sz = house.Z + doorZ * 3, dx = v.X - sx, dz = v.Z - sz;
            var length = Math.Sqrt(dx * dx + dz * dz);
            for (var s = 0.0; s <= length - 4; s += 0.5)
            for (var a = 0; a <= 1; a++)
            for (var b = 0; b <= 1; b++)
            {
                int x = (int)Math.Floor(sx + dx / length * s) + a, z = (int)Math.Floor(sz + dz / length * s) + b;
                Set(x, deck, z, Block.Planches);
                // Les murs de la maison restent debout.
                if (Math.Max(Math.Abs(x - house.X), Math.Abs(z - house.Z)) > 2)
                    for (var y = deck + 1; y <= deck + 3; y++) Set(x, y, z, Block.Air);
                if (s % 4 == 2 && a == 0 && b == 0) Stilt(x, z);
            }
        }
    }
}
