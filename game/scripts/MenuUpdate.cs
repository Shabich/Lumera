using Godot;

namespace Lumera.Game;

/// <summary>L'attente d'une mise à jour : une barre qui avance, pour savoir que ça tourne.</summary>
public sealed partial class Main
{
    private void ShowDownload(string version)
    {
        var box = Screen($"Version {version}", 560);
        _installText = new Label { Text = "Connexion…", HorizontalAlignment = HorizontalAlignment.Center };
        box.AddChild(_installText);
        _installBar = new ProgressBar { CustomMinimumSize = new Vector2(0, 26), MaxValue = 100, ShowPercentage = false };
        box.AddChild(_installBar);
        AddButton(box, "Annuler", () => _stopInstall?.Cancel());
    }

    private void ShowProgress()
    {
        if (_installText is not { } text || _installBar is not { } bar || !IsInstanceValid(text) || !IsInstanceValid(bar)) return;
        long done = Interlocked.Read(ref _received), total = Interlocked.Read(ref _expected);
        if (done == 0 || total <= 0) return;
        // La vitesse se mesure à partir de ce qu'on reçoit maintenant, pas de ce qui était déjà là.
        // Un autre total : on est passé à l'archive complète, la mesure recommence.
        if (_resumed < 0 || total != _measured) (_resumed, _receivingSince, _measured) = (done, Time.GetTicksMsec(), total);
        if (done >= total)
        {
            bar.Value = 100;
            text.Text = "Vérification et installation… le jeu va redémarrer.";
            return;
        }
        bar.Value = 100.0 * done / total;
        var seconds = (Time.GetTicksMsec() - _receivingSince) / 1000.0;
        var speed = seconds > 2 ? (done - _resumed) / seconds : 0;
        var left = speed > 0 ? (total - done) / speed : -1;
        text.Text = $"{100 * done / total} %  —  {done / 1e6:F1} / {total / 1e6:F1} Mo" +
            (speed > 0 ? $"  —  {speed / 1e6:F1} Mo/s" : "") +
            (left < 0 ? "" : left < 90 ? $"  —  encore {left:F0} s" : $"  —  encore {left / 60:F0} min");
    }
}
