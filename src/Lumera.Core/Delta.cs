using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace Lumera.Core;

/// <summary>Un bloc d'un fichier : où le trouver (compressé) dans l'archive, et l'empreinte de son contenu.</summary>
public sealed record DeltaChunk(long At, int Length, string Sha256);

public sealed record DeltaFile(string Path, int Mode, long Size, string Sha256, List<DeltaChunk> Chunks);

/// <summary>Tout le contenu d'une archive, bloc par bloc. Fait partie de la liste signée.</summary>
public sealed record DeltaArchive(int Block, List<DeltaFile> Files);

/// <summary>
/// Mise à jour « par différences ». L'archive publiée reste un zip ordinaire, mais chaque fichier y est
/// compressé par blocs indépendants : on ne demande au serveur que les blocs qu'on n'a pas déjà.
/// </summary>
public static class Delta
{
    public const int BlockSize = 256 * 1024;
    /// <summary>Un bloc « final » vide : il termine un flux deflate.</summary>
    private static readonly byte[] End = [3, 0];

    // ----- Du côté de l'auteur -----

    /// <summary>
    /// Réécrit l'archive (même contenu, mêmes droits) en blocs indépendants et renvoie leur liste.
    /// Null, sans rien changer, si elle contient autre chose que des fichiers et des dossiers.
    /// </summary>
    public static DeltaArchive? Pack(string zip, int block = BlockSize)
    {
        var rebuilt = zip + ".blocs";
        var files = new List<DeltaFile>();
        using (var source = ZipFile.OpenRead(zip))
        {
            // 0xA000 : un lien symbolique. On ne sait pas le reconstruire, donc pas de différences.
            if (source.Entries.Any(e => ((e.ExternalAttributes >> 16) & 0xF000) is not (0 or 0x8000 or 0x4000))) return null;
            using var target = new BinaryWriter(File.Create(rebuilt));
            using var directory = new MemoryStream();
            var central = new BinaryWriter(directory);
            foreach (var entry in source.Entries)
            {
                var content = new byte[entry.Length];
                using (var stream = entry.Open()) stream.ReadExactly(content);
                var folder = entry.FullName.EndsWith('/');
                var parts = new byte[(content.Length + block - 1) / block][];
                Parallel.For(0, parts.Length, i => parts[i] = Segment(content, i * block, Math.Min(block, content.Length - i * block)));
                var packed = folder ? 0 : parts.Sum(p => p.Length) + End.Length;

                var name = Encoding.UTF8.GetBytes(entry.FullName);
                var time = entry.LastWriteTime;
                var dosTime = (ushort)(time.Hour << 11 | time.Minute << 5 | time.Second / 2);
                var dosDate = (ushort)(Math.Max(0, time.Year - 1980) << 9 | time.Month << 5 | time.Day);
                var header = checked((uint)target.BaseStream.Position);

                // Les champs communs à l'en-tête du fichier et à sa ligne dans le sommaire.
                void Common(BinaryWriter w)
                {
                    w.Write((ushort)20);
                    w.Write((ushort)0x800);
                    w.Write((ushort)(folder ? 0 : 8));
                    w.Write(dosTime);
                    w.Write(dosDate);
                    w.Write(entry.Crc32);
                    w.Write((uint)packed);
                    w.Write((uint)content.Length);
                    w.Write((ushort)name.Length);
                    w.Write((ushort)0);
                }

                target.Write(0x04034b50u);
                Common(target);
                target.Write(name);
                var chunks = new List<DeltaChunk>();
                for (var i = 0; i < parts.Length; i++)
                {
                    var slice = content.AsSpan(i * block, Math.Min(block, content.Length - i * block));
                    chunks.Add(new DeltaChunk(target.BaseStream.Position, parts[i].Length, Convert.ToHexString(SHA256.HashData(slice))));
                    target.Write(parts[i]);
                }
                if (!folder) target.Write(End);

                central.Write(0x02014b50u);
                central.Write((ushort)0x031E); // fait sous Unix : les droits sont à lire
                Common(central);
                central.Write((ushort)0);
                central.Write((ushort)0);
                central.Write((ushort)0);
                central.Write(entry.ExternalAttributes);
                central.Write(header);
                central.Write(name);

                if (folder) continue;
                var mode = (entry.ExternalAttributes >> 16) & 0x1FF;
                files.Add(new DeltaFile(entry.FullName, mode == 0 ? 0x1A4 /* 644 */ : mode, content.Length,
                    Convert.ToHexString(SHA256.HashData(content)), chunks));
            }
            var at = checked((uint)target.BaseStream.Position);
            target.Write(directory.ToArray());
            target.Write(0x06054b50u);
            target.Write(0u);
            target.Write((ushort)source.Entries.Count);
            target.Write((ushort)source.Entries.Count);
            target.Write((uint)directory.Length);
            target.Write(at);
            target.Write((ushort)0);
        }
        File.Move(rebuilt, zip, overwrite: true);
        return new DeltaArchive(block, files);
    }

