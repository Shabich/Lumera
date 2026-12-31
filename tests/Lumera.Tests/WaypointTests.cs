using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class WaypointTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("reperes").FullName;
    private string File_ => Path.Combine(_folder, "reperes.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void LesReperesEtLeSuiviSontRetrouves()
    {
        var book = WaypointBook.Load(File_);
        Assert.Empty(book.All);
        var home = book.Add("  Ma mine\u0007 ", 10.5, 64, -3.5, 2)!;
        var other = book.Add("", 1, 2, 3, 99)!;
        Assert.Equal("Ma mine", home.Name);
        Assert.Equal("Repère 1", other.Name);
        Assert.InRange(other.Color, 0, WaypointBook.Colors.Count - 1);
        book.Track(home);
        book.ShowBeam(false);

        var again = WaypointBook.Load(File_);
        Assert.Equal(book.All, again.All);
        Assert.Equal(home, again.Target);
        Assert.False(again.Beam);
    }

    [Fact]
    public void RenommerEtSupprimerSuiventLaCible()
    {
        var book = WaypointBook.Load(File_);
        var point = book.Add("Grotte", 0, 60, 0, 0)!;
        book.Track(point);
        Assert.True(book.Edit(point.Id, "Grande grotte", 3));
        Assert.Equal("Grande grotte", book.Target!.Name);
        Assert.True(book.Edit(point.Id, "   ", 3));
        Assert.Equal("Grande grotte", book.Target.Name);
        Assert.True(book.Remove(point.Id));
        Assert.Null(book.Target);
        Assert.False(book.Remove(point.Id));
    }

    [Fact]
    public void PasTropDeReperesNiDePositionsAbsurdes()
    {
        var book = WaypointBook.Load(null);
        Assert.Null(book.Add("x", double.NaN, 0, 0, 0));
        Assert.Null(book.Add("x", 1e12, 0, 0, 0));
        for (var i = 0; i < WaypointBook.Max; i++) Assert.NotNull(book.Add("", i, 60, 0, i));
        Assert.Null(book.Add("de trop", 0, 60, 0, 0));
        Assert.Equal(WaypointBook.NameLength, WaypointBook.CleanName(new string('a', 80))!.Length);
    }

    [Fact]
    public void UnFichierAbimeEstMisDeCoteEtUnAmiSuiviNEstPasGarde()
    {
        File.WriteAllText(File_, "{pas du json");
        Assert.Empty(WaypointBook.Load(File_).All);
        Assert.True(File.Exists(File_ + ".illisible"));

        var book = WaypointBook.Load(File_);
        book.Track(new Waypoint(WaypointBook.Friend + "1", "Lou", 0, 60, 0, 4));
        Assert.Null(WaypointBook.Load(File_).Target);
    }

    [Fact]
    public void UnRepereRecuDeuxFoisNEstAjouteQuUneFois()
    {
        var book = WaypointBook.Load(null);
        var shared = new Waypoint("", "Base", 5.5, 70, 5.5, 1);
        var first = book.Receive(shared, "Lou")!;
        Assert.Equal("Lou", first.From);
        Assert.Equal(first, book.Receive(shared, "Sacha"));
        Assert.Single(book.All);
    }

    [Fact]
    public void LaBoussoleResteAuBordQuandCEstLoin()
    {
        Assert.Equal((10, -20, true), Compass.Place(10, -20, 1, 160, 8));
        var far = Compass.Place(1000, -500, 1, 160, 8);
        Assert.False(far.Inside);
        Assert.Equal(72, far.X, 6);
        Assert.Equal(-36, far.Y, 6);
        Assert.Equal(5, Compass.Distance(3, 4));
    }

    [Fact]
    public async Task UnRepereVaDeChaqueJoueurAuxAutresSansRevenir()
    {
        using var host = new HostSession(new World(5), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        using var lou = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Lou");
        using var sacha = await ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Sacha");
        List<(string, Waypoint)> atHost = [], atLou = [], atSacha = [];
        host.WaypointShared += (from, w) => atHost.Add((from, w));
        lou.WaypointShared += (from, w) => atLou.Add((from, w));
        sacha.WaypointShared += (from, w) => atSacha.Add((from, w));
        var lines = new List<ChatLine>();
        host.Chatted += lines.Add;
        var attachedLou = false;
        var attachedSacha = false;
        void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé");
                host.Poll(0.3);
                lou.Poll(0.3);
                sacha.Poll(0.3);
                if (!attachedLou && lou.Welcome is not null) { lou.Attach(new World(5)); attachedLou = true; }
                if (!attachedSacha && sacha.Welcome is not null) { sacha.Attach(new World(5)); attachedSacha = true; }
                Thread.Sleep(2);
            }
        }
        Until(() => lines.Count(l => l.IsSystem) >= 2);

        lou.ShareWaypoint(new Waypoint("local", "Base de Lou", 1.5, 70, 2.5, 5));
        var expected = new Waypoint("", "Base de Lou", 1.5, 70, 2.5, 5);
        Until(() => atHost.Count == 1 && atSacha.Count == 1);
        Assert.Equal(("Lou", expected), atHost[0]);
        Assert.Equal(("Lou", expected), atSacha[0]);
        Assert.Empty(atLou);

        host.ShareWaypoint(expected);
        Until(() => atLou.Count == 1 && atSacha.Count == 2);
        Assert.Equal("Hôte", atLou[0].Item1);
    }
}
