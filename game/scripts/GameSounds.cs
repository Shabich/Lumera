using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>Quel son pour quoi : pas, eau, voix des animaux, ambiance ; et quelle musique selon le lieu.</summary>
public sealed partial class Game
{
    private readonly SoundBoard _sounds = new();
    private readonly CallChooser _callers = new(new Random());
    private double _walked;
    private bool _wet;
    private Vector3 _lastStep;

    public void SetVolumes(int effects) => _sounds.Effects = effects / 100f;

    /// <summary>La musique qui convient à l'endroit où l'on se trouve.</summary>
    public Mood MusicMood()
    {
        int x = (int)Math.Floor(_body.X), z = (int)Math.Floor(_body.Z);
        if (Threatened()) return Mood.Danger;
        var ground = _world.Generator.HeightAt(x, z);
        if (_body.Y < ground - 6) return Mood.Souterrain;
        if (_world.Generator.NearShrine(x, z, 30)) return Mood.Sanctuaire;
        if (_body.Y > ground + 24) return Mood.Iles;
        if (_wet || _world.Generator.IsLake(x, z)) return Mood.Eau;
        return IsNight ? Mood.Nuit : Mood.Jour;
    }

    private bool IsNight => Math.Sin((Time - 0.25) * Math.Tau) < -0.1;

    /// <summary>Un monstre nous traque de près.</summary>
    private bool Threatened()
    {
        if (Creative) return false;
        foreach (var animal in Session is ClientSession guest ? guest.Wild : _wildlife.All)
        {
            var hunts = animal.Anim == Anim.Curieux && Wildlife.IsMonster(animal.Species)
                || animal.Anim == Anim.Riposte && Wildlife.Ripostes.ContainsKey(animal.Species);
            if (!hunts) continue;
            double dx = animal.X - _body.X, dy = animal.Y - _body.Y, dz = animal.Z - _body.Z;
            if (dx * dx + dy * dy + dz * dz < 14 * 14) return true;
        }
        return false;
    }

    private Block Under(double dy) =>
        _world.Peek(new BlockPos((int)Math.Floor(_body.X), (int)Math.Floor(_body.Y + dy), (int)Math.Floor(_body.Z))) ?? Block.Air;

    private static Sound StepOn(Block block) => block switch
    {
        Block.Pierre or Block.Ardoise or Block.Cristal or Block.GresAmbre or Block.GresRose or Block.GresSombre or Block.PierrePlume or Block.Four or Block.FourOuest or Block.FourNord or Block.FourEst or Block.Verre or Block.Autel => Sound.PasPierre,
        Block.Sable or Block.SableAmbre => Sound.PasSable,
        Block.Tronc or Block.TroncVoute or Block.Planches or Block.Etabli or Block.Coffre or Block.CoffreOuest or Block.CoffreNord or Block.CoffreEst or
            (>= Block.Dalle and <= Block.Lit) => Sound.PasBois,
        _ when Beds.IsPart(block) => Sound.PasBois,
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

        var night = IsNight;
        var deep = _body.Y < _world.Generator.HeightAt((int)Math.Floor(_body.X), (int)Math.Floor(_body.Z)) - 6;
        int bx = (int)Math.Floor(_body.X), bz = (int)Math.Floor(_body.Z);
        var jungle = _world.Generator.IsJungle(bx, bz);
        var canyon = _world.Generator.IsCanyon(bx, bz);
        _sounds.Update(delta, _forge > 0.5f ? Sound.AmbianceForge : deep ? Sound.AmbianceGrotte : _rain > 0.4f ? Sound.AmbiancePluie : jungle ? Sound.AmbianceJungle : canyon ? Sound.AmbianceCanyon : _world.Generator.IsMist(bx, bz) ? Sound.AmbiancePics : _world.Generator.IsLake(bx, bz) ? Sound.AmbianceLacs : night ? Sound.AmbianceNuit : Sound.AmbianceJour);

        // De temps en temps, un animal proche se fait entendre, poissons compris.
        var near = _animals
            .Select(a => (a.Key, a.Value.Species, (double)a.Value.Position.DistanceTo(at)));
        if (_callers.Update(delta, near) is { } call && _animals.TryGetValue(call.Id, out var view))
            _sounds.Call(call.Species, call.Variant, view.Position + Vector3.Up * 0.6f, call.Pitch);
    }
}
