using System.Text.Json;

namespace Lumera.Core;

/// <summary>Une bête sauvage tuée : de quelle espèce, où elle était née, et quand.</summary>
public sealed record Hunted(Species Species, double X, double Z, long Ms);

/// <summary>
/// Ceux qui sont tombés, gardés avec le monde : relancer le jeu ne les fait pas revenir. Un habitant ou un boss
/// revient après <see cref="Wildlife.ReturnMs"/>, une bête sauvage après <see cref="HuntedMs"/> ; un navire
/// repris à ses écumeurs le reste.
/// </summary>
public sealed class Graves
{
    public const long HuntedMs = 20 * 60_000;
    /// <summary>Aussi loin de là, aucune autre bête de la même espèce ne naît tant que le délai court.</summary>
    public const double HuntedRadius = 64;
    public const int MaxHunted = 2000;

    private sealed record Book(Dictionary<string, long> Fallen, List<Hunted> Hunted);

    private readonly string? _path;
    private readonly Book _book = new([], []);

    /// <summary>Sans chemin, tout reste en mémoire (tests).</summary>
    public Graves(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            if (JsonSerializer.Deserialize<Book>(File.ReadAllText(path)) is { Fallen: not null, Hunted: not null } book) _book = book;
        }
        catch (Exception e) when (e is JsonException or IOException) { } // illisible : on repart de rien
    }

    /// <summary>Quand ce nom est tombé ; null : jamais.</summary>
    public long? Since(string who) => _book.Fallen.TryGetValue(who, out var ms) ? ms : null;

    public void Bury(string who, long now)
    {
        _book.Fallen[who] = now;
        Save();
    }

    public void Hunt(Species species, double x, double z, long now)
    {
        _book.Hunted.RemoveAll(h => now - h.Ms >= HuntedMs);
        if (_book.Hunted.Count >= MaxHunted) _book.Hunted.RemoveAt(0);
        _book.Hunted.Add(new(species, x, z, now));
        Save();
    }

    /// <summary>A-t-on tué une bête de cette espèce par ici il y a peu ?</summary>
    public bool Resting(Species species, double x, double z, long now) =>
        _book.Hunted.Any(h => h.Species == species && now - h.Ms < HuntedMs &&
            (h.X - x) * (h.X - x) + (h.Z - z) * (h.Z - z) < HuntedRadius * HuntedRadius);

    private void Save()
    {
        if (_path is null) return;
        try
        {
            // Par un fichier à part : une coupure ne laisse pas un fichier à moitié écrit.
            File.WriteAllBytes(_path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(_book));
            File.Move(_path + ".tmp", _path, true);
        }
        catch (IOException) { } // disque plein ou pris : la mémoire reste juste jusqu'à la fermeture
    }
}
