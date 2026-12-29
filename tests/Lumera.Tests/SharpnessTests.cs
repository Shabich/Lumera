using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class SharpnessTests
{
    [Fact]
    public void Automatic_keeps_small_windows_sharp_and_caps_big_screens()
    {
        var auto = new Settings();
        Assert.Equal(1f, auto.RenderScale(1280, 720));
        Assert.Equal(1f, auto.RenderScale(2560, 1440));
        var scale = auto.RenderScale(6880, 2880);
        Assert.InRange(6880 * scale * 2880 * scale, 3_600_000, 3_700_000);
    }

    [Fact]
    public void A_chosen_sharpness_is_kept() =>
        Assert.Equal(0.5f, new Settings(Sharpness: 50).RenderScale(6880, 2880));
}
