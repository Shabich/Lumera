using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class CinematicsTests
{
    [Fact]
    public void ChaqueSceneSeRetrouveParSonNom()
    {
        foreach (var c in Enum.GetValues<Cinematic>()) Assert.Equal(c, Cinematics.Named(Cinematics.Name(c)));
        Assert.Null(Cinematics.Named("inconnue"));
    }

    [Fact]
    public void UneSceneNeSeJoueQuUneFoisMemeApresRelecture()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lumera-cine-{Guid.NewGuid():N}.json");
        try
        {
            var seen = new SeenCinematics(path);
            Assert.True(seen.Claim(Cinematic.Arrivee));
            Assert.False(seen.Claim(Cinematic.Arrivee));
            var again = new SeenCinematics(path);
            Assert.False(again.Claim(Cinematic.Arrivee));
            Assert.True(again.Claim(Cinematic.Lien));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void UnFichierAbimeNEmpechePasDeJouer()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lumera-cine-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "{pas du json");
        try { Assert.True(new SeenCinematics(path).Claim(Cinematic.Lien)); }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(Cinematic.Arrivee)]
    [InlineData(Cinematic.Lien)]
    [InlineData(Cinematic.Sanctuaire)]
    public void UneSceneSeTermineEtRendLEcran(Cinematic kind)
    {
        var scene = new CinematicPlayback(kind);
        var time = 0.0;
        while (!scene.Done && time < 60)
        {
            scene.Advance(0.05);
            time += 0.05;
        }
        Assert.InRange(time, Cinematics.Duration(kind) - 0.1, Cinematics.Duration(kind) + 0.6);
        Assert.Equal(0, scene.Black, 1);
        Assert.Equal(0, scene.Bars, 1);
    }

    [Fact]
    public void PasserUneSceneLaFinitEnMoinsDUneSeconde()
    {
        var scene = new CinematicPlayback(Cinematic.Arrivee);
        scene.Advance(3);
        scene.Skip();
        scene.Advance(0.4);
        Assert.True(scene.GameView);
        Assert.Equal(1, scene.Black, 2);
        scene.Skip();
        scene.Advance(0.41);
        Assert.True(scene.Done);
    }

    [Fact]
    public void LesLignesSontCourtesEtNeSeChevauchentPas()
    {
        foreach (var c in Enum.GetValues<Cinematic>())
        {
            var until = 0.0;
            foreach (var (from, to, text) in Cinematics.Lines(c, "Sylphe"))
            {
                Assert.True(from >= until && to > from && to <= Cinematics.Duration(c));
                Assert.InRange(text.Length, 1, 70);
                until = to;
            }
        }
    }

    [Fact]
    public void LaDescenteDArriveeFinitDansLesYeuxDuJoueur()
    {
        var first = Cinematics.Camera(Cinematic.Arrivee, 0);
        var last = Cinematics.Camera(Cinematic.Arrivee, Cinematics.Duration(Cinematic.Arrivee));
        Assert.True(first.Height > 30 && first.Distance > 30);
        Assert.Equal(new CameraShot(0, 0, 0), last);
    }

    [Fact]
    public void LEclairNAppartientQuAuLien()
    {
        var bond = new CinematicPlayback(Cinematic.Lien);
        bond.Advance(Cinematics.FlashAt(Cinematic.Lien));
        Assert.Equal(1, bond.Flash, 2);
        var arrival = new CinematicPlayback(Cinematic.Arrivee);
        arrival.Advance(Cinematics.FlashAt(Cinematic.Lien));
        Assert.Equal(0, arrival.Flash);
    }
}
