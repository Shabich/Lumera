using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Les colonnes de lumière des sanctuaires : quelques cylindres sans éclairage, affichés même
/// quand le terrain est trop loin pour être chargé. La recherche des lieux se fait sur un autre fil.
/// </summary>
public sealed partial class ShrineBeacons : Node3D
{
    private const float Tall = 520;
    private static readonly Shader Column = GD.Load<Shader>("res://shaders/colonne.gdshader");

    private readonly TerrainGenerator _generator;
    private readonly Dictionary<Shrine, Node3D> _columns = [];
    private Task<List<Shrine>>? _search;
    private (int, int) _searched = (int.MinValue, 0);

    public ShrineBeacons(TerrainGenerator generator) => _generator = generator;

    /// <summary>Les sanctuaires des environs déjà trouvés.</summary>
    public IEnumerable<Shrine> Known => _columns.Keys;

    public void Update(Vector3 eye)
    {
        var here = ((int)Math.Floor(eye.X / 256.0), (int)Math.Floor(eye.Z / 256.0));
        if (_search is null && here != _searched)
        {
            _searched = here;
            var (x, z) = (eye.X, eye.Z);
            _search = Task.Run(() => _generator.ShrinesNear(x, z).ToList());
        }
        if (_search is { IsCompletedSuccessfully: true } done)
        {
            foreach (var shrine in done.Result)
                if (!_columns.ContainsKey(shrine)) Raise(shrine);
            _search = null;
        }
        else if (_search is { IsFaulted: true } failed)
        {
            GD.PushError($"Sanctuaires introuvables : {failed.Exception?.InnerException?.Message}");
            _search = null;
        }
        // De loin, la colonne s'élargit pour ne pas devenir un fil.
        foreach (var column in _columns.Values)
        {
            var far = new Vector2(column.Position.X - eye.X, column.Position.Z - eye.Z).Length();
            var wide = Mathf.Clamp(far / 140, 1, 6);
            column.Scale = new Vector3(wide, 1, wide);
            column.Visible = far < 1450;
        }
    }

    private void Raise(Shrine shrine)
    {
        var top = shrine.Summit;
        var column = new Node3D { Position = new Vector3(top.X + 0.5f, top.Y + 1, top.Z + 0.5f) };
        foreach (var (radius, force) in ((float, float)[])[(1.4f, 0.95f), (4.5f, 0.45f)])
        {
            var material = new ShaderMaterial { Shader = Column };
            material.SetShaderParameter("teinte", new Color(Gods.Of(shrine.God).Color));
            material.SetShaderParameter("force", force);
            material.SetShaderParameter("bas", column.Position.Y);
            material.SetShaderParameter("hauteur", Tall);
            column.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh
                {
                    TopRadius = radius, BottomRadius = radius, Height = Tall, RadialSegments = 16, Rings = 1,
                    CapTop = false, CapBottom = false, Material = material,
                },
                Position = new Vector3(0, Tall / 2, 0),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        _columns[shrine] = column;
        AddChild(column);
    }
}
