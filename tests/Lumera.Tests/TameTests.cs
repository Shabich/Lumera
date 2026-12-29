using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class TameTests
{
    [Fact]
    public void LaBeteApprivoiseeQuitteLaVieSauvage()
    {
        var wildlife = new Wildlife(new Random(1));
        var drake = wildlife.Add(Species.Drake, 0, 200, 0);
        var deer = wildlife.Add(Species.Cabri, 0, 200, 0);
        Assert.False(wildlife.Interact(drake.Id, Wildlife.TameGesture).Refund);
        wildlife.Interact(deer.Id, Wildlife.TameGesture);
        Assert.Equal([deer], wildlife.All);
    }
}
