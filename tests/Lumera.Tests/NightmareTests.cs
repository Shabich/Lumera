using System.Numerics;
using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class NightmareTests
{
    public static TheoryData<Species> Nightmares => new(Species.Songecreux, Species.Chuchoteur, Species.Pantin,
        Species.MangeReves, Species.BrameNuit, Species.MainRampante);

    [Theory]
    [MemberData(nameof(Nightmares))]
    public void UnCauchemarEstDessineAnimeEtResteSurLeSol(Species species)
    {
        var model = Creatures.Get(species);
        Assert.Equal(species, model.Species);
        Assert.InRange(model.Triangles.Count, 500, 15_000);
        foreach (var anim in Enum.GetValues<Anim>())
        {
            // Quelque chose bouge.
            Assert.Contains(model.Pivots.Keys, limb => Creatures.Pose(species, limb, anim, 0.7) != default);
            var low = float.MaxValue;
            var when = 0.0;
            for (var t = 0.0; t < 4; t += 0.05)
            {
                var lift = Creatures.Lift(species, anim, t);
                foreach (var tri in model.Triangles)
                {
                    if (!Creatures.Visible(species, tri.Limb, anim)) continue;
                    foreach (var corner in (Vector3[])[tri.A, tri.B, tri.C])
                    {
                        var y = Moved(model, tri.Limb, corner, anim, t).Y + lift;
                        if (y < low) (low, when) = (y, t);
                    }
                }
            }
            Assert.True(low > -0.12f, $"{model.Name} {anim} : {low} à {when:0.00}");
        }
    }

    private static Vector3 Moved(CreatureModel model, Limb limb, Vector3 p, Anim anim, double t)
    {
        for (Limb? at = limb; at is { } l; at = Creatures.Parent(l))
        {
            var pose = Creatures.Pose(model.Species, l, anim, t);
            var turn = Matrix4x4.CreateRotationZ(pose.Roll) * Matrix4x4.CreateRotationX(pose.Pitch) * Matrix4x4.CreateRotationY(pose.Yaw);
            p = Vector3.Transform(p - model.Pivots[l], turn) + model.Pivots[l];
        }
        return p;
    }
}
