using Godot;
using Lumera.Core;
using Lumera.Core.Net;

namespace Lumera.Game;

/// <summary>La pluie, qui s'arrête aux toits, et la vue sous l'eau.</summary>
public sealed partial class Game
{
    private const int Drops = 700, RainRadius = 14;

    private MultiMeshInstance3D? _drops;
    private readonly Vector3[] _drop = new Vector3[Drops];
    // Par colonne : la hauteur où la goutte s'écrase. Recalculé souvent, on construit et on creuse.
    private readonly Dictionary<(int, int), int> _roofs = [];
    private double _roofAge;
    private float _rain;

    public float? ForcedRain { get; set; }

    private int RoofAt(int x, int z)
    {
        if (_roofs.TryGetValue((x, z), out var top)) return top;
        var from = (int)_body.Y + 40;
        // Un plafond de grotte peut être bien plus haut que ce qu'on parcourt.
        if (_world.Generator.HeightAt(x, z) > from) top = int.MaxValue;
        else
            for (top = from; top > (int)_body.Y - 20; top--)
                if (_world.Peek(new BlockPos(x, top, z)) is { } b && b != Block.Air)
                    break;
        return _roofs[(x, z)] = top;
    }

    private void UpdateWeather(double delta)
    {
        int bx = (int)Math.Floor(_body.X), bz = (int)Math.Floor(_body.Z);
        float wanted;
        if (Session is ClientSession guest) wanted = guest.Rain;
        else
        {
            wanted = ForcedRain ?? Weather.Rain((int)_world.Seed, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0);
            if (Session is not null) Session.Rain = wanted;
        }
        // Il ne pleut pas sur les Canyons d'Ambre.
        if (ForcedRain is null && _world.Generator.IsCanyon(bx, bz)) wanted = 0;
        _rain = ForcedRain ?? Mathf.MoveToward(_rain, wanted, (float)delta / 4);

        if (_rain <= 0)
        {
            if (_drops is not null) _drops.Visible = false;
            return;
        }
        if (_drops is null) BuildRain();
        _drops!.Visible = true;
        if ((_roofAge += delta) > 0.5)
        {
            _roofAge = 0;
            _roofs.Clear();
        }
        var shown = (int)(Drops * _rain);
        _drops.Multimesh.VisibleInstanceCount = shown;
        for (var i = 0; i < shown; i++)
        {
            ref var d = ref _drop[i];
            d.Y -= 22 * (float)delta;
            var lost = Math.Abs(d.X - _body.X) > RainRadius || Math.Abs(d.Z - _body.Z) > RainRadius ||
                       d.Y > _body.Y + 30 || d.Y < _body.Y - 12;
            if (lost || d.Y < RoofAt((int)Math.Floor(d.X), (int)Math.Floor(d.Z)) + 1.0)
                d = new Vector3((float)_body.X + (Random.Shared.NextSingle() * 2 - 1) * RainRadius,
                    (float)_body.Y + Random.Shared.NextSingle() * 24 - (lost ? 6 : -4),
                    (float)_body.Z + (Random.Shared.NextSingle() * 2 - 1) * RainRadius);
            // Une goutte née sous un toit reste invisible jusqu'à sa prochaine chance.
            var covered = d.Y - 0.3f < RoofAt((int)Math.Floor(d.X), (int)Math.Floor(d.Z)) + 1.0 ||
                          // Une goutte contre l'objectif barrerait tout l'écran.
                          new Vector2(d.X - _camera.Position.X, d.Z - _camera.Position.Z).LengthSquared() < 4;
            _drops.Multimesh.SetInstanceTransform(i, new Transform3D(covered ? Basis.FromScale(Vector3.Zero) : Basis.Identity, d));
        }
    }

    private void BuildRain()
    {
        var mesh = new BoxMesh
        {
            Size = new Vector3(0.025f, 0.6f, 0.025f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.72f, 0.84f, 1f, 0.45f),
            },
        };
        _drops = new MultiMeshInstance3D
        {
            Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = Drops },
        };
        AddChild(_drops);
    }

    private bool HeadInWater => Fluids.Covers(_world.Peek(Cell(_camera.Position)), _camera.Position.Y);
}
