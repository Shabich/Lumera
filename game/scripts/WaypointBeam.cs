using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>La colonne de lumière du repère suivi (et de lui seul).</summary>
public sealed partial class WaypointBeam : Node3D
{
    private const float Tall = 200;
    private static readonly Shader Column = GD.Load<Shader>("res://shaders/colonne.gdshader");

    private readonly ShaderMaterial[] _materials = new ShaderMaterial[2];

    public WaypointBeam()
    {
        Visible = false;
        var i = 0;
        foreach (var (radius, force) in ((float, float)[])[(0.4f, 0.8f), (1.3f, 0.35f)])
        {
            var material = _materials[i++] = new ShaderMaterial { Shader = Column };
            material.SetShaderParameter("force", force);
            material.SetShaderParameter("hauteur", Tall);
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh
                {
                    TopRadius = radius, BottomRadius = radius, Height = Tall, RadialSegments = 12, Rings = 1,
                    CapTop = false, CapBottom = false, Material = material,
                },
                Position = new Vector3(0, Tall / 2, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    public void Show(Waypoint? target, Color color, Vector3 eye)
    {
        if (target is null)
        {
            Visible = false;
            return;
        }
        Position = new Vector3((float)target.X, (float)target.Y - 1, (float)target.Z);
        var far = new Vector2(Position.X - eye.X, Position.Z - eye.Z).Length();
        // Arrivé, elle ne gêne plus ; de loin, elle s'élargit pour ne pas devenir un fil.
        Visible = far is > 5 and < 1450;
        var wide = Mathf.Clamp(far / 120, 1, 7);
        Scale = new Vector3(wide, 1, wide);
        foreach (var material in _materials)
        {
            material.SetShaderParameter("teinte", color);
            material.SetShaderParameter("bas", Position.Y);
        }
    }
}
