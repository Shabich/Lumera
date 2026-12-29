using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class GuideTests
{
    [Fact]
    public void UneEtapeALaFoisJusquAuCompagnon()
    {
        var bag = new Bag();
        Assert.StartsWith("Coupe du bois", Guide.Next(bag.Discovered, false));
        bag.Add((int)Block.Tronc, 3);
        Assert.Contains("planches", Guide.Next(bag.Discovered, false));
        bag.Add(Items.PiochePierre, 1);
        Assert.Contains("baies", Guide.Next(bag.Discovered, false));
        bag.Add(Items.Baie, 1);
        Assert.Contains("fée-dragon", Guide.Next(bag.Discovered, false));
        Assert.Null(Guide.Next(bag.Discovered, true));
    }
}
