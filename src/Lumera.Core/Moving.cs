using System.Numerics;

namespace Lumera.Core;

/// <summary>Les pièces qui bougent : couvercle et corps du coffre, panneau d'une porte.</summary>
public static partial class Mesher
{
    public const float ChestHinge = 10 / 16f;

    /// <summary>Le coffre ouvert, sans son couvercle : la caisse, son fond sombre et ce qui y brille.</summary>
    public static MeshData ChestBody()
    {
        var m = new MeshData();
        var info = Blocks.Get(Block.Coffre);
        // La caisse est dessinée l'avant vers +Z ; le jeu la tourne ensuite comme le coffre posé.
        int side = (int)info.Side, front = (int)info.Front, wood = (int)Tile.Planches;
        const float In = 1 / 16f, Wall = 2 / 16f, Floor = 4 / 16f;
        // Quatre parois et un fond : on voit dedans.
        // Dehors, le décor du coffre ; dedans, du bois nu et sombre.
        var foot = m.Layers.Count;
        Volume(m, new(In, 0, In), new(1 - In, Floor, 1 - In), side, wood, side, 0.5f);
        for (var i = 0; i < 16; i++) m.Layers[foot + 2 * 4 + i] = (int)info.SideTile(2 + i / 4);
        Wallboard(m, new(In, Floor, In), new(1 - In, ChestHinge, In + Wall), 5, (int)info.SideTile(5), wood);
        Wallboard(m, new(In, Floor, 1 - In - Wall), new(1 - In, ChestHinge, 1 - In), 4, front, wood);
        Wallboard(m, new(In, Floor, In + Wall), new(In + Wall, ChestHinge, 1 - In - Wall), 3, (int)info.SideTile(3), wood);
        Wallboard(m, new(1 - In - Wall, Floor, In + Wall), new(1 - In, ChestHinge, 1 - In - Wall), 2, (int)info.SideTile(2), wood);
        var glint = (int)Blocks.Get(Block.Lanterne).Side;
        foreach (var (x, z, h) in ((float, float, float)[])[(5, 6, 2), (9, 8, 3), (7, 10, 1)])
            Volume(m, new(x / 16, Floor, z / 16), new((x + 2) / 16, Floor + h / 16, (z + 2) / 16), glint, glint, glint);
        return m;
    }

    /// <summary>Le couvercle, dans le repère de sa charnière : il part vers +Z et tourne autour de l'axe X.</summary>
    public static MeshData ChestLid()
    {
        var m = new MeshData();
        var info = Blocks.Get(Block.Coffre);
        const float In = 1 / 16f, High = 6 / 16f;
        // Dessous du couvercle : du bois nu, comme l'intérieur de la caisse.
        Volume(m, new(-0.5f + In, 0, 0), new(0.5f - In, High, 1 - 2 * In), (int)info.Side, (int)info.Top, (int)Tile.Planches,
            shift: new(0.5f, ChestHinge, In));
        // La face avant du couvercle porte le haut de la serrure.
        for (var i = 0; i < 16; i++) m.Layers[2 * 4 + i] = (int)info.SideTile(2 + i / 4);
        return m;
    }

    /// <summary>Des volumes du catalogue, placés par rapport à <paramref name="origin"/> (une charnière).</summary>
    public static MeshData Parts(Box[] boxes, BlockInfo info, Vector3 origin)
    {
        var m = new MeshData();
        foreach (var box in boxes) Piece(m, -origin, box, info);
        return m;
    }

    /// <summary>La hauteur (dans la case) où le couvercle du tonneau se sépare du fût.</summary>
    public const float BarrelHinge = 14 / 16f;

    /// <summary>Le fût ouvert, centré sur sa case : on voit le fond sombre à la place du couvercle.</summary>
    public static MeshData BarrelBody()
    {
        var info = Blocks.Get(Block.Tonneau);
        Box[] body = [.. info.Shapes!.Select(b => b with { Y1 = MathF.Min(b.Y1, BarrelHinge) })];
        return Parts(body, info with { Top = Tile.FeuBois }, new Vector3(0.5f, 0, 0.5f));
    }

    /// <summary>Le couvercle, dans le repère de sa charnière (au bord du côté -Z).</summary>
    public static MeshData BarrelLid()
    {
        var info = Blocks.Get(Block.Tonneau);
        Box[] lid = [.. info.Shapes!.Select(b => b with { Y0 = BarrelHinge })];
        return Parts(lid, info, new Vector3(0.5f, BarrelHinge, 1 / 16f));
    }

    /// <summary>Le panneau d'une porte, centré : large selon X si <paramref name="alongX"/>, sinon selon Z.</summary>
    public static MeshData DoorPanel(bool alongX)
    {
        var m = new MeshData();
        var tile = (int)Blocks.Get(Block.PorteFermee).Side;
        var half = alongX ? new Vector3(0.5f, 0, 0.06f) : new Vector3(0.06f, 0, 0.5f);
        Cuboid(m, -half, new Vector3(half.X * 2, 1, half.Z * 2), tile);
        return m;
    }

    /// <summary>Où se trouve le panneau (centre, dans la case) selon le mur et selon qu'il est ouvert.</summary>
    public static Vector2 DoorCenter(bool wallAlongX, bool open) =>
        !open ? new(0.5f, 0.5f) : wallAlongX ? new(0.08f, 0.5f) : new(0.5f, 0.08f);

    /// <summary>Un pavé dont la texture n'est pas écrasée : chaque face montre la partie qui lui correspond.</summary>
    private static void Volume(MeshData m, Vector3 low, Vector3 high, int side, int top, int bottom, float topShade = 1, Vector3 shift = default)
    {
        var size = high - low;
        for (var f = 0; f < 6; f++)
        {
            var face = Faces[f];
            var first = m.Positions.Count;
            for (var i = 0; i < 4; i++)
            {
                int u = i is 1 or 2 ? 1 : 0, v = i >= 2 ? 1 : 0;
                var local = low + (face.Origin + face.U * u + face.V * v) * size;
                // « shift » replace la pièce dans sa case : sa texture tombe comme sur le bloc fermé.
                var from = local + shift - face.Origin;
                m.Positions.Add(local);
                m.Normals.Add(face.Normal);
                m.Uvs.Add(new Vector2(Vector3.Dot(from, face.U), Vector3.Dot(from, face.V)));
                m.Layers.Add(f == 0 ? top : f == 1 ? bottom : side);
                m.Shade.Add(face.Light * (f == 0 ? topShade : 1));
            }
            foreach (var i in (ReadOnlySpan<int>)[0, 1, 2, 0, 2, 3]) m.Indices.Add(first + i);
        }
    }

    /// <summary>Une paroi dont seule la face <paramref name="outer"/> porte le décor.</summary>
    private static void Wallboard(MeshData m, Vector3 low, Vector3 high, int outer, int outside, int inside)
    {
        var first = m.Layers.Count;
        Volume(m, low, high, inside, inside, inside);
        for (var i = 0; i < 4; i++)
        {
            m.Layers[first + outer * 4 + i] = outside;
        }
        for (var f = 2; f < 6; f++)
            if (f != outer)
                for (var i = 0; i < 4; i++) m.Shade[first + f * 4 + i] *= 0.6f;
    }

    /// <summary>La lumière d'une pièce mobile : celle de la case où elle se trouve.</summary>
    public static void Lit(MeshData m, float lamp, float sky) => Fill(m, lamp, sky);
}
