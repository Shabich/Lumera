using System.Text;
using System.Text.Json;
using Lumera.Core.Net;

namespace Lumera.Core;

/// <summary>Un repère posé sur la carte. <see cref="From"/> : le nom de l'ami qui l'a partagé, sinon vide.</summary>
public sealed record Waypoint(string Id, string Name, double X, double Y, double Z, int Color, string From = "");

/// <summary>
/// Les repères d'un joueur dans un monde, et celui qu'il suit. Rangés dans le dossier du monde
/// (reperes.json), à côté de la carte : ils ne sont jamais envoyés sans qu'on le demande.
/// </summary>
public sealed class WaypointBook
{
    public const int Max = 64;
    public const int NameLength = 24;
    /// <summary>Au-delà, ce n'est plus une position du monde.</summary>
    private const double Limit = WorldConst.MaxChunkCoord * 16.0;

    public static readonly IReadOnlyList<int> Colors =
        [0xff5a5a, 0xffa040, 0xffe14d, 0x6ee06a, 0x40e8d0, 0x5aa0ff, 0xc07aff, 0xff7ac8];

    private sealed record Saved(List<Waypoint>? Waypoints, Waypoint? Target, bool Beam = true);

    private readonly List<Waypoint> _all = [];
    private string? _path;

    public IReadOnlyList<Waypoint> All => _all;
    /// <summary>Ce qu'on suit : un de nos repères, ou la copie d'un lieu de la carte (village, sanctuaire…).</summary>
    public Waypoint? Target { get; private set; }
    /// <summary>Montrer une colonne de lumière sur ce qu'on suit.</summary>
    public bool Beam { get; private set; } = true;
    /// <summary>Augmente à chaque changement : l'écran sait quand se redessiner.</summary>
    public int Version { get; private set; }
    /// <summary>La dernière écriture a échoué (disque plein…).</summary>
    public string? Error { get; private set; }

    /// <summary>Un nom sans caractères invisibles et pas trop long, ou null s'il ne reste rien.</summary>
    public static string? CleanName(string name)
    {
        if (Chat.Clean(name) is not { } clean) return null;
        var cut = new StringBuilder();
        foreach (var rune in clean.EnumerateRunes())
        {
            if (cut.Length + rune.Utf16SequenceLength > NameLength) break;
            cut.Append(rune.ToString());
        }
        return cut.ToString().TrimEnd();
    }

    public static bool IsPlace(double x, double y, double z) =>
        double.IsFinite(x) && double.IsFinite(y) && double.IsFinite(z) &&
        Math.Abs(x) < Limit && Math.Abs(z) < Limit && y is > -64 and < 1024;

    private static int Hue(int color) => (color % Colors.Count + Colors.Count) % Colors.Count;

    /// <summary>Le nom proposé pour le prochain repère.</summary>
    public string NextName()
    {
        for (var i = 1; ; i++)
            if (_all.All(w => w.Name != $"Repère {i}")) return $"Repère {i}";
    }

    /// <summary>La couleur proposée : on fait le tour de la palette.</summary>
    public int NextColor() => _all.Count % Colors.Count;

    /// <summary>Ajoute un repère ; null s'il y en a déjà trop ou si la position n'a pas de sens.</summary>
    public Waypoint? Add(string name, double x, double y, double z, int color, string from = "")
    {
        if (_all.Count >= Max || !IsPlace(x, y, z)) return null;
        var added = new Waypoint(Guid.NewGuid().ToString("N"), CleanName(name) ?? NextName(), x, y, z, Hue(color), from);
        _all.Add(added);
        Changed();
        return added;
    }

    /// <summary>Un ami nous en envoie un. Le même, déjà reçu, n'est pas ajouté deux fois.</summary>
    public Waypoint? Receive(Waypoint shared, string from)
    {
        var known = _all.FirstOrDefault(w => w.Name == shared.Name &&
            Math.Floor(w.X) == Math.Floor(shared.X) && Math.Floor(w.Z) == Math.Floor(shared.Z));
        return known ?? Add(shared.Name, shared.X, shared.Y, shared.Z, shared.Color, from);
    }

