using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text.Json;

namespace Lumera.Core;

/// <summary>Id identifie le monde d'une bande d'amis : toutes les copies portent le même.</summary>
public sealed record WorldMeta(int Format, long Seed, string GameVersion, string Id = "", string Name = "", int Relief = 1,
    WorldOptions? Options = null);

public sealed record PlayerState(
    double X, double Y, double Z, float Yaw, float Pitch, BagState? Bag = null, VitalsState? Vitals = null,
    int[]? Home = null, double? Time = null, double? Sail = null, List<int[]>? Booty = null,
    List<int[]>? Shrines = null);

/// <summary>Dossier d'un monde : world.json, player.json et un fichier par chunk modifié.</summary>
public sealed class WorldStorage
{
    public const int Format = 2;
    private const uint Magic = 0x4B434D4C; // "LMCK"

    private readonly string _root;

    public WorldMeta Meta { get; }
    public string Folder => _root;

    private WorldStorage(string root, WorldMeta meta)
    {
        _root = root;
        Meta = meta;
    }

    public static WorldStorage OpenOrCreate(string root, long newSeed, string? newId = null, string newName = "", int newRelief = TerrainGenerator.DeepDwarfRelief,
        WorldOptions? options = null)
    {
        Directory.CreateDirectory(Path.Combine(root, "chunks"));
        var path = Path.Combine(root, "world.json");
        WorldMeta meta;
        if (File.Exists(path))
        {
            meta = JsonSerializer.Deserialize<WorldMeta>(File.ReadAllText(path))
                   ?? throw new InvalidDataException("world.json illisible");
            if (meta.Format > Format)
                throw new InvalidDataException("Ce monde vient d'une version plus récente du jeu. Mets le jeu à jour.");
            if (meta.Format < Format && !string.IsNullOrEmpty(meta.Id))
            {
                // Nouveau format (coffres) : copie de secours de tout le monde avant d'écrire.
                new WorldStorage(root, meta).Backup();
            }
            if (string.IsNullOrEmpty(meta.Id))
            {
                // Monde créé avant la fusion : on lui donne un identifiant, après une copie de secours.
                File.Copy(path, path + ".avant-0.2", overwrite: true);
                meta = meta with { Id = Guid.NewGuid().ToString("N") };
                WriteAtomic(path, JsonSerializer.SerializeToUtf8Bytes(meta));
                new WorldStorage(root, meta).Backup();
            }
            if (meta.Format < Format)
            {
                meta = meta with { Format = Format };
                WriteAtomic(path, JsonSerializer.SerializeToUtf8Bytes(meta));
            }
        }
        else
        {
            meta = new WorldMeta(Format, newSeed, GameInfo.Version, newId ?? Guid.NewGuid().ToString("N"), newName, newRelief, options);
            WriteAtomic(path, JsonSerializer.SerializeToUtf8Bytes(meta));
        }
        return new WorldStorage(root, meta);
    }

