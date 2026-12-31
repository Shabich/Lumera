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
    /// <summary>Le décor 3D de l'accueil : gardé d'un écran à l'autre, pour que l'animation continue.</summary>
    private Diorama? _diorama;
    private BlockMaterials _materials = null!;
    private Game? _game;
    private Settings _settings = new();
    // Jamais le nom de l'ordinateur ou de l'utilisateur : le joueur choisit ce que les autres voient.
    private string _playerName = Settings.DefaultName;
    private bool _onHome, _onOptions;
    /// <summary>L'action qui attend sa nouvelle touche.</summary>
    private Act? _rebinding;
    private string _address = "";
    private string _code = "";
    private Relay? _relay;
    private NetPaths? _paths;
    /// <summary>Avec quelle identité on a rejoint (les essais à deux en créent une pour l'invité).</summary>
    private Identity? _guestIdentity;
    private Task<ClientSession>? _connecting;
    private ClientSession? _joining;
    private double _joinWait;
    private AutoCapture.Options? _auto;
    private Identity _identity = null!;
    private string _password = "";
    private readonly System.Net.Http.HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(5) };
    private Task<AvailableUpdate?>? _checking;
    private Task<string>? _installing;
    private CancellationTokenSource? _stopInstall;
    private long _received, _expected, _resumed, _measured;
    private ulong _receivingSince;
    private ProgressBar? _installBar;
    private Label? _installText;
    private AvailableUpdate? _update;
    private bool _autoUpdate;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetWindow().Theme = Theming.Build();
        _settings = Settings.Load(SettingsFile);
        GetWindow().SizeChanged += ApplySharpness;
        _playerName = _settings.Name;
        _materials = new BlockMaterials(_settings.TextureSize);
        ApplyMotion();
        // Avant le premier bouton : il faut l'entendre naître.
        AddChild(new UiSounds { Volume = () => _settings.Effects / 100f });
        AddChild(_menu);
        _identity = Identity.LoadOrCreate(Path.Combine(DataFolder, "identity.key"));

        var args = AutoCapture.Parse(OS.GetCmdlineUserArgs());
        LoadProfile(args is not null);
        if (args?.Trials is not null)
        {
            // Rien du joueur n'est lu ni écrit par les essais, et ils se font en silence.
            Pointer.TrialFolder = Path.Combine(Path.GetTempPath(), "lumera-essais");
            if (Directory.Exists(Pointer.TrialFolder)) Directory.Delete(Pointer.TrialFolder, recursive: true);
            Directory.CreateDirectory(Pointer.TrialFolder);
            _settings = new Settings();
            AudioServer.SetBusMute(0, true);
        }
        // Pendant les essais automatiques, la musique ne joue que si on la demande (--musique=1).
        if (args is null || Argument("musique") is not null)
            AddChild(new MusicPlayer
            {
                Volume = () => _settings.Music / 100f,
                Mood = () => _game?.MusicMood() ?? Mood.Menu,
                Trace = args is not null,
            });
        _autoUpdate = OS.GetCmdlineUserArgs().Contains("--update=1");
        if (args is null) CheckForUpdate();
        if (args is null) StartOnlineIfFriends();
        if (args is null) ApplyWindow();
        if (args is null) ShowFirstScreen();
        else if (args.Menu)
        {
            ShowMenu();
            // --onglet=son : ouvrir un onglet précis des options.
            if (args.Settings) ShowOptions(Enum.TryParse<Tab>(Argument("onglet"), true, out var tab) ? tab : Tab.Graphismes);
            if (args.Controls) ShowControls();
            if (args.Worlds) ShowWorlds();
            if (args.NewWorld) ShowNewWorld();
            if (args.Skin) ShowSkin();
            if (args.Invite) ShowJoin();
            if (args.Profile) ShowCompanion();
            if (Argument("succes") == "2") ShowAchievements();
            if (args.Friends)
            {
                SelfTestArchive(args.Capture);
                ShowFriends();
            }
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
            var game = Start(args.World, args.Seed, args.Radius, args.Creative ? new WorldOptions(GameMode.Creatif) : null);
            if (game is null) GetTree().Quit(1);
            else
            {
                if (args.Host is not null) OpenToFriends(args.Host);
                AddChild(new AutoCapture(game, args));
                // --pause=1 : photographier l'écran de pause par-dessus le monde.
                if (Argument("pause") is not null) ShowMenu();
                if (Argument("succes") == "2") ShowAchievements();
            }
        }
    }

    private static string? Argument(string name) => OS.GetCmdlineUserArgs()
        .FirstOrDefault(a => a.StartsWith($"--{name}="))?.Split('=', 2)[1];

    /// <summary>Ouvre la partie en cours. Renvoie un message d'erreur, ou null.</summary>
    private string? OpenToFriends(string code)
    {
        try
        {
            var world = _game!.World;
            var relay = _relay ?? Watch(_game);
            var host = new HostSession(world, _playerName, code, IPAddress.Any, Protocol.DefaultPort,
                _identity, relay.Members, look: _settings.Look);
            _game.Join(host);
            relay.Start(host);
            return null;
        }
        catch (SocketException)
        {
            return $"Impossible d'ouvrir la partie : le port {Protocol.DefaultPort} est déjà utilisé.";
        }
    }

    private void Connect()
    {
        _onlineJoin = false;
        var (text, port) = Friends.Address(_address);
        // Deux fenêtres d'essai sur le même ordinateur ne doivent pas partager la même identité.
        _guestIdentity = _auto is null ? _identity : Identity.Create();
        _connecting = ClientSession.ConnectAsync(text, port, _code.ToUpperInvariant(), _playerName,
            _guestIdentity, look: _settings.Look);
        ShowWaiting("Connexion…", CancelJoin);
    }

    /// <summary>Un écran d'attente : rien d'autre à cliquer, pour ne pas lancer une seconde partie.</summary>
    private void ShowWaiting(string message, Action? cancel)
    {
        var box = Screen(message, 380);
        if (cancel is not null) AddButton(box, "Annuler", cancel);
    }

    private void CancelJoin()
    {
        // La connexion encore en route est fermée dès qu'elle aboutit.
        _connecting?.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully) t.Result.Dispose();
            else _ = t.Exception;
        });
        _connecting = null;
        _joining?.Dispose();
        _joining = null;
        ShowMenu();
    }

    private void Rename(string name)
    {
        _playerName = name.Length > Settings.MaxName ? name[..Settings.MaxName] : name;
        _settings = _settings with { Name = _playerName };
        _settings.Save(SettingsFile);
    }

    /// <summary>Demande à GitHub s'il existe une version plus récente. Sans Internet, rien ne se passe.</summary>
    private void CheckForUpdate()
    {
        // Depuis l'éditeur, il n'y a rien à remplacer.
        if (OS.HasFeature("editor")) return;
        Installer.Sweep(Installer.Target(OS.GetExecutablePath()));
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Lumera");
        // Une autre page peut servir aux essais : la signature reste exigée.
        var feed = OS.GetEnvironment("LUMERA_UPDATE_FEED") is { Length: > 0 } other ? other : Updates.Feed;
        _checking = Task.Run(() => Updates.Find(_http, feed, Updates.PublicKey, GameInfo.Version, Updates.AssetName));
    }

    /// <summary>Télécharge (les différences seulement si possible), vérifie et prépare.</summary>
    private void InstallUpdate()
    {
        if (_update is not { } update || _installing is not null) return;
        var target = Installer.Target(OS.GetExecutablePath());
        if (Installer.Problem(target) is { } problem)
        {
            ShowMenu(problem);
            return;
        }
        var work = Path.Combine(DataFolder, "maj");
        _stopInstall = new CancellationTokenSource();
        var stop = _stopInstall.Token;
        (_received, _expected, _resumed, _receivingSince) = (0, 0, -1, 0);
        _measured = 0;
        _installing = Task.Run(() => Installer.Prepare(_http, update, target, work, Updates.AssetName, (done, total) =>
        {
            Interlocked.Exchange(ref _expected, total);
            Interlocked.Exchange(ref _received, done);
        }, stop, note => GD.Print(note)));
        if (_game is null) ShowDownload(update.Version);
    }

    private void UpdateStep()
    {
        if (_checking is { IsCompleted: true } check)
        {
            _checking = null;
            if (!check.IsCompletedSuccessfully)
            {
                _ = check.Exception;
                return;
            }
            _update = check.Result;
            if (_update is null) return;
            if (_autoUpdate) InstallUpdate();
            else if (_onHome) ShowMenu();
        }
        if (_installing is { IsCompleted: false }) ShowProgress();
        if (_installing is { IsCompleted: true } install)
        {
            _installing = null;
            if (_stopInstall is { IsCancellationRequested: true })
            {
                _ = install.Exception;
                ShowMenu();
                return;
            }
            if (!install.IsCompletedSuccessfully)
            {
                ShowMenu($"Mise à jour impossible : {install.Exception?.InnerException?.Message}");
                return;
            }
            _game?.Save();
            CloseRelay();
            using var script = Installer.Start(Path.Combine(DataFolder, "maj"), System.Environment.ProcessId,
                install.Result, Installer.Target(OS.GetExecutablePath()), relaunch: true);
            GD.Print("RESULTAT mise à jour prête");
            GetTree().Quit();
        }
    }

    public override void _Process(double delta)
    {
        UpdateStep();
        OnlineStep();
        if (_connecting is { IsCompleted: true } task)
        {
            _connecting = null;
            if (task.IsCompletedSuccessfully) (_joining, _joinWait) = (task.Result, 0);
            else if (_onlineJoin) Fail(task.Exception?.InnerException is InvalidOperationException why ? why.Message : "Impossible de rejoindre la partie de ton ami.");
            else Fail("Impossible de joindre cet hôte. Vérifie l'adresse et que la partie est ouverte.");
        }

        if (_joining is { } client)
        {
            client.Poll(0);
            _joinWait += delta;
            if (client.Welcome is null && client.Ended is null && _joinWait > 15)
            {
                client.Dispose();
                _joining = null;
                Fail("L'hôte ne répond pas. Vérifiez que vous avez tous la même version du jeu.");
            }
            else if (client.Ended is { } refused)
            {
                _joining = null;
                // Par Internet, l'hôte coupe sans un mot qui n'est pas sur sa liste.
                Fail(_onlineJoin && client.Welcome is null && refused.StartsWith("La liaison")
                    ? "La partie de ton ami ne t'a pas laissé entrer : il faut qu'il ait accepté ta demande d'ami."
                    : refused);
            }
            else if (client.Welcome is { } welcome)
            {
                _joining = null;
                EnterAsGuest(client, welcome);
            }
        }

        RelayStep();
        WarnAboutFriendsGame();
    }

    /// <summary>La relève de l'hôte et le retour chez la bonne partie, pour le monde ouvert.</summary>
    private Relay Watch(Game game, Identity? identity = null)
    {
        var folder = game.World.Storage!.Folder;
        var members = new Members(MembersFile(folder));
        _paths = new NetPaths(IPAddress.Any, Protocol.DefaultPort)
        {
            Badge = () => _online!.Friends.Badge(_online.Online.UserId),
            Online = _online?.Online,
        };
        _relay = new Relay(game.World, identity ?? _identity, _playerName, _settings.Look, members, _paths,
            Path.Combine(folder, "releve.json"));
        _relay.Notice += game.Announce;
        _relay.Switched += game.Rejoin;
        _relay.SplitStarted += game.StartSplit;
        game.Provisional = () => _relay?.Provisional == true;
        return _relay;
    }

    private void RelayStep()
    {
        if (_game is null || _relay is null) return;
        _paths!.Online = _online?.Online;
        _relay.Update();
        _game.Frozen = _relay.Migrating;
        if (_relay.Lost is not { } reason) return;
        CloseGame();
        Fail(reason);
    }

    /// <summary>Sauvegarde, dit au revoir aux autres et ferme la partie.</summary>
    private void CloseGame()
    {
        _game?.Save();
        CloseRelay();
        _game?.QueueFree();
        _game = null;
        _soughtNote = "";
    }

    private void CloseRelay()
    {
        // La relève ferme aussi la session.
        if (_relay is not null) _relay.Dispose();
        else _game?.Session?.Dispose();
        _relay = null;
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
                welcome.WorldId, $"Rêve de {welcome.HostName}", welcome.Relief,
                options: welcome.Options);
            world = new World(storage.Meta.Seed, storage);
            client.Attach(world);
            if (client.Ended is null)
            {
                new Members(MembersFile(storage.Folder)).Merge(welcome.Members);
                if (_auto is null && _address.Length > 0) File.WriteAllText(AddressFile(storage.Folder), _address.Trim());
            }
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
        HideDiorama();
        _game = new Game(world, _materials, _auto?.Radius ?? _settings.Radius) { Arrival = spawn, Time = welcome.Time };
        AddChild(_game);
        Tune(_game);
        _game.Join(client);
        Watch(_game, _onlineJoin ? _identity : _guestIdentity).Start(client);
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
        Pointer.Mode = _game.InventoryOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    private async void CaptureMenu(string path)
    {
        await ToSignal(GetTree().CreateTimer(Argument("internet") is null ? 1.5 : 8), SceneTreeTimer.SignalName.Timeout);
        // Fenêtre cachée : sans ceci, on enregistrerait une image ancienne.
        RenderingServer.ForceDraw();
        var error = GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"RESULTAT menu={error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    private static string DataFolder => ProjectSettings.GlobalizePath("user://");
    private static string WorldsFolder => Path.Combine(DataFolder, "worlds");
    private static string MembersFile(string worldFolder) => Path.Combine(worldFolder, "members.json");
    /// <summary>Adresse du dernier hôte de ce monde. Reste sur cet ordinateur.</summary>
    private static string AddressFile(string worldFolder) => Path.Combine(worldFolder, "hote.txt");

    /// <summary>Les copies des mondes d'amis gardées sur cet ordinateur : on peut y jouer seul.</summary>
    private static IEnumerable<(string Folder, WorldMeta Meta)> Worlds() =>
        !Directory.Exists(WorldsFolder)
            ? []
            : Directory.GetDirectories(WorldsFolder)
                .Select(d => (Folder: Path.GetFileName(d)!, Meta: WorldStorage.ReadMeta(d)))
                .Where(w => w.Meta is not null)
                .Select(w => (w.Folder, w.Meta!));

    private Game? Start(string worldName, long? seed, int radius, WorldOptions? options = null)
    {
        World world;
        try
        {
            var folder = Path.Combine(WorldsFolder, worldName);
            var storage = WorldStorage.OpenOrCreate(folder, seed ?? (long)((ulong)GD.Randi() << 32 | GD.Randi()),
                options: options);
            world = new World(storage.Meta.Seed, storage);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            GD.PushError(e.Message);
            ShowMenu($"Impossible d'ouvrir le monde : {e.Message}");
            return null;
        }
        HideDiorama();
        _game = new Game(world, _materials, radius);
        AddChild(_game);
        Tune(_game);
        // Un monde qu'on hébergeait : la partie continue peut-être chez quelqu'un.
        if (File.Exists(Path.Combine(world.Storage!.Folder, "releve.json"))) Watch(_game);
        return _game;
    }

    /// <summary>Les réglages qui s'appliquent à une partie.</summary>
    private void Tune(Game game)
    {
        game.Minimap = _settings.Minimap;
        game.SetVolumes(_settings.Effects);
        game.Fov = _settings.Fov;
        game.Shadows = _settings.Shadows;
        game.ShowGuide = _settings.Guide;
        game.Appearance = _settings.Look;
        game.PlayerName = _playerName;
        game.Profile = _profile;
        game.Keys = Bindings.Load(_settings.Keys);
        game.MouseSpeed = _settings.Mouse / 100f;
    }

    private static string SettingsFile => Path.Combine(DataFolder, "settings.json");

    private void ApplyWindow()
    {
        var window = GetWindow();
        var full = window.Mode == Window.ModeEnum.Fullscreen;
        if (full != _settings.Fullscreen) window.Mode = _settings.Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
    }

    /// <summary>Sur un très grand écran, le monde est dessiné plus petit puis agrandi ; menus et textes restent nets.</summary>
    private void ApplySharpness()
    {
        var window = GetWindow();
        var scale = _settings.RenderScale(window.Size.X, window.Size.Y);
        window.Scaling3DScale = scale;
        // FSR coûte 1 à 2 ms par image : réservé aux forts agrandissements, où il se voit vraiment.
        window.Scaling3DMode = scale < 0.75f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
    }

    private void ApplyMotion()
    {
        ApplySharpness();
        _materials.Fine = _settings.Quality != Quality.Bas;
        _materials.Set("mouvement", _materials.Fine ? 1f : 0f);
        _materials.Set("effets", _materials.Fine ? 1f : 0f);
        _materials.UseReflections(_materials.Fine);
    }

    private void Apply(Settings settings)
    {
        var textures = settings.TextureSize != _settings.TextureSize;
        _settings = settings;
        settings.Save(SettingsFile);
        if (textures) _materials.Load(settings.TextureSize);
        ApplyWindow();
        ApplyMotion();
        if (_game is null) return;
        _game.Radius = settings.Radius;
        _game.Shadows = settings.Shadows;
        _game.Minimap = settings.Minimap;
        _game.ShowGuide = settings.Guide;
        _game.Redraw();
    }

    /// <summary>Le profil du compagnon : en 3D, son nom, et la libération.</summary>
    private void ShowCompanion(bool confirm = false)
    {
        var box = Screen("Mon compagnon", 440);

        var path = Path.Combine(DataFolder, "companion.json");
        var memories = File.Exists(path + ".souvenirs") ? File.ReadAllText(path + ".souvenirs").Trim() : "";
        if (CompanionData.Load(path) is not { } companion)
        {
            box.AddChild(new Label
            {
                Text = "Tu n'as pas encore de compagnon.\nCherche une fée-dragon (offre des baies)\nou un drake (offre une galette).",
                HorizontalAlignment = HorizontalAlignment.Center,
            });
        }
        else
        {
            box.AddChild(Preview(companion.Species, companion.Look));
            var model = Creatures.Get(companion.Species);
            box.AddChild(new Label { Text = model.Name, HorizontalAlignment = HorizontalAlignment.Center });
            var since = DateTimeOffset.FromUnixTimeMilliseconds(companion.BondedMs).LocalDateTime;
            box.AddChild(new Label
            {
                Text = $"Lien {companion.StrengthName}  {new string('●', companion.Strength)}{new string('○', 5 - companion.Strength)}\n" +
                       $"Ensemble depuis le {since:dd/MM/yyyy} · {(int)(companion.Seconds / 60)} min sur son dos",
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            var name = new LineEdit { Text = companion.Name, MaxLength = CompanionData.MaxName };
            name.TextChanged += text =>
            {
                if (text.Trim().Length > 0) ((CompanionData.Load(path) ?? companion) with { Name = text.Trim() }).Save(path);
            };
            box.AddChild(name);
            if (!confirm) AddButton(box, "Libérer…", () => ShowCompanion(true));
            else
            {
                box.AddChild(new Label
                {
                    Text = $"Libérer {companion.Name} ? Il retournera à la nature\net ne reviendra plus au sifflet.",
                    HorizontalAlignment = HorizontalAlignment.Center,
                });
                AddButton(box, "Oui, le libérer", () =>
                {
                    CompanionData.Release(path);
                    if (_game is null)
                    {
                        ShowCompanion();
                        return;
                    }
                    // En partie, on revient au monde pour le voir partir.
                    Resume();
                    _game.ForgetCompanion();
                });
                AddButton(box, "Non, le garder", () => ShowCompanion());
            }
        }
        if (memories.Length > 0)
            box.AddChild(new Label { Text = "Souvenirs : " + memories.Replace("\n", ", "), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        AddButton(box, "Retour", () =>
        {
            _game?.ReloadCompanion();
            ShowMenu();
        });
    }

    private static Control Preview(Species species, int variant = 0, Vector3? eye = null)
    {
        var container = new SubViewportContainer { CustomMinimumSize = new Vector2(420, 250), Stretch = true };
        var viewport = new SubViewport { OwnWorld3D = true, TransparentBg = true };
        container.AddChild(viewport);
        var pivot = new Turntable();
        pivot.AddChild(new CreatureView(species, variant: variant));
        viewport.AddChild(pivot);
        var camera = new Camera3D { Position = eye ?? new Vector3(0, 2.2f, 4.6f), RotationDegrees = new Vector3(-15, 0, 0), Fov = 45 };
        viewport.AddChild(camera);
        return container;
    }

    /// <summary>Test : le jeu exporté sait-il chiffrer puis relire une identité ?</summary>
    private void SelfTestArchive(string capture)
    {
        var file = capture + ".lumid";
        var target = capture + ".import";
        IdentityArchive.Export(DataFolder, file, "essai-essai");
        IdentityArchive.Import(target, file, "essai-essai");
        using var copy = Identity.LoadOrCreate(Path.Combine(target, "identity.key"));
        GD.Print($"RESULTAT archive={(copy.PublicKey == _identity.PublicKey ? "Ok" : "ECHEC")}");
        File.Delete(file);
        Directory.Delete(target, recursive: true);
    }

    private void PickFile(FileDialog.FileModeEnum mode, Func<string, string> action)
    {
        var dialog = new FileDialog
        {
            FileMode = mode,
            Access = FileDialog.AccessEnum.Filesystem,
            Filters = ["*.lumid ; Identité Lumera"],
            CurrentFile = "mon-identite.lumid",
            UseNativeDialog = true,
        };
        dialog.FileSelected += file =>
        {
            try { ShowIdentity(action(file)); }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                ShowIdentity(e.Message);
            }
        };
        _menu.AddChild(dialog);
        dialog.PopupCentered(new Vector2I(700, 500));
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
        _onHome = _onOptions = _onFriends = false;
        (_live, _fill) = (null, null);
        _rebinding = null;
        foreach (var child in _menu.GetChildren()) child.QueueFree();
    }

    /// <summary>Une partie commence : le décor de l'accueil s'en va.</summary>
    private void HideDiorama()
    {
        if (_diorama is null) return;
        RemoveChild(_diorama);
        _diorama.QueueFree();
        _diorama = null;
    }

    /// <summary>La touche pressée devient celle de l'action choisie ; Échap annule.</summary>
    public override void _Input(InputEvent e)
    {
        if (_rebinding is not { } act || e is not InputEventKey { Pressed: true, Echo: false } key) return;
        GetViewport().SetInputAsHandled();
        var code = (long)key.PhysicalKeycode;
        if (key.Keycode != Key.Escape && !Bindings.Reserved(code))
        {
            var keys = Bindings.Load(_settings.Keys);
            keys.Set(act, code);
            SaveKeys(keys);
        }
        ShowControls();
    }

    private void SaveKeys(Bindings keys)
    {
        _settings = _settings with { Keys = keys.Save() };
        _settings.Save(SettingsFile);
        if (_game is not null) _game.Keys = keys;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode == Key.F11)
        {
            var window = GetWindow();
            // F11 est retenu comme le réglage.
            Apply(_settings with { Fullscreen = window.Mode != Window.ModeEnum.Fullscreen });
            if (_onOptions) ShowOptions(_tab);
        }
        else if (_game is not null && key.Keycode == Key.Escape)
        {
            if (!_game.Paused && _game.InventoryOpen) _game.ToggleInventory();
            else if (!_game.Paused) ShowMenu();
            else
            {
                // Le compagnon a pu être renommé dans son profil.
                _game.ReloadCompanion();
                Resume();
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
    }

    /// <summary>Quitte la partie (sauvegardée) et revient à l'accueil.</summary>
    private void Leave()
    {
        CloseGame();
        ShowMenu();
    }

    public override void _ExitTree() => CloseOnline();

    private void Quit()
    {
        _game?.Save();
        CloseRelay();
        GetTree().Quit();
    }
}
