namespace Lumera.Core;

/// <summary>Où poser les constructions, et où la végétation doit leur laisser la place.</summary>
public sealed partial class TerrainGenerator
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(int, int), RarePlace?> _rare = new();

    /// <summary>
    /// Vrai sur l'emprise d'une construction, marge comprise. Rien n'y pousse : sinon le monument,
    /// dessiné après les arbres, leur couperait le pied.
    /// </summary>
    public bool Built(int x, int z)
    {
        if (InVillage(x, z) || NearRuin(x, z) || ShrineKeepsClear(x, z) || ShrineView(x, z)) return true;

        static int Cell(int a, int size) => (int)Math.Floor(a / (double)size);
        if (HasDecor && NearHaven(x, z, 0)) return true;
        if (NearDeep(x, z, 14) || NearLair(x, z, 4)) return true;
        if (NearDwarfGate(x, z)) return true;

        var (ax, az) = (Cell(x, AltarCell), Cell(z, AltarCell));
        var roll = Noise.Hash(Seed + 20, ax, 0, az);
        if (Math.Abs(x - (ax * AltarCell + 16 + (int)(roll % 128))) < 5 && Math.Abs(z - (az * AltarCell + 16 + (int)((roll >> 12) % 128))) < 5)
            return true;

        static bool Close(RarePlace p, int x, int z) =>
            Math.Abs(x - p.X) < 56 && Math.Abs(z - p.Z) < 56;
        // Sous l'arbre-monde, rien ne pousse près du tronc ni des grandes racines.
        if (Math.Abs(x - WorldTree.X) < 50 && Math.Abs(z - WorldTree.Z) < 50) return true;
        var rare = RareIn(Cell(x, RareCell), Cell(z, RareCell));
        return rare is not null && Close(rare, x, z);
    }

    /// <summary>Un lieu enfoui à moins de <paramref name="reach"/> blocs.</summary>
    private bool NearDeep(int x, int z, int reach)
    {
        var (ci, cj) = ((int)Math.Floor(x / (double)DeepCell), (int)Math.Floor(z / (double)DeepCell));
        for (var j = cj - 1; j <= cj + 1; j++)
        for (var i = ci - 1; i <= ci + 1; i++)
        {
            var r = Noise.Hash(Seed + 110, i, 0, j);
            var px = i * DeepCell + 40 + (int)((r >> 8) % 112);
            var pz = j * DeepCell + 40 + (int)((r >> 20) % 112);
            if (Math.Abs(x - px) < reach && Math.Abs(z - pz) < reach && DeepIn(i, j) is not null) return true;
        }
        return false;
    }

    private static HashSet<Block>? _standing;

    /// <summary>Ce qui pousse ou repose sur un sol, dans tous les biomes. Lianes, racines et lanternes pendent : elles n'y sont pas.</summary>
    public static bool Stands(Block block)
    {
        if (_standing is null)
        {
            var set = new HashSet<Block>
            {
                Block.HerbeLueur, Block.BleSauvage, Block.BuissonBaies, Block.RonceBraise, Block.Fougere, Block.FleurEtoile,
                Block.Anemone, Block.Clochette, Block.GrandeFeuille, Block.Corolle, Block.Mycene, Block.HerbeHaute,
                Block.PlanteMachoire, Block.HerbeNuage, Block.FleurAzur, Block.Roseau, Block.ChampignonPhare,
                Block.Algue, Block.HerbeMarine, Block.CorailRose, Block.CorailBleu, Block.CorailBraise, Block.EtoileDeMer, Block.Coquillage,
                // Les frondes du varech tiennent à leur tige, sur le côté : elles ne reposent sur rien.
                Block.EventailAbyssal, Block.AnemoneMarine, Block.PlumeDeMer, Block.VersTubes, Block.CorailTube, Block.PerleGeante,
            };
            string[] pieces = ["Rocher", "Galets", "Grand champignon", "Grappe de cristaux", "Stalagmite", "Touffe", "Haute fleur", "Parterre", "Buisson"];
            foreach (var family in Kit.Families)
            foreach (var piece in pieces)
            {
                var (first, facings) = Kit.Find(family.Index, piece);
                for (var turn = 0; turn < facings; turn++) set.Add((Block)((int)first + turn));
            }
            _standing = set; // publié entier : la génération tourne sur plusieurs fils
        }
        return _standing.Contains(block);
    }

    /// <summary>
    /// Dernier passage : une construction ou un creux a pu retirer le sol sous une plante ou un rocher.
    /// De bas en haut, ce qui ne repose plus sur rien disparaît.
    /// </summary>
    private static void DropFloating(Chunk chunk)
    {
        for (var section = 0; section < WorldConst.SectionCount; section++)
        {
            if (chunk.Section(section).IsEmpty) continue;
            for (var y = Math.Max(1, section * 16); y < section * 16 + 16; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
            {
                var block = chunk.Get(x, y, z);
                if (!Stands(block)) continue;
                var below = chunk.Get(x, y - 1, z);
                var aquatic = Blocks.IsAquatic(block);
                if (below == Block.Air || below == Block.Eau && !aquatic)
                    chunk.Set(x, y, z, aquatic ? Block.Eau : Block.Air);
            }
        }
    }

    /// <summary>Le terrain est-il assez plat autour de ce point pour y bâtir ?</summary>
    private bool Level(int x, int z, int reach, int most)
    {
        var ground = HeightAt(x, z);
        ReadOnlySpan<(int X, int Z)> ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)];
        foreach (var (wx, wz) in ways)
            if (Math.Abs(HeightAt(x + wx * reach, z + wz * reach) - ground) > most) return false;
        return true;
    }
}
