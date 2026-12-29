namespace Lumera.Core;

/// <summary>
/// De petites scènes posées dans le paysage : tronc couché, rond de champignons, rochers, bois flotté.
/// Une au plus par case de 20×20, faite avec les pièces du catalogue aux couleurs du pays.
/// Chaque colonne ne dépend que de la graine : une scène à cheval sur deux chunks reste entière.
/// </summary>
public sealed partial class TerrainGenerator
{
    private const int DetailCell = 20;

    /// <summary>Un élément d'une scène : où (par rapport au centre) et quelle pièce.</summary>
    private readonly record struct Bit(int X, int Z, string Piece, int Turn = 0);

    private static readonly Bit[] FallenLog =
        [new(-2, 0, "Poutre"), new(-1, 0, "Poutre"), new(0, 0, "Poutre"), new(1, 0, "Poutre"), new(2, 0, "Galets"), new(-1, 1, "Grand champignon"), new(1, -1, "Touffe"), new(-3, 0, "Buisson")];
    private static readonly Bit[] MossyRock =
        [new(0, 0, "Rocher"), new(1, 0, "Rocher", 1), new(1, 1, "Galets"), new(-1, 0, "Buisson"), new(0, -1, "Touffe"), new(-1, 1, "Haute fleur")];
    private static readonly Bit[] MushroomRing =
        [new(0, -3, "Grand champignon"), new(2, -2, "Grand champignon", 1), new(3, 0, "Grand champignon", 2), new(2, 2, "Grand champignon", 3),
         new(0, 3, "Grand champignon"), new(-2, 2, "Grand champignon", 1), new(-3, 0, "Grand champignon", 2), new(-2, -2, "Grand champignon", 3), new(0, 0, "Parterre")];
    private static readonly Bit[] FlowerBed =
        [new(0, 0, "Haute fleur"), new(1, 0, "Parterre"), new(-1, 0, "Parterre"), new(0, 1, "Parterre"), new(0, -1, "Haute fleur"), new(1, 1, "Touffe"), new(-1, -1, "Touffe"), new(2, -1, "Galets")];
    private static readonly Bit[] Needles =
        [new(0, 0, "Stalagmite"), new(1, 0, "Stalagmite"), new(0, 1, "Grappe de cristaux"), new(-1, 0, "Rocher", 2), new(2, 1, "Galets"), new(-1, -2, "Galets", 1)];
    private static readonly Bit[] DryStones =
        [new(0, 0, "Rocher"), new(-1, 1, "Stalagmite"), new(1, -1, "Galets"), new(2, 0, "Galets", 2), new(1, 2, "Rocher", 3)];
    private static readonly Bit[] Driftwood =
        [new(0, -1, "Poutre", 1), new(0, 0, "Poutre", 1), new(0, 1, "Poutre", 1), new(1, 2, "Galets"), new(-1, -2, "Galets", 2)];

    private void PlaceDetails(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)DetailCell);
        for (var cz = Cell(oz - 3); cz <= Cell(oz + 18); cz++)
        for (var cx = Cell(ox - 3); cx <= Cell(ox + 18); cx++)
        {
            var h = Noise.Hash(Seed + 190, cx, 0, cz);
            if (h % 100 >= 45) continue;
            // Le centre reste à 3 blocs du bord de sa case : deux scènes ne se chevauchent pas.
            var x = cx * DetailCell + 3 + (int)((h >> 8) % (DetailCell - 6));
            var z = cz * DetailCell + 3 + (int)((h >> 20) % (DetailCell - 6));
            var height = HeightAt(x, z);
            if (height <= WorldConst.SeaLevel || (height > WorldConst.SeaLevel - 6 && Lake(x, z) > 0.5)) continue;

            var pick = (int)((h >> 32) % 3);
            var jungle = IsJungle(x, z, height);
            var bits = height <= WorldConst.SeaLevel + 1 ? Driftwood
                : jungle ? pick == 0 ? MushroomRing : FallenLog
                : Canyon(x, z) > 0.5 ? DryStones
                : Mist(x, z) > 0.5 ? Needles
                : pick == 0 ? FallenLog : pick == 1 ? MossyRock : (h >> 40) % 4 == 0 ? MushroomRing : FlowerBed;
            foreach (var bit in bits) PlaceBit(chunk, x + bit.X - ox, z + bit.Z - oz, height, bit);
        }
    }

    private void PlaceBit(Chunk chunk, int x, int z, int around, Bit bit)
    {
        if ((uint)x >= 16 || (uint)z >= 16) return;
        // Le sol de cette colonne, s'il n'est pas trop loin de celui du centre : pas de scène sur une falaise.
        var ground = HeightAt(chunk.Pos.X * 16 + x, chunk.Pos.Z * 16 + z);
        // Un tronc reste d'un seul tenant : seulement à la hauteur du centre.
        if (Math.Abs(ground - around) > (bit.Piece == "Poutre" ? 0 : 2) || ground is < 1 or >= WorldConst.Height - 2) return;
        var soil = chunk.Get(x, ground, z);
        if (soil is not (Block.Herbe or Block.Mousse or Block.HerbeBrume or Block.Sable or Block.SableAmbre or Block.GresAmbre or Block.GresRose or Block.GresSombre))
            return;
        var there = chunk.Get(x, ground + 1, z);
        if (there != Block.Air && Blocks.IsSolid(there)) return;
        if (Blocks.IsWater(there)) return;
        chunk.Set(x, ground + 1, z, Decor(FamilyOfSoil(soil, ground), bit.Piece, bit.Turn));
    }
}
