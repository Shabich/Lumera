using System.Net.Sockets;

namespace Lumera.Core;

/// <summary>Ce qu'on affiche d'un ami : sa direction, et si sa partie est ouverte.</summary>
public static class Friends
{
    private static readonly string[] Arrows = ["↑", "↗", "→", "↘", "↓", "↙", "←", "↖"];

    /// <summary>La flèche vers un point, vue par quelqu'un qui regarde dans la direction <paramref name="yaw"/>.</summary>
    public static string Arrow(double dx, double dz, double yaw)
    {
        // Devant : (-sin, -cos). À droite : (cos, -sin).
        var ahead = -dx * Math.Sin(yaw) - dz * Math.Cos(yaw);
        var right = dx * Math.Cos(yaw) - dz * Math.Sin(yaw);
        var turn = (int)Math.Round(Math.Atan2(right, ahead) / (Math.PI / 4));
        return Arrows[(turn + 8) % 8];
    }

    /// <summary>« adresse » ou « adresse:port ».</summary>
    public static (string Host, int Port) Address(string text)
    {
        text = text.Trim();
        var colon = text.LastIndexOf(':');
        return colon > 0 && text.IndexOf(':') == colon && int.TryParse(text[(colon + 1)..], out var port) && port is > 0 and < 65536
            ? (text[..colon], port)
            : (text, Net.Protocol.DefaultPort);
    }

    /// <summary>Quelqu'un répond-il à cette adresse ? On frappe et on repart, sans rien envoyer.</summary>
    public static async Task<bool> IsOpen(string address, int timeoutMs = 1500)
    {
        var (host, port) = Address(address);
        if (host.Length == 0) return false;
        using var client = new TcpClient();
        using var limit = new CancellationTokenSource(timeoutMs);
        try
        {
            await client.ConnectAsync(host, port, limit.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception e) when (e is SocketException or OperationCanceledException or ArgumentException) { return false; }
    }
}
