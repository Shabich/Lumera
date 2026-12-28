using Godot;
using System.Net;
using System.Net.Sockets;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Menus et démarrage. Voir <see cref="AutoCapture"/> pour les options de test.</summary>
public sealed partial class Main : Node
{
    private readonly CanvasLayer _menu = new() { Layer = 10 };
    private BlockMaterials _materials = null!;
    private Game? _game;
    private int _radius = 8;
    // Jamais le nom de l'ordinateur ou de l'utilisateur : le joueur choisit ce que les autres voient.
    private string _playerName = "Veilleur";
    private string _address = "";
    private string _code = "";
    private Task<ClientSession>? _connecting;
    private ClientSession? _joining;
    private AutoCapture.Options? _auto;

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
        else if (args.Join is not null)
        {
            _auto = args;
            (_address, _code, _playerName) = (args.Join, args.Code ?? "", "Invité d'essai");
            Connect();
        }
        else
        {
            var game = Start(args.World, args.Seed, args.Radius);
            if (game is null) GetTree().Quit(1);
            else
            {
                if (args.Host is not null) OpenToFriends(args.Host);
                AddChild(new AutoCapture(game, args));
            }
        }
    }

    /// <summary>Ouvre la partie en cours. Renvoie un message d'erreur, ou null.</summary>
    private string? OpenToFriends(string code)
    {
        try
        {
            var world = _game!.World;
            _game.Join(new HostSession(world, _playerName, code, IPAddress.Any, Protocol.DefaultPort));
            return null;
        }
        catch (SocketException)
        {
            return $"Impossible d'ouvrir la partie : le port {Protocol.DefaultPort} est déjà utilisé.";
        }
    }

    private void Connect()
    {
        // « adresse » ou « adresse:port »
        var text = _address.Trim();
        var port = Protocol.DefaultPort;
        var colon = text.LastIndexOf(':');
        if (colon > 0 && text.IndexOf(':') == colon && int.TryParse(text[(colon + 1)..], out var chosen))
            (text, port) = (text[..colon], chosen);
        _connecting = ClientSession.ConnectAsync(text, port, _code.ToUpperInvariant(), _playerName);
        ShowMenu("Connexion…");
    }

    public override void _Process(double delta)
    {
        if (_connecting is { IsCompleted: true } task)
        {
            _connecting = null;
            if (task.IsCompletedSuccessfully) _joining = task.Result;
            else Fail("Impossible de joindre cet hôte. Vérifie l'adresse et que la partie est ouverte.");
        }

        if (_joining is { } client)
        {
            client.Poll(0);
            if (client.Ended is { } refused)
            {
                _joining = null;
                Fail(refused);
            }
            else if (client.Welcome is { } welcome)
            {
                _joining = null;
                EnterAsGuest(client, welcome);
            }
        }

        if (_game?.Session is ClientSession { Ended: { } reason })
        {
            _game.Save();
            _game.QueueFree();
            _game = null;
            Fail(reason);
        }
    }

    private void Fail(string message)
    {
        if (_auto is not null)
        {
            GD.PushError(message);
            GetTree().Quit(1);
        }
        else ShowMenu(message);
    }

    private void EnterAsGuest(ClientSession client, Welcome welcome)
    {
        // L'invité garde sa copie : la même si ce monde est déjà là, sinon une nouvelle.
        World world;
        try
        {
            var folder = _auto is { World: not "test" }
                ? _auto.World
                : Worlds().FirstOrDefault(w => welcome.WorldId != "" && w.Meta.Id == welcome.WorldId).Folder
                  ?? $"ami-{welcome.WorldId}";
            var storage = WorldStorage.OpenOrCreate(Path.Combine(WorldsFolder, folder), welcome.Seed,
                welcome.WorldId, $"Rêve de {welcome.HostName}");
            world = new World(storage.Meta.Seed, storage);
            client.Attach(world);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            client.Dispose();
            Fail($"Impossible d'ouvrir ta copie du monde : {e.Message}");
            return;
        }
        if (client.Ended is { } refused)
        {
            client.Dispose();
            Fail(refused);
            return;
        }
        var spawn = new Vector3((float)welcome.X, (float)welcome.Y + 0.1f, (float)welcome.Z);
        _game = new Game(world, _materials, _auto?.Radius ?? _radius) { Arrival = spawn, Time = welcome.Time };
        AddChild(_game);
        _game.Join(client);
        if (_auto is null) Resume();
        else
        {
            ClearMenu();
            AddChild(new AutoCapture(_game, _auto));
        }
    }

    private void Resume()
    {
        ClearMenu();
        _game!.Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    private async void CaptureMenu(string path)
    {
        await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
        var error = GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"RESULTAT menu={error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    private static string WorldsFolder => ProjectSettings.GlobalizePath("user://worlds");

    /// <summary>Les copies des mondes d'amis gardées sur cet ordinateur : on peut y jouer seul.</summary>
    private static IEnumerable<(string Folder, WorldMeta Meta)> Worlds() =>
        !Directory.Exists(WorldsFolder)
            ? []
            : Directory.GetDirectories(WorldsFolder)
                .Select(d => (Folder: Path.GetFileName(d)!, Meta: WorldStorage.ReadMeta(d)))
                .Where(w => w.Meta is not null)
                .Select(w => (w.Folder, w.Meta!));

    private Game? Start(string worldName, long? seed, int radius)
    {
        World world;
        try
        {
            var folder = Path.Combine(WorldsFolder, worldName);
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
            Resume();
        });

        if (!inGame)
        {
            foreach (var (folder, meta) in Worlds().Where(w => w.Meta.Name != "").Take(4))
                AddButton(box, $"Jouer seul : {meta.Name}", () =>
                {
                    if (Start(folder, null, _radius) is not null) Resume();
                });
        }

        if (_game?.Session is HostSession host)
        {
            var addresses = string.Join("  ou  ", IP.GetLocalAddresses()
                .Where(a => a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254.")));
            box.AddChild(new Label
            {
                Text = $"Partie ouverte aux amis\nCode : {host.Code}\nAdresse sur ton réseau : {addresses}",
                HorizontalAlignment = HorizontalAlignment.Center,
            });
        }
        else if (_game?.Session is null)
        {
            AddField(box, "Ton nom de veilleur", _playerName, text => _playerName = text);
            if (inGame)
            {
                AddButton(box, "Ouvrir aux amis", () => ShowMenu(OpenToFriends(HostSession.NewCode())));
            }
            else
            {
                AddField(box, "Adresse de l'ami", _address, text => _address = text);
                AddField(box, "Code d'invitation", _code, text => _code = text);
                AddButton(box, "Rejoindre", () =>
                {
                    if (_connecting is null && _joining is null && _address.Trim().Length > 0) Connect();
                });
            }
        }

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

        AddButton(box, _game?.Session is ClientSession ? "Quitter la partie" : inGame ? "Sauvegarder et quitter" : "Quitter", Quit);
        box.AddChild(new Label
        {
            Text = "ZQSD : avancer · Espace : sauter · Maj : courir\nClic gauche maintenu : casser · Clic droit : poser, semer, ouvrir, manger\nMolette ou 1-9 : objet · E : sac et recettes · F : voler (C : descendre) · Échap : menu",
            HorizontalAlignment = HorizontalAlignment.Center,
        });
    }

    private static void AddField(Container box, string hint, string value, Action<string> changed)
    {
        var field = new LineEdit { PlaceholderText = hint, Text = value, Alignment = HorizontalAlignment.Center };
        field.TextChanged += text => changed(text);
        box.AddChild(field);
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
            if (!_game.Paused && _game.InventoryOpen) _game.ToggleInventory();
            else if (!_game.Paused) ShowMenu();
            else Resume();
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
