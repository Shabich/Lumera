using System.Text.Json;

namespace Lumera.Core;

/// <summary>Un monde de cet ordinateur, tel qu'on le montre au menu.</summary>
public sealed record WorldEntry(string Folder, string Name, WorldMeta Meta, DateTime LastPlayed);

/// <summary>La liste des mondes : créer, renommer, mettre de côté. Rien n'est jamais effacé pour de bon.</summary>
public static class WorldCatalog
{
    public const int MaxName = 32;

    /// <summary>Les mondes du dossier, le dernier joué en premier.</summary>
    public static IReadOnlyList<WorldEntry> List(string worlds)
    {
        if (!Directory.Exists(worlds)) return [];
        var found = new List<WorldEntry>();
        foreach (var folder in Directory.GetDirectories(worlds))
        {
            if (WorldStorage.ReadMeta(folder) is not { } meta) continue;
            var player = Path.Combine(folder, "player.json");
            var played = File.GetLastWriteTime(File.Exists(player) ? player : Path.Combine(folder, "world.json"));
            var id = Path.GetFileName(folder);
            var name = !string.IsNullOrWhiteSpace(meta.Name) ? meta.Name : id == "monde" ? "Mon monde" : id;
            found.Add(new WorldEntry(id, name, meta, played));
        }
        return [.. found.OrderByDescending(w => w.LastPlayed)];
    }

    /// <summary>Un nombre reste tel quel ; un mot donne toujours la même graine ; vide, c'est au hasard.</summary>
    public static long SeedFrom(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return Random.Shared.NextInt64(long.MinValue, long.MaxValue);
        if (long.TryParse(text, out var number)) return number;
        // FNV-1a : identique sur tous les ordinateurs, contrairement à GetHashCode.
        var hash = 14695981039346656037UL;
        foreach (var c in text) hash = (hash ^ c) * 1099511628211UL;
        return (long)hash;
    }

    /// <summary>Crée un monde et renvoie son dossier.</summary>
    public static string Create(string worlds, string name, string seed, WorldOptions? options = null)
    {
        name = Clean(name);
        if (name.Length == 0) name = "Nouveau monde";
        var folder = $"monde-{Guid.NewGuid().ToString("N")[..8]}";
        WorldStorage.OpenOrCreate(Path.Combine(worlds, folder), SeedFrom(seed), newName: name, options: options ?? new WorldOptions());
        return folder;
    }

    public static void Rename(string worlds, string folder, string name)
    {
        name = Clean(name);
        var root = Path.Combine(worlds, folder);
        if (name.Length == 0 || WorldStorage.ReadMeta(root) is not { } meta) return;
        var path = Path.Combine(root, "world.json");
        File.WriteAllBytes(path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(meta with { Name = name }));
        File.Move(path + ".tmp", path, overwrite: true);
    }

    /// <summary>Déplace le monde dans « mondes-retires », à côté du dossier des mondes. Renvoie sa nouvelle place.</summary>
    public static string Remove(string worlds, string folder)
    {
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(worlds))!;
        var aside = Path.Combine(parent, "mondes-retires");
        Directory.CreateDirectory(aside);
        var target = Path.Combine(aside, $"{folder}-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}");
        Directory.Move(Path.Combine(worlds, folder), target);
        return target;
    }

    private static string Clean(string name)
    {
        name = new string([.. name.Where(c => !char.IsControl(c))]).Trim();
        return name.Length > MaxName ? name[..MaxName].TrimEnd() : name;
    }
}
