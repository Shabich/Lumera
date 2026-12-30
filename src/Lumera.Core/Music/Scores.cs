namespace Lumera.Core;

/// <summary>L'ambiance d'un morceau.</summary>
public enum Mood { Jour, Nuit, Souterrain, Iles, Eau, Sanctuaire, Menu, Danger }

public enum Mode { Majeur, Mineur, Dorien, Lydien, Mixolydien, Phrygien }

public enum Instrument { Piano, Flute, Harpe, Celesta, Cordes, Marimba, Cor, Verre, Basse, GrosseCaisse, Secoueur, Balai, Tambour }

public enum Accompaniment { Arpege, Valse, Balance, Accords, Ostinato }

public enum BassLine { Tenue, Deux, Marche, Pousse }

public enum Drums { Aucune, Douce, Balais, Guerre }

/// <summary>
/// La partition d'un morceau : la tonalité, les deux thèmes (quatre mesures chacun) et les instruments.
/// Un thème s'écrit « degré:temps », les mesures séparées par « | » ; le degré 0 est la tonique,
/// 7 la même une octave plus haut, « r » un silence. Les accords sont les degrés de chaque mesure.
/// </summary>
public sealed record Score(
    string Title, Mode Mode, int Key, int Tempo, int Beats,
    string ChordsA, string ThemeA, string ChordsB, string ThemeB,
    Instrument Lead, Instrument Second, Instrument Comp,
    Accompaniment StyleA, Accompaniment StyleB, BassLine Bass, Drums Drums);

public static class Scores
{
    public const int PerMood = 3;

    public static Score Get(Mood mood, int index) => All[mood][index];

