using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le profil du joueur et l'écran « Mes succès ».</summary>
public sealed partial class Main
{
    private PlayerProfile _profile = new();

    /// <summary>
    /// Le profil vit dans le dossier du jeu. Pendant les captures et les essais, il est à part (dossier
    /// temporaire, vidé à chaque lancement, ou --profil=chemin) : celui du joueur n'est ni lu ni écrit.
    /// </summary>
    private void LoadProfile(bool trial)
    {
        var path = Path.Combine(DataFolder, "profil.json");
        if (trial)
        {
            path = Argument("profil") ?? Path.Combine(Path.GetTempPath(), "lumera-profil-essai.json");
            if (Argument("profil") is null) File.Delete(path);
        }
        _profile = new PlayerProfile(path);
    }

    private void ShowAchievements()
    {
        var box = Screen("Mes succès", 640);
        var (level, into, need) = _profile.Level;
        box.AddChild(Centered(Theming.Title($"Niveau {level}")));
        var bar = new XpBar { CustomMinimumSize = new Vector2(420, XpBar.Tall), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        bar.Set(level, into, need);
        box.AddChild(bar);
        box.AddChild(Note($"{_profile.Unlocked} succès sur {Achievements.All.Count}. " +
                          "Ton niveau te suit dans tous tes mondes ; le mode créatif ne compte pas."));
        AddButton(box, "Retour", () => ShowMenu());

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        box.AddChild(grid);
        foreach (var a in Achievements.All)
        {
            var done = _profile.Has(a.Id);
            var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            card.AddThemeStyleboxOverride("panel",
                Theming.Slot(done ? Theming.Gold : new Color("3d3f45"), done ? new Color("2a2718") : new Color("141519"), 8));
            var lines = new VBoxContainer();
            lines.AddThemeConstantOverride("separation", 2);
            var name = new Label { Text = a.Name, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            name.AddThemeColorOverride("font_color", done ? Theming.Gold : Theming.Cream);
            lines.AddChild(name);
            var state = done ? "Obtenu" : a.Goal > 1 ? $"{Shown(a, _profile.Progress(a))} / {Shown(a, a.Goal)}" : "À faire";
            foreach (var text in (string[])[a.Description, $"{state}  ·  {a.Xp} XP"])
            {
                var line = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(280, 0) };
                line.AddThemeFontSizeOverride("font_size", 12);
                line.AddThemeColorOverride("font_color", new Color("b4b6bd"));
                lines.AddChild(line);
            }
            card.AddChild(lines);
            grid.AddChild(card);
        }
        AddButton(box, "Retour", () => ShowMenu());

        static string Shown(Achievement a, int value) => a.Counter == "seconds" ? $"{value / 60} min" : value.ToString();
    }
}
