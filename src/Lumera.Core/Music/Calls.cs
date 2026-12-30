namespace Lumera.Core;

/// <summary>Les variantes du cri d'une créature, tirées de sa voix : pour qu'elle ne répète pas toujours le même.</summary>
public static partial class Sounds
{
    public const int CallVariants = 4;

    /// <summary>0 : le cri ; 1 : deux fois, le second plus haut ; 2 : un petit murmure ; 3 : avec un écho.</summary>
    public static short[] Call(Species species, int variant)
    {
        var voice = Make(Voice(species));
        switch (variant)
        {
            case 1:
                var again = Resample(voice, 1.09);
                var wait = (int)(voice.Length * 0.7);
                return Overlay(Math.Max(voice.Length, wait + again.Length), (voice, 0, 0.85), (again, wait, 0.55));
            case 2:
                var short_ = voice[..Math.Max(1, voice.Length * 45 / 100)];
                var fade = Math.Min(short_.Length, Rate / 12);
                for (var i = 0; i < fade; i++) short_[^(i + 1)] = (short)(short_[^(i + 1)] * i / fade);
                return Resample(short_, 0.93).Select(v => (short)(v * 0.6)).ToArray();
            case 3:
                int first = Rate * 17 / 100, second = Rate * 37 / 100;
                return Overlay(voice.Length + second, (voice, 0, 0.8), (voice, first, 0.2), (voice, second, 0.09));
            default:
                return voice;
        }
    }

    private static short[] Resample(short[] samples, double speed)
    {
        var result = new short[Math.Max(1, (int)(samples.Length / speed))];
        for (var i = 0; i < result.Length; i++)
        {
            var at = i * speed;
            var k = (int)at;
            var next = k + 1 < samples.Length ? samples[k + 1] : (short)0;
            result[i] = (short)(samples[k] + (next - samples[k]) * (at - k));
        }
        return result;
    }

    private static short[] Overlay(int length, params (short[] Samples, int At, double Volume)[] layers)
    {
        var sum = new double[length];
        foreach (var (samples, at, volume) in layers)
            for (var i = 0; i < samples.Length; i++) sum[at + i] += samples[i] * volume;
        var loudest = Math.Max(1, sum.Max(Math.Abs));
        var gain = Math.Min(1, 11000 / loudest);
        return sum.Select(v => (short)(v * gain)).ToArray();
    }
}

/// <summary>
/// Qui se fait entendre, et quand : une créature proche, plutôt les plus proches, chacune à son tour,
/// et jamais la même espèce coup sur coup.
/// </summary>
public sealed class CallChooser(Random random)
{
    public const double Range = 28;
    private readonly Dictionary<int, double> _creatures = [];
    private readonly Dictionary<Species, double> _species = [];
    private double _now, _until = 3;

    public (int Id, Species Species, int Variant, float Pitch)? Update(double delta, IEnumerable<(int Id, Species Species, double Distance)> near)
    {
        _now += delta;
        if ((_until -= delta) > 0) return null;
        var choices = near.Where(c => c.Distance < Range
            && _creatures.GetValueOrDefault(c.Id) <= _now && _species.GetValueOrDefault(c.Species) <= _now).ToList();
        if (choices.Count == 0)
        {
            _until = 1;
            return null;
        }
        // Plus il y a de monde, plus on entend souvent, sans jamais devenir bruyant.
        _until = (2.5 + random.NextDouble() * 4) * (choices.Select(c => c.Species).Distinct().Count() > 5 ? 0.75 : 1);
        // Un banc de vingt poissons compte comme une seule voix : il ne couvre pas les autres.
        var many = choices.GroupBy(c => c.Species).ToDictionary(g => g.Key, g => g.Count());
        double Weight((int Id, Species Species, double Distance) c) => (1 - c.Distance / Range) / many[c.Species];
        var pick = random.NextDouble() * choices.Sum(Weight);
        var chosen = choices.FirstOrDefault(c => (pick -= Weight(c)) <= 0, choices[^1]);
        _creatures[chosen.Id] = _now + 9 + random.NextDouble() * 12;
        _species[chosen.Species] = _now + 5;
        return (chosen.Id, chosen.Species, random.Next(Sounds.CallVariants), 0.9f + (float)random.NextDouble() * 0.2f);
    }
}