    private static byte[] Segment(byte[] content, int from, int count)
    {
        using var output = new MemoryStream();
        using var deflate = new DeflateStream(output, CompressionLevel.SmallestSize, leaveOpen: true);
        deflate.Write(content, from, count);
        // Après Flush, ce qui est sorti tombe sur un octet entier et ne dépend d'aucun autre bloc.
        deflate.Flush();
        return output.ToArray();
    }

    // ----- Du côté du joueur -----

    /// <summary>
    /// Reconstruit la nouvelle version dans <paramref name="staging"/> (effacé d'abord) à partir du jeu installé
    /// et des seuls blocs manquants. Chaque fichier est vérifié avec la liste signée ; au moindre doute, une
    /// exception : l'appelant télécharge alors l'archive complète.
    /// </summary>
    /// <param name="installed">Le jeu en place (l'application sur Mac, son dossier ailleurs).</param>
    /// <param name="prefix">Ce que les chemins de l'archive ont devant ceux du jeu (« Lumera.app/ » ou rien).</param>
    public static async Task Rebuild(HttpClient http, string url, DeltaArchive archive, string installed, string staging,
        string prefix, Action<long, long>? progress = null, CancellationToken stop = default, TimeSpan? stall = null,
        int tries = 3)
    {
        var uri = new Uri(url);
        if (uri.IsFile || !Updates.Trusted(uri)) throw new InvalidDataException("Adresse sans téléchargement partiel.");
        Check(archive, prefix);
        var block = archive.Block;

        // Ce qu'on a déjà : les blocs des fichiers installés, retrouvés par leur empreinte.
        var local = new Dictionary<string, (string File, long At, int Length)>(StringComparer.OrdinalIgnoreCase);
        var buffer = new byte[block];
        foreach (var file in archive.Files)
        {
            stop.ThrowIfCancellationRequested();
            var path = Path.Combine(installed, file.Path[prefix.Length..]);
            if (!File.Exists(path)) continue;
            await using var stream = File.OpenRead(path);
            long at = 0;
            while (true)
            {
                var read = await stream.ReadAtLeastAsync(buffer, block, throwOnEndOfStream: false, stop);
                if (read == 0) break;
                local.TryAdd(Convert.ToHexString(SHA256.HashData(buffer.AsSpan(0, read))), (path, at, read));
                at += read;
            }
        }

        var missing = archive.Files.SelectMany(f => f.Chunks).Where(c => !local.ContainsKey(c.Sha256))
            .DistinctBy(c => c.Sha256, StringComparer.OrdinalIgnoreCase).OrderBy(c => c.At).ToList();
        // Les blocs voisins (ou presque) sont demandés d'un seul coup.
        var runs = new List<(long From, long To, List<DeltaChunk> Chunks)>();
        foreach (var chunk in missing)
        {
            if (runs.Count > 0 && chunk.At - runs[^1].To is >= 0 and <= 16 * 1024)
            {
                runs[^1].Chunks.Add(chunk);
                runs[^1] = (runs[^1].From, chunk.At + chunk.Length, runs[^1].Chunks);
            }
            else runs.Add((chunk.At, chunk.At + chunk.Length, [chunk]));
        }
        var total = runs.Sum(r => r.To - r.From);
        if (total > 0.8 * archive.Files.Sum(f => f.Chunks.Sum(c => (long)c.Length)))
            throw new InvalidDataException("Presque tout a changé : autant prendre l'archive entière.");

        var fetched = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        long done = 0;
        foreach (var run in runs)
        {
            var bytes = await Range(http, uri, run.From, (int)(run.To - run.From), stall ?? TimeSpan.FromSeconds(60), tries,
                got => progress?.Invoke(done + got, total), stop);
            done += bytes.Length;
            foreach (var chunk in run.Chunks)
                fetched[chunk.Sha256] = bytes.AsSpan((int)(chunk.At - run.From), chunk.Length).ToArray();
        }

        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        Directory.CreateDirectory(staging);
        foreach (var file in archive.Files)
        {
            stop.ThrowIfCancellationRequested();
            var path = Path.Combine(staging, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var whole = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            {
                var left = file.Size;
                foreach (var chunk in file.Chunks)
                {
                    var length = (int)Math.Min(block, left);
                    if (local.TryGetValue(chunk.Sha256, out var have))
                    {
                        if (have.Length != length) throw new InvalidDataException("Bloc de mauvaise taille.");
                        await using var source = File.OpenRead(have.File);
                        source.Position = have.At;
                        await source.ReadExactlyAsync(buffer.AsMemory(0, length), stop);
                    }
                    else Inflate(fetched[chunk.Sha256], buffer.AsSpan(0, length));
                    if (!Convert.ToHexString(SHA256.HashData(buffer.AsSpan(0, length))).Equals(chunk.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Un bloc ne correspond pas à la signature.");
                    whole.AppendData(buffer, 0, length);
                    await target.WriteAsync(buffer.AsMemory(0, length), stop);
                    left -= length;
                }
            }
            if (!Convert.ToHexString(whole.GetHashAndReset()).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Un fichier ne correspond pas à la signature.");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, (UnixFileMode)(file.Mode & 0x1FF) | UnixFileMode.UserRead);
        }
    }

    /// <summary>La liste est signée, mais on ne fait quand même confiance à aucun chemin ni à aucune taille.</summary>
    private static void Check(DeltaArchive archive, string prefix)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var block = archive.Block;
        if (block is < 1024 or > 4 * 1024 * 1024 || archive.Files is not { Count: > 0 })
            throw new InvalidDataException("Liste de fichiers illisible.");
        long all = 0;
        foreach (var file in archive.Files)
        {
            if (file is not { Path: not null, Sha256: not null, Chunks: not null } ||
                !file.Path.StartsWith(prefix, StringComparison.Ordinal) || file.Path.IndexOfAny(['\\', ':', '\0']) >= 0 ||
                file.Path.Split('/').Any(part => part is "" or "." or "..") || !seen.Add(file.Path))
                throw new InvalidDataException("Chemin refusé dans la liste de fichiers.");
            all += file.Size;
            if (file.Size < 0 || all > 2L * 1024 * 1024 * 1024 || file.Chunks.Count != (file.Size + block - 1) / block ||
                file.Chunks.Any(c => c is not { Sha256: not null, At: >= 0, Length: > 0 } || c.Length > 2 * block))
                throw new InvalidDataException("Taille refusée dans la liste de fichiers.");
        }
    }

    private static void Inflate(byte[] segment, Span<byte> into)
    {
        using var stream = new DeflateStream(new MemoryStream([.. segment, .. End]), CompressionMode.Decompress);
        stream.ReadExactly(into);
        if (stream.ReadByte() != -1) throw new InvalidDataException("Bloc trop long.");
    }

    /// <summary>Un morceau de l'archive. Après une coupure, on reprend à l'octet où l'on en était.</summary>
    private static async Task<byte[]> Range(HttpClient http, Uri uri, long from, int length, TimeSpan stall, int tries,
        Action<long> progress, CancellationToken stop)
    {
        var bytes = new byte[length];
        var have = 0;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var silence = CancellationTokenSource.CreateLinkedTokenSource(stop);
                silence.CancelAfter(stall);
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.Range = new RangeHeaderValue(from + have, from + length - 1);
                using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, silence.Token);
                response.EnsureSuccessStatusCode();
                if (response.StatusCode != HttpStatusCode.PartialContent || response.Content.Headers.ContentRange?.From != from + have)
                    throw new InvalidDataException("Le serveur ne sait pas envoyer un morceau.");
                await using var source = await response.Content.ReadAsStreamAsync(silence.Token);
                while (have < length)
                {
                    silence.CancelAfter(stall);
                    var read = await source.ReadAsync(bytes.AsMemory(have), silence.Token);
                    if (read == 0) throw new IOException("Téléchargement interrompu.");
                    have += read;
                    progress(have);
                }
                return bytes;
            }
            catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException
                && !stop.IsCancellationRequested && attempt < tries)
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt), stop);
            }
        }
    }
}
