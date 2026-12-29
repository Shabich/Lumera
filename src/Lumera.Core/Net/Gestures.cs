namespace Lumera.Core.Net;

/// <summary>
/// Ce qu'un invité a gagné ou dépensé en agissant sur un bloc, avant la réponse de l'hôte.
/// Si l'hôte refuse (un ami a été plus rapide), on défait : ni objet en double, ni objet perdu.
/// </summary>
public sealed class Gestures
{
    private const double Window = 10;
    private readonly List<(BlockPos Pos, int Item, int Delta, double At)> _recent = [];

    public void Note(BlockPos p, int item, int delta, double now)
    {
        _recent.RemoveAll(g => now - g.At > Window);
        _recent.Add((p, item, delta, now));
    }

    /// <summary>Ce qui avait été noté pour ce bloc ; on l'oublie aussitôt.</summary>
    public IReadOnlyList<(int Item, int Delta)> Refuse(BlockPos p, double now)
    {
        var undone = _recent.Where(g => g.Pos == p && now - g.At <= Window).Select(g => (g.Item, g.Delta)).ToList();
        _recent.RemoveAll(g => g.Pos == p);
        return undone;
    }
}
