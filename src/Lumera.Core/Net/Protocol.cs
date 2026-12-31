using System.Text;

namespace Lumera.Core.Net;

/// <summary>Types de messages. Format : 4 octets de longueur, 1 octet de type, puis le contenu.</summary>
public enum Msg : byte
{
    Hello = 1,   // invité → hôte : version, code, nom, heure de son horloge
    Welcome,     // hôte → invité : identifiant, graine, point d'arrivée
    Refuse,      // hôte → invité : raison
    Edit,        // invité → hôte : position, bloc voulu
    Block,       // hôte → invité : position, bloc confirmé, date
    Chunk,       // hôte → invité : chunk modifié complet, compressé
    Move,        // position d'un veilleur
    Joined,
    Left,
    Time,
    Manifest,    // invité → hôte : ses chunks modifiés et leurs dates
    Want,        // hôte → invité : chunks plus récents chez l'invité, à envoyer
    Upload,      // invité → hôte : un de ces chunks
    Common,      // hôte → invité : chunks identiques des deux côtés
    Deposit,     // invité → hôte : range des objets
    Take,        // invité → hôte : demande le contenu d'une case
    Give,        // hôte → invité : voici les objets (pris, ou rendus faute de place)
    Open,        // invité → hôte : montre-moi ce coffre
    Chest,       // hôte → invité : contenu d'un coffre
    Challenge,   // hôte → invité, à l'ouverture : nombre à signer
    Creatures,   // hôte → invité : les animaux proches
    Farm,        // dans les deux sens : les animaux d'élevage connus
    Interact,    // invité → hôte : nourrir ou récolter un animal
    Say,         // hôte → invité : un message à afficher
    Undone,      // hôte → invité : ce geste sur un bloc est refusé
    Chat,        // invité → hôte : un texte ; hôte → invité : numéro, nom et texte
    Fainted,     // invité → hôte : je me suis évanoui
    Struck,      // hôte → invité : un coup a porté sur une créature (recul, ou mort)
    Sign,        // dans les deux sens : le texte d'un panneau
    Tend,        // invité → hôte : de la rosée de croissance à cet endroit
    Shoot,       // invité → hôte : une arme part (arme, direction, puissance, enchantement)
    Shots,       // hôte → invité : les projectiles proches
    Stance,      // dans les deux sens : numéro et posture (rien, arme bandée, pavois levé)
    Waypoint,    // invité → hôte : un repère partagé ; hôte → invités : nom de l'ami et repère
    Flow,        // hôte → invité : comme Block, pour l'eau ou la lave qui coule
    Wear,        // dans les deux sens : numéro et parures portées
    Reach,       // invité → hôte : port et identifiant en ligne où le joindre s'il prend la relève
    Plan,        // hôte → invité : liste de relève et membres du monde
    Goodbye,     // hôte → invité : je pars (liste de relève, et chez qui aller s'il y a lieu)
    Bye,         // invité → hôte : je pars, pas besoin de me chercher
    Overruled,   // hôte → invité : sur ces chunks, modifiés des deux côtés, ma version l'emporte
    Stored,      // hôte → invité : rangement traité (coffre, et ce qui n'a pas tenu)
    Ping,        // hôte → invité : un numéro à renvoyer, pour mesurer la liaison
    Pong,        // invité → hôte : ce numéro
    Drops,       // hôte → invité : tous les objets par terre
    Grab,        // invité → hôte : je ramasse cet objet (numéro, combien tiennent dans mon sac)
    Grabbed,     // hôte → invité : les voici
    Throw,       // invité → hôte : je jette cette pile dans cette direction
    Mined,       // hôte → invité : ton coup de pioche a bien cassé ce bloc (position, bloc, outil)
    Lie,         // invité → hôte : je me couche dans ce lit, ou je me lève ; hôte → invités : numéro, et le lit
    Spill,       // invité → hôte : je suis mort, voici mon sac à poser au sol
    Carts,       // hôte → invité : les chariots posés par les joueurs
    CartAct,     // invité → hôte : poser, reprendre, monter, descendre ou pousser un chariot
    Legends,     // dans les deux sens : ce qu'on sait des légendaires (vaincue, capturée, où elle dort)
    Hit,         // invité → hôte : je frappe ce joueur ; hôte → invité : untel t'a frappé (arme, d'où)
    Swing,       // dans les deux sens : numéro de celui qui donne un coup
}

public static class Protocol
{
    public const int DefaultPort = 24872;
    public const int MaxPlayers = 8;
    public const int MaxMessage = 2 * 1024 * 1024;
    /// <summary>Un invité n'envoie que de petits messages : inutile d'accepter davantage de sa part.</summary>
    public const int MaxFromGuest = 8192;
    public const long MaxClockGapMs = 2 * 60 * 1000;
    public const int ManifestBatch = 4000;
    public const int MaxManifest = 200_000;

