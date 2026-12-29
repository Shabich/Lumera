using Godot;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les écrans : accueil, pause, rejoindre, commandes, options.</summary>
public sealed partial class Main
{
    /// <summary>
    /// Un écran : le fond, puis une fenêtre qui s'adapte à la taille du jeu (elle défile si la place manque).
    /// Renvoie la colonne où poser le contenu.
    /// </summary>
    private VBoxContainer Screen(string? title, int width, bool left = false)
    {
        ClearMenu();
        if (_game is null)
        {
            var picture = new TextureRect
            {
                Texture = GD.Load<Texture2D>("res://fond.jpg"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            };
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _menu.AddChild(picture);
        }
        var veil = new ColorRect { Color = _game is null ? new Color(0.04f, 0.04f, 0.1f, left ? 0.15f : 0.55f) : new Color(0, 0, 0, 0.5f) };
        veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(veil);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(scroll);
        var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var side in (string[])["left", "right", "top", "bottom"])
            margin.AddThemeConstantOverride("margin_" + side, side == "left" && left ? 70 : 24);
        scroll.AddChild(margin);
        var panel = new PanelContainer
        {
            // Le thème ne traverse pas le calque : on le pose sur la fenêtre elle-même.
            Theme = GetWindow().Theme,
            SizeFlagsHorizontal = left ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        panel.AddThemeStyleboxOverride("panel", Theming.Window());
        margin.AddChild(panel);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        box.AddThemeConstantOverride("separation", 9);
        panel.AddChild(box);
        if (title is not null) box.AddChild(Centered(Theming.Title(title)));
        return box;
    }

    private static Label Centered(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    private static Label Note(string text, int size = 14)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color("9aa0c8"));
        return label;
    }

    private void ShowMenu(string? message = null)
    {
        var inGame = _game is not null;
        if (inGame) _game!.Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;

        var box = Screen(null, 360, left: !inGame);
        var title = Centered(new Label { Text = inGame ? "Pause" : "Lumera" });
        title.AddThemeFontSizeOverride("font_size", inGame ? 34 : 68);
        title.AddThemeColorOverride("font_color", Theming.Turquoise);
        box.AddChild(title);
        if (!inGame) box.AddChild(Note("Le monde des Veilleurs", 16));
        if (message is not null)
            box.AddChild(new Label { Text = message, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart });

        if (_update is { } update && _installing is null && !inGame)
            AddButton(box, $"Mettre à jour (version {update.Version}) et redémarrer", InstallUpdate);

        var last = inGame ? null : WorldCatalog.List(WorldsFolder).FirstOrDefault();
        AddBig(box, inGame ? "Reprendre" : last is null ? "Jouer" : $"Continuer : {last.Name}", () =>
        {
            if (_game is null) Play(last?.Folder ?? "monde");
            else Resume();
        });

        if (!inGame)
        {
            AddButton(box, "Mes mondes", () => ShowWorlds());
            AddButton(box, "Rejoindre un ami", ShowJoin);
        }
        else if (_game!.Session is HostSession host)
        {
            var addresses = string.Join("  ou  ", IP.GetLocalAddresses()
                .Where(a => a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254.")));
            box.AddChild(Note($"Partie ouverte aux amis\nCode : {host.Code}\nAdresse sur ton réseau : {addresses}", 16));
        }
        else if (_game.Session is null)
        {
            AddField(box, "Ton nom de veilleur", _playerName, text => _playerName = text);
            AddButton(box, "Ouvrir aux amis", () => ShowMenu(OpenToFriends(HostSession.NewCode())));
        }

        var grid = new GridContainer { Columns = 2 };
        box.AddChild(grid);
        AddWide(grid, "Mon compagnon", () => ShowCompanion());
        AddWide(grid, "Amis", () => ShowFriends());
        AddWide(grid, "Options", ShowOptions);
        AddWide(grid, "Commandes", ShowControls);

        AddButton(box, _game?.Session is ClientSession ? "Quitter la partie" : inGame ? "Sauvegarder et quitter" : "Quitter", Quit);
        box.AddChild(Note($"Version {GameInfo.Version}", 12));
    }

    private void ShowJoin()
    {
        var box = Screen("Rejoindre un ami", 380);
        box.AddChild(Note("Ton ami ouvre sa partie, puis te donne son adresse et son code."));
        AddField(box, "Ton nom de veilleur", _playerName, text => _playerName = text);
        AddField(box, "Adresse de l'ami", _address, text => _address = text);
        AddField(box, "Code d'invitation", _code, text => _code = text);
        AddBig(box, "Rejoindre", () =>
        {
            if (_connecting is null && _joining is null && _address.Trim().Length > 0) Connect();
        });
        AddButton(box, "Retour", () => ShowMenu());
    }

    private void ShowControls()
    {
        var box = Screen("Commandes", 520);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 28);
        grid.AddThemeConstantOverride("v_separation", 7);
        box.AddChild(grid);
        foreach (var (key, action) in new[]
        {
            ("ZQSD", "Avancer"), ("Maj", "Courir"), ("Espace", "Sauter ; deux fois : voler ou redescendre"),
            ("F / C", "Voler / descendre en vol"), ("Clic gauche maintenu", "Casser"), ("Clic droit", "Poser, semer, ouvrir, manger"),
            ("Molette ou 1 à 9", "Choisir l'objet"), ("E", "Sac et recettes"), ("M", "Carte"), ("R", "Magie"),
            ("G", "Siffler son compagnon"), ("X", "Descendre de monture"), ("Tab", "Voir où sont les amis"), ("F11", "Plein écran"), ("Échap", "Menu"),
        })
        {
            var name = new Label { Text = key };
            name.AddThemeColorOverride("font_color", Theming.Gold);
            grid.AddChild(name);
            grid.AddChild(new Label { Text = action });
        }
        AddButton(box, "Retour", () => ShowMenu());
    }

    private void ShowOptions()
    {
        var box = Screen("Options", 760);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 26);
        box.AddChild(columns);
        VBoxContainer Column()
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", 9);
            columns.AddChild(column);
            return column;
        }
        var screen = Column();
        var you = Column();

