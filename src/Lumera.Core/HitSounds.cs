namespace Lumera.Core;

/// <summary>Le cri d'une créature frappée, et celui de sa mort, selon sa famille. Fabriqués par le code.</summary>
public static partial class Sounds
{
    public static short[] Cry(HurtFamily family, bool death) => (family, death) switch
    {
        (HurtFamily.Menue, false) => Mix(0.18, 6500, (m, _) => m.Tone(0, 0.16, 1500, 950, 1, 14)),
        (HurtFamily.Menue, true) => Mix(0.6, 6500, (m, _) => { m.Tone(0, 0.2, 1400, 900, 1, 8); m.Tone(0.22, 0.34, 1000, 420, 0.7, 7); }),
        (HurtFamily.Bete, false) => Mix(0.24, 8500, (m, r) => { m.Tone(0, 0.22, 420, 250, 1, 11); m.Tone(0, 0.2, 640, 380, 0.3, 14); m.Noise(r, 0, 0.05, 1200, 60); }),
        (HurtFamily.Bete, true) => Mix(0.9, 8500, (m, r) => { m.Tone(0, 0.8, 380, 130, 1, 3.5); m.Tone(0, 0.6, 570, 200, 0.3, 5); m.Noise(r, 0.6, 0.25, 350, 14); }),
        (HurtFamily.Grande, false) => Mix(0.45, 10000, (m, r) => { m.Tone(0, 0.42, 150, 90, 1, 6); m.Noise(r, 0, 0.2, 500, 18); }),
        (HurtFamily.Grande, true) => Mix(1.8, 10500, (m, r) => { m.Tone(0, 1.6, 160, 45, 1, 1.6); m.Tone(0, 1.2, 240, 70, 0.3, 2.5); m.Noise(r, 0.7, 0.6, 250, 6); }),
        (HurtFamily.Oiseau, false) => Mix(0.22, 6000, (m, r) => { m.Tone(0, 0.09, 1800, 2600, 1, 12); m.Tone(0.1, 0.1, 2400, 1500, 0.8, 14); m.Noise(r, 0, 0.12, 3000, 30); }),
        (HurtFamily.Oiseau, true) => Mix(0.8, 6000, (m, r) => { m.Tone(0, 0.3, 2200, 1500, 1, 6); m.Tone(0.28, 0.45, 1600, 600, 0.8, 5); for (var i = 0; i < 4; i++) m.Noise(r, 0.3 + i * 0.1, 0.06, 2000, 40); }),
        (HurtFamily.Reptile, false) => Mix(0.35, 8500, (m, r) => { m.Noise(r, 0, 0.3, 4000, 9); m.Tone(0, 0.26, 260, 170, 0.8, 9); }),
        (HurtFamily.Reptile, true) => Mix(1.3, 9000, (m, r) => { m.Tone(0, 1.1, 280, 70, 1, 2.4); m.Noise(r, 0.2, 1.0, 3000, 3.5); }),
        (HurtFamily.Aquatique, false) => Mix(0.25, 6500, (m, r) => { m.Tone(0, 0.12, 300, 900, 1, 14); m.Noise(r, 0, 0.2, 900, 16); }),
        (HurtFamily.Aquatique, true) => Mix(1.0, 6500, (m, r) => { m.Noise(r, 0, 0.4, 700, 7); for (var i = 0; i < 7; i++) m.Tone(0.1 + i * 0.1, 0.08, 500 - i * 35, 900 - i * 50, 0.8 - i * 0.08, 20); }),
        (HurtFamily.Insecte, false) => Mix(0.16, 6000, (m, r) => { for (var i = 0; i < 4; i++) m.Noise(r, i * 0.035, 0.018, 3800, 130); m.Tone(0, 0.12, 700, 480, 0.5, 20); }),
        (HurtFamily.Insecte, true) => Mix(0.6, 6500, (m, r) => { m.Noise(r, 0, 0.08, 2500, 40); for (var i = 0; i < 9; i++) m.Noise(r, 0.08 + i * (0.03 + i * 0.004), 0.015, 3200, 150); }),
        (HurtFamily.Pierre, false) => Mix(0.28, 9500, (m, r) => { m.Noise(r, 0, 0.12, 1500, 30); m.Tone(0, 0.22, 130, 90, 1, 14); }),
        (HurtFamily.Pierre, true) => Mix(1.3, 10000, (m, r) => { for (var i = 0; i < 8; i++) { m.Noise(r, i * 0.11, 0.14, 900 - i * 60, 24); m.Tone(i * 0.11, 0.1, 140 - i * 8, 70, 0.6, 20); } }),
        (HurtFamily.Esprit, false) => Mix(0.4, 5000, (m, r) => { m.Tone(0, 0.36, 520, 300, 0.7, 6); m.Tone(0, 0.36, 531, 312, 0.7, 6); m.Noise(r, 0, 0.3, 1500, 9); }),
        (HurtFamily.Esprit, true) => Mix(1.8, 5500, (m, r) => { m.Tone(0, 1.6, 440, 110, 0.7, 1.4); m.Tone(0, 1.6, 447, 118, 0.7, 1.4); m.Noise(r, 0.2, 1.4, 2200, 2.5); m.Bell(0.9, 1318.5, 0.8, 0.2); }),
        (HurtFamily.Personne, false) => Mix(0.22, 7500, (m, _) => { m.Flute(0, 370, 0.1, 1); m.Tone(0.06, 0.15, 340, 260, 0.8, 12); }),
        _ => Mix(0.9, 7000, (m, r) => { m.Tone(0, 0.7, 330, 170, 1, 3); m.Tone(0, 0.5, 660, 340, 0.2, 5); m.Noise(r, 0.6, 0.2, 400, 16); }),
    };
}
