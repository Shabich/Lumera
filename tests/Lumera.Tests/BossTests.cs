using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class BossTests
{
    public static TheoryData<Species> Bosses => new(Species.GolemMontagne, Species.GuivreCavernes, Species.HarpieOrage,
        Species.LeviathanNuages, Species.HydreRoseaux);

    [Theory]
    [MemberData(nameof(Bosses))]
    public void UnBossEstGrandDessineEtAnime(Species species)
    {
        var model = Creatures.Get(species);
        Assert.Equal(species, model.Species);
        Assert.InRange(model.Triangles.Count, 2_000, 60_000);
        // Grand : au moins sept blocs dans une direction.
        var points = model.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
        var size = points.Aggregate(System.Numerics.Vector3.Max) - points.Aggregate(System.Numerics.Vector3.Min);
        Assert.True(MathF.Max(size.X, MathF.Max(size.Y, size.Z)) >= 7, $"{model.Name} {size}");
        // Au repos, rien ne s'enfonce dans le sol.
        Assert.True(points.Min(p => p.Y) > -0.03f, model.Name);
        foreach (var limb in model.Triangles.Select(t => t.Limb).Distinct())
            Assert.True(model.Pivots.ContainsKey(limb), $"{model.Name} {limb}");
        // Chaque animation bouge, avec des angles qui restent des nombres.
        foreach (var anim in Enum.GetValues<Anim>())
        {
            var poses = model.Pivots.Keys.Select(l => Creatures.Pose(species, l, anim, 0.7)).ToArray();
            Assert.All(poses, p => Assert.True(float.IsFinite(p.Pitch) && float.IsFinite(p.Yaw) && float.IsFinite(p.Roll)));
            Assert.Contains(poses, p => p != default);
        }
    }
}
