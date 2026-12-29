using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public class WhaleTests
{
    [Fact]
    public void OnSePoseSurLeDosEtLaBaleineNousPorte()
    {
        var whale = new Creature { Id = 7, Species = Species.Baleine, X = 100, Y = 300, Z = 40 };
        var body = new PlayerBody { X = 101, Y = 313, Z = 38 };
        var deck = new WhaleDeck();
        for (var i = 0; i < 120; i++)
        {
            deck.Carry(body, [whale]);
            body.Step(_ => Block.Air, default, 1 / 60.0);
            deck.Settle(body, [whale]);
        }
        Assert.Equal(310, body.Y, 3);
        Assert.True(body.OnGround);

        // Elle avance et vire : on reste au même endroit de son dos.
        (whale.X, whale.Z, whale.Yaw) = (104, 40, MathF.PI / 2);
        deck.Carry(body, [whale]);
        Assert.Equal(102, body.X, 3);
        Assert.Equal(39, body.Z, 3);

        // On peut sauter.
        body.Step(_ => Block.Air, new MoveInput(0, 0, true, false, false), 1 / 60.0);
        deck.Settle(body, [whale]);
        Assert.True(body.Y > 310);
        Assert.Equal(0, deck.Riding);
    }

    [Fact]
    public void LaBaleineEstImmenseEtPasTropLourde()
    {
        var model = Creatures.Get(Species.Baleine);
        var z = model.Triangles.Select(t => t.A.Z).ToArray();
        Assert.True(z.Max() - z.Min() > 48);
        Assert.InRange(model.Triangles.Count, 1000, 120_000);
    }
}
