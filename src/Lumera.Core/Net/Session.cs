namespace Lumera.Core.Net;

public sealed class Veilleur
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    /// <summary>L'apparence choisie par ce joueur.</summary>
    public int Look { get; init; }
    public double X, Y, Z;
    public float Yaw;
    public int Held;
    public Mounting Mounting;
    /// <summary>0 : rien ; 1 : arme bandée ; 2 : pavois levé.</summary>
    public byte Stance;
    /// <summary>Les parures qu'on lui voit (voir <see cref="Lumera.Core.Worn"/>).</summary>
    public int Worn;
    /// <summary>Le pied du lit où il est allongé ; null : debout.</summary>
    public BlockPos? Bed;
}

/// <summary>
/// Ce qu'un joueur monte, et où est son compagnon resté à pied. Chacun gère le sien.
/// Bond : le cran de son lien (1 à 5), pour que les amis voient les motifs ; 0 : aucun.
/// </summary>
public readonly record struct Mounting(Species? Ride, Species? Companion, float X, float Y, float Z, float Yaw, Anim Anim, byte Look = 0, byte Bond = 0)
{
    public void Write(BinaryWriter w)
    {
        w.Write((byte)(Ride is { } r ? (int)r : 255));
        w.Write((byte)(Companion is { } c ? (int)c : 255));
        w.Write(X);
        w.Write(Y);
        w.Write(Z);
        w.Write(Yaw);
        w.Write((byte)Anim);
        w.Write(Look);
        w.Write(Bond);
    }

    public static Mounting Read(BinaryReader r)
    {
        static Species? Kind(byte b) => b == 255 ? null
            : CompanionData.IsMount((Species)b) ? (Species)b
            : throw new InvalidDataException("Monture invalide.");
        var m = new Mounting(Kind(r.ReadByte()), Kind(r.ReadByte()),
            r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), (Anim)r.ReadByte(), r.ReadByte(), r.ReadByte());
        if (!float.IsFinite(m.X + m.Y + m.Z + m.Yaw) || !Enum.IsDefined(m.Anim) || m.Bond > 5)
            throw new InvalidDataException("Compagnon invalide.");
        return m;
    }
}

/// <summary>Une partie à plusieurs, vue par le jeu. Toutes les méthodes s'appellent depuis le fil principal.</summary>
public abstract class Session : IDisposable
{
    /// <summary>Les autres veilleurs, jamais soi-même.</summary>
    public Dictionary<int, Veilleur> Others { get; } = [];

    /// <summary>L'objet que le joueur local tient (les animaux le remarquent).</summary>
    public int Held { get; set; }
    public Mounting Mounting { get; set; }

    /// <summary>Chez un invité : les animaux envoyés par l'hôte.</summary>
    public IReadOnlyList<Creature> Wild { get; protected set; } = [];

    /// <summary>L'élevage de ce monde, à tenir à jour avec les autres.</summary>
    public Livestock? Farm { get; set; }
    /// <summary>Les légendaires du monde, mises en commun comme l'élevage.</summary>
    public LegendBook? Legends { get; set; }

    /// <summary>Un bloc a changé à cause d'un autre joueur ou d'une correction de l'hôte.</summary>
    public event Action<BlockPos>? BlockChanged;
    public event Action<ChunkPos>? ChunkReplaced;
    /// <summary>Chez un invité : l'eau ou la lave a coulé ici (bien plus fréquent qu'un bloc posé).</summary>
    public event Action<BlockPos>? Flowed;
    protected void OnFlow(BlockPos p) => Flowed?.Invoke(p);
    public event Action<string>? Notice;
    /// <summary>Une nouvelle ligne de la discussion, la nôtre comprise.</summary>
    public event Action<ChatLine>? Chatted;
    protected void OnChat(ChatLine line) => Chatted?.Invoke(line);

    /// <summary>Un ami nous envoie un de ses repères (son nom, puis le repère).</summary>
    public event Action<string, Waypoint>? WaypointShared;
    protected void OnWaypoint(string from, Waypoint point) => WaypointShared?.Invoke(from, point);
    /// <summary>Le joueur local envoie un de ses repères aux amis.</summary>
    public abstract void ShareWaypoint(Waypoint point);

