using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lumera.Core;

/// <summary>La liste signée des fichiers d'une version.</summary>
public sealed record UpdateManifest(string Version, Dictionary<string, string> Files)
{
    /// <summary>Le détail de chaque archive, pour ne télécharger que ce qui change. Les anciens jeux l'ignorent.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, DeltaArchive>? Delta { get; init; }

    /// <param name="blocks">Réécrit aussi les archives en blocs, et les décrit (voir <see cref="Lumera.Core.Delta"/>).</param>
    public static UpdateManifest For(string version, string folder, bool blocks = false)
    {
        var zips = Directory.GetFiles(folder, "*.zip");
        var delta = new Dictionary<string, DeltaArchive>();
        if (blocks)
            foreach (var zip in zips)
                if (Lumera.Core.Delta.Pack(zip) is { } packed) delta[Path.GetFileName(zip)] = packed;
        // Les empreintes se prennent après la réécriture.
        return new(version, zips.ToDictionary(f => Path.GetFileName(f)!, Updates.Sha256))
        {
            Delta = delta.Count > 0 ? delta : null,
        };
    }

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

public sealed record AvailableUpdate(string Version, string Url, string Sha256)
{
    public DeltaArchive? Delta { get; init; }
}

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

    internal static bool Trusted(Uri url) => url.Scheme == Uri.UriSchemeHttps || url.IsLoopback;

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
            best = new AvailableUpdate(tag, assetUrl, hash) { Delta = manifest.Delta?.GetValueOrDefault(asset) };
        }
        return best;
    }

    /// <summary>
    /// Télécharge et vérifie l'archive. Elle n'est gardée que si elle correspond à la signature.
    /// Le fichier s'écrit au fur et à mesure : après une coupure, on reprend là où l'on en était.
    /// </summary>
    public static async Task Download(HttpClient http, AvailableUpdate update, string file,
        Action<long, long>? progress = null, CancellationToken stop = default, TimeSpan? stall = null, int tries = 5)
    {
        var uri = new Uri(update.Url);
        if (!Trusted(uri)) throw new InvalidDataException("Adresse de mise à jour refusée.");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        // Le morceau porte l'empreinte attendue : on ne recolle jamais deux versions différentes.
        var part = $"{file}.{update.Sha256[..Math.Min(12, update.Sha256.Length)]}.part";
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (uri.IsFile) File.Copy(uri.LocalPath, part, overwrite: true);
                else await Fetch(http, uri, part, progress, stall ?? TimeSpan.FromSeconds(60), stop);
                break;
            }
            catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException && !stop.IsCancellationRequested)
            {
                if (attempt >= tries) throw new IOException("La connexion a été coupée trop de fois. Réessaie : le téléchargement reprendra où il en est.", e);
                await Task.Delay(TimeSpan.FromSeconds(attempt), stop);
            }
        }
        if (!Sha256(part).Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(part);
            throw new InvalidDataException("Le fichier téléchargé ne correspond pas à la signature.");
        }
        File.Move(part, file, overwrite: true);
    }

    private static async Task Fetch(HttpClient http, Uri uri, string part, Action<long, long>? progress, TimeSpan stall,
        CancellationToken stop)
    {
        var have = File.Exists(part) ? new FileInfo(part).Length : 0;
        // Pas de limite sur la durée totale, seulement sur les silences.
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(stop);
        silence.CancelAfter(stall);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (have > 0) request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(have, null);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, silence.Token);
        // Le morceau est déjà complet (ou trop long) : la vérification tranchera.
        if (response.StatusCode == System.Net.HttpStatusCode.RequestedRangeNotSatisfiable) return;
        response.EnsureSuccessStatusCode();
        // Le serveur a ignoré la reprise : on repart du début.
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent) have = 0;
        var total = response.Content.Headers.ContentLength is { } rest ? have + rest : 0;
        await using var source = await response.Content.ReadAsStreamAsync(silence.Token);
        await using var target = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write);
        var buffer = new byte[81920];
        while (true)
        {
            silence.CancelAfter(stall);
            var read = await source.ReadAsync(buffer, silence.Token);
            if (read == 0) break;
            await target.WriteAsync(buffer.AsMemory(0, read), silence.Token);
            have += read;
            progress?.Invoke(have, total);
        }
        if (total > 0 && have < total) throw new IOException("Téléchargement interrompu.");
    }
}
