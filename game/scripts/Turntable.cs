using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Fait tourner lentement un modèle et joue son repos.</summary>
public sealed partial class Turntable : Node3D
{
    public override void _Process(double delta)
    {
        RotateY((float)delta * 0.6f);
        foreach (var child in GetChildren())
            if (child is CreatureView view) view.Animate(Anim.Curieux, delta);
    }
}
