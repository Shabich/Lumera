using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le panneau de l'autel d'une divinité, par-dessus le jeu comme le sac.</summary>
public sealed partial class Hud
{
    private AltarPanel _altar = null!;

    public bool AltarOpen => _altar.Visible;

    private void AddAltar(Control root)
    {
        _altar = new AltarPanel(_materials, _bag)
        {
            Offered = text =>
            {
                Announce(text);
                Enchanted?.Invoke();
                Refresh();
            },
            Closing = () =>
            {
                CloseAltar();
                Input.MouseMode = Input.MouseModeEnum.Captured;
            },
        };
        root.AddChild(_altar);
    }

    /// <summary>Une offrande vient d'être acceptée (pour le son).</summary>
    public Action? Enchanted;

    public void OpenAltar(God god, int slot)
    {
        _altar.Open(god, slot);
        _bottom.Visible = false;
    }

    /// <summary>Ferme l'autel ; faux s'il n'était pas ouvert.</summary>
    public bool CloseAltar()
    {
        if (!_altar.Visible) return false;
        _altar.Visible = false;
        _bottom.Visible = true;
        return true;
    }
}
