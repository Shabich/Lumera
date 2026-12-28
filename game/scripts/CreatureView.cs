using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Affiche un modèle en pavés et joue ses animations (décrites dans Lumera.Core).</summary>
public sealed partial class CreatureView : Node3D
{
    private readonly CreatureModel _model;
    private readonly Node3D _body = new();
    private readonly Dictionary<Limb, Node3D> _limbs = [];
    private double _time;

    public Species Species => _model.Species;

    public CreatureView(Species species, string? name = null, int id = 0)
    {
        _model = Creatures.Get(species);
        // Chacun démarre à un moment différent de son animation.
        _time = id * 1.37;
        AddChild(_body);
        foreach (var (limb, pivot) in _model.Pivots)
        {
            var node = new Node3D { Position = Vec(pivot) };
            _limbs[limb] = node;
            _body.AddChild(node);
        }
        // Les veilleurs portent chacun une couleur du réseau de Lumera.
        int[] threads = [0x38E8D0, 0x9B6CFF, 0x4AA8FF];
        var thread = species == Species.Veilleur ? id % threads.Length : -1;
        foreach (var (limb, node) in _limbs)
        foreach (var glow in (bool[])[false, true])
            if (Mesh(species, limb, glow, thread < 0 ? null : threads[thread]) is { } mesh)
                node.AddChild(new MeshInstance3D { Mesh = mesh });
        if (name is not null)
            AddChild(new Label3D
            {
                Text = name,
                Position = new Vector3(0, 2.15f, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 48,
                PixelSize = 0.005f,
                Modulate = Rgb(threads[id % threads.Length]),
            });
    }

    public void Animate(Anim anim, double delta, bool young = false)
    {
        Scale = Vector3.One * (young ? 0.6f : 1);
        _time += delta;
        var blend = (float)Math.Min(1, delta * 10); // transitions douces entre deux animations
        _body.Position = _body.Position.Lerp(new Vector3(0, Creatures.Lift(_model.Species, anim, _time), 0), blend);
        foreach (var (limb, node) in _limbs)
        {
            var pose = Creatures.Pose(_model.Species, limb, anim, _time);
            node.Rotation = node.Rotation.Lerp(new Vector3(pose.Pitch, pose.Yaw, pose.Roll), blend);
        }
    }

    /// <summary>La nuit assombrit les animaux, sauf leurs marques lumineuses.</summary>
    public static void Light(Color light) => Plain.AlbedoColor = light;

    private static readonly StandardMaterial3D Plain = Paint(), Shining = Paint();

    private static StandardMaterial3D Paint() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
    };

    // Les pavés d'un membre sont fondus en une seule forme, partagée entre tous les animaux de l'espèce.
    private static readonly Dictionary<(Species, Limb, bool, int?), ArrayMesh?> Meshes = [];

    private static ArrayMesh? Mesh(Species species, Limb limb, bool glow, int? thread)
    {
        if (Meshes.TryGetValue((species, limb, glow, thread), out var known)) return known;
        var model = Creatures.Get(species);
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        foreach (var part in model.Parts)
        {
            if (part.Limb != limb || part.Glow != glow) continue;
            var box = new BoxMesh { Size = Vec(part.Size) }.GetMeshArrays();
            var at = new Transform3D(Basis.FromEuler(Vec(part.Tilt)), Vec(part.Center - model.Pivots[limb]));
            var points = box[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            var normals = box[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
            var color = Rgb(part.Glow && thread is { } t ? t : part.Color);
            var first = vertices.Count;
            for (var i = 0; i < points.Length; i++)
            {
                // Une ombre fixe par face donne du volume ; ce qui luit reste uni.
                var shade = glow ? 1f : normals[i].Y > 0.5f ? 1f : normals[i].Y < -0.5f ? 0.6f : Math.Abs(normals[i].X) > 0.5f ? 0.76f : 0.87f;
                vertices.Add(at * points[i]);
                colors.Add(new Color(color.R * shade, color.G * shade, color.B * shade));
            }
            foreach (var index in box[(int)Godot.Mesh.ArrayType.Index].AsInt32Array()) indices.Add(first + index);
        }
        ArrayMesh? mesh = null;
        if (vertices.Count > 0)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = vertices.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Color] = colors.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Index] = indices.ToArray();
            mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, glow ? Shining : Plain);
        }
        return Meshes[(species, limb, glow, thread)] = mesh;
    }

    private static Color Rgb(int c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    private static Vector3 Vec(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
