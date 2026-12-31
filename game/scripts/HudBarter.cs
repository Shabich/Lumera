using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'écran de marchandage, par-dessus le jeu comme le sac.</summary>
public sealed partial class Hud
{
    private BarterPanel _trade = null!;

    public bool BarterOpen => _trade.Visible;

    private void AddBarter(Control root)
    {
        _trade = new BarterPanel(_materials, _bag)
        {
            Traded = ware =>
            {
                Refresh();
                Bartered?.Invoke(ware);
            },
            Closing = () =>
            {
                CloseBarter();
                Pointer.Mode = Input.MouseModeEnum.Captured;
            },
        };
        root.AddChild(_trade);
    }

    /// <summary>Une affaire vient d'être conclue.</summary>
    public Action<Ware>? Bartered;

    public void OpenBarter(Barter barter, int city, DwarfGoods goods, string title, Func<double> now, Func<int?>? left = null)
    {
        _trade.Open(barter, city, goods, title, now, left);
        _bottom.Visible = false;
    }

    /// <summary>Ferme le marchandage ; faux s'il n'était pas ouvert.</summary>
    public bool CloseBarter()
    {
        if (!_trade.Visible) return false;
        _trade.Visible = false;
        _bottom.Visible = true;
        return true;
    }
}
