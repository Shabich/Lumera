using Godot;

namespace Lumera.Game;

/// <summary>Le reste du style : curseurs, barres de défilement, listes, traits. Complète <see cref="Theming"/>.</summary>
public static class UiStyle
{
    public static void Complete(Theme theme)
    {
        StyleBoxFlat Flat(string color, int radius, float margin = 0)
        {
            var box = new StyleBoxFlat { BgColor = new Color(color) };
            box.AntiAliasing = false;
            box.SetCornerRadiusAll(radius);
            box.SetContentMarginAll(margin);
            return box;
        }
        // Curseur : une rainure, la partie remplie, et un losange à attraper.
        theme.SetStylebox("slider", "HSlider", Flat("101114", 0, 4));
        theme.SetStylebox("grabber_area", "HSlider", Flat("3c8a50", 0, 4));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Flat("62c47a", 0, 4));
        theme.SetIcon("grabber", "HSlider", Diamond(Theming.Cream));
        theme.SetIcon("grabber_highlight", "HSlider", Diamond(Colors.White));

        foreach (var type in (string[])["VScrollBar", "HScrollBar"])
        {
            theme.SetStylebox("scroll", type, Flat("10111488", 0, 4));
            theme.SetStylebox("grabber", type, Flat("5a5c64", 0, 4));
            theme.SetStylebox("grabber_highlight", type, Flat("62c47a", 0, 4));
            theme.SetStylebox("grabber_pressed", type, Flat("62c47a", 0, 4));
        }
        theme.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color("3d3f45"), Thickness = 2 });
        theme.SetStylebox("panel", "PopupMenu", Theming.Slot(new Color("55575e"), new Color("1d1e22"), 8));
        theme.SetStylebox("hover", "PopupMenu", Flat("3c8a50", 0));
        theme.SetColor("font_color", "PopupMenu", Theming.Cream);
        theme.SetColor("font_placeholder_color", "LineEdit", new Color("8a8c92"));
        theme.SetColor("font_pressed_color", "Button", Colors.White);
        theme.SetColor("font_color", "CheckButton", Theming.Cream);
        // Interrupteur : turquoise à droite quand c'est oui, sombre à gauche quand c'est non.
        theme.SetIcon("checked", "CheckButton", Toggle(true));
        theme.SetIcon("unchecked", "CheckButton", Toggle(false));
        foreach (var state in (string[])["normal", "hover", "pressed", "hover_pressed", "focus", "disabled"])
            theme.SetStylebox(state, "CheckButton", new StyleBoxEmpty());
    }

    private static ImageTexture Toggle(bool on)
    {
        var image = Image.CreateEmpty(44, 22, false, Image.Format.Rgba8);
        image.FillRect(new Rect2I(0, 0, 44, 22), new Color(on ? "62c47a" : "5a5c64"));
        image.FillRect(new Rect2I(2, 2, 40, 18), new Color(on ? "3c8a50" : "101114"));
        image.FillRect(new Rect2I(on ? 24 : 4, 4, 16, 14), on ? Theming.Cream : new Color("8a8c92"));
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture Diamond(Color color)
    {
        const int side = 19, middle = side / 2;
        var image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (var y = 0; y < side; y++)
        for (var x = 0; x < side; x++)
        {
            var d = Math.Abs(x - middle) + Math.Abs(y - middle);
            if (d <= middle) image.SetPixel(x, y, d >= middle - 1 ? new Color("12091a") : color);
        }
        return ImageTexture.CreateFromImage(image);
    }
}

/// <summary>Les petits sons des boutons (survol et clic), fabriqués par le code.</summary>
public sealed partial class UiSounds : Node
{
    private const int Rate = 22050;
    private readonly AudioStreamPlayer _hover = new() { Stream = Blip(1250, 1400, 0.035, 0.09), MaxPolyphony = 3 };
    private readonly AudioStreamPlayer _click = new() { Stream = Blip(520, 880, 0.09, 0.25), MaxPolyphony = 3 };

    /// <summary>Le volume des sons, de 0 à 1.</summary>
    public required Func<float> Volume { get; init; }

    public override void _Ready()
    {
        AddChild(_hover);
        AddChild(_click);
        // Tous les boutons, présents et à venir, sans avoir à y penser écran par écran.
        GetTree().NodeAdded += Listen;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Listen;

    private void Listen(Node node)
    {
        if (node is not BaseButton button) return;
        button.MouseEntered += () => { if (!button.Disabled) Play(_hover); };
        button.Pressed += () => Play(_click);
    }

    private void Play(AudioStreamPlayer player)
    {
        var volume = Volume();
        // Un bouton « Quitter » peut fermer le jeu avant la fin : rien à jouer hors de l'arbre.
        if (volume <= 0 || !player.IsInsideTree()) return;
        player.VolumeDb = Mathf.LinearToDb(volume);
        player.Play();
    }

    /// <summary>Une note très courte qui glisse d'une hauteur à l'autre et s'éteint.</summary>
    private static AudioStreamWav Blip(double from, double to, double seconds, double loudness)
    {
        var count = (int)(seconds * Rate);
        var bytes = new byte[count * 2];
        double phase = 0;
        for (var i = 0; i < count; i++)
        {
            var t = i / (double)count;
            phase += Math.Tau * (from + (to - from) * t) / Rate;
            var fade = Math.Min(1, i / 40.0) * (1 - t) * (1 - t);
            var sample = (short)(Math.Sin(phase) * fade * loudness * short.MaxValue);
            (bytes[i * 2], bytes[i * 2 + 1]) = ((byte)sample, (byte)(sample >> 8));
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate };
    }
}