    /// <summary>Lit la fiche d'un monde sans rien modifier ; null s'il n'y en a pas ou si elle est illisible.</summary>
    public static WorldMeta? ReadMeta(string root)
    {
        try { return JsonSerializer.Deserialize<WorldMeta>(File.ReadAllText(Path.Combine(root, "world.json"))); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    private string ChunkPath(ChunkPos p) => Path.Combine(_root, "chunks", $"c.{p.X}.{p.Z}.lmc");

    // Forcer l'écriture sur le disque prend plusieurs millisecondes par fichier : les chunks attendent ici
    // qu'un fil secondaire les écrive. « Load » regarde d'abord dans cette file.
    private readonly ConcurrentDictionary<ChunkPos, byte[]> _pending = new();
    private readonly object _writing = new();
    private int _writer;

    public void Save(Chunk chunk)
    {
        _pending[chunk.Pos] = ChunkCodec.Encode(chunk);
        Flush();
    }

    /// <summary>Copie le chunk tout de suite et l'écrit un peu après, sans faire attendre le jeu.</summary>
    public void Queue(Chunk chunk)
    {
        _pending[chunk.Pos] = ChunkCodec.Encode(chunk);
        if (Interlocked.Exchange(ref _writer, 1) == 1) return;
        Task.Run(() =>
        {
            do
            {
                try { Flush(); }
                // Le chunk reste dans la file : la prochaine sauvegarde réessaie et signalera l'erreur.
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    _writer = 0;
                    return;
                }
                _writer = 0;
            } while (!_pending.IsEmpty && Interlocked.Exchange(ref _writer, 1) == 0);
        });
    }

    /// <summary>Écrit tout ce qui attend encore ; au retour, c'est sur le disque.</summary>
    public void Flush()
    {
        // Un seul fil écrit à la fois ; on rend la main entre deux fichiers.
        foreach (var pos in _pending.Keys)
            lock (_writing)
                if (_pending.TryGetValue(pos, out var data))
                {
                    WriteAtomic(ChunkPath(pos), data);
                    // Une version plus récente arrivée entre-temps reste dans la file.
                    _pending.TryRemove(KeyValuePair.Create(pos, data));
                }
    }

    /// <summary>Vrai si ce chunk a une version sauvegardée.</summary>
    public bool Has(ChunkPos pos) => _pending.ContainsKey(pos) || File.Exists(ChunkPath(pos));

    public Chunk? Load(ChunkPos pos)
    {
        var path = ChunkPath(pos);
        if (!_pending.TryGetValue(pos, out var data))
        {
            if (!File.Exists(path)) return null;
            data = File.ReadAllBytes(path);
        }
        var chunk = ChunkCodec.Decode(data);
        if (chunk.Pos != pos) throw new InvalidDataException($"Le fichier {path} contient un autre chunk.");
        return chunk;
    }

    /// <summary>Chunks sauvegardés et date de leur dernière modification (lue dans l'en-tête seul).</summary>
    public IEnumerable<(ChunkPos Pos, long Modified)> SavedChunks()
    {
        Flush();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(_root, "chunks"), "c.*.lmc"))
        {
            var parts = Path.GetFileName(file).Split('.');
            if (parts.Length == 4 && int.TryParse(parts[1], out var x) && int.TryParse(parts[2], out var z))
            {
                using var r = new BinaryReader(File.OpenRead(file));
                if (r.BaseStream.Length < 21 || r.ReadUInt32() != ChunkMagic) continue;
                r.BaseStream.Position = 13; // après signature, version, x, z
                yield return (new ChunkPos(x, z), r.ReadInt64());
            }
        }
    }

    /// <summary>Copie de secours de tout le monde, à côté du dossier des mondes. Garde les 5 dernières.</summary>
    public string Backup()
    {
        Flush();
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(_root))!;
        var folder = Path.Combine(Path.GetDirectoryName(parent) ?? parent, "backups", Path.GetFileName(_root));
        var target = Path.Combine(folder, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(Path.Combine(target, "chunks"));
        foreach (var file in Directory.EnumerateFiles(_root, "*.json"))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        foreach (var file in Directory.EnumerateFiles(Path.Combine(_root, "chunks"), "*.lmc"))
            File.Copy(file, Path.Combine(target, "chunks", Path.GetFileName(file)));
        foreach (var old in Directory.GetDirectories(folder).OrderDescending().Skip(5))
            Directory.Delete(old, recursive: true);
        return target;
    }

    public PlayerState? LoadPlayer()
    {
        var path = Path.Combine(_root, "player.json");
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<PlayerState>(File.ReadAllText(path)); }
        catch (JsonException)
        {
            // On garde le fichier : la prochaine sauvegarde ne l'effacera pas.
            File.Copy(path, path + ".illisible", overwrite: true);
            return null;
        }
    }

    public void SavePlayer(PlayerState state) =>
        WriteAtomic(Path.Combine(_root, "player.json"), JsonSerializer.SerializeToUtf8Bytes(state));

    private string FluidsPath => Path.Combine(_root, "fluids.json");

    /// <summary>L'eau et la lave qui n'ont pas fini de couler. Le plus souvent : rien, donc pas de fichier.</summary>
    public void SaveFluids(List<int[]> cells)
    {
        if (cells.Count > 0) WriteAtomic(FluidsPath, JsonSerializer.SerializeToUtf8Bytes(cells));
        else if (File.Exists(FluidsPath)) File.Delete(FluidsPath);
    }

    public List<int[]> LoadFluids()
    {
        if (!File.Exists(FluidsPath)) return [];
        try { return JsonSerializer.Deserialize<List<int[]>>(File.ReadAllBytes(FluidsPath)) ?? []; }
        // Au pire, un ruisseau reste figé : le monde s'ouvre quand même.
        catch (Exception e) when (e is JsonException or IOException) { return []; }
    }

    private string DropsPath => Path.Combine(_root, "drops.json");

    /// <summary>Les objets par terre. Aucun : pas de fichier.</summary>
    public void SaveDrops(List<DropState> drops)
    {
        if (drops.Count > 0) WriteAtomic(DropsPath, JsonSerializer.SerializeToUtf8Bytes(drops));
        else if (File.Exists(DropsPath)) File.Delete(DropsPath);
    }

    public List<DropState> LoadDrops()
    {
        if (!File.Exists(DropsPath)) return [];
        try { return JsonSerializer.Deserialize<List<DropState>>(File.ReadAllBytes(DropsPath)) ?? []; }
        catch (Exception e) when (e is JsonException or IOException) { return []; }
    }

    private string CartsPath => Path.Combine(_root, "carts.json");

    /// <summary>Les chariots posés par les joueurs. Aucun : pas de fichier.</summary>
    public void SaveCarts(List<CartState> carts)
    {
        if (carts.Count > 0) WriteAtomic(CartsPath, JsonSerializer.SerializeToUtf8Bytes(carts));
        else if (File.Exists(CartsPath)) File.Delete(CartsPath);
    }

    public List<CartState> LoadCarts()
    {
        if (!File.Exists(CartsPath)) return [];
        try { return JsonSerializer.Deserialize<List<CartState>>(File.ReadAllBytes(CartsPath)) ?? []; }
        catch (Exception e) when (e is JsonException or IOException) { return []; }
    }

    /// <summary>Écrit à côté puis renomme : une coupure de courant ne laisse pas un fichier à moitié écrit.</summary>
    internal static void WriteAtomic(string path, byte[] data)
    {
        var tmp = path + ".tmp";
        using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
        {
            f.Write(data);
            f.Flush(flushToDisk: true);
        }
        File.Move(tmp, path, overwrite: true);
    }

    internal static uint ChunkMagic => Magic;
}

