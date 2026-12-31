using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Viseur, barre de blocs et informations.</summary>
public sealed partial class Hud : CanvasLayer
{
    private readonly BlockMaterials _materials;
    private readonly Bag _bag;
    private readonly List<SlotButton> _hotbar = [];
    private InventoryPanel _inventory = null!;
    private readonly Label _debug = new() { Position = new Vector2(12, 8) };
    private readonly Label _notice = new() { Position = new Vector2(12, 34) };
    private readonly Label _name = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ProgressBar _progress = new() { ShowPercentage = false, Visible = false };

    private const int MiniSize = 160;
    private readonly TextureRect _mini = MapRect(MiniSize, MiniSize);
    private readonly PanelContainer _miniFrame = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly MapOverlay _miniOver = new();
    private readonly Label _way = new()
    {
        Visible = false, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(MiniSize, 0),
    };
    /// <summary>La grande carte et ses repères.</summary>
    public MapScreen? Map { get; set; }
    private readonly byte[] _miniPixels = new byte[MiniSize * MiniSize * 4];
    private readonly Gauge _sap = new(Gauge.Drop, new Color("9b6cff"));
    private readonly Label _gift = new();
    private readonly HBoxContainer _sapRow = new() { Visible = false, Alignment = BoxContainer.AlignmentMode.Center };
    private readonly VBoxContainer _trialBox = new() { Visible = false };
    private readonly ProgressBar _balance = new() { ShowPercentage = false, MaxValue = 1, CustomMinimumSize = new Vector2(320, 16) };
    private readonly Label _trialTime = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ColorRect _marker = new() { Size = new Vector2(8, 24), Color = new Color("38e8d0") };

    public Action<int>? ChestClicked, BagClicked;
    public Action? Traded, Cooked;
    private int _selected;

    private readonly Gauge _health = new(Gauge.Heart, new Color("ef5d73")), _food = new(Gauge.Berry, new Color("f2b64d")),
        _air = new(Gauge.Bubble, new Color("5cc4ff"));
    // La barre d'objets : ses cases, leurs écarts, et le bord autour. Les jauges prennent la même largeur.
    private const int BarWidth = Bag.HotbarSize * SlotButton.Side + (Bag.HotbarSize - 1) * 4 + 10;
    private (int Slot, string Name) _named = (-1, "");
    private Tween? _nameFade;
    private VBoxContainer _bottom = null!;
    private ProgressBar _glide = null!, _stamina = null!;

    public required Func<Station, bool> Near { get; init; }
    /// <summary>Le joueur jette des objets de cette case du sac.</summary>
    public Action<int, int>? Thrown;
    /// <summary>La case du sac sous la souris, ou -1.</summary>
    public int HoveredSlot => _inventory.HoveredSlot;
    public bool PanelOpen => _inventory.Visible || AltarOpen || BarterOpen || Chat.IsOpen || MapOpen;
    /// <summary>Le sac, un coffre ou l'autel : ce que la touche du sac referme.</summary>
    public bool BagOpen => _inventory.Visible || AltarOpen;
    public ChatPanel Chat { get; } = new(BarWidth);

    public Hud(BlockMaterials materials, Bag bag) => (_materials, _bag) = (materials, bag);

    public override void _Ready()
    {
        // Le thème ne traverse pas un CanvasLayer : on le pose ici.
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Theming.Build() };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var cross = new Label { Text = "+", MouseFilter = Control.MouseFilterEnum.Ignore };
        cross.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        cross.GrowHorizontal = cross.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(cross);
        root.AddChild(_debug);
        _friends.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _friends.GrowHorizontal = Control.GrowDirection.Begin;
        (_friends.OffsetRight, _friends.OffsetTop) = (-16, 16);
        _friends.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _friends.AddThemeConstantOverride("outline_size", 6);
        root.AddChild(_friends);
        (_guide.Position, _guide.CustomMinimumSize) = (new Vector2(16, 64), new Vector2(340, 0));
        _guide.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _guide.AddThemeColorOverride("font_color", Theming.Gold);
        _guide.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _guide.AddThemeConstantOverride("outline_size", 6);
        root.AddChild(_guide);
        _notice.AddThemeColorOverride("font_color", Theming.Turquoise);
        root.AddChild(_notice);
        BuildBossBar(root);

        _progress.AnchorLeft = _progress.AnchorRight = _progress.AnchorTop = _progress.AnchorBottom = 0.5f;
        (_progress.OffsetLeft, _progress.OffsetRight, _progress.OffsetTop, _progress.OffsetBottom) = (-40, 40, 18, 26);
        root.AddChild(_progress);

