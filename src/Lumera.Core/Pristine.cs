namespace Lumera.Core;

/// <summary>
/// Un bloc est-il tel que le monde l'a créé ? « Main heureuse » ne double que ceux-là : sans cela, poser puis
/// recasser un minerai en ferait à volonté. Les derniers chunks d'origine sont gardés en mémoire.
/// </summary>
public sealed class Pristine(TerrainGenerator generator)
{
    private const int Kept = 6;
    private readonly List<Chunk> _recent = [];

    public bool Is(BlockPos p, Block block)
    {
        var at = p.Chunk;
        var chunk = _recent.FirstOrDefault(c => c.Pos == at);
        if (chunk is null)
        {
            if (_recent.Count == Kept) _recent.RemoveAt(0);
            _recent.Add(chunk = generator.Generate(at));
        }
        return chunk.Get(p.X & 15, p.Y, p.Z & 15) == block;
    }
}
