namespace Lumera.Core;

/// <summary>Les sons du jeu. N'ajouter qu'à la fin.</summary>
public enum Sound
{
    Carillon, Casser, Poser, PasHerbe, PasPierre, PasBois, PasSable, Eau, Manger, Sifflet, Don, Choc,
    Cerf, Pelotin, Veilleur, FeeDragon, Drake,
    AmbianceJour, AmbianceNuit, AmbianceGrotte, MusiqueJour, MusiqueNuit, Balancin, AmbianceJungle, Fouisseur, AmbianceCanyon, Rodeur, Kitsa, Orque, Basilic, AmbiancePluie, Cabri, AmbiancePics, Dragon, AmbianceLacs, Carpe, Neli, Clochette,
    // Une voix par créature (Voices.cs).
    VoixMeduse, VoixTortue, VoixGolem, VoixBaleine, VoixColosse, VoixEtincelle,
    VoixHippocampe, VoixPlumet, VoixOrune, VoixAiran, VoixAiguillette, VoixRequin,
    VoixCrabe, VoixMousseron, VoixRenardBraise, VoixHibouEcorce, VoixLievrePissenlit, VoixOursRuche,
    VoixCerfCerisier, VoixEcureuilPlaneur, VoixPapillonVitrail, VoixPanthereLiane, VoixParesseuxJardin, VoixGrenouilleCloche,
    VoixToucanLanterne, VoixSerpentPlumes, VoixGorilleMousse, VoixLezardCristal, VoixScorpionAmbre, VoixVautourVoile,
    VoixBelierRoc, VoixVerSables, VoixFennecEcho, VoixYetiDoux, VoixChevreNuage, VoixAigleTonnerre,
    VoixLoupGivre, VoixSalamandreBrume, VoixCygneLune, VoixLoutrePerle, VoixLibellule, VoixAxolotl,
    VoixHeronRoseau, VoixRaieManteau, VoixPieuvrePeintre, VoixMureneRuban, VoixTortueMarine, VoixDauphinComete,
    VoixPoissonAbysses, VoixHomardForteresse, VoixLeviathan, VoixRaieNuages, VoixColibriPrisme, VoixLionAile,
    VoixBallonneau, VoixPhenix, VoixChauveSouris, VoixTaupeGeode, VoixAraigneeTisseuse, VoixFeuFollet,
    VoixTortueMontagne,
    VoixGolemMontagne, VoixGuivreCavernes, VoixHarpieOrage, VoixLeviathanNuages, VoixHydreRoseaux,
    VoixSongecreux, VoixChuchoteur, VoixPantin, VoixMangeReves, VoixBrameNuit, VoixMainRampante,
    VoixEcumeur, VoixCapitaineEcumeur,
    VoixMeduseCathedrale, VoixNautileSpirale, VoixDragonVarech, VoixBenitier, VoixNudibranche, VoixBernardCitadelle, VoixOursinAstre, VoixCalmarEncre, VoixAnguilleFoudre, VoixScaphandrier, VoixVerCheminee,
    VoixBaudroieLanterne, VoixChapeletGouffres, VoixRaieConstellation, VoixLampyre,
    // Les sensations : coup reçu, coup donné, bloc qu'on frappe, repas, boisson.
    Aie, Impact, Toc, Croque, Gorgee,
    // La plante-mâchoire qui referme ses gueules.
    Claquement,
    // Les armes.
    BandeArc, TirArc, Lancer, Sarbacane, Eclair, Eclatement, CoupLourd, Parade, Fouet,
    // Un objet ramassé par terre.
    Ramasse,
    // Les Forgefonds : marteaux sur les enclumes, pics au loin, le souffle des forges.
    AmbianceForge,
    VoixMartelin,
    // La pioche sur la roche, le marteau sur l'enclume, les roues du chariot.
    Pioche, Enclume, Chariot,
    // Les quatre légendaires.
    VoixFeeDragonAncestrale, VoixDrakeAncestral, VoixBasilicAncestral, VoixOrqueAncestrale,
}

