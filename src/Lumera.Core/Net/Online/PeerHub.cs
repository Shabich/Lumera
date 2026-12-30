using System.Security.Cryptography;

namespace Lumera.Core.Net;

/// <summary>
/// Transforme les petits paquets d'un <see cref="IPeerNet"/> en liaisons <see cref="ILink"/> : découpe les grands
/// messages, les recolle à l'arrivée, et distingue chaque connexion par un numéro (un ami qui revient repart de
/// zéro). Chaque paquet : 1 octet de sorte, 4 octets de numéro de connexion, puis les données.
/// </summary>
public sealed class PeerHub : ILinkSource
{
    internal const byte Open = 0, Data = 1, Close = 2;
    internal const int Header = 5;
    /// <summary>Temps laissé à un inconnu pour apparaître dans le salon.</summary>
    private static readonly TimeSpan AdmitDelay = TimeSpan.FromSeconds(15);

    private readonly IPeerNet _net;
    private readonly Func<string, bool>? _admit;
    private readonly int _maxIncoming;
    private readonly Action? _closed;
    private readonly Dictionary<string, PeerLink> _links = [];
    private readonly List<(PeerLink Link, DateTime Since)> _arriving = [];
    private bool _disposed, _pumping;

    /// <summary>Côté hôte : <paramref name="admit"/> dit qui a le droit d'entrer.</summary>
    public PeerHub(IPeerNet net, Func<string, bool> admit, int maxIncoming) : this(net, maxIncoming, null) => _admit = admit;

    private PeerHub(IPeerNet net, int maxIncoming, Action? closed)
    {
        (_net, _maxIncoming, _closed) = (net, maxIncoming, closed);
        net.PeerLost += Lost;
    }

    /// <summary>Côté invité : la liaison vers l'hôte. <paramref name="closed"/> est appelé quand on la ferme.</summary>
    public static ILink Connect(IPeerNet net, string host, int maxIncoming, Action? closed = null)
    {
        var hub = new PeerHub(net, maxIncoming, closed);
        var link = new PeerLink(hub, host, BitConverter.ToInt32(RandomNumberGenerator.GetBytes(4)), maxIncoming, ownsHub: true);
        hub._links[host] = link;
        link.Queue(Open, [], endOfMessage: false);
        link.Flush();
        return link;
    }

    internal IPeerNet Net => _net;

    public bool TryAccept(out ILink link)
    {
        Pump();
        for (var i = 0; i < _arriving.Count; i++)
        {
            var (arriving, since) = _arriving[i];
            if (!arriving.Closed && _admit!(arriving.Peer))
            {
                _arriving.RemoveAt(i);
                link = arriving;
                return true;
            }
            if (arriving.Closed || DateTime.UtcNow - since > AdmitDelay)
            {
                _arriving.RemoveAt(i--);
                arriving.Dispose();
            }
        }
        link = null!;
        return false;
    }

    /// <summary>Range les paquets arrivés et envoie ceux qui attendent.</summary>
    internal void Pump()
    {
        if (_disposed || _pumping) return;
        _pumping = true;
        try
        {
            for (var i = 0; i < 2000 && _net.TryReceive(out var peer, out var packet); i++) Receive(peer, packet);
            foreach (var link in _links.Values.ToArray()) link.Flush();
        }
        finally { _pumping = false; }
    }

    private void Receive(string peer, byte[] packet)
    {
        if (packet.Length < Header) return;
        var kind = packet[0];
        var session = BitConverter.ToInt32(packet, 1);
        _links.TryGetValue(peer, out var link);
        if (kind == Open && _admit is not null && link?.Session != session)
        {
            link?.Lose();
            if (_arriving.Count >= Protocol.MaxPlayers * 2) return;
            link = new PeerLink(this, peer, session, _maxIncoming, ownsHub: false);
            _links[peer] = link;
            _arriving.Add((link, DateTime.UtcNow));
        }
        else if (link is null || link.Session != session) return;
        else if (kind == Data) link.Feed(packet.AsSpan(Header));
        else if (kind == Close) link.Lose();
    }

    private void Lost(string peer)
    {
        if (_links.TryGetValue(peer, out var link)) link.Lose();
    }

    internal void Forget(PeerLink link)
    {
        if (_links.TryGetValue(link.Peer, out var current) && current == link) _links.Remove(link.Peer);
    }

