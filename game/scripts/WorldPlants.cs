using Godot;
using Lumera.Core;

namespace Lumera.Game;

/// <summary>Les plantes-mâchoires des sections affichées : elles naissent et partent avec le décor.</summary>
public sealed partial class WorldView
{
    private readonly Dictionary<BlockPos, SnapPlantView> _plants = [];

    /// <summary>Met les plantes d'une section d'accord avec ses blocs ; celles qui restent gardent leur élan.</summary>
    private void PlacePlants(SectionKey key, SectionView view, List<System.Numerics.Vector3> found)
    {
        if (found.Count == 0 && view.Plants is null) return;
        var wanted = found.Select(p => new BlockPos(key.Pos.X * 16 + (int)p.X, key.Index * 16 + (int)p.Y, key.Pos.Z * 16 + (int)p.Z)).ToHashSet();
        var here = view.Plants ??= [];
        foreach (var (pos, plant) in here.ToArray())
        {
            if (wanted.Contains(pos)) continue;
            here.Remove(pos);
            _plants.Remove(pos);
            plant.QueueFree();
        }
        foreach (var pos in wanted)
        {
            if (here.ContainsKey(pos)) continue;
            var plant = new SnapPlantView(pos);
            here[pos] = _plants[pos] = plant;
            AddChild(plant);
        }
        if (here.Count == 0) view.Plants = null;
    }

    /// <summary>Anime les plantes proches de l'œil ; elles guettent la proie donnée.</summary>
    public void AnimatePlants(double delta, Vector3 eye, Vector3 prey)
    {
        foreach (var plant in _plants.Values) plant.Animate(delta, eye, prey);
    }

    /// <summary>La plante de cette case mord : vrai si ses mâchoires viennent de claquer.</summary>
    public bool Snap(BlockPos pos) => _plants.TryGetValue(pos, out var plant) && plant.Snap();
}
