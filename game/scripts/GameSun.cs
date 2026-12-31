using Godot;

namespace Lumera.Game;

/// <summary>La chaleur du soleil : ses rayons entre les arbres, et l'air qui tremble sur les canyons.</summary>
public sealed partial class Game
{
    private MeshInstance3D? _rays;
    private ShaderMaterial? _raysMaterial, _heatMaterial;
    private ColorRect? _heat;
    private float _hot;

    private void BuildSun()
    {
        _raysMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rayons.gdshader"), RenderPriority = 127 };
        _rays = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = _raysMaterial },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            // Dessiné sur tout l'écran : il ne doit jamais être écarté comme « hors champ ».
            ExtraCullMargin = 16000,
            Position = new Vector3(0, 0, -1),
            Visible = false,
        };
        _camera.AddChild(_rays);
        _heatMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/chaleur.gdshader") };
        var layer = new CanvasLayer { Layer = -1 };
        _heat = new ColorRect { Material = _heatMaterial, MouseFilter = Godot.Control.MouseFilterEnum.Ignore, Visible = false };
        _heat.SetAnchorsPreset(Godot.Control.LayoutPreset.FullRect);
        layer.AddChild(_heat);
        AddChild(layer);
    }

    private void UpdateSun(Vector3 sunward, float day, float dusk, float buried)
    {
        if (_rays is null) BuildSun();
        var shown = _materials.Fine && !HeadInWater && buried < 0.5f;
        var clear = shown ? day * (1 - _rain) * (1 - buried) : 0;
        var forward = -_camera.GlobalBasis.Z;
        // Les rayons n'apparaissent qu'en regardant vers le soleil ; plus forts au lever et au coucher.
        var force = clear * Mathf.SmoothStep(0.25f, 0.75f, forward.Dot(sunward)) * (0.17f + 0.15f * dusk);
        _rays!.Visible = force > 0.01f;
        if (_rays.Visible)
        {
            var size = GetViewport().GetVisibleRect().Size;
            var onScreen = _camera.UnprojectPosition(_camera.GlobalPosition + sunward * 100);
            _raysMaterial!.SetShaderParameter("astre", onScreen / size);
            _raysMaterial.SetShaderParameter("force", force);
            _raysMaterial.SetShaderParameter("teinte", new Color(1f, 0.8f, 0.5f).Lerp(new Color(1f, 0.5f, 0.22f), dusk));
        }
        // La chaleur monte dans les canyons, surtout vers midi.
        var canyon = _world.Generator.IsCanyon((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z));
        var noon = Mathf.SmoothStep(0.55f, 0.95f, (float)Math.Sin((Time - 0.25) * Math.Tau));
        _hot = Mathf.MoveToward(_hot, canyon ? noon * clear : 0, (float)GetProcessDeltaTime() / 2);
        var flat = new Vector3(forward.X, 0, forward.Z);
        _heat!.Visible = _hot > 0.01f && flat.LengthSquared() > 0.05f;
        if (!_heat.Visible) return;
        var horizon = _camera.UnprojectPosition(_camera.GlobalPosition + flat.Normalized() * 100).Y / GetViewport().GetVisibleRect().Size.Y;
        _heatMaterial!.SetShaderParameter("force", _hot);
        _heatMaterial.SetShaderParameter("horizon", horizon);
    }
}
