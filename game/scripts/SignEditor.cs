using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>La petite fenêtre pour écrire sur un panneau : Entrée pour valider, Échap pour renoncer.</summary>
public sealed partial class SignEditor : CanvasLayer
{
    private readonly LineEdit _line = new() { MaxLength = Signs.MaxLength, CustomMinimumSize = new Vector2(460, 0) };
    private Action<string>? _done;

    public bool IsOpen => Visible;
    public event Action? Closed;

    public override void _Ready()
    {
        Layer = 2;
        Visible = false;
        var root = new Control { Theme = Theming.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var centre = new CenterContainer();
        centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(centre);
        var panel = new PanelContainer();
        centre.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);
        box.AddChild(new Label { Text = "Que veux-tu écrire ?", HorizontalAlignment = HorizontalAlignment.Center });
        box.AddChild(_line);
        box.AddChild(new Label { Text = "Entrée : valider · Échap : renoncer", HorizontalAlignment = HorizontalAlignment.Center });
        _line.TextSubmitted += text =>
        {
            _done?.Invoke(text);
            Close();
        };
    }

    public void Open(string text, Action<string> done)
    {
        _done = done;
        Visible = true;
        _line.Text = text;
        _line.CaretColumn = text.Length;
        _line.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void Close()
    {
        Visible = false;
        _done = null;
        Closed?.Invoke();
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || e is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
