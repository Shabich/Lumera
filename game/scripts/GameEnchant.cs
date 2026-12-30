using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>L'autel de Dorrun : clic droit avec un outil ou une arme en main.</summary>
public sealed partial class Game
{
    private bool UseAltar()
    {
        if (TargetCreature() is not null || Target() is not { } hit || _world.Peek(hit.Block) != Block.AutelDorrun) return false;
        _actionCooldown = 0.6;
        if (_bag.Slots[_slot] is not { } stack || Durability.MaxUses(stack.Item) == 0)
            _hud.Announce("Prends en main l'outil ou l'arme à présenter au Dormeur de pierre.");
        else OpenAltar();
        return true;
    }

    private void OpenAltar()
    {
        StopMining();
        _hud.OpenAltar(_slot);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Ferme l'autel s'il est ouvert.</summary>
    private bool CloseAltar() => _hud.CloseAltar();

    /// <summary>Test : une pioche en main, de quoi faire les offrandes, et l'autel ouvert.</summary>
    public void GiveOfferings()
    {
        _bag.Add((int)Kit.Find(Kit.Families.Length - 2, "Pierre ciselée").First, 48);
        _bag.Add((int)Block.Lunargent, 12);
        _bag.Add((int)Block.Cristal, 8);
        _bag.Add(Items.Croc, 7);
        _bag.Helped.Add(People.Orune);
        _hud.Refresh();
    }

    public void TestShrine()
    {
        _bag.Slots[0] = new Stack(Items.PiocheLunargent, 1, 500);
        _bag.Slots[1] = new Stack(Items.EpeePierre, 1);
        _bag.Add((int)Kit.Find(Kit.Families.Length - 2, "Pierre ciselée").First, 40);
        _bag.Add((int)Block.Lunargent, 9);
        _bag.Add((int)Block.Cristal, 8);
        _bag.Add(Items.Croc, 7);
        _bag.Helped.Add(People.Orune);
        // Un premier niveau déjà accordé : on voit le reflet et la suite.
        Enchants.Offer(_bag, 0, Enchantment.Endurance);
        _bag.Add((int)Kit.Find(Kit.Families.Length - 2, "Pierre ciselée").First, 16);
        _bag.Add((int)Block.Lunargent, 4);
        _slot = 0;
        _hud.Select(0);
        OpenAltar();
    }
}
