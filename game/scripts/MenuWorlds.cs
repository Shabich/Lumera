using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'écran « Mes mondes » : jouer, créer, renommer, retirer.</summary>
public sealed partial class Main
{
    private void ShowWorlds(string? editing = null, bool removing = false)
    {
        var box = Screen("Mes mondes", 620);
        foreach (var world in WorldCatalog.List(WorldsFolder))
        {
            var row = new HBoxContainer();
            box.AddChild(row);
            if (world.Folder == editing && !removing)
            {
                var field = new LineEdit { Text = world.Name, MaxLength = WorldCatalog.MaxName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                row.AddChild(field);
                void Done()
                {
                    WorldCatalog.Rename(WorldsFolder, world.Folder, field.Text);
                    ShowWorlds();
                }
                field.TextSubmitted += _ => Done();
                AddButton(row, "Valider", Done);
                AddButton(row, "Annuler", () => ShowWorlds());
                continue;
            }
            if (world.Folder == editing)
            {
                box.AddChild(Note($"Retirer « {world.Name} » de la liste ? Il est rangé dans le dossier « mondes-retires », pas effacé."));
                AddWide(row, "Oui, le retirer", () =>
                {
                    WorldCatalog.Remove(WorldsFolder, world.Folder);
                    ShowWorlds();
                });
                AddWide(row, "Non, le garder", () => ShowWorlds());
                continue;
            }
            AddWide(row, $"{world.Name}  ·  {world.LastPlayed:dd/MM HH:mm}", () => Play(world.Folder));
            var address = AddressFile(Path.Combine(WorldsFolder, world.Folder));
            if (File.Exists(address))
                // Déjà membre : l'identité suffit, pas de code à retaper.
                AddButton(row, "Rejoindre", () =>
                {
                    if (_connecting is not null || _joining is not null) return;
                    (_address, _code) = (File.ReadAllText(address), "");
                    Connect();
                });
            AddButton(row, "Renommer", () => ShowWorlds(world.Folder));
            AddButton(row, "Retirer", () => ShowWorlds(world.Folder, removing: true));
        }

        AddBig(box, "Nouveau monde", ShowNewWorld);
        AddButton(box, "Retour", () => ShowMenu());
    }

    /// <summary>Tout ce qu'on choisit avant de créer : le mode, le paysage, les créatures.</summary>
    private void ShowNewWorld()
    {
        var box = Screen("Nouveau monde", 720);
        var (name, seed, chosen) = ("", "", new WorldOptions());
        AddField(box, "Nom du monde", name, text => name = text);
        AddField(box, "Graine (facultatif : un mot ou un nombre)", seed, text => seed = text);

        var mode = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        mode.AddItem("Survie : récolter, fabriquer, se nourrir");
        mode.AddItem("Créatif : voler, tout avoir, rien ne blesse");
        mode.ItemSelected += i => chosen = chosen with { Mode = (GameMode)i };
        box.AddChild(mode);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 30);
        box.AddChild(columns);
        GridContainer Column(string title)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            columns.AddChild(column);
            column.AddChild(Centered(Theming.Title(title)));
            var grid = new GridContainer { Columns = 2 };
            grid.AddThemeConstantOverride("v_separation", 6);
            column.AddChild(grid);
            return grid;
        }
        static void Row(GridContainer grid, string label, Control control)
        {
            grid.AddChild(new Label { Text = label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            grid.AddChild(control);
        }
        static OptionButton Pick(string[] choices, int current, Action<int> set)
        {
            var button = new OptionButton { FocusMode = Control.FocusModeEnum.None };
            foreach (var choice in choices) button.AddItem(choice);
            button.Selected = current;
            button.ItemSelected += i => set((int)i);
            return button;
        }
        static CheckButton Switch(Action<bool> set)
        {
            var button = new CheckButton { ButtonPressed = true, FocusMode = Control.FocusModeEnum.None };
            button.Toggled += on => set(on);
            return button;
        }

        var land = Column("Paysage");
        Row(land, "Relief", Pick(["Plat", "Normal", "Accidenté"], (int)chosen.Relief, i => chosen = chosen with { Relief = (ReliefStyle)i }));
        Row(land, "Forêts", Pick(["Aucune", "Clairsemées", "Normales", "Denses"], (int)chosen.Forests, i => chosen = chosen with { Forests = (Amount)i }));
        Row(land, "Villages, ruines, lieux rares", Switch(on => chosen = chosen with { Structures = on }));
        Row(land, "Îles volantes", Switch(on => chosen = chosen with { Islands = on }));
        Row(land, "Grottes", Switch(on => chosen = chosen with { Caves = on }));

        var life = Column("Créatures");
        Row(life, "Quantité", Pick(["Aucune", "Peu", "Normal", "Beaucoup"], (int)chosen.Creatures, i => chosen = chosen with { Creatures = (Amount)i }));
        Row(life, "Animaux des prés", Switch(on => chosen = chosen with { Animals = on }));
        Row(life, "Créatures fantastiques", Switch(on => chosen = chosen with { Beasts = on }));
        Row(life, "Dragons et montures", Switch(on => chosen = chosen with { Dragons = on }));
        Row(life, "Vie marine", Switch(on => chosen = chosen with { SeaLife = on }));
        Row(life, "Monstres de la nuit et des ombres", Switch(on => chosen = chosen with { Shadows = on }));

        AddBig(box, "Créer et jouer", () => Play(WorldCatalog.Create(WorldsFolder, name, seed, chosen)));
        AddButton(box, "Retour", () => ShowWorlds());
    }

    private void Play(string folder)
    {
        // Les réglages ne servent qu'à la création : un monde existant garde les siens.
        if (Start(folder, null, _settings.Radius, new WorldOptions()) is not null) Resume();
    }
}
