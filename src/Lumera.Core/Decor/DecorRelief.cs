namespace Lumera.Core;

/// <summary>
/// Le relief des mondes récents (version 5) : les parois deviennent de vraies falaises (strates, coulées de
/// mousse, corniches fleuries, lianes, éboulis, chutes d'eau), et les prés gagnent des affleurements et des mares.
/// Les mondes plus anciens ne passent jamais par ici.
/// </summary>
public sealed partial class TerrainGenerator
{
    public const int DecorRelief = 5;

    private bool HasDecor => Relief >= DecorRelief;

    /// <summary>Version 6 : le grand cercle chantant et les fleurs géantes lisibles vues du ciel.</summary>
    public const int FinishRelief = 6;

    private bool HasFinish => Relief >= FinishRelief;

    private enum Land { Prairie, Jungle, Canyon, Brume }

    /// <summary>Les hauteurs du chunk et de deux colonnes tout autour.</summary>
    private readonly struct Around
    {
        private const int Margin = 2, Size = 16 + 2 * Margin;
        private readonly int[] _heights;

        public Around(TerrainGenerator generator, int[] ground, int ox, int oz)
        {
            _heights = new int[Size * Size];
            for (var z = -Margin; z < 16 + Margin; z++)
            for (var x = -Margin; x < 16 + Margin; x++)
                _heights[(z + Margin) * Size + x + Margin] =
                    (uint)x < 16 && (uint)z < 16 ? ground[z * 16 + x] : generator.HeightAt(ox + x, oz + z);
        }

        public int this[int x, int z] => _heights[(z + Margin) * Size + x + Margin];
    }

    private Land LandAt(int x, int z, int height) =>
        IsJungle(x, z, height) ? Land.Jungle : Canyon(x, z) > 0.5 ? Land.Canyon : Mist(x, z) > 0.5 ? Land.Brume : Land.Prairie;

    private static Block CliffStone(Land land, int y, int wobble) => land switch
    {
        // Des bandes claires et sombres, penchées et irrégulières.
        Land.Canyon => (((y + wobble) % 17 + 17) % 17) switch
        {
            0 or 1 => Block.GresSombre, 2 or 3 or 4 => Block.GresAmbre, 5 => Block.Calcaire, 6 or 7 or 8 => Block.GresRose,
            9 or 10 => Block.GresAmbre, 11 => Block.GresSombre, 12 or 13 or 14 => Decor(2, "Pierre brute"), _ => Block.GresRose,
        },
        Land.Brume => (((y + wobble) % 13 + 13) % 13) switch
        {
            0 => Block.Calcaire, 1 or 2 => Block.Pierre, 3 => Block.Ardoise, _ => Block.RocheBrume,
        },
        Land.Jungle => (((y + wobble) % 11 + 11) % 11) switch
        {
            0 or 1 => Block.Calcaire, 2 => Block.Ardoise, 3 or 4 or 5 => Block.PierreMoussue, _ => Block.Pierre,
        },
        _ => (((y + wobble) % 12 + 12) % 12) switch
        {
            0 or 1 => Block.Calcaire, 2 => Block.PierreMoussue, 3 => Block.Ardoise, _ => Block.Pierre,
        },
    };

    private static bool IsBareGround(Block b) => b is Block.Terre or Block.Pierre or Block.Ardoise or Block.Calcaire or Block.Basalte or
        Block.RocheBrume or Block.GresAmbre or Block.GresRose or Block.GresSombre or Block.SableAmbre or Block.Sable or Block.Herbe or
        Block.Mousse or Block.HerbeBrume;

