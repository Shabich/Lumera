using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le bras du joueur et ce qu'il tient, vus à la première personne.</summary>
public sealed partial class Hands : Node3D
{
    private readonly BlockMaterials _materials;
    private readonly StandardMaterial3D _paint = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
    };
    private readonly Node3D _arm = new(), _holder = new();
    private readonly System.Collections.Generic.Dictionary<int, Mesh> _held = [];
    private MeshInstance3D? _item;
    private int _shown = -1;
    private double _swing = 1, _raise = 1, _walk, _eat = 1;
    private float _pace;

    public Hands(BlockMaterials materials)
    {
        _materials = materials;
        AddChild(_arm);
        _arm.AddChild(Arm());
        _arm.AddChild(_holder);
        _arm.Scale = Vector3.One * 0.88f;
    }

    /// <summary>Un coup : casser, poser, utiliser. Rien ne recommence tant que le précédent n'est pas fini à moitié.</summary>
    public void Swing()
    {
        if (_swing > 0.55) _swing = 0;
    }

    public void Eat() => _eat = 0;

    public void Update(double delta, int item, float speed, Color light)
    {
        // Changer d'objet : la main descend, puis remonte avec le nouveau.
        if (item != _shown)
        {
            _raise = Math.Max(0, _raise - delta * 9);
            if (_raise <= 0 || _shown < 0) Hold(item);
        }
        else _raise = Math.Min(1, _raise + delta * 7);
        _swing = Math.Min(1, _swing + delta * 3.6);
        _eat = Math.Min(1, _eat + delta * 1.8);
        _pace = Mathf.MoveToward(_pace, Math.Clamp(speed / 4.3f, 0, 1.4f), (float)delta * 6);
        _walk += delta * 9 * _pace;
        _paint.AlbedoColor = light;

        var hit = Mathf.Sin((float)_swing * Mathf.Pi);
        var sweep = Mathf.Sin(Mathf.Sqrt((float)_swing) * Mathf.Pi);
        var bob = new Vector3(Mathf.Cos((float)_walk) * 0.009f, -Mathf.Abs(Mathf.Sin((float)_walk)) * 0.011f, 0) * _pace;
        var place = new Vector3(0.23f, -0.19f - (1 - (float)_raise) * 0.22f, -0.32f) + bob;
        place += new Vector3(-0.11f * sweep, 0.05f * sweep, -0.06f * hit);
        var turn = new Vector3(-0.9f * sweep, 0.35f * hit, 0.25f * sweep);
        if (_eat < 1)
        {
            // Vers la bouche, en tremblant un peu.
            var near = Mathf.Sin((float)_eat * Mathf.Pi);
            place = place.Lerp(new Vector3(0.02f, -0.1f + Mathf.Sin((float)_eat * 40) * 0.008f, -0.24f), near);
        }
        _arm.Position = place;
        _arm.Rotation = turn;
    }

    private void Hold(int item)
    {
        _shown = item;
        _item?.QueueFree();
        _item = null;
        if (item <= 0) return;
        var block = Items.AsBlock(item);
        var solid = block is { } b && Blocks.Get(b).Shape is not (Shape.Cross or Shape.None or Shape.Liquid);
        if (!_held.TryGetValue(item, out var mesh))
            _held[item] = mesh = solid ? BlockMesh(block!.Value) : Sprite(Items.Get(item).Icon, item);
        _item = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        if (solid)
        {
            _item.Scale = Vector3.One * 0.11f;
            _item.RotationDegrees = new Vector3(8, 42, 0);
            _item.Position = new Vector3(-0.035f, 0.045f, -0.11f);
        }
        else
        {
            // Outils et plantes : une silhouette épaisse, tenue en biais dans le poing.
            _item.Scale = Vector3.One * 0.19f;
            _item.RotationDegrees = new Vector3(0, -68, 12);
            _item.Position = new Vector3(-0.03f, 0.075f, -0.12f);
        }
        _holder.AddChild(_item);
    }

    /// <summary>Le bloc en petit, avec ses vraies textures et sa vraie forme.</summary>
    private Mesh BlockMesh(Block block)
    {
        var alone = new SectionSnapshot();
        alone[0, 0, 0] = block;
        var (data, _) = Mesher.Build(alone);
        if (data.IsEmpty) return new ArrayMesh();
        for (var i = 0; i < data.Positions.Count; i++) data.Positions[i] -= new System.Numerics.Vector3(0.5f);
        return WorldView.ToMesh(data, _materials.Solid);
    }

    /// <summary>L'icône devient un objet : chaque pixel est un petit cube.</summary>
    private Mesh Sprite(Tile tile, int item)
    {
        var image = item >= Kit.FirstId ? Kit.Icon((Block)item) : Textures.Draw(tile).Color;
        const int Size = Image32.Size;
        bool Full(int x, int y) => x is >= 0 and < Size && y is >= 0 and < Size && image.Rgba[(y * Size + x) * 4 + 3] >= 128;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const float P = 1f / Size, Half = 1f / Size;
        for (var y = 0; y < Size; y++)
        for (var x = 0; x < Size; x++)
        {
            if (!Full(x, y)) continue;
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
        if (mesh.GetSurfaceCount() > 0) mesh.SurfaceSetMaterial(0, _paint);
        return mesh;
    }

    /// <summary>Godot dessine la face avant dans le sens des aiguilles d'une montre.</summary>
    private static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        foreach (var p in (Vector3[])[a, d, c, a, c, b])
        {
            st.SetColor(color);
            st.AddVertex(p);
        }
    }

    /// <summary>Un avant-bras cubique : la peau, la manche des veilleurs et son bracelet de lueur.</summary>
    private MeshInstance3D Arm()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var random = new Random(7);
        void Part(Vector3 size, float back, Color color)
        {
            var half = size / 2;
            var centre = new Vector3(0, 0, back);
            // Chaque face est découpée en « pixels » aux teintes voisines.
            void Face(Vector3 normal, Vector3 u, Vector3 v, float shade)
            {
                var origin = centre + normal * (normal.Abs() * half).Length() - u * (u.Abs() * half).Length() - v * (v.Abs() * half).Length();
                int nu = Math.Max(1, Mathf.RoundToInt((u.Abs() * size).Length() / 0.0165f));
                int nv = Math.Max(1, Mathf.RoundToInt((v.Abs() * size).Length() / 0.0165f));
                var du = u * (u.Abs() * size).Length() / nu;
                var dv = v * (v.Abs() * size).Length() / nv;
                for (var j = 0; j < nv; j++)
                for (var i = 0; i < nu; i++)
                {
                    var p = origin + du * i + dv * j;
                    var tone = shade * (0.94f + random.Next(4) * 0.035f);
                    Quad(st, p, p + du, p + du + dv, p + dv, new Color(color.R * tone, color.G * tone, color.B * tone));
                }
            }
            Face(Vector3.Back, Vector3.Right, Vector3.Up, 0.9f);
            Face(Vector3.Forward, Vector3.Left, Vector3.Up, 0.8f);
            Face(Vector3.Left, Vector3.Back, Vector3.Up, 0.82f);
            Face(Vector3.Right, Vector3.Forward, Vector3.Up, 0.7f);
            Face(Vector3.Up, Vector3.Right, Vector3.Forward, 1.08f);
            Face(Vector3.Down, Vector3.Right, Vector3.Back, 0.6f);
        }
        Part(new Vector3(0.066f, 0.066f, 0.1f), -0.05f, new Color("e3a57c"));   // la main
        Part(new Vector3(0.072f, 0.072f, 0.022f), 0.008f, new Color("5ff5dc")); // le bracelet
        Part(new Vector3(0.082f, 0.082f, 0.22f), 0.128f, new Color("2f4a63"));  // la manche
        var mesh = st.Commit();
        mesh.SurfaceSetMaterial(0, _paint);
        // L'avant-bras part du coin de l'écran et pointe vers le centre.
        return new MeshInstance3D
        {
            Mesh = mesh, RotationDegrees = new Vector3(14, 12, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }
}
