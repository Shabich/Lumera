using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class ResonanceTests
{
    private const int Y = 200;
    private static readonly List<(double, double, double)> Player = [(0.5, Y, 0.5)];

    private static List<EchoChange> Beat(World w, bool night = false, List<(double, double, double)>? bodies = null) =>
        Resonance.Tick(w, Player, bodies ?? Player, night);

    private static World Sky(params (int X, int Z, Block Block)[] blocks)
    {
        var w = new World(1);
        foreach (var (x, z, block) in blocks) w.SetBlock(new BlockPos(x, Y, z), block);
        return w;
    }

    private static bool On(World w, int x, int z) => Resonance.Read(w.GetBlock(new BlockPos(x, Y, z))).On;

    [Fact]
    public void ChaqueEtatSeRelitEtRendSonObjet()
    {
        foreach (var kind in Enum.GetValues<Echo>())
        for (var color = 0; color < Resonance.Colors; color++)
        {
            var block = Resonance.Of(kind, color);
            Assert.Equal((kind, color, false, 0), Resonance.Read(block));
            if (kind == Echo.Pont) continue;
            Assert.Equal(Resonance.First(kind), Blocks.Get(block).Item);
            Assert.Equal([((int)Resonance.First(kind), 1)], Items.Drops(block, 0));
            Assert.Contains(Recipes.List, r => r.Result == (int)Resonance.First(kind));
        }
        // Tous les numéros de la tranche sont pris, et aucun ne déborde sur le catalogue.
        for (var id = Resonance.FirstId; id < Resonance.EndId; id++) Assert.True(Blocks.IsKnown((ushort)id));
        Assert.False(Blocks.IsKnown((ushort)Resonance.EndId));
    }

    [Fact]
    public void SeuleLaMemeCouleurRepondEtPasTropLoin()
    {
        var w = Sky((0, 0, Resonance.Of(Echo.Bourgeon, 0, true)), (10, 0, Resonance.Of(Echo.Corolle, 0)),
            (0, 3, Resonance.Of(Echo.Corolle, 1)), (14, 0, Resonance.Of(Echo.Corolle, 0)));
        Beat(w);
        Assert.True(On(w, 10, 0));
        Assert.False(On(w, 0, 3));
        Assert.False(On(w, 14, 0));
        w.SetBlock(new BlockPos(0, Y, 0), Resonance.Of(Echo.Bourgeon, 0));
        Beat(w);
        Assert.False(On(w, 10, 0));
        Assert.Empty(Beat(w));
    }

    [Fact]
    public void LeRelaisChangeDeCouleurEtPorteLeChantPlusLoin()
    {
        var w = Sky((0, 0, Resonance.Of(Echo.Bourgeon, 0, true)), (10, 0, Resonance.Of(Echo.Relais, 0)),
            (20, 0, Resonance.Of(Echo.Corolle, 1)));
        Beat(w);
        Beat(w);
        Assert.True(On(w, 20, 0));
    }

    [Fact]
    public void LeRelaisInverseChanteDansLeSilence()
    {
        var w = Sky((0, 0, Resonance.Of(Echo.Relais, 2, mode: 1)), (4, 0, Resonance.Of(Echo.Corolle, 0)));
        Beat(w);
        Beat(w);
        Assert.True(On(w, 4, 0));
    }

    [Fact]
    public void LaMousseSentLesPasEtLaVeilleuseLaNuit()
    {
        var w = Sky((2, 0, Resonance.Of(Echo.Mousse, 0)), (0, 2, Resonance.Of(Echo.Veilleuse, 1)));
        Beat(w);
        Assert.False(On(w, 2, 0));
        Assert.False(On(w, 0, 2));
        Beat(w, true, [(2.5, Y, 0.5)]);
        Assert.True(On(w, 2, 0));
        Assert.True(On(w, 0, 2));
    }

    [Fact]
    public void LOreilleOuvreLaPorteEtLaReferme()
    {
        var w = Sky((0, 0, Resonance.Of(Echo.Bourgeon, 0, true)), (5, 0, Resonance.Of(Echo.Oreille, 0)), (6, 0, Block.PorteFermee));
        w.SetBlock(new BlockPos(6, Y + 1, 0), Block.PorteFermee);
        Beat(w);
        Assert.Equal(Block.PorteOuverte, w.GetBlock(new BlockPos(6, Y, 0)));
        Assert.Equal(Block.PorteOuverte, w.GetBlock(new BlockPos(6, Y + 1, 0)));
        w.SetBlock(new BlockPos(0, Y, 0), Resonance.Of(Echo.Bourgeon, 0));
        Beat(w);
        Assert.Equal(Block.PorteFermee, w.GetBlock(new BlockPos(6, Y, 0)));
    }

    [Fact]
    public void LeTisseurTendSonPontPuisLeRetire()
    {
        // Tourné vers l'est, posé sur une dalle au bord du vide.
        var w = Sky((0, 0, Resonance.Of(Echo.Tisseur, 0, mode: 1)), (0, 4, Resonance.Of(Echo.Bourgeon, 0, true)));
        w.SetBlock(new BlockPos(0, Y - 1, 0), Block.Pierre);
        w.SetBlock(new BlockPos(8, Y - 1, 0), Block.Pierre);
        Beat(w);
        for (var x = 1; x < 8; x++)
            Assert.Equal(Resonance.Of(Echo.Pont, 0), w.GetBlock(new BlockPos(x, Y - 1, 0)));
        // Le pont s'arrête à l'obstacle, et ne se casse pas à la main.
        Assert.Equal(Block.Air, w.GetBlock(new BlockPos(9, Y - 1, 0)));
        Assert.False(w.Break(new BlockPos(3, Y - 1, 0)));
        w.SetBlock(new BlockPos(0, Y, 4), Resonance.Of(Echo.Bourgeon, 0));
        Beat(w);
        for (var x = 1; x < 8; x++) Assert.Equal(Block.Air, w.GetBlock(new BlockPos(x, Y - 1, 0)));
    }

    [Fact]
    public void LeSoufflePorteSeulementEveille()
    {
        var w = Sky((0, 0, Resonance.Of(Echo.Souffle, 0)));
        Assert.False(Resonance.Lifts(w.Peek, 0.5, Y + 3, 0.5));
        w.SetBlock(new BlockPos(0, Y, 0), Resonance.Of(Echo.Souffle, 0, true));
        Assert.True(Resonance.Lifts(w.Peek, 0.5, Y + 3, 0.5));
        Assert.False(Resonance.Lifts(w.Peek, 0.5, Y + 30, 0.5));
    }

    [Fact]
    public void OnPeutAccorderUnAppareilMaisPasLeChangerEnAutre()
    {
        var lamp = Resonance.Of(Echo.Corolle, 0);
        Assert.True(Rules.Allowed(Block.Air, lamp, Block.Terre));
        Assert.True(Rules.Allowed(lamp, Resonance.Retune(lamp), Block.Terre));
        Assert.False(Rules.Allowed(lamp, Resonance.Of(Echo.Souffle, 0), Block.Terre));
        Assert.False(Rules.Allowed(Block.Air, Resonance.Of(Echo.Pont, 0), Block.Terre));
        Assert.Equal(lamp, Resonance.Retune(Resonance.Retune(Resonance.Retune(lamp))));
    }
}
