using Godot;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>
/// La discussion, en bas à gauche. Fermée, les derniers messages restent quelques secondes puis s'effacent ;
/// ouverte (Entrée), on voit tout l'historique et on écrit. Rien n'est gardé une fois la partie quittée.
/// </summary>
public sealed partial class ChatPanel : Control
{
    private const double Shown = 8, Fading = 1.5;
    private const int Kept = 100, RecentLines = 8;
    private static readonly Color[] Names =
    [
        new("f2c46d"), new("38e8d0"), new("ff8fb1"), new("9be36b"),
        new("7fb2ff"), new("c79bff"), new("ff9a5c"), new("f2f27a"),
    ];

    private readonly PanelContainer _panel = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly VBoxContainer _lines = new()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill,
        Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore,
    };
    private readonly LineEdit _input = new()
    {
        PlaceholderText = "Message… (Échap : fermer)", MaxLength = Chat.MaxLength, ContextMenuEnabled = false,
    };
    private readonly List<(RichTextLabel Label, double Born)> _history = [];
    private readonly ChatRecall _recall = new();
    private readonly StyleBoxFlat _back = Background(0.55f), _none = Background(0), _behindLine = Background(0.4f);
    private readonly float _barWidth;
    private double _now;
    private int _toBottom;

    public bool IsOpen { get; private set; }
    /// <summary>Le joueur a validé un message.</summary>
    public Action<string>? Send;
    public Action? Closed;

    public ChatPanel(float barWidth) => _barWidth = barWidth;

    private static StyleBoxFlat Background(float alpha)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, alpha), AntiAliasing = false };
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (6, 6, 2, 2);
        return box;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AnchorTop = box.AnchorBottom = 1;
        box.GrowVertical = GrowDirection.Begin;
        AddChild(box);
        _lines.AddThemeConstantOverride("separation", 2);
        _scroll.AddChild(_lines);
        _panel.AddChild(_scroll);
        box.AddChild(_panel);
        box.AddChild(_input);
        Resized += Place;
        Place();
        Apply();

        void Place()
        {
            // La place libre à gauche de la barre d'objets ; trop étroite, on passe au-dessus des jauges.
            var free = (Size.X - _barWidth) / 2 - 24;
            var above = free < 260;
            var width = above ? Math.Min(420, Size.X - 24) : Math.Min(440, free);
            _scroll.CustomMinimumSize = new Vector2(width - 12, Math.Clamp(Size.Y * 0.4f, 120, 320));
            box.OffsetLeft = 12;
            box.OffsetRight = 12 + width;
            box.OffsetTop = box.OffsetBottom = above ? -180 : -12;
            _toBottom = 3;
        }
    }

    public void Add(ChatLine line)
    {
        var label = new RichTextLabel
        {
            FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeFontSizeOverride("normal_font_size", 16);
        label.AddThemeStyleboxOverride("normal", IsOpen ? _none : _behindLine);
        // AddText n'interprète aucune balise : un message ne peut pas changer l'affichage.
        if (line.IsSystem) label.PushColor(new Color("aab0c0"));
        else
        {
            label.PushColor(Names[line.From % Names.Length]);
            label.AddText($"{line.Name} : ");
            label.Pop();
            label.PushColor(Theming.Cream);
        }
        label.AddText(line.Text);
        label.Pop();

        var bar = _scroll.GetVScrollBar();
        // Si l'on est remonté lire, un nouveau message ne fait pas redescendre.
        if (!IsOpen || bar.Value >= bar.MaxValue - bar.Page - 4) _toBottom = 3;
        _lines.AddChild(label);
        _history.Add((label, _now));
        if (_history.Count > Kept)
        {
            _history[0].Label.QueueFree();
            _history.RemoveAt(0);
        }
        Fade();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        _input.Text = "";
        _recall.Rewind();
        Apply();
        _input.GrabFocus();
        _input.Edit();
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _input.ReleaseFocus();
        Apply();
        Closed?.Invoke();
    }

    private void Apply()
    {
        _input.Visible = IsOpen;
        _panel.AddThemeStyleboxOverride("panel", IsOpen ? _back : _none);
        _scroll.VerticalScrollMode = IsOpen ? ScrollContainer.ScrollMode.Auto : ScrollContainer.ScrollMode.ShowNever;
        _scroll.MouseFilter = IsOpen ? MouseFilterEnum.Pass : MouseFilterEnum.Ignore;
        foreach (var (label, _) in _history) label.AddThemeStyleboxOverride("normal", IsOpen ? _none : _behindLine);
        _toBottom = 3;
        Fade();
    }

    private void Fade()
    {
        for (var i = 0; i < _history.Count; i++)
        {
            var (label, born) = _history[i];
            var left = i < _history.Count - RecentLines ? 0 : Math.Clamp((born + Shown - _now) / Fading, 0, 1);
            label.Visible = IsOpen || left > 0;
            label.Modulate = new Color(1, 1, 1, IsOpen ? 1 : (float)left);
        }
    }

    public override void _Process(double delta)
    {
        _now += delta;
        Fade();
        // La hauteur des lignes n'est connue qu'après leur mise en page : on insiste quelques images.
        if (!IsOpen) _toBottom = 1;
        if (_toBottom <= 0) return;
        _toBottom--;
        _scroll.ScrollVertical = (int)_scroll.GetVScrollBar().MaxValue;
    }

    /// <summary>Ouverte, la discussion prend Entrée, Échap, les flèches et la molette avant le jeu.</summary>
    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel)
        {
            if (wheel.Pressed) _scroll.ScrollVertical += wheel.ButtonIndex == MouseButton.WheelUp ? -40 : 40;
        }
        else if (e is InputEventKey { Pressed: true } key)
        {
            switch (key.Keycode)
            {
                case Key.Escape: Close(); break;
                case Key.Enter or Key.KpEnter when !key.Echo:
                    if (Chat.Clean(_input.Text) is { } text)
                    {
                        _recall.Add(text);
                        Send?.Invoke(text);
                    }
                    Close();
                    break;
                case Key.Up: Recall(_recall.Previous(_input.Text)); break;
                case Key.Down: Recall(_recall.Next(_input.Text)); break;
                case Key.Pageup: _scroll.ScrollVertical -= (int)_scroll.Size.Y - 20; break;
                case Key.Pagedown: _scroll.ScrollVertical += (int)_scroll.Size.Y - 20; break;
                // Tab ferait sortir du champ.
                case Key.Tab: break;
                default: return;
            }
        }
        else return;
        GetViewport().SetInputAsHandled();

        void Recall(string text)
        {
            _input.Text = text;
            _input.CaretColumn = text.Length;
        }
    }
}
