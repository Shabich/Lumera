using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'écran « Mes mondes » : jouer, créer, renommer, retirer.</summary>
public sealed partial class Main
{
    private void ShowWorlds(string? editing = null, bool removing = false)
    {
        var box = Screen("Mes mondes", 760);
        var worlds = WorldCatalog.List(WorldsFolder);

        // La liste défile seule : « Nouveau monde » et « Retour » restent toujours visibles.
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 430),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        box.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(list);
        if (worlds.Count == 0) list.AddChild(Note("Aucun monde pour l'instant. Crée le premier !", 18));

        foreach (var world in worlds)
        {
            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", Theming.Slot(world.Folder == editing ? Theming.Turquoise : new Color("3d3f45"), new Color("141519"), 8));
            list.AddChild(card);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            card.AddChild(row);
            row.AddChild(new WorldBadge(world.Meta.Seed ^ WorldCatalog.SeedFrom(world.Folder)));

            if (world.Folder == editing && !removing)
            {
                var field = new LineEdit { Text = world.Name, MaxLength = WorldCatalog.MaxName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
                row.AddChild(field);
                void Done()
                {
                    WorldCatalog.Rename(WorldsFolder, world.Folder, field.Text);
                    ShowWorlds();
                }
                field.TextSubmitted += _ => Done();
                AddRowButton(row, "Valider", Done);
                AddRowButton(row, "Annuler", () => ShowWorlds());
                continue;
            }
            if (world.Folder == editing)
            {
                var question = new Label
                {
                    Text = $"Retirer « {world.Name} » de la liste ?\nIl est rangé dans « mondes-retires », pas effacé.",
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                };
                question.AddThemeFontSizeOverride("font_size", 14);
                row.AddChild(question);
                AddRowButton(row, "Oui, le retirer", () =>
                {
                    WorldCatalog.Remove(WorldsFolder, world.Folder);
                    ShowWorlds();
                });
                AddRowButton(row, "Non, le garder", () => ShowWorlds());
                continue;
            }

            var about = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            about.AddThemeConstantOverride("separation", 2);
            row.AddChild(about);
            var name = new Label { Text = world.Name, ClipText = true };
            name.AddThemeFontSizeOverride("font_size", 20);
            about.AddChild(name);
            var mode = (world.Meta.Options ?? new WorldOptions()).Mode == GameMode.Creatif ? "Créatif" : "Survie";
            var details = new Label { Text = $"{mode}  ·  joué le {world.LastPlayed:dd/MM/yyyy à HH:mm}", ClipText = true };
            details.AddThemeFontSizeOverride("font_size", 13);
            details.AddThemeColorOverride("font_color", new Color("9aa0c8"));
            about.AddChild(details);

            var play = AddRowButton(row, "Jouer", () => Play(world.Folder));
            PixelUi.MakeGreen(play);
            var address = AddressFile(Path.Combine(WorldsFolder, world.Folder));
            if (File.Exists(address))
                // Déjà membre : l'identité suffit, pas de code à retaper.
                AddRowButton(row, "Rejoindre", () =>
                {
                    if (_connecting is not null || _joining is not null) return;
                    (_address, _code) = (File.ReadAllText(address), "");
                    Connect();
                });
            AddRowButton(row, "Renommer", () => ShowWorlds(world.Folder));
            AddRowButton(row, "Retirer", () => ShowWorlds(world.Folder, removing: true));
        }

        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 10);
        box.AddChild(bottom);
        PixelUi.MakeGreen(AddBig(bottom, "Nouveau monde", ShowNewWorld));
        AddBig(bottom, "Retour", () => ShowMenu());
    }

    private static Button AddRowButton(Container row, string text, Action action)
    {
        var button = new Button { Text = text, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        button.Pressed += action;
        row.AddChild(button);
        return button;
    }

    /// <summary>Tout ce qu'on choisit avant de créer : le mode, le paysage, les créatures.</summary>
    private void ShowNewWorld()
    {
        var box = Screen("Nouveau monde", 760);
        var (name, seed, chosen) = ("", "", new WorldOptions());
        var fields = new HBoxContainer();
        fields.AddThemeConstantOverride("separation", 10);
        box.AddChild(fields);
        AddField(fields, "Nom du monde", name, text => name = text);
        AddField(fields, "Graine (facultatif : un mot ou un nombre)", seed, text => seed = text);
        foreach (var field in fields.GetChildren().OfType<LineEdit>()) field.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        // Le mode : deux grandes cartes, une seule allumée.
        var modes = new HBoxContainer();
        modes.AddThemeConstantOverride("separation", 10);
        box.AddChild(modes);
        var group = new ButtonGroup();
        foreach (var (mode, text) in new[]
        {
            (GameMode.Survie, "Survie\nrécolter, fabriquer, se nourrir"),
            (GameMode.Creatif, "Créatif\nvoler, tout avoir, rien ne blesse"),
        })
        {
            var card = new Button
            {
                Text = text, ToggleMode = true, ButtonGroup = group, ButtonPressed = chosen.Mode == mode,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 64),
            };
            var lit = PixelUi.Button(PixelUi.Green, PixelUi.GreenTop);
            card.AddThemeStyleboxOverride("pressed", lit);
            card.AddThemeStyleboxOverride("hover_pressed", lit);
            card.Toggled += on => { if (on) chosen = chosen with { Mode = mode }; };
            modes.AddChild(card);
        }

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 34);
        box.AddChild(columns);
        GridContainer Column(string title)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            columns.AddChild(column);
            column.AddChild(Centered(Theming.Title(title)));
            var grid = new GridContainer { Columns = 2 };
            grid.AddThemeConstantOverride("v_separation", 4);
            column.AddChild(grid);
            return grid;
        }
        static void Row(GridContainer grid, string label, Control control)
        {
            grid.AddChild(new Label { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 36), VerticalAlignment = VerticalAlignment.Center });
            control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            grid.AddChild(control);
        }
        static Button Pick(string[] choices, int current, Action<int> set)
        {
            // Un clic passe à la valeur suivante : plus rapide qu'une liste à dérouler.
            var button = new Button { Text = choices[current], CustomMinimumSize = new Vector2(150, 0) };
            var style = PixelUi.Button(PixelUi.Dark, PixelUi.DarkTop, 3);
            (style.ContentMarginTop, style.ContentMarginBottom) = (4, 4);
            button.AddThemeStyleboxOverride("normal", style);
            button.Pressed += () =>
            {
                current = (current + 1) % choices.Length;
                button.Text = choices[current];
                set(current);
            };
            return button;
        }
        static CheckButton Switch(Action<bool> set, bool on = true)
        {
            var button = new CheckButton { ButtonPressed = on, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd };
            button.Toggled += on => set(on);
            return button;
        }

        var land = Column("Paysage");
        Row(land, "Relief", Pick(["Plat", "Normal", "Accidenté"], (int)chosen.Relief, i => chosen = chosen with { Relief = (ReliefStyle)i }));
        Row(land, "Forêts", Pick(["Aucune", "Clairsemées", "Normales", "Denses"], (int)chosen.Forests, i => chosen = chosen with { Forests = (Amount)i }));
        Row(land, "Villages, ruines, lieux rares", Switch(on => chosen = chosen with { Structures = on }));
        Row(land, "Îles volantes", Switch(on => chosen = chosen with { Islands = on }));
        Row(land, "Grottes", Switch(on => chosen = chosen with { Caves = on }));
        // Seulement pour la survie : sans effet en créatif, où l'on ne meurt pas.
        Row(land, "Survie : le sac tombe à la mort", Switch(on => chosen = chosen with { DropOnDeath = on }, false));

        var life = Column("Créatures");
        Row(life, "Quantité", Pick(["Aucune", "Peu", "Normal", "Beaucoup"], (int)chosen.Creatures, i => chosen = chosen with { Creatures = (Amount)i }));
        Row(life, "Animaux des prés", Switch(on => chosen = chosen with { Animals = on }));
        Row(life, "Créatures fantastiques", Switch(on => chosen = chosen with { Beasts = on }));
        Row(life, "Dragons et montures", Switch(on => chosen = chosen with { Dragons = on }));
        Row(life, "Vie marine", Switch(on => chosen = chosen with { SeaLife = on }));
        Row(life, "Monstres de la nuit et des ombres", Switch(on => chosen = chosen with { Shadows = on }));

        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 10);
        box.AddChild(bottom);
        AddBig(bottom, "Retour", () => ShowWorlds());
        PixelUi.MakeGreen(AddBig(bottom, "Créer et jouer", () => Play(WorldCatalog.Create(WorldsFolder, name, seed, chosen))));
    }

    private void Play(string folder)
    {
        // Un ami a peut-être pris la suite : on propose de le rejoindre plutôt que de séparer les copies.
        if (!OfferFriendsGame(folder)) PlayAlone(folder);
    }

    private void PlayAlone(string folder)
    {
        // Les réglages ne servent qu'à la création : un monde existant garde les siens.
        if (Start(folder, null, _settings.Radius, new WorldOptions()) is not null) Resume();
    }
}

