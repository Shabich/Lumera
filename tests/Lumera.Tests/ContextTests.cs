using System.Diagnostics;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

/// <summary>
/// Le réseau ne doit pas dépendre du fil qui l'a ouvert. Sinon la lecture attend que ce fil soit libre :
/// en jeu, l'image suivante ; dans les essais, un des rares fils de xUnit, tous occupés quand la machine est chargée.
/// </summary>
[Collection("chronometre")]
public sealed class ContextTests
{
    /// <summary>Un fil occupé pour toujours : ce qu'on lui confie n'est jamais fait.</summary>
    private sealed class Busy : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) { }
    }

    [Fact]
    public void LaLiaisonVitMemeQuandLeFilQuiLAOuverteEstOccupe()
    {
        var before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new Busy());
        try
        {
            using var host = new HostSession(new World(3), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
            var joining = ClientSession.ConnectAsync("127.0.0.1", host.Port, "ABCD2345", "Brume");
            Assert.True(joining.Wait(TimeSpan.FromSeconds(10)), "la connexion attend le fil occupé");
            using var client = joining.Result;
            var watch = Stopwatch.StartNew();
            while (client.Welcome is null)
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "les messages ne sont jamais lus");
                host.Poll(0.3);
                client.Poll(0.3);
                Thread.Sleep(2);
            }
        }
        finally { SynchronizationContext.SetSynchronizationContext(before); }
    }
}
