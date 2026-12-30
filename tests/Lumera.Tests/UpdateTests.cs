using System.Security.Cryptography;
using System.Text.Json;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class UpdateTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "lumera-maj-" + Guid.NewGuid().ToString("N"));
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly HttpClient _http = new();

    public UpdateTests() => Directory.CreateDirectory(_dir);
    public void Dispose()
    {
        _key.Dispose();
        _http.Dispose();
        Directory.Delete(_dir, recursive: true);
    }

    private string Public => Convert.ToBase64String(_key.ExportSubjectPublicKeyInfo());

    /// <summary>Une fausse page de releases faite de fichiers locaux.</summary>
    private string Feed(string tag, string signedVersion, ECDsa? signer = null)
    {
        var folder = Path.Combine(_dir, tag);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "jeu.zip"), "le jeu " + tag);
        var manifest = UpdateManifest.For(signedVersion, folder).ToBytes();
        File.WriteAllBytes(Path.Combine(folder, Updates.ManifestName), manifest);
        File.WriteAllText(Path.Combine(folder, Updates.SignatureName),
            Convert.ToBase64String((signer ?? _key).SignData(manifest, HashAlgorithmName.SHA256)));
        var assets = Directory.GetFiles(folder)
            .Select(f => new { name = Path.GetFileName(f), browser_download_url = new Uri(f).AbsoluteUri });
        var feed = Path.Combine(_dir, "feed.json");
        File.WriteAllText(feed, JsonSerializer.Serialize(new[] { new { draft = false, tag_name = "v" + tag, assets } }));
        return new Uri(feed).AbsoluteUri;
    }

    [Fact]
    public async Task UneVersionSigneeEtPlusRecenteEstTelechargee()
    {
        var update = await Updates.Find(_http, Feed("0.20.0", "0.20.0"), Public, "0.12.0", "jeu.zip");
        Assert.Equal("0.20.0", update!.Version);
        var file = Path.Combine(_dir, "recu", "jeu.zip");
        await Updates.Download(_http, update, file);
        Assert.Equal("le jeu 0.20.0", File.ReadAllText(file));
        await Assert.ThrowsAsync<InvalidDataException>(() => Updates.Download(_http, update with { Sha256 = "00" }, file));
    }

    [Fact]
    public async Task UnTelechargementCoupeRepritEtMontreSaProgression()
    {
        var content = new byte[300_000];
        Random.Shared.NextBytes(content);
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var ranges = new List<string>();
        // Un serveur qui coupe au milieu la première fois, puis accepte la reprise.
        var server = Task.Run(async () =>
        {
            for (var turn = 0; turn < 2; turn++)
            {
                using var client = await listener.AcceptTcpClientAsync();
                await using var stream = client.GetStream();
                var reader = new StreamReader(stream);
                var from = 0;
                while (await reader.ReadLineAsync() is { Length: > 0 } line)
                    if (line.StartsWith("Range: bytes="))
                    {
                        ranges.Add(line);
                        from = int.Parse(line["Range: bytes=".Length..].TrimEnd('-'));
                    }
                var head = from > 0 ? "206 Partial Content" : "200 OK";
                await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {head}\r\nContent-Length: {content.Length - from}\r\nConnection: close\r\n\r\n"));
                await stream.WriteAsync(content.AsMemory(from, turn == 0 ? 100_000 : content.Length - from));
            }
        });
        var update = new AvailableUpdate("9.9.9", $"http://127.0.0.1:{port}/jeu.zip", Convert.ToHexString(SHA256.HashData(content)));
        var file = Path.Combine(_dir, "coupe", "jeu.zip");
        var seen = new List<(long Done, long Total)>();
        await Updates.Download(_http, update, file, (done, total) => seen.Add((done, total)));
        await server;
        Assert.Equal(content, await File.ReadAllBytesAsync(file));
        Assert.Single(ranges);
        Assert.Equal((content.Length, content.Length), seen[^1]);
    }

    [Fact]
    public async Task LesVersionsDouteusesSontIgnorees()
    {
        using var stranger = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Assert.Null(await Updates.Find(_http, Feed("0.20.0", "0.20.0", stranger), Public, "0.12.0", "jeu.zip"));
        Assert.Null(await Updates.Find(_http, Feed("0.30.0", "0.11.0"), Public, "0.12.0", "jeu.zip"));
        Assert.Null(await Updates.Find(_http, Feed("0.12.0", "0.12.0"), Public, "0.12.0", "jeu.zip"));
        Assert.True(Updates.IsNewer("0.10.0", "0.9.0"));
    }
}

public sealed class InstallerTests
{
    [Fact]
    public void LeScriptRemplaceLeJeuSansGarderLAncien()
    {
        var root = Path.Combine(Path.GetTempPath(), "lumera inst " + Guid.NewGuid().ToString("N"));
        var target = Path.Combine(root, OperatingSystem.IsMacOS() ? "Lumera.app" : "jeu");
        var unpacked = Path.Combine(root, "nouveau", OperatingSystem.IsMacOS() ? "Lumera.app" : "contenu");
        Directory.CreateDirectory(target);
        Directory.CreateDirectory(unpacked);
        File.WriteAllText(Path.Combine(target, "Lumera.x86_64"), "ancien");
        File.WriteAllText(Path.Combine(target, "Lumera.exe"), "ancien");
        File.WriteAllText(Path.Combine(unpacked, "Lumera.x86_64"), "nouveau");
        File.WriteAllText(Path.Combine(target, "ami.txt"), "à garder");

        using var script = Installer.Start(root, int.MaxValue - 7, unpacked, target, relaunch: false);
        Assert.True(script.WaitForExit(30_000));
        Assert.Equal("nouveau", File.ReadAllText(Path.Combine(target, "Lumera.x86_64")));
        // Rien de l'ancienne version ne reste.
        Assert.Empty(Directory.GetFileSystemEntries(root, "*.ancienne", SearchOption.AllDirectories));
        if (!OperatingSystem.IsMacOS()) Assert.True(File.Exists(Path.Combine(target, "ami.txt")));
        // Les restes d'une mise à jour d'avant sont balayés au lancement.
        var left = OperatingSystem.IsMacOS() ? target + ".ancienne" : Path.Combine(target, "Lumera.exe.ancienne");
        if (OperatingSystem.IsMacOS()) Directory.CreateDirectory(left);
        else File.WriteAllText(left, "vieux");
        Installer.Sweep(target);
        Assert.False(Path.Exists(left));
        Assert.True(Directory.Exists(target));
        Directory.Delete(root, recursive: true);
    }
}