        var bottom = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        bottom.GrowHorizontal = Control.GrowDirection.Both;
        bottom.GrowVertical = Control.GrowDirection.Begin;
        bottom.OffsetBottom = -12;
        root.AddChild(bottom);
        _bottom = bottom;
        _name.AddThemeFontSizeOverride("font_size", 18);
        _name.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _name.AddThemeConstantOverride("outline_size", 7);
        _name.Modulate = new Color(1, 1, 1, 0);
        bottom.AddChild(_name);
        // Vie à gauche, ventre à droite ; au-dessus, la sève à gauche et l'air à droite.
        HBoxContainer Across(Control left, Control right)
        {
            var line = new HBoxContainer
            {
                CustomMinimumSize = new Vector2(BarWidth, 0), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            line.AddChild(left);
            line.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
            line.AddChild(right);
            return line;
        }
        _food.Mirrored = _air.Mirrored = true;
        _gift.AddThemeFontSizeOverride("font_size", 12);
        _gift.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _gift.AddThemeConstantOverride("outline_size", 5);
        _sapRow.Alignment = BoxContainer.AlignmentMode.Begin;
        _sapRow.AddChild(_sap);
        _sapRow.AddChild(_gift);
        bottom.AddChild(Across(_sapRow, _air));
        // Le vol plané qui reste (au-dessus des cœurs) et l'endurance (au-dessus du ventre) : deux petits traits.
        ProgressBar Trait(Color color, ProgressBar.FillModeEnum fill)
        {
            var trait = new ProgressBar
            {
                CustomMinimumSize = new Vector2(100, 5), MaxValue = 1, Step = 0, ShowPercentage = false, Visible = false,
                SizeFlagsVertical = Control.SizeFlags.ShrinkEnd, MouseFilter = Control.MouseFilterEnum.Ignore,
                FillMode = (int)fill,
            };
            trait.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color("05060f") });
            trait.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = color });
            return trait;
        }
        _glide = Trait(Theming.Turquoise, ProgressBar.FillModeEnum.BeginToEnd);
        _stamina = Trait(new Color("9be36b"), ProgressBar.FillModeEnum.EndToBegin);
        _instrument.AddThemeColorOverride("font_color", Theming.Gold);
        _instrument.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _instrument.AddThemeConstantOverride("outline_size", 6);
        bottom.AddChild(_instrument);
        bottom.AddChild(Across(_glide, _stamina));
        bottom.AddChild(Across(_health, _food));
        _xp.CustomMinimumSize = new Vector2(BarWidth, XpBar.Tall);
        bottom.AddChild(_xp);
        var frame = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", Theming.Slot(new Color("3b4478"), new Color(0.05f, 0.06f, 0.13f, 0.7f), 5));
        bottom.AddChild(frame);
        var bar = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.AddThemeConstantOverride("separation", 4);
        frame.AddChild(bar);
        for (var i = 0; i < Bag.HotbarSize; i++)
        {
            var cell = new SlotButton { MouseFilter = Control.MouseFilterEnum.Ignore, Number = i + 1 };
            bar.AddChild(cell);
            _hotbar.Add(cell);
        }

        BuildMaps(root);
        root.AddChild(Chat);

        _trialBox.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _trialBox.GrowHorizontal = Control.GrowDirection.Both;
        _trialBox.OffsetTop = 90;
        _trialBox.AddChild(_trialTime);
        _trialBox.AddChild(_balance);
        _balance.AddChild(_marker);
        root.AddChild(_trialBox);
        AddAwards(root);

        // Par-dessus tout le reste.
        _inventory = new InventoryPanel(_materials, _bag, Near)
        {
            ChestClicked = slot => ChestClicked?.Invoke(slot),
            BagClicked = index => BagClicked?.Invoke(index),
            Changed = Refresh,
            Traded = () => Traded?.Invoke(),
            Cooked = () => Cooked?.Invoke(),
            Thrown = (slot, count) => Thrown?.Invoke(slot, count),
        };
        root.AddChild(_inventory);
        AddAltar(root);
        AddBarter(root);
    }

    /// <summary>L'apparence du joueur, montrée dans son sac.</summary>
    public void SetAppearance(int look) => _inventory.Look = look;

    public void SetSap(Magic magic)
    {
        _sapRow.Visible = magic.Any;
        if (!magic.Any) return;
        _sap.Set(magic.Sap / Magic.MaxSap);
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
        _miniFrame.AddThemeStyleboxOverride("panel", Theming.Panel(Theming.Turquoise, 3));
        _miniFrame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        _miniFrame.GrowHorizontal = _miniFrame.GrowVertical = Control.GrowDirection.Begin;
        _miniFrame.OffsetLeft = _miniFrame.OffsetRight = _miniFrame.OffsetTop = _miniFrame.OffsetBottom = -12;
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        _mini.AddChild(_miniOver);
        box.AddChild(_mini);
        _way.AddThemeFontSizeOverride("font_size", 12);
        box.AddChild(_way);
        _miniFrame.AddChild(box);
        root.AddChild(_miniFrame);
    }

    private readonly Label _guide = new() { MouseFilter = Control.MouseFilterEnum.Ignore };

    /// <summary>La prochaine étape des premiers pas, ou null.</summary>
    public void SetGuide(string? step)
    {
        _guide.Visible = step is not null;
        if (step is not null && _guide.Text != step) _guide.Text = step;
    }

    public bool MapOpen => Map is { IsOpen: true };
    public bool MinimapVisible { set => _miniFrame.Visible = value; }

    public void DrawMaps(WorldMap map, Vector3 player, float yaw, IReadOnlyList<MapMark> places, WaypointBook book)
    {
        // La grande carte la remplace : elle ne doit pas dépasser par-dessus.
        _miniFrame.Modulate = new Color(1, 1, 1, MapOpen ? 0 : 1);
        if (!_miniFrame.Visible) return;
        const int size = MiniSize;
        var pixels = _miniPixels;
        double x = player.X, z = player.Z;
        map.Render(pixels, size, x, z, 1);
        foreach (var mark in places)
        {
            // Un repère trop loin reste collé au bord, dans la bonne direction.
            var px = size / 2 + (int)(mark.X - x);
            var py = size / 2 + (int)(mark.Z - z);
            Dot(Math.Clamp(px, 3, size - 4), Math.Clamp(py, 3, size - 4), 2, mark.Color);
        }
        // Le joueur et la direction de son regard.
        for (var step = 3; step <= 8; step++)
            Dot(size / 2 - (int)Math.Round(Math.Sin(yaw) * step), size / 2 - (int)Math.Round(Math.Cos(yaw) * step), 0, Colors.White);
        Dot(size / 2, size / 2, 2, Colors.White);

        var image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, pixels);
        if (_mini.Texture is ImageTexture texture) texture.Update(image);
        else _mini.Texture = ImageTexture.CreateFromImage(image);

        // Nos repères proches, puis la boussole vers celui qu'on suit.
        var target = book.Target;
        var centre = new Vector2(size / 2, size / 2);
        _miniOver.Pins.Clear();
        _miniOver.Arrow = null;
        foreach (var w in book.All)
            if (w.Id != target?.Id && Compass.Place(w.X - x, w.Z - z, 1, size, 8) is { Inside: true } near)
                _miniOver.Pins.Add(new(centre + new Vector2((float)near.X, (float)near.Y), MapScreen.Color(w.Color), false, null));
        _way.Visible = target is not null;
        if (target is not null)
        {
            var color = places.FirstOrDefault(p => p.Id == target.Id)?.Color ?? MapScreen.Color(target.Color);
            var (px, py, inside) = Compass.Place(target.X - x, target.Z - z, 1, size, 12);
            var way = new Vector2((float)px, (float)py);
            if (inside) _miniOver.Pins.Add(new(centre + way, color, true, null));
            else _miniOver.Arrow = (centre + way, way.Normalized(), color);
            _way.Text = $"{Compass.Distance(target.X - x, target.Z - z)} m · {target.Name}";
            _way.AddThemeColorOverride("font_color", color.Lightened(0.3f));
        }
        _miniOver.QueueRedraw();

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
    }

    private readonly Label _friends = new() { Visible = false };

    /// <summary>La liste des amis (touche Tab), ou null pour la cacher.</summary>
    public void SetFriends(string? text)
    {
        _friends.Visible = text is not null;
        if (text is not null) _friends.Text = text;
    }

    /// <summary>En créatif : pas de jauges, et le livre devient le catalogue de tout.</summary>
    public bool Creative
    {
        set
        {
            _inventory.Creative = value;
            _health.Visible = _food.Visible = _xp.Visible = !value;
        }
    }

    /// <summary>Ce qui reste du vol plané (1 : plein, la barre se cache).</summary>
    public void SetGlide(double left)
    {
        _glide.Visible = left < 1;
        _glide.Value = left;
    }

    /// <summary>Ce qui reste d'endurance pour courir (1 : plein, la barre se cache).</summary>
    private readonly Label _instrument = new() { HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };

    /// <summary>La ligne de la boussole ou du sablier, au-dessus de la barre.</summary>
    public void SetInstrument(string? text)
    {
        _instrument.Visible = text is not null;
        if (text is not null && _instrument.Text != text) _instrument.Text = text;
    }

    public void SetStamina(double left)
    {
        _stamina.Visible = left < 1;
        _stamina.Value = left;
    }

    private readonly VBoxContainer _boss = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
    private readonly Label _bossName = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly ProgressBar _bossLife = new()
    {
        CustomMinimumSize = new Vector2(420, 14), MaxValue = 1, Step = 0, ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private void BuildBossBar(Control root)
    {
        _boss.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _boss.GrowHorizontal = Control.GrowDirection.Both;
        _boss.OffsetTop = 20;
        _bossName.AddThemeFontSizeOverride("font_size", 18);
        _bossName.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        _bossName.AddThemeConstantOverride("outline_size", 7);
        _bossLife.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color("1a1230") });
        _bossLife.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color("ef5d73") });
        _boss.AddChild(_bossName);
        _boss.AddChild(_bossLife);
        root.AddChild(_boss);
    }

    /// <summary>Le nom, la vie et la phase du boss ; null pour retirer la barre.</summary>
    public void SetBoss(string? name, float vigor, int phase)
    {
        _boss.Visible = name is not null;
        if (name is null) return;
        _bossName.Text = $"{name} — phase {phase} sur 3";
        _bossLife.Value = vigor;
    }

    public void SetVitals(Vitals vitals)
    {
        _health.Set(vitals.Health / Vitals.Max);
        _food.Set(vitals.Food / Vitals.Max);
        _air.Set(vitals.Air / vitals.MaxAir);
        _air.Visible = vitals.Air < vitals.MaxAir;
    }

    /// <summary>À appeler après tout changement du sac.</summary>
    public void Refresh()
    {
        for (var i = 0; i < _hotbar.Count; i++)
        {
            var stack = _bag.Slots[i];
            _hotbar[i].Show(stack is null ? null : _materials.IconOf(stack.Item), stack?.Count ?? 0, "", i == _selected,
                stack is null ? 1 : Durability.Left(stack.Item, stack.Wear, stack.Enchant), stack is { Enchant: not 0 });
        }
        ShowName(_bag.Slots[_selected] is { } held ? Items.Get(held.Item).Name : "");
        _inventory.Refresh();
        _altar.Refresh();
    }

    /// <summary>Le nom de l'objet tenu apparaît quand on en change, puis s'efface.</summary>
    private void ShowName(string name)
    {
        if (_named == (_selected, name) || !IsInsideTree()) return;
        _named = (_selected, name);
        _name.Text = name;
        _nameFade?.Kill();
        _name.Modulate = Colors.White;
        _nameFade = CreateTween();
        _nameFade.TweenInterval(2);
        _nameFade.TweenProperty(_name, "modulate:a", 0f, 0.6);
    }

    /// <summary>Montre un coffre à la place du livre de recettes, ou null pour revenir au livre.</summary>
    public void ShowChest(Stack?[]? slots) => _inventory.ShowChest(slots);

    /// <summary>Les échanges d'un habitant prennent la place du livre de recettes ; null les retire.</summary>
    public void ShowOffers(string? who, IReadOnlyList<Recipe>? offers, People? people = null) =>
        _inventory.ShowOffers(who, offers, people);

    public void TogglePanel()
    {
        _inventory.Open(!_inventory.Visible);
        // Le sac montre déjà la barre : celle du bas ne doit pas dépasser derrière.
        _bottom.Visible = !_inventory.Visible;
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

/// <summary>Une rangée de dix symboles en pixels : cœurs, baies, bulles ou gouttes de sève.</summary>
public sealed partial class Gauge : Control
{
    public static readonly string[] Heart =
        [".##...##.", "#oo#.#xx#", "#ooo#xxx#", "#oxxxxxx#", "#xxxxxxx#", ".#xxxxx#.", "..#xxx#..", "...#x#...", "....#...."];
    public static readonly string[] Berry =
        ["....##...", "...#gg#..", "..##g##..", ".#oo#xx#.", "#oxxxxxx#", "#xxxxxxx#", "#xxxxxxx#", ".#xxxxx#.", "..#####.."];
    public static readonly string[] Bubble =
        ["..#####..", ".#..xx.#.", "#.o....x#", "#o.....x#", "#......x#", "#.....xx#", "#....xx.#", ".#..xx.#.", "..#####.."];

    public static readonly string[] Drop =
        ["....#....", "...#x#...", "...#x#...", "..#oxx#..", ".#oxxxx#.", ".#oxxxx#.", ".#xxxxx#.", "..#xxx#..", "...###..."];

    /// <summary>Se vide par la gauche, pour les jauges du côté droit.</summary>
    public bool Mirrored;

    private const int Pixel = 2;
    private readonly string[] _shape;
    private readonly Color _color;
    private int _halves = -1;

    public Gauge(string[] shape, Color color)
    {
        (_shape, _color) = (shape, color);
        CustomMinimumSize = new Vector2(10 * 9 * Pixel + 9, 9 * Pixel);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Set(double part)
    {
        var halves = (int)Math.Ceiling(Math.Clamp(part, 0, 1) * 20);
        if (halves == _halves) return;
        _halves = halves;
        QueueRedraw();
    }

    public override void _Draw()
    {
        for (var k = 0; k < 10; k++)
        for (var y = 0; y < 9; y++)
        for (var x = 0; x < 9; x++)
        {
            var c = _shape[y][x];
            if (c == '.') continue;
            // La moitié pleine est du côté d'où la jauge se remplit.
            var full = _halves >= k * 2 + 2 || _halves == k * 2 + 1 && (Mirrored ? x > 3 : x < 5);
            var color = c == '#' ? new Color("12091a")
                : !full ? new Color(0.13f, 0.12f, 0.22f, 0.9f)
                : c == 'o' ? _color.Lightened(0.55f) : c == 'g' ? new Color("7fd65a") : _color;
            DrawRect(new Rect2((Mirrored ? 9 - k : k) * (9 * Pixel + 1) + x * Pixel, y * Pixel, Pixel, Pixel), color);
        }
    }
}

/// <summary>Style commun de l'interface : nuit profonde, liserés turquoise et or, texte crème.</summary>
public static class Theming
{
    public static readonly Color Turquoise = new("38e8d0");
    public static readonly Color Cream = new("f5ecd9");
    public static readonly Color Gold = new("f2c46d");

    public static StyleBoxFlat Panel(Color border, int margin)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0.07f, 0.08f, 0.17f, 0.85f), BorderColor = border };
        box.SetBorderWidthAll(2);
                box.SetContentMarginAll(margin);
        return box;
    }

    /// <summary>Une case en creux.</summary>
    public static StyleBoxFlat Slot(Color border, Color fill, int margin = 6)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(2);
        box.BorderWidthTop = 3;
        box.AntiAliasing = false;
        box.SetContentMarginAll(margin);
        return box;
    }

    /// <summary>Une fenêtre qui flotte au-dessus du jeu.</summary>
    public static StyleBoxFlat Window()
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color("1d1e22f2"), BorderColor = new Color("3d3f45"), AntiAliasing = false,
            ShadowColor = new Color(0, 0, 0, 0.5f), ShadowSize = 1, ShadowOffset = new Vector2(7, 7),
        };
        box.SetBorderWidthAll(2);
        box.SetContentMarginAll(18);
        return box;
    }

    public static Label Title(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", Gold);
        return label;
    }

    public static Theme Build()
    {
        // La police en pixels partout, même là où le thème n'arrive pas (affichage en jeu, bulles).
        ThemeDB.FallbackFont = PixelUi.Font;
        var theme = new Theme { DefaultFont = PixelUi.Font, DefaultFontSize = 16 };
        theme.SetColor("font_color", "Label", Cream);
        theme.SetColor("font_shadow_color", "Label", new Color(0, 0, 0, 0.35f));
        theme.SetColor("font_color", "Button", Cream);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_disabled_color", "Button", new Color("77797f"));
        foreach (var type in (string[])["Button", "OptionButton"])
        {
            theme.SetStylebox("normal", type, PixelUi.Button(PixelUi.Dark, PixelUi.DarkTop));
            theme.SetStylebox("hover", type, PixelUi.Button(PixelUi.Green, PixelUi.GreenTop));
            theme.SetStylebox("pressed", type, PixelUi.Button(new Color("2f6d3f"), PixelUi.GreenTop, 2));
            theme.SetStylebox("disabled", type, PixelUi.Button(new Color("232427"), PixelUi.Dark, 2));
            theme.SetStylebox("focus", type, new StyleBoxEmpty());
        }
        theme.SetColor("font_color", "LineEdit", Cream);
        theme.SetStylebox("normal", "LineEdit", Slot(new Color("55575e"), new Color("101114"), 9));
        theme.SetStylebox("focus", "LineEdit", Slot(Turquoise, new Color(0, 0, 0, 0), 9));
        theme.SetStylebox("panel", "TooltipPanel", Slot(Turquoise, new Color("141519f8"), 10));
        UiStyle.Complete(theme);
        return theme;
    }
}
