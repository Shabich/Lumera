using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le veilleur du joueur en 3D, de face, qui respire doucement. Net à toutes les tailles de fenêtre.</summary>
public sealed partial class Portrait : TextureRect
{
    private readonly SubViewport _viewport = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
    private CreatureView? _view;
    private (int Look, int Worn)? _shown;
    private float _angle = Mathf.Pi - 0.3f;

    public Portrait()
    {
        ExpandMode = ExpandModeEnum.IgnoreSize;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Glisser avec la souris fait tourner le veilleur, pour voir sa cape.</summary>
    public void Turnable()
    {
        MouseFilter = MouseFilterEnum.Stop;
        TooltipText = "Glisse pour tourner";
        GuiInput += e =>
        {
            if (e is not InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } move || _view is null) return;
            _angle += move.Relative.X * 0.015f;
            _view.Rotation = new Vector3(0, _angle, 0);
        };
    }

    /// <summary>L'apparence à montrer (le réglage « Look ») et les parures portées.</summary>
    public void Show(int look, int worn = 0)
    {
        if ((look, worn) == _shown) return;
        _shown = (look, worn);
        _view?.QueueFree();
        _view = new CreatureView(Species.Veilleur, variant: look, worn: worn) { Rotation = new Vector3(0, _angle, 0) };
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
