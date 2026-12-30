namespace Lumera.Core;

/// <summary>Une famille de filons : quel minerai, à quelle hauteur, combien de filons par chunk et de quelle taille.</summary>
/// <param name="Low">Plus basse altitude du départ d'un filon.</param>
/// <param name="High">Plus haute altitude du départ d'un filon.</param>
/// <param name="Veins">Filons tentés par chunk.</param>
/// <param name="Chance">Sur 100 : la chance qu'un filon tenté existe.</param>
/// <param name="Only">La seule roche que ce filon remplace (null : toute roche naturelle sauf la roche de brume).</param>
public sealed record OreBand(Block Ore, int Low, int High, int Veins, int MinSize, int MaxSize, int Chance = 100, Block? Only = null);

/// <summary>
/// Les minerais, en filons sous terre. Plus un minerai est précieux, plus il est profond et rare.
/// On ne les voit à l'air libre que sur les parois : cavernes, grottes, gorges et aiguilles.
/// </summary>
public sealed partial class TerrainGenerator
{
    /// <summary>La version du relief à partir de laquelle un monde a ces filons.</summary>
    public const int OreRelief = 3;

    /// <summary>Au moins ce nombre de blocs entre un minerai et la surface de sa colonne.</summary>
    public const int OreCover = 5;

    public static readonly IReadOnlyList<OreBand> OreBands =
    [
        // L'ambre : commun, peu profond ; une seconde couche dans le cœur des montagnes et des hautes gorges.
        new(Block.AmbreBraise, 132, 196, 11, 5, 10),
        new(Block.AmbreBraise, 197, 260, 4, 4, 8),
        // Le lunargent : plus rare, à la hauteur des grandes cavernes et en dessous.
        new(Block.Lunargent, 56, 140, 8, 3, 8),
        // Dans les aiguilles des Pics de Brume : visible sur leurs flancs.
        new(Block.Lunargent, 196, 280, 8, 4, 8, Only: Block.RocheBrume),
        // Le cristal : de petites géodes tout au fond, les plus rares (il y en a aussi dans les cavernes).
        new(Block.Cristal, 8, 52, 1, 2, 5, Chance: 50),
    ];

    /// <summary>Sans îles flottantes, la pierre-plume se trouve sous terre : les bottes restent fabricables.</summary>
    private static readonly OreBand FallenStone = new(Block.PierrePlume, 60, 130, 2, 4, 8);

    private static bool IsOreRock(Block b) => b is Block.Pierre or Block.Ardoise or Block.Calcaire or Block.Basalte
        or Block.GresAmbre or Block.GresRose or Block.GresSombre or Block.RocheBrume;

    private void PlaceOres(Chunk chunk, int[] ground)
    {
        for (var i = 0; i < OreBands.Count; i++) PlaceVeins(chunk, ground, OreBands[i], i);
        if (!Options.Islands) PlaceVeins(chunk, ground, FallenStone, OreBands.Count);
    }

    private void PlaceVeins(Chunk chunk, int[] ground, OreBand band, int index)
    {
        Span<(int X, int Y, int Z)> vein = stackalloc (int, int, int)[16];
        // Un filon né dans un chunk voisin peut déborder sur celui-ci.
        for (var cz = chunk.Pos.Z - 1; cz <= chunk.Pos.Z + 1; cz++)
        for (var cx = chunk.Pos.X - 1; cx <= chunk.Pos.X + 1; cx++)
        for (var n = 0; n < band.Veins; n++)
        {
            var at = Noise.Hash(Seed + 300 + index, cx, n, cz);
            var more = Noise.Hash(Seed + 320 + index, cx, n, cz);
            if (more % 100 >= band.Chance) continue;
            // La moyenne de deux tirages : les filons se serrent au milieu de leur couche.
            var span = (uint)(band.High - band.Low + 1);
            var y = band.Low + (int)(((at >> 8) % span + (more >> 8) % span) / 2);
            var size = band.MinSize + (int)((more >> 20) % (uint)(band.MaxSize - band.MinSize + 1));
            vein[0] = ((cx - chunk.Pos.X) * 16 + (int)(at & 15), y, (cz - chunk.Pos.Z) * 16 + (int)((at >> 4) & 15));
            // Le filon grandit de proche en proche : chaque bloc touche un autre bloc du même filon.
            var state = at ^ (more << 1) | 1;
            var count = 1;
            for (var tries = 0; count < size && tries < 64; tries++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                var (x, h, z) = vein[(int)((state >> 8) % (uint)count)];
                var step = (state & 1) == 0 ? -1 : 1;
                var next = (state >> 1) % 3 == 0 ? (x + step, h, z) : (state >> 1) % 3 == 1 ? (x, h + step, z) : (x, h, z + step);
                if (!vein[..count].Contains(next)) vein[count++] = next;
            }
            foreach (var (x, h, z) in vein[..count])
            {
                if ((uint)x >= 16 || (uint)z >= 16 || h < 1 || h > ground[z * 16 + x] - OreCover) continue;
                var rock = chunk.Get(x, h, z);
                if (band.Only is { } only ? rock == only : IsOreRock(rock) && rock != Block.RocheBrume)
                    chunk.Set(x, h, z, band.Ore);
            }
        }
    }
}
