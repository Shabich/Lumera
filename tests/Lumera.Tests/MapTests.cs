using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class MapTests
{
    [Fact]
    public void LaCarteMontreLeBlocLePlusHautEtSeRecharge()
    {
        var world = new World(1);
        world.Place(new(5, 300, 9), Block.Lanterne);
        var map = new WorldMap();
        Assert.Equal(WorldMap.Unknown, map.ColorAt(5, 9));
        map.Update(world.GetOrCreate(new ChunkPos(0, 0)));
        var color = map.ColorAt(5, 9);
        Assert.NotEqual(WorldMap.Unknown, color);
        Assert.NotEqual(color, map.ColorAt(6, 9));

        var path = Path.Combine(Path.GetTempPath(), "lumera-map-" + Guid.NewGuid().ToString("N"));
        map.Save(path);
        Assert.Equal(color, WorldMap.Load(path).ColorAt(5, 9));
        File.WriteAllBytes(path, [1, 2, 3]);
        Assert.Equal(0, WorldMap.Load(path).ChunkCount);
        File.Delete(path);
    }

    [Fact]
    public void LesTexturesSimplifieesGardentLaDecoupe()
    {
        var plant = Textures.Draw(Tile.HerbeLueur).Color;
        var flat = Textures.Simplify(plant, 1);
        for (var i = 3; i < plant.Rgba.Length; i += 4) Assert.Equal(plant.Rgba[i], flat.Rgba[i]);
        Assert.Same(plant, Textures.Simplify(plant, 32));
    }

    [Fact]
    public void UnReglageAbimeRevientAuNormal()
    {
        var path = Path.Combine(Path.GetTempPath(), "lumera-set-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(path, "{\"Radius\":500,\"TextureSize\":7}");
        Assert.Equal(new Settings(Radius: Settings.MaxRadius), Settings.Load(path));
        File.WriteAllText(path, "pas du json");
        Assert.Equal(new Settings(), Settings.Load(path));
        File.Delete(path);
    }
}
