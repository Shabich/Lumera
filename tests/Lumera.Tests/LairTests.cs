using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

/// <summary>Les antres des boss et leurs combats.</summary>
public sealed class LairTests : IDisposable
{
    private const long Seed = 2026;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"lumera-antres-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    public static IEnumerable<object[]> Bosses => Wildlife.Bosses.Keys.Where(s => !Creatures.IsLegend(s)).Select(s => new object[] { s });

    private World Open(int relief, WorldOptions? options = null) =>
        new(Seed, WorldStorage.OpenOrCreate(Path.Combine(_folder, Guid.NewGuid().ToString("N")), Seed, newRelief: relief, options: options));

    private (World World, Lair Lair) At(Species boss, int relief = TerrainGenerator.LairRelief, WorldOptions? options = null)
    {
        var world = Open(relief, options);
        var lair = world.Generator.Lairs.Single(l => l.Boss == boss);
        var around = new List<ChunkPos>();
        for (var j = -4; j <= 4; j++)
        for (var i = -4; i <= 4; i++) around.Add(new ChunkPos((lair.X >> 4) + i, (lair.Z >> 4) + j));
        foreach (var chunk in around.AsParallel().Select(world.Generator.Generate).ToList()) world.Insert(chunk);
        return (world, lair);
    }

    /// <summary>Un joueur debout à quelques blocs du centre de l'antre.</summary>
    private static Presence Visitor(World world, Lair lair, int away = 9)
    {
        var y = lair.Boss == Species.Leviathan ? WorldConst.SeaLevel - 4
            : Math.Max(world.Generator.HeightAt(lair.X + away, lair.Z), WorldConst.SeaLevel) + 1;
        return new Presence(0, lair.X + away + 0.5, y, lair.Z + 0.5, 0);
    }

    [Theory]
    [InlineData(1), InlineData(42), InlineData(2026), InlineData(123456)]
    public void ChaqueMondeAUnAntreParBoss(long seed)
    {
        var lairs = new TerrainGenerator(seed, TerrainGenerator.LairRelief).Lairs;
        Assert.Equal(Wildlife.Bosses.Keys.Where(s => !Creatures.IsLegend(s)).Order(), lairs.Select(l => l.Boss).Order());
        Assert.Equal(lairs, new TerrainGenerator(seed, TerrainGenerator.LairRelief).Lairs);
    }

    [Theory, MemberData(nameof(Bosses))]
    public void SonAntreSeReconnaitDansUnMondeNeufSeulement(Species boss)
    {
        int Made(World world, Lair lair)
        {
            var count = 0;
            for (var z = -24; z <= 24; z++)
            for (var x = -24; x <= 24; x++)
            for (var y = -30; y <= 30; y++)
                if (world.Peek(new BlockPos(lair.X + x, lair.Ground + y, lair.Z + z)) is
                    Block.TroncSombre or Block.OsFossile or Block.Basalte or Block.PierreSculptee or Block.PierreMoussue) count++;
            return count;
        }
        var (fresh, lair) = At(boss);
        var (old, same) = At(boss, TerrainGenerator.LairRelief - 1);
        Assert.Equal(lair, same);
        Assert.True(Made(fresh, lair) > Made(old, same) + 30, $"{boss} : {Made(fresh, lair)} contre {Made(old, same)}");
    }

