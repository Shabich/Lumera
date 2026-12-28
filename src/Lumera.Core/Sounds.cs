namespace Lumera.Core;

/// <summary>Sons originaux, fabriqués par le code.</summary>
public static class Sounds
{
    public const int Rate = 22050;

    /// <summary>Carillon de la fusion des rêves : un motif de quatre notes (ré, la, si, fa dièse).</summary>
    public static short[] Chime()
    {
        double[] notes = [587.33, 880.00, 987.77, 1479.98];
        const double step = 0.17, ring = 1.6;
        var samples = new double[(int)((step * (notes.Length - 1) + ring) * Rate)];
        for (var n = 0; n < notes.Length; n++)
        {
            var start = (int)(n * step * Rate);
            for (var i = 0; start + i < samples.Length; i++)
            {
                var t = (double)i / Rate;
                var envelope = Math.Min(1, t / 0.005) * Math.Exp(-t * 3.2);
                // La note, plus un partiel de cloche.
                samples[start + i] += envelope *
                    (Math.Sin(Math.Tau * notes[n] * t) + 0.35 * Math.Sin(Math.Tau * notes[n] * 2.76 * t));
            }
        }
        var peak = samples.Max(Math.Abs);
        var end = samples.Length;
        return samples.Select((s, i) => (short)(s / peak * 12000 * Math.Min(1, (end - i) / (0.05 * Rate)))).ToArray();
    }

    /// <summary>Fichier WAV mono 16 bits (pour la galerie).</summary>
    public static byte[] Wav(short[] samples)
    {
        var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8);
        w.Write(36 + samples.Length * 2);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(Rate);
        w.Write(Rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(samples.Length * 2);
        foreach (var s in samples) w.Write(s);
        w.Flush();
        return stream.ToArray();
    }
}
