using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Une case d'inventaire, avec sa fiche au survol.</summary>
public sealed partial class SlotButton : Button
{
    private readonly WearBar _wear = new();
    private readonly Glint _glint = new();
    public const int Side = 54;
    private readonly Label _count = new() { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right };
    private int _look = -1;

    /// <summary>Vrai dans le sac et le coffre : case grise en creux. Faux : la barre sombre du jeu.</summary>
    public bool Grey { get; init; }

    public SlotButton()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        ExpandIcon = true;
        IconAlignment = HorizontalAlignment.Center;
        TextureFilter = TextureFilterEnum.Nearest;
        FocusMode = FocusModeEnum.None;
        _count.AddThemeFontSizeOverride("font_size", 20);
        _count.AddThemeColorOverride("font_color", Colors.White);
        _count.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _count.AddThemeConstantOverride("outline_size", 5);
        _count.AnchorLeft = _count.AnchorRight = _count.AnchorTop = _count.AnchorBottom = 1;
        (_count.OffsetLeft, _count.OffsetRight, _count.OffsetTop, _count.OffsetBottom) = (-50, -3, -26, -1);
        _wear.AnchorRight = _wear.AnchorTop = _wear.AnchorBottom = 1;
        (_wear.OffsetLeft, _wear.OffsetRight, _wear.OffsetTop, _wear.OffsetBottom) = (7, -7, -9, -4);
        _glint.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_glint);
        AddChild(_wear);
        AddChild(_count);
    }

    /// <summary>Le chiffre du clavier qui choisit cette case ; 0 : aucun.</summary>
    public int Number
    {
        init
        {
            var label = new Label { Text = value.ToString(), MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(5, 2) };
            label.AddThemeFontSizeOverride("font_size", 12);
            label.AddThemeColorOverride("font_color", new Color("aab0da"));
            label.AddThemeColorOverride("font_outline_color", new Color("05060f"));
            label.AddThemeConstantOverride("outline_size", 4);
            AddChild(label);
        }
    }

    /// <summary>La couleur du chiffre : rouge quand il en manque.</summary>
    public Color CountColor { set => _count.AddThemeColorOverride("font_color", value); }

    /// <param name="left">Ce qu'il reste à l'arme ou à l'outil, de 0 à 1 ; 1 : pas de barre.</param>
    public void Show(Texture2D? icon, int count, string tip, bool selected, float left = 1, bool enchanted = false)
    {
        _wear.Left = left;
        _glint.Visible = enchanted;
        Icon = icon;
        TextureFilter = BlockMaterials.FilterFor(icon);
        // Le filtre ne concerne que l'image : les chiffres restent nets.
        _count.TextureFilter = TextureFilterEnum.Nearest;
        _count.Text = count > 1 ? count.ToString() : "";
        TooltipText = tip;
        var look = selected ? 1 : 0;
        if (look == _look) return;
        _look = look;
        if (Grey)
        {
            AddThemeStyleboxOverride("normal", PixelUi.GreySlot(new Color(selected ? "d8c265" : "8b8b8b")));
            AddThemeStyleboxOverride("hover", PixelUi.GreySlot(new Color("c4c4c4")));
            AddThemeStyleboxOverride("pressed", PixelUi.GreySlot(new Color("d8c265")));
            AddThemeStyleboxOverride("disabled", PixelUi.GreySlot(new Color("8b8b8b")));
            return;
        }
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
            role.AddThemeFontSizeOverride("font_size", 14);
            role.AddThemeColorOverride("font_color", Theming.Cream);
            box.AddChild(role);
        }
        // Le reste : ce que l'objet rend, ce qui manque.
        foreach (var line in lines.Skip(2))
        {
            var more = new Label { Text = line };
            more.AddThemeFontSizeOverride("font_size", 14);
            more.AddThemeColorOverride("font_color", line.StartsWith("Il te manque") ? new Color("f08a98")
                : line.StartsWith("Enchantement") ? new Color("c9a2ff") : Theming.Gold);
            box.AddChild(more);
        }
        return box;
    }
}

