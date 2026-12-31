namespace Lumera.Core;

/// <summary>Génère le terrain à partir de la graine. Sans état : utilisable depuis plusieurs fils d'exécution.</summary>
public sealed partial class TerrainGenerator(long seed, int relief = 1, WorldOptions? options = null)
{
    public WorldOptions Options { get; } = options?.Checked() ?? new WorldOptions();

    /// <summary>En survie on ne vole pas, sauf dans les mondes d'avant les réglages, qui restent comme ils étaient.</summary>
    public bool CanFly => options is null || Options.Mode == GameMode.Creatif;

    /// <summary>Les réglages tels que choisis, ou null pour un monde d'avant.</summary>
    public WorldOptions? Chosen => options;

    public long Seed { get; } = seed;

    /// <summary>
    /// La version du relief : 1 pour les mondes d'avant, 2 avec buttes et vallons, 3 avec les filons en couches,
    /// 4 avec les abysses, 5 avec le décor des falaises, des eaux et des îles, 6 avec les finitions, 7 avec les antres des boss.
    /// Gardée par chaque monde.
    /// </summary>
    public int Relief { get; } = relief;

    /// <summary>Hauteur du bloc de sol le plus haut, sanctuaires compris.</summary>
    public int HeightAt(int x, int z)
    {
        var height = NaturalHeight(x, z);
        if (_searching > 0) return height;
        if (Options.Structures) height = RareLand(x, z, height);
        if (HasDecor && Options.Structures) height = HavenLand(x, z, height);
        // Seuls les plans qui remodèlent le paysage comptent ici.
        if (HasLairs) height = LairLand(x, z, height);
        if (HasLairs) height = LegendLand(x, z, height);
        foreach (var plan in Plans)
            if (plan.ShapesLand && ShrineIn(ShrineIndex(x), ShrineIndex(z), plan.God) is { } s && plan.Zone.Covers(x - s.X, z - s.Z))
                return plan.Land(this, s, x - s.X, z - s.Z, height);
        return height;
    }