/// <summary>Sons originaux, fabriqués par le code : mêmes échantillons sur tous les ordinateurs.</summary>
public static partial class Sounds
{
    public const int Rate = 22050;

    public static bool Loops(Sound s) => s is Sound.AmbianceJour or Sound.AmbianceNuit or Sound.AmbianceGrotte or Sound.AmbianceJungle or Sound.AmbianceCanyon or Sound.AmbiancePluie or Sound.AmbiancePics or Sound.AmbianceLacs or Sound.AmbianceForge;

    public static string Name(Sound s) => s switch
    {
        Sound.Carillon => "Carillon des rêves", Sound.Casser => "Bloc cassé", Sound.Poser => "Bloc posé",
        Sound.PasHerbe => "Pas dans l'herbe", Sound.PasPierre => "Pas sur la pierre",
        Sound.PasBois => "Pas sur le bois", Sound.PasSable => "Pas dans le sable", Sound.Eau => "Plongeon",
        Sound.Manger => "Repas", Sound.Sifflet => "Sifflet du compagnon", Sound.Don => "Don lancé",
        Sound.Choc => "Mauvaise chute", Sound.Cerf => "Cerf-lanterne", Sound.Pelotin => "Pelotin",
        Sound.Veilleur => "Veilleur sauvage", Sound.FeeDragon => "Fée-dragon", Sound.Drake => "Drake grimpeur",
        Sound.AmbianceJour => "Clairières le jour", Sound.AmbianceNuit => "Clairières la nuit",
        Sound.AmbianceGrotte => "Sous terre", Sound.MusiqueJour => "Thème de Lumera, jour",
        Sound.Balancin => "Balancin", Sound.AmbianceJungle => "Jungle-Cathédrale",
        Sound.Fouisseur => "Fouisseur d'ambre", Sound.Rodeur => "Rôdeur d'ombre", Sound.Kitsa => "Kitsa", Sound.Orque => "Orque des lagons", Sound.Basilic => "Basilic", Sound.AmbianceCanyon => "Canyons d'Ambre", Sound.AmbiancePluie => "Pluie", Sound.Cabri => "Cabri de brume", Sound.AmbiancePics => "Pics de Brume", Sound.Dragon => "Dragon carmin", Sound.AmbianceLacs => "Lacs Miroirs", Sound.Carpe => "Carpe-lune", Sound.Neli => "Nélis", Sound.Clochette => "Clochette d'écho",
        Sound.MusiqueNuit => "Thème de Lumera, nuit",
        Sound.Aie => "Coup reçu", Sound.Impact => "Coup porté", Sound.Toc => "Bloc frappé",
        Sound.Croque => "Bouchée", Sound.Gorgee => "Gorgée",
        Sound.Claquement => "Claquement de mâchoires",
        Sound.BandeArc => "Arc qu'on bande", Sound.TirArc => "Flèche tirée", Sound.Lancer => "Arme lancée",
        Sound.Sarbacane => "Sarbacane", Sound.Eclair => "Trait d'éclats", Sound.Eclatement => "Pot qui éclate",
        Sound.CoupLourd => "Coup de masse", Sound.Parade => "Coup arrêté par le pavois", Sound.Fouet => "Claquement du fouet",
        Sound.Ramasse => "Objet ramassé",
        Sound.AmbianceForge => "Les Forgefonds",
        Sound.Pioche => "Coup de pioche", Sound.Enclume => "Marteau sur l'enclume", Sound.Chariot => "Chariot sur les rails",
        _ => VoiceName(s),
    };

    /// <summary>La voix d'une espèce : chacune la sienne.</summary>
    public static Sound Voice(Species s) => s switch
    {
        Species.CerfLanterne => Sound.Cerf, Species.Pelotin => Sound.Pelotin, Species.Veilleur => Sound.Veilleur, Species.FeeDragon => Sound.FeeDragon, Species.Drake => Sound.Drake, Species.Balancin => Sound.Balancin, Species.Fouisseur => Sound.Fouisseur, Species.Rodeur => Sound.Rodeur, Species.Kitsa => Sound.Kitsa, Species.Orque => Sound.Orque, Species.Basilic => Sound.Basilic, Species.Cabri => Sound.Cabri, Species.Dragon => Sound.Dragon, Species.Carpe => Sound.Carpe, Species.Neli => Sound.Neli,
        _ => Enum.TryParse<Sound>("Voix" + s, out var voice) ? voice : Sound.Drake,
    };

