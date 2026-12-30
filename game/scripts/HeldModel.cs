using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Un objet tel qu'on le tient, le même dans sa propre main et dans celle des amis. L'origine est
/// le point de saisie : le bas du manche d'un outil, le pied d'une plante, le dessous d'un bloc.
/// </summary>
public static class HeldModel
{
    private enum Grip { Block, Panel, Tool, Plant, Thing, Can, Bow, Shield }

    private static readonly System.Collections.Generic.Dictionary<(int, Material), (Mesh Mesh, Grip Grip, float Size, Vector3 Anchor, Vector3 Middle)> Known = [];

    private static readonly int[] Tools =
    [
        Items.Baton, Items.PiocheBois, Items.PiochePierre, Items.PiocheLunargent, Items.HacheBois, Items.HachePierre,
        Items.Houe, Items.Filet, Items.Flute, Items.Grappin, Items.EpeeBois, Items.EpeePierre, Items.EpeeLunargent,
        Items.PelleBois, Items.PellePierre, Items.PelleLunargent, Items.CanneAPeche, (int)Block.Torche,
        Arms.Harpon, Arms.Dague, Arms.Masse, Arms.Fouet, Arms.Faux, Arms.BatonEclats, Arms.Sarbacane, Arms.Fleche, Arms.Dard,
    ];

    /// <summary>Les grandes armes paraissent plus longues en main, la dague plus courte.</summary>
    private static float Length(int item) => item switch { Arms.Harpon => 1.4f, Arms.Faux => 1.2f, Arms.Masse => 1.15f, Arms.Dague => 0.72f, _ => 1 };

    /// <summary>Dans sa propre main : la taille et le décalage qui gardent chaque arme entière à l'écran.</summary>
    private static (float Scale, Vector3 Shift) Own(int item) => item switch
    {
        // Les pièces portées, plus larges qu'un dessin, sont ramenées hors de la minicarte.
        _ when ItemIcons.Has(item) => (1, new Vector3(-0.08f, 0, 0)),
        Arms.Arc => (1, new Vector3(-0.1f, 0.06f, 0)),
        Arms.Harpon => (0.95f, new Vector3(-0.04f, -0.09f, 0)),
        Arms.Faux => (0.92f, new Vector3(-0.07f, -0.06f, 0)),
        Arms.Masse => (0.9f, new Vector3(-0.02f, -0.05f, 0)),
        Arms.Dague => (0.72f, Vector3.Zero),
        Arms.Pavois => (0.95f, new Vector3(-0.14f, 0.13f, 0)),
        Arms.Sarbacane or Arms.BatonEclats or Arms.Fouet => (0.9f, new Vector3(-0.03f, -0.04f, 0)),
        _ => (1, Vector3.Zero),
    };

    /// <summary>L'arc debout, ventre vers <paramref name="belly"/> (l'icône a son bois en diagonale).</summary>
    private static Basis Stand(Vector3 along, Vector3 belly)
    {
        const float H = 0.70710678f;
        var icon = new Basis(new Vector3(H, H, 0), new Vector3(-H, H, 0), Vector3.Back);
        return new Basis(along, belly, along.Cross(belly)) * icon.Transposed();
    }

