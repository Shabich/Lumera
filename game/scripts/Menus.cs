using Godot;
using System.Net;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les écrans : accueil, pause, rejoindre. Les options sont dans OptionsMenu.cs.</summary>
public sealed partial class Main
{
    /// <summary>
    /// Un écran : le fond, puis une fenêtre qui s'adapte à la taille du jeu (elle défile si la place manque).
    /// Renvoie la colonne où poser le contenu. Sur l'accueil (« home »), pas de fenêtre autour.
    /// </summary>
    private VBoxContainer Screen(string? title, int width)
    {
        ClearMenu();
        ShowBackdrop();
        var veil = new ColorRect { Color = new Color(0.02f, 0.02f, 0.04f, _game is null ? 0.45f : 0.55f) };
        veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(veil);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(scroll);
        var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var side in (string[])["left", "right", "top", "bottom"])
            margin.AddThemeConstantOverride("margin_" + side, 20);
        scroll.AddChild(margin);
        var panel = new PanelContainer
        {
            // Le thème ne traverse pas le calque : on le pose sur la fenêtre elle-même.
            Theme = GetWindow().Theme,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        panel.AddThemeStyleboxOverride("panel", Theming.Window());
        margin.AddChild(panel);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);
        if (title is not null)
        {
            var heading = Centered(Theming.Title(title));
            heading.AddThemeFontSizeOverride("font_size", 30);
            box.AddChild(heading);
            box.AddChild(new HSeparator());
        }
        return box;
    }

    /// <summary>Hors d'une partie, le décor 3D est derrière tous les écrans.</summary>
    private void ShowBackdrop()
    {
        if (_game is not null || _diorama is not null) return;
        AddChild(_diorama = new Diorama(_materials));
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
        label.AddThemeColorOverride("font_color", new Color("b4b6bd"));
        return label;
    }

    private void ShowMenu(string? message = null)
    {
        Pointer.Mode = Input.MouseModeEnum.Visible;
        if (_game is null)
        {
            ShowHome(message);
            return;
        }
        _game.Paused = true;

        var box = Screen(null, 420);
        var pause = Centered(new Label { Text = "Pause" });
        pause.AddThemeFontSizeOverride("font_size", 40);
        box.AddChild(pause);
        if (message is not null)
            box.AddChild(new Label { Text = message, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart });

        PixelUi.MakeGreen(AddBig(box, "Reprendre", Resume));
        if (_game.Session is HostSession host)
        {
            var addresses = string.Join("  ou  ", IP.GetLocalAddresses()
                .Where(a => a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254.")));
            box.AddChild(Note($"Partie ouverte aux amis : {host.GuestCount + 1} / {Protocol.MaxPlayers} joueurs\nCode : {host.Code}\nAdresse sur ton réseau : {addresses}", 16));
        }
        else if (_game.Session is null)
        {
            AddField(box, "Ton nom de veilleur", _playerName, Rename);
            AddMedium(box, "Ouvrir aux amis", () => ShowMenu(OpenToFriends(HostSession.NewCode())));
        }

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        box.AddChild(grid);
        AddMedium(grid, "Mon apparence", ShowSkin);
        AddMedium(grid, "Mon compagnon", () => ShowCompanion());
        AddMedium(grid, "Mes amis", () => ShowFriends());
        AddMedium(grid, "Commandes", () => ShowControls());
        AddMedium(box, "Mes succès", ShowAchievements);

        AddMedium(box, "Options", () => ShowOptions());
        if (_game.Session is ClientSession) AddMedium(box, "Quitter la partie", Leave);
        else AddMedium(box, "Sauvegarder et quitter", Leave);
        FriendsBanner();
        AddVersion();
    }

    // De petites phrases à nous, une au hasard à chaque retour à l'accueil.
    private static readonly string[] Phrases =
    [
        "Les lanternes t'attendaient !", "Le ciel a des îles !", "Offre-lui des baies !", "Attention aux cauchemars…",
        "Rêve éveillé !", "Plante, puis patiente.", "Une baleine vole par là !", "Entre amis, c'est mieux !",
        "Bloc après bloc.", "Les fées-dragons sont timides.", "N'oublie pas ta cape !", "La nuit, tout s'allume.",
    ];

    /// <summary>L'accueil : le nom du jeu, les boutons à gauche et ton veilleur à droite.</summary>
    private void ShowHome(string? message)
    {
        ClearMenu();
        ShowBackdrop();
        _onHome = true;
        // Une zone qui suit la taille de la fenêtre : au moins 1280×720, plus large en ultra-large.
        var home = new Control { Theme = GetWindow().Theme, MouseFilter = Control.MouseFilterEnum.Pass };
        home.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _menu.AddChild(home);

        var logo = new Logo(14) { Position = new Vector2(84, 54) };
        home.AddChild(logo);
        var splash = new Label { Text = Phrases[Random.Shared.Next(Phrases.Length)], HorizontalAlignment = HorizontalAlignment.Center };
        splash.AddThemeFontSizeOverride("font_size", 20);
        splash.AddThemeColorOverride("font_color", new Color("ffe94a"));
        splash.AddThemeColorOverride("font_shadow_color", new Color("3f3a10"));
        splash.AddThemeConstantOverride("shadow_offset_x", 2);
        splash.AddThemeConstantOverride("shadow_offset_y", 2);
        (splash.Size, splash.Position) = (new Vector2(340, 26), new Vector2(84 + logo.CustomMinimumSize.X - 150, 172));
        (splash.PivotOffset, splash.Rotation) = (new Vector2(170, 13), -0.24f);
        home.AddChild(splash);

        var column = new VBoxContainer { Position = new Vector2(132, 260), CustomMinimumSize = new Vector2(400, 0) };
        column.AddThemeConstantOverride("separation", 10);
        home.AddChild(column);
        if (message is not null)
        {
            var said = Note(message, 16);
            said.AddThemeColorOverride("font_color", Colors.White);
            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", Theming.Slot(Theming.Gold, new Color("1d1e22ee"), 8));
            card.AddChild(said);
            column.AddChild(card);
        }
        if (_update is { } update && _installing is null)
            AddMedium(column, $"Mettre à jour ({update.Version}) et redémarrer", InstallUpdate);

        var last = WorldCatalog.List(WorldsFolder).FirstOrDefault();
        var play = AddMedium(column, last is null ? "Jouer" : $"Continuer : {last.Name}", () => Play(last?.Folder ?? "monde"));
        play.ClipText = true;
        PixelUi.MakeGreen(play);
        var mine = new HBoxContainer();
        mine.AddThemeConstantOverride("separation", 10);
        column.AddChild(mine);
        AddMedium(mine, "Mes mondes", () => ShowWorlds()).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddMedium(mine, "Mes succès", ShowAchievements).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddMedium(column, "Jouer avec des amis", () => ShowFriends());
        AddMedium(column, "Mettre une étoile sur GitHub ★", () => OS.ShellOpen("https://github.com/Shabich/Lumera"));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        var space = new MarginContainer();
        space.AddThemeConstantOverride("margin_top", 16);
        space.AddThemeConstantOverride("margin_left", -52);
        space.AddThemeConstantOverride("margin_right", -52);
        space.AddChild(row);
        column.AddChild(space);
        AddIcon(row, PixelUi.Paw, "Mon compagnon", () => ShowCompanion());
        AddMedium(row, "Options…", () => ShowOptions());
        AddMedium(row, "Quitter", Quit);
        AddIcon(row, PixelUi.Keyboard, "Commandes", () => ShowControls());
        AddIcon(row, PixelUi.Link, "Rejoindre avec une adresse et un code", ShowJoin);

        // Ton veilleur, à droite, avec son nom.
        var you = new VBoxContainer();
        you.AddThemeConstantOverride("separation", 6);
        you.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        (you.OffsetLeft, you.OffsetRight, you.OffsetTop, you.OffsetBottom) = (-690, -390, -160, 270);
        home.AddChild(you);
        var tag = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        tag.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.45f), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginBottom = 2 });
        var name = new Label { Text = _playerName };
        name.AddThemeFontSizeOverride("font_size", 30);
        tag.AddChild(name);
        you.AddChild(tag);
        var portrait = new Portrait { CustomMinimumSize = new Vector2(300, 320) };
        portrait.Show(_settings.Look);
        you.AddChild(portrait);
        you.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        var change = new Button { Text = "Changer d'apparence", SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(240, 42) };
        change.AddThemeFontSizeOverride("font_size", 20);
        change.Pressed += ShowSkin;
        you.AddChild(change);
        FriendsBanner();
        AddVersion();
    }

    /// <summary>La version, discrète, dans un coin.</summary>
    private void AddVersion()
    {
        void Corner(string text, bool right)
        {
            var label = new Label { Text = text, Theme = GetWindow().Theme };
            label.AddThemeFontSizeOverride("font_size", 20);
            label.AddThemeColorOverride("font_outline_color", new Color("111114"));
            label.AddThemeConstantOverride("outline_size", 4);
            label.SetAnchorsAndOffsetsPreset(right ? Control.LayoutPreset.BottomRight : Control.LayoutPreset.BottomLeft);
            label.GrowVertical = Control.GrowDirection.Begin;
            label.GrowHorizontal = right ? Control.GrowDirection.Begin : Control.GrowDirection.End;
            (label.OffsetLeft, label.OffsetRight, label.OffsetBottom) = right ? (-10, -10, -6) : (10, 10, -6);
            _menu.AddChild(label);
        }
        Corner($"Lumera {GameInfo.Version}", false);
        // À droite, le bandeau « Mes amis » laisse cette place libre en bas.
        if (_game is null) Corner("Le monde des Veilleurs", true);
    }

    private static void AddIcon(Container box, string[] picture, string tip, Action action)
    {
        var button = new Button
        {
            Icon = PixelUi.Icon(picture), TooltipText = tip, CustomMinimumSize = new Vector2(42, 42),
            IconAlignment = HorizontalAlignment.Center, TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        foreach (var state in (string[])["normal", "hover", "pressed"])
        {
            var style = PixelUi.Button(state == "normal" ? PixelUi.Dark : PixelUi.Green, state == "normal" ? PixelUi.DarkTop : PixelUi.GreenTop);
            (style.ContentMarginLeft, style.ContentMarginRight) = (6, 6);
            button.AddThemeStyleboxOverride(state, style);
        }
        button.Pressed += action;
        box.AddChild(button);
    }

    private void ShowJoin()
    {
        var box = Screen("Rejoindre un ami", 380);
        box.AddChild(Note("Ton ami ouvre sa partie, puis te donne son adresse et son code."));
        AddField(box, "Ton nom de veilleur", _playerName, Rename);
        AddField(box, "Adresse de l'ami", _address, text => _address = text);
        AddField(box, "Code d'invitation", _code, text => _code = text);
        PixelUi.MakeGreen(AddBig(box, "Rejoindre", () =>
        {
            if (_connecting is null && _joining is null && _address.Trim().Length > 0) Connect();
        }));
        AddButton(box, "Retour", () => ShowMenu());
    }

    private static Button AddMedium(Container box, string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 42), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 20);
        button.Pressed += action;
        box.AddChild(button);
        return button;
    }

    /// <summary>Un bouton plus haut, pour le bas d'un écran.</summary>
    private static Button AddBig(Container box, string text, Action action)
    {
        var button = AddMedium(box, text, action);
        (button.CustomMinimumSize, button.ClipText) = (new Vector2(0, 50), true);
        return button;
    }
}
