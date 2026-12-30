namespace Lumera.Core;

/// <summary>Une note à jouer : quand, combien de temps (secondes), sa hauteur MIDI, sa force et sa place à gauche ou à droite.</summary>
public readonly record struct Note(double Start, double Length, int Pitch, double Volume, double Pan, Instrument Instrument);

/// <summary>
/// Développe une partition en un morceau complet : introduction, thème, variation, second thème,
/// reprise et fin. Le même résultat à chaque fois.
/// </summary>
public static class Composer
{
    private static readonly int[][] Modes =
    [
        [0, 2, 4, 5, 7, 9, 11], [0, 2, 3, 5, 7, 8, 10], [0, 2, 3, 5, 7, 9, 10],
        [0, 2, 4, 6, 7, 9, 11], [0, 2, 4, 5, 7, 9, 10], [0, 1, 3, 5, 7, 8, 10],
    ];

    /// <summary>Une note du thème ; Degree vaut null pour un silence.</summary>
    public readonly record struct Step(int? Degree, double Beats);

    public static Step[][] Theme(string text) => text.Split('|').Select(bar =>
        bar.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word =>
        {
            var parts = word.Split(':');
            return new Step(parts[0] == "r" ? null : int.Parse(parts[0]),
                double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
        }).ToArray()).ToArray();

    public static int[] Chords(string text) => text.Split(' ').Select(int.Parse).ToArray();

    /// <summary>La hauteur MIDI d'un degré de la gamme, à partir de la tonique donnée.</summary>
    private static int Pitch(Mode mode, int tonic, int degree)
    {
        var octave = (int)Math.Floor(degree / 7.0);
        return tonic + 12 * octave + Modes[(int)mode][degree - 7 * octave];
    }

    private enum Part { Intro, Theme, Variation, Second, Reprise, Coda }

