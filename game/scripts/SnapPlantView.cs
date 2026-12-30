using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>
/// Une plante-mâchoire géante. De près, ses morceaux bougent ; de loin, une seule forme figée ;
/// très loin, rien. Les formes sont calculées une fois et partagées entre toutes les plantes.
/// </summary>
public sealed partial class SnapPlantView : Node3D
{
    /// <summary>Jusqu'où elle bouge, et jusqu'où on la voit (en blocs).</summary>
    private const float Moves = 22, Seen = 90;

    private readonly float _turn, _start;
    private Node3D? _rig;
    private MeshInstance3D[]? _far;
    private Node3D[]? _nodes;
    private float _time, _attention, _snap = -1;
    private readonly float[] _aim = new float[3];

    public SnapPlantView(BlockPos pos)
    {
        // Chaque plante a son orientation, sa taille et son rythme, toujours les mêmes à la même case.
        var h = (uint)(pos.X * 73856093 ^ pos.Y * 19349663 ^ pos.Z * 83492791);
        _turn = h % 628 / 100f;
        _start = (h >> 10) % 1000 / 37f;
        Position = new Vector3(pos.X + 0.5f, pos.Y, pos.Z + 0.5f);
        Rotation = new Vector3(0, _turn, 0);
        Scale = Vector3.One * (0.92f + (h >> 20) % 5 * 0.05f);
    }

    /// <summary>Referme les gueules d'un coup ; faux si le dernier claquement est trop récent.</summary>
    public bool Snap()
    {
        if (_snap >= 0 && _snap < SnapPlant.SnapEvery) return false;
        _snap = 0;
        return true;
    }

    public void Animate(double delta, Vector3 eye, Vector3 prey)
    {
        _time += (float)delta;
        if (_snap >= 0) _snap += (float)delta;
        var far = eye.DistanceSquaredTo(Position);
        var near = far < Moves * Moves;
        if (near && _rig is null) BuildRig();
        if (!near && far < Seen * Seen && _far is null) BuildFar();
        if (_rig is not null) _rig.Visible = near;
        if (_far is not null)
            foreach (var mesh in _far) mesh.Visible = !near && far < Seen * Seen;
        if (!near) return;

        var toward = prey - Position;
        var flat = new Vector2(toward.X, toward.Z).Length();
        var wanted = Mathf.Clamp((SnapPlant.Notices - toward.Length()) / (SnapPlant.Notices - 2.2f), 0, 1);
        _attention = Mathf.MoveToward(_attention, wanted, (float)delta * 1.6f);
        // L'angle vers la proie, dans le repère de la plante (les têtes regardent vers -Z).
        var angle = flat < 0.05f ? 0 : Mathf.Atan2(-toward.X, -toward.Z) - _turn;
        var time = _start + _time;
        var parts = SnapPlant.Parts;
        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (part.Role == PlantRole.Base)
            {
                // La rosette respire.
                _nodes![i].Scale = new Vector3(1, 1 + 0.035f * Mathf.Sin(time * 1.3f), 1);
                continue;
            }
            // Les tiges sont parcourues dans l'ordre : le premier tronçon règle la visée de toute la tige.
            // Chaque tête se tourne entièrement vers la proie ; passée dans son dos, elle fait le tour.
            if (part.Parent < 0)
            {
                var goal = _attention <= 0 ? 0 : Mathf.AngleDifference(part.Turn, angle);
                var ease = 1 - Mathf.Exp(-(float)delta * 3);
                _aim[part.Chain] = Mathf.Lerp(_aim[part.Chain], goal, ease);
            }
            var pose = SnapPlant.Pose(part, new PlantMood(time, _attention, _aim[part.Chain], _snap));
            var turn = new Vector3(pose.X, pose.Y, pose.Z);
            // Le premier tronçon ajoute l'orientation de sa tige (les rotations autour de Y s'additionnent).
            if (part.Parent < 0) turn.Y += part.Turn;
            _nodes![i].Rotation = turn;
        }
    }

    private void BuildRig()
    {
        AddChild(_rig = new Node3D());
        var parts = SnapPlant.Parts;
        _nodes = new Node3D[parts.Count];
        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            var pivot = Vec(part.Pivot);
            // La position suit l'orientation de la tige, comme dans SnapPlant.Local.
            var origin = part.Parent < 0 ? pivot.Rotated(Vector3.Up, part.Turn) : pivot - Vec(parts[part.Parent].Pivot);
            var node = _nodes[i] = new Node3D { Position = origin };
            (part.Parent < 0 ? _rig : _nodes[part.Parent]).AddChild(node);
            foreach (var glow in (bool[])[false, true])
                if (PartMesh(i, glow) is { } mesh)
                    node.AddChild(new MeshInstance3D { Mesh = mesh });
        }
    }

    private void BuildFar()
    {
        _far = new[] { false, true }.Select(glow => FarMesh(glow)).OfType<ArrayMesh>()
            .Select(mesh => new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }).ToArray();
        foreach (var mesh in _far) AddChild(mesh);
    }

    private static readonly Dictionary<(int Part, bool Glow), ArrayMesh?> Meshes = [];

    private static ArrayMesh? PartMesh(int index, bool glow)
    {
        if (Meshes.TryGetValue((index, glow), out var known)) return known;
        var part = SnapPlant.Parts[index];
        return Meshes[(index, glow)] = CreatureView.Merge(part.Tris, Vec(part.Pivot), glow);
    }

    private static ArrayMesh? FarMesh(bool glow)
    {
        if (Meshes.TryGetValue((-1, glow), out var known)) return known;
        return Meshes[(-1, glow)] = CreatureView.Merge(SnapPlant.Frozen(new PlantMood(0, 0, 0, -1)), Vector3.Zero, glow);
    }

    private static Vector3 Vec(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
