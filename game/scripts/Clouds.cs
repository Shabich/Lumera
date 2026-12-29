using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les nuages en volume : des bancs autour des îles volantes, et quelques-uns dans le ciel libre.</summary>
public sealed partial class Clouds : Node3D
{
    private const int Cell = 80, Reach = 5;

    private readonly TerrainGenerator _generator;
    private readonly BoxMesh _box = new() { Size = Vector3.One };
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://shaders/nuage.gdshader") };
    private readonly System.Collections.Generic.List<(MeshInstance3D Node, Vector3 Home, float Phase)> _banks = [];
    private Vector2I? _center;
    private double _time;

    public Clouds(TerrainGenerator generator)
    {
        _generator = generator;
        var noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.06f, FractalOctaves = 3 };
        _material.SetShaderParameter("grain", new NoiseTexture3D { Width = 48, Height = 48, Depth = 48, Seamless = true, Noise = noise });
    }

    public void Update(double delta, Vector3 player, float day, float rain, Color sky, bool hidden, bool moving)
    {
        Visible = !hidden;
        if (hidden) return;
        var center = new Vector2I(Mathf.FloorToInt(player.X / Cell), Mathf.FloorToInt(player.Z / Cell));
        if (center != _center) Place(center);

        var white = new Color("46518c").Lerp(new Color("fffaf4"), day).Lerp(sky, rain * 0.55f);
        _material.SetShaderParameter("haut", white);
        _material.SetShaderParameter("bas", white.Lerp(sky, 0.55f).Darkened(rain * 0.3f));
        _material.SetShaderParameter("lointain", sky);
        _material.SetShaderParameter("densite", 1f + rain * 0.8f);
        _material.SetShaderParameter("mouvement", moving ? 1f : 0f);

        // Chaque banc tourne lentement autour de sa place : il passe et repasse contre son île.
        if (moving) _time += delta;
        foreach (var (node, home, phase) in _banks)
        {
            var turn = (float)_time * 0.025f + phase;
            node.Position = home + new Vector3(Mathf.Cos(turn) * 9, Mathf.Sin(turn * 2.3f) * 1.5f, Mathf.Sin(turn) * 9);
        }
    }

    private void Place(Vector2I center)
    {
        _center = center;
        foreach (var (node, _, _) in _banks) node.QueueFree();
        _banks.Clear();
        for (var cz = center.Y - Reach; cz <= center.Y + Reach; cz++)
        for (var cx = center.X - Reach; cx <= center.X + Reach; cx++)
        {
            var random = new Random(HashCode.Combine(cx, cz, 7919));
            if (_generator.IslandIn(cx, cz) is { } island)
            {
                // Trois bancs accrochés aux flancs et sous le ventre de l'île.
                for (var i = 0; i < 3; i++)
                {
                    var angle = random.NextSingle() * Mathf.Tau;
                    var away = island.Radius * (0.7f + 0.5f * random.NextSingle());
                    var y = island.Top - island.Depth * (0.15f + 0.6f * random.NextSingle());
                    var wide = island.Radius * (1.7f + random.NextSingle()) + 22;
                    Add(new Vector3(island.X + Mathf.Cos(angle) * away, y, island.Z + Mathf.Sin(angle) * away),
                        new Vector3(wide, wide * 0.4f, wide * 0.85f), random);
                }
            }
            else if (random.Next(100) < 9)
            {
                var wide = 44 + random.Next(40);
                Add(new Vector3((cx + random.NextSingle()) * Cell, 318 + random.Next(70), (cz + random.NextSingle()) * Cell),
                    new Vector3(wide, wide * 0.28f, wide * 0.75f), random);
            }
        }
    }

    private void Add(Vector3 home, Vector3 size, Random random)
    {
        var node = new MeshInstance3D
        {
            Mesh = _box, MaterialOverride = _material, Scale = size, Position = home,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(node);
        node.SetInstanceShaderParameter("graine", random.NextSingle());
        _banks.Add((node, home, random.NextSingle() * Mathf.Tau));
    }
}
