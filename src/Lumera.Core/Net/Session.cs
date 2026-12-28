namespace Lumera.Core.Net;

public sealed class Veilleur
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public double X, Y, Z;
    public float Yaw;
    public int Held;
}

/// <summary>Une partie à plusieurs, vue par le jeu. Toutes les méthodes s'appellent depuis le fil principal.</summary>
public abstract class Session : IDisposable
{
    /// <summary>Les autres veilleurs, jamais soi-même.</summary>
    public Dictionary<int, Veilleur> Others { get; } = [];

    /// <summary>L'objet que le joueur local tient (les animaux le remarquent).</summary>
    public int Held { get; set; }

    /// <summary>Chez un invité : les animaux envoyés par l'hôte.</summary>
    public IReadOnlyList<Creature> Wild { get; protected set; } = [];

    /// <summary>L'élevage de ce monde, à tenir à jour avec les autres.</summary>
    public Livestock? Farm { get; set; }

    /// <summary>Un bloc a changé à cause d'un autre joueur ou d'une correction de l'hôte.</summary>
    public event Action<BlockPos>? BlockChanged;
    public event Action<ChunkPos>? ChunkReplaced;
    public event Action<string>? Notice;
    /// <summary>Notre version d'un chunk est désormais partagée avec l'autre copie.</summary>
    public event Action<ChunkPos>? ChunkShared;

    protected void OnShared(ChunkPos p) => ChunkShared?.Invoke(p);

    protected void OnBlock(BlockPos p) => BlockChanged?.Invoke(p);
    protected void OnChunk(ChunkPos p) => ChunkReplaced?.Invoke(p);
    protected void OnNotice(string text) => Notice?.Invoke(text);

    /// <summary>Traite les messages reçus. À appeler à chaque image.</summary>
    public abstract void Poll(double timeOfDay);

    /// <summary>Le joueur local vient de modifier ce bloc (déjà appliqué chez lui).</summary>
    public abstract void LocalEdit(BlockPos p, Block block);

    public abstract void LocalMove(double x, double y, double z, float yaw);

    public abstract void Dispose();

    /// <summary>L'hôte nous remet des objets sortis d'un coffre.</summary>
    public event Action<int, int>? Received;
    public event Action<BlockPos>? ChestChanged;

    protected void OnReceived(int item, int count) => Received?.Invoke(item, count);
    protected void OnChest(BlockPos p) => ChestChanged?.Invoke(p);

    /// <summary>Vrai si les changements faits maintenant sont transmis à quelqu'un.</summary>
    public abstract bool Connected { get; }

    protected static byte[] MoveMessage(int id, double x, double y, double z, float yaw, int held) =>
        Protocol.Build(Msg.Move, w => { w.Write(id); w.Write(x); w.Write(y); w.Write(z); w.Write(yaw); w.Write(held); });
}
