namespace Lumera.Core;

/// <summary>Un morceau : son ambiance et son numéro.</summary>
public readonly record struct Song(Mood Mood, int Index);

/// <summary>Ce que le lecteur doit faire : lancer ce morceau (ou se taire), avec un fondu de tant de secondes.</summary>
public readonly record struct Cue(Song? Play, double Fade);

/// <summary>
/// Choisit quand jouer quoi : un morceau, un long silence, un autre ; un fondu quand le lieu change,
/// et tout de suite la musique de danger quand des monstres attaquent.
/// </summary>
public sealed class MusicDirector(Random random)
{
    private Mood? _mood;
    private Mood _candidate;
    private double _since, _gap;
    private readonly Dictionary<Mood, int> _last = [];

    public Song? Current { get; private set; }
    /// <summary>Le morceau à préparer à l'avance.</summary>
    public Song Next { get; private set; }
    /// <summary>Celui du danger, prêt à tout moment.</summary>
    public Song Alarm { get; private set; }
    /// <summary>Le silence qui reste avant le prochain morceau.</summary>
    public double Gap => _gap;

    private Song Pick(Mood mood)
    {
        var last = _last.GetValueOrDefault(mood, -1);
        var index = random.Next(last < 0 ? Scores.PerMood : Scores.PerMood - 1);
        if (last >= 0 && index >= last) index++;
        return new(mood, index);
    }

    private double Silence(Mood mood) => mood switch
    {
        Mood.Danger => 0.5,
        Mood.Menu => 12 + random.NextDouble() * 13,
        _ => 60 + random.NextDouble() * 90,
    };

    /// <summary>Avance le temps. « playing » : le morceau en cours n'est pas fini ; « ready » : un morceau est calculé.</summary>
    public Cue? Update(double delta, Mood wanted, bool playing, Func<Song, bool> ready)
    {
        if (_mood is null)
        {
            _mood = _candidate = wanted;
            _gap = wanted switch { Mood.Menu => 1, Mood.Danger => 0, _ => 8 + random.NextDouble() * 12 };
            Next = Pick(wanted);
            Alarm = Pick(Mood.Danger);
        }

        if (Current is { } done && !playing)
        {
            Current = null;
            _gap = Silence(_mood.Value);
            Next = Pick(_mood.Value);
        }

        if (wanted != _candidate) (_candidate, _since) = (wanted, 0);
        else _since += delta;
        var patience = wanted == Mood.Danger ? 0.4 : _mood == Mood.Menu || wanted == Mood.Menu ? 0.5 : _mood == Mood.Danger ? 8 : 5;
        if (_candidate != _mood && _since >= patience)
        {
            var from = _mood.Value;
            _mood = _candidate;
            Next = _mood == Mood.Danger ? Alarm : Pick(_mood.Value);
            if (_mood == Mood.Danger) _gap = 0;
            else if (from == Mood.Danger)
            {
                // Le calme revient : la musique s'efface et laisse un silence.
                _gap = 20 + random.NextDouble() * 20;
                if (Current is not null)
                {
                    Current = null;
                    return new Cue(null, 6);
                }
            }
            else if (_mood == Mood.Menu) _gap = Math.Min(_gap, 1);
            else if (from == Mood.Menu && Current is null) _gap = 8 + random.NextDouble() * 12;
        }

        // Le lieu a changé pendant un morceau : on enchaîne dès que le suivant est prêt.
        if (Current is { } old)
        {
            if (old.Mood == _mood || !ready(Next)) return null;
            return Start(_mood == Mood.Danger ? 1.5 : 5);
        }

        if ((_gap -= delta) > 0 || !ready(Next)) return null;
        return Start(_mood == Mood.Danger ? 0.8 : 1.5);
    }

    private Cue Start(double fade)
    {
        var piece = Next;
        Current = piece;
        _last[piece.Mood] = piece.Index;
        _gap = 0;
        Next = Pick(piece.Mood);
        if (piece.Mood == Mood.Danger) Alarm = Next;
        return new(piece, fade);
    }
}