    private void DressCliffs(Chunk chunk, int ox, int oz, in Around around)
    {
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            int wx = ox + x, wz = oz + z, h = around[x, z];
            if (h < WorldConst.SeaLevel - 2 || h >= WorldConst.Height - 12) continue;
            int n = around[x, z - 1], s = around[x, z + 1], w = around[x - 1, z], e = around[x + 1, z];
            int low = Math.Min(Math.Min(n, s), Math.Min(w, e)), high = Math.Max(Math.Max(n, s), Math.Max(w, e));
            // La pente à deux blocs : un escalier régulier compte aussi comme un versant.
            var steep = h - Math.Min(Math.Min(around[x, z - 2], around[x, z + 2]), Math.Min(around[x - 2, z], around[x + 2, z]));
            var drop = h - low;
            if (drop < 2 && high - h < 4 && steep < 3) continue;
            // Les parois d'une cénote s'habillent comme les autres.
            if (Built(wx, wz) && !(Options.Structures && NearHaven(wx, wz, 0))) continue;
            var land = LandAt(wx, wz, h);

            // La paroi : la roche affleure sous l'herbe.
            var rocky = drop >= 3 || (drop == 2 || steep >= 3) && Noise.Value2(Seed + 300, wx, wz, 13) > 34000;
            if (rocky && drop >= 1)
            {
                var wobble = (int)(Noise.Value2(Seed + 301, wx, wz, 29) / 9000);
                for (var y = Math.Max(low + 1, WorldConst.SeaLevel - 3); y <= h; y++)
                {
                    var there = chunk.Get(x, y, z);
                    if (!IsBareGround(there)) continue;
                    // Le dessus garde son herbe, sauf sur une arête franchement raide.
                    if (y == h && (drop < 5 || Noise.Hash(Seed + 302, wx, 0, wz) % 3 != 0)) continue;
                    var block = CliffStone(land, y, wobble);
                    // De grandes coulées de verdure, étirées vers le bas.
                    var moss = Noise.Value3(Seed + 303, wx, y / 4, wz, 5);
                    if (drop >= 3 && moss > (land switch { Land.Jungle => 34000, Land.Canyon => 49500, _ => 43000 }))
                        block = land switch { Land.Canyon => Block.Mousse, Land.Brume => Block.FeuillageClair, Land.Jungle => Block.FeuillageVoute, _ => Block.Feuillage };
                    else if (land is Land.Brume or Land.Canyon && Noise.Hash(Seed + 304, wx, y, wz) % 260 == 0)
                        block = land == Land.Brume ? Block.CristalAzur : Block.Cristal;
                    chunk.Set(x, y, z, block);
                }
                // Une crinière d'herbes au bord du vide.
                if (drop >= 4 && chunk.Get(x, h + 1, z) == Block.Air && Noise.Hash(Seed + 305, wx, 1, wz) % 100 < 35 &&
                    chunk.Get(x, h, z) is Block.Herbe or Block.Mousse or Block.HerbeBrume)
                    chunk.Set(x, h + 1, z, land == Land.Brume ? Block.HerbeHaute : Block.Fougere);
            }

            if (high - h >= 4) DressFoot(chunk, x, z, wx, wz, h, high, land);
        }
    }

    /// <summary>La colonne au pied d'une paroi : lianes, corniches, éboulis, et parfois une chute d'eau.</summary>
    private void DressFoot(Chunk chunk, int x, int z, int wx, int wz, int h, int high, Land land)
    {
        var r = Noise.Hash(Seed + 306, wx, 2, wz);
        var tall = high - h;

        if (tall >= 14 && h > WorldConst.SeaLevel && Noise.Hash(Seed + 307, wx / 2, 0, wz / 2) % (land == Land.Canyon ? 130u : 190u) == 0)
        {
            for (var y = h; y <= high - 1; y++)
                if (y == h || chunk.Get(x, y, z) == Block.Air) chunk.Set(x, y, z, Block.Eau);
            return;
        }

        var vines = land switch { Land.Jungle => 46u, Land.Brume => 30u, Land.Canyon => 14u, _ => 28u };
        if (r % 100 < vines)
        {
            var length = 2 + (int)((r >> 8) % (uint)Math.Min(tall - 1, land == Land.Jungle ? 16 : 10));
            var vine = land == Land.Canyon ? Block.Racines : Block.Liane;
            for (var k = 0; k < length; k++) Hang(chunk, x, high - 1 - k, z, vine);
        }

        // Des corniches accrochées à la paroi, avec leurs touffes.
        if (tall >= 8 && (r >> 16) % 100 < 16)
        {
            var y = h + 3 + (int)((r >> 24) % (uint)(tall - 5));
            if (chunk.Get(x, y, z) == Block.Air && chunk.Get(x, y - 1, z) is Block.Air or Block.Liane or Block.Racines && y - h > 2)
            {
                var soil = land switch { Land.Canyon => Block.GresSombre, Land.Brume => Block.HerbeBrume, _ => Block.Mousse };
                chunk.Set(x, y, z, soil);
                Hang(chunk, x, y - 1, z, land == Land.Canyon ? Block.GresRose : Block.PierreMoussue);
                var kit = FamilyOfSoil(land == Land.Canyon ? Block.GresAmbre : land == Land.Brume ? Block.HerbeBrume : land == Land.Jungle ? Block.Mousse : Block.Herbe, y);
                chunk.Set(x, y + 1, z, ((r >> 40) % 6) switch
                {
                    0 => Block.Fougere, 1 => Block.HerbeHaute, 2 => Decor(kit, "Buisson"), 3 => Decor(kit, "Touffe"),
                    4 => land == Land.Canyon ? Block.FeuillageDore : Block.FeuillageClair, _ => Decor(kit, "Haute fleur"),
                });
            }
        }

        // Au pied, des éboulis.
        if ((r >> 32) % 100 < 14 && h > WorldConst.SeaLevel && chunk.Get(x, h + 1, z) == Block.Air && Blocks.IsSolid(chunk.Get(x, h, z)))
            chunk.Set(x, h + 1, z, Decor(FamilyOfSoil(chunk.Get(x, h, z), h), (r >> 48) % 3 == 0 ? "Rocher" : "Galets", (int)(r >> 50) & 3));
    }

    private const int OutcropCell = 30, PondCell = 46;

    /// <summary>Dans les prés : des chaos de rochers moussus, dressés parfois en aiguilles, et des mares.</summary>
    private void PlaceMeadowDecor(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);

        for (var cz = Cell(oz - 8, PondCell); cz <= Cell(oz + 23, PondCell); cz++)
        for (var cx = Cell(ox - 8, PondCell); cx <= Cell(ox + 23, PondCell); cx++)
        {
            var r = Noise.Hash(Seed + 310, cx, 0, cz);
            if (r % 100 >= 45) continue;
            var x = cx * PondCell + 9 + (int)((r >> 8) % (PondCell - 18));
            var z = cz * PondCell + 9 + (int)((r >> 20) % (PondCell - 18));
            if (Meadowland(x, z) is { } ground) Pond(chunk, ox, oz, x, z, ground, 3 + (int)((r >> 32) % 4), r);
        }

        for (var cz = Cell(oz - 7, OutcropCell); cz <= Cell(oz + 22, OutcropCell); cz++)
        for (var cx = Cell(ox - 7, OutcropCell); cx <= Cell(ox + 22, OutcropCell); cx++)
        {
            var r = Noise.Hash(Seed + 311, cx, 0, cz);
            if (r % 100 >= 40) continue;
            var x = cx * OutcropCell + 6 + (int)((r >> 8) % (OutcropCell - 12));
            var z = cz * OutcropCell + 6 + (int)((r >> 20) % (OutcropCell - 12));
            if (Meadowland(x, z) is { } ground) Outcrop(chunk, ox, oz, x, z, ground, r);
        }
    }

    /// <summary>Le sol ici si c'est un pré libre, loin de toute construction.</summary>
    private int? Meadowland(int x, int z)
    {
        var ground = HeightAt(x, z);
        return ground <= WorldConst.SeaLevel + 2 || ground > 262 || LandAt(x, z, ground) != Land.Prairie || Lake(x, z) > 0.2 ||
               Canyon(x, z) > 0.1 || Built(x, z) ? null : ground;
    }

    private void Pond(Chunk chunk, int ox, int oz, int x, int z, int ground, int radius, ulong roll)
    {
        // L'eau doit tenir : tout le bord au moins aussi haut que le centre.
        for (var (dx, dz) = (-radius - 1, -radius - 1); dz <= radius + 1; dz++)
        for (dx = -radius - 1; dx <= radius + 1; dx++)
        {
            if (dx * dx + dz * dz > (radius + 1) * (radius + 1) + 1) continue;
            var h = HeightAt(x + dx, z + dz);
            if (h < ground || h > ground + 2) return;
        }
        for (var dz = -radius - 1; dz <= radius + 1; dz++)
        for (var dx = -radius - 1; dx <= radius + 1; dx++)
        {
            int lx = x + dx - ox, lz = z + dz - oz;
            if ((uint)lx >= 16 || (uint)lz >= 16) continue;
            var h = Noise.Hash(Seed + 312, x + dx, 0, z + dz);
            var far = dx * dx + dz * dz + (int)(h % 5) - 2;
            var top = HeightAt(x + dx, z + dz);
            if (far <= radius * radius)
            {
                for (var y = ground + 1; y <= top + 3; y++) chunk.Set(lx, y, lz, Block.Air);
                chunk.Set(lx, ground, lz, Block.Eau);
                if (far <= radius * radius / 2) chunk.Set(lx, ground - 1, lz, Block.Eau);
                if ((h >> 8) % 100 < 14) chunk.Set(lx, ground + 1, lz, Block.Nenuphar);
                continue;
            }
            if (dx * dx + dz * dz > (radius + 1) * (radius + 1) + 1 || chunk.Get(lx, top + 1, lz) != Block.Air) continue;
            var rim = (h >> 16) % 100;
            if (rim < 30) chunk.Set(lx, top + 1, lz, Block.Roseau);
            else if (rim < 40) chunk.Set(lx, top + 1, lz, Block.HerbeLueur);
            else if (rim < 52) chunk.Set(lx, top + 1, lz, Decor(0, "Galets", (int)(h >> 40) & 3));
            else if (rim < 58) chunk.Set(lx, top, lz, Block.PierreMoussue);
        }
        if (roll % 3 == 0 && (uint)(x - ox) < 16 && (uint)(z - oz) < 16) chunk.Set(x - ox, ground - 1, z - oz, Block.Lueur);
    }

    /// <summary>Un chaos de rochers : quelques masses arrondies, moussues, et un bloc dressé.</summary>
    private void Outcrop(Chunk chunk, int ox, int oz, int x, int z, int ground, ulong roll)
    {
        var count = 2 + (int)((roll >> 32) % 3);
        for (var i = 0; i < count; i++)
        {
            var r = Noise.Hash(Seed + 313, x, i, z);
            var (cx, cz) = Compass[r % 16];
            var far = i == 0 ? 0 : 2 + (int)((r >> 4) % 4);
            int bx = x + cx * far / 100, bz = z + cz * far / 100;
            var radius = i == 0 ? 2 + (int)((r >> 8) % 2) : 1 + (int)((r >> 12) % 2);
            var tall = i == 0 ? radius + 1 + (int)((r >> 16) % ((roll >> 40) % 4 == 0 ? 8u : 3u)) : radius;
            var @base = HeightAt(bx, bz);
            if (Math.Abs(@base - ground) > 4) continue;
            for (var dz = -radius; dz <= radius; dz++)
            for (var dx = -radius; dx <= radius; dx++)
            {
                int lx = bx + dx - ox, lz = bz + dz - oz;
                if ((uint)lx >= 16 || (uint)lz >= 16) continue;
                var rough = (int)(Noise.Hash(Seed + 314, bx + dx, i, bz + dz) % 3) - 1;
                var room = radius * radius + rough - dx * dx - dz * dz;
                if (room < 0) continue;
                var top = @base + Math.Max(1, (int)Math.Sqrt(room + 1) * tall / radius);
                var foot = Math.Min(@base, HeightAt(bx + dx, bz + dz));
                for (var y = foot - 1; y <= top; y++) chunk.Set(lx, y, lz, CliffStone(Land.Prairie, y, i * 3 + dx / 2));
                var h = Noise.Hash(Seed + 315, bx + dx, top, bz + dz);
                if (h % 3 != 0) chunk.Set(lx, top, lz, Block.Mousse);
                if (h % 5 == 1) chunk.Set(lx, top + 1, lz, (h >> 8) % 2 == 0 ? Block.Fougere : Block.HerbeHaute);
                else if (h % 31 == 2) chunk.Set(lx, top + 1, lz, Decor(0, "Grappe de cristaux", (int)(h >> 16) & 3));
            }
        }
    }
}
