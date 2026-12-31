using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Le marchandage avec un Martelin : ses articles à gauche, avec quoi payer, combien on propose, et sa
/// réponse. L'échange passe par le sac d'un seul geste, comme une fabrication.
/// </summary>
public sealed partial class BarterPanel : Control
{
    private const int Width = 620;
    private static readonly Color Soft = new("5c5c5c"), Red = new("8a2a10"), Green = new("1f5c2e");

    private readonly BlockMaterials _materials;
    private readonly Bag _bag;
    private readonly Label _title = new(), _standing = Small(Soft), _asked = Small(PixelUi.Ink), _words = new(), _amount = new();
    private readonly GridContainer _wares = new() { Columns = 6 };
    private readonly GridContainer _pays = new() { Columns = 9 };
    private readonly TextureRect _wanted = Picture(), _given = Picture();
    private readonly Label _wantedName = Small(PixelUi.Ink);
    private readonly Button _propose = new() { Text = "Proposer", CustomMinimumSize = new Vector2(170, 44), FocusMode = FocusModeEnum.None };
    private readonly Button _agree = new() { CustomMinimumSize = new Vector2(230, 44), FocusMode = FocusModeEnum.None };

    private Barter _barter = null!;
    private Func<double> _now = () => 0;
    private int _city;
    private DwarfGoods _goods;
    private Ware? _ware;
    private int _pay, _count, _counter;

    /// <summary>Une affaire conclue (le sac a changé).</summary>
    public Action<Ware>? Traded;
    public Action<string>? Said;
    public Action? Closing;

    public BarterPanel(BlockMaterials materials, Bag bag)
    {
        (_materials, _bag) = (materials, bag);
        Visible = false;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(0.05f, 0.03f, 0.02f, 0.5f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);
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
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);

        _title.AddThemeFontSizeOverride("font_size", 22);
        column.AddChild(_title);
        column.AddChild(_standing);
        column.AddChild(_wares);

        var deal = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        deal.AddThemeConstantOverride("separation", 12);
        column.AddChild(deal);
        deal.AddChild(_wanted);
        _wantedName.CustomMinimumSize = new Vector2(190, 0);
        _wantedName.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        deal.AddChild(_wantedName);
        deal.AddChild(Step("-", -1));
        _amount.AddThemeFontSizeOverride("font_size", 26);
        _amount.CustomMinimumSize = new Vector2(60, 0);
        _amount.HorizontalAlignment = HorizontalAlignment.Center;
        deal.AddChild(_amount);
        deal.AddChild(Step("+", 1));
        deal.AddChild(_given);

