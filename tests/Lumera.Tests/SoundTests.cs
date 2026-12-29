using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class SoundTests
{
    [Fact]
    public void ChaqueSonEstAudibleSansSaturerNiClaquer()
    {
        foreach (var sound in Enum.GetValues<Sound>())
        {
            var samples = Sounds.Make(sound);
            Assert.InRange(samples.Max(s => Math.Abs((int)s)), 2000, 16000);
            // Le début et la fin se raccordent (boucle) ou finissent en silence.
            var (first, last) = (samples[0], samples[^1]);
            Assert.True(Math.Abs(first - last) < 900, $"{sound} : {first} / {last}");
            Assert.False(string.IsNullOrEmpty(Sounds.Name(sound)));
        }
        foreach (var species in Enum.GetValues<Species>()) Sounds.Make(Sounds.Voice(species));
    }
}

public class VoiceTests
{
    [Fact]
    public void Chaque_creature_a_sa_voix()
    {
        // Les boss ajoutés plus tard peuvent partager une voix le temps d'avoir la leur.
        var voices = Enum.GetValues<Species>().Where(s => s <= Species.TortueMontagne).Select(Sounds.Voice).ToList();
        Assert.Equal(voices.Count, voices.Distinct().Count());
    }
}
