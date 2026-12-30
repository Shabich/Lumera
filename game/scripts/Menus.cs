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
    private VBoxContainer Screen(string? title, int width, bool home = false)
    {
        ClearMenu();
        if (_game is null) _scenery.Visible = true;
        var veil = new ColorRect { Color = _game is null ? new Color(0.03f, 0.03f, 0.1f, home ? 0.08f : 0.45f) : new Color(0.02f, 0.02f, 0.07f, 0.58f) };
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
        panel.AddThemeStyleboxOverride("panel", home ? new StyleBoxEmpty() : Theming.Window());
        margin.AddChild(panel);
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);
        if (title is not null)
        {
            var heading = Centered(Theming.Title(title));
            heading.AddThemeFontSizeOverride("font_size", 28);
            box.AddChild(heading);
            box.AddChild(new HSeparator());
        }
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

        var box = Screen(null, 420, home: !inGame);
        _onHome = !inGame;
        if (inGame)
        {
            var pause = Centered(new Label { Text = "Pause" });
            pause.AddThemeFontSizeOverride("font_size", 36);
            pause.AddThemeColorOverride("font_color", Theming.Turquoise);
            box.AddChild(pause);
        }
        else AddLogo(box);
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
            AddMedium(box, "Mes mondes", () => ShowWorlds());
            AddMedium(box, "Rejoindre un ami", ShowJoin);
        }
        else if (_game!.Session is HostSession host)
        {
            var addresses = string.Join("  ou  ", IP.GetLocalAddresses()
                .Where(a => a.Contains('.') && !a.StartsWith("127.") && !a.StartsWith("169.254.")));
            box.AddChild(Note($"Partie ouverte aux amis\nCode : {host.Code}\nAdresse sur ton réseau : {addresses}", 16));
        }
        else if (_game.Session is null)
        {
            AddField(box, "Ton nom de veilleur", _playerName, Rename);
            AddButton(box, "Ouvrir aux amis", () => ShowMenu(OpenToFriends(HostSession.NewCode())));
        }

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        box.AddChild(grid);
        AddMedium(grid, "Mon apparence", ShowSkin);
        AddMedium(grid, "Mon compagnon", () => ShowCompanion());
        AddMedium(grid, "Amis", () => ShowFriends());
        AddMedium(grid, "Commandes", () => ShowControls());

        var last2 = new HBoxContainer();
        last2.AddThemeConstantOverride("separation", 10);
        box.AddChild(last2);
        AddMedium(last2, "Options", () => ShowOptions());
        if (!inGame) AddMedium(last2, "Quitter", Quit);
        else if (_game!.Session is ClientSession) AddMedium(box, "Quitter la partie", Leave);
        else AddMedium(box, "Sauvegarder et quitter", Quit);

        // La version, discrète, dans un coin.
        var version = new Label { Text = $"Lumera {GameInfo.Version}", Theme = GetWindow().Theme };
        version.AddThemeFontSizeOverride("font_size", 13);
        version.AddThemeColorOverride("font_outline_color", new Color("05060f"));
        version.AddThemeConstantOverride("outline_size", 4);
        version.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        version.GrowVertical = Control.GrowDirection.Begin;
        (version.OffsetLeft, version.OffsetBottom) = (12, -8);
        _menu.AddChild(version);
    }

    /// <summary>Le titre de l'accueil.</summary>
    private static void AddLogo(Container box)
    {
        var title = Centered(new Label { Text = "LUMERA" });
        title.AddThemeFontOverride("font", new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 1.3f, SpacingGlyph = 8 });
        title.AddThemeFontSizeOverride("font_size", 92);
        title.AddThemeColorOverride("font_color", new Color("8ff7e6"));
        title.AddThemeColorOverride("font_outline_color", new Color("141036"));
        title.AddThemeConstantOverride("outline_size", 18);
        title.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.01f, 0.1f, 0.55f));
        title.AddThemeConstantOverride("shadow_offset_y", 9);
        title.AddThemeConstantOverride("shadow_offset_x", 0);
        title.AddThemeConstantOverride("shadow_outline_size", 18);
        box.AddChild(title);
        var under = Centered(new Label { Text = "◆  Le monde des Veilleurs  ◆" });
        under.AddThemeFontSizeOverride("font_size", 18);
        under.AddThemeColorOverride("font_color", Theming.Gold);
        under.AddThemeColorOverride("font_outline_color", new Color("141036"));
        under.AddThemeConstantOverride("outline_size", 8);
        box.AddChild(under);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });
    }

    private void ShowJoin()
    {
        var box = Screen("Rejoindre un ami", 380);
        box.AddChild(Note("Ton ami ouvre sa partie, puis te donne son adresse et son code."));
        AddField(box, "Ton nom de veilleur", _playerName, Rename);
        AddField(box, "Adresse de l'ami", _address, text => _address = text);
        AddField(box, "Code d'invitation", _code, text => _code = text);
        AddBig(box, "Rejoindre", () =>
        {
            if (_connecting is null && _joining is null && _address.Trim().Length > 0) Connect();
        });
        AddButton(box, "Retour", () => ShowMenu());
    }

    private static void AddWide(Container box, string text, Action action)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += action;
        box.AddChild(button);
    }

    private static void AddMedium(Container box, string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 46), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 18);
        button.Pressed += action;
        box.AddChild(button);
    }

    /// <summary>Le bouton principal d'un écran.</summary>
    private static void AddBig(Container box, string text, Action action)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0, 58), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true };
        button.AddThemeFontSizeOverride("font_size", 24);
        button.AddThemeColorOverride("font_color", Theming.Gold);
        button.Pressed += action;
        box.AddChild(button);
    }
}
