using Godot;

namespace Lumera.Game;

/// <summary>La petite barre d'usure sous une arme ou un outil : verte, puis jaune, puis rouge.</summary>
public sealed partial class WearBar : Control
{
    private float _left = 1;

    public WearBar() => MouseFilter = MouseFilterEnum.Ignore;

    /// <summary>De 0 (cassé) à 1 (neuf) ; à 1, rien n'est dessiné.</summary>
    public float Left
    {
        set
        {
            if (_left == value) return;
            _left = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_left >= 1) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("05060f"));
        var width = Mathf.Max(2, (Size.X - 2) * _left);
        // La teinte va du rouge (0) au vert (un tiers du cercle des couleurs).
        DrawRect(new Rect2(1, 1, width, Size.Y - 2), Color.FromHsv(_left / 3, 0.85f, 0.95f));
    }
}