    /// <summary>Une date trop loin dans le futur ferait gagner un chunk pour toujours : on la refuse.</summary>
    /// <summary>Sans un seul message pendant ce temps, la liaison est considérée comme perdue.</summary>
    public static readonly TimeSpan Silence = TimeSpan.FromSeconds(45);

    /// <summary>Quand une relève est prête, l'invité n'attend pas si longtemps un hôte muet (il parle toutes les 2 s).</summary>
    public static readonly TimeSpan HostSilence = TimeSpan.FromSeconds(20);

    public static bool PlausibleDate(long modifiedUtcMs) =>
        modifiedUtcMs > 0 && modifiedUtcMs <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 2 * MaxClockGapMs;

    /// <summary>Ce que chacun signe pour prouver qu'il détient sa clé privée.</summary>
    public static byte[] Proof(string role, byte[] nonce) => [.. "lumera:"u8, .. Encoding.UTF8.GetBytes(role), .. nonce];

    public static byte[] ReadExact(this BinaryReader r, int max)
    {
        var length = r.ReadInt32();
        if (length < 0 || length > max) throw new InvalidDataException("Taille invalide.");
        var bytes = r.ReadBytes(length);
        return bytes.Length == length ? bytes : throw new InvalidDataException("Message tronqué.");
    }

    public static void WriteBytes(this BinaryWriter w, byte[] bytes)
    {
        w.Write(bytes.Length);
        w.Write(bytes);
    }

    public static void WriteMembers(this BinaryWriter w, IReadOnlyCollection<Member> members)
    {
        w.Write(members.Count);
        foreach (var m in members)
        {
            w.Write(m.Key);
            w.Write(m.Name);
            w.Write(m.UpdatedUtcMs);
            w.Write(m.Removed);
        }
    }

    public static List<Member> ReadMembers(this BinaryReader r)
    {
        var count = r.ReadInt32();
        if (count < 0 || count > Members.Max) throw new InvalidDataException("Trop de membres.");
        var list = new List<Member>(count);
        for (var i = 0; i < count; i++)
        {
            var key = r.ReadString();
            if (key.Length > 200) throw new InvalidDataException("Clé invalide.");
            list.Add(new Member(key, CleanName(r.ReadString()), r.ReadInt64(), r.ReadBoolean()));
        }
        return list;
    }

    public static void WriteFarm(this BinaryWriter w, IReadOnlyCollection<FarmAnimal> animals)
    {
        w.Write(animals.Count);
        foreach (var a in animals)
        {
            w.Write(a.Id);
            w.Write((byte)a.Species);
            w.Write(a.X);
            w.Write(a.Y);
            w.Write(a.Z);
            w.Write(a.BornMs);
            w.Write(a.FedMs);
            w.Write(a.NextDownMs);
            w.Write(a.NextBreedMs);
            w.Write(a.UpdatedUtcMs);
        }
    }

