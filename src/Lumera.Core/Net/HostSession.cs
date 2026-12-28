using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Lumera.Core.Net;

/// <summary>L'hôte arbitre : il vérifie chaque demande, l'applique à son monde puis la transmet.</summary>
public sealed class HostSession : Session
{
    private sealed class Guest(Connection link)
    {
        public readonly Connection Link = link;
        public Veilleur? Player;
        public readonly HashSet<ChunkPos> Synced = [];
        public DateTime Since = DateTime.UtcNow, Window = DateTime.UtcNow;
        public int Count;
        public bool Gone;
    }

    private const int SyncRadius = 10;
    private const double Reach = 9;

    private readonly World _world;
    private readonly TcpListener _listener;
    private readonly List<Guest> _guests = [];
    private readonly HashSet<ChunkPos> _modified = [];
    private readonly Veilleur _self;
    private int _nextId = 1;
    private DateTime _lastTime;

    public string Code { get; }
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public int GuestCount => _guests.Count(g => g.Player is not null);

    public HostSession(World world, string name, string code, IPAddress address, int port)
    {
        _world = world;
        Code = code;
        _self = new Veilleur { Id = 0, Name = Protocol.CleanName(name) };
        foreach (var pos in world.Storage?.SavedChunks() ?? []) _modified.Add(pos);
        foreach (var pos in world.Loaded)
            if (world.TryGet(pos, out var c) && c.IsModified) _modified.Add(pos);
        _listener = new TcpListener(address, port);
        _listener.Start();
    }

    /// <summary>Code d'invitation sans caractères ambigus.</summary>
    public static string NewCode() =>
        new(RandomNumberGenerator.GetItems<char>("ABCDEFGHJKMNPQRSTUVWXYZ23456789", 8));

    public override void Poll(double timeOfDay)
    {
        while (_listener.Pending())
        {
            var client = _listener.AcceptTcpClient();
            if (_guests.Count >= Protocol.MaxPlayers + 2) client.Close();
            else _guests.Add(new Guest(new Connection(client, Protocol.MaxFromGuest)));
        }

        foreach (var guest in _guests.ToArray())
        {
            for (var i = 0; i < 100 && !guest.Gone && guest.Link.TryReceive(out var message); i++)
            {
                try { Handle(guest, message, timeOfDay); }
                catch (Exception e) when (e is InvalidDataException or EndOfStreamException or IOException) { Drop(guest); }
            }
            var silent = guest.Player is null && DateTime.UtcNow - guest.Since > TimeSpan.FromSeconds(10);
            if (!guest.Gone && (guest.Link.Closed || silent)) Drop(guest);
            if (!guest.Gone && guest.Player is not null) Sync(guest);
        }

        if (DateTime.UtcNow - _lastTime > TimeSpan.FromSeconds(2))
        {
            _lastTime = DateTime.UtcNow;
            Broadcast(Protocol.Build(Msg.Time, w => w.Write(timeOfDay)));
        }
    }

    private void Handle(Guest guest, byte[] message, double timeOfDay)
    {
        // Limite le nombre de demandes par seconde.
        if (DateTime.UtcNow - guest.Window > TimeSpan.FromSeconds(1)) (guest.Window, guest.Count) = (DateTime.UtcNow, 0);
        if (++guest.Count > 200) { Drop(guest); return; }

        using var r = new BinaryReader(new MemoryStream(message));
        var type = (Msg)r.ReadByte();
        if (guest.Player is null)
        {
            if (type != Msg.Hello) Drop(guest);
            else Welcome(guest, r, timeOfDay);
            return;
        }

        switch (type)
        {
            case Msg.Edit:
                Edit(guest, r.ReadPos(), r.ReadBlock());
                break;
            case Msg.Move:
                r.ReadInt32(); // l'identifiant annoncé par l'invité est ignoré
                double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble();
                var yaw = r.ReadSingle();
                const double limit = WorldConst.MaxChunkCoord * 16.0;
                if (!(Math.Abs(x) < limit && Math.Abs(z) < limit && y > -64 && y < 1024 && float.IsFinite(yaw)))
                    throw new InvalidDataException("Position invalide.");
                var p = guest.Player;
                (p.X, p.Y, p.Z, p.Yaw) = (x, y, z, yaw);
                Broadcast(MoveMessage(p.Id, x, y, z, yaw), except: guest);
                break;
            default:
                Drop(guest);
                break;
        }
    }

