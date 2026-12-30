namespace Lumera.Core.Net;

/// <summary>
/// Quand une liaison est jugée bonne ou mauvaise, et quand l'hôte passe la main. Les seuils sont larges exprès :
/// changer d'hôte fige la partie un instant, cela ne vaut la peine que si elle est déjà pénible.
/// </summary>
public sealed record LinkRules
{
    /// <summary>Entre deux mesures du temps d'aller-retour.</summary>
    public double PingSeconds { get; init; } = 2;
    /// <summary>Mauvaise : même le mieux servi des amis attend plus que cela (en secondes).</summary>
    public double Bad { get; init; } = 0.35;
    /// <summary>Redevenue bonne seulement en dessous de cela : entre les deux, on ne change pas d'avis.</summary>
    public double Good { get; init; } = 0.2;
    /// <summary>Combien de temps la liaison doit rester mauvaise.</summary>
    public double BadSeconds { get; init; } = 45;
    /// <summary>Temps laissé à une partie qu'on vient d'ouvrir avant de la juger.</summary>
    public double Warmup { get; init; } = 120;
    /// <summary>La même chose après une relève : pas de va-et-vient entre hôtes.</summary>
    public double WarmupAfterChange { get; init; } = 600;
    /// <summary>La nouvelle liste de relève doit être arrivée chez tous avant qu'on parte.</summary>
    public double NoticeSeconds { get; init; } = 3;
}

/// <summary>Le temps d'aller-retour vers un invité. Une seule question en route à la fois.</summary>
public sealed class LinkMeter
{
    /// <summary>Il faut quelques mesures avant de juger.</summary>
    private const int Enough = 5;
    /// <summary>Les limites entre les rangs (en secondes), et la marge à franchir pour changer de rang.</summary>
    private static readonly double[] Steps = [0.15, 0.35, 0.7];
    private const double Margin = 0.2;

    private double _asked = -1, _last = double.NegativeInfinity, _smooth;
    private int _count, _question;

    /// <summary>0 : bonne liaison (ou pas encore mesurée) ; 3 : très mauvaise.</summary>
    public int Rank { get; private set; }
    public bool Measured => _count >= Enough;

    /// <summary>Le numéro de la question à envoyer, ou null si ce n'est pas le moment.</summary>
    public int? Ask(double now, double every)
    {
        if (_asked >= 0 || now - _last < every) return null;
        (_asked, _last) = (now, now);
        return ++_question;
    }

    public void Answer(int question, double now)
    {
        if (question != _question || _asked < 0) return;
        var took = now - _asked;
        _asked = -1;
        _smooth = _count == 0 ? took : _smooth + (took - _smooth) * 0.25;
        _count++;
        if (!Measured) return;
        while (Rank < Steps.Length && _smooth > Steps[Rank] * (1 + Margin)) Rank++;
        while (Rank > 0 && _smooth < Steps[Rank - 1] * (1 - Margin)) Rank--;
    }

    /// <summary>Le temps actuel : une réponse qui tarde compte sans attendre son arrivée.</summary>
    public double Delay(double now) => _asked >= 0 ? Math.Max(_smooth, now - _asked) : _smooth;

    /// <summary>Notre propre programme s'est arrêté un moment : la question en route ne veut plus rien dire.</summary>
    public void Forget() => _asked = -1;
}

/// <summary>
/// La liaison de l'hôte est-elle durablement mauvaise ? On ne peut l'affirmer que si tous les amis en souffrent :
/// avec un seul invité, impossible de savoir de quel côté est le problème.
/// </summary>
public sealed class Degradation(LinkRules rules)
{
    public const int MinGuests = 2;
    private double? _since;

    /// <param name="delays">Le temps d'aller-retour vers chaque invité mesuré.</param>
    public bool Update(IReadOnlyList<double> delays, double now)
    {
        if (delays.Count < MinGuests || delays.Min() < rules.Good) _since = null;
        else if (delays.Min() > rules.Bad) _since ??= now;
        return _since is { } since && now - since >= rules.BadSeconds;
    }

    public void Reset() => _since = null;
}
