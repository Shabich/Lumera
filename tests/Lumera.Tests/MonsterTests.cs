using Lumera.Core;
using Xunit;

namespace Lumera.Tests;

public sealed class MonsterTests
{
    private static World Floor(WorldOptions? options = null)
    {
        var world = new World(1, null);
        for (var z = -20; z <= 20; z++)
        for (var x = -20; x <= 20; x++)
        {
            world.GetOrCreate(ChunkPos.Of(x, z));
            world.Place(new(x, 300, z), Block.Pierre);
        }
        return world;
    }

    [Fact]
    public void UnScorpionSApprocheEtAttaque()
    {
        var world = Floor();
        var wildlife = new Wildlife(new Random(1));
        var scorpion = wildlife.Add(Species.ScorpionAmbre, 6.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        for (var i = 0; i < 100; i++) wildlife.Update(world, [player], false, 0.1);
        Assert.Equal(Anim.Curieux, scorpion.Anim);
        Assert.InRange(scorpion.X, 0.0, 2.2);
    }

    [Fact]
    public void OnVaincUnMonstreEtAussiUnPacifique()
    {
        var wildlife = new Wildlife(new Random(1));
        var bat = wildlife.Add(Species.ChauveSouris, 0, 200, 0);
        var deer = wildlife.Add(Species.CerfCerisier, 0, 200, 0);
        for (var i = 1; i < Wildlife.Health(bat.Species); i++) Assert.Null(wildlife.Interact(bat.Id, Wildlife.Strike(0)).Loot);
        Assert.NotNull(wildlife.Interact(bat.Id, Wildlife.Strike(0)).Loot);
        for (var i = 0; i < Wildlife.Health(deer.Species); i++) wildlife.Interact(deer.Id, Wildlife.Strike(Items.HachePierre));
        Assert.Empty(wildlife.All);
    }

    [Fact]
    public void LaNuitAmeneDesCauchemarsQueLAubeEmporte()
    {
        var world = new World(1, null);
        var wildlife = new Wildlife(new Random(2));
        var spawn = world.Generator.FindSpawn();
        var near = ChunkPos.Of(spawn.X, spawn.Z);
        for (var cz = -2; cz <= 2; cz++)
        for (var cx = -2; cx <= 2; cx++) world.GetOrCreate(new ChunkPos(near.X + cx, near.Z + cz));
        var player = new Presence(0, spawn.X + 0.5, spawn.Y + 1, spawn.Z + 0.5, 0);
        // Seulement les ombres de la nuit : une bête qui attaque (homard-forteresse…) reste le jour.
        bool Haunted() => wildlife.All.Any(c => Wildlife.IsShadow(c.Species));
        for (var i = 0; i < 600 && !Haunted(); i++) wildlife.Update(world, [player], true, 0.5);
        Assert.True(Haunted());
        for (var i = 0; i < 40; i++) wildlife.Update(world, [player], false, 0.5);
        Assert.False(Haunted());
    }

    [Fact]
    public void ChaqueCauchemarTraqueEtSeLaisseFrapper()
    {
        foreach (var species in Wildlife.Monsters.Keys.Where(Wildlife.IsShadow))
        {
            var world = Floor();
            var wildlife = new Wildlife(new Random(3));
            var beast = wildlife.Add(species, 6.5, 301, 0.5);
            var player = new Presence(0, 0.5, 301, 0.5, 0);
            for (var i = 0; i < 80; i++) wildlife.Update(world, [player], true, 0.1);
            Assert.True(beast.Anim == Anim.Curieux, $"{species} : {beast.Anim} à {beast.X:F1}");
            for (var i = 0; i < Wildlife.Health(species) * 2; i++) wildlife.Interact(beast.Id, Wildlife.Strike(0));
            Assert.DoesNotContain(beast, wildlife.All);
        }
    }
}

public sealed class TacticTests
{
    private static World Floor()
    {
        var world = new World(1, null);
        for (var z = -20; z <= 20; z++)
        for (var x = -20; x <= 20; x++)
        {
            world.GetOrCreate(ChunkPos.Of(x, z));
            world.Place(new(x, 300, z), Block.Pierre);
            for (var y = 301; y < 305; y++) world.Place(new(x, y, z), Block.Air);
        }
        return world;
    }

