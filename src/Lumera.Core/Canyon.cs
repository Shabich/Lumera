namespace Lumera.Core;

/// <summary>Les Canyons d'Ambre : plateaux en strates, gorges profondes, arches et ronces-braises.</summary>
public sealed partial class TerrainGenerator
{
    private const int ArchCell = 40;

    /// <summary>De 0 (ailleurs) à 1 (en plein canyon). Le bord monte en pente.</summary>
    private double Canyon(int x, int z) =>
        Math.Clamp((Noise.Fractal2(Seed + 25, x, z, 520, 2) - 40500) / 2500.0, 0, 1) *
        // Le départ reste dans les clairières.
        Math.Clamp((Math.Sqrt((double)x * x + (double)z * z) - 320) / 160, 0, 1);

    public bool IsCanyon(int x, int z) => Canyon(x, z) > 0.5 && HeightAt(x, z) > WorldConst.SeaLevel + 2;

    /// <summary>Soulève un plateau sur la terre ferme et y taille des gorges sinueuses.</summary>
    private int CarveCanyon(int x, int z, int height)
    {
        var strength = Canyon(x, z) * Math.Clamp((height - WorldConst.SeaLevel - 2) / 8.0, 0, 1);
        if (strength <= 0) return height;
        if (HasDecor) return CarveTiers(x, z, height, strength);
        // Le plateau est plat par paliers ; la gorge suit la ligne médiane d'un bruit.
        var plateau = height + (int)(strength * 22);
        plateau -= (int)(strength * (((plateau % 6) + 6) % 6) * 0.7);
        var gorge = Math.Abs(Noise.Fractal2(Seed + 26, x, z, 170, 2) - 32768);
        var cut = Math.Clamp((3600 - gorge) / 1400.0, 0, 1) * strength;
        return plateau + (int)((WorldConst.SeaLevel + 3 - plateau) * cut);
    }

    public enum Wash { Dry, Bank, River }

    /// <summary>
    /// Au fond des gorges (relief des mondes récents) : un filet d'eau et ses berges vertes.
    /// L'eau ne se pose que là où le sol la retient des quatre côtés.
    /// </summary>
    public Wash WashAt(int x, int z, int height)
    {
        if (Relief < 2 || Canyon(x, z) < 0.99 || height <= WorldConst.SeaLevel) return Wash.Dry;
        var gorge = Math.Abs(Noise.Fractal2(Seed + 26, x, z, 170, 2) - 32768);
        if (gorge >= 2100) return Wash.Dry;
        if (gorge >= 850) return Wash.Bank;
        return HeightAt(x - 1, z) >= height && HeightAt(x + 1, z) >= height &&
               HeightAt(x, z - 1) >= height && HeightAt(x, z + 1) >= height ? Wash.River : Wash.Bank;
    }

    /// <summary>La couleur d'une strate dépend seulement de la hauteur : elles s'alignent d'une paroi à l'autre.</summary>
    private static Block Stratum(int y) => ((y / 3) % 4) switch
    {
        0 => Block.GresRose,
        2 => Block.GresSombre,
        _ => Block.GresAmbre,
    };

    /// <summary>Une arche de grès dans certaines cases de 40×40 : centre, sol, rayon, sens.</summary>
    public (int X, int Ground, int Z, int Radius, bool AlongX)? ArchIn(int cx, int cz)
    {
        var r = Noise.Hash(Seed + 27, cx, 0, cz);
        var x = cx * ArchCell + 12 + (int)(r % 16);
        var z = cz * ArchCell + 12 + (int)((r >> 8) % 16);
        if ((r >> 16) % 3 != 0 || !IsCanyon(x, z)) return null;
        return (x, HeightAt(x, z), z, 6 + (int)((r >> 20) % 4), (r >> 24) % 2 == 0);
    }