    internal void Finished()
    {
        Dispose();
        _closed?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed) return;
        foreach (var link in _links.Values.ToArray()) link.Dispose();
        _links.Clear();
        _arriving.Clear();
        _net.PeerLost -= Lost;
        _disposed = true;
    }
}

internal sealed class PeerLink(PeerHub hub, string peer, int session, int maxIncoming, bool ownsHub) : ILink
{
    private const int MaxQueued = 40_000, MaxBuffered = 32 * 1024 * 1024;

    private readonly Queue<(byte[] Packet, bool End)> _outgoing = new();
    private byte[] _buffer = new byte[4096];
    private int _start, _end, _waiting;
    private int _max = maxIncoming;
    private bool _lost, _closing, _disposed;

    public string Peer => peer;
    public int Session => session;
    /// <summary>Plus rien n'arrivera. Les messages déjà reçus restent lisibles.</summary>
    public bool Closed => _lost || _disposed;
    public int Waiting => _waiting;
    public void AllowUpTo(int bytes) => _max = bytes;

    public void Send(byte[] message)
    {
        if (Closed || _closing) return;
        var room = hub.Net.MaxPacket - PeerHub.Header;
        // File pleine : l'autre ne suit plus du tout, on coupe plutôt que d'accumuler.
        if (_outgoing.Count + message.Length / room + 1 > MaxQueued)
        {
            Dispose();
            return;
        }
        for (var i = 0; i < message.Length; i += room)
        {
            var end = i + room >= message.Length;
            Queue(PeerHub.Data, message.AsSpan(i, Math.Min(room, message.Length - i)), end);
        }
        Flush();
    }

    internal void Queue(byte kind, ReadOnlySpan<byte> data, bool endOfMessage)
    {
        var packet = new byte[PeerHub.Header + data.Length];
        packet[0] = kind;
        BitConverter.TryWriteBytes(packet.AsSpan(1), session);
        data.CopyTo(packet.AsSpan(PeerHub.Header));
        _outgoing.Enqueue((packet, endOfMessage));
        if (endOfMessage) _waiting++;
    }

    internal void Flush()
    {
        while (!_disposed && _outgoing.TryPeek(out var next) && hub.Net.Send(peer, next.Packet))
        {
            _outgoing.Dequeue();
            if (next.End) _waiting--;
        }
        if (_closing && _outgoing.Count == 0) Dispose();
    }

    internal void Feed(ReadOnlySpan<byte> data)
    {
        if (Closed) return;
        var used = _end - _start;
        if (used + data.Length > MaxBuffered)
        {
            Lose();
            return;
        }
        if (_end + data.Length > _buffer.Length)
        {
            var target = used + data.Length > _buffer.Length / 2 ? new byte[Math.Max(_buffer.Length * 2, used + data.Length)] : _buffer;
            Array.Copy(_buffer, _start, target, 0, used);
            (_buffer, _start, _end) = (target, 0, used);
        }
        data.CopyTo(_buffer.AsSpan(_end));
        _end += data.Length;
    }

    public bool TryReceive(out byte[] message)
    {
        hub.Pump();
        message = null!;
        if (_disposed || _end - _start < 4) return false;
        var length = BitConverter.ToInt32(_buffer, _start);
        if (length < 1 || length > _max)
        {
            _start = _end = 0;
            Lose();
            return false;
        }
        if (_end - _start - 4 < length) return false;
        message = _buffer.AsSpan(_start + 4, length).ToArray();
        _start += 4 + length;
        return true;
    }

    internal void Lose() => _lost = true;

    public void CloseAfterSending()
    {
        if (_disposed) return;
        Queue(PeerHub.Close, [], endOfMessage: false);
        _closing = true;
        Flush();
    }

    public void Dispose()
    {
        if (_disposed) return;
        // On prévient l'autre, sans attendre : s'il est déjà parti, tant pis.
        if (!_lost && !_closing)
        {
            var bye = new byte[PeerHub.Header];
            bye[0] = PeerHub.Close;
            BitConverter.TryWriteBytes(bye.AsSpan(1), session);
            hub.Net.Send(peer, bye);
        }
        _disposed = true;
        _outgoing.Clear();
        _waiting = 0;
        hub.Forget(this);
        if (ownsHub) hub.Finished();
    }
}