        void Choice(Container into, string title, (string Text, bool Chosen, Func<Settings> Pick)[] choices)
        {
            into.AddChild(Centered(new Label { Text = title }));
            var row = new HBoxContainer();
            into.AddChild(row);
            foreach (var (text, chosen, pick) in choices)
                AddWide(row, chosen ? $"● {text}" : text, () =>
                {
                    Apply(pick());
                    ShowOptions();
                });
        }
        Choice(screen, "Qualité", [.. new[] { (Quality.Bas, "Basse"), (Quality.Moyen, "Moyenne"), (Quality.Eleve, "Élevée") }
            .Select(q => (q.Item2, _settings.Quality == q.Item1, (Func<Settings>)(() => _settings.With(q.Item1))))]);
        Choice(screen, "Textures", [.. new[] { (1, "Unies"), (16, "16×16"), (32, "32×32") }
            .Select(t => (t.Item2, _settings.TextureSize == t.Item1,
                (Func<Settings>)(() => _settings with { TextureSize = t.Item1 })))]);
        Choice(screen, "Minicarte", [
            ("Affichée", _settings.Minimap, () => _settings with { Minimap = true }),
            ("Cachée", !_settings.Minimap, () => _settings with { Minimap = false }),
        ]);

        void Slide(Container into, string text, HSlider bar, Func<int, string> caption, Func<int, Settings> pick, Action applied)
        {
            var label = Centered(new Label { Text = text });
            bar.ValueChanged += value =>
            {
                _settings = pick((int)value);
                _settings.Save(SettingsFile);
                label.Text = caption((int)value);
                applied();
            };
            into.AddChild(label);
            into.AddChild(bar);
        }
        Slide(screen, $"Distance d'affichage : {_settings.Radius}",
            new HSlider { MinValue = Settings.MinRadius, MaxValue = Settings.MaxRadius, Value = _settings.Radius },
            v => $"Distance d'affichage : {v}", v => _settings with { Radius = v },
            () => { if (_game is not null) _game.Radius = _settings.Radius; });
        foreach (var (title, current, pick) in new (string, int, Func<int, Settings>)[]
        {
            ("Sons", _settings.Effects, v => _settings with { Effects = v }),
            ("Musique", _settings.Music, v => _settings with { Music = v }),
        })
            Slide(screen, $"{title} : {current} %", new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = current },
                v => $"{title} : {v} %", pick, () => _game?.SetVolumes(_settings.Effects, _settings.Music));

        // Le Veilleur que les autres voient de toi.
        var looks = Creatures.Variants(Species.Veilleur);
        var name = Creatures.Get(Species.Veilleur, _settings.Look).Role.TrimEnd('.').Split(". ")[^1];
        you.AddChild(Centered(new Label { Text = "Ton apparence, vue par tes amis" }));
        var shown = Preview(Species.Veilleur, _settings.Look, new Vector3(0, 1.5f, 3f));
        shown.CustomMinimumSize = new Vector2(300, 300);
        you.AddChild(shown);
        Choice(you, name, [
            ("◀ Précédente", false, () => _settings with { Look = (_settings.Look + looks - 1) % looks }),
            ("Suivante ▶", false, () => _settings with { Look = (_settings.Look + 1) % looks }),
        ]);
        Choice(screen, "Plein écran", [
            ("Oui", _settings.Fullscreen, () => _settings with { Fullscreen = true }),
            ("Non", !_settings.Fullscreen, () => _settings with { Fullscreen = false }),
        ]);
        Slide(screen, $"Champ de vision : {_settings.Fov}°",
            new HSlider { MinValue = Settings.MinFov, MaxValue = Settings.MaxFov, Step = 5, Value = _settings.Fov },
            v => $"Champ de vision : {v}°", v => _settings with { Fov = v },
            () => { if (_game is not null) _game.Fov = _settings.Fov; });
        Slide(screen, $"Vitesse de la souris : {_settings.Mouse} %",
            new HSlider { MinValue = Settings.MinMouse, MaxValue = Settings.MaxMouse, Step = 5, Value = _settings.Mouse },
            v => $"Vitesse de la souris : {v} %", v => _settings with { Mouse = v },
            () => { if (_game is not null) _game.MouseSpeed = _settings.Mouse / 100f; });
        AddButton(box, "Retour", () => ShowMenu());
    }

    private static void AddWide(Container box, string text, Action action)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += action;
        box.AddChild(button);
    }

    /// <summary>Le bouton principal d'un écran.</summary>
    private static void AddBig(Container box, string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 54) };
        button.AddThemeFontSizeOverride("font_size", 24);
        button.AddThemeColorOverride("font_color", Theming.Gold);
        button.Pressed += action;
        box.AddChild(button);
    }
}
