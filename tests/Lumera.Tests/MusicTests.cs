using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

public sealed class MusicTests(ITestOutputHelper output)
{
    [Fact]
    public void Chaque_theme_remplit_ses_mesures_et_suit_ses_accords()
    {
        foreach (var (mood, scores) in Scores.All)
        {
            Assert.Equal(Scores.PerMood, scores.Length);
            foreach (var s in scores)
            foreach (var (theme, chords) in new[] { (s.ThemeA, s.ChordsA), (s.ThemeB, s.ChordsB) })
            {
                var bars = Composer.Theme(theme);
                var degrees = Composer.Chords(chords);
                Assert.Equal(4, bars.Length);
                Assert.Equal(4, degrees.Length);
                for (var b = 0; b < 4; b++)
                {
                    Assert.True(Math.Abs(bars[b].Sum(n => n.Beats) - s.Beats) < 1e-9, $"{s.Title}, mesure {b + 1} : durée");
                    // La première note d'une mesure appartient à l'accord (fondamentale, tierce, quinte ou septième).
                    if (bars[b][0].Degree is { } d)
                        Assert.True((d - degrees[b] + 70) % 7 is 0 or 2 or 4 or 6, $"{s.Title} ({mood}), mesure {b + 1} : {d} sur {degrees[b]}");
                }
            }
        }
    }

    [Fact]
    public void Chaque_morceau_est_long_doux_sans_saturer_ni_claquer()
    {
        var clock = new System.Diagnostics.Stopwatch();
        foreach (var mood in Enum.GetValues<Mood>())
            for (var i = 0; i < Scores.PerMood; i++)
            {
                clock.Restart();
                var music = Synth.Render(mood, i);
                var taken = clock.ElapsedMilliseconds;
                var s = music.Samples;
                var peak = s.Max(v => Math.Abs((int)v));
                var rms = Math.Sqrt(s.Average(v => (double)v * v));
                var jump = 0;
                for (var k = 2; k < s.Length; k++) jump = Math.Max(jump, Math.Abs(s[k] - s[k - 2]));
                output.WriteLine($"{mood} {i} « {Scores.Get(mood, i).Title} » : {music.Seconds:F0} s, crête {peak}, moyenne {rms:F0}, saut {jump}, calcul {taken} ms");
                Assert.InRange(music.Seconds, 60, 200);
                Assert.InRange(peak, 4000, 12000);
                Assert.InRange(rms, 900, 3200);
                Assert.True(jump < 5000, $"{mood} {i} : saut de {jump}");
                Assert.True(Math.Abs((int)s[0]) < 50 && Math.Abs((int)s[^1]) < 50 && Math.Abs((int)s[^2]) < 50);
            }
    }

    /// <summary>Pour écouter : LUMERA_ECOUTE=dossier dotnet test --filter Ecrit_des_exemples.</summary>
    [Fact]
    public void Ecrit_des_exemples_a_ecouter_si_on_le_demande()
    {
        if (Environment.GetEnvironmentVariable("LUMERA_ECOUTE") is not { Length: > 0 } folder) return;
        Directory.CreateDirectory(folder);
        foreach (var mood in Enum.GetValues<Mood>())
            File.WriteAllBytes(Path.Combine(folder, $"musique-{mood}.wav"), Sounds.Wav(Synth.Render(mood, 0).Samples, 2));
        foreach (var species in (Species[])[Species.Pelotin, Species.CerfLanterne, Species.Drake])
        for (var v = 0; v < Sounds.CallVariants; v++)
            File.WriteAllBytes(Path.Combine(folder, $"cri-{species}-{v}.wav"), Sounds.Wav(Sounds.Call(species, v)));
    }

    [Fact]
    public void Le_meme_morceau_est_identique_a_chaque_calcul() =>
        Assert.Equal(Synth.Render(Mood.Danger, 1).Samples, Synth.Render(Mood.Danger, 1).Samples);

    private static List<(double At, Cue Cue)> Run(MusicDirector director, double seconds, Func<double, Mood> mood, double length = 100)
    {
        var cues = new List<(double, Cue)>();
        double end = 0;
        for (var t = 0.0; t < seconds; t += 0.1)
            if (director.Update(0.1, mood(t), t < end, _ => true) is { } cue)
            {
                cues.Add((t, cue));
                end = cue.Play is null ? t : t + length;
            }
        return cues;
    }

    [Fact]
    public void Des_silences_separent_les_morceaux_et_le_suivant_change()
    {
        var cues = Run(new MusicDirector(new Random(1)), 1500, _ => Mood.Jour);
        Assert.True(cues.Count >= 4);
        for (var i = 1; i < cues.Count; i++)
        {
            Assert.InRange(cues[i].At - cues[i - 1].At - 100, 59, 151);
            Assert.NotEqual(cues[i - 1].Cue.Play, cues[i].Cue.Play);
        }
    }

    [Fact]
    public void Le_danger_arrive_vite_puis_s_efface()
    {
        var cues = Run(new MusicDirector(new Random(2)), 90, t => t is > 30 and < 60 ? Mood.Danger : Mood.Jour);
        var alarm = cues.First(c => c.Cue.Play?.Mood == Mood.Danger);
        Assert.InRange(alarm.At, 30, 31.5);
        var calm = cues.First(c => c.At > 60);
        Assert.Null(calm.Cue.Play);
        Assert.InRange(calm.At, 67, 70);
    }

    [Fact]
    public void Un_court_passage_dans_un_autre_lieu_ne_coupe_pas_la_musique()
    {
        var cues = Run(new MusicDirector(new Random(3)), 90, t => t is > 40 and < 43 ? Mood.Eau : Mood.Jour);
        Assert.Single(cues);
    }

    [Fact]
    public void Les_cris_varient_sans_saturer()
    {
        foreach (var species in Enum.GetValues<Species>())
            for (var v = 0; v < Sounds.CallVariants; v++)
            {
                var samples = Sounds.Call(species, v);
                Assert.InRange(samples.Max(x => Math.Abs((int)x)), 500, 12000);
                Assert.True(Math.Abs((int)samples[^1]) < 900, $"{species} {v}");
            }
    }

    [Fact]
    public void Les_creatures_se_font_entendre_chacune_a_son_tour()
    {
        var chooser = new CallChooser(new Random(4));
        (int, Species, double)[] near = [(1, Species.Pelotin, 4), (2, Species.Pelotin, 6), (3, Species.Drake, 40)];
        var heard = new List<(double At, int Id)>();
        for (var t = 0.0; t < 120; t += 0.1)
            if (chooser.Update(0.1, near) is { } call) heard.Add((t, call.Id));
        Assert.InRange(heard.Count, 8, 25);
        Assert.DoesNotContain(heard, h => h.Id == 3);
        for (var i = 1; i < heard.Count; i++) Assert.True(heard[i].At - heard[i - 1].At > 2.4);
    }
}
