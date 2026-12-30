using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>Les règles qui jugent la liaison, sur des temps inventés.</summary>
public sealed class LinkQualityTests
{
    private static readonly LinkRules Rules = new() { Bad = 0.35, Good = 0.2, BadSeconds = 45 };

    [Fact]
    public void SeulUnProblemeDurableChezTousCompte()
    {
        var watch = new Degradation(Rules);
        Assert.False(watch.Update([0.5, 0.6], 0));
        Assert.False(watch.Update([0.5, 0.6], 44));
        Assert.True(watch.Update([0.5, 0.6], 45));
    }

    [Fact]
    public void UnSeulAmiLentOuUneSeuleLiaisonNeSuffisentPas()
    {
        var watch = new Degradation(Rules);
        for (var t = 0; t <= 200; t += 5) Assert.False(watch.Update([0.05, 2], t));
        for (var t = 0; t <= 200; t += 5) Assert.False(watch.Update([2], t));
    }

    [Fact]
    public void EntreLesDeuxSeuilsOnNeChangePasDAvis()
    {
        var watch = new Degradation(Rules);
        watch.Update([0.5, 0.5], 0);
        // Un peu mieux, mais pas bon : le compte continue.
        watch.Update([0.3, 0.3], 20);
        Assert.True(watch.Update([0.5, 0.5], 45));
        // Vraiment bon : tout recommence.
        Assert.False(watch.Update([0.1, 0.5], 46));
        Assert.False(watch.Update([0.5, 0.5], 47));
        Assert.False(watch.Update([0.5, 0.5], 80));
    }

    [Fact]
    public void LeRangNeSautePasPourUneMesureAuBordDuSeuil()
    {
        var meter = new LinkMeter();
        double now = 0;
        void Measure(double took)
        {
            var question = meter.Ask(now, 1)!.Value;
            meter.Answer(question, now + took);
            now += 2;
        }
        for (var i = 0; i < 10; i++) Measure(0.1);
        Assert.Equal(0, meter.Rank);
        // Autour de 0,15 s : toujours le même rang.
        for (var i = 0; i < 30; i++) Measure(i % 2 == 0 ? 0.14 : 0.17);
        Assert.Equal(0, meter.Rank);
        for (var i = 0; i < 30; i++) Measure(0.5);
        Assert.Equal(2, meter.Rank);
    }

    [Fact]
    public void UneReponseQuiTardeCompteDeja()
    {
        var meter = new LinkMeter();
        Assert.NotNull(meter.Ask(0, 2));
        Assert.Null(meter.Ask(10, 2));
        Assert.Equal(10, meter.Delay(10));
    }

    [Theory]
    [InlineData("192.168.1.20", true)]
    [InlineData("10.0.0.3", true)]
    [InlineData("172.20.1.1", true)]
    [InlineData("127.0.0.1", true)]
    [InlineData("172.40.1.1", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("", false)]
    public void ReseauLocal(string address, bool local) => Assert.Equal(local, HostSession.IsLocal(address));
}
