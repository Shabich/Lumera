using System.Numerics;

namespace Lumera.Core;

/// <summary>Triangles prêts à envoyer à la carte graphique.</summary>
public sealed class MeshData
{
    public readonly List<Vector3> Positions = [];
    public readonly List<Vector3> Normals = [];
    public readonly List<Vector2> Uvs = [];
    /// <summary>Couche de texture de chaque sommet.</summary>
    public readonly List<float> Layers = [];
    /// <summary>Ombrage des coins (1 = plein jour).</summary>
    public readonly List<float> Shade = [];
    /// <summary>Lumière des lampes à chaque sommet (0 à 1).</summary>
    public readonly List<float> Lamp = [];
    /// <summary>Part de la lumière du ciel à chaque sommet (1 = dehors, presque 0 au fond des grottes).</summary>
    public readonly List<float> Sky = [];
    public readonly List<int> Indices = [];
    /// <summary>Les cases où pousse une plante-mâchoire : elle est affichée à part, en volume et animée.</summary>
    public readonly List<Vector3> Plants = [];
    public bool IsEmpty => Indices.Count == 0;
}

/// <summary>
/// Copie d'une section et d'une bordure d'un bloc autour d'elle : le maillage peut alors
/// être calculé sur un autre fil pendant que le monde continue de changer.
/// </summary>
public sealed class SectionSnapshot
{
    private const int Size = 18;
    private readonly Block[] _blocks = new Block[Size * Size * Size];

    public LightField? Light { get; private set; }

    public const float Dark = 0.08f;
    private readonly int[] _ground = new int[Size * Size];
    private int _y0;

    /// <summary>Le sol d'origine laisse passer la lumière sur quelques blocs, puis c'est la nuit.</summary>
    public float Sky(int x, int y, int z) =>
        Math.Clamp(1 - (_ground[(z + 1) * Size + x + 1] - 3 - (_y0 + y)) / 10f, Dark, 1);

    public void SetGround(int x, int z, int height) => _ground[(z + 1) * Size + x + 1] = height;
    public int Base { set => _y0 = value; }

    public Block this[int x, int y, int z]
    {
        get => _blocks[((y + 1) * Size + z + 1) * Size + x + 1];
        set => _blocks[((y + 1) * Size + z + 1) * Size + x + 1] = value;
    }

    /// <summary>Null s'il n'y a rien à dessiner. Les huit chunks voisins doivent être chargés.</summary>
    public static SectionSnapshot? Capture(World world, ChunkPos pos, int section)
    {
        if (!world.TryGet(pos, out var center) || center.Section(section).IsEmpty) return null;
        var around = new Chunk[9];
        for (var dz = -1; dz <= 1; dz++)
        for (var dx = -1; dx <= 1; dx++)
            if (!world.TryGet(new ChunkPos(pos.X + dx, pos.Z + dz), out around[(dz + 1) * 3 + dx + 1]))
                return null;
        if (IsBuried(around, section)) return null;

        var snapshot = new SectionSnapshot { Light = LightField.Capture(around, section) };
        var y0 = section * 16;
        snapshot.Base = y0;
        for (var z = -1; z <= 16; z++)
        for (var x = -1; x <= 16; x++)
        {
            var chunk = around[((z >> 4) + 1) * 3 + (x >> 4) + 1];
            snapshot.SetGround(x, z, chunk.Ground(world.Generator)[(z & 15) * 16 + (x & 15)]);
        }
        for (var y = -1; y <= 16; y++)
        for (var z = -1; z <= 16; z++)
        for (var x = -1; x <= 16; x++)
        {
            var chunk = around[((z >> 4) + 1) * 3 + (x >> 4) + 1];
            snapshot[x, y, z] = chunk.Get(x & 15, y0 + y, z & 15);
        }
        return snapshot;
    }