    public static short[] Make(Sound s) => s switch
    {
        Sound.Carillon => Chime(),
        Sound.Casser => Mix(0.22, 9000, (m, r) => { m.Noise(r, 0, 0.18, 1800, 22); m.Tone(0, 0.12, 140, 70, 0.6, 30); }),
        Sound.Poser => Mix(0.16, 8000, (m, r) => { m.Noise(r, 0, 0.05, 900, 60); m.Tone(0, 0.14, 220, 150, 1, 35); }),
        Sound.PasHerbe => Mix(0.14, 3500, (m, r) => m.Noise(r, 0, 0.13, 1100, 32)),
        Sound.PasPierre => Mix(0.1, 4500, (m, r) => { m.Noise(r, 0, 0.08, 3500, 55); m.Tone(0, 0.05, 300, 200, 0.4, 70); }),
        Sound.PasBois => Mix(0.12, 4500, (m, r) => { m.Noise(r, 0, 0.04, 800, 80); m.Tone(0, 0.1, 190, 160, 1, 45); }),
        Sound.PasSable => Mix(0.18, 3000, (m, r) => m.Noise(r, 0, 0.17, 4500, 20)),
        Sound.Eau => Mix(0.7, 8000, (m, r) =>
        {
            m.Noise(r, 0, 0.6, 900, 6);
            for (var i = 0; i < 9; i++) m.Tone(0.06 + r.Next(400) / 1000.0, 0.07, 350 + r.Next(400), 900, 0.3, 30);
        }),
        Sound.Manger => Mix(0.6, 6000, (m, r) => { for (var i = 0; i < 4; i++) m.Noise(r, i * 0.14, 0.08, 1600, 40); }),
        Sound.Sifflet => Mix(0.8, 8000, (m, _) => { m.Tone(0, 0.3, 1175, 1760, 1, 2); m.Tone(0.34, 0.42, 1760, 1480, 1, 4); }),
        Sound.Don => Mix(1.2, 8000, (m, _) =>
        {
            double[] up = [587.33, 739.99, 880, 1174.66, 1479.98];
            for (var i = 0; i < up.Length; i++) m.Bell(i * 0.07, up[i], 0.6, 0.8);
        }),
        Sound.Choc => Mix(0.3, 10000, (m, r) => { m.Noise(r, 0, 0.12, 700, 25); m.Tone(0, 0.28, 120, 50, 1, 12); }),
        // Cerf : deux notes douces, comme une flûte.
        Sound.Cerf => Mix(1.3, 7000, (m, _) => { m.Flute(0, 440, 0.5, 1); m.Flute(0.45, 587.33, 0.8, 0.8); }),
        Sound.Pelotin => Mix(0.45, 6000, (m, _) => { m.Tone(0, 0.12, 700, 1150, 1, 10); m.Tone(0.18, 0.16, 850, 1350, 0.9, 10); }),
        Sound.Veilleur => Mix(1.5, 6500, (m, _) => { m.Tone(0, 0.6, 330, 300, 1, 3); m.Tone(0.7, 0.75, 262, 247, 0.8, 3); }),
        Sound.FeeDragon => Mix(0.9, 6500, (m, _) =>
        {
            for (var i = 0; i < 6; i++) m.Bell(i * 0.06, 1200 + i * 190, 0.35, 0.6);
            m.Tone(0.3, 0.45, 1500, 2100, 0.5, 6);
        }),
        Sound.Drake => Mix(1.0, 9000, (m, r) =>
        {
            for (var i = 0; i < 8; i++) { m.Tone(i * 0.07, 0.08, 170 - i * 9, 120, 1, 14); m.Noise(r, i * 0.07, 0.05, 500, 50); }
        }),
        // La pioche : un choc sec, le tintement du fer, les éclats qui retombent.
        Sound.Pioche => Mix(0.45, 7000, (m, r) =>
        {
            m.Noise(r, 0, 0.05, 3200, 70);
            m.Tone(0, 0.09, 1900, 1700, 0.5, 40);
            m.Tone(0, 0.12, 240, 140, 0.7, 30);
            for (var i = 0; i < 4; i++) m.Noise(r, 0.08 + i * 0.07 + r.Next(30) / 1000.0, 0.02, 2200, 110);
        }),
        // Le marteau sur l'enclume : une note claire qui dure.
        Sound.Enclume => Mix(0.9, 6500, (m, r) => { m.Noise(r, 0, 0.02, 4000, 100); m.Bell(0, 1174.66, 0.8, 0.8); m.Bell(0, 1760, 0.5, 0.35); }),
        // Les roues du chariot : un grondement et le claquement des joints de rail.
        Sound.Chariot => Mix(0.55, 6000, (m, r) =>
        {
            m.Noise(r, 0, 0.5, 350, 3);
            foreach (var at in (double[])[0.02, 0.1, 0.3, 0.38])
            {
                m.Noise(r, at, 0.025, 2400, 120);
                m.Tone(at, 0.05, 520, 380, 0.45, 60);
            }
        }),
        Sound.AmbianceForge => Loop(14, 3400, (m, r) =>
        {
            // Le souffle grave des forges.
            m.Wind(r, 110, 0.75);
            // Un marteau sur une enclume : des volées de trois coups clairs.
            foreach (var at in (double[])[0.8, 5.6, 9.9])
            for (var k = 0; k < 3; k++)
            {
                m.Noise(r, at + k * 0.46, 0.03, 4000, 90);
                m.Bell(at + k * 0.46, k == 2 ? 1174.66 : 880, 0.7, 0.34);
            }
            // Des pics qui mordent la roche, au loin, avec leur écho.
            for (var i = 0; i < 16; i++)
            {
                var (at, f) = (r.Next(13000) / 1000.0, 260 + r.Next(260));
                for (var echo = 0; echo < 3; echo++) m.Tone(at + echo * 0.19, 0.06, f, f * 0.6, 0.6 / (1 + echo * 2), 45);
            }
            // Les braises qui crépitent.
            for (var i = 0; i < 90; i++) m.Noise(r, r.Next(14000) / 1000.0, 0.012, 2500, 140);
        }),
        Sound.AmbianceJour => Loop(12, 2600, (m, r) =>
        {
            m.Wind(r, 500, 0.5);
            for (var i = 0; i < 14; i++)
            {
                var (at, f) = (r.Next(12000) / 1000.0, 2000 + r.Next(1800));
                m.Tone(at, 0.09, f, f * 1.25, 0.35, 14);
                m.Tone(at + 0.13, 0.11, f * 1.1, f * 0.85, 0.3, 14);
            }
        }),
        Sound.AmbianceNuit => Loop(12, 2600, (m, r) =>
        {
            m.Wind(r, 300, 0.35);
            // Insectes : de petites rafales régulières.
            for (var t = 0.0; t < 12; t += 0.75)
            for (var k = 0; k < 4; k++) m.Tone(t + k * 0.045, 0.03, 4200, 4200, 0.12, 20);
            double[] drops = [587.33, 880, 987.77, 1479.98];
            for (var i = 0; i < 6; i++) m.Bell(r.Next(12000) / 1000.0, drops[r.Next(4)], 1.4, 0.22);
        }),
        Sound.AmbianceGrotte => Loop(12, 3000, (m, r) =>
        {
            m.Wind(r, 140, 0.8);
            for (var i = 0; i < 9; i++)
            {
                var (at, f) = (r.Next(12000) / 1000.0, 700 + r.Next(600));
                for (var echo = 0; echo < 3; echo++) m.Tone(at + echo * 0.22, 0.09, f, f * 1.6, 0.5 / (1 + echo * 2), 30);
            }
        }),
        Sound.MusiqueJour => Mono(Synth.Render(Mood.Jour, 0)),
        Sound.Balancin => Mix(0.7, 6500, (m, _) =>
        {
            for (var i = 0; i < 4; i++) m.Tone(i * 0.13, 0.1, 500 + i * 140, 900 + i * 140, 1, 14);
        }),
        Sound.AmbianceJungle => Loop(14, 3200, (m, r) =>
        {
            m.Wind(r, 700, 0.3);
            // Gouttes dans la voûte, appels lointains, grillons.
            for (var i = 0; i < 22; i++)
            {
                var (at, f) = (r.Next(14000) / 1000.0, 900 + r.Next(900));
                m.Tone(at, 0.06, f, f * 1.7, 0.3, 40);
            }
            for (var i = 0; i < 4; i++)
            {
                var at = r.Next(14000) / 1000.0;
                m.Flute(at, 392, 0.45, 0.3);
                m.Flute(at + 0.4, 587.33, 0.6, 0.25);
            }
            for (var t = 0.0; t < 14; t += 0.5)
            for (var k = 0; k < 3; k++) m.Tone(t + k * 0.04, 0.025, 3300, 3300, 0.1, 20);
        }),
        Sound.Fouisseur => Mix(0.6, 6000, (m, r) =>
        {
            for (var i = 0; i < 3; i++) { m.Noise(r, i * 0.12, 0.09, 2200, 35); m.Tone(i * 0.12, 0.08, 260, 190, 0.6, 25); }
        }),
        Sound.AmbianceCanyon => Loop(14, 2800, (m, r) =>
        {
            // Vent dans les gorges, et un rapace lointain avec son écho.
            m.Wind(r, 900, 0.45);
            m.Wind(r, 180, 0.4);
            foreach (var at in (double[])[2.5, 9])
            for (var echo = 0; echo < 3; echo++) m.Tone(at + echo * 0.5, 0.45, 1500, 1050, 0.35 / (1 + echo * 2), 5);
        }),
        Sound.AmbiancePluie => Loop(9, 3200, (m, r) =>
        {
            m.Wind(r, 3500, 0.35);
            // Des gouttes plus proches, ici et là.
            for (var i = 0; i < 140; i++) m.Noise(r, r.NextDouble() * 9, 0.03, 1500 + r.NextDouble() * 2500, 90);
        }),
        // Un chevrotement clair.
        Sound.Cabri => Mix(0.7, 6000, (m, _) => { for (var i = 0; i < 6; i++) m.Tone(i * 0.07, 0.1, 720 - i * 25, 640 - i * 25, 1 - i * 0.1, 12); }),
        Sound.AmbiancePics => Loop(16, 2800, (m, r) =>
        {
            // Vent d'altitude, et une cloche très loin.
            m.Wind(r, 600, 0.5);
            m.Wind(r, 1800, 0.15);
            foreach (var at in (double[])[3, 11]) { m.Tone(at, 2.5, 523, 523, 0.3, 1.4); m.Tone(at, 2.5, 1047, 1047, 0.1, 2); }
        }),
        // Un long grondement qui monte puis retombe.
        Sound.Dragon => Mix(2.4, 10000, (m, r) =>
        {
            m.Tone(0, 1.1, 70, 150, 1, 1.2);
            m.Tone(1.0, 1.4, 150, 55, 1, 1.6);
            m.Noise(r, 0.2, 2.0, 500, 1.4);
        }),
        Sound.Carpe => Mix(0.4, 3500, (m, r) => { m.Noise(r, 0, 0.12, 900, 30); m.Tone(0.05, 0.2, 300, 620, 0.7, 14); }),
        Sound.AmbianceLacs => Loop(15, 2600, (m, r) =>
        {
            // Clapotis, et des grenouilles qui se répondent.
            m.Wind(r, 400, 0.25);
            for (var i = 0; i < 40; i++) m.Noise(r, r.NextDouble() * 15, 0.12, 700, 22);
            foreach (var at in (double[])[2, 2.35, 7.5, 7.85, 8.2, 12.6])
                m.Tone(at, 0.18, 240 + at * 9, 170, 0.45, 8);
        }),
        // Deux notes fredonnées, qui glissent.
        Sound.Clochette => Mix(1.4, 7000, (m, _) => { m.Tone(0, 1.3, 784, 784, 1, 3.5); m.Tone(0, 0.8, 1568, 1568, 0.35, 6); m.Tone(0, 0.3, 2352, 2352, 0.15, 12); }),
        Sound.Neli => Mix(1.0, 5500, (m, _) => { m.Flute(0, 330, 0.35, 1); m.Flute(0.38, 392, 0.5, 0.9); }),
        Sound.Rodeur => Mix(1.2, 7000, (m, r) =>
        {
            m.Noise(r, 0, 1.1, 350, 2.5);
            m.Tone(0, 1.1, 95, 60, 0.7, 2);
        }),
        // Un babil de trois notes, comme une question.
        Sound.Kitsa => Mix(0.8, 6000, (m, _) => { m.Flute(0, 660, 0.18, 1); m.Flute(0.2, 587.33, 0.18, 0.9); m.Flute(0.42, 880, 0.3, 1); }),
        Sound.Orque => Mix(1.8, 7000, (m, _) => { m.Tone(0, 0.8, 500, 1100, 0.8, 1.5); m.Tone(0.75, 1.0, 1100, 320, 1, 2); }),
        Sound.Basilic => Mix(1.4, 9500, (m, r) =>
        {
            m.Noise(r, 0, 1.2, 250, 3);
            m.Tone(0, 1.3, 75, 48, 1, 2);
        }),
        Sound.MusiqueNuit => Mono(Synth.Render(Mood.Nuit, 0)),
        Sound.Aie => Mix(0.28, 9000, (m, r) => { m.Noise(r, 0, 0.07, 1200, 40); m.Tone(0, 0.24, 330, 150, 1, 11); m.Tone(0, 0.2, 247, 110, 0.5, 14); }),
        Sound.Impact => Mix(0.18, 10000, (m, r) => { m.Noise(r, 0, 0.09, 2600, 45); m.Tone(0, 0.16, 190, 80, 1, 24); }),
        Sound.Toc => Mix(0.09, 5000, (m, r) => { m.Noise(r, 0, 0.05, 1500, 80); m.Tone(0, 0.08, 170, 120, 0.8, 50); }),
        Sound.Croque => Mix(0.14, 7000, (m, r) => { m.Noise(r, 0, 0.05, 2400, 45); m.Noise(r, 0.05, 0.07, 1100, 40); }),
        Sound.Gorgee => Mix(0.2, 6000, (m, r) => { m.Tone(0, 0.09, 260, 520, 1, 18); m.Tone(0.09, 0.09, 220, 460, 0.7, 20); m.Noise(r, 0, 0.1, 600, 30); }),
        // Un coup sec de dents, puis le bruit mou de la chair.
        Sound.Claquement => Mix(0.24, 9000, (m, r) => { m.Noise(r, 0, 0.04, 3800, 90); m.Tone(0, 0.07, 520, 190, 1, 55); m.Noise(r, 0.03, 0.12, 800, 30); m.Tone(0.02, 0.2, 130, 70, 0.7, 20); }),
        // Le bois qui grince de plus en plus haut.
        Sound.BandeArc => Mix(0.6, 4500, (m, r) => { for (var i = 0; i < 7; i++) m.Noise(r, i * 0.075, 0.035, 700 + i * 180, 70); m.Tone(0, 0.55, 90, 170, 0.5, 2); }),
        // La corde qui claque, puis l'air.
        Sound.TirArc => Mix(0.35, 9000, (m, r) => { m.Tone(0, 0.18, 260, 110, 1, 22); m.Tone(0, 0.09, 520, 300, 0.5, 40); m.Noise(r, 0.02, 0.25, 2800, 18); }),
        Sound.Lancer => Mix(0.35, 6500, (m, r) => { m.Noise(r, 0, 0.32, 1400, 10); m.Tone(0, 0.25, 180, 420, 0.25, 9); }),
        Sound.Sarbacane => Mix(0.18, 6000, (m, r) => { m.Noise(r, 0, 0.12, 5000, 35); m.Tone(0, 0.08, 620, 420, 0.4, 40); }),
        Sound.Eclair => Mix(0.5, 7000, (m, _) => { m.Tone(0, 0.3, 880, 1760, 0.8, 9); m.Bell(0.02, 1479.98, 0.45, 0.6); m.Bell(0.08, 1975.5, 0.35, 0.3); }),
        Sound.Eclatement => Mix(0.8, 11000, (m, r) => { m.Noise(r, 0, 0.5, 1200, 8); m.Tone(0, 0.5, 110, 45, 1, 8); m.Bell(0.03, 587.33, 0.7, 0.35); }),
        Sound.CoupLourd => Mix(0.45, 12000, (m, r) => { m.Noise(r, 0, 0.14, 500, 22); m.Tone(0, 0.42, 95, 38, 1, 9); }),
        Sound.Parade => Mix(0.3, 8000, (m, r) => { m.Noise(r, 0, 0.05, 1500, 70); m.Tone(0, 0.22, 330, 310, 0.9, 18); m.Tone(0, 0.16, 870, 850, 0.35, 26); }),
        Sound.Fouet => Mix(0.3, 9000, (m, r) => { m.Noise(r, 0, 0.14, 900, 12); m.Noise(r, 0.13, 0.05, 7000, 80); }),
        Sound.Ramasse => Mix(0.12, 5000, (m, r) => { m.Tone(0, 0.07, 520, 900, 0.8, 30); m.Tone(0.04, 0.07, 800, 1300, 0.5, 40); }),
        _ => MakeVoice(s),
    };

