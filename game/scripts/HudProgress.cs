using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>La barre d'expérience, au-dessus de la barre d'objets, et les annonces de succès et de niveau.</summary>
public sealed partial class Hud
{
    private readonly XpBar _xp = new() { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
    private readonly VBoxContainer _awards = new() { MouseFilter = Control.MouseFilterEnum.Ignore };

    public void SetXp((int Level, int Into, int Need) level) => _xp.Set(level.Level, level.Into, level.Need);

    private void AddAwards(Control root)
    {
        _awards.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _awards.GrowHorizontal = Control.GrowDirection.Both;
        _awards.OffsetTop = 24;
        _awards.AddThemeConstantOverride("separation", 6);
        root.AddChild(_awards);
    }

    /// <summary>Un cadre qui descend en haut de l'écran, puis s'efface. Quatre au plus à la fois.</summary>
    public void Award(Award award)
    {
        while (_awards.GetChildCount() >= 4)
        {
            var oldest = _awards.GetChild(0);
            _awards.RemoveChild(oldest);
            oldest.QueueFree();
        }
        var color = award.LevelUp ? Theming.Gold : Theming.Turquoise;
        var card = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(380, 0),
        };
        card.AddThemeStyleboxOverride("panel", Theming.Panel(color, 8));
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        var title = new Label { Text = award.Title, HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeColorOverride("font_color", color);
        title.AddThemeFontSizeOverride("font_size", award.LevelUp ? 24 : 18);
        box.AddChild(title);
        var detail = new Label { Text = award.Detail, HorizontalAlignment = HorizontalAlignment.Center };
        detail.AddThemeFontSizeOverride("font_size", 13);
        box.AddChild(detail);
        card.AddChild(box);
        _awards.AddChild(card);
        var fade = card.CreateTween();
        fade.TweenInterval(4.5);
        fade.TweenProperty(card, "modulate:a", 0f, 0.6);
        fade.TweenCallback(Callable.From(card.QueueFree));
    }
}

/// <summary>Un long trait qui se remplit, avec le niveau et les points écrits dessus.</summary>
public sealed partial class XpBar : Control
{
    public const int Tall = 16;
    private (int Level, int Into, int Need) _shown = (1, 0, Levels.Need(1));

    public XpBar() => MouseFilter = MouseFilterEnum.Ignore;

    public void Set(int level, int into, int need)
    {
        if (_shown == (level, into, need)) return;
        _shown = (level, into, need);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var (level, into, need) = _shown;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("05060f"));
        var inner = Size - new Vector2(4, 4);
        DrawRect(new Rect2(new Vector2(2, 2), inner), new Color(0.13f, 0.12f, 0.22f, 0.9f));
        DrawRect(new Rect2(new Vector2(2, 2), new Vector2(Mathf.Floor(inner.X * into / need), inner.Y)), new Color("4f9d3a"));
        var font = ThemeDB.FallbackFont;
        var text = $"Niveau {level}  ·  {into} / {need} XP";
        const int size = 12;
        var at = new Vector2(0, (Size.Y + font.GetAscent(size) - font.GetDescent(size)) / 2);
        DrawStringOutline(font, at, text, HorizontalAlignment.Center, Size.X, size, 6, new Color("05060f"));
        DrawString(font, at, text, HorizontalAlignment.Center, Size.X, size, Theming.Cream);
    }
}
