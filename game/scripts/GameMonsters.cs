using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Ce que lancent les monstres tireurs : une boule lumineuse qui file tout droit.</summary>
public partial class Game
{
    private double _volley, _sticky, _stickyLeft;

    /// <summary>Une boule en vol ; Menace est null quand elle vise un ami (chez nous, ce n'est qu'une image).</summary>
    private readonly List<(MonsterShot Shot, MeshInstance3D View, Menace? Menace, Vector3 From)> _orbs = [];

    private void Volleys(double delta)
    {
        FlyShots(delta);
        // Englué par un tir (toile, neige…) : lent un instant.
        if (_stickyLeft > 0)
        {
            _stickyLeft -= delta;
            _body.Hamper(_sticky);
        }
        if ((_volley -= delta) > 0) return;
        _volley = MonsterShot.Volley;
        foreach (var animal in Wild)
        {
            if (Wildlife.Shooting(animal) is not { } menace) continue;
            // Il vise le plus proche : nous, ou un ami, dont on voit aussi les tirs.
            var (x, y, z) = (_body.X, _body.Y, _body.Z);
            var best = Creative ? double.MaxValue : Flat(animal, x, z);
            var me = !Creative;
            if (Session is not null)
                foreach (var o in Session.Others.Values)
                    if (Flat(animal, o.X, o.Z) < best)
                        (x, y, z, best, me) = (o.X, o.Y, o.Z, Flat(animal, o.X, o.Z), false);
            if (best > (menace.Reach + 2) * (menace.Reach + 2)) continue;
            var (fx, fy, fz) = Wildlife.Muzzle(animal);
            var color = new Color(((uint)Wildlife.ShotColor(animal, menace) << 8) | 0xFF);
            // Un boss acculé en lance trois, en éventail : on passe entre deux.
            var fan = Wildlife.Fan(animal);
            for (var i = 0; i < fan; i++)
            {
                var turn = (i - (fan - 1) / 2.0) * 0.28;
                double dx = x - fx, dz = z - fz;
                var shot = MonsterShot.Aim((fx, fy, fz),
                    (fx + dx * Math.Cos(turn) - dz * Math.Sin(turn), y + 1.1, fz + dx * Math.Sin(turn) + dz * Math.Cos(turn)));
                var view = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f, RadialSegments = 8, Rings = 4 },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = color, EmissionEnabled = true, Emission = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    },
                    Position = new Vector3((float)fx, (float)fy, (float)fz),
                };
                AddChild(view);
                _orbs.Add((shot, view, me ? menace : null, new Vector3((float)animal.X, (float)animal.Y, (float)animal.Z)));
            }
        }
    }

    private static double Flat(Creature c, double x, double z) => (c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z);

    private void FlyShots(double delta)
    {
        for (var i = _orbs.Count - 1; i >= 0; i--)
        {
            var (shot, view, menace, from) = _orbs[i];
            // Celle qui vise un ami s'écrase sur lui, sans nous blesser.
            var (x, y, z) = (_body.X, _body.Y, _body.Z);
            if (menace is null && Session is not null && Session.Others.Count > 0)
            {
                var friend = Session.Others.Values.MinBy(o => (o.X - shot.X) * (o.X - shot.X) + (o.Z - shot.Z) * (o.Z - shot.Z))!;
                (x, y, z) = (friend.X, friend.Y, friend.Z);
            }
            var fate = shot.Fly(_world.PeekAfloat, x, y, z, delta);
            view.Position = new Vector3((float)shot.X, (float)shot.Y, (float)shot.Z);
            if (fate == ShotFate.Flying) continue;
            Fx.Spray(view.Position, Vector3.Up, ((StandardMaterial3D)view.MaterialOverride).AlbedoColor, 2.5f, 0.6f);
            view.QueueFree();
            _orbs.RemoveAt(i);
            if (fate == ShotFate.Hit && menace is not null && !Creative) Struck(menace, from);
        }
    }

    /// <summary>Un tir nous atteint : ses dégâts et ses effets d'un coup.</summary>
    private void Struck(Menace menace, Vector3 from)
    {
        // Le pavois levé face au tireur arrête l'essentiel du coup.
        var blocked = Guarding(from.X, from.Z);
        if (blocked) menace = Arms.Shielded(menace);
        _vitals.Hurt(MonsterShot.Volley * menace.Damage);
        _vitals.Weaken(MonsterShot.Volley * menace.Hunger, MonsterShot.Volley * menace.Choke, menace.Venom);
        if (menace.Slow < 1) (_sticky, _stickyLeft) = (menace.Slow, 1.2);
        if (menace.Push != 0)
        {
            var away = new Vector3((float)_body.X - from.X, 0, (float)_body.Z - from.Z).Normalized() * (float)(menace.Push * 0.25);
            _body.Shove(_world.PeekAfloat, away.X, away.Z);
        }
        if (menace.Lift) _body.Toss(7);
        if (blocked) Parry();
        else Ouch(from);
    }
}
