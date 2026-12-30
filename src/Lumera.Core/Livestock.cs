using System.Text.Json;

namespace Lumera.Core;

/// <summary>Un animal apprivoisé. Son identifiant empêche qu'une fusion de mondes le copie.</summary>
public sealed record FarmAnimal(
    string Id, Species Species, double X, double Y, double Z,
    long BornMs, long FedMs, long NextDownMs, long NextBreedMs, long UpdatedUtcMs);

/// <summary>Les animaux d'élevage d'un monde (animals.json).</summary>
public sealed class Livestock
{
    public const int Max = 48;
    private readonly string? _path;
    private readonly Dictionary<string, FarmAnimal> _all = [];

    public Livestock(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            foreach (var a in JsonSerializer.Deserialize<List<FarmAnimal>>(File.ReadAllText(path)) ?? [])
                if (IsValid(a) && _all.Count < Max) _all[a.Id] = a;
        }
        // Un fichier abîmé est mis de côté : le monde s'ouvre quand même.
        catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
    }

    public IReadOnlyCollection<FarmAnimal> All => _all.Values;
    public FarmAnimal? Find(string id) => _all.GetValueOrDefault(id);
    public bool Full => _all.Count >= Max;

    public static bool IsValid(FarmAnimal a) =>
        a.Id is { Length: > 0 and <= 40 } && a.Species == Species.Pelotin &&
        double.IsFinite(a.X + a.Y + a.Z) && Math.Abs(a.X) < 1e7 && Math.Abs(a.Z) < 1e7 && a.Y is > 0 and < WorldConst.Height;

    public bool Put(FarmAnimal animal)
    {
        if (!Keep(animal)) return false;
        Save();
        return true;
    }

    private bool Keep(FarmAnimal animal)
    {
        if (!IsValid(animal) || (Full && !_all.ContainsKey(animal.Id))) return false;
        _all[animal.Id] = animal;
        return true;
    }

    /// <summary>Pour chaque animal, la nouvelle la plus récente gagne.</summary>
    public void Merge(IEnumerable<FarmAnimal> others)
    {
        var limit = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 4 * 60 * 1000;
        var changed = false;
        foreach (var a in others)
            if (a.UpdatedUtcMs <= limit && (Find(a.Id) is not { } mine || a.UpdatedUtcMs > mine.UpdatedUtcMs))
                changed |= Keep(a);
        // Le fichier n'est écrit qu'une fois, pas une fois par animal.
        if (changed) Save();
    }

    private void Save()
    {
        if (_path is null) return;
        WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(_all.Values.ToList()));
    }
}
