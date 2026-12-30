using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les ombres portées du soleil.</summary>
public sealed partial class Game
{
    /// <summary>La lumière avance par petits crans : entre deux, les ombres ne tremblent pas.</summary>
    private const double SunStep = Math.PI / 720; // un quart de degré

    private DirectionalLight3D? _sunLight;
    private ShadowRange _shadows;

    public ShadowRange Shadows
    {
        set
        {
            if (value == _shadows) return;
            _shadows = value;
            _materials.UseShadows(value != ShadowRange.Non);
            _sunLight?.QueueFree();
            _sunLight = null;
            if (value == ShadowRange.Non) return;
            var far = value == ShadowRange.Loin;
            // Une seule tranche dans les deux cas : chaque tranche en plus redessine tout le paysage.
            RenderingServer.DirectionalShadowAtlasSetSize(far ? 4096 : 2048, true);
            RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow);
            _sunLight = new DirectionalLight3D
            {
                ShadowEnabled = true,
                SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
                DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
                DirectionalShadowMaxDistance = far ? 96 : 48,
                DirectionalShadowFadeStart = 0.8f,
                ShadowBias = 0.05f,
                ShadowNormalBias = 1.2f,
            };
            AddChild(_sunLight);
        }
    }

    /// <summary>Oriente la lumière selon l'heure ; les ombres s'effacent quand le soleil est bas, la nuit ou sous la pluie.</summary>
    private void UpdateShadows(double angle)
    {
        if (_sunLight is null) return;
        angle = Math.Round(angle / SunStep) * SunStep;
        // La nuit, pas d'ombres : sous la lune elles se voyaient à peine et coûtaient autant.
        var height = (float)Math.Max(0, Math.Sin(angle));
        var force = Mathf.SmoothStep(0.04f, 0.3f, height) * (1 - 0.8f * _rain);
        _materials.Solid.SetShaderParameter("force_ombre", force);
        // Sans ombre à montrer, rien à calculer.
        _sunLight.Visible = force > 0.01f;
        var toSun = new Vector3((float)Math.Cos(angle), height + 0.12f, 0.42f).Normalized();
        _sunLight.Basis = Basis.LookingAt(-toSun, Vector3.Up);
    }
}
