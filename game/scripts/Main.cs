using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Menus et démarrage. Voir <see cref="AutoCapture"/> pour les options de test.</summary>
public sealed partial class Main : Node
{
    private readonly CanvasLayer _menu = new() { Layer = 10 };
    private BlockMaterials _materials = null!;
    private Game? _game;
    private int _radius = 8;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetWindow().Theme = Theming.Build();
        _materials = new BlockMaterials();
        AddChild(_menu);

        var args = AutoCapture.Parse(OS.GetCmdlineUserArgs());
        if (args is null) ShowMenu();
        else if (args.Menu)
        {
            ShowMenu();
            CaptureMenu(args.Capture);
        }
        else
        {
            var game = Start(args.World, args.Seed, args.Radius);
            if (game is not null) AddChild(new AutoCapture(game, args));
            else GetTree().Quit(1);
        }
    }

    private async void CaptureMenu(string path)
    {
        await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
        var error = GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"RESULTAT menu={error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    private Game? Start(string worldName, long? seed, int radius)
    {
        World world;
        try
        {
            var folder = ProjectSettings.GlobalizePath($"user://worlds/{worldName}");
            var storage = WorldStorage.OpenOrCreate(folder, seed ?? (long)((ulong)GD.Randi() << 32 | GD.Randi()));
            world = new World(storage.Meta.Seed, storage);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            GD.PushError(e.Message);
            ShowMenu($"Impossible d'ouvrir le monde : {e.Message}");
            return null;
        }
        _game = new Game(world, _materials, radius);
        AddChild(_game);
        return _game;
    }

    private void ShowMenu(string? message = null)
    {
        ClearMenu();
        var inGame = _game is not null;
        if (inGame) _game!.Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var background = new ColorRect { Color = inGame ? new Color(0, 0, 0, 0.45f) : new Color("10132b") };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(background);

        var box = new VBoxContainer { CustomMinimumSize = new Vector2(340, 0) };
        box.AddThemeConstantOverride("separation", 10);
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = box.GrowVertical = Control.GrowDirection.Both;
        _menu.AddChild(box);

        var title = new Label { Text = "Lumera", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 56);
        title.AddThemeColorOverride("font_color", Theming.Turquoise);
        box.AddChild(title);
        if (message is not null)
            box.AddChild(new Label { Text = message, AutowrapMode = TextServer.AutowrapMode.WordSmart });

        AddButton(box, inGame ? "Reprendre" : "Jouer", () =>
        {
            if (_game is null && Start("monde", null, _radius) is null) return;
            ClearMenu();
            _game!.Paused = false;
            Input.MouseMode = Input.MouseModeEnum.Captured;
        });

        var label = new Label { Text = $"Distance d'affichage : {_radius}", HorizontalAlignment = HorizontalAlignment.Center };
        var slider = new HSlider { MinValue = 3, MaxValue = 14, Value = _radius };
        slider.ValueChanged += value =>
        {
            _radius = (int)value;
            label.Text = $"Distance d'affichage : {_radius}";
            if (_game is not null) _game.Radius = _radius;
        };
        box.AddChild(label);
        box.AddChild(slider);

        AddButton(box, inGame ? "Sauvegarder et quitter" : "Quitter", Quit);
        box.AddChild(new Label
        {
            Text = "ZQSD : avancer · Espace : sauter · Maj : courir\nClic gauche : casser · Clic droit : poser\nMolette ou 1-9 : bloc · F : voler (C : descendre) · Échap : menu",
            HorizontalAlignment = HorizontalAlignment.Center,
        });
    }

    private static void AddButton(Container box, string text, Action action)
    {
        var button = new Button { Text = text };
        button.Pressed += action;
        box.AddChild(button);
    }

    private void ClearMenu()
    {
        foreach (var child in _menu.GetChildren()) child.QueueFree();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_game is null || e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.Escape)
        {
            if (!_game.Paused) ShowMenu();
            else
            {
                ClearMenu();
                _game.Paused = false;
                Input.MouseMode = Input.MouseModeEnum.Captured;
            }
        }
        else if (key.Keycode == Key.F11)
        {
            var window = GetWindow();
            window.Mode = window.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
    }

    private void Quit()
    {
        _game?.Save();
        GetTree().Quit();
    }
}