    private void PlaceArches(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)ArchCell);
        for (var cz = Cell(oz - 11); cz <= Cell(oz + 26); cz++)
        for (var cx = Cell(ox - 11); cx <= Cell(ox + 26); cx++)
        {
            if (ArchIn(cx, cz) is not { } arch) continue;
            var radius = arch.Radius;
            // Un demi-anneau épais, dont les pieds s'enfoncent dans le sol.
            for (var along = -radius - 1; along <= radius + 1; along++)
            for (var up = -8; up <= radius + 1; up++)
            {
                var d = Math.Sqrt(along * along + Math.Pow(Math.Max(up, 0), 2));
                if (d < radius - 1.5 || d > radius + 1) continue;
                var y = arch.Ground + up;
                for (var side = 0; side < 2; side++)
                    Put(chunk, arch.X - ox + (arch.AlongX ? along : side), y, arch.Z - oz + (arch.AlongX ? side : along), Stratum(y));
            }
        }
    }

    private const int DecorCell = 11;

    /// <summary>
    /// Ce qui habille les plateaux et le fond des gorges : cheminées de fée coiffées d'un chapeau,
    /// arbres secs aux dernières feuilles d'or, blocs éboulés. Au plus un par case de 11×11.
    /// </summary>
    private void PlaceCanyonDecor(Chunk chunk, int ox, int oz)
    {
        static int Cell(int a) => (int)Math.Floor(a / (double)DecorCell);
        for (var cz = Cell(oz - 3); cz <= Cell(oz + 18); cz++)
        for (var cx = Cell(ox - 3); cx <= Cell(ox + 18); cx++)
        {
            var r = Noise.Hash(Seed + 29, cx, 0, cz);
            var kind = r % 10;
            if (kind > 6) continue;
            var x = cx * DecorCell + 2 + (int)((r >> 8) % 7);
            var z = cz * DecorCell + 2 + (int)((r >> 12) % 7);
            if (!IsCanyon(x, z) || Built(x, z)) continue;
            var ground = HeightAt(x, z);
            // La rivière garde son lit dégagé.
            if (WashAt(x, z, ground) != Wash.Dry) continue;
            // Sur du plat seulement : rien qui pende au bord d'une gorge.
            if (Math.Abs(HeightAt(x - 2, z) - ground) > 2 || Math.Abs(HeightAt(x + 2, z) - ground) > 2 ||
                Math.Abs(HeightAt(x, z - 2) - ground) > 2 || Math.Abs(HeightAt(x, z + 2) - ground) > 2) continue;

            void Set(int dx, int dy, int dz, Block block)
            {
                int lx = x + dx - ox, lz = z + dz - oz, y = ground + dy;
                if ((uint)lx >= 16 || (uint)lz >= 16) return;
                var there = chunk.Get(lx, y, lz);
                if (there is Block.Air or Block.RonceBraise) chunk.Set(lx, y, lz, block);
            }
            // Un disque dont le bord suit la pente du sol.
            void Disc(int dx, int dz, int dy, double radius, Block block)
            {
                for (var i = -3; i <= 3; i++)
                for (var j = -3; j <= 3; j++)
                    if (i * i + j * j <= radius * radius) Set(dx + i, dy, dz + j, block);
            }

            if (kind < 3)
            {
                // Cheminée de fée : un pied large, un fût qui s'affine, un chapeau sombre.
                var tall = 6 + (int)((r >> 16) % 9);
                for (var dy = -2; dy <= tall; dy++)
                    Disc(0, 0, dy, dy < 2 ? 2.2 : dy < tall / 2 ? 1.5 : 1, Stratum(ground + dy));
                Disc(0, 0, tall + 1, 2.3, Block.GresSombre);
                Disc(0, 0, tall + 2, 1.5, Block.GresSombre);
                Set(0, tall + 3, 0, (r >> 24) % 4 == 0 ? Block.Cristal : Block.GresRose);
            }
            else if (kind < 5)
            {
                // Arbre sec : un tronc tordu, des branches nues, une touffe d'or au bout de certaines.
                var tall = 4 + (int)((r >> 16) % 4);
                var lean = (r >> 20) % 2 == 0 ? 1 : -1;
                for (var dy = -1; dy <= tall; dy++) Set(dy > tall / 2 ? lean : 0, dy, 0, Block.TroncSombre);
                Set(lean, tall / 2, 0, Block.TroncSombre);
                foreach (var (ax, az, at) in ((int, int, int)[])[(-1, 0, tall - 1), (0, 1, tall), (0, -1, tall - 2)])
                {
                    var start = at > tall / 2 ? lean : 0;
                    Set(start + ax, at, az, Block.TroncSombre);
                    Set(start + 2 * ax, at + 1, 2 * az, Block.TroncSombre);
                    if ((Noise.Hash(Seed + 30, x + ax, at, z + az) & 1) == 0)
                    {
                        Set(start + 2 * ax, at + 2, 2 * az, Block.FeuillageDore);
                        Set(start + 2 * ax + az, at + 2, 2 * az + ax, Block.FeuillageDore);
                    }
                }
                Set(lean, tall + 1, 0, Block.FeuillageDore);
            }
            else
            {
                // Blocs éboulés, à demi enterrés.
                var (sx, sz) = ((r >> 16) % 2 == 0 ? 1 : -1, (r >> 17) % 2 == 0 ? 1 : -1);
                Disc(0, 0, 0, 1.5, Block.GresSombre);
                Disc(0, 0, -1, 1.5, Block.GresSombre);
                Disc(0, 0, 1, 1, Block.GresRose);
                Set(2 * sx, 1, 0, Block.GresAmbre);
                Set(2 * sx, 0, 0, Block.GresAmbre);
                Set(0, 0, 2 * sz, Block.GresRose);
            }
        }
    }
}
