using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lumera.Core.Net;

/// <summary>Quelqu'un qui peut tenir la partie : son identité et les chemins pour le joindre.</summary>
/// <param name="Address">Adresse sur le réseau (vide s'il n'est venu que par Internet).</param>
/// <param name="OnlineId">Identifiant du service en ligne (vide s'il n'y est pas connecté).</param>
public sealed record Peer(string Key, string Name, string Address, int Port, string OnlineId)
{
    internal void Write(BinaryWriter w)
    {
        w.Write(Key);
        w.Write(Name);
        w.Write(Address);
        w.Write(Port);
        w.Write(OnlineId);
    }

    internal static Peer Read(BinaryReader r)
    {
        string key = r.ReadString(), name = Protocol.CleanName(r.ReadString()), address = r.ReadString();
        var port = r.ReadInt32();
        var online = r.ReadString();
        if (key.Length > 200 || address.Length > 100 || online.Length > 100 || port is < 0 or > 65535)
            throw new InvalidDataException("Joueur invalide.");
        return new Peer(key, name, address, port, online);
    }
}

/// <summary>
/// La relève, préparée par l'hôte et envoyée à tous : qui prend la suite, dans l'ordre. Tout le monde reçoit
/// la même liste, donc tout le monde désigne le même successeur.
/// </summary>
public sealed record Succession(int Epoch, string WorldId, Peer Host, IReadOnlyList<Peer> Next)
{
    internal void Write(BinaryWriter w)
    {
        w.Write(Epoch);
        w.Write(WorldId);
        Host.Write(w);
        w.Write((byte)Next.Count);
        foreach (var peer in Next) peer.Write(w);
    }

    internal static Succession Read(BinaryReader r)
    {
        var epoch = r.ReadInt32();
        var world = r.ReadString();
        var host = Peer.Read(r);
        var count = r.ReadByte();
        if (epoch < 0 || world.Length > 64 || count > Protocol.MaxPlayers) throw new InvalidDataException("Relève invalide.");
        var next = new List<Peer>(count);
        for (var i = 0; i < count; i++) next.Add(Peer.Read(r));
        return new Succession(epoch, world, host, next);
    }

    /// <summary>Tous ceux de la liste, l'hôte en tête.</summary>
    public IEnumerable<Peer> Everyone => Next.Prepend(Host);
}

/// <summary>Ce qu'une partie ouverte annonce d'elle avant même qu'on se présente.</summary>
public readonly record struct Claim(int Players, int Epoch, string Key, long World)
{
    /// <summary>L'empreinte d'un monde ou d'une identité : on les reconnaît sans les publier.</summary>
    public static long Tag(string worldId) =>
        BitConverter.ToInt64(SHA256.HashData(Encoding.UTF8.GetBytes("lumera:monde:" + worldId)));

    /// <summary>
    /// Deux parties du même monde : laquelle reste ? Celle qui a le plus de joueurs, puis la relève la plus
    /// récente, puis la plus petite clé. Les deux côtés arrivent à la même réponse.
    /// </summary>
    public bool Beats(Claim other) =>
        Players != other.Players ? Players > other.Players
        : Epoch != other.Epoch ? Epoch > other.Epoch
        : string.CompareOrdinal(Key, other.Key) < 0;
}

/// <summary>La dernière relève d'un monde qu'on a hébergé, gardée sur cet ordinateur (jamais publiée).</summary>
public static class SuccessionFile
{
    public static void Save(string path, Succession plan) =>
        WorldStorage.WriteAtomic(path, JsonSerializer.SerializeToUtf8Bytes(plan));

    public static Succession? Load(string path)
    {
        try
        {
            return File.Exists(path) && JsonSerializer.Deserialize<Succession>(File.ReadAllText(path)) is
                { Host: not null, Next: not null, WorldId: not null } plan ? plan : null;
        }
        catch (Exception e) when (e is JsonException or IOException) { return null; }
    }
}