    private void Welcome(Guest guest, BinaryReader r, double timeOfDay)
    {
        var version = r.ReadString();
        var code = r.ReadString();
        var name = Protocol.CleanName(r.ReadString());
        var clock = r.ReadInt64();

        string? reason = null;
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code.ToUpperInvariant()), Encoding.UTF8.GetBytes(Code)))
            reason = "Code d'invitation incorrect.";
        else if (version != GameInfo.Version)
            reason = $"Versions différentes (hôte {GameInfo.Version}, toi {version}). Mettez le jeu à jour.";
        else if (Math.Abs(clock - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) > Protocol.MaxClockGapMs)
            reason = "Vos horloges diffèrent de plus de 2 minutes. Réglez l'heure automatique sur les deux ordinateurs.";
        else if (GuestCount >= Protocol.MaxPlayers - 1)
            reason = "La partie est complète (8 joueurs).";

        if (reason is not null)
        {
            guest.Link.Send(Protocol.Build(Msg.Refuse, w => w.Write(reason)));
            guest.Link.CloseAfterSending();
            guest.Gone = true;
            _guests.Remove(guest);
            return;
        }

        var player = new Veilleur { Id = _nextId++, Name = name, X = _self.X, Y = _self.Y, Z = _self.Z };
        guest.Link.Send(Protocol.Build(Msg.Welcome, w =>
        {
            w.Write(player.Id);
            w.Write(_world.Seed);
            w.Write(_self.X);
            w.Write(_self.Y);
            w.Write(_self.Z);
            w.Write(timeOfDay);
        }));
        foreach (var other in Others.Values.Append(_self)) guest.Link.Send(JoinedMessage(other));
        Broadcast(JoinedMessage(player));
        guest.Player = player;
        Others[player.Id] = player;
        OnNotice($"{player.Name} a rejoint le rêve.");
    }

    private static byte[] JoinedMessage(Veilleur v) => Protocol.Build(Msg.Joined, w =>
    {
        w.Write(v.Id);
        w.Write(v.Name);
        w.Write(v.X);
        w.Write(v.Y);
        w.Write(v.Z);
    });

    private void Edit(Guest guest, BlockPos p, Block wanted)
    {
        var player = guest.Player!;
        double dx = p.X + 0.5 - player.X, dy = p.Y + 0.5 - (player.Y + PlayerBody.EyeHeight), dz = p.Z + 0.5 - player.Z;
        var allowed = dx * dx + dy * dy + dz * dz <= Reach * Reach &&
                      (wanted == Block.Air || Protocol.CanPlace(wanted));
        var changed = allowed && (wanted == Block.Air ? _world.Break(p) : _world.Place(p, wanted));
        if (changed)
        {
            OnBlock(p);
            Publish(p);
            if (wanted == Block.Air) PublishPlantAbove(p);
        }
        else
        {
            // Refusé : on renvoie à l'invité ce qu'il y a vraiment.
            guest.Link.Send(BlockMessage(p));
        }
    }

    public override void LocalEdit(BlockPos p, Block block)
    {
        Publish(p);
        if (block == Block.Air) PublishPlantAbove(p);
    }

    /// <summary>Casser un bloc emporte la plante posée dessus : il faut l'annoncer aussi.</summary>
    private void PublishPlantAbove(BlockPos p)
    {
        var above = p.Offset(0, 1, 0);
        if (above.Y < WorldConst.Height && _world.GetBlock(above) == Block.Air) Publish(above);
    }

    private byte[] BlockMessage(BlockPos p)
    {
        var block = _world.GetBlock(p);
        _world.TryGet(p.Chunk, out var chunk);
        return Protocol.Build(Msg.Block, w => { w.Write(p); w.Write((ushort)block); w.Write(chunk.ModifiedUtcMs); });
    }

    private void Publish(BlockPos p)
    {
        _modified.Add(p.Chunk);
        var message = BlockMessage(p);
        foreach (var guest in _guests)
        {
            if (guest.Player is null) continue;
            // Proche : le bloc seul. Loin : le chunk sera renvoyé en entier quand il s'approchera.
            if (guest.Synced.Contains(p.Chunk) && Near(guest.Player, p.Chunk)) guest.Link.Send(message);
            else guest.Synced.Remove(p.Chunk);
        }
    }

    private static bool Near(Veilleur v, ChunkPos pos)
    {
        var at = ChunkPos.Of((int)Math.Floor(v.X), (int)Math.Floor(v.Z));
        return Math.Abs(at.X - pos.X) <= SyncRadius && Math.Abs(at.Z - pos.Z) <= SyncRadius;
    }

    /// <summary>Envoie par petits lots les chunks modifiés proches, les plus proches d'abord.</summary>
    private void Sync(Guest guest)
    {
        var v = guest.Player!;
        var at = ChunkPos.Of((int)Math.Floor(v.X), (int)Math.Floor(v.Z));
        var batch = _modified
            .Where(p => !guest.Synced.Contains(p) && Near(v, p))
            .OrderBy(p => (long)(p.X - at.X) * (p.X - at.X) + (long)(p.Z - at.Z) * (p.Z - at.Z))
            .Take(2)
            .ToList();
        foreach (var pos in batch)
        {
            var data = ChunkCodec.Encode(_world.GetOrCreate(pos));
            guest.Link.Send(Protocol.Build(Msg.Chunk, w => w.Write(data)));
            guest.Synced.Add(pos);
        }
    }

    public override void LocalMove(double x, double y, double z, float yaw)
    {
        (_self.X, _self.Y, _self.Z, _self.Yaw) = (x, y, z, yaw);
        Broadcast(MoveMessage(0, x, y, z, yaw));
    }

    private void Broadcast(byte[] message, Guest? except = null)
    {
        foreach (var guest in _guests)
            if (guest != except && guest.Player is not null)
                guest.Link.Send(message);
    }

    private void Drop(Guest guest)
    {
        if (guest.Gone) return;
        guest.Gone = true;
        guest.Link.Dispose();
        _guests.Remove(guest);
        if (guest.Player is not { } player) return;
        Others.Remove(player.Id);
        Broadcast(Protocol.Build(Msg.Left, w => w.Write(player.Id)));
        OnNotice($"{player.Name} a quitté le rêve.");
    }

    public override void Dispose()
    {
        _listener.Stop();
        foreach (var guest in _guests) guest.Link.Dispose();
        _guests.Clear();
        Others.Clear();
    }
}
