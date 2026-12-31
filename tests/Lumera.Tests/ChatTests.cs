using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

[Collection("chronometre")]
public sealed class ChatTests : IDisposable
{
    private const long Seed = 5;
    private readonly HostSession _host = new(new World(Seed), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
    private readonly List<ClientSession> _clients = [];
    private readonly List<ChatLine> _atHost = [];

    public ChatTests() => _host.Chatted += _atHost.Add;

    public void Dispose()
    {
        foreach (var c in _clients) c.Dispose();
        _host.Dispose();
    }

    private void Until(Func<bool> done)
    {
        var watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "délai dépassé");
            _host.Poll(0.3);
            foreach (var c in _clients) c.Poll(0.3);
            Thread.Sleep(2);
        }
    }

    private async Task<(ClientSession, List<ChatLine>)> Join(string name)
    {
        var client = await ClientSession.ConnectAsync("127.0.0.1", _host.Port, "ABCD2345", name);
        var lines = new List<ChatLine>();
        client.Chatted += lines.Add;
        _clients.Add(client);
        Until(() => client.Welcome is not null);
        client.Attach(new World(Seed));
        Until(() => lines.Any(l => l.Text == $"{name} a rejoint le rêve."));
        return (client, lines);
    }

    [Fact]
    public async Task UnMessageEstRelayeATous()
    {
        var (lou, atLou) = await Join("Lou");
        var (_, atSacha) = await Join("Sacha");

        lou.Say("  bonjour\u0007\n tous  ");
        var expected = new ChatLine(1, "Lou", "bonjour tous");
        Until(() => atLou.Contains(expected) && atSacha.Contains(expected) && _atHost.Contains(expected));

        _host.Say("salut");
        var answer = new ChatLine(0, "Hôte", "salut");
        Until(() => atLou.Contains(answer) && atSacha.Contains(answer));
        Assert.Contains(answer, _atHost);
    }

    [Fact]
    public async Task ArriveeEvanouissementEtDepartSontAnnonces()
    {
        var (_, atLou) = await Join("Lou");
        var (sacha, _) = await Join("Sacha");
        // L'annonce peut arriver chez Lou un instant après qu'elle est arrivée chez Sacha.
        Until(() => atLou.Any(l => l.IsSystem && l.Text == "Sacha a rejoint le rêve."));

        sacha.ReportFaint();
        Until(() => atLou.Contains(ChatLine.System("Sacha a perdu connaissance.")));

        sacha.Dispose();
        _clients.Remove(sacha);
        Until(() => atLou.Contains(ChatLine.System("Sacha a quitté le rêve.")));
        Assert.Contains(ChatLine.System("Sacha a quitté le rêve."), _atHost);
    }

    [Fact]
    public async Task LesRafalesSontFreineesParLHote()
    {
        var (lou, atLou) = await Join("Lou");
        for (var i = 0; i < 20; i++) lou.Say($"message {i}");
        lou.Say("fin");
        Until(() => atLou.Any(l => l.IsSystem && l.Text.StartsWith("Doucement")));
        Assert.InRange(_atHost.Count(l => !l.IsSystem), ChatLimiter.Burst, ChatLimiter.Burst + 3);
    }

    [Fact]
    public void LeTexteEstNettoyeEtCoupe()
    {
        Assert.Null(Chat.Clean(" \t\r\n "));
        Assert.Equal("abc", Chat.Clean("a\u0000b\u202Ec"));
        Assert.Equal(Chat.MaxLength, Chat.Clean(new string('x', 5000))!.Length);
        // Un signe double n'est pas coupé en deux.
        Assert.Equal(new string('x', 199), Chat.Clean(new string('x', 199) + "😀"));
    }

    [Fact]
    public void LeFreinSeDesserreAvecLeTemps()
    {
        var limiter = new ChatLimiter();
        for (var i = 0; i < ChatLimiter.Burst; i++) Assert.True(limiter.Allow(1000));
        Assert.False(limiter.Allow(1000));
        Assert.True(limiter.Allow(1000 + ChatLimiter.RefillMs));
        Assert.False(limiter.Allow(1000 + ChatLimiter.RefillMs));
    }

    [Fact]
    public void LesFlechesReprennentLesMessages()
    {
        var recall = new ChatRecall();
        Assert.Equal("", recall.Previous(""));
        recall.Add("un");
        recall.Add("deux");
        Assert.Equal("deux", recall.Previous("brouillon"));
        Assert.Equal("un", recall.Previous("deux"));
        Assert.Equal("un", recall.Previous("un"));
        Assert.Equal("deux", recall.Next("un"));
        Assert.Equal("brouillon", recall.Next("deux"));
    }
}
