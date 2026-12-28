using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Viseur, barre de blocs et informations.</summary>
public sealed partial class Hud : CanvasLayer
{
    private readonly BlockMaterials _materials;
    private readonly Bag _bag;
    private readonly List<Button> _hotbar = [], _grid = [];
    private readonly Label _debug = new() { Position = new Vector2(12, 8) };
    private readonly Label _notice = new() { Position = new Vector2(12, 34) };
    private readonly Label _name = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ProgressBar _progress = new() { ShowPercentage = false, Visible = false };
    private readonly PanelContainer _panel = new() { Visible = false };
    private readonly VBoxContainer _recipes = new(), _recipeColumn = new(), _chestColumn = new() { Visible = false };
    private readonly List<Button> _chestCells = [];
    private Stack?[]? _chest;

    public Action<int>? ChestClicked, BagClicked;
    private int _selected, _picked = -1;

    private readonly ProgressBar _health = Bar(new Color("e8576b")), _food = Bar(new Color("f2c46d")), _air = Bar(new Color("4aa8ff"));

    public required Func<Station, bool> Near { get; init; }
    public bool PanelOpen => _panel.Visible;

    public Hud(BlockMaterials materials, Bag bag) => (_materials, _bag) = (materials, bag);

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

        _progress.AnchorLeft = _progress.AnchorRight = _progress.AnchorTop = _progress.AnchorBottom = 0.5f;
        (_progress.OffsetLeft, _progress.OffsetRight, _progress.OffsetTop, _progress.OffsetBottom) = (-40, 40, 18, 26);
        root.AddChild(_progress);

        var bottom = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        bottom.GrowHorizontal = Control.GrowDirection.Both;
        bottom.GrowVertical = Control.GrowDirection.Begin;
        bottom.OffsetBottom = -12;
        root.AddChild(bottom);
        bottom.AddChild(_name);
        var vitals = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        vitals.AddThemeConstantOverride("separation", 16);
        foreach (var (text, gauge) in new[] { ("Vie", _health), ("Faim", _food), ("Air", _air) })
        {
            var label = new Label { Text = text };
            label.AddThemeFontSizeOverride("font_size", 12);
            var pair = new HBoxContainer();
            pair.AddChild(label);
            pair.AddChild(gauge);
            vitals.AddChild(pair);
        }
        bottom.AddChild(vitals);
        var bar = new HBoxContainer();
        bottom.AddChild(bar);
        for (var i = 0; i < Bag.HotbarSize; i++) _hotbar.Add(Cell(bar, -1));

