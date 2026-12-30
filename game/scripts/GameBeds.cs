using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>
/// Les lits (on s'y allonge, et le matin vient quand tout le monde dort) et le sac qui tombe à la mort.
/// Le corps reste debout à côté du lit : seule l'image se couche, on ne risque pas de se relever coincé.
/// </summary>
public sealed partial class Game
{
    private BlockPos? _bed;
    private CreatureView? _sleeper;
    private double _bedHealth, _asleep;
    /// <summary>Les touches déjà enfoncées en se couchant ne relèvent pas aussitôt.</summary>
    private bool _bedKeys;

    private void PlaceBed(BlockPos foot)
    {
        var facing = Beds.FacingOf(_yaw);
        var (x, z) = Beds.Toward(Beds.Foot(facing));
        var head = foot.Offset(x, 0, z);
        // La tête demande une case libre, sans personne dedans.
        if (_world.Peek(head) != Block.Air || _body.Overlaps(head))
        {
            _hud.Announce("Il faut deux cases libres pour le lit.");
            return;
        }
        if (!Edit(foot, Beds.Foot(facing))) return;
        _placed.Add(foot);
        Edit(head, Beds.Head(facing));
        Use(foot);
    }

    /// <summary>Clic droit sur un lit : point de retour, et la nuit on s'y allonge.</summary>
    private void LieDown(BlockPos clicked)
    {
        if (Beds.FootOf(_world.Peek, clicked) is not { } foot)
        {
            _hud.Announce("Il manque la moitié de ce lit : casse-le et repose-le.");
            return;
        }
        _home = foot;
        if (!Beds.IsNight(Time))
        {
            _hud.Announce("Ton rêve te ramènera à ce lit. Reviens la nuit pour dormir.");
            return;
        }
        if (Riding)
        {
            _hud.Announce("Descends de ta monture pour t'allonger.");
            return;
        }
        if (Session is not null && Session.Others.Values.Any(o => o.Bed == foot))
        {
            _hud.Announce("Ce lit est déjà pris.");
            return;
        }
        Session?.Lie(foot);
        if (Session is not null && Session.SelfBed != foot) return;
        Did("sleep");
        (_bed, _bedHealth, _asleep, _bedKeys) = (foot, _vitals.Health, 0, true);
        StopMining();
        LowerArms();
        _hands.StopEating();
        _body.VelocityY = 0;
        _hud.Announce("Tu t'allonges. Saute ou avance pour te lever.");
    }

    private void GetUp()
    {
        if (_bed is null) return;
        _bed = null;
        Session?.Lie(null);
        _sleeper?.QueueFree();
        _sleeper = null;
        _actionCooldown = 0.3;
    }

    /// <summary>Tient la posture couchée ; faux si l'on est (ou redevient) debout.</summary>
    private bool UpdateBed(double delta, bool frozen)
    {
        if (_bed is not { } bed) return false;
        var pressed = !Paused && !_hud.PanelOpen && (MovingKeys || Pressed(Act.Jump) || Pressed(Act.Descend));
        _bedKeys &= pressed;
        var morning = !Beds.IsNight(Time);
        // Un coup reçu, le lit cassé, l'hôte qui refuse ou réveille, la relève, ou l'envie de bouger.
        if (Frozen || morning || pressed && !_bedKeys || _vitals.Health < _bedHealth - 0.01 ||
            _world.Peek(bed) is var block && block is not null && !Beds.IsBed(block) ||
            Session is not null && Session.SelfBed != bed)
        {
            if (morning) _hud.Announce("Le matin est là.");
            GetUp();
            return false;
        }
        _bedHealth = Math.Max(_bedHealth, _vitals.Health);
        // Seul, sans partie ouverte : le matin vient après un instant.
        if (Session is null && !frozen && (_asleep += delta) >= HostSession.SleepMs / 1000.0)
        {
            Time = 0.27;
        }
        return true;
    }

    /// <summary>Couche le veilleur sur le dos, les pieds au pied du lit.</summary>
    private void Recline(CreatureView view, BlockPos foot)
    {
        var block = _world.Peek(foot) ?? Block.Lit;
        var (x, z) = Beds.Toward(block);
        var back = block == Block.Lit ? 0.9f : 0.4f;
        view.Position = new Vector3(foot.X + 0.5f - x * back, foot.Y + 0.66f, foot.Z + 0.5f - z * back);
        view.Rotation = new Vector3(Mathf.Pi / 2, Mathf.Atan2(x, z), 0);
        view.Lying = true;
    }

    /// <summary>Couché, on se voit de l'extérieur : la caméra se place à côté du lit, là où il y a de la place.</summary>
    private void WatchSleeper(BlockPos foot, double delta)
    {
        if (_sleeper is null)
        {
            _sleeper = new CreatureView(Species.Veilleur, variant: _look, worn: _worn.Code);
            AddChild(_sleeper);
        }
        Recline(_sleeper, foot);
        _sleeper.Animate(Anim.Repos, delta);

        var (x, z) = Beds.Toward(_world.Peek(foot) ?? Block.Lit);
        var head = new Vector3(x, 0, z);
        var side = new Vector3(-z, 0, x);
        var middle = new Vector3(foot.X + 0.5f, foot.Y + 0.7f, foot.Z + 0.5f) + head * 0.5f;
        // Un côté, l'autre, les deux bouts ; à défaut, le plus loin qu'on peut.
        var best = Vector3.Zero;
        foreach (var way in (Vector3[])[side, -side, -head, head])
        {
            var toward = way * 2.4f + Vector3.Up * 1.9f;
            var free = 0f;
            while (free < 1 && _world.PeekAt(middle.X + toward.X * (free + 0.1f), middle.Y + toward.Y * (free + 0.1f),
                       middle.Z + toward.Z * (free + 0.1f)) is { } b && (!Blocks.IsSolid(b) || Beds.IsBed(b)))
                free += 0.1f;
            if ((toward * free).Length() > best.Length() + 0.05f) best = toward * free;
        }
        if (best.Length() < 1) best = Vector3.Up * 1.2f - head * 0.3f;
        _camera.LookAtFromPosition(middle + best, middle);
    }

    /// <summary>
    /// Mort en survie dans un monde où le sac tombe : tout ce qu'on porte reste là, quinze minutes.
    /// Vrai si le sac est tombé.
    /// </summary>
    private bool DropBag()
    {
        if (Creative || !_world.Generator.Options.DropOnDeath) return false;
        // Chez un ami, si la liaison hésite, mieux vaut garder son sac que le perdre en route.
        if (Session is ClientSession { CanThrow: false }) return false;
        // Le sac ou un coffre ouvert : on referme avant de le vider.
        if (_hud.BagOpen) ToggleInventory();
        var stacks = _bag.Empty();
        if (stacks.Count > 0)
        {
            if (Session is ClientSession client) client.Spill(stacks);
            else _dropped.Scatter(stacks, _body.X, _body.Y, _body.Z);
        }
        _hud.Refresh();
        // Vite sur le disque : après un arrêt brutal, rien ne doit être à la fois au sol et dans le sac.
        _sinceSave = Math.Max(_sinceSave, 29);
        return true;
    }
}
