using System.Runtime.InteropServices;

namespace Lumera.Core;

/// <summary>Cube de 16×16×16 blocs. Tant qu'il est uniforme (tout air, toute pierre), il ne coûte presque rien.</summary>
public sealed class Section
{
    public const int Volume = 16 * 16 * 16;
    private ushort _uniform;
    private ushort[]? _blocks;

    public bool IsUniform => _blocks is null;
    public bool IsEmpty => _blocks is null && _uniform == 0;
    public Block UniformBlock => (Block)_uniform;

    /// <summary>Vrai s'il y a ici une lampe (recherche rapide).</summary>
    public bool HasLamp => _blocks is null
        ? LightField.Emission((Block)_uniform) > 0
        : _blocks.AsSpan().IndexOfAny(Lamps) >= 0;

    private static readonly ushort[] Lamps =
        [.. Blocks.List.Where(b => LightField.Emission(b.Id) > 0).Select(b => (ushort)b.Id)];

    private static int Index(int x, int y, int z) => (y << 8) | (z << 4) | x;

    /// <summary>Les appareils d'écho de ce cube (recherche rapide : le plus souvent, il n'y en a aucun).</summary>
    public IEnumerable<(int X, int Y, int Z, Block Block)> Echoes()
    {
        if (_blocks is null || !_blocks.AsSpan().ContainsAnyInRange((ushort)Resonance.FirstId, (ushort)(Resonance.EndId - 1))) yield break;
        for (var i = 0; i < Volume; i++)
            if (Resonance.Is((Block)_blocks[i]))
                yield return (i & 15, i >> 8, (i >> 4) & 15, (Block)_blocks[i]);
    }

    public Block Get(int x, int y, int z) => (Block)(_blocks is null ? _uniform : _blocks[Index(x, y, z)]);

    public void Set(int x, int y, int z, Block block)
    {
        if (_blocks is null)
        {
            if (_uniform == (ushort)block) return;
            _blocks = new ushort[Volume];
            Array.Fill(_blocks, _uniform);
        }
        _blocks[Index(x, y, z)] = (ushort)block;
    }

    /// <summary>Revient à la forme compacte si tous les blocs sont identiques.</summary>
    public void Compact()
    {
        if (_blocks is null) return;
        var first = _blocks[0];
        if (_blocks.AsSpan().IndexOfAnyExcept(first) >= 0) return;
        _uniform = first;
        _blocks = null;
    }

    public void Write(BinaryWriter w)
    {
        w.Write(IsUniform);
        if (_blocks is null) { w.Write(_uniform); return; }
        // D'un seul bloc : écrire les blocs un par un dans le compresseur était dix fois plus lent.
        // (Les Mac et les PC rangent les nombres dans le même ordre, le format ne change pas.)
        w.Write(MemoryMarshal.AsBytes(_blocks.AsSpan()));
    }

    public static Section Read(BinaryReader r)
    {
        var s = new Section();
        if (r.ReadBoolean()) { s._uniform = Check(r.ReadUInt16()); return s; }
        s._blocks = new ushort[Volume];
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(s._blocks.AsSpan()));
        foreach (var id in s._blocks) Check(id);
        return s;
    }

    private static ushort Check(ushort id) =>
        Blocks.IsKnown(id) ? id : throw new InvalidDataException($"Bloc inconnu : {id}");
}

public sealed class Chunk
{
    private readonly Section[] _sections;

    public const int ChestSlots = 27;

    public ChunkPos Pos { get; }

    /// <summary>Contenu des coffres, rangé avec le chunk : la fusion garde coffre et contenu ensemble.</summary>
    public Dictionary<(int X, int Y, int Z), Stack?[]> Chests { get; } = [];

    /// <summary>Le texte écrit sur chaque panneau.</summary>
    public Dictionary<(int X, int Y, int Z), string> Signs { get; } = [];

    /// <summary>Date UTC (ms) de la dernière modification par un joueur ; 0 = terrain tel que généré.</summary>
    public long ModifiedUtcMs { get; set; }

    public bool IsModified => ModifiedUtcMs != 0;

    public Chunk(ChunkPos pos)
    {
        Pos = pos;
        _sections = new Section[WorldConst.SectionCount];
        for (var i = 0; i < _sections.Length; i++) _sections[i] = new Section();
    }

    internal Chunk(ChunkPos pos, Section[] sections)
    {
        Pos = pos;
        _sections = sections;
    }

    public Section Section(int index) => _sections[index];

    /// <summary>x et z sont locaux (0 à 15), y est la hauteur dans le monde.</summary>
    public Block Get(int x, int y, int z) =>
        (uint)y >= WorldConst.Height ? Block.Air : _sections[y >> 4].Get(x, y & 15, z);

    public void Set(int x, int y, int z, Block block)
    {
        if ((uint)y >= WorldConst.Height) return;
        _sections[y >> 4].Set(x, y & 15, z, block);
        if (!Blocks.IsChest(block)) Chests.Remove((x, y, z));
        if (Signs.Count > 0 && !Essentials.IsSign(block)) Signs.Remove((x, y, z));
    }

    private int[]? _ground;

    /// <summary>Hauteur du sol d'origine de chaque colonne : au-dessous, il fait sombre.</summary>
    public int[] Ground(TerrainGenerator generator)
    {
        if (_ground is not null) return _ground;
        var ground = new int[256];
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
            ground[z * 16 + x] = generator.ShadeHeightAt(Pos.X * 16 + x, Pos.Z * 16 + z);
        return _ground = ground;
    }

    internal void SetGround(int[] ground) => _ground = ground;

    /// <summary>La hauteur du terrain d'origine, connue pendant la génération.</summary>
    internal int GeneratedGround(int x, int z) => _ground![z * 16 + x];

    /// <summary>Les appareils d'écho du chunk, coordonnées locales et hauteur dans le monde.</summary>
    public IEnumerable<(int X, int Y, int Z, Block Block)> Echoes()
    {
        for (var s = 0; s < _sections.Length; s++)
            foreach (var (x, y, z, block) in _sections[s].Echoes())
                yield return (x, s * 16 + y, z, block);
    }

    public void Compact()
    {
        foreach (var s in _sections) s.Compact();
    }
}