    /// <summary>Carillon de la fusion des rêves : un motif de quatre notes (ré, la, si, fa dièse).</summary>
    public static short[] Chime() => Mix(2.11, 12000, (m, _) =>
    {
        double[] notes = [587.33, 880.00, 987.77, 1479.98];
        for (var n = 0; n < notes.Length; n++) m.Bell(n * 0.17, notes[n], 1.6, 1);
    });

    /// <summary>Les deux voies d'un morceau réunies en une seule (pour la galerie).</summary>
    private static short[] Mono(Rendered music)
    {
        var mono = new short[music.Samples.Length / 2];
        for (var i = 0; i < mono.Length; i++) mono[i] = (short)((music.Samples[2 * i] + music.Samples[2 * i + 1]) / 2);
        return mono;
    }

    private static short[] Mix(double seconds, int level, Action<Track, Random> write) => Render(seconds, level, false, write);
    private static short[] Loop(double seconds, int level, Action<Track, Random> write) => Render(seconds, level, true, write);

    private static short[] Render(double seconds, int level, bool loop, Action<Track, Random> write)
    {
        var track = new Track((int)(seconds * Rate), loop);
        write(track, new Random(7));
        var samples = track.Samples;
        var peak = Math.Max(1e-9, samples.Max(Math.Abs));
        var result = new short[samples.Length];
        for (var i = 0; i < samples.Length; i++)
        {
            // Un son qui ne boucle pas se termine en douceur.
            var fade = loop ? 1 : Math.Min(1, (samples.Length - i) / (0.02 * Rate));
            result[i] = (short)(samples[i] / peak * level * fade);
        }
        return result;
    }

