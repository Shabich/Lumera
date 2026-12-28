using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class WeatherTests
{
    [Fact]
    public void LesAversesSontRaresProgressivesEtLesMemesPourUnMonde()
    {
        var rain = Enumerable.Range(0, 100_000).Select(s => Weather.Rain(1, s)).ToArray();
        Assert.InRange(rain.Count(r => r > 0) / 100_000.0, 0.1, 0.4);
        Assert.All(rain.Zip(rain.Skip(1)), p => Assert.True(Math.Abs(p.First - p.Second) < 0.05));
        Assert.Equal(rain[12345], Weather.Rain(1, 12345));
        Assert.Contains(Enumerable.Range(0, 100_000), s => Weather.Rain(2, s) != rain[s]);
    }
}
