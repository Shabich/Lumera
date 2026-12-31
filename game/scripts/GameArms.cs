using Godot;
using Lumera.Core;
using Lumera.Core.Net;
using NVector3 = System.Numerics.Vector3;

namespace Lumera.Game;

/// <summary>L'arsenal en partie : tirer, bander, lever le pavois, et montrer les projectiles.</summary>
public sealed partial class Game
{
    private bool _drawing, _guard;
    private double _charge, _parried;
    private byte _stance;
    private readonly Dictionary<int, (Node3D Node, int Weapon)> _flying = [];
    private MeshInstance3D? _cord;

    private IReadOnlyList<Shot> Shots => Session is ClientSession guest ? guest.Shots : _wildlife.Shots;
    private int MyId => Session is ClientSession guest ? guest.Me : 0;

    /// <summary>Le harpon ou le volant est parti : la main est vide jusqu'à son retour.</summary>
    private bool Out(int item, int player) =>
        Arms.Of(item) is { } arm && Arms.Returns(arm.Kind) && Shots.Any(s => s.Owner == player && s.Weapon == item);

    private Vector3 ArmAim => -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;

    /// <summary>Clic droit avec une arme ; vrai s'il a servi à l'arme (sinon, le geste ordinaire).</summary>
    private bool ArmControl(double delta)
    {
        var arm = Arms.Of(Held);
        var right = Input.IsMouseButtonPressed(MouseButton.Right);
        if (arm is null || Input.IsMouseButtonPressed(MouseButton.Left) || _hands.Eating)
        {
            LowerArms();
            return false;
        }
        if (arm.Kind == ArmKind.Shield)
        {
            _guard = right && (_guard || !Interactive());
            // Le pavois levé ralentit.
            if (_guard) _body.Hamper(0.45);
            return _guard;
        }
        if (!arm.Shoots) return false;
        if (_drawing)
        {
            if (right)
            {
                _charge = Math.Min(1, _charge + delta / arm.Draw);
                _hud.SetProgress(_charge);
                return true;
            }
            var charge = _charge;
            LowerArms();
            Shoot(arm, charge);
            return true;
        }
        if (!right || Interactive()) return false;
        if (_actionCooldown > 0 || Out(Held, MyId)) return true;
        if (arm.Ammo != 0 && !Creative && _bag.Count(arm.Ammo) == 0)
        {
            _actionCooldown = 0.8;
            _hud.Announce($"Il te faut : {Items.Get(arm.Ammo).Name}.");
            return true;
        }
        if (arm.Draw <= 0) Shoot(arm, 1);
        else
        {
            (_drawing, _charge) = (true, 0);
            if (arm.Kind is ArmKind.Bow or ArmKind.Sling) _sounds.Play(Sound.BandeArc);
        }
        return true;
    }

    /// <summary>En selle sur la fée-dragon, le clic gauche lui fait cracher un petit trait vers le repère.</summary>
    private bool DragonAttack()
    {
        if (_body.Mount != Species.FeeDragon || !Input.IsMouseButtonPressed(MouseButton.Left)) return false;
        StopMining();
        if (_actionCooldown > 0) return true;
        var forward = ArmAim;
        var head = new Vector3((float)_body.X, (float)_body.Y + 3.7f, (float)_body.Z) + new Vector3(forward.X, 0, forward.Z).Normalized() * 3.6f;
        var d = (_camera.GlobalPosition + forward * 30 - head).Normalized();
        var aim = new NVector3(d.X, d.Y, d.Z);
        if (Session is ClientSession guest) guest.Shoot(Arms.Breath, aim, 1, 0);
        else if (!_wildlife.Fire(Myself, Arms.Breath, aim, 1)) return true;
        _actionCooldown = Arms.BreathCooldown;
        _sounds.Play(Sound.Eclair);
        return true;
    }

    private void LowerArms()
    {
        if (_drawing) _hud.SetProgress(0);
        (_drawing, _guard, _charge) = (false, false, 0);
    }

    /// <summary>Le clic droit a-t-il mieux à faire : une porte, un coffre, un autel, quelqu'un à qui parler ?</summary>
    private bool Interactive()
    {
        if (TargetCart() is not null || Held == Items.Chariot) return true;
        if (TargetCreature() is { } c)
            return c == _walker.Body || c.Species is Species.Kitsa or Species.Neli or Species.Orune or Species.Airan or Species.Martelin || CompanionData.IsMount(c.Species);
        return Target() is { } hit && _world.Peek(hit.Block) is { } block &&
            (Blocks.IsChest(block) || Beds.IsBed(block) || block == Block.Autel || Gods.FromAltar(block) is not null ||
             Kit.SwingOf(block, _yaw) is not null || Rules.IsDoor(block) || Resonance.Is(block) ||
             Essentials.IsSign(block) || Essentials.IsFrame(block) || Essentials.IsCake(block) || Essentials.IsCampfire(block));
    }

