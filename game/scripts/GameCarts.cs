using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>
/// Les chariots : ceux de la cité (leur place vient de l'heure, pareille pour tous) et ceux que les
/// joueurs posent (l'hôte les fait rouler). On monte dedans, on roule, on descend.
/// </summary>
public sealed partial class Game
{
    private readonly Carts _carts = new();
    private readonly Dictionary<int, (CartView View, double Rumble)> _cartViews = [];
    /// <summary>Les chariots qu'on voit : numéro, place et vitesse.</summary>
    private readonly List<(Cart Cart, CartPose Pose)> _cartsSeen = [];
    /// <summary>Le chariot où l'on est assis (négatif : un chariot de la cité).</summary>
    private int? _inCart;
    private double _cartSince, _sincePush;
    private float _sentPush;

    private const float CartSight = 64;

    private void LoadCarts()
    {
        if (Arrival is null && _world.Storage is { } storage) _carts.Load(storage.LoadCarts());
    }

    /// <summary>Chez un ami, les chariots sont les siens : on n'écrit rien.</summary>
    private List<CartState>? SaveCarts() => Session is ClientSession ? null : _carts.Save();

    private void UpdateCarts(double delta, bool frozen)
    {
        if (!frozen) _carts.Update(_world.Peek, delta);
        _cartsSeen.Clear();
        var here = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        foreach (var cart in _carts.All)
            if (_world.Peek(cart.Cell) is { } rail && Rails.Is(rail))
                _cartsSeen.Add((cart, CartMotion.Pose(rail, cart.Cell, cart.Way, cart.T)));
        if (_world.Generator.DwarfCityAt(_body.X, _body.Y, _body.Z) is { } city)
            foreach (var (cart, rail) in CityCarts.All(city, _world.SailTime))
                // La voie démontée par un joueur : le chariot n'y passe plus.
                if (_world.Peek(cart.Cell) is { } there && Rails.IsTrack(there))
                    _cartsSeen.Add((cart, CartMotion.Pose(rail, cart.Cell, cart.Way, cart.T)));

        var seen = new HashSet<int>();
        var rolling = 0;
        foreach (var (cart, pose) in _cartsSeen.OrderBy(c => here.DistanceSquaredTo(new Vector3((float)c.Pose.X, (float)c.Pose.Y, (float)c.Pose.Z))))
        {
            var target = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
            var distance = here.DistanceTo(target);
            if (distance > CartSight) continue;
            seen.Add(cart.Id);
            // Chargé ou vidé : on refait le chariot.
            if (_cartViews.TryGetValue(cart.Id, out var entry) && entry.View.Loaded != cart.Loaded)
            {
                entry.View.QueueFree();
                _cartViews.Remove(cart.Id);
            }
            if (!_cartViews.TryGetValue(cart.Id, out entry))
            {
                var view = new CartView(cart.Loaded);
                view.Position = target;
                view.Rotation = new Vector3(pose.Pitch, pose.Yaw, 0);
                AddChild(view);
                _cartViews[cart.Id] = entry = (view, 0);
            }
            var smooth = Session is ClientSession ? (float)Math.Min(1, delta * 14) : 1;
            entry.View.Position = entry.View.Position.DistanceSquaredTo(target) > 9 ? target : entry.View.Position.Lerp(target, smooth);
            var turn = (float)Math.Min(1, delta * 16);
            entry.View.Rotation = new Vector3(Mathf.LerpAngle(entry.View.Rotation.X, pose.Pitch, turn), Mathf.LerpAngle(entry.View.Rotation.Y, pose.Yaw, turn), 0);
            entry.View.Roll((float)(cart.Speed * delta));
            var rumble = entry.Rumble - delta;
            // Seuls les deux plus proches grondent.
            if (Math.Abs(cart.Speed) > 0.3 && distance < 22 && rolling++ < 2 && rumble <= 0 && !frozen)
            {
                _sounds.PlayAt(Sound.Chariot, target);
                rumble = Math.Clamp(1.6 / Math.Abs(cart.Speed), 0.22, 0.9);
            }
            _cartViews[cart.Id] = (entry.View, rumble);
        }
        foreach (var id in _cartViews.Keys.Where(id => !seen.Contains(id)).ToArray())
        {
            _cartViews[id].View.QueueFree();
            _cartViews.Remove(id);
        }
        SitInCart(delta);
    }

