using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Quel son pour quoi : pas, eau, voix des animaux, ambiance.</summary>
public sealed partial class Game
{
    private readonly SoundBoard _sounds = new();
    private double _walked, _untilCall = 3;
    private bool _wet;
    private Vector3 _lastStep;

    public void SetVolumes(int effects, int music) => (_sounds.Effects, _sounds.Music) = (effects / 100f, music / 100f);

    private Block Under(double dy) =>
        _world.Peek(new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y + dy), (int)Math.Floor(_body.Z))) ?? Block.Air;

    private static Sound StepOn(Block block) => block switch
    {
        Block.Pierre or Block.Ardoise or Block.Cristal or Block.GresAmbre or Block.GresRose or Block.GresSombre or Block.PierrePlume or Block.Four or Block.FourOuest or Block.FourNord or Block.FourEst or Block.Verre or Block.Autel => Sound.PasPierre,
        Block.Sable or Block.SableAmbre => Sound.PasSable,
        Block.Tronc or Block.TroncVoute or Block.Planches or Block.Etabli or Block.Coffre or Block.CoffreOuest or Block.CoffreNord or Block.CoffreEst or
            (>= Block.Dalle and <= Block.Lit) => Sound.PasBois,
        _ => Sound.PasHerbe,
    };

    private void UpdateSounds(double delta)
    {
        var at = new Vector3((float)_body.X, (float)_body.Y, (float)_body.Z);
        var moved = new Vector2(at.X - _lastStep.X, at.Z - _lastStep.Z).Length();
        _lastStep = at;
        var wet = Blocks.IsWater(Under(0.3));
        if (wet && !_wet) _sounds.Play(Sound.Eau);
        _wet = wet;
        // Un pas tous les deux blocs environ ; une téléportation ne compte pas.
        if (_body.OnGround && !wet && !_body.Flying && moved < 1 && (_walked += moved) >= 1.9)
        {
            _walked = 0;
            _sounds.Step(StepOn(Under(-0.2)));
        }

        var night = Math.Sin((Time - 0.25) * Math.Tau) < -0.1;
        var deep = _body.Y < _world.Generator.HeightAt((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z)) - 6;
        int bx = (int)Math.Floor(_body.X), bz = (int)Math.Floor(_body.Z);
        var jungle = _world.Generator.IsJungle(bx, bz);
        var canyon = _world.Generator.IsCanyon(bx, bz);
        _sounds.Update(delta, deep ? Sound.AmbianceGrotte : _rain > 0.4f ? Sound.AmbiancePluie : jungle ? Sound.AmbianceJungle : canyon ? Sound.AmbianceCanyon : _world.Generator.IsMist(bx, bz) ? Sound.AmbiancePics : _world.Generator.IsLake(bx, bz) ? Sound.AmbianceLacs : night ? Sound.AmbianceNuit : Sound.AmbianceJour, night);

        // De temps en temps, un animal proche se fait entendre.
        if ((_untilCall -= delta) > 0) return;
        _untilCall = 2.5 + Random.Shared.NextDouble() * 4;
        // Les poissons se taisent.
        var near = _animals.Values.Where(v => !Wildlife.IsSea(v.Species) && v.Species != Species.Plumet && v.Position.DistanceTo(at) < 30).ToList();
        if (near.Count == 0) return;
        var view = near[Random.Shared.Next(near.Count)];
        _sounds.PlayAt(Sounds.Voice(view.Species), view.Position);
    }
}
