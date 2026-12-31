namespace Lumera.Core;

/// <summary>La voix propre à chaque créature, fabriquée par le code comme les autres sons.</summary>
public static partial class Sounds
{
    private static string VoiceName(Sound s) =>
        Enum.TryParse<Species>(s.ToString()["Voix".Length..], out var species)
            ? "Voix : " + Creatures.Get(species).Name : s.ToString();

    private static short[] MakeVoice(Sound s) => s switch
    {
        Sound.VoixMeduseCathedrale => Mix(3.0, 5000, (m, r) => { m.Bell(0, 196, 2.6, 0.8); m.Bell(0.5, 294, 2.2, 0.5); m.Bell(1.1, 392, 1.8, 0.4); }),
        Sound.VoixNautileSpirale => Mix(0.9, 5000, (m, r) => { for (var i = 0; i < 4; i++) m.Tone(i * 0.16, 0.12, 420 - i * 60, 520 - i * 60, 0.9 - i * 0.15, 14); }),
        Sound.VoixDragonVarech => Mix(1.1, 4500, (m, r) => { m.Flute(0, 660, 0.3, 0.7); m.Flute(0.26, 990, 0.22, 0.5); m.Flute(0.5, 830, 0.5, 0.6); }),
        Sound.VoixBenitier => Mix(0.8, 8000, (m, r) => { m.Noise(r, 0, 0.06, 1400, 40); m.Tone(0, 0.5, 120, 80, 1, 7); m.Bell(0.12, 880, 0.6, 0.25); }),
        Sound.VoixNudibranche => Mix(0.6, 3500, (m, r) => { m.Tone(0, 0.25, 700, 940, 0.8, 7); m.Tone(0.24, 0.3, 940, 760, 0.6, 7); }),
        Sound.VoixBernardCitadelle => Mix(1.0, 8000, (m, r) => { for (var i = 0; i < 5; i++) m.Noise(r, i * 0.09, 0.03, 1800 - i * 120, 70); m.Bell(0.45, 523, 0.5, 0.35); }),
        Sound.VoixOursinAstre => Mix(0.8, 6000, (m, r) => { for (var i = 0; i < 12; i++) m.Bell(i * 0.04, 1500 + r.Next(900), 0.16, 0.35); }),
        Sound.VoixCalmarEncre => Mix(1.0, 6000, (m, r) => { m.Noise(r, 0, 0.5, 500, 6); m.Tone(0, 0.7, 210, 70, 0.9, 3); m.Tone(0.5, 0.3, 90, 180, 0.6, 9); }),
        Sound.VoixAnguilleFoudre => Mix(0.9, 8500, (m, r) => { for (var i = 0; i < 9; i++) m.Noise(r, i * 0.06 + (i % 2) * 0.01, 0.025, 5000, 90); m.Tone(0, 0.6, 240, 260, 0.5, 4); }),
        Sound.VoixScaphandrier => Mix(1.8, 9000, (m, r) => { m.Noise(r, 0, 0.6, 350, 4); m.Tone(0.1, 1.0, 75, 60, 0.9, 2.5); m.Bell(0.8, 147, 0.9, 0.5); for (var i = 0; i < 5; i++) m.Tone(1.1 + i * 0.11, 0.07, 300 + i * 80, 620 + i * 90, 0.45, 25); }),
        Sound.VoixVerCheminee => Mix(1.2, 7000, (m, r) => { for (var i = 0; i < 10; i++) m.Tone(i * 0.1, 0.08, 130 + r.Next(90), 320 + r.Next(120), 0.8, 20); m.Noise(r, 0, 1.0, 900, 2); }),
        Sound.VoixBaudroieLanterne => Mix(1.4, 5000, (m, r) => { m.Tone(0, 0.7, 55, 45, 1, 3); m.Noise(r, 0.5, 0.12, 700, 25); m.Bell(0.1, 1320, 1.1, 0.25); }),
        Sound.VoixChapeletGouffres => Mix(1.8, 5500, (m, r) => { for (var i = 0; i < 6; i++) m.Bell(i * 0.19, 988 - i * 110, 0.9, 0.4); }),
        Sound.VoixRaieConstellation => Mix(2.4, 4000, (m, r) => { m.Flute(0, 220, 1.0, 0.8); m.Flute(0.8, 330, 1.3, 0.6); m.Bell(1.0, 1760, 1.0, 0.15); }),
        Sound.VoixLampyre => Mix(0.4, 7000, (m, r) => { for (var i = 0; i < 3; i++) m.Tone(i * 0.08, 0.05, 1800 + i * 300, 2300 + i * 300, 0.5, 40); }),
        // Un Martelin : un « hm-ho » grave et bourru.
        Sound.VoixMartelin => Mix(0.7, 6000, (m, _) => { m.Flute(0, 165, 0.22, 1); m.Flute(0.28, 131, 0.36, 0.9); m.Tone(0, 0.2, 82, 80, 0.4, 6); }),
        Sound.VoixMeduse => Mix(1.6, 4500, (m, r) => { m.Bell(0, 1046, 1.4, 0.7); m.Bell(0.35, 1318, 1.2, 0.5); }),
        Sound.VoixTortue => Mix(0.9, 6000, (m, r) => { m.Tone(0, 0.35, 160, 130, 1, 6); m.Tone(0.4, 0.45, 140, 110, 0.8, 6); }),
        Sound.VoixGolem => Mix(1.2, 9000, (m, r) => { m.Noise(r, 0, 0.3, 600, 9); m.Tone(0, 0.5, 90, 70, 1, 5); m.Noise(r, 0.45, 0.4, 400, 8); m.Tone(0.45, 0.7, 70, 55, 0.9, 4); }),
        Sound.VoixBaleine => Mix(3.4, 7500, (m, r) => { m.Tone(0, 1.6, 180, 420, 0.9, 0.7); m.Tone(1.4, 1.9, 420, 140, 1, 0.9); m.Tone(1.4, 1.9, 630, 210, 0.25, 1.2); }),
        Sound.VoixColosse => Mix(1.8, 10000, (m, r) => { m.Tone(0, 1.7, 55, 40, 1, 1.4); m.Noise(r, 0, 1.0, 220, 3); m.Bell(0.5, 220, 1.2, 0.25); }),
        Sound.VoixEtincelle => Mix(0.5, 4000, (m, r) => { for (var i = 0; i < 7; i++) m.Bell(i * 0.035, 2000 + r.Next(1400), 0.2, 0.6); }),
        Sound.VoixHippocampe => Mix(0.7, 4500, (m, r) => { for (var i = 0; i < 5; i++) m.Tone(i * 0.09, 0.07, 600 + i * 90, 1100 + i * 90, 1, 22); }),
        Sound.VoixPlumet => Mix(0.6, 5000, (m, r) => { m.Tone(0, 0.1, 1900, 2700, 1, 9); m.Tone(0.13, 0.08, 2500, 2100, 0.8, 12); m.Tone(0.24, 0.22, 2100, 3000, 0.9, 8); }),
        Sound.VoixOrune => Mix(1.1, 5500, (m, r) => { m.Flute(0, 262, 0.4, 1); m.Flute(0.35, 330, 0.4, 0.8); m.Flute(0.7, 294, 0.4, 0.7); }),
        Sound.VoixAiran => Mix(0.9, 5000, (m, r) => { m.Flute(0, 587.33, 0.3, 1); m.Flute(0.28, 880, 0.55, 0.7); }),
        Sound.VoixAiguillette => Mix(0.35, 3000, (m, r) => { m.Tone(0, 0.08, 500, 1200, 1, 20); m.Tone(0.12, 0.1, 700, 1600, 0.7, 20); }),
        Sound.VoixRequin => Mix(1.0, 7000, (m, r) => { m.Noise(r, 0, 0.9, 300, 3); m.Tone(0, 0.9, 80, 130, 0.8, 2.5); }),
        Sound.VoixCrabe => Mix(0.45, 5000, (m, r) => { for (var i = 0; i < 5; i++) m.Noise(r, i * 0.07 + (i % 2) * 0.02, 0.02, 3800, 130); }),
        Sound.VoixMousseron => Mix(0.6, 4500, (m, r) => { m.Tone(0, 0.14, 380, 520, 1, 12); m.Tone(0.2, 0.3, 520, 430, 0.8, 8); }),
        Sound.VoixRenardBraise => Mix(0.7, 6000, (m, r) => { m.Tone(0, 0.12, 700, 1100, 1, 12); m.Tone(0.2, 0.14, 760, 1250, 1, 10); m.Noise(r, 0.34, 0.3, 2500, 14); }),
        Sound.VoixHibouEcorce => Mix(1.4, 6000, (m, r) => { m.Flute(0, 349.23, 0.3, 1); m.Flute(0.5, 293.66, 0.2, 0.8); m.Flute(0.75, 293.66, 0.55, 0.9); }),
        Sound.VoixLievrePissenlit => Mix(0.4, 4000, (m, r) => { m.Tone(0, 0.07, 1300, 1700, 1, 18); m.Tone(0.12, 0.07, 1500, 1900, 0.8, 18); m.Noise(r, 0.2, 0.18, 5000, 18); }),
        Sound.VoixOursRuche => Mix(1.3, 8500, (m, r) => { m.Tone(0, 1.2, 120, 85, 1, 2.2); m.Noise(r, 0, 0.6, 500, 6); for (var i = 0; i < 20; i++) m.Tone(0.5 + i * 0.03, 0.03, 230, 236, 0.3, 6); }),
        Sound.VoixCerfCerisier => Mix(1.5, 6500, (m, r) => { m.Flute(0, 523.25, 0.5, 1); m.Flute(0.45, 659.25, 0.45, 0.8); m.Bell(0.85, 1046.5, 0.6, 0.4); }),
        Sound.VoixEcureuilPlaneur => Mix(0.45, 4500, (m, r) => { for (var i = 0; i < 6; i++) m.Tone(i * 0.055, 0.035, 2100, 1700, 1, 30); }),
        Sound.VoixPapillonVitrail => Mix(1.0, 3000, (m, r) => { m.Bell(0, 2093, 0.8, 0.7); m.Bell(0.16, 2637, 0.7, 0.5); m.Bell(0.32, 3136, 0.6, 0.35); }),
        Sound.VoixPanthereLiane => Mix(1.2, 7500, (m, r) => { for (var i = 0; i < 24; i++) m.Tone(i * 0.035, 0.035, 95, 80, i < 12 ? i / 12.0 : (24 - i) / 12.0, 4); m.Noise(r, 0.1, 0.8, 500, 3); }),
        Sound.VoixParesseuxJardin => Mix(1.6, 5000, (m, r) => { m.Flute(0, 220, 0.8, 1); m.Flute(0.7, 185, 0.85, 0.8); }),
        Sound.VoixGrenouilleCloche => Mix(0.9, 6000, (m, r) => { m.Bell(0, 440, 0.5, 1); m.Tone(0, 0.12, 180, 260, 0.6, 14); m.Bell(0.38, 554.37, 0.5, 0.9); m.Tone(0.38, 0.12, 200, 290, 0.5, 14); }),
        Sound.VoixToucanLanterne => Mix(0.8, 6000, (m, r) => { for (var i = 0; i < 3; i++) { m.Noise(r, i * 0.2, 0.03, 2400, 90); m.Tone(i * 0.2, 0.13, 900, 650, 1, 14); } }),
        Sound.VoixSerpentPlumes => Mix(1.1, 5500, (m, r) => { m.Noise(r, 0, 0.8, 5500, 3); m.Tone(0.5, 0.55, 800, 1300, 0.35, 5); }),
        Sound.VoixGorilleMousse => Mix(1.3, 8500, (m, r) => { for (var i = 0; i < 4; i++) m.Tone(i * 0.11, 0.09, 110, 70, 1, 22); m.Tone(0.55, 0.65, 130, 90, 0.8, 3.5); }),
        Sound.VoixLezardCristal => Mix(0.7, 4000, (m, r) => { for (var i = 0; i < 5; i++) { m.Noise(r, i * 0.09, 0.015, 4500, 150); m.Bell(i * 0.09, 1760 + i * 110, 0.25, 0.5); } }),
        Sound.VoixScorpionAmbre => Mix(0.8, 5000, (m, r) => { for (var i = 0; i < 12; i++) m.Noise(r, i * 0.035, 0.018, 3000, 140); m.Tone(0.45, 0.3, 320, 260, 0.6, 9); }),
        Sound.VoixVautourVoile => Mix(1.2, 6500, (m, r) => { m.Tone(0, 0.45, 1150, 800, 1, 4); m.Noise(r, 0, 0.4, 2000, 7); m.Tone(0.55, 0.6, 950, 620, 0.7, 4); }),
        Sound.VoixBelierRoc => Mix(0.8, 8000, (m, r) => { m.Noise(r, 0, 0.06, 900, 40); m.Tone(0, 0.2, 140, 90, 1, 14); for (var i = 0; i < 5; i++) m.Tone(0.25 + i * 0.08, 0.1, 300 - i * 12, 270 - i * 12, 0.8, 10); }),
        Sound.VoixVerSables => Mix(1.6, 8500, (m, r) => { m.Noise(r, 0, 1.5, 900, 1.8); m.Tone(0, 1.5, 65, 50, 0.9, 1.5); }),
        Sound.VoixFennecEcho => Mix(1.0, 4500, (m, r) => { for (var e = 0; e < 3; e++) { m.Tone(e * 0.27, 0.1, 1400, 2000, 1.0 / (1 + e * 1.6), 14); m.Tone(e * 0.27 + 0.1, 0.09, 1900, 1500, 0.7 / (1 + e * 1.6), 14); } }),
        Sound.VoixYetiDoux => Mix(1.6, 8000, (m, r) => { m.Flute(0, 147, 0.7, 1); m.Flute(0.6, 175, 0.9, 0.9); m.Noise(r, 0, 1.3, 300, 2.5); }),
        Sound.VoixChevreNuage => Mix(0.9, 5000, (m, r) => { for (var i = 0; i < 8; i++) m.Tone(i * 0.075, 0.09, 880 - i * 18, 800 - i * 18, 1 - i * 0.08, 10); }),
        Sound.VoixAigleTonnerre => Mix(1.6, 9000, (m, r) => { m.Tone(0, 0.5, 1700, 1200, 1, 3); m.Noise(r, 0.35, 1.2, 160, 2.2); m.Tone(0.35, 1.2, 60, 45, 0.9, 2); }),
        Sound.VoixLoupGivre => Mix(2.0, 6500, (m, r) => { m.Flute(0, 392, 0.6, 0.8); m.Tone(0.4, 1.4, 392, 587, 0.9, 1.1); m.Noise(r, 0, 1.6, 3000, 4); }),
        Sound.VoixSalamandreBrume => Mix(0.9, 4500, (m, r) => { m.Noise(r, 0, 0.7, 4000, 5); m.Tone(0.25, 0.3, 420, 700, 0.6, 9); m.Tone(0.55, 0.3, 500, 820, 0.5, 9); }),
        Sound.VoixCygneLune => Mix(1.4, 5500, (m, r) => { m.Flute(0, 698.46, 0.45, 1); m.Flute(0.4, 880, 0.9, 0.8); m.Bell(0.4, 1760, 0.9, 0.15); }),
        Sound.VoixLoutrePerle => Mix(0.6, 5000, (m, r) => { for (var i = 0; i < 3; i++) m.Tone(i * 0.16, 0.11, 900 + i * 60, 1500 + i * 60, 1, 14); }),
        Sound.VoixLibellule => Mix(0.8, 3000, (m, r) => { for (var i = 0; i < 30; i++) m.Tone(i * 0.024, 0.014, 180, 185, i % 2 == 0 ? 1 : 0.4, 3); }),
        Sound.VoixAxolotl => Mix(0.6, 4000, (m, r) => { m.Tone(0, 0.12, 500, 900, 1, 12); m.Tone(0.2, 0.25, 620, 1000, 0.8, 9); }),
        Sound.VoixHeronRoseau => Mix(0.9, 6000, (m, r) => { m.Tone(0, 0.16, 420, 300, 1, 9); m.Noise(r, 0, 0.14, 1400, 20); m.Tone(0.34, 0.4, 380, 250, 0.8, 6); }),
        Sound.VoixRaieManteau => Mix(2.0, 5500, (m, r) => { m.Tone(0, 1.9, 240, 330, 0.8, 1); m.Tone(0, 1.9, 243, 336, 0.6, 1); }),
        Sound.VoixPieuvrePeintre => Mix(0.9, 4500, (m, r) => { for (var i = 0; i < 9; i++) m.Tone(i * 0.08, 0.06, 250 + r.Next(300), 700 + r.Next(300), 0.8, 26); }),
        Sound.VoixMureneRuban => Mix(1.0, 5000, (m, r) => { for (var i = 0; i < 6; i++) m.Noise(r, i * 0.13, 0.06, 1800, 50); m.Tone(0, 0.9, 150, 210, 0.4, 3); }),
        Sound.VoixTortueMarine => Mix(1.3, 5500, (m, r) => { m.Tone(0, 0.5, 200, 150, 1, 4); m.Noise(r, 0, 0.3, 700, 12); m.Tone(0.6, 0.6, 170, 230, 0.8, 4); }),
        Sound.VoixDauphinComete => Mix(1.0, 5000, (m, r) => { m.Tone(0, 0.3, 1200, 2600, 1, 3); m.Tone(0.32, 0.2, 2600, 1800, 0.8, 4); for (var i = 0; i < 8; i++) m.Noise(r, 0.55 + i * 0.045, 0.008, 6000, 200); }),
        Sound.VoixPoissonAbysses => Mix(1.4, 5000, (m, r) => { m.Bell(0, 330, 1.2, 0.8); m.Tone(0.3, 1.0, 95, 85, 0.6, 2); }),
        Sound.VoixHomardForteresse => Mix(1.1, 8500, (m, r) => { for (var i = 0; i < 3; i++) { m.Noise(r, i * 0.22, 0.05, 1600, 60); m.Tone(i * 0.22, 0.12, 120, 80, 1, 18); } m.Tone(0.66, 0.4, 75, 60, 0.7, 5); }),
        Sound.VoixLeviathan => Mix(3.6, 11000, (m, r) => { m.Tone(0, 2.0, 45, 95, 1, 0.6); m.Tone(1.7, 1.8, 95, 38, 1, 0.8); m.Noise(r, 0.3, 3.0, 260, 0.9); m.Tone(0.8, 2.0, 190, 140, 0.25, 1); }),
        Sound.VoixRaieNuages => Mix(2.2, 5000, (m, r) => { m.Flute(0, 440, 1.2, 0.8); m.Flute(0.9, 554.37, 1.2, 0.7); m.Noise(r, 0, 2.0, 900, 1.5); }),
        Sound.VoixColibriPrisme => Mix(0.5, 3500, (m, r) => { for (var i = 0; i < 9; i++) m.Tone(i * 0.045, 0.025, 3200 + (i % 3) * 400, 3600 + (i % 3) * 400, 1, 20); }),
        Sound.VoixLionAile => Mix(1.6, 9500, (m, r) => { m.Tone(0, 0.5, 110, 190, 1, 1.5); m.Tone(0.45, 1.05, 190, 80, 1, 2); m.Noise(r, 0.1, 1.2, 700, 2.5); }),
        Sound.VoixBallonneau => Mix(0.7, 4500, (m, r) => { m.Tone(0, 0.3, 250, 500, 1, 5); m.Noise(r, 0.32, 0.3, 1800, 12); m.Tone(0.32, 0.25, 480, 300, 0.5, 9); }),
        Sound.VoixPhenix => Mix(2.0, 7500, (m, r) => { m.Flute(0, 783.99, 0.4, 1); m.Flute(0.35, 1046.5, 0.45, 0.9); m.Flute(0.75, 1318.5, 1.2, 0.8); for (var i = 0; i < 8; i++) m.Bell(0.8 + i * 0.1, 2093 + r.Next(900), 0.4, 0.2); }),
        Sound.VoixChauveSouris => Mix(0.4, 3000, (m, r) => { for (var i = 0; i < 4; i++) m.Tone(i * 0.07, 0.03, 5200, 3800, 1, 25); }),
        Sound.VoixTaupeGeode => Mix(0.8, 6000, (m, r) => { for (var i = 0; i < 6; i++) m.Noise(r, i * 0.07, 0.04, 1200, 50); m.Bell(0.45, 987.77, 0.3, 0.5); m.Tone(0.45, 0.2, 500, 650, 0.6, 14); }),
        Sound.VoixAraigneeTisseuse => Mix(1.0, 4000, (m, r) => { m.Pluck(r, 0, 659.25, 0.5, 1); m.Pluck(r, 0.18, 783.99, 0.5, 0.8); m.Pluck(r, 0.36, 587.33, 0.6, 0.9); for (var i = 0; i < 6; i++) m.Noise(r, 0.6 + i * 0.04, 0.01, 3500, 160); }),
        Sound.VoixFeuFollet => Mix(1.3, 3500, (m, r) => { m.Tone(0, 1.2, 660, 990, 0.6, 1.5); m.Tone(0, 1.2, 667, 1001, 0.6, 1.5); m.Noise(r, 0.1, 0.9, 2500, 4); }),
        Sound.VoixTortueMontagne => Mix(3.0, 11000, (m, r) => { m.Tone(0, 1.4, 52, 62, 1, 0.9); m.Noise(r, 0, 1.0, 200, 2); m.Tone(1.3, 1.6, 62, 41, 1, 1); m.Noise(r, 1.4, 1.2, 150, 1.8); }),
        Sound.VoixGolemMontagne => Mix(2.6, 11000, (m, r) => { m.Noise(r, 0, 2.2, 180, 1.5); m.Tone(0, 1.2, 48, 40, 1, 1.5); m.Tone(1.1, 1.4, 62, 34, 1, 1.3); for (var i = 0; i < 6; i++) m.Noise(r, 0.3 + i * 0.28, 0.12, 700, 25); }),
        Sound.VoixGuivreCavernes => Mix(2.2, 10000, (m, r) => { m.Noise(r, 0, 1.0, 4500, 3); m.Tone(0.5, 1.6, 130, 60, 1, 1.3); for (var e = 0; e < 3; e++) m.Tone(1.1 + e * 0.3, 0.2, 900, 500, 0.35 / (1 + e), 8); }),
        Sound.VoixHarpieOrage => Mix(2.0, 9000, (m, r) => { m.Flute(0, 880, 0.4, 0.8); m.Tone(0.3, 0.8, 1300, 2100, 1, 2); m.Noise(r, 1.1, 0.8, 200, 2.5); m.Noise(r, 1.1, 0.08, 6000, 40); }),
        Sound.VoixLeviathanNuages => Mix(3.8, 10000, (m, r) => { m.Flute(0, 110, 1.8, 1); m.Flute(1.4, 147, 1.6, 0.9); m.Tone(2.4, 1.3, 165, 82, 0.8, 1); m.Noise(r, 0, 3.4, 600, 0.8); m.Bell(1.6, 880, 2, 0.2); }),
        // Les légendaires : longs, graves, à plusieurs voix.
        Sound.VoixFeeDragonAncestrale => Mix(3.6, 9000, (m, r) => { m.Flute(0, 293.66, 1.4, 1); m.Flute(0.5, 440, 1.6, 0.8); m.Flute(1.4, 587.33, 2, 0.9); m.Tone(0, 2.6, 73, 110, 0.6, 0.8); for (var i = 0; i < 12; i++) m.Bell(1.2 + i * 0.15, 1760 + r.Next(1200), 0.5, 0.18); }),
        Sound.VoixDrakeAncestral => Mix(3.0, 11000, (m, r) => { m.Tone(0, 1.0, 70, 150, 1, 0.9); m.Tone(0.8, 2.0, 160, 45, 1, 1); m.Noise(r, 0.2, 2.4, 900, 1.2); for (var i = 0; i < 8; i++) m.Noise(r, 0.9 + i * 0.16, 0.05, 2600, 50); }),
        Sound.VoixBasilicAncestral => Mix(3.4, 10000, (m, r) => { m.Tone(0, 1.6, 44, 58, 1, 0.8); m.Tone(1.4, 1.9, 60, 36, 1, 0.9); m.Noise(r, 0, 3.0, 260, 1); m.Bell(0.4, 523.25, 2.4, 0.35); m.Bell(1.5, 392, 1.8, 0.3); }),
        Sound.VoixOrqueAncestrale => Mix(3.8, 7500, (m, r) => { m.Tone(0, 1.3, 220, 660, 0.9, 0.8); m.Tone(1.1, 1.2, 740, 330, 0.8, 1); m.Tone(2.2, 1.5, 180, 520, 0.9, 0.8); m.Tone(0, 3.6, 55, 49, 0.5, 0.5); m.Noise(r, 0, 3.4, 400, 0.8); }),
        Sound.VoixHydreRoseaux => Mix(2.2, 9500, (m, r) => { for (var h = 0; h < 3; h++) { m.Tone(h * 0.45, 0.8, 140 + h * 55, 80 + h * 30, 1, 2.5); m.Noise(r, h * 0.45, 0.5, 3000, 8); } }),
        // Un long soupir creux qui descend.
        Sound.VoixSongecreux => Mix(2.4, 6000, (m, r) => { m.Noise(r, 0, 2.2, 420, 1.6); m.Flute(0.1, 155.56, 1.2, 0.8); m.Flute(1.1, 116.54, 1.2, 0.7); }),
        // Des murmures hachés, puis une note pâle.
        Sound.VoixChuchoteur => Mix(1.8, 4000, (m, r) => { for (var i = 0; i < 9; i++) m.Noise(r, i * 0.13 + (i % 3) * 0.03, 0.1, 2600 + (i % 4) * 700, 20); m.Tone(0.9, 0.8, 1245, 1175, 0.18, 3); }),
        // Bois qui claque, fil qui grince.
        Sound.VoixPantin => Mix(1.1, 6500, (m, r) => { foreach (var at in (double[])[0, 0.11, 0.3, 0.36, 0.62]) { m.Noise(r, at, 0.03, 1900, 90); m.Tone(at, 0.07, 430, 300, 0.7, 40); } m.Tone(0.65, 0.4, 700, 1180, 0.35, 5); }),
        // Une aspiration, puis un claquement sourd.
        Sound.VoixMangeReves => Mix(1.5, 8500, (m, r) => { m.Tone(0, 1.0, 70, 240, 0.7, 0.4); m.Noise(r, 0, 1.0, 900, 0.8); m.Noise(r, 1.1, 0.12, 600, 25); m.Tone(1.1, 0.35, 110, 55, 1, 9); }),
        // Un brame fêlé, à deux voix qui frottent.
        Sound.VoixBrameNuit => Mix(2.4, 9500, (m, r) => { m.Tone(0, 0.9, 150, 330, 0.8, 0.6); m.Tone(0.85, 1.4, 330, 110, 1, 1.2); m.Tone(0.85, 1.4, 349, 104, 0.6, 1.2); m.Noise(r, 0.2, 1.6, 800, 2); }),
        // Des ongles qui courent sur la pierre.
        Sound.VoixMainRampante => Mix(0.9, 5000, (m, r) => { for (var i = 0; i < 11; i++) m.Noise(r, i * 0.055 + (i % 2) * 0.015, 0.02, 2800 + (i % 3) * 600, 140); m.Noise(r, 0.55, 0.3, 500, 9); }),
        // Un sifflement de gabier.
        Sound.VoixEcumeur => Mix(0.8, 5500, (m, r) => { m.Tone(0, 0.2, 900, 1500, 1, 5); m.Tone(0.24, 0.45, 1500, 800, 0.9, 4); m.Noise(r, 0, 0.6, 1800, 6); }),
        // Une corne de brume grave, puis un grondement de houle.
        Sound.VoixCapitaineEcumeur => Mix(2.0, 9000, (m, r) => { m.Tone(0, 1.3, 98, 92, 1, 0.8); m.Tone(0, 1.3, 147, 139, 0.5, 1); m.Noise(r, 0.9, 1.0, 350, 2.5); }),
        _ => throw new ArgumentOutOfRangeException(nameof(s)),
    };
}
