using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Ce que toute créature doit avoir : un modèle, des membres qui tiennent, une attaque visible, un butin.</summary>
public sealed class RosterTests
{
    public static IEnumerable<object[]> All => Enum.GetValues<Species>().Select(s => new object[] { s });

    [Theory, MemberData(nameof(All))]
    public void SonModeleEstDessineEtSesMembresOntUnPivot(Species species)
    {
        var model = Creatures.Get(species);
        Assert.Equal(species, model.Species);
        Assert.False(string.IsNullOrWhiteSpace(model.Name));
        Assert.False(string.IsNullOrWhiteSpace(model.Role));
        Assert.True(model.Triangles.Count > 100, $"{species} : {model.Triangles.Count} triangles");
        Assert.All(model.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }),
            p => Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z)));
        foreach (var limb in model.Triangles.Select(t => t.Limb).Distinct().Where(l => l != Limb.Body))
            Assert.True(model.Pivots.ContainsKey(limb), $"{species} {limb}");
        foreach (var anim in Enum.GetValues<Anim>())
            Assert.True(float.IsFinite(Creatures.Lift(species, anim, 1.3)), $"{species} {anim}");
    }

    [Theory, MemberData(nameof(All))]
    public void SiElleAttaqueCelaSeVoit(Species species)
    {
        // La pose qui blesse : celle du monstre, de la bête qui riposte ou du boss.
        var anim = Wildlife.Monsters.ContainsKey(species) ? Anim.Curieux
            : Wildlife.Ripostes.ContainsKey(species) ? Anim.Riposte
            : Wildlife.IsBoss(species) ? Anim.Fuite : (Anim?)null;
        if (anim is not { } attack) return;
        var limbs = Creatures.Get(species).Pivots.Keys.ToList();
        var most = 0f;
        for (var i = 0; i < 100; i++)
        {
            var t = i * 0.05;
            most = Math.Max(most, Math.Abs(Creatures.Lift(species, attack, t) - Creatures.Lift(species, Anim.Repos, t)) * 3);
            foreach (var limb in limbs)
            {
                var p = Creatures.Pose(species, limb, attack, t);
                var q = Creatures.Pose(species, limb, Anim.Repos, t);
                most = Math.Max(most, Math.Abs(p.Pitch - q.Pitch) + Math.Abs(p.Yaw - q.Yaw) + Math.Abs(p.Roll - q.Roll));
            }
        }
        Assert.True(most > 0.2f, $"{species} : attaque invisible ({most})");
    }

    [Theory, MemberData(nameof(All))]
    public void ElleAViePlaceDeViseeEtButin(Species species)
    {
        Assert.True(Wildlife.Health(species) > 0);
        var (half, bottom, top) = Wildlife.Hitbox(species);
        // Le golem-montagne est paisible et intouchable : on marche dessus, on ne le frappe pas.
        if (species == Species.GolemMontagne) Assert.Equal((0f, 0f, 0f), (half, bottom, top));
        else Assert.True(half > 0 && top > bottom);
        Assert.NotEmpty(Wildlife.Table(species));
        Assert.All(Wildlife.Table(species), l => Assert.True(Items.IsKnown(l.Item) && l.Chance > 0 && l.Max >= l.Min, $"{species} {l.Item}"));
    }
}
