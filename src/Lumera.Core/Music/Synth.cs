namespace Lumera.Core;

/// <summary>Un morceau calculé : deux voies entrelacées (gauche, droite) en 16 bits.</summary>
public sealed record Rendered(short[] Samples)
{
    public double Seconds => Samples.Length / 2.0 / Sounds.Rate;

    public byte[] Bytes()
    {
        var bytes = new byte[Samples.Length * 2];
        Buffer.BlockCopy(Samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }
}

/// <summary>Les instruments doux et la réverbération : tout est fabriqué par le calcul.</summary>
public static class Synth
{
    private const int Rate = Sounds.Rate, Size = 2048;

    private static double[] Table(params double[] harmonics)
    {
        var table = new double[Size];
        for (var i = 0; i < Size; i++)
        for (var h = 0; h < harmonics.Length; h++)
            table[i] += harmonics[h] * Math.Sin(Math.Tau * (h + 1) * i / Size);
        var peak = table.Max(Math.Abs);
        for (var i = 0; i < Size; i++) table[i] /= peak;
        return table;
    }

    private static readonly double[] Sine = Table(1);

    /// <summary>
    /// Timbre : harmoniques du corps et de l'attaque, montée, extinction (par seconde), tenue après la note,
    /// vibrato (en fraction de la hauteur) et léger désaccord d'un second oscillateur.
    /// </summary>
    private sealed record Timbre(double[] Body, double[] Bright, double BrightDecay, double Attack, double Decay, double Release,
        double Vibrato = 0, double Detune = 0);

    private static readonly Dictionary<Instrument, Timbre> Timbres = new()
    {
        [Instrument.Piano] = new(Table(1, 0.22, 0.06), Table(0, 1, 0.6, 0.35, 0.15), 7, 0.008, 1.4, 0.45, Detune: 0.0012),
        [Instrument.Flute] = new(Table(1, 0.14, 0.05), Table(0, 1, 0.3), 5, 0.09, 0.15, 0.25, Vibrato: 0.005),
        [Instrument.Harpe] = new(Table(1, 0.3, 0.1), Table(0, 1, 0.7, 0.4, 0.25, 0.15), 11, 0.004, 2.2, 0.6),
        [Instrument.Celesta] = new(Table(1, 0, 0.12), Table(0, 0, 0, 1, 0, 0.4), 9, 0.004, 2.6, 0.8),
        [Instrument.Cordes] = new(Table(1, 0.4, 0.2, 0.1, 0.05), Table(1), 1, 0.7, 0, 0.9, Vibrato: 0.0025, Detune: 0.0045),
        [Instrument.Marimba] = new(Table(1), Table(0, 0, 0, 1), 22, 0.004, 4.5, 0.3),
        [Instrument.Cor] = new(Table(1, 0.45, 0.22, 0.09), Table(1), 1, 0.11, 0.25, 0.4, Vibrato: 0.0035, Detune: 0.0018),
        [Instrument.Verre] = new(Table(1, 0, 0.08), Table(0, 1), 1.2, 0.35, 0.35, 1.4, Vibrato: 0.002, Detune: 0.003),
        [Instrument.Basse] = new(Table(1, 0.35, 0.08), Table(0, 1), 8, 0.02, 0.7, 0.18),
    };

    public static double Frequency(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);

    private static void Play(double[] left, double[] right, in Note note, Random random)
    {
        var first = Math.Max(0, (int)(note.Start * Rate));
        var angle = (note.Pan + 1) * Math.PI / 4;
        double gl = Math.Cos(angle) * note.Volume, gr = Math.Sin(angle) * note.Volume;

        if (!Timbres.TryGetValue(note.Instrument, out var t))
        {
            Drum(left, right, first, note, random, gl, gr);
            return;
        }

        var held = (int)(note.Length * Rate);
        var count = Math.Min(held + (int)(t.Release * Rate), left.Length - first);
        var attack = Math.Min(t.Attack, note.Length * 0.5) * Rate;
        double step = Frequency(note.Pitch) * Size / Rate, other = step * (1 + t.Detune), phase = 0, phase2 = 0;
        double decay = Math.Exp(-t.Decay / Rate), brightDecay = Math.Exp(-t.BrightDecay / Rate), env = 1, bright = 0.45;
        // Les notes aiguës sont adoucies.
        var soft = Math.Min(1, Math.Pow(2, (72 - note.Pitch) / 24.0));
        gl *= soft;
        gr *= soft;
        for (var i = 0; i < count; i++)
        {
            var edge = i < attack ? i / attack : 1;
            if (i >= held)
            {
                var rest = 1 - (i - held) / (t.Release * Rate);
                edge *= rest * rest;
            }
            // La toute fin du morceau se termine toujours à zéro.
            if (count - i < 110) edge *= (count - i - 1) / 110.0;
            var wobble = t.Vibrato == 0 ? 1 : 1 + t.Vibrato * Math.Min(1, i / (0.4 * Rate)) * Sine[(int)(i * 5.0 * Size / Rate) & (Size - 1)];
            var value = t.Body[(int)phase & (Size - 1)] + bright * t.Bright[(int)phase & (Size - 1)];
            if (t.Detune != 0) value = (value + t.Body[(int)phase2 & (Size - 1)]) * 0.5;
            value *= env * edge;
            left[first + i] += value * gl;
            right[first + i] += value * gr;
            phase += step * wobble;
            phase2 += other * wobble;
            env *= decay;
            bright *= brightDecay;
        }
    }