    public static List<Note> Compose(Score s)
    {
        var notes = new List<Note>();
        var random = new Random(s.Key * 1000 + s.Tempo);
        Step[][] themeA = Theme(s.ThemeA), themeB = Theme(s.ThemeB);
        int[] chordsA = Chords(s.ChordsA), chordsB = Chords(s.ChordsB);
        var beat = 60.0 / s.Tempo;
        var bar = beat * s.Beats;
        // La mélodie chante entre le do 4 et le do 6 environ.
        var tonic = 60 + s.Key - (s.Key > 6 ? 12 : 0);
        var high = tonic < 62 ? tonic + 12 : tonic;
        var time = 0.0;

        void Play(double at, double length, int pitch, double volume, double pan, Instrument instrument) =>
            notes.Add(new(at + (random.NextDouble() - 0.5) * 0.012, length, pitch,
                volume * (0.92 + random.NextDouble() * 0.16), pan, instrument));

        void Melody(Step[] steps, Instrument instrument, double volume, double pan, bool ornate, int shift)
        {
            var at = time;
            foreach (var step in steps)
            {
                var length = step.Beats * beat;
                if (step.Degree is { } d)
                {
                    var degree = d + shift;
                    if (ornate && step.Beats >= 2)
                    {
                        // Une note longue se brode : elle monte d'un degré puis revient.
                        var piece = length / 4;
                        Play(at, piece * 2, Pitch(s.Mode, high, degree), volume, pan, instrument);
                        Play(at + piece * 2, piece, Pitch(s.Mode, high, degree + 1), volume * 0.7, pan, instrument);
                        Play(at + piece * 3, piece, Pitch(s.Mode, high, degree), volume * 0.8, pan, instrument);
                    }
                    else Play(at, length * 0.96, Pitch(s.Mode, high, degree), volume, pan, instrument);
                }
                at += length;
            }
        }

        void Comp(Accompaniment style, int chord, double volume)
        {
            var low = tonic - 12;
            int Tone(int i) => Pitch(s.Mode, low, chord + i);
            switch (style)
            {
                case Accompaniment.Arpege:
                    int[] shape = [0, 4, 7, 9, 11, 9, 7, 4];
                    for (var i = 0; i < s.Beats * 2; i++)
                        Play(time + i * beat / 2, beat * 1.6, Tone(shape[i % 8]), volume * (i == 0 ? 0.8 : 0.55), -0.35 + i % 4 * 0.08, s.Comp);
                    break;
                case Accompaniment.Valse:
                    Play(time, beat * 1.4, Tone(0), volume * 0.8, -0.3, s.Comp);
                    for (var i = 1; i < s.Beats; i++)
                    {
                        Play(time + i * beat, beat * 0.9, Tone(4), volume * 0.45, -0.25, s.Comp);
                        Play(time + i * beat, beat * 0.9, Tone(9), volume * 0.45, -0.4, s.Comp);
                    }
                    break;
                case Accompaniment.Balance:
                    for (var i = 0; i < s.Beats; i++)
                        Play(time + i * beat, beat * 1.8, Tone((i % 2 == 0 ? i == 0 ? 0 : 4 : 9)), volume * 0.65, -0.3, s.Comp);
                    break;
                case Accompaniment.Accords:
                    foreach (var (i, k) in new[] { (0, 0), (4, 1), (9, 2) })
                        Play(time + k * 0.06, bar, Tone(i), volume * 0.5, -0.4 + k * 0.3, s.Comp);
                    break;
                default:
                    int[] figure = [0, 4, 7, 4];
                    for (var i = 0; i < s.Beats * 2; i++)
                        Play(time + i * beat / 2, beat * 0.45, Tone(figure[i % 4]), volume * (i % 2 == 0 ? 0.7 : 0.45), -0.3, s.Comp);
                    break;
            }
        }

        void Low(int chord, double volume)
        {
            var low = tonic - 24;
            if (low < 36) low += 12;
            int Tone(int i) => Pitch(s.Mode, low, chord > 3 ? chord - 7 + i : chord + i);
            switch (s.Bass)
            {
                case BassLine.Tenue:
                    Play(time, bar * 0.98, Tone(0), volume, 0, Instrument.Basse);
                    break;
                case BassLine.Deux:
                    var half = Math.Ceiling(s.Beats / 2.0) * beat;
                    Play(time, half * 0.95, Tone(0), volume, 0, Instrument.Basse);
                    Play(time + half, (bar - half) * 0.95, Tone(4), volume * 0.75, 0, Instrument.Basse);
                    break;
                case BassLine.Marche:
                    int[] walk = [0, 2, 4, 5];
                    for (var i = 0; i < s.Beats; i++)
                        Play(time + i * beat, beat * 0.85, Tone(walk[i]), volume * 0.8, 0, Instrument.Basse);
                    break;
                default:
                    for (var i = 0; i < s.Beats * 2; i++)
                        Play(time + i * beat / 2, beat * 0.4, Tone(i % 4 == 3 ? 7 : 0), volume * (i % 2 == 0 ? 0.9 : 0.55), 0, Instrument.Basse);
                    break;
            }
        }

        void Percussion(double volume)
        {
            for (var i = 0; i < s.Beats; i++)
            {
                var at = time + i * beat;
                switch (s.Drums)
                {
                    case Drums.Douce:
                        if (i == 0) Play(at, 0.3, 36, volume * 0.8, 0, Instrument.GrosseCaisse);
                        Play(at + beat / 2, 0.08, 80, volume * 0.28, 0.45, Instrument.Secoueur);
                        break;
                    case Drums.Balais:
                        if (i == 0) Play(at, 0.3, 36, volume * 0.55, 0, Instrument.GrosseCaisse);
                        if (i % 2 == 1) Play(at, 0.25, 60, volume * 0.4, -0.2, Instrument.Balai);
                        break;
                    case Drums.Guerre:
                        if (i == 0 || i == 2) Play(at, 0.35, 36, volume, 0, Instrument.GrosseCaisse);
                        Play(at, 0.3, 45, volume * (i == 0 ? 0.7 : 0.45), -0.35, Instrument.Tambour);
                        Play(at + beat / 2, 0.25, 50, volume * 0.3, 0.35, Instrument.Tambour);
                        if (i == s.Beats - 1) Play(at + beat * 0.75, 0.2, 52, volume * 0.45, 0.2, Instrument.Tambour);
                        break;
                }
            }
        }

        // Huit mesures : le thème, puis sa réponse qui revient se poser sur la tonique.
        void Section(Part part, Step[][] theme, int[] chords, Accompaniment style)
        {
            var bars = part is Part.Intro ? 4 : 8;
            for (var b = 0; b < bars; b++, time += bar)
            {
                var closing = b == 7;
                var chord = closing ? 0 : chords[b % 4];
                var line = closing
                    ? [new Step(theme[3].LastOrDefault(n => n.Degree is not null).Degree > 3 ? 7 : 0, s.Beats)]
                    : theme[b % 4];
                // L'introduction entre instrument après instrument.
                if (part != Part.Intro || b >= 2) Comp(style, chord, part == Part.Second ? 0.34 : 0.3);
                if (part is Part.Intro)
                {
                    Play(time, bar * 1.05, Pitch(s.Mode, tonic - 12, chord), 0.12, -0.5, Instrument.Cordes);
                    Play(time, bar * 1.05, Pitch(s.Mode, tonic - 12, chord + 4), 0.1, 0.5, Instrument.Cordes);
                    continue;
                }
                if (part is Part.Second or Part.Reprise or Part.Variation)
                {
                    Play(time, bar * 1.05, Pitch(s.Mode, tonic - 12, chord + 2), 0.09, -0.5, Instrument.Cordes);
                    Play(time, bar * 1.05, Pitch(s.Mode, tonic - 12, chord + 4), 0.09, 0.5, Instrument.Cordes);
                }
                if (part != Part.Theme || b >= 4) Low(chord, 0.34);
                if (part != Part.Theme) Percussion(0.4);
                switch (part)
                {
                    case Part.Theme:
                        Melody(line, s.Lead, 0.55, 0.15, false, 0);
                        break;
                    case Part.Variation:
                        Melody(line, s.Second, 0.5, 0.2, !closing, 0);
                        break;
                    case Part.Second:
                        Melody(line, s.Second, 0.5, -0.1, false, 0);
                        // La seconde voix répond doucement, une tierce en dessous.
                        if (b >= 4) Melody(line, s.Lead, 0.22, 0.4, false, -2);
                        break;
                    default:
                        Melody(line, s.Lead, 0.55, 0.15, b is >= 4 and < 7, 0);
                        Melody(line, Instrument.Celesta, 0.12, -0.45, false, 7);
                        break;
                }
            }
        }

        Section(Part.Intro, themeA, chordsA, s.StyleA);
        Section(Part.Theme, themeA, chordsA, s.StyleA);
        Section(Part.Variation, themeA, chordsA, s.StyleA);
        Section(Part.Second, themeB, chordsB, s.StyleB);
        Section(Part.Reprise, themeA, chordsA, s.StyleA);

        // La fin : un accord suspendu, puis la tonique qui s'éteint en ralentissant.
        Play(time, bar, Pitch(s.Mode, high, 4), 0.4, 0.15, s.Lead);
        Comp(Accompaniment.Accords, chordsA[3] == 0 ? 3 : chordsA[3], 0.3);
        Low(chordsA[3] == 0 ? 3 : chordsA[3], 0.28);
        time += bar;
        var end = bar * 1.6;
        Play(time, end, Pitch(s.Mode, high, 0), 0.42, 0.15, s.Lead);
        foreach (var (degree, k) in new[] { (0, 0), (4, 1), (7, 2), (9, 3), (14, 4) })
            Play(time + k * beat * 0.4, end - k * beat * 0.4, Pitch(s.Mode, tonic - 12, degree), 0.22, -0.4 + k * 0.2, Instrument.Harpe);
        Play(time, end, Pitch(s.Mode, tonic - 24 < 36 ? tonic - 12 : tonic - 24, 0), 0.3, 0, Instrument.Basse);
        Play(time, end, Pitch(s.Mode, tonic - 12, 2), 0.1, -0.5, Instrument.Cordes);
        Play(time, end, Pitch(s.Mode, tonic - 12, 4), 0.1, 0.5, Instrument.Cordes);
        return notes;
    }
}
