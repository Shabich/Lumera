namespace Lumera.Core;

/// <summary>
/// Les chunks chargés. Non protégé contre les accès simultanés : seul le fil principal le modifie.
/// Les chunks modifiés restent en mémoire tant qu'ils ne sont pas sauvegardés.
/// </summary>
public sealed class World
{
    private readonly Dictionary<ChunkPos, Chunk> _chunks = [];
    private readonly HashSet<ChunkPos> _unsaved = [];
    private readonly Func<long> _clock;

    public TerrainGenerator Generator { get; }
    public WorldStorage? Storage { get; }
    public long Seed => Generator.Seed;
    /// <summary>Secondes de navigation : la place des navires en dépend. L'hôte la partage avec ses invités.</summary>
    public double SailTime { get; set; }

    /// <summary>L'eau et la lave en mouvement.</summary>
    public FluidSim Fluids { get; }

    public World(long seed, WorldStorage? storage = null, Func<long>? utcNowMs = null)
    {
        Generator = new TerrainGenerator(seed, storage?.Meta.Relief ?? 1, storage?.Meta.Options);
        Storage = storage;
        Fluids = new FluidSim(this);
        Fluids.Restore(storage?.LoadFluids() ?? []);
        _clock = utcNowMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    public bool TryGet(ChunkPos pos, out Chunk chunk) => _chunks.TryGetValue(pos, out chunk!);

    public IEnumerable<ChunkPos> Loaded => _chunks.Keys;

    /// <summary>Lit la version sauvegardée, sinon génère. Peut être appelé depuis un fil secondaire.</summary>
    public Chunk Create(ChunkPos pos) => Storage?.Load(pos) ?? Generator.Generate(pos);

    public void Insert(Chunk chunk)
    {
        if (_chunks.TryAdd(chunk.Pos, chunk)) Fluids.Loaded(chunk.Pos);
    }

    public Chunk GetOrCreate(ChunkPos pos)
    {
        if (_chunks.TryGetValue(pos, out var c)) return c;
        c = Create(pos);
        _chunks[pos] = c;
        Fluids.Loaded(pos);
        return c;
    }

    public void Unload(ChunkPos pos)
    {
        // Appelé en plein jeu : l'écriture sur le disque se fait à côté.
        if (_unsaved.Contains(pos)) QueueChunk(pos);
        // Sans sauvegarde (invité), un chunk modifié reste en mémoire : le terrain généré ne le remplacerait pas.
        if (Storage is null && _chunks.TryGetValue(pos, out var c) && c.IsModified) return;
        _chunks.Remove(pos);
    }

    /// <summary>Bloc à cette position, ou null si le chunk n'est pas chargé.</summary>
    public Block? Peek(BlockPos p) =>
        _chunks.TryGetValue(p.Chunk, out var c) ? c.Get(p.X & 15, p.Y, p.Z & 15) : null;

    public Block GetBlock(BlockPos p) => GetOrCreate(p.Chunk).Get(p.X & 15, p.Y, p.Z & 15);

    /// <summary>Modification faite par un joueur : date le chunk.</summary>
    public bool SetBlock(BlockPos p, Block block)
    {
        if ((uint)p.Y >= WorldConst.Height || !p.Chunk.InRange) return false;
        var chunk = GetOrCreate(p.Chunk);
        // Arracher une plante des mers laisse de l'eau, pas un trou d'air.
        if (block == Block.Air && Blocks.IsAquatic(chunk.Get(p.X & 15, p.Y, p.Z & 15))) block = Block.Eau;
        var before = chunk.Get(p.X & 15, p.Y, p.Z & 15);
        if (before == block) return false;
        chunk.Set(p.X & 15, p.Y, p.Z & 15, block);
        // La date ne recule jamais, même si l'horloge de l'ordinateur est corrigée.
        chunk.ModifiedUtcMs = Math.Max(_clock(), chunk.ModifiedUtcMs + 1);
        _unsaved.Add(p.Chunk);
        Fluids.Changed(p, before, block);
        return true;
    }

    /// <summary>Changement confirmé par l'hôte : reprend sa date.</summary>
    public bool ApplyRemote(BlockPos p, Block block, long modifiedUtcMs)
    {
        if ((uint)p.Y >= WorldConst.Height || !p.Chunk.InRange) return false;
        var chunk = GetOrCreate(p.Chunk);
        if (block == Block.Air && Blocks.IsAquatic(chunk.Get(p.X & 15, p.Y, p.Z & 15))) block = Block.Eau;
        var changed = chunk.Get(p.X & 15, p.Y, p.Z & 15) != block;
        chunk.Set(p.X & 15, p.Y, p.Z & 15, block);
        // 0 = simple correction : la date du chunk ne change pas.
        if (modifiedUtcMs > 0) chunk.ModifiedUtcMs = modifiedUtcMs;
        if (changed) _unsaved.Add(p.Chunk);
        return changed;
    }

    /// <summary>Le contenu d'un coffre envoyé par l'hôte, avec sa date.</summary>
    public void ReceiveChest(BlockPos p, Stack?[] content, long modifiedUtcMs)
    {
        var there = Peek(p) is { } b && Blocks.IsChest(b) ? b : Block.Coffre;
        ApplyRemote(p, there, modifiedUtcMs);
        if (ChestAt(p) is not { } mine) return;
        content.CopyTo(mine, 0);
        // Le bloc n'a pas changé, mais son contenu si.
        _unsaved.Add(p.Chunk);
    }

    /// <summary>Remplace un chunk par la copie reçue de l'hôte.</summary>
    public void Replace(Chunk chunk)
    {
        _chunks[chunk.Pos] = chunk;
        _unsaved.Add(chunk.Pos);
    }

    public bool Break(BlockPos p)
    {
        var b = GetBlock(p);
        if (!Blocks.Get(b).Breakable) return false;
        // Un coffre plein ne se casse pas : rien ne disparaît.
        if (Blocks.IsChest(b) && ChestAt(p)!.Any(s => s is not null)) return false;
        if (!SetBlock(p, Block.Air)) return false;
        var above = p.Offset(0, 1, 0);
        if (above.Y < WorldConst.Height && Blocks.Get(GetBlock(above)).Shape == Shape.Cross) SetBlock(above, Block.Air);
        return true;
    }

    /// <summary>Change un bloc si les règles le permettent (poser, labourer, arroser, ouvrir…).</summary>
    public bool Place(BlockPos p, Block block)
    {
        if ((uint)p.Y >= WorldConst.Height) return false;
        // Ramasser un liquide au seau.
        if (block == Block.Air && GetBlock(p) is Block.Eau or Block.Lave) return SetBlock(p, Block.Air);
        if (block == Block.Air) return Break(p);
        var below = p.Y > 0 ? GetBlock(p.Offset(0, -1, 0)) : Block.Air;
        // Une tête de lit ne se pose que contre son pied : sinon une moitié refusée en donnerait un de trop.
        if (Beds.IsHead(block) && Beds.Partner(x => GetBlock(x), p, block) is null) return false;
        return Rules.Allowed(GetBlock(p), block, below) && SetBlock(p, block);
    }

    /// <summary>Tous les chunks modifiés connus, avec leur date.</summary>
    public Dictionary<ChunkPos, long> ModifiedIndex()
    {
        var index = new Dictionary<ChunkPos, long>();
        foreach (var (pos, date) in Storage?.SavedChunks() ?? []) index[pos] = date;
        foreach (var chunk in _chunks.Values)
            if (chunk.IsModified) index[chunk.Pos] = chunk.ModifiedUtcMs;
        return index;
    }

    /// <summary>Vrai si ce chunk porte des changements (en mémoire ou sauvegardés) : sans lire tout le monde.</summary>
    public bool IsKept(ChunkPos pos) =>
        _chunks.TryGetValue(pos, out var c) && c.IsModified || Storage?.Has(pos) == true;

    /// <summary>Sauvegarde puis copie le monde, avant qu'une fusion ne le change.</summary>
    public void Backup()
    {
        if (Storage is null) return;
        Save();
        Storage.Backup();
    }

    /// <summary>Le contenu du coffre à cet endroit, ou null s'il n'y a pas de coffre.</summary>
    public Stack?[]? ChestAt(BlockPos p)
    {
        if (!Blocks.IsChest(GetBlock(p))) return null;
        var chunk = GetOrCreate(p.Chunk);
        var key = (p.X & 15, p.Y, p.Z & 15);
        if (!chunk.Chests.TryGetValue(key, out var slots)) chunk.Chests[key] = slots = new Stack?[Chunk.ChestSlots];
        return slots;
    }

    /// <summary>Range des objets dans un coffre ; renvoie ce qui n'a pas tenu.</summary>
    public int Deposit(BlockPos p, int item, int count, int wear = 0, int enchant = 0)
    {
        if (ChestAt(p) is not { } slots || !Items.IsKnown(item) || count <= 0) return count;
        // Un cadre n'a qu'une case, pour un seul objet.
        var frame = Essentials.IsFrame(GetBlock(p));
        var max = frame ? 1 : Items.Get(item).MaxStack;
        var room = frame ? 1 : slots.Length;
        var left = count;
        for (var pass = 0; pass < 2; pass++)
        for (var i = 0; i < room && left > 0; i++)
        {
            if (pass == 0 ? slots[i]?.Item != item || slots[i]!.Enchant != 0 || enchant != 0 : slots[i] is not null) continue;
            var put = Math.Min(left, max - (slots[i]?.Count ?? 0));
            if (put <= 0) continue;
            slots[i] = slots[i] is { } there ? there with { Count = there.Count + put } : new Stack(item, put, wear, enchant);
            left -= put;
        }
        if (left != count) Touch(p.Chunk);
        return left;
    }

    /// <summary>Vide une case de coffre ; renvoie ce qu'elle contenait.</summary>
    public Stack? Withdraw(BlockPos p, int slot)
    {
        if (ChestAt(p) is not { } slots || (uint)slot >= (uint)slots.Length || slots[slot] is not { } stack) return null;
        slots[slot] = null;
        Touch(p.Chunk);
        return stack;
    }

    /// <summary>Notre version de ce chunk devient la plus récente.</summary>
    public void Touch(ChunkPos pos)
    {
        var chunk = GetOrCreate(pos);
        chunk.ModifiedUtcMs = Math.Max(_clock(), chunk.ModifiedUtcMs + 1);
        _unsaved.Add(pos);
    }

    /// <summary>Le texte du panneau à cet endroit, ou null s'il n'y a pas de panneau.</summary>
    public string? SignAt(BlockPos p) =>
        Essentials.IsSign(Peek(p)) ? _chunks[p.Chunk].Signs.GetValueOrDefault((p.X & 15, p.Y, p.Z & 15), "") : null;

    /// <summary>Écrit sur un panneau. Avec une date (venue de l'hôte), elle devient celle du chunk.</summary>
    public bool SetSign(BlockPos p, string text, long? modifiedUtcMs = null)
    {
        if ((uint)p.Y >= WorldConst.Height || !p.Chunk.InRange || !Essentials.IsSign(GetBlock(p))) return false;
        var chunk = GetOrCreate(p.Chunk);
        var key = (p.X & 15, p.Y, p.Z & 15);
        var clean = Signs.Clean(text);
        if (clean.Length == 0) chunk.Signs.Remove(key);
        else chunk.Signs[key] = clean;
        if (modifiedUtcMs is null) Touch(p.Chunk);
        else
        {
            if (modifiedUtcMs > 0) chunk.ModifiedUtcMs = modifiedUtcMs.Value;
            _unsaved.Add(p.Chunk);
        }
        return true;
    }

    public int UnsavedCount => _unsaved.Count;

    /// <summary>Tout est sur le disque au retour (pour quitter, ou avant une copie de secours).</summary>
    public void Save()
    {
        SaveLater();
        Storage?.Flush();
    }

    /// <summary>Pour la sauvegarde automatique : le jeu ne s'arrête pas le temps d'écrire.</summary>
    public void SaveLater()
    {
        foreach (var pos in _unsaved.ToArray()) QueueChunk(pos);
        Storage?.SaveFluids(Fluids.Unfinished());
    }

    private void QueueChunk(ChunkPos pos)
    {
        if (Storage is null) return;
        var chunk = _chunks[pos];
        chunk.Compact();
        Storage.Queue(chunk);
        _unsaved.Remove(pos);
    }
}
