using System.Security.Cryptography;
using Lumera.Core;

// Signature des mises à jour. La clé privée reste hors du dépôt, dans ~/.lumera.
var keyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lumera", "release-key.pem");

if (args is ["keygen"])
{
    if (File.Exists(keyFile))
    {
        Console.Error.WriteLine("La clé existe déjà : je ne l'écrase pas.");
        return 1;
    }
    using var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    Directory.CreateDirectory(Path.GetDirectoryName(keyFile)!);
    File.WriteAllText(keyFile, "");
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(keyFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    File.WriteAllText(keyFile, created.ExportPkcs8PrivateKeyPem());
    Console.WriteLine("Clé créée. Clé publique à mettre dans Update.cs :");
    Console.WriteLine(Convert.ToBase64String(created.ExportSubjectPublicKeyInfo()));
    return 0;
}

if (args is ["sign", var folder, ..])
{
    using var key = ECDsa.Create();
    key.ImportFromPem(File.ReadAllText(keyFile));
    // Un autre numéro peut être donné pour les essais de mise à jour.
    var version = args.Length > 2 ? args[2] : GameInfo.Version;
    var manifest = UpdateManifest.For(version, folder, blocks: true).ToBytes();
    var signature = key.SignData(manifest, HashAlgorithmName.SHA256);
    if (!Identity.Verify(Updates.PublicKey, manifest, signature))
    {
        Console.Error.WriteLine("Cette clé ne correspond pas à la clé publique du jeu.");
        return 1;
    }
    File.WriteAllBytes(Path.Combine(folder, Updates.ManifestName), manifest);
    File.WriteAllText(Path.Combine(folder, Updates.SignatureName), Convert.ToBase64String(signature));
    Console.WriteLine($"Version {version} signée.");
    return 0;
}

Console.Error.WriteLine("Usage : keygen | sign <dossier des archives> [version]");
return 2;
