namespace Lumera.Core;

/// <summary>
/// La pêche à la canne : on lance, le poisson mord au bout d'un moment, et l'on ferre pendant qu'il
/// tient l'hameçon. Trop tôt ou trop tard, on ne remonte rien.
/// </summary>
public sealed class Fishing(Random random)
{
    private const double BiteSeconds = 1.3;

    private double _wait, _bite;

    public bool Cast { get; private set; }
    /// <summary>Ça mord : c'est le moment de ferrer.</summary>
    public bool Biting => Cast && _bite > 0;

    /// <summary>Lance la ligne ; sous la pluie, ça mord plus vite.</summary>
    public void Throw(bool raining)
    {
        Cast = true;
        _bite = 0;
        _wait = Wait(raining);
    }

    private double Wait(bool raining) => (4 + random.NextDouble() * 11) * (raining ? 0.6 : 1);

    /// <summary>Fait passer le temps ; vrai à l'instant où le poisson mord.</summary>
    public bool Update(double dt)
    {
        if (!Cast) return false;
        if (_bite > 0)
        {
            _bite -= dt;
            // Il a filé : la ligne reste, un autre viendra.
            if (_bite <= 0) _wait = Wait(false);
            return false;
        }
        _wait -= dt;
        if (_wait > 0) return false;
        _bite = BiteSeconds;
        return true;
    }

    /// <summary>Remonte la ligne : l'objet pêché, ou 0.</summary>
    public int Reel()
    {
        var caught = Biting;
        Cast = false;
        _bite = 0;
        if (!caught) return 0;
        return random.Next(100) switch
        {
            < 72 => Items.Poisson,
            < 84 => (int)Block.Coquillage,
            < 91 => Items.Cuir,
            < 96 => (int)Block.Roseau,
            < 99 => (int)Block.Lunargent,
            _ => Items.Boussole,
        };
    }
}
