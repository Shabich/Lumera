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
    private Node3D? _item;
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
        _item = HeldModel.Build(item, _materials, _paint);
        // Au creux du poing.
        _item.Position = new Vector3(-0.01f, 0.012f, -0.047f);
        _holder.AddChild(_item);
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
                    HeldModel.Quad(st, p, p + du, p + du + dv, p + dv, new Color(color.R * tone, color.G * tone, color.B * tone));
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
