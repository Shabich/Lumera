using System.Net;
using Lumera.Core;
using Lumera.Core.Net;
using Xunit;

namespace Lumera.Tests;

public sealed class FriendsTests
{
    [Fact]
    public void LaFlecheSuitLeRegard()
    {
        Assert.Equal("↑", Friends.Arrow(0, -10, 0));
        Assert.Equal("→", Friends.Arrow(10, 0, 0));
        Assert.Equal("↓", Friends.Arrow(0, 10, 0));
        Assert.Equal("↑", Friends.Arrow(-10, 0, Math.PI / 2));
    }

    [Fact]
    public async Task OnSaitSiUnePartieEstOuverteSansYEntrer()
    {
        var host = new HostSession(new World(3), "Hôte", "ABCD2345", IPAddress.Loopback, 0);
        var address = $"127.0.0.1:{host.Port}";
        Assert.True(await Friends.IsOpen(address));
        for (var i = 0; i < 20; i++) { host.Poll(0.3); Thread.Sleep(5); }
        Assert.Equal(0, host.GuestCount);
        host.Dispose();
        Assert.False(await Friends.IsOpen(address));
    }
}
