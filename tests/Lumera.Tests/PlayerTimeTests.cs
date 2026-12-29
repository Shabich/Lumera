using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class PlayerTimeTests
{
    [Fact]
    public void LHeureEstGardeeEtUneAncienneSauvegardeSEnPasse()
    {
        var folder = Directory.CreateTempSubdirectory("lumera-heure").FullName;
        try
        {
            var storage = WorldStorage.OpenOrCreate(folder, 1);
            storage.SavePlayer(new PlayerState(1, 2, 3, 0, 0, Time: 0.8));
            Assert.Equal(0.8, storage.LoadPlayer()!.Time);
            File.WriteAllText(Path.Combine(folder, "player.json"), """{"X":1,"Y":2,"Z":3,"Yaw":0,"Pitch":0}""");
            Assert.Null(storage.LoadPlayer()!.Time);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
