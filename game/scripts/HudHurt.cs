using Godot;

namespace Lumera.Game;

/// <summary>Le bref voile rouge sur les bords de l'écran quand on est blessé.</summary>
public sealed partial class Hud
{
    private TextureRect? _hurt;
    private Tween? _fading;

    public void Flash()
    {
        if (_hurt is null)
        {
            var colors = new Gradient
            {
                Offsets = [0.35f, 1],
                Colors = [new Color(0.8f, 0.05f, 0.1f, 0), new Color(0.8f, 0.05f, 0.1f, 0.65f)],
            };
            _hurt = new TextureRect
            {
                Texture = new GradientTexture2D
                {
                    Gradient = colors, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.05f, 0.5f),
                },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _hurt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddChild(_hurt);
            // Sous les barres et les menus.
            MoveChild(_hurt, 0);
        }
        _fading?.Kill();
        _hurt.Modulate = Colors.White;
        _hurt.Visible = true;
        _fading = CreateTween();
        _fading.TweenProperty(_hurt, "modulate:a", 0, 0.45);
        _fading.TweenCallback(Callable.From(() => _hurt.Visible = false));
    }
}
