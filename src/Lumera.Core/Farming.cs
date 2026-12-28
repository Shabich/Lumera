namespace Lumera.Core;

/// <summary>Fait pousser les cultures des chunks chargés. Seul l'hôte (ou le joueur seul) s'en charge.</summary>
public sealed class Farming(Random random)
{
    private readonly HashSet<BlockPos> _crops = [];

    public static bool IsGrowing(Block b) => b is Block.Pousse or Block.BleJeune;

    public void Watch(BlockPos p) => _crops.Add(p);

    /// <summary>Repère les cultures d'un chunk qui vient d'être chargé.</summary>
    public void Scan(Chunk chunk)
    {
        if (!chunk.IsModified) return; // on ne sème que dans un chunk modifié
        for (var s = 0; s < WorldConst.SectionCount; s++)
        {
            if (chunk.Section(s).IsUniform) continue;
            for (var y = s * 16; y < s * 16 + 16; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (IsGrowing(chunk.Get(x, y, z)))
                    _crops.Add(new BlockPos(chunk.Pos.X * 16 + x, y, chunk.Pos.Z * 16 + z));
        }
    }

    /// <summary>
    /// À appeler toutes les cinq secondes. Renvoie les plantes qui ont grandi. La date des chunks ne
    /// change pas : une culture qui pousse ne doit pas l'emporter sur ce qu'un ami a construit.
    /// </summary>
    public List<BlockPos> Tick(World world)
    {
        var grown = new List<BlockPos>();
        foreach (var p in _crops.ToArray())
        {
            if (world.Peek(p) is not { } block) continue; // chunk déchargé : on reverra plus tard
            if (!IsGrowing(block))
            {
                _crops.Remove(p);
                continue;
            }
            // Arrosée : environ 1 minute par étape. Sèche : environ 3 minutes.
            var chance = world.Peek(p.Offset(0, -1, 0)) == Block.LabourHumide ? 12 : 36;
            if (random.Next(chance) != 0) continue;
            var next = block == Block.Pousse ? Block.BleJeune : Block.BleMur;
            world.ApplyRemote(p, next, 0);
            if (next == Block.BleMur) _crops.Remove(p);
            grown.Add(p);
        }
        return grown;
    }
}