        column.AddChild(new Label { Text = "Avec quoi paies-tu ?" });
        column.AddChild(_pays);
        _asked.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(_asked);
        _words.HorizontalAlignment = HorizontalAlignment.Center;
        _words.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _words.CustomMinimumSize = new Vector2(Width, 48);
        column.AddChild(_words);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        column.AddChild(buttons);
        PixelUi.MakeGreen(_propose);
        _propose.Pressed += () => Offer(_count);
        buttons.AddChild(_propose);
        PixelUi.MakeGreen(_agree);
        _agree.Pressed += () => Offer(_counter);
        buttons.AddChild(_agree);
        var close = new Button { Text = "Fermer", CustomMinimumSize = new Vector2(120, 44), FocusMode = FocusModeEnum.None };
        close.Pressed += () => Closing?.Invoke();
        buttons.AddChild(close);
    }

    private static TextureRect Picture() => new()
    {
        CustomMinimumSize = new Vector2(48, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.Nearest,
    };

    private static Label Small(Color color)
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button Step(string text, int by)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(40, 40), FocusMode = FocusModeEnum.None };
        button.Pressed += () => { _count = Math.Clamp(_count + by, 1, 999); _counter = 0; Refresh(); };
        return button;
    }

    public void Open(Barter barter, int city, DwarfGoods goods, string title, Func<double> now, Func<int?>? left = null)
    {
        (_barter, _city, _goods, _now, _left) = (barter, city, goods, now, left);
        _title.Text = title;
        Pick(Barter.Wares(goods)[0]);
        Speak("« Approche ! Regarde, touche pas, et fais-moi un prix honnête. »", PixelUi.Ink);
        Visible = true;
        Refresh();
    }

    private void Pick(Ware ware)
    {
        (_ware, _counter) = (ware, 0);
        var payments = Barter.Payments(_goods, ware.Item);
        // On garde sa monnaie si elle va encore ; sinon la première qu'on a dans le sac.
        if (!payments.Contains(_pay)) _pay = payments.FirstOrDefault(p => _bag.Count(p) > 0, payments[0]);
        _count = Asked();
    }

    private Func<int?>? _left;

    private int Asked() => _barter.Asked(_city, _goods, _ware!, _pay, _bag.Renown, _now(), _left?.Invoke());

    private void Speak(string words, Color color)
    {
        _words.Text = words;
        _words.AddThemeColorOverride("font_color", color);
    }

    private void Offer(int count)
    {
        if (_ware is not { } ware) return;
        if (_bag.Count(_pay) < count)
        {
            Speak($"Tu n'as que {_bag.Count(_pay)} × {Items.Get(_pay).Name}.", Red);
            return;
        }
        var answer = _barter.Offer(_city, _goods, ware, _pay, count, _bag.Renown, _now(), _left?.Invoke());
        _counter = 0;
        switch (answer.Verdict)
        {
            case Verdict.Conclu:
                if (!_bag.Craft(new Recipe(ware.Item, ware.Count, [(_pay, answer.Count)], Station.Hand), _ => true))
                {
                    Speak("Ton sac est plein : fais de la place.", Red);
                    break;
                }
                _barter.Sold(_city, _goods, ware, _now());
                _bag.Renown = Math.Min(999, _bag.Renown + 1);
                Speak(answer.Words, Green);
                _count = Asked();
                Traded?.Invoke(ware);
                break;
            case Verdict.ContreOffre:
                _counter = answer.Count;
                Speak($"{answer.Words} {answer.Count}, et c'est à toi.", PixelUi.Ink);
                break;
            default:
                Speak(answer.Words, Red);
                break;
        }
        Said?.Invoke(_words.Text);
        Refresh();
    }

    private void Refresh()
    {
        if (!Visible || _ware is not { } ware) return;
        var time = _now();
        var rank = Barter.Rank(_bag.Renown);
        var next = rank + 1 < Barter.Ranks.Length ? $" (encore {Barter.Ranks[rank + 1].From - _bag.Renown} affaires avant « {Barter.Ranks[rank + 1].Name} »)" : "";
        _standing.Text = (_left?.Invoke() is { } left ? $"En réserve : {left}   ·   " : "") +
            $"Humeur : {Barter.MoodName(_barter.Mood(_city, _goods, time))}   ·   Ta renommée : {Barter.Ranks[rank].Name}{next}";

        Clear(_wares);
        foreach (var w in Barter.Wares(_goods))
        {
            var known = _bag.Renown >= w.Renown;
            var cell = new SlotButton { Grey = true };
            cell.Show(_materials.IconOf(w.Item), w.Count,
                known ? $"{Items.Get(w.Item).Name}\n{Items.Get(w.Item).Role}" : $"{Items.Get(w.Item).Name}\nRéservé à qui est « {Barter.Ranks[Barter.Rank(w.Renown)].Name} ».", w == ware);
            cell.Modulate = known ? Colors.White : new Color(1, 1, 1, 0.35f);
            var chosen = w;
            cell.Pressed += () => { if (_bag.Renown >= chosen.Renown) { Pick(chosen); Refresh(); } };
            _wares.AddChild(cell);
        }
        Clear(_pays);
        foreach (var p in Barter.Payments(_goods, ware.Item))
        {
            var cell = new SlotButton { Grey = true };
            var have = _bag.Count(p);
            cell.Show(_materials.IconOf(p), have, $"{Items.Get(p).Name}\nTu en as {have}.", p == _pay);
            cell.Modulate = have > 0 ? Colors.White : new Color(1, 1, 1, 0.45f);
            var chosen = p;
            cell.Pressed += () => { (_pay, _counter) = (chosen, 0); _count = Asked(); Refresh(); };
            _pays.AddChild(cell);
        }

        _wanted.Texture = _materials.IconOf(ware.Item);
        _wantedName.Text = $"{ware.Count} × {Items.Get(ware.Item).Name}\ncontre";
        _given.Texture = _materials.IconOf(_pay);
        _amount.Text = _count.ToString();
        _asked.Text = $"Prix demandé : {Asked()} × {Items.Get(_pay).Name}. Tu en as {_bag.Count(_pay)}.";
        var sulking = _barter.Sulking(_city, _goods, time);
        _propose.Disabled = sulking;
        _agree.Visible = _counter > 0;
        _agree.Text = $"Accepter : {_counter}";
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
