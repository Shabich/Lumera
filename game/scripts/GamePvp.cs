using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Se taper entre joueurs (les règles sont dans <see cref="Pvp"/>).</summary>
public sealed partial class Game
{
    /// <summary>Secondes pendant lesquelles aucun joueur ne peut nous reprendre de vie.</summary>
    private double _respite;

    /// <summary>Le joueur visé, tel qu'on le voit à l'écran, s'il est devant le bloc et devant toute créature.</summary>
    private (int Id, Vector3 At)? TargetFriend(float reach)
    {
        if (Session is null || _body.Mount is not null) return null;
        var eye = new Vector3((float)_body.X, (float)(_body.Y + PlayerBody.EyeHeight), (float)_body.Z);
        var direction = -new Basis(Quaternion.FromEuler(new Vector3(_pitch, _yaw, 0))).Z;
        var best = reach;
        if (Target() is { } block)
            best = Math.Min(best, eye.DistanceTo(new Vector3(block.Block.X + 0.5f, block.Block.Y + 0.5f, block.Block.Z + 0.5f)));
        if (ShipAhead() is { } hull) best = Math.Min(best, hull.Distance);
        if (TargetCreature(reach) is { } creature)
            best = Math.Min(best, eye.DistanceTo(new Vector3((float)creature.X, (float)creature.Y + 0.8f, (float)creature.Z)));
        (int, Vector3)? found = null;
        foreach (var (id, avatar) in _avatars)
        {
            var at = avatar.Position;
            var min = at + new Vector3(-0.4f, 0, -0.4f);
            var max = at + new Vector3(0.4f, 1.8f, 0.4f);
            if (RayBox(eye, direction, min, max) is { } distance && distance < best)
                (best, found) = (distance, (id, at));
        }
        return found;
    }

    /// <summary>Clic gauche devant un joueur ; vrai s'il a servi à le frapper.</summary>
    private bool HitFriend()
    {
        if (Out(Held, MyId) || TargetFriend(Arms.ReachOf(Held)) is not { } friend) return false;
        StopMining();
        if (_actionCooldown > 0) return true;
        _actionCooldown = Arms.CooldownOf(Held);
        Session!.Swing();
        Session.Strike(friend.Id, Held);
        var at = friend.At + Vector3.Up * 1.1f;
        var away = new Vector3(at.X - (float)_body.X, 0, at.Z - (float)_body.Z).Normalized();
        Fx.Spray(at - away * 0.4f, -away, new Color("fff1c2"), 3.5f, 0.8f);
        _sounds.PlayAt(Sound.Impact, at);
        ArmStrike(Held);
        Sap();
        if (Durability.Strikes(Held)) WearHeld();
        return true;
    }

    /// <summary>Un joueur nous a touchés : c'est ici, chez nous, que la vie s'enlève.</summary>
    private void TakeBlow(int by, int held, int shot, double x, double z)
    {
        if (Creative || Frozen || _respite > 0) return;
        _respite = Pvp.Respite;
        GetUp();
        var blocked = Guarding(x, z);
        _vitals.Hurt(shot > 0 ? Pvp.ShotDamage(shot, blocked) : Pvp.Damage(held, Pvp.Behind(_yaw, _body.X, _body.Z, x, z), blocked));
        if (blocked)
        {
            Parry();
            return;
        }
        _ouch = 0;
        Ouch(new Vector3((float)x, (float)_body.Y, (float)z));
    }
}
