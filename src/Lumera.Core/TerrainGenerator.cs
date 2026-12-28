namespace Lumera.Core;

/// <summary>Génère le terrain à partir de la graine. Sans état : utilisable depuis plusieurs fils d'exécution.</summary>
public sealed partial class TerrainGenerator(long seed)
{
    public long Seed { get; } = seed;

    private const int TreeCell = 9;

    /// <summary>Hauteur du bloc de sol le plus haut.</summary>
    public int HeightAt(int x, int z)
    {
        // Continents : décide entre fonds marins et terres.
        long continent = Noise.Fractal2(Seed + 1, x, z, 900, 3) - 27000;
        var height = WorldConst.SeaLevel + 8 + (int)(continent * (continent < 0 ? 180 : 40) / 32768);
        // Collines.
        height += (Noise.Fractal2(Seed + 2, x, z, 140, 4) - 32768) * 22 / 32768;
        // Montagnes, seulement là où la carte des massifs est haute.
        long massif = Math.Max(0, Noise.Fractal2(Seed + 3, x, z, 600, 2) - 38000);
        if (massif > 0 && continent > 0)
            height += (int)(massif * Noise.Fractal2(Seed + 4, x, z, 90, 4) / 4_000_000);
        return Math.Clamp(FloodLake(x, z, RaiseMist(x, z, CarveCanyon(x, z, height))), WorldConst.SeaLevel - 100, 290);
    }

    public Chunk Generate(ChunkPos pos)
    {
        var chunk = new Chunk(pos);
        int ox = pos.X * 16, oz = pos.Z * 16;
        var ground = new int[256];
        chunk.SetGround(ground);

        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z;
            var h = ground[z * 16 + x] = HeightAt(wx, wz);
            var lake = h > WorldConst.SeaLevel - 6 && Lake(wx, wz) > 0.5;
            var beach = !lake && h <= WorldConst.SeaLevel + 1;
            var jungle = IsJungle(wx, wz, h);
            var canyon = !jungle && !beach && Canyon(wx, wz) > 0.5;
            var mist = !jungle && !beach && Mist(wx, wz) > 0.5;
            // Les flancs des aiguilles sont nus ; l'herbe tient en bas et aux sommets.
            var (needle, peak) = mist ? Needle(wx, wz) : default;
            var bare = needle > 2 && !peak;
            for (var y = 0; y <= h; y++)
            {
                Block b;
                if (y == 0) b = Block.CoeurDuMonde;
                else if (y > h - 1) b = lake && h < WorldConst.SeaLevel ? Block.Vase : beach ? Block.Sable : jungle ? Block.Mousse : Block.Herbe;
                else if (y > h - 4) b = beach ? Block.Sable : Block.Terre;
                else if (y < 80 + Noise.Value2(Seed + 5, wx, wz, 24) / 4096) b = Block.Ardoise;
                else b = Block.Pierre;
                // En canyon, le grès affleure sur une grande épaisseur.
                if (canyon && y > h - 40 && y > WorldConst.SeaLevel - 4) b = y > h - 1 ? Block.SableAmbre : Stratum(y);
                if (mist && y > h - 75 && y > WorldConst.SeaLevel - 4)
                    b = y == h && !bare ? Block.HerbeBrume
                        : Noise.Value3(Seed + 64, wx, y, wz, 3) > 57000 ? Block.Lunargent : Block.RocheBrume;
                if (y > 0 && y < h - 4) b = Ore(b, wx, y, wz);
                // Les grottes ne percent pas les aiguilles.
                if (b != Block.CoeurDuMonde && y < h - 6 - (mist ? (int)needle + 12 : 0) && IsCave(wx, y, wz)) b = Block.Air;
                chunk.Set(x, y, z, b);
            }
            for (var y = h + 1; y <= WorldConst.SeaLevel; y++) chunk.Set(x, y, z, Block.Eau);
            if (lake)
            {
                // Roseaux au bord des îlots, nénuphars sur l'eau.
                var r = Noise.Hash(Seed + 72, wx, 0, wz) % 100;
                if (h == WorldConst.SeaLevel && r < 30) chunk.Set(x, h + 1, z, Block.Roseau);
                else if (h < WorldConst.SeaLevel - 1 && r < 4) chunk.Set(x, WorldConst.SeaLevel + 1, z, Block.Nenuphar);
                else if (h > WorldConst.SeaLevel && r < 12) chunk.Set(x, h + 1, z, Block.HerbeLueur);
            }
            else if (!beach && !canyon && !mist && h > WorldConst.SeaLevel + 1 && Noise.Hash(Seed + 6, wx, 0, wz) % 23 == 0)
                chunk.Set(x, h + 1, z, Block.HerbeLueur);
            else if (canyon)
            {
                if (Noise.Hash(Seed + 28, wx, 0, wz) % 90 == 0) chunk.Set(x, h + 1, z, Block.RonceBraise);
            }
            else if (!beach && !jungle && !mist && !lake && h > WorldConst.SeaLevel + 1)
            {
                var r = Noise.Hash(Seed + 16, wx, 0, wz) % 400;
                if (r < 3) chunk.Set(x, h + 1, z, Block.BleSauvage);
                else if (r == 3) chunk.Set(x, h + 1, z, Block.BuissonBaies);
            }
            PlaceCavern(chunk, x, z, wx, wz, h);
            PlaceIsland(chunk, x, z, wx, wz);
        }

