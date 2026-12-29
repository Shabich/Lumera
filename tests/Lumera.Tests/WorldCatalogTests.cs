using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class WorldCatalogTests
{
    [Fact]
    public void CreerRenommerRetirerSansRienPerdre()
    {
        var root = Directory.CreateTempSubdirectory("lumera-mondes").FullName;
        try
        {
            var worlds = Path.Combine(root, "worlds");
            var folder = WorldCatalog.Create(worlds, "  Île aux fées  ", "brume");
            var entry = Assert.Single(WorldCatalog.List(worlds));
            Assert.Equal("Île aux fées", entry.Name);
            Assert.Equal(WorldCatalog.SeedFrom("brume"), entry.Meta.Seed);
            Assert.Equal(42, WorldCatalog.SeedFrom(" 42 "));

            WorldCatalog.Rename(worlds, folder, "Refuge");
            Assert.Equal("Refuge", WorldCatalog.List(worlds)[0].Name);
            Assert.Equal(entry.Meta.Id, WorldCatalog.List(worlds)[0].Meta.Id);

            var aside = WorldCatalog.Remove(worlds, folder);
            Assert.Empty(WorldCatalog.List(worlds));
            Assert.True(File.Exists(Path.Combine(aside, "world.json")));
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