    /// <summary>Le joueur local a touché ce joueur avec cet objet (voir <see cref="Pvp"/>).</summary>
    public abstract void Strike(int targetId, int held);
    /// <summary>Le joueur local donne un coup : les autres le voient.</summary>
    public abstract void Swing();
    /// <summary>Un joueur nous a touchés : son numéro, son arme, et d'où (x, z).</summary>
    public event Action<int, int, double, double>? Struck;
    protected void OnStruck(int by, int held, double x, double z) => Struck?.Invoke(by, held, x, z);
    /// <summary>Un autre joueur donne un coup.</summary>
    public event Action<int>? Swung;
    protected void OnSwung(int id) => Swung?.Invoke(id);

    /// <summary>Le joueur local écrit un message.</summary>
    public abstract void Say(string text);
    /// <summary>Le joueur local s'est évanoui : les autres en sont prévenus.</summary>
    public abstract void ReportFaint();

    /// <summary>Le lit où nous sommes allongés, vu de la partie ; l'hôte peut le refuser ou nous réveiller.</summary>
    public BlockPos? SelfBed { get; protected set; }
    /// <summary>Le joueur local se couche dans ce lit, ou se lève (null).</summary>
    public abstract void Lie(BlockPos? bed);
    /// <summary>Notre version d'un chunk est désormais partagée avec l'autre copie.</summary>
    public event Action<ChunkPos>? ChunkShared;

    protected void OnShared(ChunkPos p) => ChunkShared?.Invoke(p);

    /// <summary>Après une séparation, l'autre partie l'emporte sur ce chunk : nos gestes dessus sont à annuler.</summary>
    public event Action<ChunkPos>? Overruled;
    protected void OnOverruled(ChunkPos p) => Overruled?.Invoke(p);

    protected void OnBlock(BlockPos p) => BlockChanged?.Invoke(p);
    protected void OnChunk(ChunkPos p) => ChunkReplaced?.Invoke(p);
    protected void OnNotice(string text) => Notice?.Invoke(text);

    /// <summary>Traite les messages reçus. À appeler à chaque image.</summary>
    public abstract void Poll(double timeOfDay);

    /// <summary>La pluie, de 0 à 1 : l'hôte la fixe, les invités la reçoivent.</summary>
    public float Rain { get; set; }

    /// <summary>Le joueur local vient de modifier ce bloc (déjà appliqué chez lui).</summary>
    public abstract void LocalEdit(BlockPos p, Block block);

    public abstract void LocalMove(double x, double y, double z, float yaw);

    /// <summary>Notre posture change (arme bandée, pavois levé) : les autres la verront.</summary>
    public abstract void SetStance(byte stance);

    /// <summary>Les chariots du monde : l'hôte les fait rouler, les invités en reçoivent l'état.</summary>
    public Carts? Carts { get; set; }

    /// <summary>Poser un chariot sur ce rail (l'objet a déjà quitté le sac).</summary>
    public virtual void PlaceCart(BlockPos rail, float yaw) { }
    public virtual void TakeCart(int id) { }
    public virtual void BoardCart(int id) { }
    public virtual void LeaveCart() { }
    public virtual void PushCart(float push) { }

    private int _worn;
    /// <summary>Nos parures changent : les autres les verront. Rien n'est envoyé si rien ne change.</summary>
    public void SetWorn(int worn)
    {
        if (worn == _worn) return;
        _worn = worn;
        SendWorn(worn);
    }
    protected abstract void SendWorn(int worn);

    public abstract void Dispose();

    /// <summary>L'hôte nous remet des objets sortis d'un coffre.</summary>
    public event Action<int, int, int, int>? Received;
    public event Action<BlockPos>? ChestChanged;

    protected void OnReceived(int item, int count, int wear, int enchant) =>
        Received?.Invoke(item, count, wear, enchant);
    protected void OnChest(BlockPos p) => ChestChanged?.Invoke(p);

    /// <summary>Vrai si les changements faits maintenant sont transmis à quelqu'un.</summary>
    public abstract bool Connected { get; }

    protected static byte[] MoveMessage(int id, double x, double y, double z, float yaw, int held, Mounting mounting) =>
        Protocol.Build(Msg.Move, w =>
        {
            w.Write(id); w.Write(x); w.Write(y); w.Write(z); w.Write(yaw); w.Write(held);
            mounting.Write(w);
        });
}
