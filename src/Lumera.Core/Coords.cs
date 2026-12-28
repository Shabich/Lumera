namespace Lumera.Core;

public static class WorldConst
{
    public const int ChunkSize = 16;
    public const int Height = 512;
    public const int SectionCount = Height / ChunkSize;
    public const int SeaLevel = 192;
    /// <summary>Limite horizontale technique, très au-delà de ce qu'on peut parcourir à pied.</summary>
    public const int MaxChunkCoord = 1_000_000;
}

public readonly record struct ChunkPos(int X, int Z)
{
    public static ChunkPos Of(int blockX, int blockZ) => new(blockX >> 4, blockZ >> 4);
    public bool InRange => Math.Abs((long)X) <= WorldConst.MaxChunkCoord && Math.Abs((long)Z) <= WorldConst.MaxChunkCoord;
}

public readonly record struct BlockPos(int X, int Y, int Z)
{
    public ChunkPos Chunk => ChunkPos.Of(X, Z);
    public BlockPos Offset(int dx, int dy, int dz) => new(X + dx, Y + dy, Z + dz);
}