    /// <summary>La hauteur du monde avant toute construction.</summary>
    private int NaturalHeight(int x, int z)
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
        if (Relief >= 2 && Options.Relief != ReliefStyle.Plat)
            height += Knolls(x, z, height) * (Options.Relief == ReliefStyle.Accidente ? 2 : 1);
        // Plat : les terres sont ramenées près d'une même hauteur ; les mers ne changent pas.
        if (Options.Relief == ReliefStyle.Plat && height > WorldConst.SeaLevel + 1)
            height = WorldConst.SeaLevel + 4 + (height - WorldConst.SeaLevel - 4) / 8;
        height = Math.Clamp(FloodLake(x, z, RaiseMist(x, z, CarveCanyon(x, z, height))), WorldConst.SeaLevel - 100, 290);
        return HasAbysses ? DeepenSea(x, z, height) : height;
    }

    /// <summary>De grandes collines, des buttes à flancs raides et des vallons ; les côtes restent comme elles sont.</summary>
    private int Knolls(int x, int z, int height)
    {
        var inland = Math.Clamp(height - WorldConst.SeaLevel - 1, 0, 12);
        if (inland == 0) return 0;
        // Les hauts plateaux (les vallées des Orunes) et de grandes plaines restent calmes : on y bâtit.
        var low = Math.Clamp(214 - height, 0, 14);
        var wild = (int)Math.Clamp(((long)Noise.Value2(Seed + 202, x, z, 260) - 24000) / 800, 0, 16);
        long rolling = Noise.Fractal2(Seed + 200, x, z, 110, 3);
        var up = (int)(Math.Max(0, rolling - 33000) * 44 / 18000);
        var down = (int)(Math.Max(0, 30000 - rolling) * 10 / 16000);
        long butte = Noise.Fractal2(Seed + 201, x, z, 48, 2);
        // Un flanc raide, puis un sommet presque plat.
        var mesa = (int)Math.Clamp((butte - 43500) / 220, 0, 15);
        // Les vallons ne descendent jamais sous l'eau.
        return ((up + mesa) * inland / 12 - Math.Min(down * inland / 12, inland - 1)) * low / 14 * wild / 16;
    }

    public Chunk Generate(ChunkPos pos)
    {
        var chunk = new Chunk(pos);
        int ox = pos.X * 16, oz = pos.Z * 16;
        var ground = new int[256];
        chunk.SetGround(ground);
        var veins = Relief >= OreRelief;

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
            // Sous la mer des abysses, les grottes restent profondes : une falaise de fosse ne les ouvre pas.
            var crust = HasAbysses && h < WorldConst.SeaLevel - 6 ? 40 : 0;
            for (var y = 0; y <= h; y++)
            {
                Block b;
                if (y == 0) b = Block.CoeurDuMonde;
                else if (y > h - 1) b = lake && h < WorldConst.SeaLevel ? Block.Vase : beach ? Block.Sable : jungle ? Block.Mousse : Block.Herbe;
                else if (y > h - 4) b = beach ? Block.Sable : Block.Terre;
                else if (y < 80 + Noise.Value2(Seed + 5, wx, wz, 24) / 4096) b = Block.Ardoise;
                else b = DeepRock(wx, y, wz);
                // En canyon, le grès affleure sur une grande épaisseur.
                if (canyon && y > h - 40 && y > WorldConst.SeaLevel - 4) b = y > h - 1 ? Block.SableAmbre : Stratum(y);
                if (mist && y > h - 75 && y > WorldConst.SeaLevel - 4)
                    b = y == h && !bare ? Block.HerbeBrume
                        : !veins && Noise.Value3(Seed + 64, wx, y, wz, 3) > 57000 ? Block.Lunargent : Block.RocheBrume;
                if (!veins && y > 0 && y < h - 4) b = Ore(b, wx, y, wz);
                // Les grottes ne percent pas les aiguilles.
                if (b != Block.CoeurDuMonde && y < h - 6 - crust - (mist ? (int)needle + 12 : 0) && IsCave(wx, y, wz)) b = Block.Air;
                chunk.Set(x, y, z, b);
            }
            for (var y = h + 1; y <= WorldConst.SeaLevel; y++) chunk.Set(x, y, z, Block.Eau);
            if (!lake && h <= WorldConst.SeaLevel - 3)
            {
                if (HasAbysses) PlaceSeaColumn(chunk, x, z, wx, wz, h);
                else PlaceReef(chunk, x, z, wx, wz, h);
            }
            if (lake)
            {
                // Roseaux au bord des îlots, nénuphars sur l'eau.
                var r = Noise.Hash(Seed + 72, wx, 0, wz) % 100;
                if (h == WorldConst.SeaLevel && r < 30) chunk.Set(x, h + 1, z, Block.Roseau);
                // Les nénuphars se serrent en tapis, avec de grands miroirs d'eau libre entre eux.
                else if (h < WorldConst.SeaLevel - 1 && r < (Noise.Value2(Seed + 73, wx, wz, 11) > 41000 ? 38 : 1)) chunk.Set(x, WorldConst.SeaLevel + 1, z, Block.Nenuphar);
                else if (h > WorldConst.SeaLevel && r < 12) chunk.Set(x, h + 1, z, Block.HerbeLueur);
            }
            else if (!beach && !canyon && !mist && h > WorldConst.SeaLevel + 1 && Noise.Hash(Seed + 6, wx, 0, wz) % 23 == 0)
                chunk.Set(x, h + 1, z, Block.HerbeLueur);
            else if (canyon)
            {
                var wash = WashAt(wx, wz, h);
                var r = Noise.Hash(Seed + 28, wx, 0, wz);
                if (wash == Wash.River) chunk.Set(x, h, z, Block.Eau);
                else if (wash == Wash.Bank)
                {
                    chunk.Set(x, h, z, Block.Herbe);
                    if (r % 100 < 14) chunk.Set(x, h + 1, z, Block.Roseau);
                    else if (r % 100 < 45) chunk.Set(x, h + 1, z, Block.HerbeHaute);
                }
                else if (r % 40 == 0) chunk.Set(x, h + 1, z, Block.RonceBraise);
            }
            else if (!beach && !jungle && !mist && !lake && h > WorldConst.SeaLevel + 1)
            {
                var r = Noise.Hash(Seed + 16, wx, 0, wz) % 400;
                if (r < 3) chunk.Set(x, h + 1, z, Block.BleSauvage);
                else if (r == 3) chunk.Set(x, h + 1, z, Block.BuissonBaies);
            }
            if (Options.Caves) PlaceCavern(chunk, x, z, wx, wz, h - crust);
        }

        var around = HasDecor ? new Around(this, ground, ox, oz) : default;
        if (HasDecor) DressCliffs(chunk, ox, oz, around);
        // Les filons après les cavernes : ils ne remplacent que de la roche, et affleurent sur ses parois.
        if (veins) PlaceOres(chunk, ground);
        if (Options.Caves) PlaceGrottoes(chunk, ox, oz);
        if (Options.Structures) DressShrineLands(chunk, ox, oz, ground);
        if (HasDecor) PlaceMeadowDecor(chunk, ox, oz);
        PlaceTrees(chunk, ox, oz);
        PlaceGiantTrees(chunk, ox, oz);
        PlaceArches(chunk, ox, oz);
        PlaceCanyonDecor(chunk, ox, oz);
        if (HasDecor) PlaceCanyonWonders(chunk, ox, oz);
        if (Options.Structures) PlaceLakeStones(chunk, ox, oz);
        PlaceStacks(chunk, ox, oz);
        if (HasDecor) PlaceWaterDecor(chunk, ox, oz);
        PlaceMist(chunk, ox, oz);
        PlaceIslands(chunk, ox, oz);
        PlaceSkyNests(chunk, ox, oz);
        if (HasDecor) PlaceSkyWonders(chunk, ox, oz);
        if (Options.Structures) PlaceRuins(chunk, ox, oz);
        PlaceDeep(chunk, ox, oz);
        if (Options.Structures) PlaceRarePlaces(chunk, ox, oz);
        if (HasDecor && Options.Structures) PlaceHavens(chunk, ox, oz);
        PlaceSeaWonders(chunk, ox, oz);
        PlaceFlora(chunk, ox, oz);
        PlaceDetails(chunk, ox, oz);
        if (Options.Structures) PlaceVillage(chunk, ox, oz);
        PlaceDwarfCity(chunk, ox, oz);
        PlaceShips(chunk, ox, oz);
        PlaceAltar(chunk);
        if (Options.Structures) PlaceShrines(chunk, ox, oz, ground);
        if (HasLairs) PlaceLairs(chunk, ox, oz);
        if (HasLairs) PlaceLegendLairs(chunk, ox, oz);
        PlaceWrecks(chunk, ox, oz);
        PlaceAirWorks(chunk, ox, oz);
        DropFloating(chunk);
        chunk.Compact();
        return chunk;
    }

    /// <summary>Les filons des mondes d'avant (relief 1 et 2), gardés pour que leur sous-sol ne change pas.</summary>
    private Block Ore(Block rock, int x, int y, int z)
    {
        if (y < 196 && y > 90 && Noise.Value3(Seed + 14, x, y, z, 5) > 54000) return Block.AmbreBraise;
        if (y < 130 && Noise.Value3(Seed + 15, x, y, z, 4) > 55500) return Block.Lunargent;
        return rock;
    }

    private bool IsCave(int x, int y, int z) => Options.Caves &&
        Math.Abs(Noise.Value3(Seed + 7, x, y, z, 28) - 32768) < 3500 &&
        Math.Abs(Noise.Value3(Seed + 8, x, y, z, 28) - 32768) < 3500;

    private static void Put(Chunk chunk, int x, int y, int z, Block b)
    {
        if ((uint)x < 16 && (uint)z < 16) chunk.Set(x, y, z, b);
    }

    private const int AltarCell = 160;

    /// <summary>L'autel de cette grande case de 160×160, s'il tombe sur la terre ferme.</summary>
    public BlockPos? AltarIn(int rx, int rz)
    {
        var r = Noise.Hash(Seed + 20, rx, 0, rz);
        var x = rx * AltarCell + 16 + (int)(r % 128);
        var z = rz * AltarCell + 16 + (int)((r >> 12) % 128);
        var h = HeightAt(x, z);
        // Sur le parvis d'un sanctuaire, il n'y a pas d'autel des veilleurs.
        return h > WorldConst.SeaLevel + 2 && !NearShrine(x, z, 8) ? new BlockPos(x, h + 1, z) : null;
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
