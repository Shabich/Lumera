using Godot;

namespace Lumera.Game;

/// <summary>Le reflet d'un objet enchanté dans sa case : un liseré violet et des étincelles.</summary>
public sealed partial class Glint : Control
{
    private static readonly Color Violet = new("a970ff"), Light = new("f0e2ff");
    private double _time;

    public Glint()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var pulse = 0.55f + 0.25f * Mathf.Sin((float)_time * 2.4f);
        DrawRect(new Rect2(3, 3, Size.X - 6, Size.Y - 6), new Color(Violet, pulse), false, 2);
        // Trois étincelles qui s'allument chacune à leur tour.
        foreach (var (x, y, phase) in ((float, float, float)[])[(0.76f, 0.24f, 0), (0.24f, 0.46f, 0.37f), (0.62f, 0.7f, 0.7f)])
        {
            var t = (float)(_time * 0.6 + phase) % 1;
            var size = Mathf.Sin(t * Mathf.Pi);
            if (size < 0.35f) continue;
            var centre = (Size * new Vector2(x, y)).Floor();
            var arm = size > 0.75f ? 5f : 3f;
            DrawRect(new Rect2(centre.X - arm, centre.Y - 1, arm * 2, 2), new Color(Violet, size));
            DrawRect(new Rect2(centre.X - 1, centre.Y - arm, 2, arm * 2), new Color(Violet, size));
            DrawRect(new Rect2(centre.X - 1, centre.Y - 1, 2, 2), new Color(Light, size));
        }
    }
}
