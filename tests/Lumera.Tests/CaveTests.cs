using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class CaveTests
{
    [Fact]
    public void SousTerreIlFaitSombreEtDehorsIlFaitClair()
    {
        var s = new SectionSnapshot { Base = 160 };
        s.SetGround(0, 0, 200);
        Assert.Equal(SectionSnapshot.Dark, s.Sky(0, 0, 0));
        s.Base = 201;
        Assert.Equal(1, s.Sky(0, 0, 0));
    }
}

public sealed class DepthsTests
{
    [Fact]
    public void IlYADesCavernesAvecCristauxChampignonsEtLave()
    {
        var generator = new TerrainGenerator(1);
        var seen = new HashSet<Block>();
        for (var cz = 0; cz < 40 && seen.Count < 3; cz++)
        for (var cx = 0; cx < 40 && seen.Count < 3; cx++)
        {
            if (generator.CavernAt(cx * 16 + 8, cz * 16 + 8) is null) continue;
            var chunk = generator.Generate(new ChunkPos(cx, cz));
            for (var y = 80; y < 140; y++)
            for (var z = 0; z < 16; z++)
            for (var x = 0; x < 16; x++)
                if (chunk.Get(x, y, z) is var b and (Block.Cristal or Block.ChampignonPhare or Block.Lave))
                    seen.Add(b);
        }
        Assert.Equal(3, seen.Count);
    }

    [Fact]
    public void LeRodeurSeDissipeSousLesCoups()
    {
        var wild = new Wildlife(new Random(1));
        var c = wild.Add(Species.Rodeur, 0, 0, 0);
        Assert.Equal(0, wild.Interact(c.Id, 0).Count);
        // Deux demi-coups déjà portés ; il n'en reste qu'un pour la fin.
        for (var i = 0; i < (Wildlife.Health(Species.Rodeur) * 2 - 4) / 4; i++) Assert.Null(wild.Interact(c.Id, Items.PiochePierre).Loot);
        var last = wild.Interact(c.Id, 0);
        Assert.NotNull(last.Loot);
        Assert.Empty(wild.All);
    }

    [Fact]
    public void LeRagoutEtLaLave()
    {
        var vitals = new Vitals();
        vitals.Hurt(10);
        Assert.True(vitals.Eat(Items.Ragout));
        Assert.Equal(14, vitals.Health);
    }
}
