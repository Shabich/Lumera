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
    /// <summary>Souvenirs des bêtes disparues gardés au plus, pour qu'une copie ne les ressuscite pas.</summary>
    public const int MaxDead = 96;
    private readonly string? _path;
    private readonly Dictionary<string, FarmAnimal> _all = [];

    public Livestock(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            foreach (var a in JsonSerializer.Deserialize<List<FarmAnimal>>(File.ReadAllText(path)) ?? [])
                if (IsValid(a)) Keep(a);
        }
        // Un fichier abîmé est mis de côté : le monde s'ouvre quand même.
        catch (JsonException) { File.Copy(path, path + ".abime", overwrite: true); }
    }

    /// <summary>Tout ce qu'on enregistre et partage, les disparus compris.</summary>
    public IReadOnlyCollection<FarmAnimal> All => _all.Values;
    public IEnumerable<FarmAnimal> Alive => _all.Values.Where(a => !Dead(a));
    public FarmAnimal? Find(string id) => _all.GetValueOrDefault(id) is { } a && !Dead(a) ? a : null;
    public bool Full => Alive.Count() >= Max;

    /// <summary>Une date de naissance négative marque une bête disparue : le fichier garde la même forme.</summary>
    public static bool Dead(FarmAnimal a) => a.BornMs < 0;

    /// <summary>La bête a été tuée : elle ne reviendra pas.</summary>
    public void Bury(string id, long now)
    {
        if (Find(id) is { } a) Put(a with { BornMs = -1, UpdatedUtcMs = now });
    }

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
        if (!IsValid(animal) || (!Dead(animal) && Full && Find(animal.Id) is null)) return false;
        _all[animal.Id] = animal;
        // Les plus vieux souvenirs s'effacent.
        foreach (var old in _all.Values.Where(Dead).OrderByDescending(a => a.UpdatedUtcMs).Skip(MaxDead).ToList())
            _all.Remove(old.Id);
        return true;
    }

    /// <summary>Pour chaque animal, la nouvelle la plus récente gagne.</summary>
    public void Merge(IEnumerable<FarmAnimal> others)
    {
        var limit = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 4 * 60 * 1000;
        var changed = false;
        foreach (var a in others)
            if (a.UpdatedUtcMs <= limit && (_all.GetValueOrDefault(a.Id) is not { } mine || a.UpdatedUtcMs > mine.UpdatedUtcMs))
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