    public static readonly IReadOnlyDictionary<Mood, Score[]> All = new Dictionary<Mood, Score[]>
    {
        [Mood.Jour] =
        [
            new("Matin sur les clairières", Mode.Majeur, 2, 84, 4,
                "0 4 5 3", "2:1.5 3:0.5 4:2 | 4:1 6:1 8:1 6:1 | 7:1.5 5:0.5 9:1 7:1 | 5:2 4:1 3:1",
                "3 0 1 4", "5:1 7:1 5:1 3:1 | 4:2 2:2 | 3:1 5:1 8:1 5:1 | 6:2 4:1 r:1",
                Instrument.Flute, Instrument.Piano, Instrument.Harpe, Accompaniment.Arpege, Accompaniment.Balance, BassLine.Deux, Drums.Douce),
            new("La ronde des pollens", Mode.Lydien, 5, 108, 3,
                "0 1 0 4", "4:2 7:1 | 8:1 7:1 5:1 | 4:1 2:1 4:1 | 6:2 4:1",
                "5 2 3 4", "7:1 5:1 7:1 | 9:2 6:1 | 7:1 5:1 3:1 | 4:3",
                Instrument.Flute, Instrument.Celesta, Instrument.Piano, Accompaniment.Valse, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
            new("Sentier des semeurs", Mode.Mixolydien, 7, 92, 4,
                "0 6 3 0", "0:1 2:1 4:1.5 5:0.5 | 6:2 8:1 6:1 | 5:1 3:1 5:1 7:1 | 4:3 r:1",
                "5 3 6 4", "5:2 7:1 9:1 | 7:1.5 5:0.5 3:2 | 6:1 8:1 10:1 8:1 | 8:2 6:2",
                Instrument.Marimba, Instrument.Flute, Instrument.Harpe, Accompaniment.Balance, Accompaniment.Arpege, BassLine.Marche, Drums.Douce),
        ],
        [Mood.Nuit] =
        [
            new("Lanternes endormies", Mode.Dorien, 2, 66, 4,
                "0 3 6 0", "4:3 2:1 | 3:2 5:2 | 6:2 8:1 6:1 | 7:4",
                "2 6 3 4", "4:2 6:2 | 8:3 6:1 | 5:2 7:2 | 6:2 4:2",
                Instrument.Celesta, Instrument.Flute, Instrument.Piano, Accompaniment.Arpege, Accompaniment.Accords, BassLine.Tenue, Drums.Aucune),
            new("Berceuse des veilleurs", Mode.Majeur, 8, 76, 3,
                "0 5 3 4", "2:2 4:1 | 5:2 7:1 | 5:1 3:1 5:1 | 4:3",
                "5 2 3 0", "7:2 5:1 | 4:2 6:1 | 5:1 7:1 5:1 | 4:3",
                Instrument.Piano, Instrument.Celesta, Instrument.Harpe, Accompaniment.Valse, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
            new("Sous la lune pâle", Mode.Mineur, 9, 60, 4,
                "0 5 2 6", "4:2 2:1 1:1 | 2:3 0:1 | 2:2 4:2 | 3:1 1:3",
                "3 0 5 4", "5:2 7:2 | 4:4 | 5:1 7:1 9:2 | 8:2 6:2",
                Instrument.Flute, Instrument.Piano, Instrument.Harpe, Accompaniment.Balance, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
        ],
        [Mood.Souterrain] =
        [
            new("Les veines de cristal", Mode.Mineur, 4, 56, 4,
                "0 5 3 0", "4:2 r:2 | 5:1 7:1 r:2 | 3:2 5:2 | 4:3 r:1",
                "6 2 5 4", "6:4 | 4:2 r:2 | 7:2 5:2 | 8:2 r:2",
                Instrument.Verre, Instrument.Celesta, Instrument.Harpe, Accompaniment.Accords, Accompaniment.Balance, BassLine.Tenue, Drums.Aucune),
            new("Gouttes lointaines", Mode.Phrygien, 6, 62, 4,
                "0 1 0 6", "0:1 r:1 4:2 | 5:3 r:1 | 4:1 2:1 r:2 | 1:2 3:2",
                "3 1 5 0", "3:2 7:2 | 8:2 5:2 | 7:3 r:1 | 4:4",
                Instrument.Celesta, Instrument.Verre, Instrument.Marimba, Accompaniment.Balance, Accompaniment.Accords, BassLine.Tenue, Drums.Aucune),
            new("La salle oubliée", Mode.Dorien, 0, 58, 3,
                "0 3 0 4", "2:3 | 5:2 3:1 | 4:2 r:1 | 6:2 4:1",
                "2 6 3 0", "4:2 6:1 | 8:3 | 7:2 5:1 | 4:3",
                Instrument.Cor, Instrument.Verre, Instrument.Harpe, Accompaniment.Accords, Accompaniment.Valse, BassLine.Tenue, Drums.Aucune),
        ],
        [Mood.Iles] =
        [
            new("Par-dessus les nuées", Mode.Lydien, 0, 72, 4,
                "0 1 4 0", "4:2 7:2 | 8:3 10:1 | 11:2 8:1 6:1 | 7:4",
                "5 1 2 4", "9:2 7:2 | 8:1 10:1 12:2 | 11:2 9:2 | 8:4",
                Instrument.Cor, Instrument.Flute, Instrument.Harpe, Accompaniment.Arpege, Accompaniment.Accords, BassLine.Tenue, Drums.Aucune),
            new("Le vol des aïrans", Mode.Majeur, 4, 96, 3,
                "0 2 3 4", "4:2 7:1 | 9:2 6:1 | 7:1 5:1 7:1 | 8:3",
                "5 3 0 4", "9:2 7:1 | 10:1 9:1 7:1 | 7:2 4:1 | 6:2 4:1",
                Instrument.Flute, Instrument.Celesta, Instrument.Harpe, Accompaniment.Valse, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
            new("Îles en dérive", Mode.Mixolydien, 10, 68, 4,
                "0 3 6 3", "2:1 4:1 7:2 | 5:2 7:1 5:1 | 6:2 8:2 | 7:3 5:1",
                "4 5 3 0", "8:2 6:2 | 9:2 7:2 | 7:1 5:1 3:2 | 4:4",
                Instrument.Piano, Instrument.Cor, Instrument.Harpe, Accompaniment.Arpege, Accompaniment.Balance, BassLine.Deux, Drums.Aucune),
        ],
        [Mood.Eau] =
        [
            new("Le lagon immobile", Mode.Majeur, 6, 70, 3,
                "0 3 0 3", "4:2 2:1 | 3:2 5:1 | 4:1 7:1 9:1 | 7:3",
                "1 4 2 5", "8:2 5:1 | 6:2 4:1 | 4:1 6:1 9:1 | 7:3",
                Instrument.Celesta, Instrument.Flute, Instrument.Harpe, Accompaniment.Valse, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
            new("Courants tièdes", Mode.Lydien, 3, 78, 4,
                "0 1 5 4", "2:2 4:1 6:1 | 5:2 3:2 | 7:1.5 9:0.5 7:2 | 6:2 4:2",
                "3 2 1 0", "7:2 5:2 | 6:2 4:2 | 5:1 3:1 5:2 | 4:4",
                Instrument.Piano, Instrument.Celesta, Instrument.Harpe, Accompaniment.Arpege, Accompaniment.Balance, BassLine.Deux, Drums.Aucune),
            new("Chant des nélis", Mode.Dorien, 7, 74, 4,
                "0 3 0 6", "0:2 4:2 | 5:3 3:1 | 2:1 4:1 7:2 | 6:4",
                "2 3 4 0", "4:2 6:1 8:1 | 7:2 5:2 | 6:2 4:2 | 7:4",
                Instrument.Flute, Instrument.Verre, Instrument.Harpe, Accompaniment.Balance, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
        ],
        [Mood.Sanctuaire] =
        [
            new("Le parvis des quatre", Mode.Majeur, 0, 58, 4,
                "0 4 3 0", "4:2 2:2 | 4:2 6:2 | 5:3 3:1 | 4:4",
                "5 3 1 4", "7:2 5:2 | 5:2 7:2 | 8:2 5:2 | 4:4",
                Instrument.Cor, Instrument.Celesta, Instrument.Cordes, Accompaniment.Accords, Accompaniment.Balance, BassLine.Tenue, Drums.Aucune),
            new("Prière à Oumé", Mode.Mixolydien, 5, 64, 3,
                "0 6 3 0", "2:2 4:1 | 6:2 3:1 | 5:2 3:1 | 4:3",
                "4 3 6 0", "8:2 6:1 | 7:2 5:1 | 6:1 8:1 6:1 | 7:3",
                Instrument.Flute, Instrument.Cor, Instrument.Harpe, Accompaniment.Valse, Accompaniment.Accords, BassLine.Tenue, Drums.Aucune),
            new("Le Dormeur de pierre", Mode.Dorien, 9, 54, 4,
                "0 6 3 0", "0:4 | 1:2 3:2 | 3:2 5:2 | 4:4",
                "2 3 6 4", "4:2 2:2 | 5:2 3:2 | 6:2 8:2 | 8:2 4:2",
                Instrument.Cor, Instrument.Verre, Instrument.Cordes, Accompaniment.Accords, Accompaniment.Accords, BassLine.Tenue, Drums.Aucune),
        ],
        [Mood.Menu] =
        [
            new("Rêve de Lumera", Mode.Majeur, 2, 76, 4,
                "0 4 5 3", "0:1 4:1 5:1 7:1 | 8:2 6:2 | 7:1.5 9:0.5 7:1 5:1 | 5:2 3:2",
                "1 4 2 5", "8:2 5:1 3:1 | 4:1 6:1 8:2 | 9:2 6:1 4:1 | 5:4",
                Instrument.Piano, Instrument.Flute, Instrument.Harpe, Accompaniment.Arpege, Accompaniment.Balance, BassLine.Deux, Drums.Aucune),
            new("Le carillon des mondes", Mode.Lydien, 7, 90, 3,
                "0 1 0 1", "7:1 11:1 9:1 | 8:2 5:1 | 4:1 7:1 9:1 | 10:2 8:1",
                "5 2 3 4", "9:2 7:1 | 6:2 4:1 | 5:1 7:1 10:1 | 8:3",
                Instrument.Celesta, Instrument.Flute, Instrument.Harpe, Accompaniment.Valse, Accompaniment.Arpege, BassLine.Tenue, Drums.Aucune),
            new("Seuil du voyage", Mode.Mixolydien, 0, 80, 4,
                "0 6 3 4", "4:3 7:1 | 8:2 6:2 | 5:1 7:1 10:2 | 8:4",
                "5 1 3 0", "9:2 7:2 | 8:2 5:2 | 7:2 5:1 3:1 | 4:4",
                Instrument.Cor, Instrument.Piano, Instrument.Harpe, Accompaniment.Balance, Accompaniment.Arpege, BassLine.Deux, Drums.Balais),
        ],
        [Mood.Danger] =
        [
            new("L'ombre approche", Mode.Mineur, 2, 126, 4,
                "0 0 5 6", "0:1.5 2:0.5 4:2 | 4:1 3:1 2:1 0:1 | 5:1.5 7:0.5 9:2 | 8:2 6:2",
                "3 0 5 4", "7:1 5:1 3:1 5:1 | 4:2 7:2 | 9:1 7:1 5:1 7:1 | 8:4",
                Instrument.Cor, Instrument.Marimba, Instrument.Cordes, Accompaniment.Ostinato, Accompaniment.Ostinato, BassLine.Pousse, Drums.Guerre),
            new("Traque", Mode.Phrygien, 4, 138, 4,
                "0 1 0 1", "4:1 4:1 5:1 4:1 | 5:2 3:2 | 4:1 4:1 7:2 | 8:1 5:1 3:2",
                "3 6 5 1", "7:2 5:1 3:1 | 6:2 8:2 | 9:2 7:1 5:1 | 8:4",
                Instrument.Cor, Instrument.Cordes, Instrument.Marimba, Accompaniment.Ostinato, Accompaniment.Accords, BassLine.Pousse, Drums.Guerre),
            new("Tenir jusqu'à l'aube", Mode.Dorien, 9, 116, 3,
                "0 3 6 4", "4:2 2:1 | 3:2 5:1 | 6:1 8:1 10:1 | 8:2 6:1",
                "5 3 0 4", "9:2 7:1 | 7:1 5:1 3:1 | 4:2 7:1 | 8:3",
                Instrument.Marimba, Instrument.Cor, Instrument.Cordes, Accompaniment.Ostinato, Accompaniment.Valse, BassLine.Pousse, Drums.Guerre),
        ],
    };
}
