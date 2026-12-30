using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lumera.Core;

/// <summary>
/// L'identité d'un joueur : une paire de clés. La clé publique le fait reconnaître par ses amis ;
/// la clé privée ne quitte jamais son ordinateur, sauf dans un export protégé par mot de passe.
/// </summary>
public sealed class Identity : IDisposable
{
    private readonly ECDsa _key;

    private Identity(ECDsa key)
    {
        _key = key;
        PublicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
    }

    public string PublicKey { get; }

    public static Identity Create() => new(ECDsa.Create(ECCurve.NamedCurves.nistP256));

    public static Identity LoadOrCreate(string path)
    {
        if (File.Exists(path))
        {
            var key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(File.ReadAllBytes(path), out _);
            return new Identity(key);
        }
        var identity = Create();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, identity._key.ExportPkcs8PrivateKey());
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return identity;
    }

    public byte[] Sign(byte[] data) => _key.SignData(data, HashAlgorithmName.SHA256);

    public static bool Verify(string publicKey, byte[] data, byte[] signature)
    {
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return key.VerifyData(data, signature, HashAlgorithmName.SHA256);
        }
        catch (Exception e) when (e is CryptographicException or FormatException)
        {
            return false;
        }
    }

    public void Dispose() => _key.Dispose();
}

/// <summary>Un membre de la bande d'un monde. La date permet de fusionner les ajouts et les retraits.</summary>
public sealed record Member(string Key, string Name, long UpdatedUtcMs, bool Removed = false);

/// <summary>La liste des membres d'un monde, rangée à côté de lui (members.json).</summary>
public sealed class Members
{
    public const int Max = 32;
    private readonly string? _path;
    private readonly Dictionary<string, Member> _all = [];

    /// <summary>Sans chemin, la liste reste en mémoire (tests).</summary>
    public Members(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            foreach (var m in JsonSerializer.Deserialize<List<Member>>(File.ReadAllText(path)) ?? [])
                _all[m.Key] = m;
        }
        // Un fichier abîmé est mis de côté : le monde s'ouvre, les amis redonnent le code.
        catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
    }

    public IEnumerable<Member> Active => _all.Values.Where(m => !m.Removed).OrderBy(m => m.Name);
    public IReadOnlyCollection<Member> All => _all.Values;
    public bool Contains(string key) => _all.TryGetValue(key, out var m) && !m.Removed;

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public void Add(string key, string name) => Put(new Member(key, name, Now));

    public void Remove(string key)
    {
        if (_all.TryGetValue(key, out var m))
            Put(m with { Removed = true, UpdatedUtcMs = Math.Max(Now, m.UpdatedUtcMs + 1) });
    }

    private void Put(Member member)
    {
        if (!_all.ContainsKey(member.Key) && _all.Count >= Max) return;
        _all[member.Key] = member;
        Save();
    }

    /// <summary>Reprend la liste d'un ami : pour chaque personne, l'information la plus récente gagne.</summary>
    public void Merge(IEnumerable<Member> others)
    {
        var limit = Now + 4 * 60 * 1000;
        foreach (var m in others)
            if (m.UpdatedUtcMs <= limit && (!_all.TryGetValue(m.Key, out var mine) || m.UpdatedUtcMs > mine.UpdatedUtcMs))
                Put(m);
    }

    private void Save()
    {
        if (_path is null) return;
        WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(_all.Values.ToList()));
    }
}

/// <summary>
/// Fichier « .lumid » : identité, mondes et inventaires, chiffrés avec un mot de passe,
/// pour changer d'ordinateur. Ne doit jamais être publié.
/// </summary>
public static class IdentityArchive
{
    private static readonly byte[] Magic = "LUMID1"u8.ToArray();
    private const int Iterations = 600_000, SaltSize = 16, NonceSize = 12, TagSize = 16;
    public const int MinPassword = 8;