    public static List<FarmAnimal> ReadFarm(this BinaryReader r)
    {
        var count = r.ReadInt32();
        if (count < 0 || count > Livestock.Max + Livestock.MaxDead) throw new InvalidDataException("Trop d'animaux.");
        var list = new List<FarmAnimal>(count);
        for (var i = 0; i < count; i++)
        {
            var a = new FarmAnimal(r.ReadString(), (Species)r.ReadByte(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(),
                r.ReadInt64(), r.ReadInt64(), r.ReadInt64(), r.ReadInt64(), r.ReadInt64());
            if (!Livestock.IsValid(a)) throw new InvalidDataException("Animal invalide.");
            list.Add(a);
        }
        return list;
    }

    public static void WriteLegends(this BinaryWriter w, IReadOnlyCollection<LegendRecord> legends)
    {
        w.Write(legends.Count);
        foreach (var l in legends)
        {
            w.Write((byte)l.Species);
            w.Write((byte)l.State);
            w.Write(l.X);
            w.Write(l.Y);
            w.Write(l.Z);
            w.Write(l.Yaw);
            w.Write(l.UpdatedUtcMs);
        }
    }

    public static List<LegendRecord> ReadLegends(this BinaryReader r)
    {
        var count = r.ReadInt32();
        if (count is < 0 or > LegendBook.Count) throw new InvalidDataException("Trop de légendaires.");
        var list = new List<LegendRecord>(count);
        for (var i = 0; i < count; i++)
        {
            var record = new LegendRecord((Species)r.ReadByte(), (LegendState)r.ReadByte(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(),
                r.ReadSingle(), r.ReadInt64());
            if (!LegendBook.IsValid(record)) throw new InvalidDataException("Légendaire invalide.");
            list.Add(record);
        }
        return list;
    }

    public static void Write(this BinaryWriter w, Stack s)
    {
        w.Write(s.Item);
        w.Write(s.Count);
        w.Write(s.Wear);
        w.Write(s.Enchant);
    }

    public static Stack ReadStack(this BinaryReader r)
    {
        int item = r.ReadInt32(), amount = r.ReadInt32(), used = r.ReadInt32(), charm = r.ReadInt32();
        return Items.IsKnown(item) && amount > 0 && amount <= Items.Get(item).MaxStack && Enchants.IsValid(item, charm) &&
            Durability.IsValid(item, used, charm)
            ? new Stack(item, amount, used, charm) : throw new InvalidDataException("Objet invalide.");
    }

    public static void WriteOrigin(this BinaryWriter w, ChunkPos? origin)
    {
        w.Write(origin is not null);
        if (origin is not { } o) return;
        w.Write(o.X);
        w.Write(o.Z);
    }

    public static ChunkPos? ReadOrigin(this BinaryReader r) => r.ReadBoolean() ? new ChunkPos(r.ReadInt32(), r.ReadInt32()) : null;

    public static void WriteDrops(this BinaryWriter w, IReadOnlyList<Drop> drops)
    {
        w.Write(drops.Count);
        foreach (var d in drops)
        {
            w.Write(d.Id);
            w.Write(d.Stack);
            w.Write(d.X);
            w.Write(d.Y);
            w.Write(d.Z);
            w.Write((float)d.Age);
            w.Write((float)d.Delay);
            w.WriteOrigin(d.Origin);
        }
    }

    public static List<Drop> ReadDrops(this BinaryReader r)
    {
        var count = r.ReadInt32();
        if (count is < 0 or > DroppedItems.Max) throw new InvalidDataException("Trop d'objets.");
        var list = new List<Drop>(count);
        for (var i = 0; i < count; i++)
        {
            var d = new Drop { Id = r.ReadInt32(), Stack = r.ReadStack(), X = r.ReadDouble(), Y = r.ReadDouble(), Z = r.ReadDouble() };
            (d.Age, d.Delay, d.Origin) = (r.ReadSingle(), r.ReadSingle(), r.ReadOrigin());
            if (!double.IsFinite(d.X + d.Y + d.Z + d.Age + d.Delay)) throw new InvalidDataException("Objet invalide.");
            list.Add(d);
        }
        return list;
    }

    public static void WriteBed(this BinaryWriter w, BlockPos? bed)
    {
        w.Write(bed is not null);
        if (bed is { } at) w.Write(at);
    }

    public static BlockPos? ReadBed(this BinaryReader r) => r.ReadBoolean() ? r.ReadPos() : null;

    public static void WriteCarts(this BinaryWriter w, IReadOnlyList<Cart> carts)
    {
        w.Write(carts.Count);
        foreach (var c in carts)
        {
            w.Write(c.Id);
            w.Write(c.Cell);
            w.Write((byte)c.Way);
            w.Write((float)c.T);
            w.Write((float)c.Speed);
            w.Write(c.Rider);
        }
    }

    public static List<Cart> ReadCarts(this BinaryReader r)
    {
        var count = r.ReadInt32();
        if (count is < 0 or > Lumera.Core.Carts.Max) throw new InvalidDataException("Trop de chariots.");
        var list = new List<Cart>(count);
        for (var i = 0; i < count; i++)
        {
            var id = r.ReadInt32();
            var cart = new Cart { Id = id, Cell = r.ReadPos(), Way = r.ReadByte() & 3, T = r.ReadSingle(), Speed = r.ReadSingle(), Rider = r.ReadInt32() };
            if (!double.IsFinite(cart.T + cart.Speed)) throw new InvalidDataException("Chariot invalide.");
            list.Add(cart);
        }
        return list;
    }

    public static byte[] Build(Msg type, Action<BinaryWriter>? write = null)
    {
        var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write(0);
        w.Write((byte)type);
        write?.Invoke(w);
        w.Flush();
        var data = stream.ToArray();
        BitConverter.TryWriteBytes(data, data.Length - 4);
        return data;
    }

    public static void Write(this BinaryWriter w, BlockPos p)
    {
        w.Write(p.X);
        w.Write(p.Y);
        w.Write(p.Z);
    }

    public static BlockPos ReadPos(this BinaryReader r)
    {
        var p = new BlockPos(r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        if ((uint)p.Y >= WorldConst.Height || !p.Chunk.InRange) throw new InvalidDataException("Position hors du monde.");
        return p;
    }

    public static Block ReadBlock(this BinaryReader r)
    {
        var id = r.ReadUInt16();
        return Blocks.IsKnown(id) ? (Block)id : throw new InvalidDataException("Bloc inconnu.");
    }

    public static string CleanName(string name)
    {
        var clean = new StringBuilder();
        foreach (var c in name)
            if ((char.IsLetterOrDigit(c) || c is ' ' or '-' or '_') && clean.Length < 20)
                clean.Append(c);
        var result = clean.ToString().Trim();
        return result.Length == 0 ? "Veilleur" : result;
    }
}