    /// <summary>Une piste où l'on superpose des notes. En boucle, ce qui dépasse revient au début.</summary>
    private sealed class Track(int length, bool loop)
    {
        public readonly double[] Samples = new double[length];

        private void Add(double start, double seconds, Func<double, double> wave)
        {
            var first = (int)(start * Rate);
            var count = (int)(seconds * Rate);
            for (var i = 0; i < count; i++)
            {
                var at = first + i;
                if (at >= Samples.Length)
                {
                    if (!loop) return;
                    at %= Samples.Length;
                }
                // Attaque et fin adoucies : pas de claquement.
                var edge = Math.Min(1, Math.Min(i, count - 1 - i) / (0.004 * Rate));
                Samples[at] += wave((double)i / Rate) * edge;
            }
        }

        /// <summary>Note glissant d'une fréquence à l'autre.</summary>
        public void Tone(double start, double seconds, double from, double to, double volume, double decay) =>
            Add(start, seconds, t => volume * Math.Exp(-t * decay) *
                Math.Sin(Math.Tau * (from * t + (to - from) * t * t / (2 * seconds))));

        public void Bell(double start, double note, double seconds, double volume) =>
            Add(start, seconds, t => volume * Math.Min(1, t / 0.005) * Math.Exp(-t * 3.2) *
                (Math.Sin(Math.Tau * note * t) + 0.35 * Math.Sin(Math.Tau * note * 2.76 * t)));

