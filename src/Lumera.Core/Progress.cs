using System.Text.Json;

namespace Lumera.Core;

/// <summary>Les niveaux du veilleur. Chacun demande 30 points de plus que le précédent.</summary>
public static class Levels
{
    /// <summary>Au-delà, on ne compte plus.</summary>
    public const int MaxXp = 10_000_000;

    /// <summary>Ce qu'il faut pour passer du niveau <paramref name="level"/> au suivant.</summary>
    public static int Need(int level) => 100 + 30 * (level - 1);

    /// <summary>Le niveau (à partir de 1), les points déjà faits vers le suivant, et ce qu'il en demande.</summary>
    public static (int Level, int Into, int Need) Of(int xp)
    {
        var level = 1;
        var left = Math.Clamp(xp, 0, MaxXp);
        while (left >= Need(level)) left -= Need(level++);
        return (level, left, Need(level));
    }
}

/// <summary>
/// Un succès : il est obtenu quand le compteur <see cref="Counter"/> atteint <see cref="Goal"/>,
/// ou quand l'un des objets de <see cref="Items"/> est passé dans le sac. Il ne paie qu'une fois.
/// </summary>
public sealed record Achievement(string Id, string Name, string Description, int Xp, string Counter = "", int Goal = 1, int[]? Items = null);

public static class Achievements
{
    private static Achievement Item(string id, string name, string description, int xp, params int[] items) =>
        new(id, name, description, xp, Items: items);

    public static readonly IReadOnlyList<Achievement> All =
    [
        // Les premiers pas.
        Item("bois", "Premier copeau", "Ramasser du bois.", 10,
            (int)Block.Tronc, (int)Block.TroncVoute, (int)Block.TroncArgent, (int)Block.TroncSombre),
        Item("etabli", "Bricoleur", "Fabriquer un établi.", 15, (int)Block.Etabli),
        Item("pioche", "Première pioche", "Obtenir une pioche.", 15, Items.PiocheBois, Items.PiochePierre, Items.PiocheLunargent),
        Item("lame", "Veilleur armé", "Obtenir une épée.", 20, Items.EpeeBois, Items.EpeePierre, Items.EpeeLunargent),
        Item("cuisine", "Au coin du feu", "Cuire de la viande ou un poisson.", 20, Items.ViandeCuite, Items.PoissonGrille),
        Item("peche", "Pêcheur patient", "Attraper un poisson.", 20, Items.Poisson),
        Item("cape", "Sous ta cape", "Obtenir une cape.", 30, Items.Cape, Items.CapeLunargent, Items.CapeCristal, Items.CapeCarmine),
        Item("forge", "Forge de lune", "Obtenir un outil ou une lame de lunargent.", 50,
            Items.PiocheLunargent, Items.EpeeLunargent, Items.PelleLunargent),
        // Sous terre.
        new("ambre", "Lueur d'ambre", "Miner de l'ambre-braise.", 20, "ore.AmbreBraise"),
        new("lunargent", "Éclat de lune", "Miner du lunargent.", 30, "ore.Lunargent"),
        new("cristal", "Cœur de cristal", "Miner du cristal.", 50, "ore.Cristal"),
        new("mineur50", "Mineur acharné", "Miner 50 minerais.", 60, "ore", 50),
        new("mineur250", "Roi des filons", "Miner 250 minerais.", 150, "ore", 250),
        new("profondeurs", "Tout au fond", "Descendre près du fond du monde.", 30, "depth"),
        // Face aux cauchemars.
        new("cauchemar", "Premier cauchemar", "Vaincre un monstre.", 20, "monster"),
        new("chasseur25", "Chasseur de cauchemars", "Vaincre 25 monstres.", 60, "monster", 25),
        new("chasseur100", "Gardien des nuits", "Vaincre 100 monstres.", 150, "monster", 100),
        new("especes", "Bestiaire bien rempli", "Vaincre 10 espèces différentes.", 60, "species", 10),
        new("geant", "Tombeur de géants", "Vaincre un monstre d'au moins 20 points de vie.", 80, "giant"),
        // La vie dans le rêve.
        new("gardien", "Briseur de gardiens", "Vaincre un boss.", 150, "boss"),
        new("compagnon", "Un ami fidèle", "Te lier à un compagnon.", 50, "companion"),
        new("monture", "En selle", "Monter sur une créature.", 30, "mount"),
        new("troc", "Premier troc", "Faire un échange avec un habitant.", 25, "trade"),
        new("dodo", "Bonne nuit", "Te coucher dans un lit à la nuit tombée.", 20, "sleep"),
        new("offrande", "Béni des dieux", "Enchanter un objet sur un autel.", 60, "enchant"),
        new("ciel", "La tête dans les nuages", "Monter très haut dans le ciel.", 30, "sky"),
        // Le temps passé.
        new("heure", "Une heure de rêve", "Jouer une heure en survie.", 60, "seconds", 3600),
        new("dixheures", "Veilleur fidèle", "Jouer dix heures en survie.", 200, "seconds", 36_000),
        new("niveau10", "Grand veilleur", "Atteindre le niveau 10.", 100, "level", 10),
    ];
}

