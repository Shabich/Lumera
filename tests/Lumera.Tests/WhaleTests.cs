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
        var deck = new GiantDeck();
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

    private static Creature Whale() => new() { Id = 7, Species = Species.Baleine, X = 0, Y = 300, Z = 0 };

    /// <summary>Une nageoire au loin du corps, au milieu de sa rame.</summary>
    private static (float X, float Y, float Z) Fin => (15, 1.8f, -3);

    private static void Frame(GiantDeck deck, PlayerBody body, Creature whale, MoveInput input)
    {
        deck.Carry(body, [whale]);
        body.Step(_ => Block.Air, input, 1 / 60.0);
        deck.Settle(body, [whale]);
    }

    [Fact]
    public void OnNeTraversePasUneNageoireEnVolant()
    {
        var whale = Whale();
        var deck = new GiantDeck();
        // On descend en volant sur la nageoire droite.
        var body = new PlayerBody { X = Fin.X, Y = 310, Z = Fin.Z, Flying = true };
        for (var i = 0; i < 180; i++)
        {
            Frame(deck, body, whale, new MoveInput(0, 0, false, false, true));
            Assert.False(GiantDeck.Inside(new((float)body.X, (float)body.Y - 300 + 0.01f, (float)body.Z), 0));
        }
        Assert.InRange(body.Y, 300, 305);
        Assert.Equal(0, deck.Riding);
        // Et par-dessous.
        body = new PlayerBody { X = Fin.X, Y = 290, Z = Fin.Z, Flying = true };
        for (var i = 0; i < 180; i++) Frame(deck, body, whale, new MoveInput(0, 0, true, false, false));
        Assert.True(body.Y + PlayerBody.BodyHeight < 303, $"{body.Y}");
    }

    [Fact]
    public void NiLeFlancNiLaQueue()
    {
        var whale = Whale();
        var deck = new GiantDeck();
        var body = new PlayerBody { X = 20, Y = 303, Z = -15, Flying = true };
        for (var i = 0; i < 240; i++) Frame(deck, body, whale, new MoveInput(-1, 0, false, false, false));
        Assert.True(body.X > 7, $"{body.X}");
        // La nageoire de queue, à plat.
        body = new PlayerBody { X = 7, Y = 312, Z = 25, Flying = true };
        for (var i = 0; i < 240; i++) Frame(deck, body, whale, new MoveInput(0, 0, false, false, true));
        Assert.InRange(body.Y, 304, 309);
    }

    [Fact]
    public void LaNageoireQuiBatNousPorteSansNousProjeter()
    {
        var whale = Whale();
        var time = 0.0;
        var deck = new GiantDeck { Time = _ => time };
        var body = new PlayerBody { X = Fin.X, Y = 306, Z = Fin.Z };
        var (low, high, last) = (double.MaxValue, double.MinValue, body.Y);
        // Deux battements complets.
        for (var i = 0; i < 1300; i++)
        {
            time = i / 60.0;
            Frame(deck, body, whale, default);
            if (i < 120) { last = body.Y; continue; }
            Assert.Equal(whale.Id, deck.Riding);
            Assert.True(Math.Abs(body.Y - last) < 0.2, $"saut de {body.Y - last:0.00} à {time:0.0} s");
            (low, high, last) = (Math.Min(low, body.Y), Math.Max(high, body.Y), body.Y);
        }
        Assert.True(high - low > 2, $"la nageoire monte et descend : {low:0.00} à {high:0.00}");
    }

    [Fact]
    public void JamaisCoinceDedans()
    {
        var whale = Whale();
        var deck = new GiantDeck();
        var random = new Random(3);
        for (var n = 0; n < 200; n++)
        {
            var body = new PlayerBody
            {
                X = random.NextDouble() * 40 - 20, Y = 298 + random.NextDouble() * 14, Z = random.NextDouble() * 56 - 26, Flying = true,
            };
            for (var i = 0; i < 60; i++) Frame(deck, body, whale, default);
            Assert.False(GiantDeck.Inside(new((float)body.X, (float)body.Y - 300, (float)body.Z), 0), $"essai {n} : {body.X:0.0} {body.Y:0.0} {body.Z:0.0}");
        }
    }
}