        public void Flute(double start, double note, double seconds, double volume) =>
            Add(start, seconds, t =>
            {
                var envelope = Math.Min(1, t / 0.12) * Math.Min(1, (seconds - t) / 0.35);
                var vibrato = 0.6 * Math.Sin(Math.Tau * 5 * t);
                return volume * envelope * (Math.Sin(Math.Tau * note * t + vibrato) + 0.12 * Math.Sin(Math.Tau * 2 * note * t));
            });

        public void Pad(double start, double note, double seconds, double volume) =>
            Add(start, seconds, t => volume * Math.Min(1, t / 1.5) * Math.Min(1, (seconds - t) / 1.5) *
                (Math.Sin(Math.Tau * note * t) + Math.Sin(Math.Tau * note * 1.004 * t) + 0.3 * Math.Sin(Math.Tau * note * 2.002 * t)) / 2);

        /// <summary>Corde pincée (méthode de Karplus et Strong).</summary>
        public void Pluck(Random r, double start, double note, double seconds, double volume)
        {
            var ring = new double[Math.Max(2, (int)(Rate / note))];
            for (var i = 0; i < ring.Length; i++) ring[i] = r.NextDouble() * 2 - 1;
            var k = 0;
            Add(start, seconds, t =>
            {
                var value = ring[k];
                ring[k] = 0.498 * (ring[k] + ring[(k + 1) % ring.Length]);
                k = (k + 1) % ring.Length;
                return value * volume * Math.Min(1, (seconds - t) / 0.2);
            });
        }

