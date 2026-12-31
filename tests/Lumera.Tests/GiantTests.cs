using System.Numerics;
using Lumera.Core;
using Xunit;
using Xunit.Abstractions;

namespace Lumera.Tests;

public sealed class GiantTests(ITestOutputHelper output)
{
    private const int Ground = 300;

    private static Creature Golem() => new() { Id = 9, Species = Species.GolemMontagne, X = 0, Y = Ground, Z = 0, Anim = Anim.Repos };
    private static Creature Turtle() => new() { Id = 8, Species = Species.TortueMontagne, X = 0, Y = Ground, Z = 0, Anim = Anim.Repos };

    private static Block? Flat(BlockPos p) => p.Y < Ground ? Block.Pierre : Block.Air;

    private static void Frame(GiantDeck deck, PlayerBody body, Creature beast, MoveInput input)
    {
        deck.Carry(body, [beast], Flat);
        body.Step(Flat, input, 1 / 60.0);
        deck.Settle(body, [beast], Flat);
    }

    /// <summary>Marche vers un point du repère de la bête (lacet nul) ; vrai s'il est atteint.</summary>
    private static void Walk(GiantDeck deck, PlayerBody body, Creature beast, double x, double z, int frames = 3000, bool jump = false)
    {
        for (var i = 0; i < frames; i++)
        {
            double dx = beast.X + x - body.X, dz = beast.Z + z - body.Z, length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 0.4) return;
            Frame(deck, body, beast, new MoveInput((float)(dx / length), (float)(dz / length), jump, false, false));
        }
    }

    [Fact]
    public void Du_sol_on_monte_par_l_escalier_jusqu_au_sommet_du_golem()
    {
        var golem = Golem();
        var time = 0.0;
        var deck = new GiantDeck { Time = _ => time };
        var body = new PlayerBody { X = 0.5, Y = Ground, Z = 68 };
        for (var z = 62; z >= -8; z -= 2)
        {
            Walk(deck, body, golem, 0.5, z, 600);
            Assert.True(Math.Abs(body.Z - z) < 1, $"bloqué en {body.X:0.0} {body.Y - Ground:0.0} {body.Z:0.0}, vers {z}");
            time += 0.5;
        }
        Assert.True(body.Y > Ground + 43, $"{body.Y - Ground}");
        Assert.Equal(golem.Id, deck.Riding);
        Assert.False(GiantDeck.Inside(new((float)body.X, (float)body.Y - Ground + 0.05f, (float)body.Z), time, Species.GolemMontagne, Anim.Repos),
            $"dans la pierre en {body.X:0.00} {body.Y - Ground:0.00} {body.Z:0.00}");
    }

    [Fact]
    public void Le_golem_qui_marche_nous_porte_sans_nous_projeter()
    {
        var golem = Golem();
        golem.Anim = Anim.Marche;
        var time = 0.0;
        var deck = new GiantDeck { Time = _ => time };
        var body = new PlayerBody { X = 0, Y = Ground + 60, Z = -10 };
        var last = 0.0;
        for (var i = 0; i < 60 * 40; i++)
        {
            time = i / 60.0;
            golem.Z -= 0.8 / 60;
            golem.Yaw += 0.03f / 60;
            Frame(deck, body, golem, default);
            if (i > 300)
            {
                Assert.Equal(golem.Id, deck.Riding);
                Assert.True(Math.Abs(body.Y - last) < 0.3, $"saut de {body.Y - last:0.00} à {time:0.0} s");
            }
            last = body.Y;
        }
        Assert.InRange(body.Y, Ground + 40, Ground + 52);
        var away = Math.Sqrt(Math.Pow(body.X - golem.X, 2) + Math.Pow(body.Z - golem.Z, 2));
        Assert.True(away is > 8 and < 12, $"resté à sa place : {away}");
    }

    [Theory]
    [InlineData(Species.GolemMontagne, 45, 70)]
    [InlineData(Species.TortueMontagne, 9, 15)]
    public void Ni_traverse_ni_coince(Species species, int across, int high)
    {
        var beast = species == Species.GolemMontagne ? Golem() : Turtle();
        var deck = new GiantDeck();
        var random = new Random(3);
        var reach = species == Species.GolemMontagne ? 60 : 12;
        for (var n = 0; n < 150; n++)
        {
            var body = new PlayerBody
            {
                X = random.NextDouble() * across * 2 - across, Y = Ground + random.NextDouble() * high,
                Z = random.NextDouble() * reach * 2 - reach, Flying = true,
            };
            for (var i = 0; i < 90; i++) Frame(deck, body, beast, default);
            Assert.False(GiantDeck.Inside(new((float)body.X, (float)(body.Y - Ground), (float)body.Z), 0, species, Anim.Repos),
                $"essai {n} : {body.X:0.0} {body.Y - Ground:0.0} {body.Z:0.0}");
        }
    }

    [Fact]
    public void On_ne_traverse_pas_un_pied_du_golem()
    {
        var golem = Golem();
        var deck = new GiantDeck();
        var body = new PlayerBody { X = 45, Y = Ground, Z = 28 };
        for (var i = 0; i < 600; i++) Frame(deck, body, golem, new MoveInput(-1, 0, false, false, false));
        Assert.True(body.X > 24, $"{body.X}");
        Assert.InRange(body.Y, Ground, Ground + 2);
    }

    [Fact]
    public void Du_sol_on_gravit_la_tortue_par_sa_queue_et_elle_nous_porte()
    {
        var turtle = Turtle();
        var deck = new GiantDeck();
        var body = new PlayerBody { X = 0, Y = Ground, Z = 14 };
        Walk(deck, body, turtle, 0, 4.5, 900);
        Assert.True(body.Y >= Ground + 4.3, $"{body.Y - Ground:0.0} à z {body.Z:0.0}");
        Assert.Equal(turtle.Id, deck.Riding);
        var (x, z) = (body.X, body.Z);
        deck.Carry(body, [turtle], Flat);
        turtle.X += 1;
        deck.Carry(body, [turtle], Flat);
        Assert.Equal(x + 1, body.X, 2);
        Assert.Equal(z, body.Z, 2);
    }

    [Fact]
    public void Le_golem_est_colossal_et_pas_trop_lourd()
    {
        var model = Creatures.Get(Species.GolemMontagne);
        var p = model.Triangles.SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
        var size = p.Aggregate(Vector3.Max) - p.Aggregate(Vector3.Min);
        // Deux fois la baleine céleste, dans sa longueur.
        Assert.InRange(size.Z, 96, 125);
        Assert.InRange(model.Triangles.Count, 20_000, 160_000);
        foreach (var limb in model.Triangles.Select(t => t.Limb).Distinct())
            Assert.True(model.Pivots.ContainsKey(limb), $"{limb}");
        foreach (var anim in Enum.GetValues<Anim>())
        foreach (var limb in model.Pivots.Keys)
        {
            var pose = Creatures.Pose(Species.GolemMontagne, limb, anim, 3.3);
            Assert.True(float.IsFinite(pose.Pitch) && float.IsFinite(pose.Yaw), $"{limb} {anim}");
        }
    }

    [Fact]
    public void Il_vit_dans_les_pres_tourne_en_rond_et_reste_loin_des_villages()
    {
        var generator = new TerrainGenerator(1, TerrainGenerator.FinishRelief);
        var sites = (from x in Enumerable.Range(-1, 2)
                     from z in Enumerable.Range(-1, 2)
                     let site = generator.GolemIn(x, z)
                     where site is not null
                     select site).ToList();
        Assert.NotEmpty(sites);
        var life = new Wildlife(new Random(1));
        var golem = life.AddGolem(generator, sites[0], 0);
        Assert.Equal(TerrainGenerator.GolemRound, Math.Sqrt(Math.Pow(golem.X - sites[0].X, 2) + Math.Pow(golem.Z - sites[0].Z, 2)), 3);
        Assert.Equal((0f, 0f, 0f), Wildlife.Hitbox(golem.Species));
        output.WriteLine($"golem de la graine 1 : {sites[0]}");
    }
}
