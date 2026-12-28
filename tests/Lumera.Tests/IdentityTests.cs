using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class IdentityTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "lumera-id-" + Guid.NewGuid().ToString("N"));

    public IdentityTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void LIdentiteResteLaMemeEtSigne()
    {
        var path = Path.Combine(_dir, "identity.key");
        using var a = Identity.LoadOrCreate(path);
        using var b = Identity.LoadOrCreate(path);
        Assert.Equal(a.PublicKey, b.PublicKey);
        Assert.True(Identity.Verify(a.PublicKey, [1, 2, 3], b.Sign([1, 2, 3])));
        using var other = Identity.Create();
        Assert.False(Identity.Verify(a.PublicKey, [1, 2, 3], other.Sign([1, 2, 3])));
        Assert.False(Identity.Verify("n'importe quoi", [1], [2]));
    }

    [Fact]
    public void ExporterPuisImporterSurUnAutreOrdinateur()
    {
        var first = Path.Combine(_dir, "pc1");
        var second = Path.Combine(_dir, "pc2");
        using var me = Identity.LoadOrCreate(Path.Combine(first, "identity.key"));
        var storage = WorldStorage.OpenOrCreate(Path.Combine(first, "worlds", "monde"), 77);
        storage.SavePlayer(new PlayerState(1, 2, 3, 0, 0));
        var file = Path.Combine(_dir, "moi.lumid");
        IdentityArchive.Export(first, file, "un mot de passe");
        // La clé privée n'apparaît pas en clair dans le fichier.
        Assert.Equal(-1, File.ReadAllBytes(file).AsSpan().IndexOf(File.ReadAllBytes(Path.Combine(first, "identity.key"))));

        using var before = Identity.LoadOrCreate(Path.Combine(second, "identity.key"));
        Assert.Throws<InvalidDataException>(() => IdentityArchive.Import(second, file, "mauvais mot de passe"));
        IdentityArchive.Import(second, file, "un mot de passe");
        using var after = Identity.LoadOrCreate(Path.Combine(second, "identity.key"));
        Assert.Equal(me.PublicKey, after.PublicKey);
        Assert.Equal(new PlayerState(1, 2, 3, 0, 0),
            WorldStorage.OpenOrCreate(Path.Combine(second, "worlds", "monde"), 0).LoadPlayer());
        // L'identité remplacée est gardée de côté.
        Assert.Single(Directory.GetDirectories(second, "avant-import-*"));
    }

    [Fact]
    public void UnMotDePasseTropCourtEstRefuse() =>
        Assert.Throws<InvalidDataException>(() => IdentityArchive.Export(_dir, Path.Combine(_dir, "x.lumid"), "1234"));

    [Fact]
    public void LesRetraitsSeFusionnentAussi()
    {
        var mine = new Members();
        var theirs = new Members();
        mine.Add("cle", "Brume");
        theirs.Merge(mine.All);
        theirs.Remove("cle");
        mine.Merge(theirs.All);
        Assert.False(mine.Contains("cle"));
    }
}