    /// <param name="others">Vrai pour la main d'un autre joueur, à l'échelle de son personnage.</param>
    public static Node3D Build(int item, BlockMaterials materials, StandardMaterial3D paint, bool others = false)
    {
        if (!Known.TryGetValue((item, paint), out var model)) Known[(item, paint)] = model = Make(item, materials, paint);
        var root = new Node3D();
        var part = new MeshInstance3D { Mesh = model.Mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        var (mesh, grip, size, anchor, middle) = model;

        static Basis Turn(Vector3 axis, float degrees) => new(axis, Mathf.DegToRad(degrees));
        if (!others)
        {
            // Sa propre main : l'objet est centré, posé comme dans les jeux de blocs (Hands le place à droite).
            var (turned, moved, scale) = grip switch
            {
                // La main est au bord bas de l'écran : on remonte ce qui n'a pas de manche, pour le voir entier.
                Grip.Block => (Turn(Vector3.Up, 45), new Vector3(0, 0.14f, 0), 0.36f * size / 0.105f),
                Grip.Panel => (Turn(Vector3.Up, -34), new Vector3(0, 0.17f, 0), 0.34f * size / 0.105f),
                Grip.Can => (Turn(Vector3.Up, 148), new Vector3(-0.04f, 0.17f, 0), 0.34f),
                // Les objets plats restent petits, dans le coin : ils ne doivent pas cacher le paysage.
                Grip.Thing or Grip.Plant => (Turn(Vector3.Up, -32) * Turn(Vector3.Back, 8), new Vector3(-0.02f, 0.17f, 0), 0.32f),
                Grip.Bow => (Stand(Vector3.Up, new Vector3(-0.8f, 0, -0.6f)), new Vector3(0, 0.07f, 0), 0.6f),
                Grip.Shield => (Turn(Vector3.Up, -18), new Vector3(0.03f, -0.02f, 0), 0.56f),
                // Ramené un peu vers l'intérieur, pour que la lame reste entière à l'écran.
                _ => (Turn(Vector3.Up, -90) * Turn(Vector3.Back, 25), new Vector3(-0.8f, 4.8f, 1.13f) / 16, 0.62f),
            };
            var own = Own(item);
            part.Transform = new Transform3D(turned.Scaled(Vector3.One * scale * own.Scale), moved + own.Shift) * new Transform3D(Basis.Identity, -middle);
        }
        else
        {
            // La main d'un ami : saisi par le bas, à l'échelle de son personnage.
            var (turned, moved) = grip switch
            {
                Grip.Block or Grip.Panel => (Basis.Identity, new Vector3(0, -0.01f, -0.04f)),
                Grip.Tool => (Turn(Vector3.Right, -90) * Turn(Vector3.Up, -90) * Turn(Vector3.Back, 45), Vector3.Zero),
                Grip.Can => (Turn(Vector3.Up, 80), new Vector3(0, -0.01f, -0.04f)),
                // Bras baissé, l'arc est couché vers l'avant ; bras tendu, il se dresse.
                Grip.Bow => (Stand(Vector3.Forward, Vector3.Down), Vector3.Zero),
                // Le pavois face au monde, devant le poing.
                Grip.Shield => (Turn(Vector3.Up, 180), new Vector3(0, 0.01f, -0.025f)),
                _ => (Turn(Vector3.Right, -28) * Turn(Vector3.Up, -90), new Vector3(0, 0.012f, 0)),
            };
            part.Transform = new Transform3D(turned.Scaled(Vector3.One * size * 3.1f * Length(item)), moved * 3.1f) * new Transform3D(Basis.Identity, -anchor);
        }
        root.AddChild(part);
        return root;
    }

    /// <summary>
    /// L'objet posé au sol, en petit. Le premier enfant porte le modèle, centré : le jeu le fait flotter.
    /// Une pile en montre deux.
    /// </summary>
    public static Node3D Lying(int item, BlockMaterials materials, StandardMaterial3D paint, bool many)
    {
        if (!Known.TryGetValue((item, paint), out var model)) Known[(item, paint)] = model = Make(item, materials, paint);
        var bounds = model.Mesh.GetAabb();
        var block = model.Grip is Grip.Block or Grip.Panel;
        var scale = (block ? 0.26f : 0.4f) / Math.Max(0.05f, Math.Max(bounds.Size.X, Math.Max(bounds.Size.Y, bounds.Size.Z)));
        var root = new Node3D();
        var holder = new Node3D();
        root.AddChild(holder);
        for (var i = 0; i < (many ? 2 : 1); i++)
            holder.AddChild(new MeshInstance3D
            {
                Mesh = model.Mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * scale), new Vector3(1, 0.7f, -1) * 0.07f * i) *
                    new Transform3D(Basis.Identity, -bounds.GetCenter()),
            });
        return root;
    }

    private static (Mesh, Grip, float, Vector3, Vector3) Make(int item, BlockMaterials materials, StandardMaterial3D paint)
    {
        // La torche se tient comme un outil, à partir de son dessin : son volume serait trop fin.
        if (Items.AsBlock(item) is { } block && block != Block.Torche && Blocks.Get(block).Shape is not (Shape.Cross or Shape.None or Shape.Liquid))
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
                // Une plaque (cadre, tableau, panneau, volets…) : à montrer de face, pas par la tranche.
                var flat = size.Z < 0.25f && size.X > 0.4f;
                return (WorldView.ToMesh(data, materials.Solid), flat ? Grip.Panel : Grip.Block,
                    0.105f / Math.Max(0.6f, Math.Max(size.X, Math.Max(size.Y, size.Z))), anchor,
                    new Vector3(anchor.X, (low.Y + high.Y) / 2, anchor.Z));
            }
        }
        // Une pièce d'armure ou une parure : on tient la pièce elle-même, comme sur son icône.
        if (ItemIcons.Has(item))
        {
            var (worn, foot) = Piece(item, paint);
            return (worn, Grip.Thing, 0.14f, foot, Vector3.Zero);
        }
        if (item == Items.Arrosoir) return (Can(paint), Grip.Can, 0.14f, new Vector3(0.45f, 0.08f, 0.5f), new Vector3(0.5f, 0.4f, 0.5f));
        var tile = Items.Get(item).Icon;
        var grip = item == Arms.Arc ? Grip.Bow : item == Arms.Pavois ? Grip.Shield : Tools.Contains(item) ? Grip.Tool
            : Items.AsBlock(item) is { } plant && Blocks.Get(plant).Shape == Shape.Cross ? Grip.Plant
            : Grip.Thing;
        var (mesh, held) = Sprite(Textures.Draw(tile).Color, grip == Grip.Tool, paint, item == Arms.Harpon ? 8 : item == Arms.Dague ? 2 : 3);
        // L'arc et le pavois se tiennent par le milieu.
        if (grip is Grip.Bow or Grip.Shield) held = Vector3.Zero;
        return (mesh, grip, grip switch { Grip.Tool => 0.23f, Grip.Bow => 0.23f, Grip.Shield => 0.22f, Grip.Plant => 0.19f, _ => 0.14f }, held, Vector3.Zero);
    }

    /// <summary>La pièce en volume, ramenée à la taille d'un objet tenu, sa face tournée vers +Z. Renvoie aussi son pied.</summary>
    private static (Mesh, Vector3) Piece(int item, StandardMaterial3D paint)
    {
        var tris = Creatures.Piece(item);
        var low = new System.Numerics.Vector3(float.MaxValue);
        var high = new System.Numerics.Vector3(float.MinValue);
        foreach (var t in tris)
            foreach (var p in (System.Numerics.Vector3[])[t.A, t.B, t.C])
                (low, high) = (System.Numerics.Vector3.Min(low, p), System.Numerics.Vector3.Max(high, p));
        var size = high - low;
        var scale = 0.66f / Math.Max(size.X, Math.Max(size.Y, size.Z));
        var centre = (low + high) / 2;
        // Tournée comme sur son icône : le côté qu'on y regarde vient vers +Z.
        var yaw = ItemIcons.View(item).Yaw * Mathf.Pi / 180;
        var right = new System.Numerics.Vector3(-MathF.Cos(yaw), 0, -MathF.Sin(yaw));
        var front = new System.Numerics.Vector3(MathF.Sin(yaw), 0, -MathF.Cos(yaw));
        Vector3 Place(System.Numerics.Vector3 p) => new Vector3(System.Numerics.Vector3.Dot(p - centre, right),
            p.Y - centre.Y, System.Numerics.Vector3.Dot(p - centre, front)) * scale;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var eye = System.Numerics.Vector3.Normalize(front + System.Numerics.Vector3.UnitY * 0.4f);
        foreach (var t in tris)
        {
            var rgb = ItemIcons.Shaded(t, eye);
            // La peinture de la main attend des couleurs linéaires : sans conversion, la pièce pâlirait.
            var color = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f).SrgbToLinear();
            Vector3 a = Place(t.A), b = Place(t.B), c = Place(t.C);
            // Dessiné des deux côtés : on voit l'intérieur d'un gilet ouvert.
            foreach (var p in (Vector3[])[a, b, c, a, c, b])
            {
                st.SetColor(color);
                st.AddVertex(p);
            }
        }
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, paint);
        return (mesh, new Vector3(0, -size.Y * scale / 2, 0));
    }

    /// <summary>L'icône devient un objet : chaque pixel est un petit cube. Renvoie aussi où le saisir.</summary>
    public static (Mesh, Vector3) Sprite(Image32 image, bool tool, StandardMaterial3D paint, int grasp = 3)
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
            (px, py) = (px + grasp, py - grasp);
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
