using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Ce que lancent les monstres tireurs : une boule lumineuse qui file vers nous.</summary>
public partial class Game
{
    private double _volley;

    private void Volleys(double delta)
    {
        if ((_volley -= delta) > 0) return;
        _volley = 1.1;
        if (Creative) return;
        var me = new Vector3((float)_body.X, (float)_body.Y + 1.2f, (float)_body.Z);
        foreach (var animal in Session is ClientSession guest ? guest.Wild : _wildlife.All)
        {
            var menace = animal.Anim switch
            {
                Anim.Curieux => Wildlife.Monsters.GetValueOrDefault(animal.Species),
                Anim.Riposte => Wildlife.Ripostes.GetValueOrDefault(animal.Species),
                _ => null,
            };
            if (menace is not { Tactic: Tactic.Shoot }) continue;
            var from = new Vector3((float)animal.X, (float)animal.Y + 1.2f, (float)animal.Z);
            if (from.DistanceTo(me) > menace.Reach + 2) continue;
            var color = new Color(((uint)menace.Shot << 8) | 0xFF);
            var shot = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f, RadialSegments = 8, Rings = 4 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = color, EmissionEnabled = true, Emission = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
                Position = from,
            };
            AddChild(shot);
            var flight = CreateTween();
            flight.TweenProperty(shot, "position", me, 0.45);
            flight.TweenCallback(Callable.From(() =>
            {
                shot.QueueFree();
                // La douleur arrive avec la boule, si le tireur vit encore et nous atteint bien.
                if (Wild.Any(c => c.Id == animal.Id) && Wildlife.Assails(animal, _body.X, _body.Y, _body.Z, out _))
                {
                    if (Guarding(from.X, from.Z)) Parry();
                    else Ouch(from);
                }
            }));
        }
    }
}
