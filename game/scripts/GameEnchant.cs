using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les autels des divinités, et les effets de leurs enchantements en partie.</summary>
public sealed partial class Game
{
    /// <summary>Ce qu'on a posé soi-même pendant cette partie : « Main heureuse » ne le double pas.</summary>
    private readonly HashSet<BlockPos> _placed = [];
    private Pristine? _pristine;

    private bool UseAltar()
    {
        if (TargetCreature() is not null || Target() is not { } hit || _world.Peek(hit.Block) is not { } block ||
            Gods.FromAltar(block) is not { } deity) return false;
        _actionCooldown = 0.6;
        if (_bag.Slots[_slot] is not { } stack || !Enchants.Fits(stack.Item, deity.God))
            _hud.Announce($"Prends en main ce que tu veux présenter à {deity.Name} : " +
                string.Join(" ou ", deity.Enchantments.Select(Enchants.Target).Distinct()) + ".");
        else OpenAltar(deity.God);
        return true;
    }

    private void OpenAltar(God god)
    {
        StopMining();
        _hud.OpenAltar(god, _slot);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Ferme l'autel s'il est ouvert.</summary>
    private bool CloseAltar() => _hud.CloseAltar();

    /// <summary>« Main heureuse » : combien de fois ramasser ce que donne le bloc qu'on vient de casser (1 ou 2).</summary>
    private int Harvests(BlockPos pos, Block block, int held)
    {
        var enchant = held == Held ? _bag.Slots[_slot]?.Enchant ?? 0 : 0;
        if (!Enchants.Doubles(enchant, held, block, Random.Shared.NextDouble()) || _placed.Contains(pos)) return 1;
        _pristine ??= new Pristine(_world.Generator);
        return _pristine.Is(pos, block) ? 2 : 1;
    }

    /// <summary>« Butin généreux » de l'arme en main.</summary>
    private int Looting => Enchants.Level(_bag.Slots[_slot]?.Enchant ?? 0, Enchantment.ButinGenereux);

    /// <summary>Test : de quoi faire les offrandes à cette divinité, ses niveaux I et II.</summary>
    public void GiveOfferings(God god = God.Dorrun)
    {
        for (var level = 1; level <= 2; level++)
            foreach (var offering in Enchants.Cost(god, level))
                _bag.Add(offering.Accepts.Count > 1 ? offering.Accepts[^2] : offering.Accepts[0], offering.Count * 3);
        _bag.Helped.Add(Gods.Of(god).People);
        _hud.Refresh();
    }

    /// <summary>Test : l'autel ouvert avec, en main, un objet que la divinité accepte.</summary>
    public void TestShrine(God god = God.Dorrun)
    {
        _bag.Slots[0] = god switch
        {
            God.Dorrun => new Stack(Items.PiocheLunargent, 1, 500),
            God.Yshael => new Stack(Items.EpeeLunargent, 1),
            God.Oume => new Stack(Items.EpeePierre, 1),
            _ => new Stack(Items.CapeCristal, 1),
        };
        GiveOfferings(god);
        // Un premier niveau déjà accordé : on voit le reflet et la suite.
        Enchants.Offer(_bag, 0, Gods.Of(god).Enchantments[0]);
        _slot = 0;
        _hud.Select(0);
        OpenAltar(god);
    }
}
