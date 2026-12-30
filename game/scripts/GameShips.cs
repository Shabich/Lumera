using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Les navires qui voguent, la vie à bord et le pillage des écumeurs.</summary>
public sealed partial class Game
{
    private readonly ShipDeck _ships = new();
    private readonly Dictionary<Ship, Node3D> _fleet = [];
    private readonly HashSet<Ship> _inSight = [];
    /// <summary>Pour les photos : les navires restent à l'ancre, sinon ils sortent du cadre avant le déclic.</summary>
    private bool _anchored;

    /// <summary>Avance le temps de navigation et place les navires proches. Un navire n'est dessiné qu'une fois.</summary>
    private void UpdateShips(bool frozen, double delta)
    {
        if (!frozen && !_anchored) _world.SailTime += delta;
        double range = _view.Radius * 16 + 24;
        _inSight.Clear();
        foreach (var ship in _world.Generator.ShipsAround(_body.X, _body.Z, (int)(range / 160) + 1))
        {
            var pose = ship.PoseAt(_world.SailTime);
            double dx = pose.X - _body.X, dz = pose.Z - _body.Z;
            if (dx * dx + dz * dz > range * range) continue;
            _inSight.Add(ship);
            var fresh = !_fleet.TryGetValue(ship, out var node);
            if (fresh) _fleet[ship] = node = BuildShipView(ship);
            node!.Position = new Vector3((float)pose.X, 0, (float)pose.Z);
            node.Rotation = new Vector3(0, -(float)pose.Heading, 0);
            if (fresh) AddChild(node);
        }
        foreach (var gone in _fleet.Keys.Where(s => !_inSight.Contains(s)).ToArray())
        {
            _fleet[gone].QueueFree();
            _fleet.Remove(gone);
        }
    }

    private Node3D BuildShipView(Ship ship)
    {
        var node = new Node3D();
        foreach (var (u, y, v, solid, liquid) in ShipHull.Of(ship).Meshes())
            foreach (var (data, material) in new[] { (solid, _materials.Solid), (liquid, _materials.Water) })
                if (!data.IsEmpty)
                    // La case centrale du navire est à cheval sur son axe de rotation.
                    node.AddChild(new MeshInstance3D { Mesh = WorldView.ToMesh(data, material), Position = new Vector3(u - 0.5f, y, v - 0.5f) });
        return node;
    }

    /// <summary>Le bloc de navire visé, ou null.</summary>
    private (Ship Ship, Block Block, float Distance)? ShipAhead(float reach = Reach)
    {
        var d = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        return _world.AimAtShip(_body.X, _body.Y + PlayerBody.EyeHeight, _body.Z, new(d.X, d.Y, d.Z), reach);
    }

    /// <summary>Clic droit à bord : seul le coffre s'ouvre, le reste du navire ne se modifie pas.</summary>
    private bool UseShip()
    {
        if (ShipAhead() is not var (ship, block, _)) return false;
        if (!Blocks.IsChest(block)) return true;
        // Un monde enregistré avant les navires mobiles n'a pas toujours ce coffre.
        if (_world.ChestAt(ship.Strongbox) is null) _hud.Announce("Ce coffre est vide depuis longtemps.");
        else OpenChest(ship.Strongbox);
        return true;
    }

    /// <summary>Test : se place au-dessus du navire le plus proche du départ (0) ou à cette distance de son flanc.</summary>
    public void GoToShip(int distance, ShipKind? kind = null)
    {
        var ship = _world.Generator.ShipsAround(0, 0, 6).Where(s => kind is null || s.Kind == kind)
            .MinBy(s => (long)s.X * s.X + (long)s.Z * s.Z)!;
        var pose = ship.PoseAt(_world.SailTime);
        if (distance == 1)
        {
            // Sur le pont, à côté du grand mât, tourné vers la proue.
            (_body.X, _body.Z) = pose.World(1.5, 2.5);
            (_body.Y, _body.Flying, _yaw) = (Ship.Deck + 1.1, false, pose.WorldYaw(-Mathf.Pi / 2));
            return;
        }
        _anchored = true;
        (_body.X, _body.Z) = pose.World(distance * 0.3, distance);
        (_body.Y, _body.Flying) = (Ship.Deck + distance * 0.35, true);
        _yaw = (float)Math.Atan2(-(pose.X - _body.X), -(pose.Z - _body.Z));
    }

    private readonly List<(int Item, int Count, int Wear, int Enchant)> _booty = [];

    private void Plunder()
    {
        var filled = Enumerable.Range(0, Bag.Size).Where(i => _bag.Slots[i] is not null).ToList();
        if (filled.Count == 0 || GD.Randf() > 0.5f) return;
        var index = filled[(int)(GD.Randi() % (uint)filled.Count)];
        var (item, _, wear, enchant) = _bag.Slots[index]!;
        int taken;
        // Un outil part avec son usure et ses enchantements : le reprendre ne le change pas.
        if (Durability.MaxUses(item) > 0) (_bag.Slots[index], taken) = (null, 1);
        else taken = _bag.Remove(item, 3);
        _booty.Add((item, taken, wear, enchant));
        _hud.Announce($"Un écumeur te vole : {Items.Get(item).Name} ×{taken} ! Vide leur navire pour le reprendre.");
        _hud.Refresh();
    }

    private double _boarded;

    private List<int[]>? SaveBooty() => _booty.Count == 0 ? null : [.. _booty.Select(b => new[] { b.Item, b.Count, b.Wear, b.Enchant })];

    private void LoadBooty(List<int[]>? saved)
    {
        foreach (var entry in saved ?? [])
            // Les vieilles parties n'ont que l'objet et le nombre.
            if (entry is [var item, var count, ..] && Items.IsKnown(item) && count > 0)
            {
                var enchant = Enchants.Clamp(item, entry.Length > 3 ? entry[3] : 0);
                _booty.Add((item, count, Durability.Clamp(item, entry.Length > 2 ? entry[2] : 0, enchant), enchant));
            }
    }

    private void Recover(double delta)
    {
        if (_booty.Count == 0 || _world.ShipNear(_body.X, _body.Y, _body.Z) is not { Kind: ShipKind.Pirate } ship)
        {
            _boarded = 0;
            return;
        }
        // Les écumeurs mettent un instant à reparaître : un pont encore vide n'est pas un navire pris.
        if ((_boarded += delta) < 4) return;
        var wild = Session is ClientSession guest ? guest.Wild : _wildlife.All;
        if (_world.PiratesAboard(ship, wild)) return;
        foreach (var (item, count, wear, enchant) in _booty) _bag.Keep(item, count, wear, enchant);
        _booty.Clear();
        _bag.Reclaim();
        _hud.Announce("Le navire est à toi : tu reprends ce qu'on t'avait pris.");
        _hud.Refresh();
    }
}