    /// <summary>Section pleine entourée de sections pleines : aucune face visible.</summary>
    private static bool IsBuried(Chunk[] around, int section)
    {
        static bool Full(Section s) => s.IsUniform && Blocks.IsOpaque(s.UniformBlock);
        var c = around[4];
        return section > 0 && section < WorldConst.SectionCount - 1 &&
               Full(c.Section(section)) && Full(c.Section(section - 1)) && Full(c.Section(section + 1)) &&
               Full(around[1].Section(section)) && Full(around[3].Section(section)) &&
               Full(around[5].Section(section)) && Full(around[7].Section(section));
    }
}

public static partial class Mesher
{
    private readonly record struct Face(Vector3 Normal, Vector3 Origin, Vector3 U, Vector3 V, float Light);

    // Origin = coin haut gauche de la texture, U vers la droite, V vers le bas, vus de face.
    private static readonly Face[] Faces =
    [
        new(Vector3.UnitY, new(0, 1, 0), Vector3.UnitX, Vector3.UnitZ, 1.0f),
        new(-Vector3.UnitY, new(0, 0, 1), Vector3.UnitX, -Vector3.UnitZ, 0.55f),
        new(Vector3.UnitX, new(1, 1, 1), -Vector3.UnitZ, -Vector3.UnitY, 0.75f),
        new(-Vector3.UnitX, new(0, 1, 0), Vector3.UnitZ, -Vector3.UnitY, 0.75f),
        new(Vector3.UnitZ, new(0, 1, 1), Vector3.UnitX, -Vector3.UnitY, 0.85f),
        new(-Vector3.UnitZ, new(1, 1, 0), -Vector3.UnitX, -Vector3.UnitY, 0.85f),
    ];

    public static (MeshData Solid, MeshData Liquid) Build(SectionSnapshot s)
    {
        var solid = new MeshData();
        var liquid = new MeshData();
        for (var y = 0; y < 16; y++)
        for (var z = 0; z < 16; z++)
        for (var x = 0; x < 16; x++)
        {
            var block = s[x, y, z];
            if (block == Block.Air) continue;
            var info = Blocks.Get(block);
            var at = new Vector3(x, y, z);
            var own = (s.Light?.At(x, y, z) ?? 0) / (float)LightField.Max;
            if (Fluids.IsFlow(block))
            {
                Flow(Fluids.IsLava(block) ? solid : liquid, s, at, x, y, z, block, (int)info.Side);
                continue;
            }
            if (block == Block.PlanteMachoire)
            {
                solid.Plants.Add(at);
                continue;
            }
            if (info.Shape == Shape.Cross)
            {
                Cross(solid, at, (int)info.Side, block, x, y, z);
                Fill(solid, own, s.Sky(x, y, z));
                continue;
            }
            if (info.Shape == Shape.Door)
            {
                Door(solid, s, at, x, y, z, block, (int)info.Side);
                Fill(solid, own, s.Sky(x, y, z));
                continue;
            }
            if (info.Shape == Shape.Boxes && info.Shapes is not null)
            {
                foreach (var box in Blocks.BoxesAt(block, (dx, dz) => s[x + dx, y, z + dz]))
                    Piece(solid, at, box, info);
                Fill(solid, own, s.Sky(x, y, z));
                continue;
            }
            // Un cristal pris dans un mur reste un bloc plein ; dégagé, il se taille en pointes.
            if (block == Block.Cristal)
            {
                var open = 0;
                foreach (var (dx, dz) in (ReadOnlySpan<(int, int)>)[(1, 0), (-1, 0), (0, 1), (0, -1)])
                    if (!Blocks.IsOpaque(s[x + dx, y, z + dz])) open++;
                Box[] shape = open >= 3 ? Blocks.Crystal(s[x, y - 1, z], s[x, y + 1, z]) : [new(0, 0, 0, 1, 1, 1)];
                foreach (var box in shape)
                    Cuboid(solid, at + new Vector3(box.X0, box.Y0, box.Z0),
                        new Vector3(box.X1 - box.X0, box.Y1 - box.Y0, box.Z1 - box.Z0), (int)info.Side);
                Fill(solid, own, s.Sky(x, y, z));
                continue;
            }
            if (info.Shape == Shape.Boxes)
            {
                foreach (var box in Blocks.BoxesOf(block))
                    Cuboid(solid, at + new Vector3(box.X0, box.Y0, box.Z0),
                        new Vector3(box.X1 - box.X0, box.Y1 - box.Y0, box.Z1 - box.Z0), (int)info.Side);
                Fill(solid, own, s.Sky(x, y, z));
                continue;
            }
            for (var f = 0; f < 6; f++)
            {
                var face = Faces[f];
                var neighbor = s[x + (int)face.Normal.X, y + (int)face.Normal.Y, z + (int)face.Normal.Z];
                if (Blocks.IsOpaque(neighbor)) continue;
                // Entre deux eaux ou deux vitres, pas de paroi.
                if (!info.Opaque && neighbor == block) continue;
                // L'eau ne fait pas de paroi autour de ce qui vit dedans.
                if (block == Block.Eau && Blocks.IsWater(neighbor)) continue;
                var tile = (int)(f == 0 ? info.Top : f == 1 ? info.Bottom : info.SideTile(f));
                // Une marche d'un seul bloc dans un pré : le côté est tout en herbe, sinon les pentes douces sont
                // rayées de terre. Les talus plus hauts et les trous gardent leur terre.
                if (f >= 2 && IsSod(block) && IsSod(s[x + (int)face.Normal.X, y - 1, z + (int)face.Normal.Z])) tile = (int)info.Top;
                Quad(info.Shape == Shape.Liquid ? liquid : solid, s, at, x, y, z, face, tile,
                    occlude: info.Shape != Shape.Liquid);
            }
            if (IsFoliage(block)) Tuft(solid, s, at, x, y, z, (int)info.Side);
        }
        return (solid, liquid);
    }

