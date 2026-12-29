using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Le four s'allume quand on y cuit : des flammes dans la bouche et de la fumée, quelques secondes.</summary>
public sealed partial class Game
{
    private const double BurnSeconds = 8;

    private sealed class Blaze
    {
        public required Node3D Root;
        public required MeshInstance3D[] Flames;
        public double Left, Time;
    }

    private readonly Dictionary<BlockPos, Blaze> _blazes = [];

    /// <summary>Allume le four le plus proche du veilleur.</summary>
    private void Kindle()
    {
        int x = (int)Math.Floor(_body.X), y = (int)Math.Floor(_body.Y), z = (int)Math.Floor(_body.Z);
        var near = from dy in Enumerable.Range(-2, 6)
                   from dz in Enumerable.Range(-4, 9)
                   from dx in Enumerable.Range(-4, 9)
                   let p = new BlockPos(x + dx, y + dy, z + dz)
                   where Blocks.IsFurnace(_world.Peek(p))
                   orderby dx * dx + dy * dy + dz * dz
                   select (BlockPos?)p;
        if (near.FirstOrDefault() is { } furnace) Kindle(furnace);
    }

    private void Kindle(BlockPos p)
    {
        if (_blazes.TryGetValue(p, out var already))
        {
            already.Left = BurnSeconds;
            return;
        }
        // La bouche du four regarde du côté de son avant.
        var turn = Blocks.Get(_world.Peek(p) ?? Block.Four).FrontFace switch
        {
            2 => Mathf.Pi / 2,
            3 => -Mathf.Pi / 2,
            5 => Mathf.Pi,
            _ => 0f,
        };
        var root = new Node3D { Position = new Vector3(p.X + 0.5f, p.Y, p.Z + 0.5f), Rotation = new Vector3(0, turn, 0) };
        AddChild(root);

        var flames = new MeshInstance3D[7];
        for (var i = 0; i < flames.Length; i++)
        {
            var color = i % 3 == 0 ? new Color(1f, 0.92f, 0.45f) : i % 3 == 1 ? new Color(1f, 0.6f, 0.12f) : new Color(0.95f, 0.3f, 0.08f);
            flames[i] = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.16f, 0.03f), Material = Glowing(color) },
                Position = new Vector3((i - 3) * 0.065f, 0.2f, 0.515f + (i % 2) * 0.008f),
            };
            root.AddChild(flames[i]);
        }

        root.AddChild(new CpuParticles3D
        {
            Position = new Vector3(0, 1.02f, 0),
            Amount = 18,
            Lifetime = 2.2f,
            Mesh = new BoxMesh { Size = Vector3.One * 0.09f, Material = Glowing(new Color(0.75f, 0.73f, 0.72f, 0.5f)) },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(0.18f, 0, 0.18f),
            Direction = Vector3.Up,
            Spread = 14,
            Gravity = new Vector3(0.12f, 0.18f, 0),
            InitialVelocityMin = 0.3f,
            InitialVelocityMax = 0.6f,
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.6f,
            Preprocess = 0.8,
        });
        _blazes[p] = new Blaze { Root = root, Flames = flames, Left = BurnSeconds };
        _sounds.Play(Sound.Don);
    }

    private static StandardMaterial3D Glowing(Color color) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = color,
        Transparency = color.A < 1 ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
    };

    private void UpdateBlazes(double delta)
    {
        if (_blazes.Count == 0) return;
        foreach (var (p, blaze) in _blazes.ToList())
        {
            blaze.Left -= delta;
            blaze.Time += delta;
            if (blaze.Left <= 0 || !Blocks.IsFurnace(_world.Peek(p)))
            {
                blaze.Root.QueueFree();
                _blazes.Remove(p);
                continue;
            }
            for (var i = 0; i < blaze.Flames.Length; i++)
            {
                // Chaque langue de feu danse à son rythme, les pieds sur la sole.
                var tall = 0.65f + 0.35f * MathF.Sin((float)blaze.Time * (7 + i % 3 * 2.5f) + i * 1.9f) + (i is 2 or 3 or 4 ? 0.3f : 0);
                var flame = blaze.Flames[i];
                flame.Scale = new Vector3(1, tall, 1);
                flame.Position = new Vector3(flame.Position.X, 0.14f + 0.08f * tall, flame.Position.Z);
            }
        }
    }
}