/// <summary>Ce qu'on annonce au joueur : un succès ou un niveau.</summary>
public sealed record Award(string Title, string Detail, bool LevelUp);

/// <summary>
/// Le profil du joueur : ses points d'expérience et ses succès, les mêmes dans tous ses mondes.
/// Rangé dans « profil.json », dans le dossier du jeu. Il ne change rien aux règles du jeu.
/// </summary>
public sealed class PlayerProfile
{
    private const int Format = 1;

    private sealed record Data(
        int Format, int Xp, string[]? Done, Dictionary<string, int>? Counts, int[]? Species, Dictionary<string, long[]>? Mined);

    private readonly string? _path;
    /// <summary>Le fichier vient d'une version plus récente, ou n'a pas pu être lu : on n'y touche pas.</summary>
    private readonly bool _keepFile;
    private readonly HashSet<string> _done = [];
    private readonly Dictionary<string, int> _counts = [];
    private readonly HashSet<int> _species = [];
    /// <summary>Pour chaque monde, les places des minerais qui ont déjà rapporté.</summary>
    private readonly Dictionary<string, HashSet<long>> _mined = [];
    private readonly List<Award> _news = [];
    private double _seconds;

    public int Xp { get; private set; }
    public (int Level, int Into, int Need) Level => Levels.Of(Xp);
    /// <summary>Vrai s'il y a quelque chose à enregistrer.</summary>
    public bool Dirty { get; private set; }

    /// <summary>Sans chemin, le profil reste en mémoire (tests).</summary>
    public PlayerProfile(string? path = null)
    {
        _path = path;
        if (path is null || !File.Exists(path)) return;
        try
        {
            var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(path)) ?? throw new JsonException("Profil vide.");
            if (data.Format > Format)
            {
                _keepFile = true;
                return;
            }
            Xp = Math.Clamp(data.Xp, 0, Levels.MaxXp);
            _done.UnionWith(data.Done ?? []);
            foreach (var (key, value) in data.Counts ?? []) _counts[key] = Math.Max(0, value);
            _species.UnionWith(data.Species ?? []);
            foreach (var (world, places) in data.Mined ?? []) _mined[world] = [.. places ?? []];
        }
        // Un fichier abîmé est mis de côté : on repart de zéro, sans rien effacer.
        catch (JsonException) { _keepFile = !SetAside(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _keepFile = true; }
    }