    private static bool IsSod(Block block) => block is Block.Herbe or Block.Mousse or Block.HerbeBrume;

    public static bool IsFoliage(Block block) => block is Block.Feuillage or Block.FeuillageClair or Block.FeuillageDore
        or Block.FeuillageRose or Block.FeuillageVoute or Block.AiguillesPin;

    /// <summary>
    /// Au bord des couronnes, une case sur deux porte une touffe qui dépasse : la silhouette n'est plus
    /// un escalier de cubes. Les coordonnées de texture décalées de 2 disent au shader de la découper.
    /// </summary>
    private static void Tuft(MeshData m, SectionSnapshot s, Vector3 at, int x, int y, int z, int tile)
    {
        var h = Noise.Hash(977, x, y, z);
        if (h % 100 >= 55) return;
        Vector3? open = null;
        foreach (var face in Faces)
            if (s[x + (int)face.Normal.X, y + (int)face.Normal.Y, z + (int)face.Normal.Z] == Block.Air)
            {
                open = face.Normal;
                if ((h >> 8) % 3 != 0) break;
            }
        if (open is not { } side) return;
        var center = at + new Vector3(0.5f) + side * 0.3f;
        var sky = s.Sky(x + (int)side.X, y + (int)side.Y, z + (int)side.Z);
        var lamp = (s.Light?.At(x + (int)side.X, y + (int)side.Y, z + (int)side.Z) ?? 0) / (float)LightField.Max;
        var turn = (h >> 12) % 628 / 100f;
        var across = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * 0.85f;
        var other = new Vector3(-across.Z, 0, across.X);
        var tone = 0.92f + (h >> 24) % 5 * 0.05f;
        foreach (var (u, v) in new[] { (across, new Vector3(0, 0.8f, 0) + other * 0.45f), (other, new Vector3(0, 0.8f, 0) - across * 0.45f) })
        {
            var first = m.Positions.Count;
            for (var i = 0; i < 4; i++)
            {
                int cu = i is 1 or 2 ? 1 : 0, cv = i >= 2 ? 1 : 0;
                m.Positions.Add(center + u * (cu * 2 - 1) - v * (cv * 2 - 1));
                m.Normals.Add(Vector3.UnitY);
                m.Uvs.Add(new Vector2(cu + 2, cv));
                m.Layers.Add(tile);
                m.Shade.Add(tone * (cv == 0 ? 1.06f : 0.82f));
                m.Lamp.Add(lamp);
                m.Sky.Add(sky);
            }
            // Visible des deux côtés.
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2]) m.Indices.Add(first + i);
        }
    }

    /// <summary>
    /// Un liquide qui coule : la surface descend en pente. La hauteur d'un coin se calcule à partir des quatre
    /// cases qui le touchent, deux cases voisines se raccordent donc toujours.
    /// </summary>
    private static void Flow(MeshData m, SectionSnapshot s, Vector3 at, int x, int y, int z, Block block, int tile)
    {
        var lava = Fluids.IsLava(block);
        bool Same(Block b) => lava ? Fluids.IsLava(b) : Blocks.IsWater(b);
        Span<float> corner = stackalloc float[4];
        for (var cz = 0; cz < 2; cz++)
        for (var cx = 0; cx < 2; cx++)
        {
            float sum = 0;
            var count = 0;
            var full = false;
            for (var dz = cz - 1; dz <= cz; dz++)
            for (var dx = cx - 1; dx <= cx; dx++)
            {
                var b = s[x + dx, y, z + dz];
                if (Same(s[x + dx, y + 1, z + dz]) || Same(b) && Fluids.Level(b) == 0) full = true;
                else if (Same(b) || !Blocks.IsSolid(b))
                {
                    if (Same(b)) sum += Fluids.Height(b);
                    count++;
                }
            }
            corner[cz * 2 + cx] = full ? 1 : count == 0 ? Fluids.Height(block) : Math.Max(0.06f, sum / count);
        }

        for (var f = 0; f < 6; f++)
        {
            var face = Faces[f];
            int nx = x + (int)face.Normal.X, ny = y + (int)face.Normal.Y, nz = z + (int)face.Normal.Z;
            var neighbor = s[nx, ny, nz];
            if (Same(neighbor)) continue;
            // Sous un bloc plein, la surface abaissée se voit encore.
            if (f != 0 && Blocks.IsOpaque(neighbor)) continue;
            var first = m.Positions.Count;
            for (var i = 0; i < 4; i++)
            {
                int u = i is 1 or 2 ? 1 : 0, v = i >= 2 ? 1 : 0;
                var point = face.Origin + face.U * u + face.V * v;
                float tv = v;
                if (point.Y > 0.5f)
                {
                    point.Y = corner[(int)point.Z * 2 + (int)point.X];
                    if (f > 1) tv = 1 - point.Y;
                }
                m.Positions.Add(at + point);
                m.Normals.Add(face.Normal);
                m.Uvs.Add(new Vector2(u, tv));
                m.Layers.Add(tile);
                m.Shade.Add(face.Light);
            }
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3]) m.Indices.Add(first + i);
        }
        Fill(m, (s.Light?.At(x, y, z) ?? 0) / (float)LightField.Max, s.Sky(x, y, z));
    }

    private static void Fill(MeshData m, float lamp, float sky)
    {
        while (m.Sky.Count < m.Positions.Count) m.Sky.Add(sky);
        while (m.Lamp.Count < m.Positions.Count) m.Lamp.Add(lamp);
    }

    private static void Quad(MeshData m, SectionSnapshot s, Vector3 at, int x, int y, int z, Face face, int tile, bool occlude)
    {
        Span<float> shade = stackalloc float[4];
        var first = m.Positions.Count;
        for (var i = 0; i < 4; i++)
        {
            int u = i is 1 or 2 ? 1 : 0, v = i >= 2 ? 1 : 0;
            var corner = face.Origin + face.U * u + face.V * v;
            shade[i] = face.Light;
            if (occlude)
            {
                // Les blocs voisins qui touchent ce coin l'assombrissent.
                var su = face.U * (u * 2 - 1);
                var sv = face.V * (v * 2 - 1);
                var a = Opaque(s, x, y, z, face.Normal + su);
                var b = Opaque(s, x, y, z, face.Normal + sv);
                var c = Opaque(s, x, y, z, face.Normal + su + sv);
                var level = a && b ? 3 : (a ? 1 : 0) + (b ? 1 : 0) + (c ? 1 : 0);
                shade[i] *= 1f - level * 0.16f;
            }
            m.Positions.Add(at + corner);
            m.Normals.Add(face.Normal);
            m.Uvs.Add(new Vector2(u, v));
            m.Layers.Add(tile);
            m.Shade.Add(shade[i]);
            m.Lamp.Add(Lamp(s, x, y, z, face, u, v));
            m.Sky.Add(s.Sky(x + (int)face.Normal.X, y + (int)face.Normal.Y, z + (int)face.Normal.Z));
        }
        // La diagonale suit l'ombrage, pour éviter un effet de pli.
        ReadOnlySpan<int> order = shade[0] + shade[2] >= shade[1] + shade[3]
            ? [0, 1, 2, 0, 2, 3]
            : [1, 2, 3, 1, 3, 0];
        foreach (var i in order) m.Indices.Add(first + i);
    }

    /// <summary>Moyenne des cases libres qui touchent ce coin : la lumière se fond sans marches.</summary>
    private static float Lamp(SectionSnapshot s, int x, int y, int z, Face face, int u, int v)
    {
        if (s.Light is not { } light) return 0;
        var su = face.U * (u * 2 - 1);
        var sv = face.V * (v * 2 - 1);
        float sum = 0;
        var count = 0;
        ReadOnlySpan<Vector3> cells = [face.Normal, face.Normal + su, face.Normal + sv, face.Normal + su + sv];
        foreach (var c in cells)
        {
            int cx = x + (int)c.X, cy = y + (int)c.Y, cz = z + (int)c.Z;
            if (Blocks.IsOpaque(s[cx, cy, cz])) continue;
            sum += light.At(cx, cy, cz);
            count++;
        }
        return count == 0 ? 0 : sum / count / LightField.Max;
    }

    /// <summary>Un panneau mince, orienté selon le mur qui l'entoure ; ouvert, il pivote contre le côté.</summary>
    private static void Door(MeshData m, SectionSnapshot s, Vector3 at, int x, int y, int z, Block block, int tile)
    {
        var box = Blocks.DoorBox(block, Blocks.IsOpaque(s[x - 1, y, z]) || Blocks.IsOpaque(s[x + 1, y, z]));
        var low = new Vector3(box.X0, box.Y0, box.Z0);
        Cuboid(m, at + low, new Vector3(box.X1, box.Y1, box.Z1) - low, tile);
    }

    /// <summary>
    /// Un volume du catalogue : la texture n'est pas écrasée, chaque face montre la partie qui lui correspond.
    /// </summary>
    private static void Piece(MeshData m, Vector3 at, Box box, BlockInfo info)
    {
        var low = new Vector3(box.X0, box.Y0, box.Z0);
        var size = new Vector3(box.X1, box.Y1, box.Z1) - low;
        for (var f = 0; f < 6; f++)
        {
            var face = Faces[f];
            var tile = (int)(box.Tile > 0 && info.Extra is { } extra ? extra[box.Tile - 1] : f == 0 ? info.Top : f == 1 ? info.Bottom : info.Side);
            var first = m.Positions.Count;
            for (var i = 0; i < 4; i++)
            {
                int u = i is 1 or 2 ? 1 : 0, v = i >= 2 ? 1 : 0;
                var local = low + (face.Origin + face.U * u + face.V * v) * size;
                var from = local - face.Origin;
                m.Positions.Add(at + local);
                m.Normals.Add(face.Normal);
                m.Uvs.Add(new Vector2(Vector3.Dot(from, face.U), Vector3.Dot(from, face.V)));
                m.Layers.Add(tile);
                m.Shade.Add(face.Light);
            }
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3]) m.Indices.Add(first + i);
        }
    }

    private static void Cuboid(MeshData m, Vector3 origin, Vector3 size, int tile)
    {
        foreach (var face in Faces)
        {
            var first = m.Positions.Count;
            for (var i = 0; i < 4; i++)
            {
                int u = i is 1 or 2 ? 1 : 0, v = i >= 2 ? 1 : 0;
                var corner = face.Origin + face.U * u + face.V * v;
                m.Positions.Add(origin + corner * size);
                m.Normals.Add(face.Normal);
                m.Uvs.Add(new Vector2(u, v));
                m.Layers.Add(tile);
                m.Shade.Add(face.Light);
            }
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3]) m.Indices.Add(first + i);
        }
    }

    private static bool Opaque(SectionSnapshot s, int x, int y, int z, Vector3 o) =>
        Blocks.IsOpaque(s[x + (int)o.X, y + (int)o.Y, z + (int)o.Z]);

    /// <summary>Écarte un coin du centre de la case.</summary>
    private static Vector3 Spread(Vector3 corner, float wide) =>
        new(0.5f + (corner.X - 0.5f) * wide, corner.Y, 0.5f + (corner.Z - 0.5f) * wide);

    /// <summary>Deux plans croisés, pour les plantes.</summary>
    private static void Cross(MeshData m, Vector3 at, int tile, Block block, int x, int y, int z)
    {
        // Certaines plantes débordent largement de leur case ; toutes varient un peu de place et de taille.
        var (wide, tall) = block switch
        {
            Block.Corolle => (1.9f, 2.3f),
            Block.GrandeFeuille => (1.7f, 1.4f),
            Block.Fougere => (1.45f, 1.1f),
            Block.Anemone => (1.25f, 1.2f),
            Block.Clochette => (1.15f, 1.35f),
            Block.CorailRose or Block.CorailBleu or Block.CorailBraise => (1.35f, 1.2f),
            _ => (1f, 1f),
        };
        var kitPlant = Blocks.Get(block).Family is not null;
        var free = block is Block.Fougere or Block.FleurEtoile or Block.Anemone or Block.Clochette or
            Block.GrandeFeuille or Block.Corolle or Block.Mycene or Block.HerbeHaute || kitPlant || block is
            Block.HerbeMarine or Block.CorailRose or Block.CorailBleu or Block.CorailBraise;
        if (free)
        {
            var h = (x * 73 ^ y * 19 ^ z * 151) & 255;
            tall *= 0.8f + (h >> 4) % 5 * 0.1f;
            at += new Vector3((h % 5 - 2) * 0.07f, 0, (h / 5 % 5 - 2) * 0.07f);
        }
        ReadOnlySpan<(Vector3, Vector3)> diagonals =
        [
            (new(0.15f, 0, 0.15f), new(0.85f, 0, 0.85f)),
            (new(0.15f, 0, 0.85f), new(0.85f, 0, 0.15f)),
        ];
        foreach (var (a, b) in diagonals)
        {
            var first = m.Positions.Count;
            var (low, high) = (Spread(a, wide), Spread(b, wide));
            ReadOnlySpan<Vector3> corners = [low + Vector3.UnitY * tall, high + Vector3.UnitY * tall, high, low];
            ReadOnlySpan<Vector2> uvs = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
            for (var i = 0; i < 4; i++)
            {
                m.Positions.Add(at + corners[i]);
                m.Normals.Add(Vector3.UnitY);
                m.Uvs.Add(uvs[i]);
                m.Layers.Add(tile);
                m.Shade.Add(1);
            }
            // Les deux sens : la plante se voit des deux côtés.
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2]) m.Indices.Add(first + i);
        }
    }
}
