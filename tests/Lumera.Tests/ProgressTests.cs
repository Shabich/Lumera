using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ProgressTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("lumera-profil-").FullName;
    private string File_ => Path.Combine(_folder, "profil.json");
    private static readonly BlockPos At = new(-12, 40, 7);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void LevelsAskThirtyMoreEachTime()
    {
        Assert.Equal((1, 0, 100), Levels.Of(0));
        Assert.Equal((1, 99, 100), Levels.Of(99));
        Assert.Equal((2, 0, 130), Levels.Of(100));
        Assert.Equal((3, 5, 160), Levels.Of(235));
        Assert.Equal(1, Levels.Of(-5).Level);
        Assert.True(Levels.Of(int.MaxValue).Level > 100);
    }

    [Fact]
    public void AnOrePaysOnceAndOnlyWhenBornWithTheWorld()
    {
        var p = new PlayerProfile();
        p.Mine("monde", At, Block.Cristal, pristine: false, Items.PiocheLunargent);
        // Sans la bonne pioche, le cristal ne donne rien : pas de points non plus.
        p.Mine("monde", At, Block.Cristal, pristine: true, held: 0);
        Assert.Equal(0, p.Xp);
        p.Mine("monde", At, Block.Cristal, pristine: true, Items.PiocheLunargent);
        var after = p.Xp;
        Assert.Equal(10 + 50, after); // le minerai et le succès « Cœur de cristal »
        // Reposé à la même place puis recassé : rien.
        p.Mine("monde", At, Block.Cristal, pristine: true, Items.PiocheLunargent);
        Assert.Equal(after, p.Xp);
        p.Mine("autre", At, Block.Cristal, pristine: true, Items.PiocheLunargent);
        Assert.Equal(after + 10, p.Xp);
        p.Mine("monde", At.Offset(1, 0, 0), Block.Pierre, pristine: true, Items.PiocheLunargent);
        Assert.Equal(after + 10, p.Xp);
    }

    [Fact]
    public void EveryCreatureHasAValueAndPeacefulPeopleNone()
    {
        foreach (var species in Enum.GetValues<Species>())
            Assert.InRange(PlayerProfile.KillXp(species, young: false), 0, 50);
        Assert.Equal(0, PlayerProfile.KillXp(Species.Veilleur, false));
        Assert.Equal(0, PlayerProfile.KillXp(Species.Rodeur, young: true));
        Assert.True(PlayerProfile.KillXp(Species.Colosse, false) > PlayerProfile.KillXp(Species.Pelotin, false));
    }

    [Fact]
    public void AnAchievementPaysOnlyOnce()
    {
        var p = new PlayerProfile();
        var bag = new HashSet<int> { (int)Block.Etabli };
        p.Found(bag);
        p.Found(bag);
        Assert.Equal(15, p.Xp);
        Assert.True(p.Has("etabli"));
        Assert.Single(p.TakeNews());
        Assert.Empty(p.TakeNews());
    }

    [Fact]
    public void KillsFillCountersAndAnnounceLevels()
    {
        var p = new PlayerProfile();
        for (var i = 0; i < 25; i++) p.Kill(Species.Rodeur, young: false);
        Assert.True(p.Has("cauchemar"));
        Assert.True(p.Has("chasseur25"));
        Assert.Equal(25, p.Count("monster"));
        Assert.Equal(1, p.Count("species"));
        Assert.Contains(p.TakeNews(), n => n.LevelUp);
    }

    [Fact]
    public void PlayTimeAddsUp()
    {
        var p = new PlayerProfile();
        for (var i = 0; i < 3601 * 4; i++) p.Play(0.25);
        Assert.True(p.Has("heure"));
        // Une image restée bloquée ne compte pas pour une heure.
        p.Play(100_000);
        Assert.False(p.Has("dixheures"));
    }

    [Fact]
    public void AchievementsAreDistinctAndReachable()
    {
        Assert.InRange(Achievements.All.Count, 25, 30);
        Assert.Equal(Achievements.All.Count, Achievements.All.Select(a => a.Id).Distinct().Count());
        Assert.Equal(Achievements.All.Count, Achievements.All.Select(a => a.Name).Distinct().Count());
        foreach (var a in Achievements.All)
        {
            Assert.True(a.Xp > 0 && a.Goal > 0);
            if (a.Items is { } items) Assert.All(items, i => Assert.True(Items.IsKnown(i)));
            else Assert.NotEqual("", a.Counter);
        }
    }

    [Fact]
    public void TheProfileComesBackFromTheDisk()
    {
        var p = new PlayerProfile(File_);
        p.Mine("monde", At, Block.Lunargent, true, Items.PiochePierre);
        p.Kill(Species.Rodeur, false);
        p.Save();
        Assert.False(p.Dirty);

        var again = new PlayerProfile(File_);
        Assert.Equal(p.Xp, again.Xp);
        Assert.Equal(1, again.Count("monster"));
        Assert.True(again.Has("lunargent"));
        again.Mine("monde", At, Block.Lunargent, true, Items.PiochePierre);
        Assert.Equal(p.Xp, again.Xp);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ abîmé")]
    [InlineData("null")]
    public void ADamagedFileIsSetAsideAndTheProfileStartsAgain(string content)
    {
        File.WriteAllText(File_, content);
        var p = new PlayerProfile(File_);
        Assert.Equal(0, p.Xp);
        Assert.Equal(content, File.ReadAllText(File_ + ".abime"));
        p.Did("sleep");
        p.Save();
        Assert.True(new PlayerProfile(File_).Has("dodo"));
    }

    [Fact]
    public void AFileFromANewerGameIsLeftAlone()
    {
        const string newer = """{"Format":99,"Xp":5000}""";
        File.WriteAllText(File_, newer);
        var p = new PlayerProfile(File_);
        p.Did("sleep");
        p.Save();
        Assert.Equal(newer, File.ReadAllText(File_));
    }
}
