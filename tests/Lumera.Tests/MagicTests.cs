using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class MagicTests
{
    [Fact]
    public void UnDonSApprendSeFatigueEtSeRetrouve()
    {
        var path = Path.Combine(Path.GetTempPath(), "lumera-gift-" + Guid.NewGuid().ToString("N"));
        var magic = new Magic(path);
        Assert.False(magic.Spend(Gift.Pousse));
        Assert.True(magic.Learn(Gift.Pousse));
        Assert.False(magic.Learn(Gift.Pousse));
        for (var i = 0; i < 5; i++) Assert.True(magic.Spend(Gift.Pousse));
        Assert.False(magic.Spend(Gift.Pousse));
        magic.Update(10, 20);
        Assert.True(magic.Spend(Gift.Pousse));
        Assert.True(new Magic(path).Knows(Gift.Pousse));
        File.Delete(path);
    }

    [Fact]
    public void IlYADesAutelsDesTroisDonsPresDuDepart()
    {
        var generator = new TerrainGenerator(1);
        var gifts = new HashSet<Gift>();
        for (var rz = -4; rz <= 4; rz++)
        for (var rx = -4; rx <= 4; rx++)
        {
            if (generator.AltarIn(rx, rz) is not { } p) continue;
            var chunk = generator.Generate(p.Chunk);
            Assert.Equal(Block.Autel, chunk.Get(p.X & 15, p.Y, p.Z & 15));
            gifts.Add(generator.GiftOf(p));
        }
        Assert.Equal(3, gifts.Count);
    }

    [Fact]
    public void LaMagiePeutMurirUneCultureEtEclairer()
    {
        Assert.True(Rules.Allowed(Block.Pousse, Block.BleMur, Block.Labour));
        Assert.True(Rules.Allowed(Block.Air, Block.Lueur, Block.Air));
        Assert.False(Rules.Allowed(Block.Autel, Block.Air, Block.Herbe));
        Assert.Empty(Items.Drops(Block.Lueur, 0));
        Assert.True(LightField.Emission(Block.Lueur) > 0);
    }

    [Fact]
    public void EnApesanteurOnSauteHautEtTombeSansMal()
    {
        Func<BlockPos, Block?> ground = p => p.Y < 10 ? Block.Pierre : Block.Air;
        var body = new PlayerBody { X = 0.5, Y = 10.01, Z = 0.5, Weightless = true };
        var highest = 0.0;
        body.Step(ground, default, 1.0 / 60);
        for (var i = 0; i < 300; i++)
        {
            body.Step(ground, new MoveInput(0, 0, i < 2, false, false), 1.0 / 60);
            highest = Math.Max(highest, body.Y);
            Assert.Equal(0, body.LandingSpeed);
        }
        Assert.True(highest > 13.5, $"{highest}");
        Assert.InRange(body.Y, 10, 10.01);
    }
}