        PlaceTrees(chunk, ox, oz);
        PlaceGiantTrees(chunk, ox, oz);
        PlaceArches(chunk, ox, oz);
        PlaceMist(chunk, ox, oz);
        PlaceVillage(chunk, ox, oz);
        PlaceAltar(chunk);
        chunk.Compact();
        return chunk;
    }

    /// <summary>Filons : l'ambre à moyenne profondeur, le lunargent au fond.</summary>
    private Block Ore(Block rock, int x, int y, int z)
    {
        if (y < 196 && y > 90 && Noise.Value3(Seed + 14, x, y, z, 5) > 54000) return Block.AmbreBraise;
        if (y < 130 && Noise.Value3(Seed + 15, x, y, z, 4) > 55500) return Block.Lunargent;
        return rock;
    }

    private bool IsCave(int x, int y, int z) =>
        Math.Abs(Noise.Value3(Seed + 7, x, y, z, 28) - 32768) < 3500 &&
        Math.Abs(Noise.Value3(Seed + 8, x, y, z, 28) - 32768) < 3500;

    private void PlaceIsland(Chunk chunk, int x, int z, int wx, int wz)
    {
        var mask = Noise.Fractal2(Seed + 9, wx, wz, 110, 3) - 46000;
        if (mask <= 0) return;
        var center = 340 + Noise.Value2(Seed + 10, wx, wz, 500) * 70 / 65536;
        var top = center + Math.Min(mask / 1500, 4);
        var bottom = center - mask * (8 + Noise.Value2(Seed + 11, wx, wz, 13) / 5000) / 6000;
        for (var y = bottom; y <= top; y++)
            chunk.Set(x, y, z, y == top ? Block.Herbe : y > top - 3 ? Block.Terre : Block.PierrePlume);
    }

    /// <summary>Au plus un arbre par case de 9×9 : les arbres à cheval sur deux chunks restent entiers.</summary>
    private void PlaceTrees(Chunk chunk, int ox, int oz)
    {
        for (var cz = Div(oz - 3); cz <= Div(oz + 18); cz++)
        for (var cx = Div(ox - 3); cx <= Div(ox + 18); cx++)
        {
            var r = Noise.Hash(Seed + 12, cx, 0, cz);
            var forest = Noise.Value2(Seed + 13, cx * TreeCell, cz * TreeCell, 200);
            if (r % 65536 > forest / 2) continue;
            var tx = cx * TreeCell + 2 + (int)((r >> 16) % 5);
            var tz = cz * TreeCell + 2 + (int)((r >> 19) % 5);
            var ground = HeightAt(tx, tz);
            if (ground <= WorldConst.SeaLevel + 1 || ground > 250 || IsJungle(tx, tz, ground) || Canyon(tx, tz) > 0.3 || Mist(tx, tz) > 0.3 || Lake(tx, tz) > 0.3) continue;
            var trunk = 4 + (int)((r >> 22) % 4);

            for (var dy = -2; dy <= 2; dy++)
            for (var dz = -3; dz <= 3; dz++)
            for (var dx = -3; dx <= 3; dx++)
                if (dx * dx + dz * dz + dy * dy * 2 <= 9)
                    PutLeaf(chunk, tx + dx - ox, ground + trunk + dy, tz + dz - oz);

            for (var y = 1; y <= trunk; y++) Put(chunk, tx - ox, ground + y, tz - oz, Block.Tronc);
        }
    }

    private static int Div(int a) => (int)Math.Floor(a / (double)TreeCell);

    private static void Put(Chunk chunk, int x, int y, int z, Block b)
    {
        if ((uint)x < 16 && (uint)z < 16) chunk.Set(x, y, z, b);
    }

    private static void PutLeaf(Chunk chunk, int x, int y, int z)
    {
        if ((uint)x < 16 && (uint)z < 16 && chunk.Get(x, y, z) is Block.Air or Block.HerbeLueur or Block.BleSauvage or Block.BuissonBaies)
            chunk.Set(x, y, z, Block.Feuillage);
    }

    private const int AltarCell = 160;

    /// <summary>L'autel de cette grande case de 160×160, s'il tombe sur la terre ferme.</summary>
    public BlockPos? AltarIn(int rx, int rz)
    {
        var r = Noise.Hash(Seed + 20, rx, 0, rz);
        var x = rx * AltarCell + 16 + (int)(r % 128);
        var z = rz * AltarCell + 16 + (int)((r >> 12) % 128);
        var h = HeightAt(x, z);
        return h > WorldConst.SeaLevel + 2 ? new BlockPos(x, h + 1, z) : null;
    }

    public Gift GiftOf(BlockPos altar) => (Gift)(Noise.Hash(Seed + 21, altar.X, 0, altar.Z) % 3);

    private void PlaceAltar(Chunk chunk)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)AltarCell);
        // Un autel est toujours à plus de 16 blocs du bord de sa case : son chunk n'est pas à cheval.
        if (AltarIn(Cell(chunk.Pos.X * 16), Cell(chunk.Pos.Z * 16)) is not { } p || p.Chunk != chunk.Pos) return;
        int x = p.X & 15, z = p.Z & 15;
        chunk.Set(x, p.Y, z, Block.Autel);
        for (var y = p.Y + 1; y < p.Y + 6 && y < WorldConst.Height; y++) chunk.Set(x, y, z, Block.Air);
    }

    /// <summary>Point d'apparition : la terre ferme la plus proche de l'origine.</summary>
    public BlockPos FindSpawn()
    {
        for (var r = 0; r < 4000; r += 8)
        {
            ReadOnlySpan<(int, int)> points = [(r, 0), (-r, 0), (0, r), (0, -r), (r, r), (-r, -r), (r, -r), (-r, r)];
            foreach (var (x, z) in points)
                if (HeightAt(x, z) > WorldConst.SeaLevel + 2)
                    return new BlockPos(x, HeightAt(x, z) + 1, z);
        }
        return new BlockPos(0, 300, 0);
    }
}
