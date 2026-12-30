using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Ce qu'on ressent : coups reçus et donnés, bloc qu'on casse, repas.</summary>
public sealed partial class Game
{
    private Effects? _fxNode;
    private Effects Fx
    {
        get
        {
            if (_fxNode is null) AddChild(_fxNode = new Effects());
            return _fxNode;
        }
    }

    private readonly Knockback _knock = new();
    private double _ouch, _jolt = 1, _plunder, _knockSound;

    /// <summary>Le temps qui passe pour les coups reçus.</summary>
    private void Feel(double delta)
    {
        _ouch -= delta;
        _bite -= delta;
        _plunder -= delta;
        if (_body.Mount is null && _ride is null && _trial is null) _knock.Step(_body, _world.PeekAfloat, delta);
        else _knock.Stop();
    }

    /// <summary>Un coup reçu : voile rouge, cri, petit recul à l'opposé de sa source. Pas plus d'un par demi-seconde.</summary>
    private void Ouch(Vector3? from = null)
    {
        if (_ouch > 0 || Creative) return;
        _ouch = 0.7;
        _jolt = 0;
        _hud.Flash();
        _sounds.Play(Sound.Aie);
        if (from is { } source) _knock.Start(_body, source.X, source.Z);
    }

    /// <summary>Une secousse minuscule et brève : la vue descend d'un rien, sans jamais tourner.</summary>
    private void Jolt(double delta)
    {
        if (_jolt >= 1) return;
        _jolt = Math.Min(1, _jolt + delta / 0.16);
        _camera.Position += Vector3.Down * (0.025f * Mathf.Sin((float)_jolt * Mathf.Pi));
    }

    /// <summary>La créature frappée rougit, recule et lâche des étincelles. Purement local.</summary>
    private void ShowStrike(Creature creature)
    {
        var at = new Vector3((float)creature.X, (float)creature.Y + 0.8f, (float)creature.Z);
        var away = new Vector3(at.X - (float)_body.X, 0, at.Z - (float)_body.Z).Normalized();
        if (_animals.TryGetValue(creature.Id, out var view)) view.Struck(away);
        // Les éclats partent du côté qu'on voit.
        Fx.Spray(at - away * 0.4f, -away, new Color("fff1c2"), 3.5f, 0.8f);
        _sounds.PlayAt(Sound.Impact, at);
        _struckAt[creature.Id] = System.Environment.TickCount64;
    }

    /// <summary>Les créatures qu'on vient de frapper, et quand.</summary>
    private readonly Dictionary<int, long> _struckAt = [];

    /// <summary>La créature vaincue éclate en une pluie d'étincelles, avec un dernier cri grave.</summary>
    private void Perish(CreatureView view)
    {
        var (half, _, top) = Wildlife.Hitbox(view.Species);
        var at = view.Position + Vector3.Up * (top * 0.5f);
        var size = Mathf.Clamp(half + 0.6f, 1, 2.5f);
        Fx.Spray(at, Vector3.Up, new Color("fff1c2"), 4.5f, size);
        Fx.Spray(at + Vector3.Left * half, Vector3.Left, new Color("9b6cff"), 3, size);
        Fx.Spray(at + Vector3.Right * half, Vector3.Right, new Color("38e8d0"), 3, size);
        _sounds.PlayAt(Sounds.Voice(view.Species), at, 0.7f);
        _sounds.PlayAt(Sound.Casser, at, 0.6f);
    }

    /// <summary>Pendant qu'on creuse : fissures, éclats et petits coups réguliers.</summary>
    private void Chipping(RayHit hit, Block block, double progress, double delta)
    {
        var info = Blocks.Get(block);
        if (info.Shape == Shape.Cube) Fx.ShowCracks(hit.Block, progress);
        else Fx.HideCracks();
        if ((_knockSound -= delta) > 0) return;
        _knockSound = 0.25;
        var normal = new Vector3(hit.Previous.X - hit.Block.X, hit.Previous.Y - hit.Block.Y, hit.Previous.Z - hit.Block.Z);
        var face = Center(hit.Block) + normal * 0.52f;
        Fx.Spray(face, normal, Effects.Tint(info.Side) * _handLight, 2, 0.7f);
        _sounds.PlayAt(Sound.Toc, face);
    }

    private void Shatter(BlockPos pos, Block block) =>
        Fx.Spray(Center(pos), Vector3.Zero, Effects.Tint(Blocks.Get(block).Side) * _handLight, 3.5f, 1.6f);

    private static Vector3 Center(BlockPos p) => new(p.X + 0.5f, p.Y + 0.5f, p.Z + 0.5f);

    /// <summary>La main porte à la bouche ce qu'on vient de consommer.</summary>
    private void Consume(int item)
    {
        var drink = item is Items.Nectar or Items.Baume;
        var icon = Items.Get(item).Icon;
        _hands.Chew = () => _sounds.Play(drink ? Sound.Gorgee : Sound.Croque);
        _hands.Eat(item, drink, Effects.Tint(icon) * _handLight);
        _hud.Announce($"Tu {(drink ? "bois" : "manges")} : {Items.Get(item).Name}.");
        _actionCooldown = Hands.EatSeconds;
    }
}
