using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Une case d'inventaire, avec sa fiche au survol.</summary>
public sealed partial class SlotButton : Button
{
    public const int Side = 54;
    private readonly Label _count = new() { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right };
    private int _look = -1;

    public SlotButton()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        ExpandIcon = true;
        IconAlignment = HorizontalAlignment.Center;
        TextureFilter = TextureFilterEnum.Nearest;
        FocusMode = FocusModeEnum.None;
        _count.AddThemeFontSizeOverride("font_size", 15);
        _count.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _count.AddThemeConstantOverride("outline_size", 5);
        _count.AnchorLeft = _count.AnchorRight = _count.AnchorTop = _count.AnchorBottom = 1;
        (_count.OffsetLeft, _count.OffsetRight, _count.OffsetTop, _count.OffsetBottom) = (-40, -4, -23, -1);
        AddChild(_count);
    }

    /// <summary>Le chiffre du clavier qui choisit cette case ; 0 : aucun.</summary>
    public int Number
    {
        init
        {
            var label = new Label { Text = value.ToString(), MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(5, 2) };
            label.AddThemeFontSizeOverride("font_size", 11);
            label.AddThemeColorOverride("font_color", new Color("aab0da"));
            label.AddThemeColorOverride("font_outline_color", new Color("05060f"));
            label.AddThemeConstantOverride("outline_size", 4);
            AddChild(label);
        }
    }

    public void Show(Texture2D? icon, int count, string tip, bool selected)
    {
        Icon = icon;
        _count.Text = count > 1 ? count.ToString() : "";
        TooltipText = tip;
        var look = selected ? 1 : 0;
        if (look == _look) return;
        _look = look;
        var normal = Theming.Slot(selected ? Theming.Gold : new Color("2e3560"), new Color(selected ? "2b2740" : "0d1024"));
        // La case choisie ressort : bord plus épais et halo doré.
        if (selected)
        {
            normal.SetBorderWidthAll(3);
            (normal.ShadowColor, normal.ShadowSize) = (new Color(Theming.Gold, 0.35f), 5);
        }
        AddThemeStyleboxOverride("normal", normal);
        AddThemeStyleboxOverride("hover", Theming.Slot(Theming.Turquoise, new Color("1b2145")));
        AddThemeStyleboxOverride("pressed", Theming.Slot(Theming.Turquoise, new Color("222a55")));
    }

    public override Control _MakeCustomTooltip(string forText)
    {
        var lines = forText.Split('\n');
        var box = new VBoxContainer();
        var name = new Label { Text = lines[0] };
        name.AddThemeColorOverride("font_color", Theming.Turquoise);
        name.AddThemeFontSizeOverride("font_size", 16);
        box.AddChild(name);
        if (lines.Length > 1)
        {
            var role = new Label { Text = lines[1], AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(230, 0) };
            role.AddThemeFontSizeOverride("font_size", 13);
            box.AddChild(role);
        }
        // Le reste : ce que l'objet rend, ce qui manque.
        foreach (var line in lines.Skip(2))
        {
            var more = new Label { Text = line };
            more.AddThemeFontSizeOverride("font_size", 12);
            more.AddThemeColorOverride("font_color", line.StartsWith("Il te manque") ? new Color("f08a98") : Theming.Gold);
            box.AddChild(more);
        }
        return box;
    }
}

/// <summary>Le sac, le coffre et le livre de recettes, au centre de l'écran.</summary>
public sealed partial class InventoryPanel : Control
{
    private readonly BlockMaterials _materials;
    private readonly Bag _bag;
    private readonly Func<Station, bool> _near;
    private readonly SlotButton[] _slots = new SlotButton[Bag.Size];
    private readonly List<SlotButton> _chestSlots = [];
    private readonly VBoxContainer _chestPart = new() { Visible = false };
    private readonly PanelContainer _book = new();
    private readonly Label _bagTitle = Theming.Title("Sac"), _bookTitle = Theming.Title("Livre de recettes"), _hint = new();
    private readonly LineEdit _search = new() { PlaceholderText = "Chercher…", ClearButtonEnabled = true };
    private readonly OptionButton _family = new() { FocusMode = FocusModeEnum.None };
    private readonly CheckButton _possible = new() { Text = "Faisables seulement", FocusMode = FocusModeEnum.None };
    private readonly GridContainer _results = new() { Columns = 6 };
    private readonly VBoxContainer _detail = new() { CustomMinimumSize = new Vector2(0, 196) };
    private readonly TextureRect _cursor = new()
    {
        CustomMinimumSize = new Vector2(40, 40), Size = new Vector2(40, 40), MouseFilter = MouseFilterEnum.Ignore,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest, Visible = false,
    };
    private Stack?[]? _chest;
    private IReadOnlyList<Recipe>? _offers;
    private Recipe? _chosen;
    private int _picked = -1;

