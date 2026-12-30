using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// L'autel de Dorrun : le nom du dieu, l'objet présenté, les enchantements possibles,
/// l'offrande demandée et le bouton « Offrir ».
/// </summary>
public sealed partial class AltarPanel : Control
{
    private const int Width = 520;
    private static readonly Color Soft = new("5c5c5c"), Red = new("8a2a10"), Green = new("1f5c2e");

    private readonly BlockMaterials _materials;
    private readonly Bag _bag;
    private readonly SlotButton _item = new() { Grey = true };
    private readonly Label _itemName = new(), _itemState = Small(Soft);
    private readonly Dictionary<Enchantment, Button> _choices = [];
    private readonly Label _effect = Small(PixelUi.Ink), _condition = Small(Red), _title = new();
    private readonly HBoxContainer _offering = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly Button _offer = new() { Text = "Offrir", CustomMinimumSize = new Vector2(220, 46), FocusMode = FocusModeEnum.None };
    private Enchantment _chosen;
    private int _slot;

    /// <summary>Après une offrande : ce qui a été obtenu.</summary>
    public Action<string>? Offered;
    public Action? Closing;

    public AltarPanel(BlockMaterials materials, Bag bag)
    {
        (_materials, _bag) = (materials, bag);
        Visible = false;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0.02f, 0.03f, 0.09f, 0.55f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);
        // Comme dans le sac : texte sombre sur le gris clair.
        var theme = Theming.Build();
        theme.SetColor("font_color", "Label", PixelUi.Ink);
        theme.SetColor("font_shadow_color", "Label", Colors.Transparent);
        Theme = theme;

