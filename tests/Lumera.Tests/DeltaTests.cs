using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class DeltaTests : IDisposable
{
    private const int Block = 4096;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "lumera-delta-" + Guid.NewGuid().ToString("N"));
    private readonly HttpClient _http = new();
    private readonly HttpListener _server = new();
    private readonly string _url;
    private readonly string _zip;
    private byte[] _published = [];
    private bool _ranges = true;
    private long _sent;

    public DeltaTests()
    {
        Directory.CreateDirectory(_dir);
        _zip = Path.Combine(_dir, "jeu.zip");
        var free = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        free.Start();
        var port = ((IPEndPoint)free.LocalEndpoint).Port;
        free.Stop();
        _url = $"http://127.0.0.1:{port}/jeu.zip";
        _server.Prefixes.Add($"http://127.0.0.1:{port}/");
        _server.Start();
        _ = Serve();
    }

    public void Dispose()
    {
        _server.Close();
        _http.Dispose();
        Directory.Delete(_dir, recursive: true);
    }

    private async Task Serve()
    {
        try
        {
            while (true)
            {
                var context = await _server.GetContextAsync();
                var (from, to) = (0L, _published.Length - 1L);
                if (_ranges && context.Request.Headers["Range"] is { } range)
                {
                    var ends = range["bytes=".Length..].Split('-');
                    from = long.Parse(ends[0]);
                    if (ends[1].Length > 0) to = long.Parse(ends[1]);
                    context.Response.StatusCode = 206;
                    context.Response.Headers["Content-Range"] = $"bytes {from}-{to}/{_published.Length}";
                }
                var count = (int)(to - from + 1);
                context.Response.ContentLength64 = count;
                Interlocked.Add(ref _sent, count);
                try
                {
                    await context.Response.OutputStream.WriteAsync(_published.AsMemory((int)from, count));
                    context.Response.Close();
                }
                catch (Exception e) when (e is HttpListenerException or IOException) { }
            }
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException) { }
    }

    private static byte[] Noise(int seed, int length)
    {
        var bytes = new byte[length];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    private static void Write(string root, string name, byte[] content, bool run = false)
    {
        var path = Path.Combine(root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        if (run && !OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, (UnixFileMode)0x1ED); // 755
    }

    /// <summary>Un jeu installé, et une nouvelle version qui n'en change qu'un peu.</summary>
    private (string Installed, string New, DeltaArchive Delta) Versions()
    {
        var installed = Path.Combine(_dir, "installé");
        var next = Path.Combine(_dir, "nouvelle");
        var big = Noise(1, 40 * Block + 100);
        Write(installed, "moteur", big, run: true);
        Write(installed, "data/pareil.dll", Noise(2, 3 * Block));
        Write(installed, "data/jeu.dll", Noise(3, 2 * Block));
        Write(installed, "disparu", Noise(4, 100));
        big[5 * Block + 7] ^= 1;
        Write(next, "moteur", [.. big, .. Noise(5, 200)], run: true);
        Write(next, "data/pareil.dll", Noise(2, 3 * Block));
        Write(next, "data/jeu.dll", Noise(6, 2 * Block));
        Write(next, "data/vide", []);
        ZipFile.CreateFromDirectory(next, _zip);
        var delta = Delta.Pack(_zip, Block)!;
        _published = File.ReadAllBytes(_zip);
        return (installed, next, delta);
    }

    private static void Same(string expected, string actual)
    {
        string[] List(string root) => Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f)).Order().ToArray();
        Assert.Equal(List(expected), List(actual));
        foreach (var name in List(expected))
        {
            Assert.Equal(File.ReadAllBytes(Path.Combine(expected, name)), File.ReadAllBytes(Path.Combine(actual, name)));
            if (!OperatingSystem.IsWindows())
                Assert.Equal(File.GetUnixFileMode(Path.Combine(expected, name)), File.GetUnixFileMode(Path.Combine(actual, name)));
        }
    }

    [Fact]
    public async Task SeulsLesBlocsChangesSontTelechargesEtLArchiveResteUnZipOrdinaire()
    {
        var (installed, next, delta) = Versions();
        // Les anciens jeux décompressent l'archive entière : elle doit rester lisible.
        var whole = Path.Combine(_dir, "entière");
        ZipFile.ExtractToDirectory(_zip, whole);
        Same(next, whole);

        var staging = Path.Combine(_dir, "prêt");
        Write(staging, "intrus", [1]);
        var seen = new List<(long Done, long Total)>();
        await Delta.Rebuild(_http, _url, delta, installed, staging, "", (done, total) => seen.Add((done, total)));
        Same(next, staging);
        Assert.Equal(seen[^1].Total, seen[^1].Done);
        Assert.Equal(seen[^1].Total, _sent);
        Assert.InRange(_sent, 1, 8 * Block);
    }

    [Fact]
    public async Task AuMoindreDouteOnPrendLArchiveComplete()
    {
        var (installed, next, delta) = Versions();
        var update = new AvailableUpdate("9.9.9", _url, Updates.Sha256(_zip)) { Delta = delta };
        var work = Path.Combine(_dir, "travail");

        // Un bloc abîmé sur le serveur : rien n'est installé.
        var chunk = delta.Files.Single(f => f.Path == "data/jeu.dll").Chunks[0];
        _published[chunk.At + 10] ^= 1;
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Delta.Rebuild(_http, _url, delta, installed, Path.Combine(_dir, "prêt"), ""));
        _published[chunk.At + 10] ^= 1;

        // Un serveur qui ignore les demandes partielles : on prend tout.
        _ranges = false;
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Delta.Rebuild(_http, _url, delta, installed, Path.Combine(_dir, "prêt"), ""));
        if (OperatingSystem.IsMacOS()) return; // l'archive complète attend une vraie application
        string? why = null;
        var ready = await Installer.Prepare(_http, update, installed, work, "jeu.zip", note: n => why = n);
        Assert.NotNull(why);
        Same(next, ready);
    }

    [Theory]
    [InlineData("../dehors")]
    [InlineData("/tmp/dehors")]
    [InlineData("data/../../dehors")]
    [InlineData("data\\..\\dehors")]
    [InlineData("C:/dehors")]
    [InlineData("MOTEUR")]
    public async Task LesCheminsDouteuxSontRefuses(string path)
    {
        var (installed, _, delta) = Versions();
        delta.Files.Add(delta.Files[0] with { Path = path });
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Delta.Rebuild(_http, _url, delta, installed, Path.Combine(_dir, "prêt"), ""));
        Assert.Equal(0, _sent);
    }

    [Fact]
    public void LaListeDesBlocsEstSignee()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var folder = Path.Combine(_dir, "dist");
        Write(folder, "source/moteur", Noise(1, 1000));
        ZipFile.CreateFromDirectory(Path.Combine(folder, "source"), Path.Combine(folder, "jeu.zip"));
        var bytes = UpdateManifest.For("9.9.9", folder, blocks: true).ToBytes();
        var read = UpdateManifest.Read(bytes, Convert.ToBase64String(key.SignData(bytes, HashAlgorithmName.SHA256)),
            Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()))!;
        Assert.Equal(Updates.Sha256(Path.Combine(folder, "jeu.zip")), read.Files["jeu.zip"]);
        Assert.Equal("moteur", Assert.Single(read.Delta!["jeu.zip"].Files).Path);
    }
}