    public static void Export(string dataFolder, string file, string password)
    {
        if (password.Length < MinPassword)
            throw new InvalidDataException($"Le mot de passe doit faire au moins {MinPassword} caractères.");
        var zip = new MemoryStream();
        using (var archive = new ZipArchive(zip, ZipArchiveMode.Create, leaveOpen: true))
        {
            var identity = Path.Combine(dataFolder, "identity.key");
            archive.CreateEntryFromFile(identity, "identity.key");
            foreach (var name in (string[])["companion.json", "companion.json.souvenirs", "gifts.json", "friends.json", "profil.json"])
                if (File.Exists(Path.Combine(dataFolder, name)))
                    archive.CreateEntryFromFile(Path.Combine(dataFolder, name), name);
            var worlds = Path.Combine(dataFolder, "worlds");
            if (Directory.Exists(worlds))
                foreach (var path in Directory.EnumerateFiles(worlds, "*", SearchOption.AllDirectories))
                    archive.CreateEntryFromFile(path, Path.GetRelativePath(dataFolder, path).Replace('\\', '/'));
        }

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = zip.ToArray();
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(Derive(password, salt), TagSize)) aes.Encrypt(nonce, plain, cipher, tag, Magic);

        using var output = new FileStream(file, FileMode.Create);
        output.Write(Magic);
        output.Write(salt);
        output.Write(nonce);
        output.Write(tag);
        output.Write(cipher);
    }

    /// <summary>
    /// Installe le contenu dans le dossier du jeu. Ce qui s'y trouvait est déplacé dans un dossier
    /// « avant-import-… », jamais effacé.
    /// </summary>
    public static void Import(string dataFolder, string file, string password)
    {
        var data = File.ReadAllBytes(file);
        var header = Magic.Length + SaltSize + NonceSize + TagSize;
        if (data.Length < header || !data.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException("Ce n'est pas un fichier d'identité Lumera.");
        var salt = data[Magic.Length..(Magic.Length + SaltSize)];
        var nonce = data[(Magic.Length + SaltSize)..(Magic.Length + SaltSize + NonceSize)];
        var tag = data[(header - TagSize)..header];
        var plain = new byte[data.Length - header];
        try
        {
            using var aes = new AesGcm(Derive(password, salt), TagSize);
            aes.Decrypt(nonce, data.AsSpan(header), tag, plain, Magic);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new InvalidDataException("Mot de passe incorrect ou fichier abîmé.");
        }

        using var archive = new ZipArchive(new MemoryStream(plain), ZipArchiveMode.Read);
        var staging = Path.Combine(dataFolder, "import-en-cours");
        if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        var root = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
        foreach (var entry in archive.Entries)
        {
            var target = Path.GetFullPath(Path.Combine(staging, entry.FullName));
            if (!target.StartsWith(root, StringComparison.Ordinal))
                throw new InvalidDataException("Fichier refusé : chemin suspect.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target);
        }

        var saved = Path.Combine(dataFolder, "avant-import-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(saved);
        foreach (var name in (string[])["identity.key", "companion.json", "companion.json.souvenirs", "gifts.json", "friends.json", "profil.json", "worlds"])
        {
            var current = Path.Combine(dataFolder, name);
            // Un vieux fichier d'identité n'a pas de profil : on garde alors les niveaux d'ici.
            if (name == "profil.json" && !File.Exists(Path.Combine(staging, name))) continue;
            if (File.Exists(current)) File.Move(current, Path.Combine(saved, name));
            else if (Directory.Exists(current)) Directory.Move(current, Path.Combine(saved, name));
            var incoming = Path.Combine(staging, name);
            if (File.Exists(incoming)) File.Move(incoming, current);
            else if (Directory.Exists(incoming)) Directory.Move(incoming, current);
        }
        Directory.Delete(staging, recursive: true);
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, Iterations, HashAlgorithmName.SHA256, 32);
}
