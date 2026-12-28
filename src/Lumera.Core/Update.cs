using System.Security.Cryptography;
using System.Text.Json;

namespace Lumera.Core;

/// <summary>La liste signée des fichiers d'une version.</summary>
public sealed record UpdateManifest(string Version, Dictionary<string, string> Files)
{
    public static UpdateManifest For(string version, string folder) => new(version,
        Directory.GetFiles(folder, "*.zip").ToDictionary(f => Path.GetFileName(f)!, Updates.Sha256));

    public byte[] ToBytes() => JsonSerializer.SerializeToUtf8Bytes(this);

    /// <summary>Null si la signature n'est pas la bonne ou le contenu illisible.</summary>
    public static UpdateManifest? Read(byte[] data, string signature, string publicKey)
    {
        try
        {
            if (!Identity.Verify(publicKey, data, Convert.FromBase64String(signature.Trim()))) return null;
            var m = JsonSerializer.Deserialize<UpdateManifest>(data);
            return m is { Version: not null, Files: not null } ? m : null;
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            return null;
        }
    }
}

public sealed record AvailableUpdate(string Version, string Url, string Sha256);

public static class Updates
{
    /// <summary>Clé publique de l'auteur : seules ses versions sont installées.</summary>
    public const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE+U7JYcEWPGfhadi7miYBh49RjMAWf9eLPdkVz+p3GNHCN47X1Aw9cSSMip1m/pxf6KgiJYs1PuM9wR1fJ3UWsg==";
    public const string Feed = "https://api.github.com/repos/Shabich/Lumera/releases?per_page=10";
    public const string ManifestName = "lumera-update.json", SignatureName = "lumera-update.sig";

    public static string AssetName => OperatingSystem.IsMacOS() ? "Lumera-macOS.zip"
        : OperatingSystem.IsWindows() ? "Lumera-Windows.zip" : "Lumera-Linux.zip";

    public static bool IsNewer(string candidate, string current) =>
        Version.TryParse(candidate, out var a) && Version.TryParse(current, out var b) && a > b;

    public static string Sha256(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static bool Trusted(Uri url) => url.Scheme == Uri.UriSchemeHttps || url.IsLoopback;

    private static async Task<byte[]> Get(HttpClient http, string url)
    {
        var uri = new Uri(url);
        if (!Trusted(uri)) throw new InvalidDataException("Adresse de mise à jour refusée.");
        return uri.IsFile ? await File.ReadAllBytesAsync(uri.LocalPath) : await http.GetByteArrayAsync(uri);
    }

    /// <summary>La version signée la plus récente, plus récente que celle-ci ; null sinon.</summary>
    public static async Task<AvailableUpdate?> Find(HttpClient http, string feed, string publicKey, string current, string asset)
    {
        using var releases = JsonDocument.Parse(await Get(http, feed));
        AvailableUpdate? best = null;
        foreach (var release in releases.RootElement.EnumerateArray())
        {
            if (release.GetProperty("draft").GetBoolean()) continue;
            var links = release.GetProperty("assets").EnumerateArray().ToDictionary(
                a => a.GetProperty("name").GetString()!, a => a.GetProperty("browser_download_url").GetString()!);
            var tag = release.GetProperty("tag_name").GetString()!.TrimStart('v');
            if (!IsNewer(tag, best?.Version ?? current)) continue;
            if (!links.TryGetValue(ManifestName, out var manifestUrl) || !links.TryGetValue(SignatureName, out var signatureUrl) ||
                !links.TryGetValue(asset, out var assetUrl))
                continue;
            var manifest = UpdateManifest.Read(await Get(http, manifestUrl),
                System.Text.Encoding.ASCII.GetString(await Get(http, signatureUrl)), publicKey);
            // La version signée doit être celle annoncée : une ancienne ne peut pas se faire passer pour neuve.
            if (manifest is null || manifest.Version != tag || !manifest.Files.TryGetValue(asset, out var hash)) continue;
            best = new AvailableUpdate(tag, assetUrl, hash);
        }
        return best;
    }

    /// <summary>Télécharge et vérifie l'archive. Elle n'est gardée que si elle correspond à la signature.</summary>
    public static async Task Download(HttpClient http, AvailableUpdate update, string file)
    {
        var data = await Get(http, update.Url);
        if (!Convert.ToHexString(SHA256.HashData(data)).Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Le fichier téléchargé ne correspond pas à la signature.");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllBytesAsync(file, data);
    }
}
