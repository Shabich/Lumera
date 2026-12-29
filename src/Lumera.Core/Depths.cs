namespace Lumera.Core;

/// <summary>Les Profondeurs : grandes cavernes de cristal, champignons-phares et lacs de lave.</summary>
public sealed partial class TerrainGenerator
{
    public const int LavaLevel = 98;

    /// <summary>Le vide de la caverne sur cette colonne (sol, hauteur libre), ou null.</summary>
    public (int Floor, int Room)? CavernAt(int x, int z)
    {
        var room = Math.Min(20, (Noise.Fractal2(Seed + 29, x, z, 260, 2) - 39000) / 300);
        if (room < 3) return null;
        var floor = 100 + (Noise.Fractal2(Seed + 30, x, z, 90, 3) - 32768) * 18 / 32768;
        return (floor, room);
    }

    private void PlaceCavern(Chunk chunk, int x, int z, int wx, int wz, int ground)
    {
        if (CavernAt(wx, wz) is not var (floor, room) || floor + room > ground - 12) return;
        for (var y = floor; y <= floor + room; y++)
            chunk.Set(x, y, z, y <= LavaLevel ? Block.Lave : Block.Air);

        var r = Noise.Hash(Seed + 31, wx, 0, wz);
        // Une grotte a pu emporter la voûte ou le sol : on n'y accroche alors rien.
        var roofed = !IsCave(wx, floor + room + 1, wz);
        var grounded = !IsCave(wx, floor - 1, wz);
        if (floor > LavaLevel && grounded)
        {
            if (r % 41 == 0)
                for (var k = 0; k <= (int)((r >> 8) % 3) && k < room; k++) chunk.Set(x, floor + k, z, Block.Cristal);
            else if (r % 23 == 1)
                chunk.Set(x, floor, z, Block.ChampignonPhare);
        }
        // Quelques cristaux pendent aussi de la voûte.
        if ((r >> 12) % 67 == 0 && room > 5 && roofed)
            for (var k = 0; k <= (int)((r >> 20) % 3); k++) chunk.Set(x, floor + room - k, z, Block.Cristal);

        // Le sol prend la couleur de sa grotte ; ailleurs, des stalagmites de calcaire.
        if (floor <= LavaLevel || !grounded) return;
        var kind = GrottoAt(wx, wz);
        if (kind == Grotto.Champignons && (r >> 5) % 3 != 0) chunk.Set(x, floor - 1, z, Block.MousseLueur);
        else if (kind is Grotto.Cristaux or Grotto.Racines && (r >> 14) % 61 == 0 && r % 41 != 0)
            for (var k = 0; k <= (int)((r >> 24) % 3) && k < room - 2; k++) chunk.Set(x, floor + k, z, Block.Calcaire);
    }

    /// <summary>La roche ordinaire, en strates : calcaire en bandes ondulées, basalte au fond.</summary>
    private Block DeepRock(int x, int y, int z)
    {
        if (y > 190) return Block.Pierre;
        var wave = Noise.Value2(Seed + 33, x, z, 48) / 4096;
        if (y < 106 + wave) return Block.Basalte;
        return (y + wave) is >= 122 and < 129 or >= 152 and < 161 ? Block.Calcaire : Block.Pierre;
    }

    public enum Grotto { Cristaux, Champignons, Racines, Fossiles }

    public Grotto GrottoAt(int x, int z) =>
        (Grotto)(Noise.Hash(Seed + 34, (int)Math.Floor(x / 96.0), 0, (int)Math.Floor(z / 96.0)) % 4);

    /// <summary>Les grands décors des cavernes : champignons géants, racines et squelettes.</summary>
    private void PlaceGrottoes(Chunk chunk, int ox, int oz)
    {
        const int Size = 14, Reach = 8;
        static int Cell(int a) => (int)Math.Floor(a / (double)Size);
        for (var cz = Cell(oz - Reach); cz <= Cell(oz + 15 + Reach); cz++)
        for (var cx = Cell(ox - Reach); cx <= Cell(ox + 15 + Reach); cx++)
        {
            var r = Noise.Hash(Seed + 35, cx, 0, cz);
            var x = cx * Size + 3 + (int)(r % 8);
            var z = cz * Size + 3 + (int)((r >> 6) % 8);
            // Un champignon géant ou une côte fossile seraient tranchés par un lieu bâti sous terre.
            if (NearDeep(x, z, 34)) continue;
            var kind = GrottoAt(x, z);
            if (kind == Grotto.Cristaux || kind == Grotto.Fossiles && (r >> 12) % 9 != 0) continue;
            if (CavernAt(x, z) is not var (floor, room) || floor <= LavaLevel || room < 6 || floor + room > HeightAt(x, z) - 12) continue;
            void At(int dx, int y, int dz, Block b) => Put(chunk, x + dx - ox, y, z + dz - oz, b);

            if (kind == Grotto.Champignons)
            {
                var tall = 3 + (int)((r >> 14) % (uint)(Math.Min(room, 11) - 4));
                for (var y = floor - 2; y < floor + tall; y++) At(0, y, 0, Block.Calcaire);
                var wide = tall > 5 ? 3 : 2;
                for (var dz = -wide; dz <= wide; dz++)
                for (var dx = -wide; dx <= wide; dx++)
                {
                    var d2 = dx * dx + dz * dz;
                    if (d2 > wide * wide + 1) continue;
                    At(dx, floor + tall, dz, Block.ChapeauLueur);
                    if (d2 <= (wide - 1) * (wide - 1)) At(dx, floor + tall + 1, dz, Block.ChapeauLueur);
                }
            }
            else if (kind == Grotto.Racines)
            {
                // Une racine tordue, du plafond jusqu'au sol, avec ses radicelles.
                int lean = (int)((r >> 14) % 7) - 3, side = (int)((r >> 18) % 7) - 3;
                for (var k = 0; k <= room + 4; k++)
                {
                    var t = k * 8 / (room + 4) - 4;
                    int dx = lean * t / 4, dz = side * t * t / 16;
                    var y = floor - 2 + k;
                    At(dx, y, dz, Block.RacineAncienne);
                    At(dx + 1, y, dz, Block.RacineAncienne);
                    if (k < room / 3) At(dx, y, dz + 1, Block.RacineAncienne);
                    if (k % 4 == 2)
                        for (var s = 1; s <= 3; s++) At(dx - s, y - s / 2, dz + (k % 8 == 2 ? s / 2 : -s / 2), Block.RacineAncienne);
                }
            }
            else
            {
                // Une cage thoracique couchée : l'échine, les côtes qui se referment, et le crâne.
                for (var dz = -5; dz <= 5; dz++)
                {
                    At(0, floor, dz, Block.OsFossile);
                    if (dz % 2 != 0) continue;
                    var high = Math.Min(room - 2, 5 - Math.Abs(dz) / 2);
                    foreach (var s in (int[])[-1, 1])
                    {
                        At(s, floor, dz, Block.OsFossile);
                        At(s * 2, floor, dz, Block.OsFossile);
                        for (var y = 1; y <= high; y++) At(s * 3, floor + y, dz, Block.OsFossile);
                        At(s * 2, floor + high + 1, dz, Block.OsFossile);
                    }
                }
                for (var dy = 0; dy <= 2; dy++)
                for (var dz = -8; dz <= -6; dz++)
                for (var dx = -1; dx <= 1; dx++)
                    if (!(dy == 1 && dx != 0 && dz == -7)) At(dx, floor + dy, dz, Block.OsFossile);
            }
        }
    }
}