    [Fact]
    public void LeTireurGardeSesDistances()
    {
        var world = Floor();
        var wildlife = new Wildlife(new Random(1));
        var spider = wildlife.Add(Species.AraigneeTisseuse, 1.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        for (var i = 0; i < 60; i++) wildlife.Update(world, [player], true, 0.1);
        Assert.True(spider.X - player.X > 2.5, $"trop près : {spider.X}");
        Assert.True(Wildlife.Assails(spider, player.X, player.Y, player.Z, out _) || spider.X > 7);
    }

    [Fact]
    public void UnTireurCacheDerriereUnMurChercheUnAutreAngle()
    {
        var world = Floor();
        for (var z = -2; z <= 2; z++)
        for (var y = 301; y <= 304; y++) world.Place(new(3, y, z), Block.Pierre);
        var wildlife = new Wildlife(new Random(1));
        var spider = wildlife.Add(Species.AraigneeTisseuse, 6.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        var fired = false;
        for (var i = 0; i < 150; i++)
        {
            wildlife.Update(world, [player], true, 0.1);
            if (Wildlife.Shooting(spider) is null) continue;
            // Elle ne se met jamais à tirer dans le mur.
            Assert.True(Wildlife.LineOfFire(world.Peek, spider, player.X, player.Y, player.Z), $"tire dans le mur depuis {spider.X};{spider.Z}");
            fired = true;
        }
        Assert.True(fired, $"restée cachée en {spider.X};{spider.Z}");
    }

    [Fact]
    public void LaCuirasseDoubleLesCoupsAMainsNues()
    {
        var wildlife = new Wildlife(new Random(1));
        var scorpion = wildlife.Add(Species.ScorpionAmbre, 0, 200, 0);
        // Cuirassé, à mains nues : deux coups par point de vie.
        for (var i = 1; i < Wildlife.Health(Species.ScorpionAmbre) * 2; i++) wildlife.Interact(scorpion.Id, Wildlife.Strike(0));
        Assert.Single(wildlife.All);
        wildlife.Interact(scorpion.Id, Wildlife.Strike(0));
        Assert.Empty(wildlife.All);
    }

    [Fact]
    public void LeVeninContinueApresLeContact()
    {
        var vitals = new Vitals();
        var body = new PlayerBody();
        var wildlife = new Wildlife(new Random(1));
        var scorpion = wildlife.Add(Species.ScorpionAmbre, 1, 200, 0);
        scorpion.Anim = Anim.Curieux;
        Assert.True(Wildlife.Assails(scorpion, 0, 200, 0, out var menace));
        Wildlife.Afflict(scorpion, menace, vitals, body, _ => Block.Air, 0.1);
        var after = vitals.Health;
        for (var i = 0; i < 20; i++) vitals.Update(0.1, false, false, false);
        Assert.True(vitals.Health < after);
    }
}

public sealed class RiposteTests
{
    private static World Floor()
    {
        var world = new World(1, null);
        for (var z = -20; z <= 20; z++)
        for (var x = -20; x <= 20; x++)
        {
            world.GetOrCreate(ChunkPos.Of(x, z));
            world.Place(new(x, 300, z), Block.Pierre);
            for (var y = 301; y < 306; y++) world.Place(new(x, y, z), Block.Air);
        }
        return world;
    }

    [Fact]
    public void LeDrakeRendLesCoups()
    {
        var world = Floor();
        var wildlife = new Wildlife(new Random(1));
        var drake = wildlife.Add(Species.Drake, 5.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        wildlife.Interact(drake.Id, Wildlife.Strike(0));
        for (var i = 0; i < 40; i++) wildlife.Update(world, [player], false, 0.1);
        Assert.Equal(Anim.Riposte, drake.Anim);
        Assert.True(Wildlife.Assails(drake, player.X, player.Y, player.Z, out _));
    }

    [Fact]
    public void LeLievreSEnfuit()
    {
        var world = Floor();
        var wildlife = new Wildlife(new Random(1));
        var hare = wildlife.Add(Species.LievrePissenlit, 2.5, 301, 0.5);
        var player = new Presence(0, 0.5, 301, 0.5, 0);
        wildlife.Interact(hare.Id, Wildlife.Strike(0));
        for (var i = 0; i < 20; i++) wildlife.Update(world, [player], false, 0.1);
        Assert.True(hare.X > 5, $"encore là : {hare.X}");
        Assert.False(Wildlife.Assails(hare, player.X, player.Y, player.Z, out _));
    }

}

public sealed class AttackAnimationTests
{
    [Fact]
    public void ChaqueBeteASonPropreGesteDAttaque()
    {
        var seen = new Dictionary<string, Species>();
        foreach (var species in Wildlife.Monsters.Keys.Concat(Wildlife.Ripostes.Keys))
        {
            var anim = Wildlife.Monsters.ContainsKey(species) ? Anim.Curieux : Anim.Riposte;
            var limbs = Creatures.Get(species).Pivots.Keys.ToList();
            string Gesture(Anim a) => string.Join(";", new[] { 0.1, 0.35, 0.8, 1.3 }.SelectMany(t => limbs.Select(l =>
            {
                var p = Creatures.Pose(species, l, a, t);
                return $"{p.Pitch:F2},{p.Yaw:F2},{p.Roll:F2}";
            })));
            var strike = Gesture(anim);
            Assert.True(strike != Gesture(Anim.Repos), $"{species} attaque sans bouger");
            Assert.True(seen.TryAdd(strike, species), $"{species} a le même geste que {seen.GetValueOrDefault(strike)}");
        }
    }
}