        /// <summary>Bruit étouffé : plus <paramref name="cutoff"/> est bas, plus il est sourd.</summary>
        public void Noise(Random r, double start, double seconds, double cutoff, double decay)
        {
            double low = 0, a = 1 - Math.Exp(-Math.Tau * cutoff / Rate);
            Add(start, seconds, t => (low += a * (r.NextDouble() * 2 - 1 - low)) * Math.Exp(-t * decay) * 2);
        }

        /// <summary>Vent continu, qui enfle et retombe, sans couture entre la fin et le début.</summary>
        public void Wind(Random r, double cutoff, double volume)
        {
            double a = 1 - Math.Exp(-Math.Tau * cutoff / Rate), low = 0;
            var overlap = Rate;
            var raw = new double[Samples.Length + overlap];
            for (var i = 0; i < raw.Length; i++) raw[i] = low += a * (r.NextDouble() * 2 - 1 - low);
            for (var i = 0; i < Samples.Length; i++)
            {
                var mix = i < overlap ? (double)i / overlap : 1;
                var value = raw[i] * mix + (i < overlap ? raw[Samples.Length + i] * (1 - mix) : 0);
                var swell = 0.65 + 0.35 * Math.Sin(Math.Tau * 2 * i / Samples.Length);
                Samples[i] += value * swell * volume;
            }
        }
    }

    /// <summary>Fichier WAV 16 bits : mono (galerie) ou deux voies entrelacées.</summary>
    public static byte[] Wav(short[] samples, int channels = 1)
    {
        var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        w.Write("RIFF"u8);
        w.Write(36 + samples.Length * 2);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)channels);
        w.Write(Rate);
        w.Write(Rate * 2 * channels);
        w.Write((short)(2 * channels));
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(samples.Length * 2);
        foreach (var s in samples) w.Write(s);
        w.Flush();
        return stream.ToArray();
    }
}
