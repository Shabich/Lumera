using Godot;

namespace Lumera.Game;

/// <summary>
/// La souris du jeu. Pendant les essais automatiques (--essais=1), elle est seulement « imaginée » :
/// celle de l'ordinateur n'est jamais attrapée, et les fichiers du joueur ne sont pas touchés.
/// </summary>
internal static class Pointer
{
    private static Input.MouseModeEnum _imagined;
    /// <summary>Dossier à part pour les fichiers du joueur pendant les essais, sinon null.</summary>
    public static string? TrialFolder;

    public static Input.MouseModeEnum Mode
    {
        get => TrialFolder is null ? Input.MouseMode : _imagined;
        set
        {
            if (TrialFolder is null) Input.MouseMode = value;
            else _imagined = value;
        }
    }

    public static string UserFile(string name) =>
        TrialFolder is { } folder ? System.IO.Path.Combine(folder, name) : ProjectSettings.GlobalizePath("user://" + name);
}