    private void Shoot(Arm arm, double charge)
    {
        if (arm.Draw > 0 && charge < Arms.MinCharge) return;
        var d = ArmAim;
        var aim = new NVector3(d.X, d.Y, d.Z);
        var enchant = _bag.Slots[_slot]?.Enchant ?? 0;
        if (Session is ClientSession guest) guest.Shoot(arm.Item, aim, (float)charge, enchant);
        else if (!_wildlife.Fire(Myself, arm.Item, aim, charge, enchant)) return;
        _actionCooldown = arm.Cooldown;
        if (!Creative && arm.Ammo != 0)
        {
            // Le pot se prend dans la main ; les autres munitions n'importe où dans le sac.
            if (arm.Ammo == arm.Item) TakeOne();
            else _bag.Remove(arm.Ammo, 1);
            _hud.Refresh();
        }
        if (arm.Ammo != arm.Item) WearHeld();
        _hands.Swing();
        _sounds.Play(arm.Kind switch
        {
            ArmKind.Bow => Sound.TirArc, ArmKind.Blowpipe => Sound.Sarbacane, ArmKind.Staff => Sound.Eclair, _ => Sound.Lancer,
        });
    }

    /// <summary>Un coup arrêté par le pavois : un choc de bois, et il s'use un peu.</summary>
    private void Parry()
    {
        if (_parried > 0) return;
        _parried = 0.7;
        _sounds.Play(Sound.Parade);
        var front = ArmAim;
        Fx.Spray(_camera.GlobalPosition + front * 0.8f, -front, new Color("fff1c2"), 2.5f, 0.6f);
        WearHeld();
    }

    private bool Guarding(double fromX, double fromZ) => _guard && Arms.Faces(_yaw, _body.X, _body.Z, fromX, fromZ);

    /// <summary>Les sensations propres à une arme quand le coup porte.</summary>
    private void ArmStrike(int held)
    {
        if (Arms.Of(held)?.Kind is not { } kind) return;
        if (kind == ArmKind.Maul) _sounds.Play(Sound.CoupLourd);
        else if (kind == ArmKind.Whip) _sounds.Play(Sound.Fouet);
    }

    /// <summary>Après le monde : ce que les tirs ont rapporté, la posture, et les projectiles à l'écran.</summary>
    private void UpdateArms(double delta)
    {
        _parried -= delta;
        _respite -= delta;
        if (Session is not ClientSession)
        {
            foreach (var blow in _wildlife.TakeFriendHits()) (Session as HostSession)?.Wound(blow);
            var gains = _wildlife.TakeGains();
            foreach (var gain in gains)
                if (gain.Owner == 0) Gather(gain.Result);
                else (Session as HostSession)?.Reward(gain.Owner, gain.Result);
            if (gains.Count > 0) (Session as HostSession)?.ShareFarm();
        }
        var stance = (byte)(_guard ? 2 : _drawing ? 1 : 0);
        if (stance != _stance)
        {
            _stance = stance;
            Session?.SetStance(stance);
        }
        (_hands.Guard, _hands.Aiming, _hands.Charge) = (_guard, _drawing, (float)_charge);
        ShowShots(delta);
    }

    private void ShowShots(double delta)
    {
        var shots = Shots;
        var guest = Session is ClientSession;
        var alive = new HashSet<int>();
        Vector3? cordFrom = null, cordTo = null;
        foreach (var s in shots)
        {
            alive.Add(s.Id);
            var at = new Vector3((float)s.X, (float)s.Y, (float)s.Z);
            var speed = new Vector3(s.VX, s.VY, s.VZ);
            if (!_flying.TryGetValue(s.Id, out var shown))
            {
                shown = (FlyingModel.Build(s.Weapon, _materials), s.Weapon);
                AddChild(shown.Node);
                shown.Node.Position = at;
                _flying[s.Id] = shown;
                // Les tirs des autres s'entendent d'où ils sont.
                if (s.Owner != MyId) _sounds.PlayAt(s.Weapon == Arms.Arc ? Sound.TirArc : Sound.Lancer, at);
            }
            var node = shown.Node;
            // Chez un ami, les nouvelles arrivent dix fois par seconde : on prolonge le vol entre deux.
            node.Position = !guest ? at : node.Position.Lerp(at + (s.Stuck ? Vector3.Zero : speed * 0.05f), (float)Math.Min(1, delta * 18));
            FlyingModel.Orient(node, Arms.Of(s.Weapon)!.Kind, speed, s.Stuck, delta);
            if (s.Weapon == Arms.Harpon)
            {
                var owner = s.Owner == MyId ? _camera.GlobalPosition + _camera.GlobalBasis * new Vector3(0.25f, -0.3f, -0.4f)
                    : _avatars.TryGetValue(s.Owner, out var avatar) ? avatar.Position + Vector3.Up * 1.2f : (Vector3?)null;
                if (owner is { } from) (cordFrom, cordTo) = (from, node.Position);
            }
        }
        foreach (var (id, shown) in _flying.Where(f => !alive.Contains(f.Key)).ToArray())
        {
            // Le pot éclate là où on l'a vu pour la dernière fois.
            if (shown.Weapon == Arms.PotBraise) Explode(shown.Node.Position);
            shown.Node.QueueFree();
            _flying.Remove(id);
        }
        Cord(cordFrom, cordTo);
        FlyingModel.Light(_handLight);
    }