    /// <summary>Le corps suit le chariot.</summary>
    private void SitInCart(double delta)
    {
        if (_inCart is not { } id) return;
        _cartSince += delta;
        var found = _cartsSeen.FindIndex(c => c.Cart.Id == id);
        // Disparu, ou l'hôte a donné la place à un autre.
        if (found < 0 || id > 0 && _cartSince > 1 && _cartsSeen[found].Cart.Rider != MyId)
        {
            LeaveCart();
            return;
        }
        var at = _cartViews.TryGetValue(id, out var entry) ? entry.View.Position
            : new Vector3((float)_cartsSeen[found].Pose.X, (float)_cartsSeen[found].Pose.Y, (float)_cartsSeen[found].Pose.Z);
        (_body.X, _body.Y, _body.Z, _body.VelocityY) = (at.X, at.Y + 0.3, at.Z, 0);
    }

    /// <summary>Assis : avancer pousse vers là où l'on regarde, reculer freine ; Espace fait descendre.</summary>
    private void CartControl(double delta)
    {
        if (_inCart is not { } id) return;
        Live(delta);
        _actionCooldown -= delta;
        if (Pressed(Act.Jump) || Pressed(Act.Descend))
        {
            LeaveCart();
            return;
        }
        if (id > 0 && _carts.Find(id) is { } cart && _cartsSeen.FirstOrDefault(c => c.Cart.Id == id) is { Cart: not null } seen)
        {
            var forward = (Pressed(Act.Forward) ? 1f : 0) - (Pressed(Act.Back) ? 1 : 0);
            // Regarder vers l'arrière du chariot : « avancer » le fait repartir par là.
            var along = MathF.Cos(seen.Pose.Yaw - _yaw);
            var push = along < -0.2f ? -forward : forward;
            _carts.Push(MyId, push);
            _sincePush += delta;
            if (Session is ClientSession guest && (push != _sentPush || _sincePush > 0.2))
            {
                guest.PushCart(push);
                (_sentPush, _sincePush) = (push, 0);
            }
        }
        if (!Frozen && Pointer.Mode == Input.MouseModeEnum.Captured && _actionCooldown <= 0 && Input.IsMouseButtonPressed(MouseButton.Right))
        {
            LeaveCart();
            _actionCooldown = 0.4;
        }
    }

    public void LeaveCart()
    {
        if (_inCart is not { } id) return;
        _inCart = null;
        if (id > 0)
        {
            _carts.Leave(MyId);
            (Session as ClientSession)?.LeaveCart();
        }
        _body.Unhook();
        // On enjambe le bord : à côté s'il y a la place, sinon sur le chariot.
        var right = new Vector3(MathF.Cos(_yaw), 0, -MathF.Sin(_yaw));
        foreach (var side in (float[])[1.2f, -1.2f])
        foreach (var up in (int[])[0, 1])
        {
            int x = (int)Math.Floor(_body.X + right.X * side), y = (int)Math.Floor(_body.Y) + up, z = (int)Math.Floor(_body.Z + right.Z * side);
            bool Free(int h) => _world.Peek(new BlockPos(x, h, z)) is { } b && !Blocks.IsSolid(b);
            if (!Free(y) || !Free(y + 1) || Free(y - 1)) continue;
            (_body.X, _body.Y, _body.Z) = (x + 0.5, y + 0.05, z + 0.5);
            return;
        }
        _body.Y += 0.6;
    }

    /// <summary>Le chariot sous le repère du milieu, ou null.</summary>
    private Cart? TargetCart(float reach = 4.5f)
    {
        if (_inCart is not null || _body.Mount is not null) return null;
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var direction = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        Cart? found = null;
        var best = reach;
        foreach (var (cart, pose) in _cartsSeen)
        {
            var min = new Vector3((float)pose.X - 0.55f, (float)pose.Y, (float)pose.Z - 0.55f);
            if (RayBox(eye, direction, min, min + new Vector3(1.1f, 0.95f, 1.1f)) is { } distance && distance < best)
                (best, found) = (distance, cart);
        }
        return found;
    }

