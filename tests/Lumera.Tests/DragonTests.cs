using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class DragonTests
{
    [Theory]
    [InlineData(Species.FeeDragon)]
    [InlineData(Species.Drake)]
    [InlineData(Species.Basilic)]
    [InlineData(Species.CerfLanterne)]
    [InlineData(Species.Cabri)]
    [InlineData(Species.Rodeur)]
    [InlineData(Species.Dragon)]
    public void LesPiedsNeGlissentPasSousLeSol(Species species)
    {
        // Tout au long de la marche, aucun sommet des pieds ne s'enfonce, et au moins deux pieds sont posés.
        var model = Creatures.Get(species);
        Limb[] paws = [Limb.PawFL, Limb.PawFR, Limb.PawBL, Limb.PawBR];
        for (var t = 0.0; t < 1.3; t += 0.05)
        {
            var lows = paws.Select(paw => model.Triangles.Where(x => x.Limb == paw).Min(x =>
            {
                var p = x.A;
                for (Limb? l = paw; l is { } limb; l = Creatures.Parent(limb))
                {
                    var pose = Creatures.Pose(species, limb, Anim.Marche, t);
                    var turn = System.Numerics.Quaternion.CreateFromYawPitchRoll(pose.Yaw, pose.Pitch, pose.Roll);
                    p = System.Numerics.Vector3.Transform(p - model.Pivots[limb], turn) + model.Pivots[limb];
                }
                return p.Y + Creatures.Lift(species, Anim.Marche, t);
            })).ToList();
            Assert.True(lows.All(y => y > -0.09f), $"pied sous le sol à {t} : {string.Join(" ; ", lows)}");
            Assert.True(lows.Count(y => y < 0.09f) >= 2, $"pieds en l'air à {t}");
        }
    }

    [Fact]
    public void LesTexturesSontPoseesSurDesRectangles()
    {
        // Tout est fait de volumes et de voiles : chaque triangle est un demi-rectangle, avec un angle droit.
        static bool Square(System.Numerics.Vector3 corner, System.Numerics.Vector3 a, System.Numerics.Vector3 b) =>
            MathF.Abs(System.Numerics.Vector3.Dot(a - corner, b - corner)) < 1e-4f;
        Assert.All(Creatures.Models, m => Assert.All(m.Triangles,
            t => Assert.True(Square(t.A, t.B, t.C) || Square(t.B, t.A, t.C) || Square(t.C, t.A, t.B))));
    }

    [Fact]
    public void LaVouivreMarcheSurSesAilesRepliees()
    {
        foreach (var anim in new[] { Anim.Repos, Anim.Marche, Anim.Curieux, Anim.Sommeil })
        {
            Assert.True(Creatures.Visible(Species.FeeDragon, Limb.LegFL, anim));
            Assert.False(Creatures.Visible(Species.FeeDragon, Limb.WingL, anim));
        }
        Assert.True(Creatures.Visible(Species.FeeDragon, Limb.WingR, Anim.Vol));
        Assert.False(Creatures.Visible(Species.FeeDragon, Limb.LegFR, Anim.Vol));
    }

    [Fact]
    public void LeDragonVoleSePosePuisOffreUneEcaille()
    {
        var world = new World(1);
        var n = Enumerable.Range(-40, 81).SelectMany(cz => Enumerable.Range(-40, 81).Select(cx => world.Generator.NeedleIn(cx, cz)))
            .First(n => n is { } v && world.Generator.IsMist(v.X, v.Z))!.Value;
        for (var cz = (n.Z - 144) >> 4; cz <= (n.Z + 144) >> 4; cz++)
        for (var cx = (n.X - 144) >> 4; cx <= (n.X + 144) >> 4; cx++)
            world.Insert(new Chunk(new ChunkPos(cx, cz)));
        var wild = new Wildlife(new Random(3));
        var player = new Presence(0, n.X, 250, n.Z, 0);
        Creature? dragon = null;
        bool flew = false, landed = false;
        for (var i = 0; i < 20_000 && !landed; i++)
        {
            wild.Update(world, [player], false, 0.1);
            dragon ??= wild.All.FirstOrDefault(c => c.Species == Species.Dragon);
            if (dragon is null) continue;
            flew |= dragon.Anim == Anim.Vol && dragon.Y > 270;
            landed = flew && dragon.Anim != Anim.Vol;
        }
        Assert.True(flew && landed, $"vol {flew}, posé {landed}");
        Assert.Equal(Items.Ecaille, wild.Interact(dragon!.Id, Items.Ragout).Item);
        Assert.Equal(0, wild.Interact(dragon.Id, Items.Ragout).Count);
        Assert.Contains(Recipes.List, r => r.Result == Items.Talisman);
    }

    [Fact]
    public void ChaquePieceAUnMembreQuiPivote() =>
        Assert.All(Creatures.Models, m =>
        {
            Assert.All(m.Triangles, t => Assert.True(m.Pivots.ContainsKey(t.Limb) && float.IsFinite(t.A.X + t.B.Y + t.C.Z), m.Name));
            // Le golem-montagne fait plus de cent blocs : il a droit à davantage.
            Assert.InRange(m.Triangles.Count, 12, m.Species == Species.GolemMontagne ? 160_000 : 90_000);
        });

    [Fact]
    public void LeDragonSePoseSurLesToitsEtNonATravers()
    {
        var world = new World(1);
        var n = Enumerable.Range(-40, 81).SelectMany(cz => Enumerable.Range(-40, 81).Select(cx => world.Generator.NeedleIn(cx, cz)))
            .First(n => n is { } v && world.Generator.IsMist(v.X, v.Z))!.Value;
        // Une immense terrasse bien au-dessus du relief d'origine.
        for (var cz = (n.Z - 144) >> 4; cz <= (n.Z + 144) >> 4; cz++)
        for (var cx = (n.X - 144) >> 4; cx <= (n.X + 144) >> 4; cx++)
        {
            var chunk = new Chunk(new ChunkPos(cx, cz));
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++) chunk.Set(x, 270, z, Block.Pierre);
            world.Insert(chunk);
        }
        var wild = new Wildlife(new Random(3));
        var player = new Presence(0, n.X, 250, n.Z, 0);
        Creature? dragon = null;
        var landed = false;
        for (var i = 0; i < 20_000 && !landed; i++)
        {
            wild.Update(world, [player], false, 0.1);
            dragon ??= wild.All.FirstOrDefault(c => c.Species == Species.Dragon);
            landed = dragon is not null && dragon.Anim != Anim.Vol;
        }
        Assert.True(landed);
        Assert.Equal(271, dragon!.Y);
    }
}