        var centre = new CenterContainer();
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(centre);
        var panel = new PanelContainer { TextureFilter = TextureFilterEnum.Nearest };
        panel.AddThemeStyleboxOverride("panel", PixelUi.GreyPanel());
        centre.AddChild(panel);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(Width, 0) };
        column.AddThemeConstantOverride("separation", 10);
        panel.AddChild(column);

        column.AddChild(Banner());

        var presented = new HBoxContainer();
        presented.AddThemeConstantOverride("separation", 12);
        column.AddChild(presented);
        presented.AddChild(_item);
        var words = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        presented.AddChild(words);
        _itemName.AddThemeFontSizeOverride("font_size", 18);
        words.AddChild(_itemName);
        words.AddChild(_itemState);

        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 10);
        column.AddChild(choices);
        foreach (var kind in Enchants.All)
        {
            var button = new Button
            {
                CustomMinimumSize = new Vector2(0, 62), SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None,
            };
            button.Pressed += () => { _chosen = kind; Refresh(); };
            choices.AddChild(button);
            _choices[kind] = button;
        }
        Centre(_effect);
        column.AddChild(_effect);

        // L'offrande, dans son creux.
        var tray = new PanelContainer();
        tray.AddThemeStyleboxOverride("panel", PixelUi.Bevel(new Color("aeaeae"), new Color("6a6a6a"), new Color("ffffff"), false, 10));
        column.AddChild(tray);
        var inside = new VBoxContainer();
        inside.AddThemeConstantOverride("separation", 8);
        tray.AddChild(inside);
        Centre(_title);
        inside.AddChild(_title);
        _offering.AddThemeConstantOverride("separation", 34);
        _offering.CustomMinimumSize = new Vector2(0, 100);
        inside.AddChild(_offering);
        Centre(_condition);
        inside.AddChild(_condition);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 14);
        column.AddChild(buttons);
        PixelUi.MakeGreen(_offer);
        _offer.AddThemeStyleboxOverride("disabled", PixelUi.Button(new Color("77787c"), new Color("8f9096")));
        _offer.AddThemeColorOverride("font_disabled_color", new Color("c9cacf"));
        _offer.Pressed += Offer;
        buttons.AddChild(_offer);
        var close = new Button { Text = "Fermer", CustomMinimumSize = new Vector2(120, 46), FocusMode = FocusModeEnum.None };
        close.Pressed += () => Closing?.Invoke();
        buttons.AddChild(close);
    }

    /// <summary>Le bandeau de pierre sombre : la tête du Dormeur et son nom.</summary>
    private Control Banner()
    {
        var banner = new PanelContainer();
        banner.AddThemeStyleboxOverride("panel", PixelUi.Bevel(new Color("2c2d31"), new Color("5a5c64"), new Color("101114"), true, 10));
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        banner.AddChild(row);
        TextureRect Head() => new()
        {
            Texture = _materials.IconOf(Items.ReliqueDorrun), CustomMinimumSize = new Vector2(48, 48),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.Nearest,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        row.AddChild(Head());
        var names = new VBoxContainer();
        names.AddThemeConstantOverride("separation", 0);
        row.AddChild(names);
        foreach (var (text, size, color) in new[] { ("Dorrun", 30, Theming.Gold), ("le Dormeur de pierre", 16, Theming.Turquoise) })
        {
            var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            names.AddChild(label);
        }
        var mirrored = Head();
        mirrored.FlipH = true;
        row.AddChild(mirrored);
        return banner;
    }

    private static Label Small(Color color)
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", 14);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static void Centre(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    /// <summary>Présente l'objet de cette case.</summary>
    public void Open(int slot)
    {
        _slot = slot;
        Visible = true;
        // D'abord un choix qui convient à l'objet.
        _chosen = _bag.Slots[slot] is { } stack && Enchants.Fits(stack.Item, Enchantment.CreuseMontagne)
            && Enchants.Level(stack.Enchant, Enchantment.CreuseMontagne) < Enchants.MaxLevel
            && Enchants.Level(stack.Enchant, Enchantment.Endurance) == 0
            ? Enchantment.CreuseMontagne : Enchantment.Endurance;
        Refresh();
    }

    private void Offer()
    {
        if (!Enchants.Offer(_bag, _slot, _chosen)) return;
        var stack = _bag.Slots[_slot]!;
        Offered?.Invoke($"Dorrun accorde « {Enchants.Name(_chosen)} {Enchants.Roman(Enchants.Level(stack.Enchant, _chosen))} ».");
    }

    public void Refresh()
    {
        if (!Visible) return;
        // L'objet a disparu (volé, brisé) : plus rien à présenter.
        if (_bag.Slots[_slot] is not { } stack || Durability.MaxUses(stack.Item) == 0)
        {
            Closing?.Invoke();
            return;
        }
        _item.Show(_materials.IconOf(stack.Item), 1, InventoryPanel.Tip(stack.Item, stack.Wear, stack.Enchant), false,
            Durability.Left(stack.Item, stack.Wear, stack.Enchant), stack.Enchant != 0);
        _itemName.Text = Items.Get(stack.Item).Name;
        var carried = Enchants.Of(stack.Enchant).Select(x => $"{Enchants.Name(x.Kind)} {Enchants.Roman(x.Level)}").ToList();
        _itemState.Text = carried.Count == 0 ? "Aucun enchantement (deux au plus)." : "Porte : " + string.Join(", ", carried);

        foreach (var (kind, button) in _choices)
        {
            var level = Enchants.Level(stack.Enchant, kind);
            var next = !Enchants.Fits(stack.Item, kind) ? "pioches seulement"
                : level >= Enchants.MaxLevel ? "au plus haut" : $"vers le niveau {Enchants.Roman(level + 1)}";
            button.Text = $"{Enchants.Name(kind)}\n{next}";
            button.Disabled = !Enchants.Fits(stack.Item, kind);
            var selected = kind == _chosen;
            var box = selected ? PixelUi.Button(new Color("4a3a6a"), new Color("c9a2ff")) : PixelUi.Button(PixelUi.Dark, PixelUi.DarkTop);
            button.AddThemeStyleboxOverride("normal", box);
            button.AddThemeStyleboxOverride("disabled", PixelUi.Button(new Color("8f9096"), new Color("a2a3a9")));
        }

        var current = Enchants.Level(stack.Enchant, _chosen);
        var wanted = Math.Min(current + 1, Enchants.MaxLevel);
        _effect.Text = $"Niveau {Enchants.Roman(wanted)} : {Enchants.Effect(_chosen, wanted)}";

        foreach (var child in _offering.GetChildren())
        {
            _offering.RemoveChild(child);
            child.QueueFree();
        }
        var full = current >= Enchants.MaxLevel;
        _title.Text = full ? "Plus rien à offrir" : "Offrande demandée";
        if (!full)
            foreach (var offering in Enchants.Cost(wanted))
                _offering.AddChild(Part(offering));

        var refusal = Enchants.Refusal(_bag, _slot, _chosen);
        _offer.Disabled = refusal is not null;
        _condition.Text = refusal ?? "Ce qui est donné à la montagne ne revient pas : l'enchantement est définitif.";
        _condition.AddThemeColorOverride("font_color", refusal is null ? Soft : Red);
        if (wanted == Enchants.MaxLevel && !full && _bag.Count(Items.ReliqueDorrun) == 0)
            _condition.Text = "Niveau III : les reliques de Dorrun ne sont pas encore trouvables. Leurs gardiens viendront plus tard.";
    }

    /// <summary>Un ingrédient de l'offrande : sa case, son nom, ce qu'on en a sur ce qu'il faut.</summary>
    private VBoxContainer Part(Offering offering)
    {
        var owned = offering.Owned(_bag);
        var part = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0) };
        part.AddThemeConstantOverride("separation", 2);
        // La variété qu'on a dans le sac, sinon celle des vallées.
        var shown = offering.Accepts.FirstOrDefault(i => _bag.Count(i) > 0,
            offering.Accepts.Count > 1 ? offering.Accepts[^2] : offering.Accepts[0]);
        var cell = new SlotButton { Grey = true, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        cell.Show(_materials.IconOf(shown), offering.Count, $"{offering.Name}\n" + (offering.Accepts.Count > 1
            ? "De n'importe quel pays. Se taille à l'établi." : Items.Get(shown).Role), false);
        part.AddChild(cell);
        var name = Small(PixelUi.Ink);
        name.Text = offering.Name;
        Centre(name);
        part.AddChild(name);
        var have = Small(owned >= offering.Count ? Green : Red);
        have.Text = $"Tu en as {owned} / {offering.Count}";
        Centre(have);
        part.AddChild(have);
        return part;
    }
}
