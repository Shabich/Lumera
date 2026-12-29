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
    private readonly OptionButton _family = new();
    private readonly VBoxContainer _recipes = new(), _recipeColumn = new(), _chestColumn = new() { Visible = false };
    private readonly List<Button> _chestCells = [];
    private Stack?[]? _chest;
    private IReadOnlyList<Recipe>? _offers;
    private readonly Label _bookTitle = new() { Text = "Livre de recettes" };

    private const int MiniSize = 160, BigSize = 320;
    private readonly TextureRect _mini = MapRect(MiniSize, MiniSize), _big = MapRect(BigSize, 600);
    private readonly PanelContainer _mapPanel = new() { Visible = false };
    private readonly byte[] _miniPixels = new byte[MiniSize * MiniSize * 4], _bigPixels = new byte[BigSize * BigSize * 4];
    private double _zoom = 1;
    private readonly ProgressBar _sap = Bar(new Color("9b6cff"));
    private readonly Label _gift = new();
    private readonly HBoxContainer _sapRow = new() { Visible = false, Alignment = BoxContainer.AlignmentMode.Center };
    private readonly VBoxContainer _trialBox = new() { Visible = false };
    private readonly ProgressBar _balance = new() { ShowPercentage = false, MaxValue = 1, CustomMinimumSize = new Vector2(320, 16) };
    private readonly Label _trialTime = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ColorRect _marker = new() { Size = new Vector2(8, 24), Color = new Color("38e8d0") };

    public Action<int>? ChestClicked, BagClicked;
    public Action? Traded;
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
        _sap.MaxValue = Magic.MaxSap;
        _gift.AddThemeFontSizeOverride("font_size", 12);
        _sapRow.AddChild(_gift);
        _sapRow.AddChild(_sap);
        bottom.AddChild(_sapRow);
        bottom.AddChild(vitals);
        var bar = new HBoxContainer();
        bottom.AddChild(bar);
        for (var i = 0; i < Bag.HotbarSize; i++) _hotbar.Add(Cell(bar, -1));

        BuildPanel(root);
        BuildMaps(root);

        _trialBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _trialBox.GrowHorizontal = Control.GrowDirection.Both;
        _trialBox.OffsetTop = 90;
        _trialBox.AddChild(_trialTime);
        _trialBox.AddChild(_balance);
        _balance.AddChild(_marker);
        root.AddChild(_trialBox);
    }

    public void SetSap(Magic magic)
    {
        _sapRow.Visible = magic.Any;
        if (!magic.Any) return;
        _sap.Value = magic.Sap;
        _gift.Text = $"Don : {Magic.Name(magic.Selected)} (R)";
    }

    public void ShowTrial(Trial? trial)
    {
        _trialBox.Visible = trial is not null;
        if (trial is null) return;
        _trialTime.Text = $"Équilibre · Q / D · encore {Math.Ceiling(Trial.Duration - trial.Elapsed)} s";
        _marker.Position = new Vector2((float)((trial.Balance + 1) / 2 * 312), -4);
    }

    private static TextureRect MapRect(int pixels, int shown) => new()
    {
        CustomMinimumSize = new Vector2(shown, shown),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private void BuildMaps(Control root)
    {
        var frame = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddThemeStyleboxOverride("panel", Theming.Panel(Theming.Turquoise, 3));
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        frame.GrowHorizontal = frame.GrowVertical = Control.GrowDirection.Begin;
        frame.OffsetLeft = frame.OffsetRight = frame.OffsetTop = frame.OffsetBottom = -12;
        frame.AddChild(_mini);
        root.AddChild(frame);

        _mapPanel.AddThemeStyleboxOverride("panel", Theming.Panel(Theming.Turquoise, 10));
        _mapPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _mapPanel.GrowHorizontal = _mapPanel.GrowVertical = Control.GrowDirection.Both;
        var box = new VBoxContainer();
        box.AddChild(_big);
        box.AddChild(new Label
        {
            Text = "M : fermer · molette : zoom · nord en haut",
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        _mapPanel.AddChild(box);
        root.AddChild(_mapPanel);
    }

    public bool MapOpen => _mapPanel.Visible;
    public void ToggleMap() => _mapPanel.Visible = !_mapPanel.Visible;
    public void ZoomMap(double factor) => _zoom = Math.Clamp(_zoom * factor, 0.5, 8);
    public bool MinimapVisible { set => ((Control)_mini.GetParent()).Visible = value; }

    public void DrawMaps(WorldMap map, double x, double z, float yaw, IEnumerable<(double X, double Z, Color Color)> marks)
    {
        var all = marks.ToList();
        if (((Control)_mini.GetParent()).Visible) Draw(_mini, _miniPixels, MiniSize, 1);
        if (_mapPanel.Visible) Draw(_big, _bigPixels, BigSize, _zoom);

        void Draw(TextureRect target, byte[] pixels, int size, double blocksPerPixel)
        {
            map.Render(pixels, size, x, z, blocksPerPixel);
            void Dot(int px, int py, int radius, Color color)
            {
                for (var dy = -radius; dy <= radius; dy++)
                for (var dx = -radius; dx <= radius; dx++)
                {
                    int ix = px + dx, iy = py + dy;
                    if ((uint)ix >= size || (uint)iy >= size) continue;
                    var i = (iy * size + ix) * 4;
                    (pixels[i], pixels[i + 1], pixels[i + 2]) = ((byte)color.R8, (byte)color.G8, (byte)color.B8);
                }
            }
            foreach (var mark in all)
            {
                // Un repère trop loin reste collé au bord, dans la bonne direction.
                var px = size / 2 + (int)((mark.X - x) / blocksPerPixel);
                var py = size / 2 + (int)((mark.Z - z) / blocksPerPixel);
                Dot(Math.Clamp(px, 3, size - 4), Math.Clamp(py, 3, size - 4), 2, mark.Color);
            }
            // Le joueur et la direction de son regard.
            for (var step = 3; step <= 8; step++)
                Dot(size / 2 - (int)Math.Round(Math.Sin(yaw) * step), size / 2 - (int)Math.Round(Math.Cos(yaw) * step), 0, Colors.White);
            Dot(size / 2, size / 2, 2, Colors.White);

            var image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, pixels);
            if (target.Texture is ImageTexture texture) texture.Update(image);
            else target.Texture = ImageTexture.CreateFromImage(image);
        }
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
        right.AddChild(_bookTitle);
        _family.AddItem("Essentiel");
        foreach (var family in Kit.Families) _family.AddItem($"Construction : {family.Stone}");
        _family.Selected = 0;
        _family.FocusMode = Control.FocusModeEnum.None;
        _family.ItemSelected += _ => Refresh();
        right.AddChild(_family);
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
        cell.Icon = stack is null ? null : _materials.IconOf(stack.Item);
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
        _family.Visible = _offers is null;
        foreach (var recipe in _offers ?? Recipes.List.Where(r => Kit.FamilyOf(r.Result) == _family.Selected - 1 && _bag.Knows(r)))
        {
            var needs = string.Join(", ", recipe.Needs.Select(n => $"{n.Count} {Items.Get(n.Item).Name}"));
            var missing = recipe.Station != Station.Hand && !Near(recipe.Station);
            var station = !missing ? "" : recipe.Station == Station.Furnace ? "  (four)" : "  (établi)";
            var button = new Button
            {
                Text = $"{Items.Get(recipe.Result).Name} ×{recipe.Count}{station}\n{needs}",
                Icon = _materials.IconOf(recipe.Result),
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
                Traded?.Invoke();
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

    /// <summary>Les échanges d'un habitant prennent la place du livre de recettes ; null les retire.</summary>
    public void ShowOffers(string? who, IReadOnlyList<Recipe>? offers)
    {
        _offers = offers;
        _bookTitle.Text = who ?? "Livre de recettes";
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
