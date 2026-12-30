namespace Lumera.Core;

/// <summary>
/// Les eaux des mondes récents. Lacs : arbres les pieds dans l'eau, bosquets de bambou-lune, lotus géants et
/// arches moussues. Mers : aiguilles karstiques débordantes de verdure et îlots de sable à palmiers.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int LakeCell = 17, IsletCell = 120, LacsKit = 4, MerKit = 6, IsletReach = 16;

    private void PlaceWaterDecor(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);

        for (var cz = Cell(oz - 9, LakeCell); cz <= Cell(oz + 24, LakeCell); cz++)
        for (var cx = Cell(ox - 9, LakeCell); cx <= Cell(ox + 24, LakeCell); cx++)
        {
            var r = Noise.Hash(Seed + 330, cx, 0, cz);
            var x = cx * LakeCell + 2 + (int)((r >> 8) % (LakeCell - 4));
            var z = cz * LakeCell + 2 + (int)((r >> 16) % (LakeCell - 4));
            if (Lake(x, z) <= 0.6 || Built(x, z)) continue;
            var bed = HeightAt(x, z);
            if (bed > WorldConst.SeaLevel + 2 || bed < WorldConst.SeaLevel - 6 || NearLakeStone(x, z)) continue;
            var kind = r % 100;
            if (kind < 20 && bed < WorldConst.SeaLevel) Mangrove(chunk, ox, oz, x, bed, z, r);
            else if (kind < 42 && bed >= WorldConst.SeaLevel - 2) Bamboo(chunk, ox, oz, x, z, r);
            else if (kind < 70 && bed <= WorldConst.SeaLevel - 2) Lotus(chunk, ox, oz, x, z, r);
            else if (kind < 76 && bed < WorldConst.SeaLevel) MossArch(chunk, ox, oz, x, z, r);
        }

        for (var cz = Cell(oz - IsletReach, IsletCell); cz <= Cell(oz + 15 + IsletReach, IsletCell); cz++)
        for (var cx = Cell(ox - IsletReach, IsletCell); cx <= Cell(ox + 15 + IsletReach, IsletCell); cx++)
            if (IsletIn(cx, cz) is { } islet) Islet(chunk, ox, oz, islet.X, islet.Z, islet.Radius, islet.Roll);
    }

    private bool NearLakeStone(int x, int z)
    {
        var (cx, cz) = ((int)Math.Floor(x / (double)StoneCell), (int)Math.Floor(z / (double)StoneCell));
        for (var j = cz - 1; j <= cz + 1; j++)
        for (var i = cx - 1; i <= cx + 1; i++)
            if (LakeStoneIn(i, j) is { } s && Math.Abs(s.X - x) < 8 && Math.Abs(s.Z - z) < 8) return true;
        return false;
    }

    /// <summary>Un arbre des eaux : des racines en arceaux, un fût penché et une couronne plate d'où tombent des lianes.</summary>
    private void Mangrove(Chunk chunk, int ox, int oz, int x, int bed, int z, ulong r)
    {
        void Set(int wx, int y, int wz, Block b) => Put(chunk, wx - ox, y, wz - oz, b);
        var knee = WorldConst.SeaLevel + 3;
        var top = knee + 5 + (int)((r >> 24) % 6);
        var (lx, lz) = Compass[(r >> 32) % 16];
        for (var i = 0; i < 5; i++)
        {
            var (dx, dz) = Compass[(i * 3 + (int)((r >> 40) % 3)) % 16];
            // Une racine en arceau : elle part du tronc et plonge un peu plus loin.
            for (var k = 1; k <= 4; k++)
            {
                int wx = x + dx * k / 110, wz = z + dz * k / 110;
                var y = knee - (k - 1) * (k - 1) / 2;
                Set(wx, y, wz, Block.TroncSombre);
                if (k == 4)
                    for (var down = y - 1; down >= bed; down--) Set(wx, down, wz, Block.TroncSombre);
            }
        }
        int cx = x, cz = z;
        for (var y = bed; y <= top; y++)
        {
            cx = x + lx * Math.Max(0, y - knee) / 380;
            cz = z + lz * Math.Max(0, y - knee) / 380;
            Set(cx, y, cz, Block.TroncSombre);
        }
        var leaves = (r >> 44) % 4 == 0 ? Block.FeuillageRose : Block.FeuillageClair;
        Pad(chunk, ox, oz, cx, top + 1, cz, 4, leaves, r);
        Pad(chunk, ox, oz, cx + lx / 40, top - 1, cz + lz / 40, 2, leaves, r >> 3);
        Pad(chunk, ox, oz, cx - lz / 50, top + 3, cz + lx / 50, 2, leaves, r >> 6);
    }

    /// <summary>Un coussin de feuillage aplati, frangé de lianes.</summary>
    private void Pad(Chunk chunk, int ox, int oz, int x, int y, int z, int radius, Block leaves, ulong roll)
    {
        for (var dz = -radius; dz <= radius; dz++)
        for (var dx = -radius; dx <= radius; dx++)
        {
            int lx = x + dx - ox, lz = z + dz - oz;
            if ((uint)lx >= 16 || (uint)lz >= 16) continue;
            var h = Noise.Hash(Seed + 331, x + dx, y, z + dz);
            var d = dx * dx + dz * dz + (int)(h % 4);
            if (d > radius * radius + 1) continue;
            Hang(chunk, lx, y, lz, leaves);
            if (d < radius * radius / 2) Hang(chunk, lx, y + 1, lz, leaves);
            if (d > radius * radius / 2 && (h >> 8) % 100 < 34)
            {
                for (var k = 1; k <= 1 + (int)((h >> 16) % 5); k++)
                    if (y - k > WorldConst.SeaLevel + 1) Hang(chunk, lx, y - k, lz, Block.Liane);
            }
        }
    }

    private void Bamboo(Chunk chunk, int ox, int oz, int x, int z, ulong r)
    {
        var stalk = Decor(LacsKit, "Poteau");
        var count = 5 + (int)((r >> 24) % 6);
        for (var i = 0; i < count; i++)
        {
            var h = Noise.Hash(Seed + 332, x, i, z);
            int wx = x + (int)(h % 7) - 3, wz = z + (int)((h >> 8) % 7) - 3;
            var ground = HeightAt(wx, wz);
            if (ground > WorldConst.SeaLevel + 2 || ground < WorldConst.SeaLevel - 4) continue;
            var top = WorldConst.SeaLevel + 4 + (int)((h >> 16) % 9);
            for (var y = ground + 1; y <= top; y++) Put(chunk, wx - ox, y, wz - oz, stalk);
            Put(chunk, wx - ox, top + 1, wz - oz, Block.FeuillageClair);
            var (dx, dz) = ((h >> 24) % 4) switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), _ => (0, -1) };
            Put(chunk, wx + dx - ox, top, wz + dz - oz, Block.FeuillageClair);
            if ((h >> 32) % 3 == 0) Put(chunk, wx - dx - ox, top - 2, wz - dz - oz, Block.FeuillageClair);
        }
    }

    /// <summary>Un lotus de lumière : de larges feuilles sur l'eau, une coupe de pétales et un cœur qui éclaire.</summary>
    private void Lotus(Chunk chunk, int ox, int oz, int x, int z, ulong r)
    {
        const int Water = WorldConst.SeaLevel;
        void Set(int wx, int y, int wz, Block b)
        {
            int lx = wx - ox, lz = wz - oz;
            if ((uint)lx < 16 && (uint)lz < 16 && chunk.Get(lx, y, lz) is Block.Air or Block.Nenuphar) chunk.Set(lx, y, lz, b);
        }
        var leaf = Decor(1, "Tapis");
        for (var i = 0; i < 3 + (int)((r >> 24) % 3); i++)
        {
            var h = Noise.Hash(Seed + 333, x, i, z);
            var (dx, dz) = Compass[h % 16];
            var far = 4 + (int)((h >> 8) % 3);
            int px = x + dx * far / 100, pz = z + dz * far / 100;
            for (var j = -2; j <= 2; j++)
            for (var k = -2; k <= 2; k++)
                // Une entaille donne à la feuille sa forme.
                if (j * j + k * k <= 5 && !(j > 0 && k == 0) && HeightAt(px + k, pz + j) < Water) Set(px + k, Water + 1, pz + j, leaf);
        }
        var petal = (r >> 40) % 3 == 0 ? Block.Lueur : Block.FeuillageRose;
        Set(x, Water + 1, z, Block.Mousse);
        foreach (var (dx, dz) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)])
        {
            Set(x + dx, Water + 1, z + dz, Block.FeuillageRose);
            if (dx == 0 || dz == 0) Set(x + 2 * dx, Water + 2, z + 2 * dz, Block.FeuillageRose);
            else Set(x + dx, Water + 2, z + dz, Block.FeuillageRose);
        }
        foreach (var (dx, dz) in ((int, int)[])[(2, 0), (-2, 0), (0, 2), (0, -2)])
            Set(x + dx, Water + 3, z + dz, petal);
        Set(x, Water + 2, z, Block.Lueur);
    }

    /// <summary>Une arche de pierre moussue qui sort de l'eau, une lanterne pendue sous la clé.</summary>
    private void MossArch(Chunk chunk, int ox, int oz, int x, int z, ulong r)
    {
        var radius = 4 + (int)((r >> 24) % 4);
        var alongX = (r >> 32) % 2 == 0;
        for (var along = -radius - 1; along <= radius + 1; along++)
        for (var up = -5; up <= radius + 2; up++)
        {
            var d = Math.Sqrt(along * along + Math.Max(up, 0) * Math.Max(up, 0));
            if (d < radius - 1.2 || d > radius + 0.8) continue;
            var y = WorldConst.SeaLevel + up;
            for (var side = 0; side < 2; side++)
            {
                int wx = x + (alongX ? along : side), wz = z + (alongX ? side : along);
                int lx = wx - ox, lz = wz - oz;
                if ((uint)lx >= 16 || (uint)lz >= 16) continue;
                var h = Noise.Hash(Seed + 334, wx, y, wz);
                chunk.Set(lx, y, lz, h % 4 == 0 ? Block.Pierre : Block.PierreMoussue);
                if (up > radius - 1 && (h >> 8) % 3 == 0) chunk.Set(lx, y + 1, lz, (h >> 16) % 2 == 0 ? Block.Feuillage : Block.Fougere);
                if (up > 1 && (h >> 24) % 5 == 0)
                    for (var k = 1; k <= 1 + (int)((h >> 32) % 4); k++) Hang(chunk, lx, y - k, lz, Block.Liane);
            }
        }
        int kx = x - ox, kz = z - oz;
        Hang(chunk, kx, WorldConst.SeaLevel + radius - 1, kz, Block.LanternePendante);
    }

    /// <summary>
    /// Une aiguille karstique : bord déchiqueté, pied rongé par les vagues, coulées de verdure, lianes sous les
    /// débords et une calotte de végétation qui dépasse.
    /// </summary>
    private void KarstPillar(Chunk chunk, int ox, int oz, int x, int z, int bed, int top, int radius)
    {
        var reach = radius + (HasAbysses ? 12 : 4);
        for (var dz = -reach; dz <= reach; dz++)
        for (var dx = -reach; dx <= reach; dx++)
        {
            int wx = x + dx, wz = z + dz, lx = wx - ox, lz = wz - oz;
            if ((uint)lx >= 16 || (uint)lz >= 16) continue;
            var h = Noise.Hash(Seed + 335, wx, 0, wz);
            var rough = (Noise.Value2(Seed + 336, wx, wz, 4) - 32768) / 20000.0 + h % 100 / 160.0;
            var far = Math.Sqrt(dx * dx + dz * dz) + rough;
            var summit = -1;
            for (var y = bed - 1; y <= top; y++)
            {
                var rise = Math.Clamp((y - bed) / (double)Math.Max(1, top - bed), 0, 1);
                var bulge = (Noise.Value3(Seed + 337, wx, y, wz, 6) - 32768) / 16000.0;
                var wide = radius + 1.4 - 2.2 * rise + bulge + (y >= top - 2 ? 1.6 : 0);
                if (HasAbysses && y < WorldConst.SeaLevel - 8) wide += Math.Min(8, (WorldConst.SeaLevel - 8 - y) * 0.13);
                // L'entaille des vagues, juste au-dessus de l'eau.
                if (y is > WorldConst.SeaLevel - 1 and < WorldConst.SeaLevel + 3) wide -= 1.3;
                if (far > wide) continue;
                var block = y <= WorldConst.SeaLevel ? (y % 5 == 0 ? Block.PierreMoussue : Block.Calcaire) : CliffStone(Land.Jungle, y, (int)(h % 3));
                if (y > WorldConst.SeaLevel + 2 && Noise.Value3(Seed + 338, wx, y / 4, wz, 4) > 37000) block = Block.Feuillage;
                chunk.Set(lx, y, lz, block);
                summit = y;
                // Sous un débord : des lianes dans le vide.
                if (y > WorldConst.SeaLevel + 4 && (h >> 16) % 100 < 18 && far > radius - 1 && chunk.Get(lx, y - 1, lz) == Block.Air)
                    for (var k = 1; k <= 2 + (int)((h >> 24) % 8); k++)
                        if (y - k > WorldConst.SeaLevel) Hang(chunk, lx, y - k, lz, Block.Liane);
            }
            if (summit < top - 3) continue;
            chunk.Set(lx, summit, lz, Block.Herbe);
            var green = (h >> 32) % 100;
            if (green < 20) chunk.Set(lx, summit + 1, lz, Block.HerbeHaute);
            else if (green < 34) chunk.Set(lx, summit + 1, lz, Block.Fougere);
            else if (green < 40) chunk.Set(lx, summit + 1, lz, Block.FleurEtoile);
        }
        // La calotte : deux ou trois bouquets, décalés.
        var roll = Noise.Hash(Seed + 339, x, 0, z);
        Pad(chunk, ox, oz, x, top + 3, z, radius - 1 + (int)(roll % 2), Block.Feuillage, roll);
        Pad(chunk, ox, oz, x + 2, top + 1, z - 2, 2, Block.FeuillageClair, roll >> 8);
        Pad(chunk, ox, oz, x - radius, top, z + 1, 2, Block.Feuillage, roll >> 16);
        for (var y = top; y <= top + 3; y++) Put(chunk, x - ox, y, z - oz, Block.TroncSombre);
    }

    /// <summary>L'îlot de cette case, sur un haut-fond seulement.</summary>
    public (int X, int Z, int Radius, ulong Roll)? IsletIn(int cx, int cz)
    {
        if (!HasDecor) return null;
        var r = Noise.Hash(Seed + 340, cx, 0, cz);
        // Plusieurs essais dans la case : les hauts-fonds sont étroits.
        for (var i = 0; i < 6; i++)
        {
            var h = Noise.Hash(Seed + 341, cx, i, cz);
            var x = cx * IsletCell + 20 + (int)(h % (IsletCell - 40));
            var z = cz * IsletCell + 20 + (int)((h >> 20) % (IsletCell - 40));
            var bed = HeightAt(x, z);
            if (bed > WorldConst.SeaLevel - 3 || bed < WorldConst.SeaLevel - 36 || IsLake(x, z) || NearStack(x, z, 4) || Built(x, z)) continue;
            return (x, z, 7 + (int)((r >> 8) % 6), r);
        }
        return null;
    }

    private void Islet(Chunk chunk, int ox, int oz, int x, int z, int radius, ulong r)
    {
        const int Water = WorldConst.SeaLevel;
        for (var dz = -IsletReach; dz <= IsletReach; dz++)
        for (var dx = -IsletReach; dx <= IsletReach; dx++)
        {
            int wx = x + dx, wz = z + dz, lx = wx - ox, lz = wz - oz;
            if ((uint)lx >= 16 || (uint)lz >= 16) continue;
            var far = Math.Sqrt(dx * dx + dz * dz) + (Noise.Value2(Seed + 342, wx, wz, 7) - 32768) / 9000.0;
            if (far > radius + 3) continue;
            var bed = HeightAt(wx, wz);
            var h = Noise.Hash(Seed + 343, wx, 0, wz);
            // Le dôme : au centre deux blocs hors de l'eau, puis la plage qui glisse sous la mer.
            var top = far < radius * 0.55 ? Water + 2 : far < radius * 0.8 ? Water + 1 : far <= radius ? Water : Water - 1 - (int)((far - radius) * 2);
            if (top <= bed) continue;
            for (var y = bed + 1; y <= top; y++)
                chunk.Set(lx, y, lz, y < top - 3 ? Block.Calcaire : far < radius * 0.55 && y == top ? Block.Herbe : Block.Sable);
            if (top < Water)
            {
                if (h % 100 < 16) chunk.Set(lx, top + 1, lz, ((h >> 8) % 3) switch { 0 => Block.CorailRose, 1 => Block.CorailBleu, _ => Block.CorailBraise });
                continue;
            }
            for (var y = top + 1; y <= top + 3; y++) chunk.Set(lx, y, lz, Block.Air);
            var pick = h % 100;
            if (far >= radius * 0.55)
            {
                if (pick < 3) chunk.Set(lx, top + 1, lz, Block.Coquillage);
                else if (pick < 5) chunk.Set(lx, top + 1, lz, Decor(MerKit, "Galets", (int)(h >> 16) & 3));
                else if (pick < 6) chunk.Set(lx, top + 1, lz, Block.EtoileDeMer);
            }
            else if (pick < 30) chunk.Set(lx, top + 1, lz, Block.HerbeHaute);
            else if (pick < 38) chunk.Set(lx, top + 1, lz, Block.FleurEtoile);
            else if (pick < 44) chunk.Set(lx, top + 1, lz, Decor(MerKit, "Buisson"));
            else if (pick < 46) chunk.Set(lx, top + 1, lz, Decor(MerKit, "Rocher", (int)(h >> 16) & 3));
        }
        var palms = 2 + (int)((r >> 16) % 3);
        for (var i = 0; i < palms; i++)
        {
            var h = Noise.Hash(Seed + 344, x, i, z);
            var (cx, cz) = Compass[h % 16];
            var far = 1 + (int)((h >> 8) % (uint)(radius / 2));
            int px = x + cx * far / 100, pz = z + cz * far / 100;
            new TreeBuilder(chunk, ox, oz, new TreeSpot(TreeKind.Palmier, px, Water + 2, pz, 6 + (int)((h >> 16) % 7),
                Noise.Hash(Seed + 345, px, i, pz))).Build();
        }
    }
}
