using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class GravesTests
{
    [Fact]
    public void CeQuiEstEnterreSurvitAuRedemarrage()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("lumera-tombes-").FullName, "graves.json");
        var first = new Graves(path);
        first.Bury("navire 1,2", 1000);
        first.Hunt(Species.Pelotin, 10, 10, 1000);
        var again = new Graves(path);
        Assert.Equal(1000, again.Since("navire 1,2"));
        Assert.Null(again.Since("navire 3,4"));
        Assert.True(again.Resting(Species.Pelotin, 20, 20, 2000));
        // Ailleurs, une autre espèce, ou plus tard : la bête peut naître.
        Assert.False(again.Resting(Species.Pelotin, 500, 10, 2000));
        Assert.False(again.Resting(Species.CerfLanterne, 10, 10, 2000));
        Assert.False(again.Resting(Species.Pelotin, 10, 10, 1000 + Graves.HuntedMs));
    }

    [Fact]
    public void UnFichierAbimeNEmpechePasDeJouer()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("lumera-tombes-").FullName, "graves.json");
        File.WriteAllText(path, "pas du json");
        var graves = new Graves(path);
        Assert.Null(graves.Since("boss"));
        graves.Bury("boss", 5);
        Assert.Equal(5, new Graves(path).Since("boss"));
    }
}