    private static bool SetAside(string path)
    {
        try
        {
            File.Copy(path, path + ".abime", overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Écrit le profil s'il a changé. En cas d'échec (IOException), il reste à écrire.</summary>
    public void Save()
    {
        if (!Dirty || _path is null || _keepFile) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        var data = new Data(Format, Xp, [.. _done], _counts, [.. _species],
            _mined.ToDictionary(m => m.Key, m => m.Value.ToArray()));
        WorldStorage.WriteAtomic(_path, JsonSerializer.SerializeToUtf8Bytes(data));
        Dirty = false;
    }

    public bool Has(string achievement) => _done.Contains(achievement);
    public int Unlocked => Achievements.All.Count(a => _done.Contains(a.Id));
    public int Count(string counter) => _counts.GetValueOrDefault(counter);

    /// <summary>Où en est un succès, sur son but.</summary>
    public int Progress(Achievement a) =>
        Has(a.Id) ? a.Goal : Math.Min(a.Goal, a.Counter == "level" ? Level.Level : Count(a.Counter));

    /// <summary>Les annonces depuis le dernier appel.</summary>
    public List<Award> TakeNews()
    {
        var taken = _news.ToList();
        _news.Clear();
        return taken;
    }

    /// <summary>Ce que vaut un minerai (0 : ce n'en est pas un).</summary>
    public static int OreXp(Block block) => block switch
    {
        Block.PierrePlume => 2,
        Block.AmbreBraise => 3,
        Block.Lunargent => 6,
        Block.Cristal => 10,
        _ => 0,
    };

    /// <summary>
    /// Un bloc vient d'être cassé en survie. Seul un minerai né avec le monde (« pristine ») rapporte, avec
    /// un outil qui le récolte, et une seule fois par place : le reposer puis le recasser ne donne rien.
    /// </summary>
    public void Mine(string world, BlockPos p, Block block, bool pristine, int held)
    {
        var xp = OreXp(block);
        if (xp == 0 || !pristine || Items.Drops(block, held).Length == 0) return;
        if (!_mined.TryGetValue(world, out var places)) _mined[world] = places = [];
        if (!places.Add(Place(p))) return;
        Gain(xp);
        Add("ore", 1);
        Add("ore." + block, 1);
    }

    private static long Place(BlockPos p) => ((long)(p.X & 0x3FFFFFF) << 35) | ((long)(p.Z & 0x3FFFFFF) << 9) | (uint)(p.Y & 511);

    /// <summary>Ce que vaut la défaite d'une créature. Les petits et les habitants paisibles ne valent rien.</summary>
    public static int KillXp(Species s, bool young)
    {
        if (Wildlife.IsBossRank(s)) return 50;
        if (young || s is Species.Veilleur or Species.Kitsa or Species.Neli or Species.Orune or Species.Airan or Species.Martelin) return 0;
        return Wildlife.Monsters.ContainsKey(s)
            ? Math.Min(50, 4 + Wildlife.Health(s) / 2)
            : Math.Min(8, 1 + Wildlife.Health(s) / 6);
    }

    /// <summary>Le joueur a porté le dernier coup à cette créature.</summary>
    public void Kill(Species species, bool young)
    {
        var xp = KillXp(species, young);
        if (xp == 0) return;
        Gain(xp);
        if (_species.Add((int)species)) Reach("species", _species.Count);
        if (Wildlife.IsBossRank(species)) Add("boss", 1);
        if (!Wildlife.Monsters.ContainsKey(species)) return;
        Add("monster", 1);
        if (Wildlife.Health(species) >= 20) Add("giant", 1);
    }

    /// <summary>Une chose faite au moins une fois (compagnon, monture, sommeil…).</summary>
    public void Did(string counter) => Reach(counter, 1);

    /// <summary>Les objets passés dans le sac font tomber les succès qui les attendent.</summary>
    public void Found(IReadOnlySet<int> discovered)
    {
        foreach (var a in Achievements.All)
            if (a.Items is { } items && !_done.Contains(a.Id) && items.Any(discovered.Contains))
                Unlock(a);
    }

    /// <summary>Le temps passé à jouer en survie.</summary>
    public void Play(double seconds)
    {
        if (!(seconds > 0)) return;
        _seconds += Math.Min(seconds, 1);
        if (_seconds < 10) return;
        var whole = (int)_seconds;
        _seconds -= whole;
        Add("seconds", whole);
    }

    private void Add(string counter, int amount) => Reach(counter, Count(counter) + amount);

    private void Reach(string counter, int value)
    {
        if (value <= Count(counter)) return;
        _counts[counter] = value;
        Dirty = true;
        foreach (var a in Achievements.All)
            if (a.Counter == counter && value >= a.Goal && !_done.Contains(a.Id))
                Unlock(a);
    }

    private void Unlock(Achievement a)
    {
        if (!_done.Add(a.Id)) return;
        Dirty = true;
        _news.Add(new($"Succès : {a.Name}", $"{a.Description}  +{a.Xp} XP", false));
        Gain(a.Xp);
    }

    private void Gain(int xp)
    {
        var before = Level.Level;
        Xp = Math.Min(Levels.MaxXp, Xp + xp);
        Dirty = true;
        var after = Level.Level;
        if (after == before) return;
        _news.Add(new($"Niveau {after} !", "Ton veilleur grandit.", true));
        Reach("level", after);
    }
}