/// <summary>La petite vignette d'un monde : un paysage dont les couleurs viennent de sa graine.</summary>
public sealed partial class WorldBadge : Control
{
    private readonly long _seed;

    public WorldBadge(long seed)
    {
        _seed = seed;
        CustomMinimumSize = new Vector2(64, 64);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Draw()
    {
        var random = new Random(unchecked((int)(_seed ^ (_seed >> 32))));
        var sky = random.NextSingle();
        DrawRect(new Rect2(0, 0, 64, 64), Color.FromHsv(sky, 0.45f, 0.45f));
        DrawRect(new Rect2(0, 30, 64, 34), Color.FromHsv(sky, 0.35f, 0.65f));
        DrawCircle(new Vector2(12 + random.Next(40), 15), 7, new Color("fff1c2"));
        var land = 0.22f + random.NextSingle() * 0.3f;
        foreach (var (level, color) in new[] { (36, Color.FromHsv(land, 0.4f, 0.5f)), (47, Color.FromHsv(land, 0.55f, 0.36f)) })
        {
            var y = level;
            for (var x = 0; x < 64; x += 8)
            {
                y = Math.Clamp(y + random.Next(-1, 2) * 4, level - 8, level + 8);
                DrawRect(new Rect2(x, y, 8, 64 - y), color);
                DrawRect(new Rect2(x, y, 8, 3), color.Lightened(0.25f));
            }
        }
    }
}