    private static void Drum(double[] left, double[] right, int first, in Note note, Random random, double gl, double gr)
    {
        var count = Math.Min((int)(note.Length * Rate), left.Length - first);
        double phase = 0, low = 0, previous = 0;
        for (var i = 0; i < count; i++)
        {
            var time = (double)i / Rate;
            var edge = Math.Min(1, i / (0.003 * Rate)) * Math.Min(1, (count - i - 1) / (0.02 * Rate));
            var noise = random.NextDouble() * 2 - 1;
            double value;
            switch (note.Instrument)
            {
                case Instrument.GrosseCaisse:
                    phase += (48 + 45 * Math.Exp(-time * 28)) / Rate;
                    value = Math.Sin(Math.Tau * phase) * Math.Exp(-time * 13);
                    break;
                case Instrument.Tambour:
                    phase += Frequency(note.Pitch) * (1 + 0.5 * Math.Exp(-time * 30)) / Rate;
                    low += 0.25 * (noise - low);
                    value = (Math.Sin(Math.Tau * phase) * 0.8 + low * 0.5) * Math.Exp(-time * 12);
                    break;
                case Instrument.Balai:
                    low += 0.45 * (noise - low);
                    value = low * Math.Min(1, time / 0.03) * Math.Exp(-time * 14) * 0.7;
                    break;
                default:
                    value = (noise - previous) * Math.Exp(-time * 55) * 0.25;
                    previous = noise;
                    break;
            }
            value *= edge;
            left[first + i] += value * gl;
            right[first + i] += value * gr;
        }
    }

    /// <summary>Une salle : quatre échos en boucle puis deux diffuseurs, différents à gauche et à droite.</summary>
    private static double[] Room(double[] input, int spread, double feedback)
    {
        var output = new double[input.Length];
        foreach (var delay in (int[])[557, 593, 641, 709])
        {
            var line = new double[(delay + spread) * 2];
            double low = 0;
            for (int i = 0, k = 0; i < input.Length; i++)
            {
                var echo = line[k];
                low += 0.55 * (echo - low);
                line[k] = input[i] + low * feedback;
                output[i] += echo * 0.25;
                if (++k == line.Length) k = 0;
            }
        }
        foreach (var delay in (int[])[225, 341])
        {
            var line = new double[delay + spread];
            for (int i = 0, k = 0; i < input.Length; i++)
            {
                var held = line[k];
                var value = output[i] + held * 0.5;
                line[k] = value;
                output[i] = held - value * 0.5;
                if (++k == line.Length) k = 0;
            }
        }
        return output;
    }

    /// <summary>Niveau moyen visé, taille de la salle et part de réverbération, selon l'ambiance.</summary>
    private static (double Level, double Feedback, double Wet) Sound(Mood mood) => mood switch
    {
        Mood.Nuit => (0.055, 0.82, 0.34),
        Mood.Souterrain => (0.05, 0.87, 0.5),
        Mood.Iles => (0.065, 0.85, 0.4),
        Mood.Sanctuaire => (0.062, 0.86, 0.45),
        Mood.Eau => (0.058, 0.84, 0.4),
        Mood.Danger => (0.085, 0.76, 0.2),
        _ => (0.065, 0.8, 0.28),
    };

    public const double PeakLimit = 0.36;

    public static Rendered Render(Mood mood, int index)
    {
        var score = Scores.Get(mood, index);
        var notes = Composer.Compose(score);
        var length = (int)((notes.Max(n => n.Start + n.Length) + 3.5) * Rate);
        double[] left = new double[length], right = new double[length];
        var random = new Random((int)mood * 31 + index + 7);
        foreach (var note in notes) Play(left, right, note, random);

        var (level, feedback, wet) = Sound(mood);
        var send = new double[length];
        for (var i = 0; i < length; i++) send[i] = (left[i] + right[i]) * 0.5;
        foreach (var (side, spread) in new[] { (left, 0), (right, 23) })
        {
            var room = Room(send, spread, feedback);
            double low = 0;
            // Un filtre final retire ce qui serait trop aigu.
            for (var i = 0; i < length; i++) side[i] = low += 0.8 * (side[i] * (1 - wet * 0.5) + room[i] * wet - low);
        }

        double peak = 1e-9, power = 0;
        for (var i = 0; i < length; i++)
        {
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            power += left[i] * left[i] + right[i] * right[i];
        }
        var gain = Math.Min(level / Math.Sqrt(power / (2 * length)), PeakLimit / peak) * short.MaxValue;
        var samples = new short[length * 2];
        for (var i = 0; i < length; i++)
        {
            var fade = Math.Min(1, i / (0.01 * Rate)) * Math.Min(1, (length - 1 - i) / (2.0 * Rate));
            samples[2 * i] = (short)(left[i] * gain * fade);
            samples[2 * i + 1] = (short)(right[i] * gain * fade);
        }
        return new(samples);
    }
}
