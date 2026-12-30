using System.IO.Compression;

namespace Lumera.Core;

/// <summary>
/// La carte des endroits déjà vus : pour chaque colonne, le bloc le plus haut et sa hauteur.
/// Propre à chaque joueur, elle ne fait pas partie de la fusion des mondes.
/// </summary>
public sealed class WorldMap
{
    private const byte Version = 1;
    public const int Unknown = 0x141830;

    private readonly record struct Column(Block Block, short Height);

    private readonly Dictionary<ChunkPos, Column[]> _chunks = [];
    private static readonly Dictionary<Block, int> Colors = [];
    /// <summary>La couleur de chaque colonne, calculée une fois : la carte se redessine plusieurs fois par seconde.</summary>
    private readonly Dictionary<ChunkPos, int[]> _painted = [];

    public bool Changed { get; private set; }
    public int ChunkCount => _chunks.Count;

    public void Update(Chunk chunk)
    {
        var columns = new Column[256];
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
            columns[z * 16 + x] = Top(chunk, x, z);
        if (_chunks.TryGetValue(chunk.Pos, out var old) && old.AsSpan().SequenceEqual(columns)) return;
        _chunks[chunk.Pos] = columns;
        _painted.Remove(chunk.Pos);
        Changed = true;
    }

    private static Column Top(Chunk chunk, int x, int z)
    {
        for (var s = WorldConst.SectionCount - 1; s >= 0; s--)
        {
            if (chunk.Section(s).IsEmpty) continue;
            for (var y = 15; y >= 0; y--)
                if (chunk.Section(s).Get(x, y, z) is var b and not Block.Air)
                    return new Column(b, (short)(s * 16 + y));
        }
        return default;
    }

    /// <summary>Couleur (0xRRVVBB) d'un bloc du monde vu de dessus.</summary>
    public int ColorAt(int x, int z) => Painted(ChunkPos.Of(x, z)) is { } colors ? colors[(z & 15) * 16 + (x & 15)] : Unknown;

    /// <summary>La hauteur du sol vu à cet endroit (au-dessus du bloc le plus haut), ou null si jamais vu.</summary>
    public int? HeightAt(int x, int z)
    {
        if (!_chunks.TryGetValue(ChunkPos.Of(x, z), out var columns)) return null;
        var column = columns[(z & 15) * 16 + (x & 15)];
        return column.Block == Block.Air ? null : column.Height + 1;
    }

    private int[]? Painted(ChunkPos pos)
    {
        if (_painted.TryGetValue(pos, out var colors)) return colors;
        if (!_chunks.TryGetValue(pos, out var columns)) return null;
        _painted[pos] = colors = new int[256];
        for (var i = 0; i < 256; i++) colors[i] = Paint(columns[i]);
        return colors;
    }

    private static int Paint(Column column)
    {
        var (block, height) = column;
        if (block == Block.Air) return Unknown;
        // Plus c'est haut, plus c'est clair ; les fonds marins sont plus sombres.
        var light = block == Block.Eau ? 1.0 : Math.Clamp(1 + (height - WorldConst.SeaLevel - 12) / 130.0, 0.75, 1.35);
        var color = ColorOf(block);
        int Shade(int shift) => Math.Min(255, (int)(((color >> shift) & 255) * light)) << shift;
        return Shade(16) | Shade(8) | Shade(0);
    }

    private static int ColorOf(Block block)
    {
        lock (Colors)
        {
            if (!Colors.TryGetValue(block, out var color))
                Colors[block] = color = Textures.Average(Textures.Draw(Blocks.Get(block).Top).Color);
            return color;
        }
    }

    public void Save(string path) => SaveLater(path)();

    /// <summary>Photographie la carte tout de suite ; l'écriture (lente) peut se faire sur un autre fil.</summary>
    public Action SaveLater(string path)
    {
        // Les colonnes d'un chunk ne sont jamais modifiées sur place : copier la liste suffit.
        var chunks = _chunks.ToArray();
        Changed = false;
        return () => Write(path, chunks);
    }

    private static void Write(string path, KeyValuePair<ChunkPos, Column[]>[] chunks)
    {
        var memory = new MemoryStream();
        memory.WriteByte(Version);
        using (var w = new BinaryWriter(new GZipStream(memory, CompressionLevel.Fastest, leaveOpen: true)))
        {
            w.Write(chunks.Length);
            foreach (var (pos, columns) in chunks)
            {
                w.Write(pos.X);
                w.Write(pos.Z);
                foreach (var c in columns)
                {
                    w.Write((ushort)c.Block);
                    w.Write(c.Height);
                }
            }
        }
        File.WriteAllBytes(path + ".tmp", memory.ToArray());
        File.Move(path + ".tmp", path, overwrite: true);
    }

    /// <summary>Une carte absente ou abîmée repart de zéro : on la redécouvre en marchant.</summary>
    public static WorldMap Load(string path)
    {
        var map = new WorldMap();
        if (!File.Exists(path)) return map;
        try
        {
            var data = File.ReadAllBytes(path);
            if (data.Length == 0 || data[0] != Version) return map;
            using var r = new BinaryReader(new GZipStream(new MemoryStream(data, 1, data.Length - 1), CompressionMode.Decompress));
            var count = r.ReadInt32();
            for (var i = 0; i < count; i++)
            {
                var pos = new ChunkPos(r.ReadInt32(), r.ReadInt32());
                var columns = new Column[256];
                for (var c = 0; c < 256; c++)
                {
                    var id = r.ReadUInt16();
                    columns[c] = new Column(Blocks.IsKnown(id) ? (Block)id : Block.Air, r.ReadInt16());
                }
                map._chunks[pos] = columns;
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            return new WorldMap();
        }
        return map;
    }

    /// <summary>Dessine une image carrée RVBA centrée sur un point, le nord en haut.</summary>
    public void Render(byte[] rgba, int size, double centerX, double centerZ, double blocksPerPixel)
    {
        // Des pixels voisins tombent presque toujours dans le même chunk : on le garde sous la main.
        ChunkPos? last = null;
        int[]? colors = null;
        for (var py = 0; py < size; py++)
        for (var px = 0; px < size; px++)
        {
            var x = (int)Math.Floor(centerX + (px - size / 2) * blocksPerPixel);
            var z = (int)Math.Floor(centerZ + (py - size / 2) * blocksPerPixel);
            var pos = ChunkPos.Of(x, z);
            if (pos != last) (last, colors) = (pos, Painted(pos));
            var color = colors is null ? Unknown : colors[(z & 15) * 16 + (x & 15)];
            var i = (py * size + px) * 4;
            rgba[i] = (byte)(color >> 16);
            rgba[i + 1] = (byte)(color >> 8);
            rgba[i + 2] = (byte)color;
            rgba[i + 3] = 255;
        }
    }
}
