using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Affiche un modèle en pavés et joue ses animations (décrites dans Lumera.Core).</summary>
public sealed partial class CreatureView : Node3D
{
    // Un matériau par couleur, partagé : le jour et la nuit se règlent en une fois.
    private static readonly Dictionary<(int Color, bool Glow), StandardMaterial3D> Materials = [];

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
        foreach (var part in _model.Parts)
        {
            var color = species == Species.Veilleur && part.Glow ? threads[id % threads.Length] : part.Color;
            _limbs[part.Limb].AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vec(part.Size), Material = Material(color, part.Glow) },
                Position = Vec(part.Center - _model.Pivots[part.Limb]),
            });
        }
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
    public static void Light(Color light)
    {
        foreach (var ((color, glow), material) in Materials)
            if (!glow) material.AlbedoColor = Rgb(color) * light;
    }

    private static StandardMaterial3D Material(int color, bool glow)
    {
        if (!Materials.TryGetValue((color, glow), out var material))
            Materials[(color, glow)] = material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = Rgb(color),
            };
        return material;
    }

    private static Color Rgb(int c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    private static Vector3 Vec(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