    private void Explode(Vector3 at)
    {
        _sounds.PlayAt(Sound.Eclatement, at);
        for (var i = 0; i < 3; i++)
        {
            var motes = Effects.Burst(Effects.Chip(0.14f), 30, 0.7);
            motes.Position = at;
            motes.EmissionSphereRadius = 0.4f;
            motes.Spread = 180;
            motes.Gravity = new Vector3(0, -3, 0);
            (motes.InitialVelocityMin, motes.InitialVelocityMax) = (2, (float)Arms.PotRadius * 2);
            motes.Color = new Color(i switch { 0 => "ffb040", 1 => "ff6a30", _ => "fff1c2" });
            motes.Finished += motes.QueueFree;
            AddChild(motes);
            motes.Restart();
        }
    }

    /// <summary>La liane entre le harpon et la main.</summary>
    private void Cord(Vector3? from, Vector3? to)
    {
        if (_cord is null)
        {
            AddChild(_cord = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.035f, 0.035f, 1) },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("4e9a48"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        _cord.Visible = from is { } a && to is { } b && a.DistanceTo(b) > 0.5f;
        if (!_cord.Visible) return;
        Vector3 start = from!.Value, end = to!.Value, along = end - start;
        var side = along.Cross(Mathf.Abs(along.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up).Normalized();
        _cord.Transform = new Transform3D(new Basis(side, along.Cross(side).Normalized(), -along), start + along / 2);
    }

    /// <summary>Test : tout l'arsenal et ses munitions dans le sac.</summary>
    public void GiveArsenal()
    {
        var items = Arms.All.Select(a => a.Item).Concat([Arms.Fleche, Arms.Galet, Arms.Dard, Arms.Eclat]).ToList();
        for (var i = 0; i < items.Count; i++) _bag.Slots[i] = new Stack(items[i], Items.Get(items[i]).MaxStack);
        _hud.Refresh();
    }

    /// <summary>Test : l'arme numéro <paramref name="index"/> de l'arsenal en main, avec ses munitions, et la posture voulue.</summary>
    public void TestArm(int index, int pose)
    {
        var arm = Arms.All[Math.Clamp(index, 0, Arms.All.Count - 1)];
        _bag.Slots[_slot] = new Stack(arm.Item, 1);
        if (arm.Ammo != 0 && arm.Ammo != arm.Item) _bag.Slots[(_slot + 1) % 9] = new Stack(arm.Ammo, 64);
        _hud.Refresh();
        (_drawing, _guard, _charge) = (pose == 1, pose == 2, pose == 1 ? 1 : 0);
    }

    /// <summary>Test : un ami qui tient cette arme, dans cette posture.</summary>
    public void TestArmFriend(int index, int pose)
    {
        var view = new CreatureView(Species.Veilleur, "Ami", 1) { Stance = (byte)pose };
        view.Position = new Vector3((float)(_body.X - Math.Sin(_yaw) * 2.6), (float)_body.Y, (float)(_body.Z - Math.Cos(_yaw) * 2.6));
        view.Rotation = new Vector3(0, _yaw + 2.2f, 0);
        AddChild(view);
        view.Hold(Arms.All[Math.Clamp(index, 0, Arms.All.Count - 1)].Item, _materials);
        for (var i = 0; i < 20; i++) view.Animate(Anim.Repos, 0.1);
    }

    /// <summary>Test : tire avec l'arme en main, droit devant.</summary>
    public void TestShoot()
    {
        if (Arms.Of(Held) is { Shoots: true } arm) Shoot(arm, 1);
    }
}