        BuildPanel(root);
    }

    private void BuildPanel(Control root)
    {
        _panel.AddThemeStyleboxOverride("panel", Theming.Panel(Theming.Turquoise, 16));
        _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _panel.GrowHorizontal = _panel.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(_panel);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 24);
        _panel.AddChild(columns);

        var left = new VBoxContainer();
        columns.AddChild(left);
        left.AddChild(new Label { Text = "Sac  (clique deux cases pour les échanger)" });
        var grid = new GridContainer { Columns = Bag.HotbarSize };
        left.AddChild(grid);
        for (var i = 0; i < Bag.Size; i++) _grid.Add(Cell(grid, i));

        columns.AddChild(_chestColumn);
        _chestColumn.AddChild(new Label { Text = "Coffre  (clic : prendre / ranger)" });
        var chestGrid = new GridContainer { Columns = Bag.HotbarSize };
        _chestColumn.AddChild(chestGrid);
        for (var i = 0; i < Chunk.ChestSlots; i++)
        {
            var slot = i;
            var cell = Cell(chestGrid, -2);
            cell.Pressed += () => ChestClicked?.Invoke(slot);
            _chestCells.Add(cell);
        }

        var right = _recipeColumn;
        columns.AddChild(right);
        right.AddChild(new Label { Text = "Livre de recettes" });
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(360, 330) };
        right.AddChild(scroll);
        _recipes.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        scroll.AddChild(_recipes);
    }

    private static ProgressBar Bar(Color color)
    {
        var bar = new ProgressBar
        {
            ShowPercentage = false, MaxValue = Vitals.Max, CustomMinimumSize = new Vector2(130, 9),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = color });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0.07f, 0.08f, 0.17f, 0.85f) });
        return bar;
    }

    public void SetVitals(Vitals vitals)
    {
        _health.Value = vitals.Health;
        _food.Value = vitals.Food;
        _air.MaxValue = Vitals.Breath;
        _air.Value = vitals.Air;
        ((Control)_air.GetParent()).Visible = vitals.Air < Vitals.Breath;
    }

    private Button Cell(Container parent, int index)
    {
        var cell = new Button
        {
            CustomMinimumSize = new Vector2(50, 50),
            ExpandIcon = true,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            FocusMode = Control.FocusModeEnum.None,
            MouseFilter = index == -1 ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop,
        };
        var count = new Label { Name = "count", MouseFilter = Control.MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right };
        count.AddThemeFontSizeOverride("font_size", 13);
        count.AnchorLeft = count.AnchorRight = count.AnchorTop = count.AnchorBottom = 1;
        (count.OffsetLeft, count.OffsetRight, count.OffsetTop, count.OffsetBottom) = (-32, -4, -20, -1);
        cell.AddChild(count);
        if (index >= 0)
            cell.Pressed += () =>
            {
                if (_chest is not null) { BagClicked?.Invoke(index); return; }
                if (_picked < 0) _picked = index;
                else
                {
                    _bag.Swap(_picked, index);
                    _picked = -1;
                }
                Refresh();
            };
        parent.AddChild(cell);
        return cell;
    }

    private void Fill(Button cell, Stack? stack, bool highlight)
    {
        cell.Icon = stack is null ? null : _materials.Icons[(int)Items.Get(stack.Item).Icon];
        cell.TooltipText = stack is null ? "" : $"{Items.Get(stack.Item).Name}\n{Items.Get(stack.Item).Role}";
        cell.GetNode<Label>("count").Text = stack is { Count: > 1 } ? stack.Count.ToString() : "";
        var box = Theming.Panel(highlight ? Theming.Turquoise : new Color(1, 1, 1, 0.15f), 5);
        foreach (var state in (string[])["normal", "hover", "pressed"]) cell.AddThemeStyleboxOverride(state, box);
    }

    /// <summary>À appeler après tout changement du sac.</summary>
    public void Refresh()
    {
        for (var i = 0; i < _hotbar.Count; i++) Fill(_hotbar[i], _bag.Slots[i], i == _selected);
        _name.Text = _bag.Slots[_selected] is { } held ? Items.Get(held.Item).Name : "";
        if (!PanelOpen) return;
        for (var i = 0; i < _grid.Count; i++) Fill(_grid[i], _bag.Slots[i], i == _picked);
        if (_chest is not null)
        {
            for (var i = 0; i < _chestCells.Count; i++) Fill(_chestCells[i], _chest[i], false);
            return;
        }

        foreach (var child in _recipes.GetChildren())
        {
            _recipes.RemoveChild(child);
            child.QueueFree();
        }
        foreach (var recipe in Recipes.List.Where(_bag.Knows))
        {
            var needs = string.Join(", ", recipe.Needs.Select(n => $"{n.Count} {Items.Get(n.Item).Name}"));
            var missing = recipe.Station != Station.Hand && !Near(recipe.Station);
            var station = !missing ? "" : recipe.Station == Station.Furnace ? "  (four)" : "  (établi)";
            var button = new Button
            {
                Text = $"{Items.Get(recipe.Result).Name} ×{recipe.Count}{station}\n{needs}",
                Icon = _materials.Icons[(int)Items.Get(recipe.Result).Icon],
                Alignment = HorizontalAlignment.Left,
                Disabled = !_bag.CanCraft(recipe, Near),
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                FocusMode = Control.FocusModeEnum.None,
            };
            button.AddThemeFontSizeOverride("font_size", 13);
            button.Pressed += () =>
            {
                _bag.Craft(recipe, Near);
                Refresh();
            };
            _recipes.AddChild(button);
        }
        if (_recipes.GetChildCount() == 0)
            _recipes.AddChild(new Label { Text = "Récolte du bois pour découvrir\ntes premières recettes." });
    }

    /// <summary>Montre un coffre à la place du livre de recettes, ou null pour revenir au livre.</summary>
    public void ShowChest(Stack?[]? slots)
    {
        _chest = slots;
        _chestColumn.Visible = slots is not null;
        _recipeColumn.Visible = slots is null;
    }

    public void TogglePanel()
    {
        _panel.Visible = !_panel.Visible;
        _picked = -1;
        Refresh();
    }

    public void Select(int index)
    {
        _selected = index;
        Refresh();
    }

    public void SetProgress(double value)
    {
        _progress.Visible = value > 0;
        _progress.Value = value * 100;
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
        theme.SetStylebox("disabled", "Button", Panel(new Color(1, 1, 1, 0.07f), 12));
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