    [Theory, MemberData(nameof(Bosses))]
    public void IlAttendDansSonAntreCombatEtSeVainc(Species species)
    {
        var (world, lair) = At(species);
        var clock = 0L;
        var life = new Wildlife(new Random(4), clock: () => clock);
        var player = Visitor(world, lair);
        var seen = new HashSet<Anim>();
        var struck = false;
        for (var i = 0; i < 1500; i++)
        {
            life.Update(world, [player], false, 0.1);
            if (life.All.SingleOrDefault(c => c.Species == species) is not { } c) continue;
            seen.Add(c.Anim);
            struck |= Wildlife.Assails(c, player.X, player.Y, player.Z, out _) || Wildlife.Shooting(c) is not null;
            // Il reste près de son antre.
            Assert.True(Math.Abs(c.X - lair.X) < 70 && Math.Abs(c.Z - lair.Z) < 70, $"{species} parti en {c.X};{c.Z}");
        }
        var beast = Assert.Single(life.All, c => c.Species == species);
        Assert.Contains(Anim.Curieux, seen);
        Assert.Contains(Anim.Fuite, seen);
        Assert.True(struck, $"{species} : n'attaque jamais");

        var phases = new HashSet<int> { Wildlife.BossPhase(beast.Vigor) };
        Interaction last = default;
        // Blessé, il change de phase et se met aussi à lancer quelque chose.
        while (Wildlife.BossPhase(beast.Vigor) == 1) life.Interact(beast.Id, Wildlife.Strike(Items.EpeeLunargent), player);
        var thrown = false;
        for (var i = 0; i < 1500; i++)
        {
            life.Update(world, [player], false, 0.1);
            thrown |= beast.Anim == Anim.Riposte && Wildlife.Shooting(beast) is not null;
        }
        Assert.True(thrown, $"{species} : ne lance rien");
        for (var i = 0; i < 400 && life.All.Contains(beast); i++)
        {
            phases.Add(Wildlife.BossPhase(beast.Vigor));
            last = life.Interact(beast.Id, Wildlife.Strike(Items.EpeeLunargent), player);
        }
        Assert.DoesNotContain(beast, life.All);
        Assert.Equal([1, 2, 3], phases.Order());
        // La récompense est assurée.
        var reward = Wildlife.Table(species).First(l => l.Chance >= 1 && l.Item is >= 1000);
        Assert.Contains(last.Loot!, l => l.Item == reward.Item);

        // Vaincu, il ne revient qu'après une demi-heure.
        for (var i = 0; i < 100; i++) life.Update(world, [player], false, 0.1);
        Assert.DoesNotContain(life.All, c => c.Species == species);
        clock += Wildlife.ReturnMs + 1;
        for (var i = 0; i < 40; i++) life.Update(world, [player], false, 0.1);
        Assert.Contains(life.All, c => c.Species == species);
    }

    [Fact]
    public void SiOnFuitIlRentreEtGuerit()
    {
        var (world, lair) = At(Species.GuivreCavernes);
        var life = new Wildlife(new Random(4));
        var player = Visitor(world, lair);
        for (var i = 0; i < 60; i++) life.Update(world, [player], false, 0.1);
        var beast = Assert.Single(life.All, c => c.Species == Species.GuivreCavernes);
        for (var i = 0; i < 10; i++) life.Interact(beast.Id, Wildlife.Strike(Items.EpeeLunargent), player);
        Assert.True(beast.Vigor < 1);
        var far = player with { X = lair.X + 45.5 };
        for (var i = 0; i < 600; i++) life.Update(world, [far], false, 0.1);
        Assert.Equal(1, beast.Vigor);
        Assert.Equal(Anim.Sommeil, beast.Anim);
        Assert.True(Math.Abs(beast.X - lair.X) < 3 && Math.Abs(beast.Z - lair.Z) < 3);
    }

    [Fact]
    public void EnCreatifIlDort()
    {
        var (world, lair) = At(Species.HarpieOrage, options: new WorldOptions(Mode: GameMode.Creatif));
        var life = new Wildlife(new Random(4));
        var player = Visitor(world, lair, 3);
        for (var i = 0; i < 200; i++)
        {
            life.Update(world, [player], false, 0.1);
            Assert.All(life.All.Where(c => c.Species == Species.HarpieOrage), c => Assert.Equal(Anim.Sommeil, c.Anim));
        }
        Assert.Contains(life.All, c => c.Species == Species.HarpieOrage);
    }
}