    /// <summary>Change le nom et la couleur ; un nom vide garde l'ancien.</summary>
    public bool Edit(string id, string name, int color)
    {
        var i = _all.FindIndex(w => w.Id == id);
        if (i < 0) return false;
        _all[i] = _all[i] with { Name = CleanName(name) ?? _all[i].Name, Color = Hue(color) };
        if (Target?.Id == id) Target = _all[i];
        Changed();
        return true;
    }

    public bool Remove(string id)
    {
        if (_all.RemoveAll(w => w.Id == id) == 0) return false;
        if (Target?.Id == id) Target = null;
        Changed();
        return true;
    }

    /// <summary>Suit ce point ; null pour ne plus rien suivre.</summary>
    public void Track(Waypoint? target)
    {
        Target = target;
        Changed();
    }

    /// <summary>Ce qu'on suit a bougé (un navire, un ami) : rien à écrire, on ne garde que la dernière position.</summary>
    public void Move(double x, double z)
    {
        if (Target is { } t) Target = t with { X = x, Z = z };
    }

    public void ShowBeam(bool beam)
    {
        Beam = beam;
        Changed();
    }

    private void Changed()
    {
        Version++;
        Save();
    }

    public void Save()
    {
        if (_path is null) return;
        // Le numéro d'un ami change d'une partie à l'autre : on ne le retrouverait pas.
        var target = Target?.Id.StartsWith(Friend, StringComparison.Ordinal) == true ? null : Target;
        try
        {
            WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(new Saved(_all, target, Beam)));
            Error = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Error = e.Message;
        }
    }

    /// <summary>Début de l'identifiant d'un ami suivi.</summary>
    public const string Friend = "ami:";

    /// <summary>Un fichier absent (les mondes d'avant) donne un carnet vide ; un fichier abîmé est mis de côté.</summary>
    public static WaypointBook Load(string? path)
    {
        var book = new WaypointBook { _path = path };
        if (path is null || !File.Exists(path)) return book;
        try
        {
            var saved = JsonSerializer.Deserialize<Saved>(File.ReadAllText(path));
            foreach (var w in saved?.Waypoints ?? [])
                if (book._all.Count < Max && Valid(w) is { } ok) book._all.Add(ok);
            book.Target = saved?.Target is { } t ? Valid(t) : null;
            book.Beam = saved?.Beam ?? true;
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".illisible", overwrite: true);
        }
        return book;
    }

    private static Waypoint? Valid(Waypoint? w) =>
        w is { Id.Length: > 0, Name: not null } && IsPlace(w.X, w.Y, w.Z)
            ? w with { Name = CleanName(w.Name) ?? "Repère", Color = Hue(w.Color), From = w.From ?? "" }
            : null;

    // ----- Pour le réseau -----

    public static void Write(BinaryWriter w, Waypoint point)
    {
        w.Write(point.Name);
        w.Write(point.X);
        w.Write(point.Y);
        w.Write(point.Z);
        w.Write((byte)Hue(point.Color));
    }

    /// <summary>Un repère reçu : tout est vérifié, rien n'est cru sur parole.</summary>
    public static Waypoint Read(BinaryReader r)
    {
        var name = CleanName(r.ReadString());
        double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble();
        var color = r.ReadByte();
        if (name is null || color >= Colors.Count || !IsPlace(x, y, z)) throw new InvalidDataException("Repère invalide.");
        return new Waypoint("", name, x, y, z, color);
    }
}

/// <summary>La petite boussole de la minicarte : où dessiner ce qu'on suit (le nord en haut).</summary>
public static class Compass
{
    /// <summary>
    /// La place, en pixels depuis le centre d'une carte de côté <paramref name="size"/>, d'un point situé à
    /// (dx, dz) blocs. Trop loin, il reste collé au bord, dans la bonne direction, et Inside vaut faux.
    /// </summary>
    public static (double X, double Y, bool Inside) Place(double dx, double dz, double blocksPerPixel, double size, double margin)
    {
        double px = dx / blocksPerPixel, py = dz / blocksPerPixel;
        var half = size / 2 - margin;
        var far = Math.Max(Math.Abs(px), Math.Abs(py));
        return far <= half ? (px, py, true) : (px * half / far, py * half / far, false);
    }

    public static int Distance(double dx, double dz) => (int)Math.Round(Math.Sqrt(dx * dx + dz * dz));
}
