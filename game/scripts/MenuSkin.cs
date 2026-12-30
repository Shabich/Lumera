using Godot;
using Lumera.Core;
using Skin = Lumera.Core.Skin;

namespace Lumera.Game;

/// <summary>L'écran « Mon apparence » : partir d'un modèle, puis changer chaque détail.</summary>
public sealed partial class Main
{
    private void ShowSkin()
    {
        var box = Screen("Mon apparence", 720);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 26);
        box.AddChild(columns);
        var left = new VBoxContainer();
        columns.AddChild(left);
        var right = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 4);
        columns.AddChild(right);

        var holder = new CenterContainer { CustomMinimumSize = new Vector2(300, 380) };
        left.AddChild(holder);
        var refresh = new List<Action>();
        Skin Current() => Skin.From(_settings.Look) ?? Skin.Presets[Math.Clamp(_settings.Look, 0, Skin.Presets.Length - 1)];
        void Draw()
        {
            foreach (var old in holder.GetChildren())
            {
                holder.RemoveChild(old);
                old.QueueFree();
            }
            var shown = Preview(Species.Veilleur, _settings.Look, new Vector3(0, 1.5f, 3f));
            shown.CustomMinimumSize = new Vector2(300, 380);
            holder.AddChild(shown);
            foreach (var update in refresh) update();
        }
        void Keep(int look)
        {
            _settings = _settings with { Look = look };
            _settings.Save(SettingsFile);
            if (_game is not null) _game.Appearance = look;
            Draw();
        }

        // Une ligne : ◀ valeur ▶. L'écran ne se redessine pas, on reste où l'on est.
        void Line(string title, Func<string> value, Action<int> step)
        {
            var row = new HBoxContainer();
            right.AddChild(row);
            row.AddChild(new Label { Text = title, CustomMinimumSize = new Vector2(120, 0) });
            AddButton(row, "◀", () => step(-1));
            var label = Centered(new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            row.AddChild(label);
            AddButton(row, "▶", () => step(1));
            refresh.Add(() => label.Text = value());
        }
        void Choice(string title, string[] names, Func<Skin, int> get, Func<Skin, int, Skin> set) =>
            Line(title, () => names[get(Current())], by => Keep(set(Current(), (get(Current()) + by + names.Length) % names.Length).Code));

        var pseudo = new HBoxContainer();
        right.AddChild(pseudo);
        pseudo.AddChild(new Label { Text = "Pseudo", CustomMinimumSize = new Vector2(120, 0) });
        var field = new LineEdit
        {
            Text = _settings.Name, MaxLength = Settings.MaxName, Alignment = HorizontalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        field.TextChanged += text => SaveName(text);
        pseudo.AddChild(field);

        var model = Skin.From(_settings.Look) is null ? _settings.Look : 0;
        Line("Modèle", () => Skin.From(_settings.Look) is null ? $"{model + 1} / {Skin.Presets.Length}" : "personnalisé", by =>
        {
            model = (model + by + Skin.Presets.Length) % Skin.Presets.Length;
            Keep(model);
        });
        Choice("Silhouette", ["Homme", "Femme"], s => s.Woman ? 1 : 0, (s, v) => s with { Woman = v == 1 });
        Choice("Peau", Skin.Tones, s => s.Tone, (s, v) => s with { Tone = v });
        Choice("Coiffure", Skin.Styles, s => s.Style, (s, v) => s with { Style = v });
        Choice("Cheveux", Skin.HairColors, s => s.Hair, (s, v) => s with { Hair = v });
        Choice("Barbe", ["Non", "Oui"], s => s.Beard ? 1 : 0, (s, v) => s with { Beard = v == 1 });
        Choice("Yeux", Skin.EyeColors, s => s.Eyes, (s, v) => s with { Eyes = v });
        Choice("Tenue", Skin.Outfits, s => s.Outfit, (s, v) => s with { Outfit = v });
        Choice("Accessoire", Skin.Extras, s => s.Extra, (s, v) => s with { Extra = v });
        Choice("Sa couleur", Skin.Accents, s => s.Accent, (s, v) => s with { Accent = v });

        Draw();
        if (_game?.Session is not null) box.AddChild(Note("Tes amis verront le changement à la prochaine partie."));
        AddButton(box, "Retour", () => ShowMenu());
    }
}