public sealed class GrandDragonTests
{
    // La taille de ce qu'on voit, ailes déployées (au repos, la fée-dragon enroule sa queue).
    private static System.Numerics.Vector3 Size(Species s)
    {
        var points = Creatures.Get(s).Triangles.Where(t => Creatures.Visible(s, t.Limb, Anim.Vol))
            .SelectMany(t => new[] { t.A, t.B, t.C }).ToList();
        return points.Aggregate(System.Numerics.Vector3.Max) - points.Aggregate(System.Numerics.Vector3.Min);
    }

    [Fact]
    public void IlFaitEnvironQuatreFoisLaFeeDragon()
    {
        // Envergure et hauteur, dans le dessin (les longs bois de sa tête comptent dans la hauteur).
        Assert.InRange(Size(Species.Dragon).X / Size(Species.FeeDragon).X, 3.5f, 5);
        Assert.InRange(Size(Species.Dragon).Y / Size(Species.FeeDragon).Y, 3.5f, 6);
    }

    [Fact]
    public void SesAilesOntUnBrasUnAvantBrasUnPoignetEtDesDoigts()
    {
        var model = Creatures.Get(Species.Dragon);
        foreach (var limb in new[] { Limb.WingL, Limb.WingTipL, Limb.HandL, Limb.FingerAL, Limb.FingerBL, Limb.Jaw })
            Assert.Contains(model.Triangles, t => t.Limb == limb);
        Assert.Equal(Limb.WingTipL, Creatures.Parent(Limb.HandL));
        // Repliée au sol, l'aile n'est pas celle qu'il déploie en vol.
        Assert.NotEqual(Creatures.Pose(Species.Dragon, Limb.WingTipR, Anim.Repos, 0), Creatures.Pose(Species.Dragon, Limb.WingTipR, Anim.Vol, 0));
    }

    [Fact]
    public void CEstUnBossQuiResteApprivoisableAuRagout()
    {
        Assert.True(Wildlife.IsBossRank(Species.Dragon));
        Assert.False(Wildlife.IsBoss(Species.Dragon));
        Assert.Equal(50, Lumera.Core.PlayerProfile.KillXp(Species.Dragon, false));
        var dragon = new Wildlife(new Random(1)).Add(Species.Dragon, 0, 300, 0);
        Assert.False(Wildlife.Fighting(dragon));
        dragon.Vigor = 0.2f;
        Assert.True(Wildlife.Fighting(dragon));
        Assert.Equal(3, Wildlife.Fan(dragon));
    }
}
