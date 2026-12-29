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
    private Settings _settings = new();
    // Jamais le nom de l'ordinateur ou de l'utilisateur : le joueur choisit ce que les autres voient.
    private string _playerName = "Veilleur";
    private string _address = "";
    private string _code = "";
    private Task<ClientSession>? _connecting;
    private ClientSession? _joining;
    private double _joinWait;
    private AutoCapture.Options? _auto;
    private Identity _identity = null!;
    private string _password = "";
    private readonly System.Net.Http.HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(5) };
    private Task<AvailableUpdate?>? _checking;
    private Task<string>? _installing;
    private AvailableUpdate? _update;
    private bool _autoUpdate;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false;
        GetWindow().Theme = Theming.Build();
        _settings = Settings.Load(SettingsFile);
        _materials = new BlockMaterials(_settings.TextureSize);
        ApplyMotion();
        AddChild(_menu);
        _identity = Identity.LoadOrCreate(Path.Combine(DataFolder, "identity.key"));

        var args = AutoCapture.Parse(OS.GetCmdlineUserArgs());
        _autoUpdate = OS.GetCmdlineUserArgs().Contains("--update=1");
        if (args is null) CheckForUpdate();
        if (args is null) ShowMenu();
        else if (args.Menu)
        {
            ShowMenu();
            if (args.Settings) ShowOptions();
            if (args.Profile) ShowCompanion();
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
            _game.Join(new HostSession(world, _playerName, code, IPAddress.Any, Protocol.DefaultPort,
                _identity, new Members(MembersFile(world.Storage!.Folder)), look: _settings.Look));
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
        // Deux fenêtres d'essai sur le même ordinateur ne doivent pas partager la même identité.
        _connecting = ClientSession.ConnectAsync(text, port, _code.ToUpperInvariant(), _playerName,
            _auto is null ? _identity : Identity.Create(), look: _settings.Look);
        ShowMenu("Connexion…");
    }

    /// <summary>Demande à GitHub s'il existe une version plus récente. Sans Internet, rien ne se passe.</summary>
    private void CheckForUpdate()
    {
        // Depuis l'éditeur, il n'y a rien à remplacer.
        if (OS.HasFeature("editor")) return;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Lumera");
        // Une autre page peut servir aux essais : la signature reste exigée.
        var feed = OS.GetEnvironment("LUMERA_UPDATE_FEED") is { Length: > 0 } other ? other : Updates.Feed;
        _checking = Task.Run(() => Updates.Find(_http, feed, Updates.PublicKey, GameInfo.Version, Updates.AssetName));
    }

    /// <summary>Télécharge, vérifie et décompresse.</summary>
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
        _installing = Task.Run(async () =>
        {
            var archive = Path.Combine(work, Updates.AssetName);
            await Updates.Download(_http, update, archive);
            return Installer.Unpack(archive, work);
        });
        ShowMenu($"Téléchargement de la version {update.Version}…");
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
            else if (_game is null && _connecting is null && _joining is null) ShowMenu();
        }
        if (_installing is { IsCompleted: true } install)
        {
            _installing = null;
            if (!install.IsCompletedSuccessfully)
            {
                ShowMenu($"Mise à jour impossible : {install.Exception?.InnerException?.Message}");
                return;
            }
            _game?.Save();
            using var script = Installer.Start(Path.Combine(DataFolder, "maj"), System.Environment.ProcessId,
                install.Result, Installer.Target(OS.GetExecutablePath()), relaunch: true);
            GD.Print("RESULTAT mise à jour prête");
            GetTree().Quit();
        }
    }

    public override void _Process(double delta)
    {
        UpdateStep();
        if (_connecting is { IsCompleted: true } task)
        {
            _connecting = null;
            if (task.IsCompletedSuccessfully) (_joining, _joinWait) = (task.Result, 0);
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
            if (client.Ended is null)
            {
                new Members(MembersFile(storage.Folder)).Merge(welcome.Members);
                if (_auto is null) File.WriteAllText(AddressFile(storage.Folder), _address.Trim());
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
        _game = new Game(world, _materials, _auto?.Radius ?? _settings.Radius) { Arrival = spawn, Time = welcome.Time };
        AddChild(_game);
        _game.Minimap = _settings.Minimap;
        _game.SetVolumes(_settings.Effects, _settings.Music);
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
        _game.Minimap = _settings.Minimap;
        _game.SetVolumes(_settings.Effects, _settings.Music);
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

        if (_update is { } update && _installing is null && !inGame)
            AddButton(box, $"Mettre à jour (version {update.Version}) et redémarrer", InstallUpdate);

        AddButton(box, inGame ? "Reprendre" : "Jouer", () =>
        {
            if (_game is null && Start("monde", null, _settings.Radius) is null) return;
            Resume();
        });

        if (!inGame)
        {
            foreach (var (folder, meta) in Worlds().Where(w => w.Meta.Name != "").Take(3))
            {
                var row = new HBoxContainer();
                box.AddChild(row);
                AddButton(row, $"Jouer seul : {meta.Name}", () =>
                {
                    if (Start(folder, null, _settings.Radius) is not null) Resume();
                });
                var addressFile = AddressFile(Path.Combine(WorldsFolder, folder));
                if (File.Exists(addressFile))
                    // Déjà membre : l'identité suffit, pas de code à retaper.
                    AddButton(row, "Rejoindre", () =>
                    {
                        if (_connecting is not null || _joining is not null) return;
                        (_address, _code) = (File.ReadAllText(addressFile), "");
                        Connect();
                    });
            }
        }
        AddButton(box, "Amis et identité", () => ShowFriends());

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

        AddButton(box, "Mon compagnon", () => ShowCompanion());
        AddButton(box, "Options graphiques", () => ShowOptions());

        AddButton(box, _game?.Session is ClientSession ? "Quitter la partie" : inGame ? "Sauvegarder et quitter" : "Quitter", Quit);
        box.AddChild(new Label
        {
            Text = "ZQSD : avancer · Espace : sauter (deux fois : voler ou redescendre) · Maj : courir\nClic gauche maintenu : casser · Clic droit : poser, semer, ouvrir, manger\nMolette ou 1-9 : objet · E : sac · M : carte · R : magie · G : siffler · X : descendre · F : voler (C : descendre) · Échap : menu",
            HorizontalAlignment = HorizontalAlignment.Center,
        });
    }

    private static string SettingsFile => Path.Combine(DataFolder, "settings.json");

    private void ApplyMotion()
    {
        _materials.Fine = _settings.Quality != Quality.Bas;
        _materials.Set("mouvement", _materials.Fine ? 1f : 0f);
        _materials.Set("effets", _materials.Fine ? 1f : 0f);
    }

    private void Apply(Settings settings)
    {
        var textures = settings.TextureSize != _settings.TextureSize;
        _settings = settings;
        settings.Save(SettingsFile);
        if (textures) _materials.Load(settings.TextureSize);
        ApplyMotion();
        if (_game is null) return;
        _game.Radius = settings.Radius;
        _game.Minimap = settings.Minimap;
        _game.Redraw();
    }

    private void ShowOptions()
    {
        ClearMenu();
        var background = new ColorRect { Color = _game is null ? new Color("10132b") : new Color(0, 0, 0, 0.6f) };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(background);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(380, 0) };
        box.AddThemeConstantOverride("separation", 10);
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = box.GrowVertical = Control.GrowDirection.Both;
        _menu.AddChild(box);

        void Choice(string title, (string Text, bool Chosen, Func<Settings> Pick)[] choices)
        {
            box.AddChild(new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center });
            var row = new HBoxContainer();
            box.AddChild(row);
            foreach (var (text, chosen, pick) in choices)
                AddButton(row, chosen ? $"● {text}" : text, () =>
                {
                    Apply(pick());
                    ShowOptions();
                });
        }
        Choice("Qualité", [.. new[] { (Quality.Bas, "Basse"), (Quality.Moyen, "Moyenne"), (Quality.Eleve, "Élevée") }
            .Select(q => (q.Item2, _settings.Quality == q.Item1, (Func<Settings>)(() => _settings.With(q.Item1))))]);
        Choice("Textures", [.. new[] { (1, "Unies"), (16, "16×16"), (32, "32×32") }
            .Select(t => (t.Item2, _settings.TextureSize == t.Item1,
                (Func<Settings>)(() => _settings with { TextureSize = t.Item1 })))]);
        Choice("Minicarte", [
            ("Affichée", _settings.Minimap, () => _settings with { Minimap = true }),
            ("Cachée", !_settings.Minimap, () => _settings with { Minimap = false }),
        ]);

        var label = new Label { Text = $"Distance d'affichage : {_settings.Radius}", HorizontalAlignment = HorizontalAlignment.Center };
        var slider = new HSlider { MinValue = Settings.MinRadius, MaxValue = Settings.MaxRadius, Value = _settings.Radius };
        slider.ValueChanged += value =>
        {
            _settings = _settings with { Radius = (int)value };
            _settings.Save(SettingsFile);
            label.Text = $"Distance d'affichage : {_settings.Radius}";
            if (_game is not null) _game.Radius = _settings.Radius;
        };
        box.AddChild(label);
        box.AddChild(slider);

        void Volume(string title, int current, Func<int, Settings> pick)
        {
            var text = new Label { Text = $"{title} : {current} %", HorizontalAlignment = HorizontalAlignment.Center };
            var bar = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = current };
            bar.ValueChanged += value =>
            {
                _settings = pick((int)value);
                _settings.Save(SettingsFile);
                text.Text = $"{title} : {(int)value} %";
                _game?.SetVolumes(_settings.Effects, _settings.Music);
            };
            box.AddChild(text);
            box.AddChild(bar);
        }
        // Le Veilleur que les autres voient de toi.
        var looks = Creatures.Variants(Species.Veilleur);
        // L'aperçu se tient à droite de la liste, qui remplit déjà la hauteur de l'écran.
        var shown = Preview(Species.Veilleur, _settings.Look, new Vector3(0, 1.5f, 3f));
        shown.CustomMinimumSize = new Vector2(300, 360);
        (shown.AnchorLeft, shown.AnchorRight, shown.AnchorTop, shown.AnchorBottom) = (1, 1, 0.5f, 0.5f);
        (shown.OffsetLeft, shown.OffsetRight, shown.OffsetTop, shown.OffsetBottom) = (-360, -60, -180, 180);
        _menu.AddChild(shown);
        var name = Creatures.Get(Species.Veilleur, _settings.Look).Role.TrimEnd('.').Split(". ")[^1];
        Choice($"Ton apparence (vue par tes amis) : {name}", [
            ("◀ Précédente", false, () => _settings with { Look = (_settings.Look + looks - 1) % looks }),
            ("Suivante ▶", false, () => _settings with { Look = (_settings.Look + 1) % looks }),
        ]);
        Volume("Sons", _settings.Effects, v => _settings with { Effects = v });
        Volume("Musique", _settings.Music, v => _settings with { Music = v });
        AddButton(box, "Retour", () => ShowMenu());
    }

    /// <summary>Le profil du compagnon : en 3D, son nom, et la libération.</summary>
    private void ShowCompanion(bool confirm = false)
    {
        ClearMenu();
        var background = new ColorRect { Color = new Color("10132b") };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(background);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(420, 0) };
        box.AddThemeConstantOverride("separation", 8);
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = box.GrowVertical = Control.GrowDirection.Both;
        _menu.AddChild(box);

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
            box.AddChild(Preview(companion.Species));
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

    /// <summary>Les membres des mondes, et le changement d'ordinateur.</summary>
    private void ShowFriends(string? message = null)
    {
        ClearMenu();
        var background = new ColorRect { Color = new Color("10132b") };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(background);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) };
        box.AddThemeConstantOverride("separation", 8);
        box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = box.GrowVertical = Control.GrowDirection.Both;
        _menu.AddChild(box);
        if (message is not null)
            box.AddChild(new Label { Text = message, HorizontalAlignment = HorizontalAlignment.Center });

        var host = _game?.Session as HostSession;
        var shown = 0;
        foreach (var (folder, meta) in Worlds())
        {
            var path = MembersFile(Path.Combine(WorldsFolder, folder));
            var members = host is not null && _game!.World.Storage!.Folder == Path.Combine(WorldsFolder, folder)
                ? host.Members : new Members(path);
            var friends = members.Active.Where(m => m.Key != _identity.PublicKey).ToList();
            if (friends.Count == 0 || shown++ >= 3) continue;
            box.AddChild(new Label { Text = meta.Name == "" ? "Mon monde" : meta.Name });
            foreach (var friend in friends)
            {
                var row = new HBoxContainer();
                box.AddChild(row);
                var online = host?.Others.Values.Any(o => o.Name == friend.Name) == true ? "  (en ligne)" : "";
                row.AddChild(new Label { Text = friend.Name + online, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
                AddButton(row, "Retirer", () =>
                {
                    if (host is not null && members == host.Members) host.Expel(friend.Key);
                    else members.Remove(friend.Key);
                    ShowFriends($"{friend.Name} a été retiré.");
                });
            }
        }

        if (_game is null)
        {
            box.AddChild(new Label
            {
                Text = "Changer d'ordinateur : ton identité et tes mondes\ndans un fichier protégé. Ne le partage jamais.",
                HorizontalAlignment = HorizontalAlignment.Center,
            });
            var secret = new LineEdit
            {
                PlaceholderText = $"Mot de passe ({IdentityArchive.MinPassword} caractères au moins)",
                Secret = true,
            };
            secret.TextChanged += text => _password = text;
            _password = "";
            box.AddChild(secret);
            AddButton(box, "Exporter mon identité…", () => PickFile(FileDialog.FileModeEnum.SaveFile, file =>
            {
                IdentityArchive.Export(DataFolder, file, _password);
                return "Exporté. Garde ce fichier et le mot de passe en lieu sûr.";
            }));
            AddButton(box, "Importer une identité…", () => PickFile(FileDialog.FileModeEnum.OpenFile, file =>
            {
                IdentityArchive.Import(DataFolder, file, _password);
                _identity = Identity.LoadOrCreate(Path.Combine(DataFolder, "identity.key"));
                return "Identité importée. L'ancienne est gardée de côté.";
            }));
        }
        AddButton(box, "Retour", () => ShowMenu());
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
            try { ShowFriends(action(file)); }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                ShowFriends(e.Message);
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