/// <summary>La flèche entre les ingrédients et le résultat.</summary>
public sealed partial class Arrow : Control
{
    public Arrow()
    {
        CustomMinimumSize = new Vector2(44, 34);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var color = new Color("8b8b8b");
        DrawRect(new Rect2(0, 12, 26, 10), color);
        DrawColoredPolygon([new(26, 0), new(44, 17), new(26, 34)], color);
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
    private readonly Label _bagTitle = Heading("Inventaire"), _bookTitle = Heading("Livre de recettes"), _hint = new();
    private readonly HBoxContainer _wearer = new();
    private readonly Portrait _portrait = new() { CustomMinimumSize = new Vector2(132, 170) };
    private readonly List<(IReadOnlyList<int> Family, SlotButton Cell)> _worn = [];
    private readonly SlotButton[] _needs = new SlotButton[4];
    private readonly SlotButton _result = new() { Grey = true };
    private readonly LineEdit _search = new() { PlaceholderText = "Chercher…", ClearButtonEnabled = true };
    private readonly OptionButton _family = new() { FocusMode = FocusModeEnum.None };
    private readonly CheckButton _possible = new() { Text = "Faisables seulement", FocusMode = FocusModeEnum.None };
    private readonly GridContainer _results = new() { Columns = 6 };
    private readonly VBoxContainer _detail = new() { CustomMinimumSize = new Vector2(250, 78) };
    private readonly WearBar _cursorWear = new() { Position = new Vector2(3, 34), Size = new Vector2(34, 5) };
    private readonly TextureRect _cursor = new()
    {
        CustomMinimumSize = new Vector2(40, 40), Size = new Vector2(40, 40), MouseFilter = MouseFilterEnum.Ignore,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest, Visible = false,
    };
    private Stack?[]? _chest;
    private IReadOnlyList<Recipe>? _offers;
    /// <summary>Le peuple avec qui l'on échange : un échange, c'est l'aider.</summary>
    private People? _people;
    private Recipe? _chosen;
    private int _picked = -1;

    public bool Creative { get; set; }
    public int Selected { get; set; }
    /// <summary>L'apparence du joueur, pour son portrait.</summary>
    public int Look { get; set; }
    public Action<int>? ChestClicked, BagClicked;
    public Action<int, int>? Thrown;
    private PanelContainer _left = null!;
    private int _hovered = -1, _pressed = -1;
    private Vector2 _pressedAt;
    private MouseButton _button;
    /// <summary>La case du sac sous la souris, ou -1.</summary>
    public int HoveredSlot => Visible && !_search.HasFocus() ? _hovered : -1;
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
        // Sur le gris clair, le texte est sombre.
        var theme = Theming.Build();
        theme.SetColor("font_color", "Label", PixelUi.Ink);
        theme.SetColor("font_shadow_color", "Label", Colors.Transparent);
        foreach (var state in (string[])["font_color", "font_pressed_color", "font_hover_color", "font_hover_pressed_color"])
            theme.SetColor(state, "CheckButton", PixelUi.Ink);
        Theme = theme;

        var centre = new CenterContainer();
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centre);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 18);
        centre.AddChild(row);

        var left = new PanelContainer { TextureFilter = TextureFilterEnum.Nearest, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        left.AddThemeStyleboxOverride("panel", PixelUi.GreyPanel());
        row.AddChild(left);
        _left = left;
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        left.AddChild(column);

        column.AddChild(_chestPart);
        _chestPart.AddThemeConstantOverride("separation", 6);
        _chestPart.AddChild(Heading("Coffre"));
        var chestGrid = Grid();
        _chestPart.AddChild(chestGrid);
        for (var i = 0; i < Chunk.ChestSlots; i++)
        {
            var slot = i;
            var cell = new SlotButton { Grey = true };
            cell.Pressed += () => ChestClicked?.Invoke(slot);
            chestGrid.AddChild(cell);
            _chestSlots.Add(cell);
        }

        BuildWearer();
        column.AddChild(_wearer);

        column.AddChild(_bagTitle);
        var main = Grid();
        column.AddChild(main);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        var bar = Grid();
        column.AddChild(bar);
        for (var i = 0; i < Bag.Size; i++)
        {
            var index = i;
            var cell = _slots[i] = i < Bag.HotbarSize ? new SlotButton { Grey = true, Number = i + 1 } : new SlotButton { Grey = true };
            cell.Pressed += () => Click(index);
            cell.MouseEntered += () => _hovered = index;
            cell.MouseExited += () => { if (_hovered == index) _hovered = -1; };
            cell.GuiInput += e =>
            {
                // Au relâchement sur la même case : sinon c'est un glissement, traité plus bas.
                if (e is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Right } up &&
                    new Rect2(Vector2.Zero, cell.Size).HasPoint(up.Position)) RightClick(index);
            };
            (i < Bag.HotbarSize ? bar : main).AddChild(cell);
        }
        _hint.AddThemeFontSizeOverride("font_size", 14);
        _hint.AddThemeColorOverride("font_color", new Color("5c5c5c"));
        column.AddChild(_hint);

        _book.AddThemeStyleboxOverride("panel", PixelUi.GreyPanel());
        (_book.TextureFilter, _book.SizeFlagsVertical) = (TextureFilterEnum.Nearest, SizeFlags.ShrinkCenter);
        row.AddChild(_book);
        var book = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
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
            CustomMinimumSize = new Vector2(360, 290),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        book.AddChild(scroll);
        _results.AddThemeConstantOverride("h_separation", 2);
        _results.AddThemeConstantOverride("v_separation", 2);
        scroll.AddChild(_results);

        AddChild(_cursor);
        _cursor.AddChild(_cursorWear);
    }

    /// <summary>Le haut du sac : ce qu'on porte, le veilleur, et la fabrication.</summary>
    private void BuildWearer()
    {
        _wearer.AddThemeConstantOverride("separation", 8);
        var worn = new GridContainer { Columns = 2, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        worn.AddThemeConstantOverride("h_separation", 4);
        worn.AddThemeConstantOverride("v_separation", 4);
        _wearer.AddChild(worn);
        // Seulement pour voir : ces objets agissent dès qu'ils sont dans le sac.
        // L'armure à gauche, les parures à droite.
        foreach (var family in Gear.Armors.Zip(Gear.Families, (armor, finery) => new[] { armor, finery }).SelectMany(pair => pair))
        {
            var cell = new SlotButton { Grey = true };
            worn.AddChild(cell);
            _worn.Add((family, cell));
        }
        var window = new PanelContainer();
        window.AddThemeStyleboxOverride("panel", PixelUi.GreySlot(new Color("101012")));
        _portrait.Turnable();
        window.AddChild(_portrait);
        _wearer.AddChild(window);

        var craft = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        craft.AddThemeConstantOverride("separation", 6);
        _wearer.AddChild(craft);
        craft.AddChild(Heading("Fabriquer"));
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        craft.AddChild(line);
        var square = new GridContainer { Columns = 2 };
        square.AddThemeConstantOverride("h_separation", 2);
        square.AddThemeConstantOverride("v_separation", 2);
        line.AddChild(square);
        for (var i = 0; i < _needs.Length; i++) square.AddChild(_needs[i] = new SlotButton { Grey = true });
        line.AddChild(new Arrow());
        _result.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _result.Pressed += () => { if (_chosen is not null) Make(_chosen, 1); };
        line.AddChild(_result);
        craft.AddChild(_detail);
    }

    private static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", PixelUi.Ink);
        return label;
    }

    private static GridContainer Grid()
    {
        var grid = new GridContainer { Columns = Bag.HotbarSize };
        grid.AddThemeConstantOverride("h_separation", 2);
        grid.AddThemeConstantOverride("v_separation", 2);
        return grid;
    }

    /// <summary>
    /// On cherche une recette : Échap ferme quand même le sac du premier coup, et un clic ailleurs quitte
    /// le champ (sinon la touche du sac s'écrirait dedans au lieu de le fermer).
    /// </summary>
    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } mouse) Drag(mouse);
        if (!_search.HasFocus()) return;
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape } ||
            e is InputEventMouseButton { Pressed: true } click && !_search.GetGlobalRect().HasPoint(click.Position))
            _search.ReleaseFocus();
    }

    /// <summary>Glisser ou cliquer hors des fenêtres jette : la pile au clic gauche, un seul au clic droit.</summary>
    private void Drag(InputEventMouseButton mouse)
    {
        var outside = !_left.GetGlobalRect().HasPoint(mouse.Position) &&
            !(_book.Visible && _book.GetGlobalRect().HasPoint(mouse.Position));
        var count = mouse.ButtonIndex == MouseButton.Left ? int.MaxValue : 1;
        var over = Array.FindIndex(_slots, s => s.IsVisibleInTree() && s.GetGlobalRect().HasPoint(mouse.Position));
        if (mouse.Pressed)
        {
            (_pressed, _pressedAt, _button) = (over >= 0 && _bag.Slots[over] is not null ? over : -1, mouse.Position, mouse.ButtonIndex);
            // Un objet en main, un clic à côté : il part.
            if (outside && _picked >= 0)
            {
                ThrowFrom(_picked, count);
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        var from = _picked >= 0 ? _picked : _pressed;
        var dragged = _pressed >= 0 && mouse.ButtonIndex == _button && mouse.Position.DistanceTo(_pressedAt) > 8;
        _pressed = -1;
        if (!dragged || from < 0) return;
        if (outside) ThrowFrom(from, count);
        // Glisser d'une case à une autre déplace, comme deux clics.
        else if (_chest is null && _picked < 0 && over >= 0 && over != from && mouse.ButtonIndex == MouseButton.Left)
        {
            _bag.Move(from, over);
            Refresh();
            Changed?.Invoke();
        }
    }

    private void ThrowFrom(int slot, int count)
    {
        Thrown?.Invoke(slot, count);
        if (_bag.Slots[slot] is null) _picked = -1;
        Refresh();
        Changed?.Invoke();
    }

    public override void _Process(double delta)
    {
        if (_cursor.Visible) _cursor.Position = GetLocalMousePosition() - new Vector2(20, 20);
    }

    public void ShowChest(Stack?[]? slots)
    {
        _chest = slots;
        if (!IsNodeReady()) return;
        _chestPart.Visible = _bagTitle.Visible = slots is not null;
        _book.Visible = _wearer.Visible = slots is null;
    }

    public void ShowOffers(string? who, IReadOnlyList<Recipe>? offers, People? people = null)
    {
        _offers = offers;
        _people = people;
        _chosen = null;
        _bookTitle.Text = who ?? "Livre de recettes";
    }

    public void Open(bool open)
    {
        Visible = open;
        _picked = _pressed = _hovered = -1;
        if (open)
        {
            _search.Text = "";
            _bagTitle.Visible = _chest is not null;
        }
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

    internal static string Tip(int item, int wear = 0, int enchant = 0)
    {
        var info = Items.Get(item);
        var tip = $"{info.Name}\n{info.Role}";
        if (Durability.MaxUses(item, enchant) is > 0 and var max) tip += $"\nUtilisations : {max - wear} / {max}";
        foreach (var (kind, level) in Enchants.Of(enchant))
            tip += $"\nEnchantement : {Enchants.Name(kind)} {Enchants.Roman(level)}";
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
        cell.Show(stack is null ? null : materials.IconOf(stack.Item), stack?.Count ?? 0, stack is null ? "" : Tip(stack.Item, stack.Wear, stack.Enchant), selected,
            stack is null ? 1 : Durability.Left(stack.Item, stack.Wear, stack.Enchant), stack is { Enchant: not 0 });

    public void Refresh()
    {
        if (!Visible) { _cursor.Visible = false; return; }
        _portrait.Show(Look, Worn.Of(Gear.Of(_bag.Slots)).Code);
        for (var i = 0; i < _slots.Length; i++) Fill(_slots[i], _materials, i == _picked ? null : _bag.Slots[i], i == _picked);
        var held = _picked >= 0 ? _bag.Slots[_picked] : null;
        _cursor.Visible = held is not null;
        if (held is not null)
        {
            _cursor.Texture = _materials.IconOf(held.Item);
            _cursor.TextureFilter = BlockMaterials.FilterFor(_cursor.Texture);
        }
        _cursorWear.Left = held is null ? 1 : Durability.Left(held.Item, held.Wear, held.Enchant);
        _hint.Text = _chest is not null
            ? "Clic : prendre dans le coffre, ou y ranger."
            : "Clic : prendre et poser · Clic droit : la moitié, puis un par un · Glisser dehors : jeter";
        if (_chest is not null)
        {
            for (var i = 0; i < _chestSlots.Count; i++) Fill(_chestSlots[i], _materials, _chest[i], false);
            return;
        }
        RefreshWorn();
        RefreshBook();
    }

    private void RefreshWorn()
    {
        foreach (var (family, cell) in _worn)
        {
            // La meilleure qu'on possède ; sinon, l'ombre de la plus simple.
            var item = family.LastOrDefault(i => _bag.Count(i) > 0, family[0]);
            var owned = _bag.Count(item) > 0;
            var info = Items.Get(item);
            cell.Show(_materials.IconOf(item), 1,
                $"{info.Name}\n{(owned ? info.Role : "Pas encore dans ton sac.")}", false);
            cell.SelfModulate = Colors.White;
            // Absent : seulement une ombre de l'objet.
            cell.AddThemeColorOverride("icon_normal_color", owned ? Colors.White : new Color(0, 0, 0, 0.28f));
            cell.AddThemeColorOverride("icon_hover_color", owned ? Colors.White : new Color(0, 0, 0, 0.28f));
        }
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
            var cell = new SlotButton { Grey = true };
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
            var cell = new SlotButton { Grey = true };
            cell.Show(_materials.IconOf(item.Id), 1, Tip(item.Id), false);
            cell.Pressed += () =>
            {
                _bag.Add(item.Id, item.MaxStack);
                Refresh();
                Changed?.Invoke();
            };
            _results.AddChild(cell);
        }
        _chosen = null;
        Craft(null);
        Clear(_detail);
        _detail.AddChild(new Label { Text = "Clic sur un objet : au sac.\nMode créatif : rien ne s'épuise." });
    }

    /// <summary>Les ingrédients dans les quatre cases, le résultat après la flèche.</summary>
    private void Craft(Recipe? recipe)
    {
        for (var i = 0; i < _needs.Length; i++)
        {
            var cell = _needs[i];
            if (recipe is null || i >= recipe.Needs.Count())
            {
                cell.Show(null, 0, "", false);
                continue;
            }
            var (item, count) = recipe.Needs.ElementAt(i);
            var have = _bag.Count(item);
            cell.Show(_materials.IconOf(item), count, $"{Items.Get(item).Name}\nTu en as {have}, il en faut {count}.", false);
            cell.CountColor = have >= count ? Colors.White : new Color("ff6b6b");
            cell.Modulate = have >= count ? Colors.White : new Color(1, 1, 1, 0.55f);
        }
        if (recipe is null) _result.Show(null, 0, "", false);
        else
        {
            _result.Show(_materials.IconOf(recipe.Result), recipe.Count, RecipeTip(recipe), false);
            _result.Modulate = _bag.CanCraft(recipe, _near) ? Colors.White : new Color(1, 1, 1, 0.45f);
        }
    }

    private void Make(Recipe recipe, int times)
    {
        var made = 0;
        while (made < times && _bag.Craft(recipe, _near)) made++;
        if (made == 0) return;
        if (_offers is not null && _people is { } helped) _bag.Helped.Add(helped);
        if (recipe.Station == Station.Furnace) Cooked?.Invoke();
        Refresh();
        Changed?.Invoke();
        Traded?.Invoke();
    }

    private void Detail(Recipe? recipe)
    {
        Craft(recipe);
        Clear(_detail);
        if (recipe is null)
        {
            _detail.AddChild(new Label
            {
                Text = _search.Text.Length > 0 ? "Rien de ce nom-là pour l'instant." : "Récolte du bois pour découvrir\ntes premières recettes.",
            });
            return;
        }
        var name = new Label { Text = $"{Items.Get(recipe.Result).Name}  ×{recipe.Count}", ClipText = true };
        _detail.AddChild(name);
        var note = new Label
        {
            Text = recipe.Station != Station.Hand && !_near(recipe.Station)
                ? recipe.Station == Station.Furnace ? "Approche-toi d'un four." : "Approche-toi d'un établi."
                : "",
        };
        note.AddThemeFontSizeOverride("font_size", 14);
        note.AddThemeColorOverride("font_color", new Color("8a2a10"));
        _detail.AddChild(note);
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        _detail.AddChild(buttons);
        foreach (var (label, times) in new[] { ("Fabriquer", 1), ("×5", 5) })
        {
            var button = new Button
            {
                Text = label, Disabled = !_bag.CanCraft(recipe, _near), FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = times == 1 ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd,
            };
            button.Pressed += () => Make(recipe, times);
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
