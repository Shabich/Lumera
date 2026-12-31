using System.Text.Json;

namespace Lumera.Core;

/// <summary>Les courtes scènes faites dans le moteur.</summary>
public enum Cinematic { Arrivee, Lien, Sanctuaire }

/// <summary>Où est la caméra par rapport à ce qu'elle filme : un tour (radians), une distance et une hauteur en blocs.</summary>
public readonly record struct CameraShot(float Angle, float Distance, float Height);

/// <summary>Les règles des scènes : leur durée, leur texte et le mouvement de la caméra.</summary>
public static class Cinematics
{
    /// <summary>Un sanctuaire est « découvert » à cette distance.</summary>
    public const double Discovery = 55;

    public static string Name(Cinematic c) => c switch
    {
        Cinematic.Arrivee => "arrivee",
        Cinematic.Lien => "lien",
        _ => "sanctuaire",
    };

    public static Cinematic? Named(string name) =>
        Enum.GetValues<Cinematic>().Cast<Cinematic?>().FirstOrDefault(c => Name(c!.Value) == name);

    /// <summary>En secondes, sans compter une sortie demandée par le joueur.</summary>
    public static double Duration(Cinematic c) => c switch
    {
        Cinematic.Arrivee => 14,
        Cinematic.Lien => 8,
        _ => 10,
    };

    /// <summary>L'éclair du lien (0 : aucun).</summary>
    public static double FlashAt(Cinematic c) => c == Cinematic.Lien ? 4.2 : 0;

    /// <summary>Les lignes de texte, avec leur début et leur fin. <paramref name="subject"/> : la monture ou le sanctuaire.</summary>
    public static IReadOnlyList<(double From, double To, string Text)> Lines(Cinematic c, string subject = "") => c switch
    {
        Cinematic.Arrivee =>
        [
            (1.5, 5.2, "Quand Lumera s'est endormie, le monde s'est brisé en rêves."),
            (5.6, 9.2, "Tu es un veilleur. Retrouve ses souvenirs pour la réveiller."),
            (9.6, 13.2, "Et quand deux veilleurs se retrouvent, leurs rêves se mêlent."),
        ],
        Cinematic.Lien => [(4.4, 7.4, $"Un lien est né. {subject} rêve désormais avec toi.")],
        _ => [(1.2, 5, subject), (5.4, 9, "Un lieu où le rêve se souvient.")],
    };

    /// <summary>La caméra à l'instant <paramref name="time"/>. <paramref name="size"/> : la taille de ce qu'on filme.</summary>
    public static CameraShot Camera(Cinematic c, double time, float size = 1)
    {
        var u = (float)Math.Clamp(time / Duration(c), 0, 1);
        switch (c)
        {
            case Cinematic.Arrivee:
                // La descente finit dans les yeux du joueur une seconde avant la fin.
                var e = Smooth((float)Math.Clamp(time / (Duration(c) - 1), 0, 1));
                var left = 1 - e;
                return new CameraShot(0.9f * left, 34 * left, 38 * MathF.Pow(left, 1.3f));
            case Cinematic.Lien:
                return new CameraShot(0.6f + Smooth(u) * 4.6f, size * (1 - 0.15f * Smooth(u)), size * 0.28f);
            default:
                return new CameraShot(-0.8f + u * 1.6f, size * (1 - 0.12f * u), size * (0.32f - 0.14f * Smooth(u)));
        }
    }

    public static float Smooth(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }
}

/// <summary>Une scène en train de se jouer.</summary>
public sealed class CinematicPlayback
{
    /// <summary>Le fondu de sortie : au noir, puis retour au jeu.</summary>
    public const double ExitLength = 0.8;

    private double _exit = -1;

    public CinematicPlayback(Cinematic kind) => Kind = kind;

    public Cinematic Kind { get; }
    public double Time { get; private set; }
    public bool Leaving => _exit >= 0;

    public bool Done => Leaving ? _exit >= ExitLength : Time >= Cinematics.Duration(Kind);

    /// <summary>La caméra est revenue au joueur (au milieu du fondu de sortie).</summary>
    public bool GameView => Leaving && _exit >= ExitLength / 2;

    public void Advance(double delta)
    {
        if (Done || !(delta > 0)) return;
        if (Leaving) _exit += delta;
        else
        {
            Time += delta;
            // L'arrivée finit d'elle-même dans les yeux du joueur ; les autres ont besoin d'un fondu.
            if (Kind != Cinematic.Arrivee && Time >= Cinematics.Duration(Kind) - ExitLength / 2) _exit = 0;
        }
    }

    /// <summary>Le joueur passe la scène.</summary>
    public void Skip()
    {
        if (!Leaving && !Done) _exit = 0;
    }

    /// <summary>Le voile noir, de 0 (rien) à 1.</summary>
    public double Black
    {
        get
        {
            if (Leaving) return Math.Clamp(1 - Math.Abs(_exit - ExitLength / 2) / (ExitLength / 2), 0, 1);
            // L'arrivée s'ouvre sur le noir ; les autres s'assombrissent à peine.
            return Kind == Cinematic.Arrivee ? Math.Clamp(1 - Time / 1.8, 0, 1) : Math.Clamp(0.6 - Time, 0, 1);
        }
    }

    /// <summary>Les barres noires, de 0 (rentrées) à 1.</summary>
    public double Bars
    {
        get
        {
            if (Leaving) return GameView ? Math.Clamp((ExitLength - _exit) / (ExitLength / 2), 0, 1) : 1;
            var end = Kind == Cinematic.Arrivee ? (Cinematics.Duration(Kind) - Time) / 1 : 1;
            var start = Kind == Cinematic.Arrivee ? 1 : Time / 0.6;
            return Math.Clamp(Math.Min(start, end), 0, 1);
        }
    }

    /// <summary>L'éclair blanc du lien.</summary>
    public double Flash
    {
        get
        {
            var at = Cinematics.FlashAt(Kind);
            if (at <= 0 || Leaving) return 0;
            var since = Time - at;
            return since < -0.12 ? 0 : since < 0 ? 1 + since / 0.12 : Math.Clamp(1 - since / 0.9, 0, 1);
        }
    }

    /// <summary>La ligne à afficher et son opacité.</summary>
    public (string Text, double Opacity) Line(string subject = "")
    {
        if (!Leaving)
            foreach (var (from, to, text) in Cinematics.Lines(Kind, subject))
                if (Time >= from && Time < to)
                    return (text, Math.Clamp(Math.Min(Time - from, to - Time) / 0.6, 0, 1));
        return ("", 0);
    }
}

/// <summary>
/// Les scènes déjà vues dans un monde (fichier « cinematiques.json » de son dossier) : chacune ne se joue qu'une fois.
/// </summary>
public sealed class SeenCinematics
{
    private readonly string? _path;
    private readonly HashSet<string> _seen = [];

    /// <summary>Sans chemin, rien n'est écrit.</summary>
    public SeenCinematics(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try { _seen.UnionWith(JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? []); }
        // Au pire, une scène se rejoue une fois.
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
    }

    public bool Has(Cinematic c) => _seen.Contains(Cinematics.Name(c));

    /// <summary>Vrai la première fois seulement ; la scène est alors retenue.</summary>
    public bool Claim(Cinematic c)
    {
        if (!_seen.Add(Cinematics.Name(c))) return false;
        if (_path is not null)
            try { WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(_seen.ToArray())); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return true;
    }
}
