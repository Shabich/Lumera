using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Au premier lancement : choisir le pseudo que les amis verront.</summary>
public sealed partial class Main
{
    private void ShowFirstScreen()
    {
        if (_settings.Name == Settings.DefaultName) AskName();
        else ShowMenu();
    }

    private void AskName()
    {
        var name = "";
        var box = Screen("Choisis ton pseudo", 560);
        box.AddChild(Note("C'est le nom que tes amis verront. Évite ton vrai nom.", 16));
        var field = new LineEdit { PlaceholderText = "Ton pseudo", MaxLength = Settings.MaxName, Alignment = HorizontalAlignment.Center };
        field.TextChanged += text => name = text;
        field.TextSubmitted += text => KeepName(text);
        box.AddChild(field);
        AddButton(box, "Valider", () => KeepName(name));
        AddButton(box, "Plus tard", () => ShowMenu());
        field.CallDeferred(Control.MethodName.GrabFocus);
    }

    private void KeepName(string text)
    {
        if (SaveName(text)) ShowMenu();
    }

    /// <summary>Retient le pseudo ; un champ vide ne change rien.</summary>
    private bool SaveName(string text)
    {
        if (text.Trim().Length == 0) return false;
        _playerName = Protocol.CleanName(text);
        _settings = _settings with { Name = _playerName };
        _settings.Save(SettingsFile);
        return true;
    }
}
