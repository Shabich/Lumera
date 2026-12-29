using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Le pillage des écumeurs : ce qu'ils prennent revient quand leur navire est vidé.</summary>
public sealed partial class Game
{
    private readonly List<(int Item, int Count)> _booty = [];

    private void Plunder()
    {
        var filled = _bag.Slots.Where(s => s is not null).ToList();
        if (filled.Count == 0 || GD.Randf() > 0.5f) return;
        var item = filled[(int)(GD.Randi() % (uint)filled.Count)]!.Item;
        var taken = _bag.Remove(item, 3);
        _booty.Add((item, taken));
        _hud.Announce($"Un écumeur te vole : {Items.Get(item).Name} ×{taken} ! Vide leur navire pour le reprendre.");
        _hud.Refresh();
    }

    private void Recover()
    {
        if (_booty.Count == 0 || _world.Generator.ShipAt(_body.X, _body.Z) is not { Kind: ShipKind.Pirate }) return;
        var wild = Session is ClientSession guest ? guest.Wild : _wildlife.All;
        if (wild.Any(c => Wildlife.IsPirate(c.Species))) return;
        foreach (var (item, count) in _booty) _bag.Keep(item, count);
        _booty.Clear();
        _bag.Reclaim();
        _hud.Announce("Le navire est à toi : tu reprends ce qu'on t'avait pris.");
        _hud.Refresh();
    }
}
