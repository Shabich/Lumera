using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le veilleur du joueur en 3D, de face, qui respire doucement. Net à toutes les tailles de fenêtre.</summary>
public sealed partial class Portrait : TextureRect
{
    private readonly SubViewport _viewport = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
    private CreatureView? _view;
    private int? _look;

    public Portrait()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>L'apparence à montrer (le réglage « Look »).</summary>
    public void Show(int look)
    {
        if (look == _look) return;
        _look = look;
        _view?.QueueFree();
        _view = new CreatureView(Species.Veilleur, variant: look) { Rotation = new Vector3(0, Mathf.Pi - 0.3f, 0) };
        _view.FullLight();
        _viewport.AddChild(_view);
    }

    public override void _Ready()
    {
        AddChild(_viewport);
        _viewport.AddChild(new Camera3D { Position = new Vector3(0, 1.02f, 3.5f), Fov = 34 });
        Texture = _viewport.GetTexture();
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
            return;
        }
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        // Autant de points que l'écran en montre vraiment.
        var wanted = (Vector2I)(Size * GetViewport().GetScreenTransform().Scale).Round();
        if (wanted.X > 0 && wanted.Y > 0 && _viewport.Size != wanted) _viewport.Size = wanted;
        _view?.Animate(Anim.Repos, delta);
    }
}
