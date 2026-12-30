using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Un objet tel qu'on le tient, le même dans sa propre main et dans celle des amis. L'origine est
/// le point de saisie : le bas du manche d'un outil, le pied d'une plante, le dessous d'un bloc.
/// </summary>
public static class HeldModel
{
    private enum Grip { Block, Tool, Plant, Thing, Can }

    private static readonly System.Collections.Generic.Dictionary<(int, Material), (Mesh Mesh, Grip Grip, float Size, Vector3 Anchor)> Known = [];

    private static readonly int[] Tools =
    [
        Items.Baton, Items.PiocheBois, Items.PiochePierre, Items.PiocheLunargent, Items.HacheBois, Items.HachePierre,
        Items.Houe, Items.Filet, Items.Flute, Items.Grappin, Items.EpeeBois, Items.EpeePierre, Items.EpeeLunargent,
    ];

    /// <param name="others">Vrai pour la main d'un autre joueur, à l'échelle de son personnage.</param>
    public static Node3D Build(int item, BlockMaterials materials, StandardMaterial3D paint, bool others = false)
    {
        if (!Known.TryGetValue((item, paint), out var model)) Known[(item, paint)] = model = Make(item, materials, paint);
        var root = new Node3D();
        var part = new MeshInstance3D { Mesh = model.Mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        var (mesh, grip, size, anchor) = model;

        static Basis Turn(Vector3 axis, float degrees) => new(axis, Mathf.DegToRad(degrees));
        Basis basis;
        Vector3 offset;
        switch (grip)
        {
            case Grip.Block:
                // Le bloc se pose sur le poing, deux faces visibles.
                basis = Turn(Vector3.Up, others ? 0 : 45);
                offset = others ? new(0, -0.01f, -0.04f) : new(-0.022f, 0.022f, -0.016f);
                break;
            case Grip.Tool:
                // Le manche est à angle droit avec le bras, le fer dans le prolongement.
                basis = others
                    ? Turn(Vector3.Right, -90) * Turn(Vector3.Up, -90) * Turn(Vector3.Back, 45)
                    : AcrossArm();
                offset = new(0, 0, 0);
                break;
            case Grip.Can:
                // Posé sur le poing, le bec vers l'avant.
                basis = Turn(Vector3.Up, others ? 80 : 148);
                offset = others ? new(0, -0.01f, -0.04f) : new(-0.02f, 0.022f, -0.02f);
                break;
            default:
                basis = Turn(Vector3.Right, others ? -28 : -8) * Turn(Vector3.Up, others ? -90 : -32);
                offset = new(0, 0.012f, 0);
                break;
        }
        var scale = size * (others ? 3.1f : 1);
        part.Transform = new Transform3D(basis.Scaled(Vector3.One * scale), offset * (others ? 3.1f : 1)) * new Transform3D(Basis.Identity, -anchor);
        root.AddChild(part);
        return root;
    }

    /// <summary>Pour sa propre main : la diagonale de l'icône (le manche) croise l'avant-bras à angle droit.</summary>
    private static Basis AcrossArm()
    {
        var arm = Basis.FromEuler(new Vector3(Mathf.DegToRad(Hands.ArmUp), Mathf.DegToRad(Hands.ArmSide), 0)) * Vector3.Forward;
        // Vers le haut, à angle droit avec le bras.
        var handle = (Vector3.Up - arm * arm.Y).Normalized().Rotated(arm, Mathf.DegToRad(8));
        var flat = handle.Cross(arm).Normalized();
        if (flat.X > 0) flat = -flat;
        var drawn = new Basis(new Vector3(1, -1, 0).Normalized(), new Vector3(1, 1, 0).Normalized(), Vector3.Back);
        return new Basis(handle.Cross(flat), handle, flat) * drawn.Transposed();
    }

    private static (Mesh, Grip, float, Vector3) Make(int item, BlockMaterials materials, StandardMaterial3D paint)
    {
        if (Items.AsBlock(item) is { } block && Blocks.Get(block).Shape is not (Shape.Cross or Shape.None or Shape.Liquid))
        {
            var alone = new SectionSnapshot();
            alone[0, 0, 0] = block;
            var (data, _) = Mesher.Build(alone);
            if (!data.IsEmpty)
            {
                var low = data.Positions.Aggregate(System.Numerics.Vector3.Min);
                var high = data.Positions.Aggregate(System.Numerics.Vector3.Max);
                var size = high - low;
                // Le pied du volume au point de saisie ; les petites formes ne sont pas grossies à l'excès.
                var anchor = new Vector3((low.X + high.X) / 2, low.Y, (low.Z + high.Z) / 2);
                return (WorldView.ToMesh(data, materials.Solid), Grip.Block,
                    0.105f / Math.Max(0.6f, Math.Max(size.X, Math.Max(size.Y, size.Z))), anchor);
            }
        }
        if (item == Items.Arrosoir) return (Can(paint), Grip.Can, 0.14f, new Vector3(0.45f, 0.08f, 0.5f));
        var tile = Items.Get(item).Icon;
        var grip = Tools.Contains(item) ? Grip.Tool
            : Items.AsBlock(item) is { } plant && Blocks.Get(plant).Shape == Shape.Cross ? Grip.Plant
            : Grip.Thing;
        var (mesh, held) = Sprite(Textures.Draw(tile).Color, grip == Grip.Tool, paint);
        return (mesh, grip, grip switch { Grip.Tool => 0.23f, Grip.Plant => 0.19f, _ => 0.14f }, held);
    }

    /// <summary>L'icône devient un objet : chaque pixel est un petit cube. Renvoie aussi où le saisir.</summary>
    private static (Mesh, Vector3) Sprite(Image32 image, bool tool, StandardMaterial3D paint)
    {
        const int Size = Image32.Size;
        bool Full(int x, int y) => x is >= 0 and < Size && y is >= 0 and < Size && image.Rgba[(y * Size + x) * 4 + 3] >= 128;
        const float P = 1f / Size, Half = P;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var full = new System.Collections.Generic.List<(int X, int Y)>();
        for (var y = 0; y < Size; y++)
        for (var x = 0; x < Size; x++)
        {
            if (!Full(x, y)) continue;
            full.Add((x, y));
            var i = (y * Size + x) * 4;
            var color = new Color(image.Rgba[i] / 255f, image.Rgba[i + 1] / 255f, image.Rgba[i + 2] / 255f);
            float x0 = x * P - 0.5f, x1 = x0 + P, y1 = 0.5f - y * P, y0 = y1 - P;
            Quad(st, new(x0, y0, Half), new(x1, y0, Half), new(x1, y1, Half), new(x0, y1, Half), color);
            Quad(st, new(x1, y0, -Half), new(x0, y0, -Half), new(x0, y1, -Half), new(x1, y1, -Half), color.Darkened(0.12f));
            if (!Full(x - 1, y)) Quad(st, new(x0, y0, -Half), new(x0, y0, Half), new(x0, y1, Half), new(x0, y1, -Half), color.Darkened(0.3f));
            if (!Full(x + 1, y)) Quad(st, new(x1, y0, Half), new(x1, y0, -Half), new(x1, y1, -Half), new(x1, y1, Half), color.Darkened(0.3f));
            if (!Full(x, y - 1)) Quad(st, new(x0, y1, Half), new(x1, y1, Half), new(x1, y1, -Half), new(x0, y1, -Half), color.Lightened(0.15f));
            if (!Full(x, y + 1)) Quad(st, new(x0, y0, -Half), new(x1, y0, -Half), new(x1, y0, Half), new(x0, y0, Half), color.Darkened(0.4f));
        }
        var mesh = st.Commit() ?? new ArrayMesh();
        if (mesh.GetSurfaceCount() > 0) mesh.SurfaceSetMaterial(0, paint);
        if (full.Count == 0) return (mesh, Vector3.Zero);

        int px, py;
        if (tool)
        {
            // Le bas du manche est le coin en bas à gauche ; la main le tient un peu plus haut.
            (px, py) = full.MaxBy(p => p.Y - p.X);
            (px, py) = (px + 3, py - 3);
        }
        else
        {
            py = full.Max(p => p.Y) - 1;
            px = (int)Math.Round((full.Min(p => p.X) + full.Max(p => p.X)) / 2.0);
        }
        return (mesh, new Vector3((px + 0.5f) * P - 0.5f, 0.5f - (py + 0.5f) * P, 0));
    }

    private static Mesh Can(StandardMaterial3D paint)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (rgb, x0, y0, z0, x1, y1, z1) in Items.WateringCan)
        {
            var c = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
            Quad(st, new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1), c);
            Quad(st, new(x1, y0, z0), new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), c.Darkened(0.12f));
            Quad(st, new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0), c.Darkened(0.25f));
            Quad(st, new(x1, y0, z1), new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), c.Darkened(0.25f));
            Quad(st, new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0), new(x0, y1, z0), c.Lightened(0.15f));
            Quad(st, new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1), c.Darkened(0.4f));
        }
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, paint);
        return mesh;
    }

    /// <summary>Godot dessine la face avant dans le sens des aiguilles d'une montre.</summary>
    public static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        foreach (var p in (Vector3[])[a, d, c, a, c, b])
        {
            st.SetColor(color);
            st.AddVertex(p);
        }
    }
}
