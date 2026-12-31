using Godot;

namespace Lumera.Game;

/// <summary>L'air des Forgefonds : des braises qui montent et une poussière qui flotte, autour du joueur.</summary>
public sealed partial class Game
{
    private float _forge;
    private CpuParticles3D? _embers, _dust;

    private void UpdateDwarfAir(bool inCity)
    {
        if (!inCity && _embers is null) return;
        _embers ??= Motes(90, 5, new Color("ff8a30"), 0.09f, 0.7f, glows: true);
        _dust ??= Motes(160, 9, new Color(0.95f, 0.82f, 0.62f, 0.35f), 0.05f, 0.04f, glows: false);
        foreach (var motes in (CpuParticles3D[])[_embers, _dust])
        {
            motes.Emitting = inCity && !Paused;
            motes.Visible = inCity;
            motes.GlobalPosition = _camera.GlobalPosition;
        }
    }

    private CpuParticles3D Motes(int amount, double life, Color color, float size, float rise, bool glows)
    {
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = color,
            Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            EmissionEnabled = glows,
            Emission = color,
            EmissionEnergyMultiplier = 2,
        };
        var motes = new CpuParticles3D
        {
            Mesh = new BoxMesh { Size = new Vector3(size, size, size), Material = material },
            Amount = amount,
            Lifetime = life,
            Preprocess = life,
            LocalCoords = false,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(16, 6, 16),
            Direction = Vector3.Up,
            Spread = 40,
            Gravity = new Vector3(0, rise * 0.25f, 0),
            InitialVelocityMin = rise * 0.3f,
            InitialVelocityMax = rise,
            ScaleAmountMin = 0.4f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(motes);
        return motes;
    }
}
