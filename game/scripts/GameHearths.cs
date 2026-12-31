using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les feux de camp et les braseros allumés près du veilleur ont des flammes qui dansent et un filet de fumée.</summary>
public sealed partial class Game
{
    // Peu de foyers animés à la fois et une recherche deux fois par seconde : presque rien par image.
    private const int MostHearths = 8, HearthReach = 12, HearthRise = 6;

    private sealed class Hearth
    {
        public required Node3D Root;
        public required MeshInstance3D[] Flames;
        public required Hearths.Kind Kind;
    }

    private readonly Dictionary<BlockPos, Hearth> _hearths = [];
    private double _hearthScan, _hearthTime;
    private BoxMesh[]? _tongues;
    private BoxMesh? _smoke;

    private void UpdateHearths(double delta)
    {
        _hearthTime += delta;
        if ((_hearthScan -= delta) <= 0)
        {
            _hearthScan = 0.5;
            ScanHearths();
        }
        var t = (float)_hearthTime;
        foreach (var (p, hearth) in _hearths)
        {
            // Éteint ou cassé à l'instant : les flammes partent sans attendre la prochaine recherche.
            hearth.Root.Visible = Hearths.Of(_world.Peek(p)) == hearth.Kind;
            if (!hearth.Root.Visible) continue;
            var foot = hearth.Kind == Hearths.Kind.Camp ? 0.3f : 0.85f;
            for (var i = 0; i < hearth.Flames.Length; i++)
            {
                var tall = 0.8f + 0.35f * MathF.Sin(t * (6 + i % 3 * 2.3f) + i * 1.9f + p.X + p.Z);
                var flame = hearth.Flames[i];
                flame.Scale = new Vector3(1, tall, 1);
                flame.Position = new Vector3(flame.Position.X, foot + 0.13f * tall, flame.Position.Z);
            }
        }
    }

    private void ScanHearths()
    {
        int x = (int)Math.Floor(_body.X), y = (int)Math.Floor(_body.Y), z = (int)Math.Floor(_body.Z);
        var found = new List<(int Far, BlockPos At, Hearths.Kind Kind)>();
        for (var dy = -HearthRise; dy <= HearthRise; dy++)
        for (var dz = -HearthReach; dz <= HearthReach; dz++)
        for (var dx = -HearthReach; dx <= HearthReach; dx++)
        {
            var p = new BlockPos(x + dx, y + dy, z + dz);
            var kind = Hearths.Of(_world.Peek(p));
            if (kind != Hearths.Kind.None) found.Add((dx * dx + dy * dy + dz * dz, p, kind));
        }
        var near = found.OrderBy(f => f.Far).Take(MostHearths).ToDictionary(f => f.At, f => f.Kind);
        foreach (var (p, hearth) in _hearths.ToList())
        {
            if (near.TryGetValue(p, out var kind) && kind == hearth.Kind) continue;
            hearth.Root.QueueFree();
            _hearths.Remove(p);
        }
        foreach (var (p, kind) in near)
            if (!_hearths.ContainsKey(p)) _hearths[p] = BuildHearth(p, kind);
    }

    private Hearth BuildHearth(BlockPos p, Hearths.Kind kind)
    {
        _tongues ??= [.. new[] { new Color(1f, 0.92f, 0.45f), new Color(1f, 0.6f, 0.12f), new Color(0.95f, 0.3f, 0.08f) }
            .Select(c => new BoxMesh { Size = new Vector3(0.09f, 0.26f, 0.09f), Material = Glowing(c) })];
        _smoke ??= new BoxMesh { Size = Vector3.One * 0.08f, Material = Glowing(new Color(0.75f, 0.73f, 0.72f, 0.35f)) };
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y, p.Z + 0.5f) };
        AddChild(root);
        // Des langues de feu en rond autour du cœur, plus un tour serré au sommet du brasero.
        var flames = new MeshInstance3D[6];
        var radius = kind == Hearths.Kind.Camp ? 0.21f : 0.17f;
        for (var i = 0; i < flames.Length; i++)
        {
            var a = i * Mathf.Tau / flames.Length + 0.4f;
            flames[i] = new MeshInstance3D
            {
                Mesh = _tongues[i % 3],
                Position = new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius),
                Rotation = new Vector3(0, -a, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            root.AddChild(flames[i]);
        }
        root.AddChild(new CpuParticles3D
        {
            Position = new Vector3(0, 1.15f, 0),
            Amount = 10,
            Lifetime = 2.4f,
            Mesh = _smoke,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(0.12f, 0, 0.12f),
            Direction = Vector3.Up,
            Spread = 12,
            Gravity = new Vector3(0.12f, 0.16f, 0),
            InitialVelocityMin = 0.3f,
            InitialVelocityMax = 0.55f,
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.7f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Preprocess = 2,
        });
        return new Hearth { Root = root, Flames = flames, Kind = kind };
    }
}
