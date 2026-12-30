namespace Lumera.Core;

/// <summary>Ce qui fait pousser : les jeunes arbres et la rosée de croissance.</summary>
public static class Growth
{
    /// <summary>Une chance sur ce nombre, toutes les cinq secondes (environ cinq minutes).</summary>
    public const int SaplingChance = 60;

    private static (Block Trunk, Block Leaves, int Min, int Max) Species(Block sapling) => sapling switch
    {
        Block.PousseArgent => (Block.TroncArgent, Block.FeuillageClair, 5, 7),
        Block.PousseSombre => (Block.TroncSombre, Block.Feuillage, 6, 9),
        _ => (Block.Tronc, Block.Feuillage, 4, 6),
    };

    private static bool Free(Block b) => b == Block.Air || Blocks.Get(b).Shape == Shape.Cross && b != Block.Liane;

    /// <summary>
    /// Transforme une pousse en arbre. Renvoie les blocs changés ; vide s'il n'y a pas la place
    /// (la pousse reste alors en terre). Ne remplace jamais une construction.
    /// </summary>
    public static List<BlockPos> Tree(World world, BlockPos at, Random random)
    {
        var changed = new List<BlockPos>();
        if (world.Peek(at) is not { } sapling || !Essentials.IsSapling(sapling)) return changed;
        var (trunk, leaves, min, max) = Species(sapling);
        var height = random.Next(min, max + 1);
        if (at.Y + height + 2 >= WorldConst.Height) return changed;
        for (var y = 1; y <= height; y++)
            if (world.Peek(at.Offset(0, y, 0)) is not { } above || !Free(above) && above != leaves) return changed;

        void Put(BlockPos p, Block block)
        {
            if (world.SetBlock(p, block)) changed.Add(p);
        }
        var pine = sapling == Block.PousseSombre;
        // Le feuillage d'abord : le tronc passe ensuite au travers.
        var bottom = pine ? 2 : height - 2;
        for (var y = bottom; y <= height + 1; y++)
        {
            var radius = pine ? y > height ? 0 : (height - y) % 2 == 0 ? Math.Min(3, 1 + (height - y) / 2) : 1
                : y >= height ? 1 : 2;
            for (var dx = -radius; dx <= radius; dx++)
            for (var dz = -radius; dz <= radius; dz++)
            {
                if (Math.Abs(dx) + Math.Abs(dz) > radius + (pine ? 0 : radius / 2)) continue;
                var p = at.Offset(dx, y, dz);
                if (world.Peek(p) is { } there && Free(there)) Put(p, leaves);
            }
        }
        for (var y = 0; y < height; y++) Put(at.Offset(0, y, 0), trunk);
        return changed;
    }

    /// <summary>
    /// La rosée de croissance : une culture mûrit d'un coup, une pousse devient un arbre (une fois sur
    /// deux), l'herbe se couvre de fleurs. Null si cela ne sert à rien ici (on garde la rosée).
    /// </summary>
    public static List<BlockPos>? Fertilize(World world, BlockPos at, Random random)
    {
        if (world.Peek(at) is not { } block) return null;
        // On peut viser la terre sous la plante.
        if (block is Block.Labour or Block.LabourHumide && world.Peek(at.Offset(0, 1, 0)) is { } crop && Farming.IsGrowing(crop))
            (at, block) = (at.Offset(0, 1, 0), crop);
        if (Farming.IsGrowing(block))
            return world.SetBlock(at, Block.BleMur) ? [at] : null;
        if (Essentials.IsSapling(block))
            return random.Next(2) == 0 ? Tree(world, at, random) : [];
        if (block != Block.Herbe && block != Block.Mousse && block != Block.HerbeBrume) return null;
        Block[] flowers = [Block.HerbeHaute, Block.HerbeHaute, Block.FleurEtoile, Block.Clochette, Block.Anemone, Block.HerbeLueur];
        var sown = new List<BlockPos>();
        for (var i = 0; i < 14; i++)
        {
            var p = at.Offset(random.Next(-3, 4), 1, random.Next(-3, 4));
            if (world.Peek(p) == Block.Air && world.Peek(p.Offset(0, -1, 0)) == block &&
                world.SetBlock(p, flowers[random.Next(flowers.Length)])) sown.Add(p);
        }
        return sown.Count > 0 ? sown : null;
    }

    /// <summary>Le feuillage cassé laisse parfois une pousse : 0 la plupart du temps.</summary>
    public static int Sapling(Block leaves, Random random) => leaves switch
    {
        Block.Feuillage or Block.FeuillageDore when random.Next(12) == 0 => (int)(random.Next(4) == 0 ? Block.PousseSombre : Block.PousseArbre),
        Block.FeuillageClair when random.Next(12) == 0 => (int)Block.PousseArgent,
        _ => 0,
    };
}
