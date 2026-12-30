using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>La tortue-montagne : elle ne reste pas prise dans les arbres, et on la monte.</summary>
public sealed class ColossusTests
{
    private const int Ground = 300;
    private const Species Turtle = Species.TortueMontagne;

    private static World Stage() => SpeciesTests.Stage();

    private static void Tree(World world, int x, int z, int height = 8)
    {
        for (var y = 0; y < height; y++) world.SetBlock(new BlockPos(x, Ground + y, z), Block.Tronc);
        for (var dy = -1; dy <= 1; dy++)
        for (var dz = -2; dz <= 2; dz++)
        for (var dx = -2; dx <= 2; dx++)
            if (dx != 0 || dz != 0 || dy > 0) world.SetBlock(new BlockPos(x + dx, Ground + height + dy, z + dz), Block.Feuillage);
    }

    private static void Wall(World world, int x, int height)
    {
        for (var z = -30; z <= 30; z++)
        for (var y = 0; y < height; y++) world.SetBlock(new BlockPos(x, Ground + y, z), Block.Pierre);
    }

    [Fact]
    public void Un_arbre_ne_l_arrete_pas_mais_un_mur_oui()
    {
        var world = Stage();
        Tree(world, 8, 0);
        var turtle = new Wildlife(new Random(1)).Add(Turtle, 0.5, Ground, 0.5);
        for (var i = 0; i < 40; i++) Assert.True(Wildlife.Step(world, turtle, 0.25, 0));
        Assert.Equal(Ground, turtle.Y);
        Wall(world, 24, 8);
        for (var i = 0; i < 80; i++) Wildlife.Step(world, turtle, 0.25, 0);
        Assert.InRange(turtle.X, 15, 24 - 5);
    }

    [Fact]
    public void Posee_dans_un_arbre_elle_redescend()
    {
        var world = Stage();
        Tree(world, 0, 0);
        var life = new Wildlife(new Random(1));
        var turtle = life.Add(Turtle, 0.5, Ground + 10, 0.5);
        for (var i = 0; i < 50; i++) life.Update(world, [new Presence(0, 20, Ground, 20, 0)], false, 0.1);
        Assert.Equal(Ground, turtle.Y);
    }

    [Theory]
    [InlineData(Species.TortueMontagne)]
    [InlineData(Species.Golem)]
    [InlineData(Species.Pelotin)]
    public void Prise_dans_la_pierre_elle_est_degagee(Species species)
    {
        var world = Stage();
        for (var y = 0; y < 12; y++)
        for (var z = -3; z <= 3; z++)
        for (var x = -3; x <= 3; x++) world.SetBlock(new BlockPos(x, Ground + y, z), Block.Pierre);
        var beast = new Wildlife(new Random(1)).Add(species, 0.5, Ground, 0.5);
        Assert.True(Wildlife.Stuck(world, beast));
        Assert.True(Wildlife.Unstick(world, beast));
        Assert.False(Wildlife.Stuck(world, beast));
        Assert.Equal(Ground, beast.Y);
    }

    [Fact]
    public void Un_tronc_de_maison_reste_un_mur()
    {
        var world = Stage();
        world.SetBlock(new BlockPos(0, Ground, 0), Block.Tronc);
        Assert.False(Colossi.IsTree(world.Peek, new BlockPos(0, Ground, 0), Block.Tronc));
        Tree(world, 4, 4);
        Assert.True(Colossi.IsTree(world.Peek, new BlockPos(4, Ground, 4), Block.Tronc));
    }

    private static PlayerBody Rider(World world, double x = 0.5)
    {
        var body = new PlayerBody { X = x, Y = Ground, Z = 0.5, Mount = Turtle, Facing = -Math.PI / 2 };
        body.Step(world.Peek, default, 0.05);
        return body;
    }

    private static void Drive(World world, PlayerBody body, double seconds, bool jump = false)
    {
        for (var t = 0.0; t < seconds; t += 0.05) body.Step(world.Peek, new MoveInput(1, 0, jump, false, false), 0.05);
    }

    [Fact]
    public void Montee_elle_avance_lentement_a_travers_les_arbres_et_franchit_deux_blocs()
    {
        var world = Stage();
        Tree(world, 4, 0);
        for (var z = -10; z <= 10; z++)
        for (var x = 14; x <= 40; x++)
        for (var y = 0; y < 2; y++) world.SetBlock(new BlockPos(x, Ground + y, z), Block.Pierre);
        var body = Rider(world, -10.5);
        Drive(world, body, 2);
        Assert.InRange(body.X, -10.5 + 5.5, -10.5 + 7);
        Drive(world, body, 8, jump: true);
        Assert.True(body.X > 16, $"bloquée en {body.X:F1}");
        Assert.Equal(Ground + 2, body.Y, 1);
    }

    [Fact]
    public void On_descend_a_cote_d_elle()
    {
        var world = Stage();
        var body = Rider(world);
        body.Mount = null;
        body.StepOff(world.Peek, 0, Wildlife.Girth(Turtle) + 1.5);
        Assert.True(Math.Sqrt((body.X - 0.5) * (body.X - 0.5) + (body.Z - 0.5) * (body.Z - 0.5)) > 5.5);
        Assert.Equal(Ground, body.Y);
    }

    [Fact]
    public void Elle_s_apprivoise_et_porte_son_cavalier_a_l_avant_de_la_carapace()
    {
        Assert.True(CompanionData.IsMount(Turtle));
        Assert.Equal(MountWay.Pied, Saddles.All[Turtle].Way);
        Assert.True(Saddles.Ahead(Turtle) > 3);
        // La place est libre : rien ne dépasse à la hauteur des épaules du cavalier.
        var model = Creatures.Get(Turtle);
        float y = (float)Saddles.Height(Turtle) + 0.8f, z = -(float)Saddles.Ahead(Turtle);
        Assert.DoesNotContain(model.Triangles, t =>
            MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y)) < y && MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y)) > y &&
            MathF.Min(t.A.X, MathF.Min(t.B.X, t.C.X)) < 0.2f && MathF.Max(t.A.X, MathF.Max(t.B.X, t.C.X)) > -0.2f &&
            MathF.Min(t.A.Z, MathF.Min(t.B.Z, t.C.Z)) < z + 0.2f && MathF.Max(t.A.Z, MathF.Max(t.B.Z, t.C.Z)) > z - 0.2f);
    }
}