/// <summary>Format binaire d'un chunk, commun à la sauvegarde et (plus tard) au réseau.</summary>
public static class ChunkCodec
{
    // La version 3 ajoute l'usure des outils rangés dans les coffres, la 4 leurs enchantements.
    // Un chunk sans rien de tout cela reste en version 2.
    // La version 5 ajoute le texte des panneaux.
    private const byte Version = 5, EnchantVersion = 4, WornVersion = 3, PlainVersion = 2;

    public static byte[] Encode(Chunk chunk)
    {
        var output = new MemoryStream();
        var signed = chunk.Signs.Count > 0;
        var enchanted = signed || chunk.Chests.Values.Any(slots => slots.Any(s => s is { Enchant: not 0 }));
        var worn = enchanted || chunk.Chests.Values.Any(slots => slots.Any(s => s?.Wear > 0));
        using (var w = new BinaryWriter(output, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(WorldStorage.ChunkMagic);
            w.Write(signed ? Version : enchanted ? EnchantVersion : worn ? WornVersion : PlainVersion);
            w.Write(chunk.Pos.X);
            w.Write(chunk.Pos.Z);
            w.Write(chunk.ModifiedUtcMs);
            w.Flush();
            using var deflate = new DeflateStream(output, CompressionLevel.Fastest, leaveOpen: true);
            using var body = new BinaryWriter(deflate);
            for (var i = 0; i < WorldConst.SectionCount; i++) chunk.Section(i).Write(body);
            var chests = chunk.Chests.Where(c => c.Value.Any(s => s is not null)).OrderBy(c => c.Key).ToList();
            body.Write(chests.Count);
            foreach (var ((x, y, z), slots) in chests)
            {
                body.Write((byte)x);
                body.Write((short)y);
                body.Write((byte)z);
                foreach (var stack in slots)
                {
                    body.Write((short)(stack?.Item ?? 0));
                    body.Write((byte)(stack?.Count ?? 0));
                    if (worn) body.Write((short)(stack?.Wear ?? 0));
                    if (enchanted) body.Write((ushort)(stack?.Enchant ?? 0));
                }
            }
            if (signed)
            {
                body.Write(chunk.Signs.Count);
                foreach (var ((x, y, z), text) in chunk.Signs.OrderBy(s => s.Key))
                {
                    body.Write((byte)x);
                    body.Write((short)y);
                    body.Write((byte)z);
                    body.Write(text);
                }
            }
        }
        return output.ToArray();
    }

    /// <summary>Lève <see cref="InvalidDataException"/> si les données sont abîmées ou invalides.</summary>
    public static Chunk Decode(byte[] data)
    {
        try
        {
            var input = new MemoryStream(data);
            using var r = new BinaryReader(input);
            if (r.ReadUInt32() != WorldStorage.ChunkMagic) throw new InvalidDataException("Ce n'est pas un chunk.");
            var version = r.ReadByte();
            if (version is < 1 or > Version) throw new InvalidDataException("Version de chunk inconnue.");
            var pos = new ChunkPos(r.ReadInt32(), r.ReadInt32());
            var modified = r.ReadInt64();
            if (!pos.InRange || modified < 0) throw new InvalidDataException("Position ou date invalide.");

            using var body = new BinaryReader(new DeflateStream(input, CompressionMode.Decompress));
            var sections = new Section[WorldConst.SectionCount];
            for (var i = 0; i < sections.Length; i++) sections[i] = Section.Read(body);
            var chunk = new Chunk(pos, sections) { ModifiedUtcMs = modified };
            if (version >= 2) ReadChests(body, chunk, version >= WornVersion, version >= EnchantVersion);
            if (version >= Version) ReadSigns(body, chunk);
            return chunk;
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("Chunk tronqué.", e);
        }
    }

    private static void ReadSigns(BinaryReader r, Chunk chunk)
    {
        var count = r.ReadInt32();
        if (count is < 0 or > 4096) throw new InvalidDataException("Trop de panneaux.");
        for (var i = 0; i < count; i++)
        {
            int x = r.ReadByte(), y = r.ReadInt16(), z = r.ReadByte();
            var text = Signs.Clean(r.ReadString());
            if (x > 15 || z > 15 || !Essentials.IsSign(chunk.Get(x, y, z))) throw new InvalidDataException("Panneau invalide.");
            chunk.Signs[(x, y, z)] = text;
        }
    }

    private static void ReadChests(BinaryReader r, Chunk chunk, bool worn, bool enchanted)
    {
        var count = r.ReadInt32();
        if (count is < 0 or > 4096) throw new InvalidDataException("Trop de coffres.");
        for (var c = 0; c < count; c++)
        {
            int x = r.ReadByte(), y = r.ReadInt16(), z = r.ReadByte();
            if (x > 15 || z > 15 || !Blocks.IsChest(chunk.Get(x, y, z))) throw new InvalidDataException("Coffre invalide.");
            var slots = new Stack?[Chunk.ChestSlots];
            for (var i = 0; i < slots.Length; i++)
            {
                int item = r.ReadInt16(), amount = r.ReadByte();
                int wear = worn ? r.ReadInt16() : 0;
                int enchant = enchanted ? r.ReadUInt16() : 0;
                if (amount == 0) continue;
                if (!Items.IsKnown(item) || amount > Items.Get(item).MaxStack)
                    throw new InvalidDataException("Objet invalide dans un coffre.");
                enchant = Enchants.Clamp(item, enchant);
                slots[i] = new Stack(item, amount, Durability.Clamp(item, wear, enchant), enchant);
            }
            chunk.Chests[(x, y, z)] = slots;
        }
    }
}
