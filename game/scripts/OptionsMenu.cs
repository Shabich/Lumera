using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les options, rangées en onglets : graphismes, son, jeu et commandes.</summary>
public sealed partial class Main
{
    private enum Tab { Graphismes, Son, Jeu, Commandes }

    private Tab _tab = Tab.Graphismes;

    private void ShowControls(Act? waiting = null) => ShowOptions(Tab.Commandes, waiting);

    private void ShowOptions(Tab tab = Tab.Graphismes, Act? waiting = null)
    {
        var box = Screen("Options", 760);
        _onOptions = true;
        _tab = tab;

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 8);
        box.AddChild(tabs);
        foreach (var other in Enum.GetValues<Tab>())
            AddChoice(tabs, other.ToString(), other == tab, () => ShowOptions(other));

        // Même hauteur pour tous les onglets : la fenêtre ne saute pas d'un onglet à l'autre.
        var page = new VBoxContainer { CustomMinimumSize = new Vector2(0, 430) };
        page.AddThemeConstantOverride("separation", tab == Tab.Commandes ? 8 : 12);
        box.AddChild(page);
        switch (tab)
        {
            case Tab.Graphismes: GraphicsTab(page); break;
            case Tab.Son: SoundTab(page); break;
            case Tab.Jeu: PlayTab(page); break;
            default: ControlsTab(page, waiting); break;
        }
        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 10);
        box.AddChild(bottom);
        if (tab == Tab.Commandes)
            AddMedium(bottom, "Touches d'origine", () =>
            {
                SaveKeys(new Bindings());
                ShowControls();
            });
        AddMedium(bottom, "Retour", () => ShowMenu());
    }

    private void GraphicsTab(Container page)
    {
        Choice(page, "Qualité", [.. new[] { (Quality.Bas, "Basse"), (Quality.Moyen, "Moyenne"), (Quality.Eleve, "Élevée") }
            .Select(q => (q.Item2, _settings.Quality == q.Item1, (Func<Settings>)(() => _settings.With(q.Item1))))]);
        Choice(page, "Textures", [.. new[] { (1, "Unies"), (16, "16×16"), (32, "32×32") }
            .Select(t => (t.Item2, _settings.TextureSize == t.Item1,
                (Func<Settings>)(() => _settings with { TextureSize = t.Item1 })))]);
        Choice(page, "Ombres", [.. new[] { (ShadowRange.Non, "Non"), (ShadowRange.Proches, "Proches"), (ShadowRange.Loin, "Loin") }
            .Select(o => (o.Item2, _settings.Shadows == o.Item1, (Func<Settings>)(() => _settings with { Shadows = o.Item1 })))]);
        Choice(page, "Netteté", [
            ("Auto", _settings.Sharpness == 0, () => _settings with { Sharpness = 0 }),
            ("Maximale", _settings.Sharpness == 100, () => _settings with { Sharpness = 100 }),
            ("Moyenne", _settings.Sharpness == 67, () => _settings with { Sharpness = 67 }),
            ("Légère", _settings.Sharpness == 50, () => _settings with { Sharpness = 50 }),
        ]);
        Choice(page, "Plein écran", [
            ("Oui", _settings.Fullscreen, () => _settings with { Fullscreen = true }),
            ("Non", !_settings.Fullscreen, () => _settings with { Fullscreen = false }),
        ]);
        Slide(page, "Distance d'affichage", Settings.MinRadius, Settings.MaxRadius, 1, _settings.Radius, v => $"{v}",
            v => _settings with { Radius = v }, () => { if (_game is not null) _game.Radius = _settings.Radius; });
        Slide(page, "Champ de vision", Settings.MinFov, Settings.MaxFov, 5, _settings.Fov, v => $"{v}°",
            v => _settings with { Fov = v }, () => { if (_game is not null) _game.Fov = _settings.Fov; });
    }

    private void SoundTab(Container page)
    {
        void Volumes() => _game?.SetVolumes(_settings.Effects, _settings.Music);
        Slide(page, "Sons", 0, 100, 5, _settings.Effects, v => $"{v} %", v => _settings with { Effects = v }, Volumes);
        Slide(page, "Musique", 0, 100, 5, _settings.Music, v => $"{v} %", v => _settings with { Music = v }, Volumes);
    }

    private void PlayTab(Container page)
    {
        Slide(page, "Vitesse de la souris", Settings.MinMouse, Settings.MaxMouse, 5, _settings.Mouse, v => $"{v} %",
            v => _settings with { Mouse = v }, () => { if (_game is not null) _game.MouseSpeed = _settings.Mouse / 100f; });
        Choice(page, "Minicarte", [
            ("Affichée", _settings.Minimap, () => _settings with { Minimap = true }),
            ("Cachée", !_settings.Minimap, () => _settings with { Minimap = false }),
        ]);
        Choice(page, "Premiers pas", [
            ("Affichés", _settings.Guide, () => _settings with { Guide = true }),
            ("Cachés", !_settings.Guide, () => _settings with { Guide = false }),
        ]);
    }

    private void ControlsTab(Container page, Act? waiting)
    {
        page.AddChild(Note(waiting is { } asked
            ? $"Appuie sur la touche pour « {Bindings.Label(asked)} » (Échap : annuler)"
            : "Clique sur une touche pour la changer."));
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 4);
        page.AddChild(grid);
        var keys = Bindings.Load(_settings.Keys);
        foreach (var act in Enum.GetValues<Act>())
        {
            grid.AddChild(new Label { Text = Bindings.Label(act) });
            // Le nom écrit sur la touche de ce clavier-ci.
            var name = act == Act.Map && keys[act] == (long)Key.M ? "M" : KeyName((Key)keys[act]);
            var key = AddChoice(grid, waiting == act ? "…" : name, waiting == act, () =>
            {
                ShowControls(act);
                _rebinding = act;
            });
            // Huit rangées doivent tenir sans faire défiler : des touches plus basses.
            foreach (var state in (string[])["normal", "hover", "pressed"])
            {
                var flat = (StyleBoxFlat)GetWindow().Theme.GetStylebox(state, "Button").Duplicate();
                if (waiting == act) flat.BgColor = new Color("1f5f66");
                (flat.ContentMarginTop, flat.ContentMarginBottom) = (3, 4);
                key.AddThemeStyleboxOverride(state, flat);
            }
        }
        page.AddChild(Note("Clic gauche maintenu : casser · clic droit : poser, semer, ouvrir, manger · molette ou 1 à 9 : objet\n" +
                           "Sauter deux fois : voler ou redescendre · F11 : plein écran · Échap : menu"));
    }

    private static string KeyName(Key physical) =>
        OS.GetKeycodeString(DisplayServer.KeyboardGetKeycodeFromPhysical(physical)) switch
        {
            "Space" => "Espace", "Shift" => "Maj", "Comma" => ",", "Semicolon" => ";", "Up" => "Flèche haut",
            "Down" => "Flèche bas", "Left" => "Flèche gauche", "Right" => "Flèche droite", "Enter" => "Entrée",
            var other => other,
        };

    /// <summary>Un bouton qui reste allumé quand c'est lui le choix en cours.</summary>
    private static Button AddChoice(Container box, string text, bool chosen, Action action)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        if (chosen)
        {
            var lit = Theming.Slot(Theming.Turquoise, new Color("1f5f66"), 11);
            (lit.ContentMarginLeft, lit.ContentMarginRight) = (16, 16);
            button.AddThemeStyleboxOverride("normal", lit);
            button.AddThemeStyleboxOverride("hover", lit);
        }
        button.Pressed += action;
        box.AddChild(button);
        return button;
    }

    /// <summary>Une ligne : le titre à gauche, la suite à droite.</summary>
    private static HBoxContainer Line(Container page, string title)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        page.AddChild(line);
        line.AddChild(new Label { Text = title, CustomMinimumSize = new Vector2(230, 40), VerticalAlignment = VerticalAlignment.Center });
        return line;
    }

    private void Choice(Container page, string title, (string Text, bool Chosen, Func<Settings> Pick)[] choices)
    {
        var line = Line(page, title);
        foreach (var (text, chosen, pick) in choices)
            AddChoice(line, text, chosen, () =>
            {
                Apply(pick());
                ShowOptions(_tab);
            });
    }

    private void Slide(Container page, string title, int min, int max, int step, int value, Func<int, string> caption,
        Func<int, Settings> pick, Action applied)
    {
        var line = Line(page, title);
        var bar = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        var shown = new Label { Text = caption(value), CustomMinimumSize = new Vector2(70, 0), HorizontalAlignment = HorizontalAlignment.Right };
        bar.ValueChanged += now =>
        {
            _settings = pick((int)now);
            _settings.Save(SettingsFile);
            shown.Text = caption((int)now);
            applied();
        };
        line.AddChild(bar);
        line.AddChild(shown);
    }
}
