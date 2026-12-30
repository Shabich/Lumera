using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading.Channels;

namespace Lumera.Core.Net;

/// <summary>
/// Une liaison TCP. La lecture et l'écriture se font en arrière-plan : le jeu n'attend jamais.
/// Chaque attente porte « ConfigureAwait(false) » : sans lui, la suite reviendrait sur le fil qui a ouvert la
/// liaison (celui du jeu, une fois par image ; dans les essais, un fil parfois occupé pendant des secondes).
/// </summary>
public sealed class Connection : ILink
{
    private readonly TcpClient _client;
    private readonly Channel<byte[]> _outgoing = Channel.CreateBounded<byte[]>(4096);
    private readonly ConcurrentQueue<byte[]> _incoming = new();
    private readonly CancellationTokenSource _stop = new();
    private volatile int _maxIncoming;
    private volatile bool _closed;

    public bool Closed => _closed;
    /// <summary>L'adresse de l'autre, pour pouvoir le rappeler.</summary>
    public string RemoteAddress { get; }
    /// <summary>Messages pas encore partis : permet de ne pas noyer une liaison lente.</summary>
    public int Waiting => _outgoing.Reader.Count;
    public void AllowUpTo(int bytes) => _maxIncoming = bytes;

    public Connection(TcpClient client, int maxIncoming)
    {
        _client = client;
        _maxIncoming = maxIncoming;
        client.NoDelay = true;
        var address = (client.Client.RemoteEndPoint as System.Net.IPEndPoint)?.Address;
        RemoteAddress = address is null ? "" : (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
        var stream = client.GetStream();
        _ = ReadLoop(stream);
        _ = WriteLoop(stream);
    }

    public void Send(byte[] message)
    {
        // File pleine : l'autre ne suit plus du tout, on coupe plutôt que d'accumuler.
        if (!_outgoing.Writer.TryWrite(message)) Dispose();
    }

    /// <summary>Message suivant : le type puis le contenu.</summary>
    public bool TryReceive(out byte[] message) => _incoming.TryDequeue(out message!);

    private async Task ReadLoop(NetworkStream stream)
    {
        var header = new byte[4];
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                await stream.ReadExactlyAsync(header, _stop.Token).ConfigureAwait(false);
                var length = BitConverter.ToInt32(header);
                if (length < 1 || length > _maxIncoming) break;
                var body = new byte[length];
                await stream.ReadExactlyAsync(body, _stop.Token).ConfigureAwait(false);
                _incoming.Enqueue(body);
                while (_incoming.Count > 2000 && !_stop.IsCancellationRequested) await Task.Delay(5, _stop.Token).ConfigureAwait(false);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException or SocketException) { }
        _closed = true;
    }

    private async Task WriteLoop(NetworkStream stream)
    {
        try
        {
            await foreach (var message in _outgoing.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(false))
                await stream.WriteAsync(message, _stop.Token).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException or SocketException) { }
        _closed = true;
        _client.Close();
    }

    /// <summary>Envoie ce qui reste (par exemple la raison d'un refus) puis ferme.</summary>
    public void CloseAfterSending()
    {
        _outgoing.Writer.TryComplete();
        _stop.CancelAfter(2000);
    }

    public void Dispose()
    {
        _closed = true;
        _outgoing.Writer.TryComplete();
        _stop.Cancel();
        _client.Close();
    }
}
