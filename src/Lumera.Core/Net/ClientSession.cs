using System.Net.Sockets;

namespace Lumera.Core.Net;

public sealed record Welcome(long Seed, double X, double Y, double Z, double Time);

/// <summary>Côté invité. Le monde n'existe qu'après le message de bienvenue (il faut la graine).</summary>
public sealed class ClientSession : Session
{
    private readonly Connection _link;
    private int _id;
    private World? _world;

    public Welcome? Welcome { get; private set; }
    /// <summary>Raison de la fin de la partie, ou null tant qu'elle continue.</summary>
    public string? Ended { get; private set; }
    /// <summary>Dernière heure du jour annoncée par l'hôte.</summary>
    public double? HostTime { get; set; }

    private ClientSession(Connection link) => _link = link;

    public static async Task<ClientSession> ConnectAsync(string host, int port, string code, string name)
    {
        var client = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await client.ConnectAsync(host, port, timeout.Token);
        }
        catch
        {
            client.Dispose();
            throw;
        }
        var session = new ClientSession(new Connection(client, Protocol.MaxMessage));
        session._link.Send(Protocol.Build(Msg.Hello, w =>
        {
            w.Write(GameInfo.Version);
            w.Write(code.Trim());
            w.Write(Protocol.CleanName(name));
            w.Write(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }));
        return session;
    }

    public void Attach(World world) => _world = world;

    public override void Poll(double timeOfDay)
    {
        if (Ended is not null) return;
        // Tant que le monde n'est pas créé, on s'arrête après la bienvenue : la suite attend dans la file.
        for (var i = 0; i < 200 && (Welcome is null || _world is not null) && _link.TryReceive(out var message); i++)
        {
            try { Handle(message); }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or IOException)
            {
                End("Données invalides reçues de l'hôte.");
            }
            if (Ended is not null) return;
        }
        if (_link.Closed && (Welcome is null || _world is not null)) End("La liaison avec l'hôte est coupée.");
    }

    private void Handle(byte[] message)
    {
        using var r = new BinaryReader(new MemoryStream(message));
        var type = (Msg)r.ReadByte();
        if (type == Msg.Refuse) { End(r.ReadString()); return; }
        if (type == Msg.Welcome)
        {
            _id = r.ReadInt32();
            Welcome = new Welcome(r.ReadInt64(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble());
            return;
        }
        if (_world is null) return;

        switch (type)
        {
            case Msg.Block:
                var p = r.ReadPos();
                var block = r.ReadBlock();
                if (_world.ApplyRemote(p, block, r.ReadInt64())) OnBlock(p);
                break;
            case Msg.Chunk:
                var chunk = ChunkCodec.Decode(r.ReadBytes(message.Length - 1));
                _world.Replace(chunk);
                OnChunk(chunk.Pos);
                break;
            case Msg.Joined:
                var joined = new Veilleur { Id = r.ReadInt32(), Name = Protocol.CleanName(r.ReadString()) };
                (joined.X, joined.Y, joined.Z) = (r.ReadDouble(), r.ReadDouble(), r.ReadDouble());
                if (joined.Id != _id && Others.Count < Protocol.MaxPlayers) Others[joined.Id] = joined;
                break;
            case Msg.Left:
                Others.Remove(r.ReadInt32());
                break;
            case Msg.Move:
                if (Others.TryGetValue(r.ReadInt32(), out var v))
                    (v.X, v.Y, v.Z, v.Yaw) = (r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadSingle());
                break;
            case Msg.Time:
                var time = r.ReadDouble();
                if (double.IsFinite(time)) HostTime = Math.Abs(time % 1);
                break;
        }
    }

    public override void LocalEdit(BlockPos p, Block block) =>
        _link.Send(Protocol.Build(Msg.Edit, w => { w.Write(p); w.Write((ushort)block); }));

    public override void LocalMove(double x, double y, double z, float yaw) =>
        _link.Send(MoveMessage(_id, x, y, z, yaw));

    private void End(string reason)
    {
        Ended ??= reason;
        _link.Dispose();
    }

    public override void Dispose() => _link.Dispose();
}
