using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Viseur, barre de blocs et informations.</summary>
public sealed partial class Hud : CanvasLayer
{
    private readonly BlockMaterials _materials;
    private readonly List<PanelContainer> _slots = [];
    private readonly Label _debug = new() { Position = new Vector2(12, 8) };
    private readonly Label _notice = new() { Position = new Vector2(12, 34) };
    private readonly Label _name = new() { HorizontalAlignment = HorizontalAlignment.Center };

    public Hud(BlockMaterials materials) => _materials = materials;

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var cross = new Label { Text = "+", MouseFilter = Control.MouseFilterEnum.Ignore };
        cross.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        cross.GrowHorizontal = cross.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(cross);
        root.AddChild(_debug);
        _notice.AddThemeColorOverride("font_color", Theming.Turquoise);
        root.AddChild(_notice);

        var bottom = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        bottom.GrowHorizontal = Control.GrowDirection.Both;
        bottom.GrowVertical = Control.GrowDirection.Begin;
        bottom.OffsetBottom = -12;
        root.AddChild(bottom);
        bottom.AddChild(_name);

        var bar = new HBoxContainer();
        bottom.AddChild(bar);
        foreach (var block in Game.Hotbar)
        {
            var slot = new PanelContainer();
            slot.AddChild(new TextureRect
            {
                Texture = _materials.Icons[(int)Blocks.Get(block).Side],
                CustomMinimumSize = new Vector2(40, 40),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            });
            bar.AddChild(slot);
            _slots.Add(slot);
        }
    }

    public void Select(int index)
    {
        for (var i = 0; i < _slots.Count; i++)
            _slots[i].AddThemeStyleboxOverride("panel", Theming.Panel(i == index ? Theming.Turquoise : new Color(1, 1, 1, 0.15f), 6));
        _name.Text = Blocks.Get(Game.Hotbar[index]).Name;
    }

    public void Announce(string text)
    {
        _notice.Text = text;
        GetTree().CreateTimer(5).Timeout += () => { if (_notice.Text == text) _notice.Text = ""; };
    }

    public void SetDebug(string text) => _debug.Text = text;

    public void ToggleDebug() => _debug.Visible = !_debug.Visible;
}

/// <summary>Style commun de l'interface : panneaux sombres, liseré turquoise, texte crème.</summary>
public static class Theming
{
    public static readonly Color Turquoise = new("38e8d0");
    public static readonly Color Cream = new("f5ecd9");

    public static StyleBoxFlat Panel(Color border, int margin)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0.07f, 0.08f, 0.17f, 0.85f), BorderColor = border };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(6);
        box.SetContentMarginAll(margin);
        return box;
    }

    public static Theme Build()
    {
        var theme = new Theme();
        theme.SetColor("font_color", "Label", Cream);
        theme.SetColor("font_color", "Button", Cream);
        theme.SetStylebox("normal", "Button", Panel(new Color(1, 1, 1, 0.2f), 12));
        theme.SetStylebox("hover", "Button", Panel(Turquoise, 12));
        theme.SetStylebox("pressed", "Button", Panel(Turquoise, 12));
        theme.SetStylebox("focus", "Button", new StyleBoxEmpty());
        theme.SetColor("font_color", "LineEdit", Cream);
        theme.SetStylebox("normal", "LineEdit", Panel(new Color(1, 1, 1, 0.2f), 8));
        theme.SetStylebox("focus", "LineEdit", Panel(Turquoise, 8));
        return theme;
    }
}