    /// <summary>Clic droit : monter dans un chariot, ou en poser un sur un rail.</summary>
    private bool UseCart()
    {
        if (TargetCart() is { } cart)
        {
            _actionCooldown = 0.5;
            if (cart.Id > 0)
            {
                if (cart.Rider >= 0 || !_carts.Board(cart.Id, MyId))
                {
                    _hud.Announce("Ce chariot est déjà pris.");
                    return true;
                }
                (Session as ClientSession)?.BoardCart(cart.Id);
            }
            (_inCart, _cartSince, _sentPush) = (cart.Id, 0, 0);
            _body.Unhook();
            _sounds.PlayAt(Sound.Chariot, new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z));
            _hud.Announce(cart.Id > 0 ? "En route ! Avance pour pousser, recule pour freiner, Espace pour descendre."
                : "Tu grimpes sur le minerai. Espace pour descendre.");
            return true;
        }
        if (Held != Items.Chariot) return false;
        if (Target() is not { } hit || _world.Peek(hit.Block) is not { } rail || !Rails.IsTrack(rail))
        {
            _hud.Announce("Un chariot se pose sur un rail.");
            return true;
        }
        _actionCooldown = 0.5;
        if (Session is ClientSession guest) guest.PlaceCart(hit.Block, _yaw);
        else if (_carts.Place(_world.Peek, hit.Block, _yaw) is null) return true;
        if (!Creative) TakeOne();
        _sounds.PlayAt(Sound.Poser, Center(hit.Block));
        return true;
    }

    /// <summary>Essai : une petite voie droite devant soi avec un chariot (1), ou monter dans le chariot le plus proche (2).</summary>
    public void TestCart(int what)
    {
        if (what == 2 && _cartsSeen.Count > 0)
        {
            var here = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
            var near = _cartsSeen.MinBy(c => here.DistanceSquaredTo(new Vector3((float)c.Pose.X, (float)c.Pose.Y, (float)c.Pose.Z)));
            (_inCart, _cartSince) = (near.Cart.Id, 0);
            if (near.Cart.Id > 0) _carts.Board(near.Cart.Id, MyId);
            return;
        }
        int fx = (int)Math.Round(-Math.Sin(_yaw)), fz = (int)Math.Round(-Math.Cos(_yaw));
        int x = (int)Math.Floor(_body.X), y = (int)Math.Floor(_body.Y), z = (int)Math.Floor(_body.Z);
        for (var i = 2; i <= 9; i++)
        {
            var p = new BlockPos(x + fx * i, y, z + fz * i);
            _world.Place(p, Rails.Straight(fx != 0 ? 1 : 0));
            _view.Refresh(p);
        }
        _carts.Place(_world.Peek, new BlockPos(x + fx * 4, y, z + fz * 4), _yaw);
        _bag.Add(Items.Chariot, 3);
        _hud.Refresh();
    }

    /// <summary>Clic gauche sur un chariot : le reprendre.</summary>
    private bool HitCart()
    {
        if (TargetCart() is not { } cart) return false;
        StopMining();
        if (_actionCooldown > 0) return true;
        _actionCooldown = 0.5;
        if (cart.Id < 0) _hud.Announce("C'est un chariot des Martelins : il leur sert.");
        else if (cart.Rider >= 0) _hud.Announce("Quelqu'un est dedans.");
        else if (Session is ClientSession guest) guest.TakeCart(cart.Id);
        else if (_bag.Room(new Stack(Items.Chariot, 1)) > 0 && _carts.Remove(cart.Id))
        {
            _bag.Add(Items.Chariot, 1);
            _hud.Refresh();
            _sounds.Play(Sound.Ramasse);
        }
        else _hud.Announce("Ton sac est plein.");
        return true;
    }
}

/// <summary>Un chariot à l'écran : sa caisse et ses quatre roues qui tournent.</summary>
public sealed partial class CartView : Node3D
{
    private static readonly Dictionary<(bool, Limb, bool), ArrayMesh?> Meshes = [];
    private readonly List<Node3D> _wheels = [];

    public readonly bool Loaded;

    public CartView(bool loaded)
    {
        Loaded = loaded;
        foreach (var limb in (Limb[])[Limb.Body, Limb.LegFL, Limb.LegFR, Limb.LegBL, Limb.LegBR])
        {
            var pivot = limb == Limb.Body ? Vector3.Zero : ToGodot(CartModel.Wheels.First(w => w.Limb == limb).At);
            var node = new Node3D { Position = pivot };
            AddChild(node);
            if (limb != Limb.Body) _wheels.Add(node);
            foreach (var glow in (bool[])[false, true])
            {
                if (!Meshes.TryGetValue((loaded, limb, glow), out var mesh))
                    Meshes[(loaded, limb, glow)] = mesh = CreatureView.Merge(CartModel.Build(loaded).Where(t => t.Limb == limb), pivot, glow);
                if (mesh is not null) node.AddChild(new MeshInstance3D { Mesh = mesh });
            }
        }
    }

    public void Roll(float run)
    {
        foreach (var wheel in _wheels) wheel.RotateX(-run / CartModel.Axle);
    }

    private static Vector3 ToGodot(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