    public bool Creative { get; set; }
    public int Selected { get; set; }
    public Action<int>? ChestClicked, BagClicked;
    public Action? Changed, Traded, Cooked;

    public InventoryPanel(BlockMaterials materials, Bag bag, Func<Station, bool> near)
    {
        (_materials, _bag, _near) = (materials, bag, near);
        Visible = false;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0.02f, 0.03f, 0.09f, 0.55f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);
        var centre = new CenterContainer();
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centre);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 18);
        centre.AddChild(row);

        var left = new PanelContainer();
        left.AddThemeStyleboxOverride("panel", Theming.Window());
        row.AddChild(left);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        left.AddChild(column);

        column.AddChild(_chestPart);
        _chestPart.AddThemeConstantOverride("separation", 10);
        _chestPart.AddChild(Theming.Title("Coffre"));
        var chestGrid = Grid();
        _chestPart.AddChild(chestGrid);
        for (var i = 0; i < Chunk.ChestSlots; i++)
        {
            var slot = i;
            var cell = new SlotButton();
            cell.Pressed += () => ChestClicked?.Invoke(slot);
            chestGrid.AddChild(cell);
            _chestSlots.Add(cell);
        }
        _chestPart.AddChild(new HSeparator());

        column.AddChild(_bagTitle);
        var main = Grid();
        column.AddChild(main);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
        var bar = Grid();
        column.AddChild(bar);
        for (var i = 0; i < Bag.Size; i++)
        {
            var index = i;
            var cell = _slots[i] = i < Bag.HotbarSize ? new SlotButton { Number = i + 1 } : new SlotButton();
            cell.Pressed += () => Click(index);
            cell.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) RightClick(index);
            };
            (i < Bag.HotbarSize ? bar : main).AddChild(cell);
        }
        _hint.AddThemeFontSizeOverride("font_size", 12);
        _hint.AddThemeColorOverride("font_color", new Color("8d93bd"));
        column.AddChild(_hint);

        _book.AddThemeStyleboxOverride("panel", Theming.Window());
        row.AddChild(_book);
        var book = new VBoxContainer { CustomMinimumSize = new Vector2(370, 0) };
        book.AddThemeConstantOverride("separation", 8);
        _book.AddChild(book);
        book.AddChild(_bookTitle);
        book.AddChild(_search);
        _family.AddItem("Essentiel");
        foreach (var family in Kit.Families) _family.AddItem($"Construction : {family.Stone}");
        _family.Selected = 0;
        _family.ItemSelected += _ => { _chosen = null; Refresh(); };
        _search.TextChanged += _ => Refresh();
        _possible.Toggled += _ => Refresh();
        book.AddChild(_family);
        book.AddChild(_possible);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(370, 172),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        book.AddChild(scroll);
        scroll.AddChild(_results);
        book.AddChild(new HSeparator());
        book.AddChild(_detail);

        AddChild(_cursor);
    }

    private static GridContainer Grid()
    {
        var grid = new GridContainer { Columns = Bag.HotbarSize };
        grid.AddThemeConstantOverride("h_separation", 4);
        grid.AddThemeConstantOverride("v_separation", 4);
        return grid;
    }

    public override void _Process(double delta)
    {
        if (_cursor.Visible) _cursor.Position = GetLocalMousePosition() - new Vector2(20, 20);
    }

    public void ShowChest(Stack?[]? slots)
    {
        _chest = slots;
        if (!IsNodeReady()) return;
        _chestPart.Visible = slots is not null;
        _book.Visible = slots is null;
    }

    public void ShowOffers(string? who, IReadOnlyList<Recipe>? offers)
    {
        _offers = offers;
        _chosen = null;
        _bookTitle.Text = who ?? "Livre de recettes";
    }

    public void Open(bool open)
    {
        Visible = open;
        _picked = -1;
        if (open) _search.Text = "";
        Refresh();
    }

    private void Click(int index)
    {
        if (_chest is not null)
        {
            BagClicked?.Invoke(index);
            return;
        }
        if (_picked < 0)
        {
            if (_bag.Slots[index] is not null) _picked = index;
        }
        else
        {
            _bag.Move(_picked, index);
            // Ce qui n'a pas tenu reste en main.
            if (_picked == index || _bag.Slots[_picked] is null || _bag.Slots[index]?.Item != _bag.Slots[_picked]!.Item) _picked = -1;
        }
        Refresh();
        Changed?.Invoke();
    }

    private void RightClick(int index)
    {
        if (_chest is not null) return;
        if (_picked < 0) _picked = _bag.Split(index);
        else if (_picked != index)
        {
            _bag.Move(_picked, index, 1);
            if (_bag.Slots[_picked] is null) _picked = -1;
        }
        Refresh();
        Changed?.Invoke();
    }

    private static string Tip(int item)
    {
        var info = Items.Get(item);
        var tip = $"{info.Name}\n{info.Role}";
        if (info.Tool != ToolKind.None) tip += $"\nOutil · niveau {info.Tier}";
        else if (item < Items.Baton) tip += "\nBloc à poser";
        // On fait goûter à un personnage blessé et affamé : ce qu'il regagne, c'est ce que l'objet rend.
        var taster = new Vitals();
        taster.Load(new VitalsState(1, 0));
        if (taster.Eat(item))
        {
            if (taster.Food > 0) tip += $"\nNourrit : {taster.Food / 2:0.#} baies";
            if (taster.Health > 1) tip += $"\nSoigne : {(taster.Health - 1) / 2:0.#} cœurs";
        }
        return tip;
    }

    /// <summary>La fiche d'une recette : celle de l'objet, et ce qu'il faut encore trouver.</summary>
    private string RecipeTip(Recipe recipe)
    {
        var missing = recipe.Needs.Where(n => _bag.Count(n.Item) < n.Count)
            .Select(n => $"{Items.Get(n.Item).Name} ×{n.Count - _bag.Count(n.Item)}").ToList();
        return missing.Count == 0 ? Tip(recipe.Result) : $"{Tip(recipe.Result)}\nIl te manque : {string.Join(", ", missing)}";
    }

    private static void Fill(SlotButton cell, BlockMaterials materials, Stack? stack, bool selected) =>
        cell.Show(stack is null ? null : materials.IconOf(stack.Item), stack?.Count ?? 0, stack is null ? "" : Tip(stack.Item), selected);

    public void Refresh()
    {
        if (!Visible) { _cursor.Visible = false; return; }
        for (var i = 0; i < _slots.Length; i++) Fill(_slots[i], _materials, i == _picked ? null : _bag.Slots[i], i == _picked);
        var held = _picked >= 0 ? _bag.Slots[_picked] : null;
        _cursor.Visible = held is not null;
        if (held is not null) _cursor.Texture = _materials.IconOf(held.Item);
        _hint.Text = _chest is not null
            ? "Clic : prendre dans le coffre, ou y ranger."
            : "Clic : prendre et poser · Clic droit : la moitié, puis un par un";
        if (_chest is not null)
        {
            for (var i = 0; i < _chestSlots.Count; i++) Fill(_chestSlots[i], _materials, _chest[i], false);
            return;
        }
        RefreshBook();
    }

    private void RefreshBook()
    {
        _family.Visible = _search.Visible = _possible.Visible = _offers is null;
        var wanted = _search.Text.Trim();
        if (Creative && _offers is null)
        {
            RefreshCatalogue(wanted);
            return;
        }
        IEnumerable<Recipe> all = _offers ?? (wanted.Length > 0
            ? Recipes.List.Where(r => _bag.Knows(r) && Items.Get(r.Result).Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)).Take(90)
            : Recipes.List.Where(r => Kit.FamilyOf(r.Result) == _family.Selected - 1 && _bag.Knows(r)));
        if (_offers is null && _possible.ButtonPressed) all = all.Where(r => _bag.CanCraft(r, _near));
        var list = all.ToList();

        Clear(_results);
        foreach (var recipe in list)
        {
            var cell = new SlotButton();
            cell.Show(_materials.IconOf(recipe.Result), recipe.Count, RecipeTip(recipe), recipe == _chosen);
            // Ce qu'on ne peut pas encore fabriquer reste visible, mais éteint.
            cell.SelfModulate = cell.Modulate = _bag.CanCraft(recipe, _near) ? Colors.White : new Color(1, 1, 1, 0.38f);
            cell.Pressed += () => { _chosen = recipe; Refresh(); };
            _results.AddChild(cell);
        }
        if (_chosen is null || !list.Contains(_chosen)) _chosen = list.FirstOrDefault(r => _bag.CanCraft(r, _near)) ?? list.FirstOrDefault();
        Detail(_chosen);
    }

    /// <summary>Le catalogue créatif : un clic donne une pile entière.</summary>
    private void RefreshCatalogue(string wanted)
    {
        _bookTitle.Text = "Tous les objets";
        _possible.Visible = false;
        var items = wanted.Length > 0
            ? Items.List.Where(i => i.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)).Take(120)
            : Items.List.Where(i => Kit.FamilyOf(i.Id) == _family.Selected - 1);
        Clear(_results);
        foreach (var item in items)
        {
            var cell = new SlotButton();
            cell.Show(_materials.IconOf(item.Id), 1, Tip(item.Id), false);
            cell.Pressed += () =>
            {
                _bag.Add(item.Id, item.MaxStack);
                Refresh();
                Changed?.Invoke();
            };
            _results.AddChild(cell);
        }
        Clear(_detail);
        _detail.AddChild(new Label { Text = "Clic : ajouter au sac.\nMode créatif : rien ne s'épuise." });
    }

    private void Detail(Recipe? recipe)
    {
        Clear(_detail);
        if (recipe is null)
        {
            _detail.AddChild(new Label
            {
                Text = _search.Text.Length > 0 ? "Rien de ce nom-là pour l'instant." : "Récolte du bois pour découvrir\ntes premières recettes.",
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            return;
        }
        var name = new Label { Text = $"{Items.Get(recipe.Result).Name}  ×{recipe.Count}", ClipText = true };
        name.AddThemeFontSizeOverride("font_size", 17);
        name.AddThemeColorOverride("font_color", Theming.Turquoise);
        _detail.AddChild(name);
        foreach (var (item, count) in recipe.Needs)
        {
            var line = new HBoxContainer();
            line.AddChild(new TextureRect
            {
                Texture = _materials.IconOf(item), CustomMinimumSize = new Vector2(24, 24),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest,
            });
            var have = _bag.Count(item);
            var text = new Label { Text = $"{Items.Get(item).Name} : {Math.Min(have, 999)} / {count}" };
            text.AddThemeColorOverride("font_color", have >= count ? Theming.Cream : new Color("f08a98"));
            line.AddChild(text);
            _detail.AddChild(line);
        }
        if (recipe.Station != Station.Hand && !_near(recipe.Station))
        {
            var note = new Label { Text = recipe.Station == Station.Furnace ? "Approche-toi d'un four." : "Approche-toi d'un établi." };
            note.AddThemeColorOverride("font_color", Theming.Gold);
            _detail.AddChild(note);
        }
        var buttons = new HBoxContainer();
        _detail.AddChild(buttons);
        foreach (var (label, times) in new[] { ("Fabriquer", 1), ("×5", 5) })
        {
            var button = new Button
            {
                Text = label, Disabled = !_bag.CanCraft(recipe, _near), FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = times == 1 ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd,
            };
            button.Pressed += () =>
            {
                var made = 0;
                while (made < times && _bag.Craft(recipe, _near)) made++;
                if (made > 0 && recipe.Station == Station.Furnace) Cooked?.Invoke();
                Refresh();
                Changed?.Invoke();
                Traded?.Invoke();
            };
            buttons.AddChild(button);
        }
    }

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
